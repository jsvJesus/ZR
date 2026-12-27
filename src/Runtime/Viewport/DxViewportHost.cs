using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Platform;
using Avalonia.Threading;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Levels.Models;

namespace Runtime.Viewport
{
    public sealed partial class DxViewportHost : NativeControlHost
    {
        private const uint WsChild = 0x40000000;
        private const uint WsVisible = 0x10000000;
        private const uint SsNotify = 0x00000100;

        private const uint WmSetFocus = 0x0007;
        private const uint WmKillFocus = 0x0008;
        private const uint WmKeyDown = 0x0100;
        private const uint WmKeyUp = 0x0101;
        private const uint WmSysKeyDown = 0x0104;
        private const uint WmSysKeyUp = 0x0105;
        private const uint WmMouseMove = 0x0200;
        private const uint WmLeftDown = 0x0201;
        private const uint WmLeftUp = 0x0202;
        private const uint WmRightDown = 0x0204;
        private const uint WmRightUp = 0x0205;
        private const uint WmMouseWheel = 0x020A;
        private const uint WmCaptureChanged = 0x0215;

        private const int GwlpWndProc = -4;

        private const int KeyW = 0x57;
        private const int KeyA = 0x41;
        private const int KeyS = 0x53;
        private const int KeyD = 0x44;
        private const int KeyQ = 0x51;
        private const int KeyE = 0x45;
        private const int KeySpace = 0x20;
        private const int KeyShift = 0x10;
        private const int KeyControl = 0x11;
        private const int KeyAlt = 0x12;
        private const int KeyC = 0x43;
        private const int KeyV = 0x56;
        private const int KeyH = 0x48;

        private readonly FreeCamera _camera = new();
        private readonly HashSet<int> _pressedKeys = new();
        private readonly DispatcherTimer _timer = new();
        private readonly WindowProcedure _windowProcedure;

        private Dx11Renderer? _renderer;
        private LoadedLevel? _level;
        private AssetPaths? _assets;

        private nint _windowHandle;
        private nint _previousProcedure;

        private long _lastFrameTime;
        private int _frameCounter;
        private int _mouseX;
        private int _mouseY;

        private bool _rotating;

        public event Action<CameraPose>? CameraChanged;
        public event Action<string>? RendererError;

        public bool ShowGrid { get; set; } = true;
        public bool ShowSelectedCollision { get; set; }
        public bool IsGameClient { get; set; }
        public string PlayerName { get; private set; } = string.Empty;

        public bool IsRendererReady =>
            _renderer != null &&
            _windowHandle != nint.Zero;

        public CameraPose CameraPose => _camera.Pose;

        public float CameraSpeed
        {
            get => IsPlayInspecting ? _inspectionCamera.Speed : _camera.Speed;
            set
            {
                var camera = IsPlayInspecting ? _inspectionCamera : _camera;
                camera.Speed = Math.Clamp(value, FreeCamera.MinimumSpeed, FreeCamera.MaximumSpeed);
            }
        }

        public DxViewportHost()
        {
            Bag = _widgets.Register("inventory-window");
            Gear = _widgets.Register("character-window");
            LootPanel = _widgets.Register("loot-panel");
            _widgets.Register("quick-slots", movable: false, persistent: true);
            _windowProcedure = ProcessWindowMessage;

            _timer.Interval = TimeSpan.FromMilliseconds(16);
            _timer.Tick += OnFrame;
        }

        protected override IPlatformHandle CreateNativeControlCore(
            IPlatformHandle parent)
        {
            if (!OperatingSystem.IsWindows())
            {
                throw new PlatformNotSupportedException(
                    "DirectX 11 Viewport поддерживает только Windows.");
            }

            _windowHandle = CreateWindowEx(
                0,
                "STATIC",
                "",
                // STATIC returns HTTRANSPARENT without SS_NOTIFY, bypassing our mouse handlers.
                WsChild | WsVisible | SsNotify,
                0,
                0,
                1,
                1,
                parent.Handle,
                nint.Zero,
                nint.Zero,
                nint.Zero);

            if (_windowHandle == nint.Zero)
            {
                throw new Win32Exception(
                    Marshal.GetLastWin32Error());
            }

            try
            {
                nint procedurePointer =
                    Marshal.GetFunctionPointerForDelegate(
                        _windowProcedure);

                _previousProcedure = SetWindowLongPtr(
                    _windowHandle,
                    GwlpWndProc,
                    procedurePointer);

                if (_previousProcedure == nint.Zero)
                {
                    throw new Win32Exception(
                        Marshal.GetLastWin32Error());
                }

                _renderer = new Dx11Renderer(_windowHandle);
                _renderer.SetEnvironment(_environment);

                if (_objectPreview != null && _assets != null)
                    _renderer.SetObjectPreview(_assets, _objectPreview);
                else if (_level != null && _assets != null)
                    _renderer.SetLevel(_level, _assets);
                _renderer.SelectObject(ObjectEditingEnabled && !IsPlaying && !IsStarting ? _selectedObjectId : null);

                _lastFrameTime = Stopwatch.GetTimestamp();
                _timer.Start();
            }
            catch (Exception ex)
            {
                RendererError?.Invoke(ex.Message);

                _timer.Stop();
                _renderer?.Dispose();
                _renderer = null;

                if (_previousProcedure != nint.Zero)
                {
                    SetWindowLongPtr(
                        _windowHandle,
                        GwlpWndProc,
                        _previousProcedure);
                }

                DestroyWindow(_windowHandle);

                _windowHandle = nint.Zero;
                _previousProcedure = nint.Zero;

                throw;
            }

            return new PlatformHandle(_windowHandle, "HWND");
        }

        protected override void DestroyNativeControlCore(
            IPlatformHandle control)
        {
            EndGroundCoverPaint();
            CancelObjectDrag();
            CancelActorDrag();
            CancelTreeDrag();
            CancelObjectPlacement();
            StopPlay();
            _timer.Stop();
            _pressedKeys.Clear();

            if (_rotating)
            {
                ReleaseCapture();
                _rotating = false;
            }

            StopDiagnostics();
            _graphicsWindow?.Close();
            _renderer?.Dispose();
            _renderer = null;

            if (_previousProcedure != nint.Zero)
            {
                SetWindowLongPtr(
                    control.Handle,
                    GwlpWndProc,
                    _previousProcedure);

                _previousProcedure = nint.Zero;
            }

            DestroyWindow(control.Handle);
            _windowHandle = nint.Zero;
        }

        private void OnFrame(object? sender, EventArgs e)
        {
            if (IsRenderingSuspended ||
                _renderer == null ||
                _windowHandle == nint.Zero)
            {
                return;
            }

            long currentTime = Stopwatch.GetTimestamp();

            float deltaTime = (float)Math.Clamp(
                Stopwatch.GetElapsedTime(
                    _lastFrameTime,
                    currentTime).TotalSeconds,
                0.0,
                0.08);

            _lastFrameTime = currentTime;

            try
            {
                if (IsPlaying) UpdatePlayMouseCapture();

                if (IsPlaying)
                {
                    UpdateItemUsage(deltaTime);
                    UpdatePlayer(deltaTime);
                    UpdateWorldLoot(deltaTime);
                }

                if (IsPlayInspecting) _inspectionCamera.Move(
                    IsPressed(KeyW),
                    IsPressed(KeyS),
                    IsPressed(KeyA),
                    IsPressed(KeyD),
                    IsPressed(KeySpace),
                    IsPressed(KeyShift),
                    deltaTime);
                if (!IsPlaying &&
                    !IsStarting &&
                    !IsObjectDragging &&
                    !IsTreeDragging &&
                    !IsRoadDragging &&
                    !IsActorDragging)
                    _camera.Move(
                    IsPressed(KeyW),
                    IsPressed(KeyS),
                    IsPressed(KeyA),
                    IsPressed(KeyD),
                    IsPressed(KeySpace),
                    IsPressed(KeyShift),
                    deltaTime);

                if (GetClientRect(
                    _windowHandle,
                    out NativeRect rect))
                {
                    int width = rect.Right - rect.Left;
                    int height = rect.Bottom - rect.Top;

                    if (width > 0 && height > 0)
                    {
                        UpdatePlayCamera();
                        _renderer.SelectObject(ObjectEditingEnabled && !IsPlaying && !IsStarting ? _selectedObjectId : null);
                        _renderer.SetObjectGizmo(ObjectTransformMode, _objectDrag?.Axis ?? _hoveredObjectAxis,
                            ObjectEditingEnabled && !IsObjectPlacing && !IsPlaying && !IsStarting && !_rotating && _level?.Objects?.CanSave == true);
                        _renderer.ShowSelectedCollision = ShowSelectedCollision;
                        _renderer.SetTreeGizmo(_rotating ? null : TreeSelection(), TreeTransformMode,
                            _treeDrag?.Axis ?? _hoveredTreeAxis);

                        UpdateTerrainBrushPreview();

                        _renderer.SetRoads(
                            RoadEditingEnabled && !IsPlaying && !IsStarting
                                ? _roadNetwork
                                : null,
                            _selectedRoadId,
                            _selectedRoadPoint);

                        _renderer.SetActors(
                            IsPlaying ||
                            (ActorEditingEnabled && !IsStarting)
                                ? _level?.Actors
                                : null,
                            IsPlaying ? null : _selectedActorId,
                            IsPlaying ? null : _selectedLootLocationId,
                            LootItemCatalog,
                            IsPlaying || LootPreviewEnabled);

                        _renderer.SetActorGizmo(
                            ActorTransformMode,
                            _actorDrag?.Axis ?? _hoveredActorAxis,
                            ActorEditingEnabled &&
                            !IsPlaying &&
                            !IsStarting &&
                            !_rotating);

                        _renderer.SetHudSnapshot(
                            IsPlaying &&
                            !IsCharacterEditing &&
                            !IsPlayInspecting
                                ? _playerStats?.Snapshot
                                : null,
                            PlayerName);

                        _renderer.SetInteractionSnapshot(_interactionView);
                        PublishInventoryUi();

                        UpdateGraphics();
                        _renderer.Render(
                            IsPlaying ? ActivePlayCamera : _camera,
                            width,
                            height,
                            ShowGrid && !IsPlaying,
                            IsPlaying
                        );
                    }
                }

                _frameCounter++;

                if (_frameCounter % 4 == 0)
                {
                    CameraChanged?.Invoke(IsPlaying ? ActivePlayCamera.Pose : _camera.Pose);
                    if (IsPlaying && _player != null) LocomotionChanged?.Invoke(_player.Snapshot);
                }
            }
            catch (Exception ex)
            {
                if (IsPlaying) StopPlay();
                else _timer.Stop();
                RendererError?.Invoke(ex.Message);
            }
        }

        private bool IsPressed(int key)
        {
            return _pressedKeys.Contains(key);
        }

        public void SetCamera(CameraPose pose)
        {
            EndGroundCoverPaint();
            CancelObjectDrag();
            CancelActorDrag();
            CancelTreeDrag();
            _camera.Restore(pose);
            _pressedKeys.Clear();

            CameraChanged?.Invoke(_camera.Pose);
        }

        public void SetLevel(LoadedLevel level, AssetPaths assets)
        {
            EndGroundCoverPaint();
            CancelObjectDrag();
            CancelActorDrag();
            CancelTreeDrag();
            SelectTree(null);
            SetTreePlacement(null);
            CancelObjectPlacement();
            StopPlay();
            _renderer?.SetLevel(level, assets);
            _objectPreview = null;
            _level = level;
            SelectActor(null);
            SetRoadNetwork(level.Roads);
            _assets = assets;
            SelectObject(null);
            ObjectPicked?.Invoke(null);
            _lastFrameTime = Stopwatch.GetTimestamp();

            if (!IsRenderingSuspended)
            {
                _timer.Start();
            }
            LevelChanged?.Invoke();
        }

        private nint ProcessWindowMessage(
            nint window,
            uint message,
            nint wParam,
            nint lParam)
        {
            if (HandleItemUsageInput(
                    message,
                    wParam,
                    lParam))
            {
                return nint.Zero;
            }

            if (HandleInventoryInput(
                    window,
                    message,
                    wParam,
                    lParam))
            {
                return message == WmSetCursor
                    ? (nint)1
                    : nint.Zero;
            }

            if (HandleWorldInteractionInput(
                    message,
                    wParam,
                    lParam))
            {
                return nint.Zero;
            }

            switch (message)
            {
                case WmLeftDown:
                    SetFocus(window);

                    if (IsPlaying && !IsCharacterEditing)
                    {
                        _fireHeld = !IsPlayInspecting;
                        return nint.Zero;
                    }

                    if (ActorEditingEnabled)
                    {
                        HandleActorPointerDown(
                            ReadX(lParam),
                            ReadY(lParam));

                        return nint.Zero;
                    }

                    if (RoadEditingEnabled)
                    {
                        HandleRoadPointerDown(
                            window,
                            ReadX(lParam),
                            ReadY(lParam));

                        return nint.Zero;
                    }

                    if (ObjectEditingEnabled)
                    {
                        int x = ReadX(lParam);
                        int y = ReadY(lParam);

                        bool control =
                            (GetKeyState(KeyControl) & 0x8000) != 0;

                        if (control)
                        {
                            PlaceObject(x, y);
                            return nint.Zero;
                        }

                        if (!BeginObjectDrag(x, y))
                        {
                            PickObject(x, y);
                        }

                        return nint.Zero;
                    }

                    if (GroundCoverBrushEnabled)
                    {
                        BeginGroundCoverPaint(window, ReadX(lParam), ReadY(lParam));
                        return nint.Zero;
                    }

                    if (TerrainBrushEnabled)
                    {
                        BeginTerrainPaint(
                            window,
                            ReadX(lParam),
                            ReadY(lParam)
                        );
                        return nint.Zero;
                    }

                    if (TreeEditingEnabled)
                    {
                        HandleTreePointer(ReadX(lParam), ReadY(lParam));
                        return nint.Zero;
                    }

                    return nint.Zero;

                case WmLeftUp:
                    if (IsPlaying && !IsCharacterEditing)
                    {
                        _fireHeld = false;
                        return nint.Zero;
                    }

                    if (IsActorDragging)
                    {
                        MoveActorDrag(
                            ReadX(lParam),
                            ReadY(lParam));

                        EndActorDrag(true);

                        return nint.Zero;
                    }

                    if (IsRoadDragging)
                    {
                        MoveRoadDrag(ReadX(lParam), ReadY(lParam));
                        EndRoadDrag();
                        return nint.Zero;
                    }

                    if (_groundCoverPainting) { PaintGroundCover(ReadX(lParam), ReadY(lParam)); EndGroundCoverPaint(); return nint.Zero; }
                    if (_terrainPainting) { PaintTerrain(ReadX(lParam), ReadY(lParam)); EndTerrainPaint(); return nint.Zero; }

                    if (IsTreeDragging)
                    {
                        MoveTreeDrag(ReadX(lParam), ReadY(lParam));
                        EndTreeDrag(true);
                        return nint.Zero;
                    }

                    if (IsObjectDragging)
                    {
                        MoveObjectDrag(ReadX(lParam), ReadY(lParam));
                        EndObjectDrag(true);
                        return nint.Zero;
                    }

                    break;

                case WmRightDown:
                    if (IsActorDragging)
                    {
                        CancelActorDrag();

                        return nint.Zero;
                    }

                    EndGroundCoverPaint();
                    EndRoadDrag();
                    EndTerrainPaint();

                    if (IsTreeDragging) { CancelTreeDrag(); return nint.Zero; }

                    if (IsObjectDragging)
                    {
                        CancelObjectDrag();
                        return nint.Zero;
                    }

                    SetFocus(window);

                    if (IsPlaying && !IsCharacterEditing)
                    {
                        if (!IsPlayInspecting) _aimHeld = true;
                        return nint.Zero;
                    }

                    SetCapture(window);

                    _rotating = true;
                    _mouseX = ReadX(lParam);
                    _mouseY = ReadY(lParam);

                    return nint.Zero;

                case WmRightUp:
                    if (IsPlaying && !IsCharacterEditing)
                    {
                        _aimHeld = false;
                        return nint.Zero;
                    }

                    _rotating = false;
                    ReleaseCapture();

                    return nint.Zero;

                case WmCaptureChanged:
                    EndGroundCoverPaint();
                    EndRoadDrag();
                    EndTerrainPaint();
                    CancelObjectDrag();
                    CancelActorDrag();
                    CancelTreeDrag();
                    _rotating = false;
                    break;

                case WmMouseMove:
                    if (MoveActorDrag(
                            ReadX(lParam),
                            ReadY(lParam)))
                    {
                        return nint.Zero;
                    }

                    if (_groundCoverPainting) { PaintGroundCover(ReadX(lParam), ReadY(lParam)); return nint.Zero; }

                    if (MoveRoadDrag(ReadX(lParam), ReadY(lParam)))
                    {
                        return nint.Zero;
                    }

                    if (_terrainPainting) { PaintTerrain(ReadX(lParam), ReadY(lParam)); return nint.Zero; }
                    if (MoveTreeDrag(ReadX(lParam), ReadY(lParam))) return nint.Zero;
                    if (MoveObjectDrag(ReadX(lParam), ReadY(lParam))) return nint.Zero;
                    HandleMouseMove(lParam);
                    HoverObjectGizmo(ReadX(lParam), ReadY(lParam));
                    HoverTreeGizmo(ReadX(lParam), ReadY(lParam));
                    HoverActorGizmo( ReadX(lParam), ReadY(lParam));
                    return nint.Zero;

                case WmInput:
                    ReadPlayMouse(lParam);
                    // WM_INPUT requires DefWindowProc to release the system input buffer.
                    return DefWindowProc(window, message, wParam, lParam);

                case WmSetCursor:
                    if (_playMouseCaptured && IsPlaying)
                    {
                        SetCursor(nint.Zero);
                        return (nint)1;
                    }
                    break;

                case WmMouseWheel:
                    if (IsObjectDragging || IsTreeDragging) return nint.Zero;
                    int wheelDelta = unchecked(
                        (short)((wParam.ToInt64() >> 16) & 0xFFFF));

                    if (IsPlayInspecting)
                    {
                        _inspectionCamera.ChangeSpeed(wheelDelta);
                    }
                    else if (IsPlaying)
                    {
                        if (!TryChangeScopeZoom(wheelDelta))
                        {
                            _orbit?.Zoom(wheelDelta);
                        }
                    }
                    else if (!IsStarting)
                    {
                        _camera.ChangeSpeed(wheelDelta);
                    }
                    CameraChanged?.Invoke(IsPlaying ? ActivePlayCamera.Pose : _camera.Pose);

                    return nint.Zero;

                case WmKeyDown:
                case WmSysKeyDown:
                    if ((int)wParam == KeyS &&
                        (GetKeyState(KeyControl) & 0x8000) != 0)
                    {
                        if ((lParam.ToInt64() & (1L << 30)) == 0)
                        {
                            ObjectSaveRequested?.Invoke();
                        }

                        return nint.Zero;
                    }

                    if (_groundCoverPainting && (int)wParam == 0x1B)
                    {
                        EndGroundCoverPaint();
                        return nint.Zero;
                    }

                    if (HandleActorKey((int)wParam, lParam) ||
                        HandleTreeKey((int)wParam, lParam) ||
                        HandleObjectKey((int)wParam, lParam))
                    {
                        return nint.Zero;
                    }

                    if (IsPlaying && (int)wParam is 0x78 or 0x79)
                    {
                        if ((lParam.ToInt64() & (1L << 30)) == 0)
                        {
                            if ((int)wParam == 0x78) Dispatcher.UIThread.Post(ShowGraphics);
                            else Dispatcher.UIThread.Post(ToggleDiagnostics);
                        }
                        return nint.Zero;
                    }

                    if ((int)wParam == KeyF8 && IsPlaying)
                    {
                        if (!IsGameClient &&
                            (lParam.ToInt64() & (1L << 30)) == 0)
                        {
                            TogglePlayInspection();
                        }

                        return nint.Zero;
                    }

                    if ((int)wParam == KeyC && IsPlaying)
                    {
                        bool firstPress =
                            (lParam.ToInt64() & (1L << 30)) == 0;

                        if (firstPress &&
                            !IsStarting &&
                            !IsCharacterEditing &&
                            !IsPlayInspecting)
                        {
                            _walkToggle = !_walkToggle;
                        }

                        return nint.Zero;
                    }

                    if ((int)wParam == 0x1B && (IsPlaying || IsStarting))
                    {
                        StopPlay();
                        return nint.Zero;
                    }

                    if ((int)wParam == KeyH && IsPlaying && !IsCharacterEditing)
                    {
                        if (!IsPlayInspecting && (lParam.ToInt64() & (1L << 30)) == 0 && _pressedKeys.Add(KeyH))
                            SetCharacterWeaponInHands(!CharacterWeaponRequestedHeld);
                        return nint.Zero;
                    }

                    if (IsPlaying && !IsCharacterEditing && !IsPlayInspecting && ((int)wParam is KeyQ or KeyE))
                    {
                        _pressedKeys.Add((int)wParam);
                        return nint.Zero;
                    }

                    if (IsMovementKey((int)wParam) && ((int)wParam != KeyAlt || IsPlaying))
                    {
                        bool firstPress = _pressedKeys.Add((int)wParam);
                        if (IsPlaying && !IsCharacterEditing && !IsPlayInspecting && firstPress
                            && (lParam.ToInt64() & (1L << 30)) == 0)
                        {
                            if ((int)wParam == KeySpace)
                            {
                                _jumpRequested = true;
                            }

                            if ((int)wParam == KeyControl)
                            {
                                _toggleCrouchRequested = true;
                            }
                        }
                        return nint.Zero;
                    }

                    break;

                case WmKeyUp:
                case WmSysKeyUp:
                    if (((int)wParam is KeyQ or KeyE) && _pressedKeys.Remove((int)wParam))
                    {
                        return nint.Zero;
                    }

                    if ((int)wParam == KeyH)
                    {
                        _pressedKeys.Remove(KeyH);
                        return nint.Zero;
                    }
                    if (IsMovementKey((int)wParam) && ((int)wParam != KeyAlt || IsPlaying))
                    {
                        _pressedKeys.Remove((int)wParam);
                        return nint.Zero;
                    }

                    break;

                case WmKillFocus:
                    EndGroundCoverPaint();
                    EndTerrainPaint();
                    CancelObjectDrag();
                    CancelActorDrag();
                    CancelTreeDrag();
                    ReleasePlayMouse(false);
                    _pressedKeys.Clear();
                    ReleasePlayerInput();

                    if (_rotating)
                    {
                        _rotating = false;
                        ReleaseCapture();
                    }

                    break;

                case WmSetFocus:
                    _pressedKeys.Clear();
                    break;
            }

            return CallWindowProc(
                _previousProcedure,
                window,
                message,
                wParam,
                lParam);
        }

        private void HandleMouseMove(nint lParam)
        {
            if (IsPlaying && !IsCharacterEditing) return; // Play consumes relative raw mouse input.
            int x = ReadX(lParam);
            int y = ReadY(lParam);

            if (_rotating)
            {
                if (IsCharacterEditing && _orbit != null) _orbit.Rotate(x - _mouseX, y - _mouseY);
                else if (!IsStarting) _camera.Rotate(x - _mouseX, y - _mouseY);
            }

            _mouseX = x;
            _mouseY = y;
        }

        private static bool IsMovementKey(int key)
        {
            return key == KeyW ||
                   key == KeyA ||
                   key == KeyS ||
                   key == KeyD ||
                   key == KeySpace ||
                   key == KeyControl ||
                   key == KeyShift;
        }

        private static int ReadX(nint lParam)
        {
            return unchecked((short)(
                lParam.ToInt64() & 0xFFFF));
        }

        private static int ReadY(nint lParam)
        {
            return unchecked((short)(
                (lParam.ToInt64() >> 16) & 0xFFFF));
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [UnmanagedFunctionPointer(CallingConvention.Winapi)]
        private delegate nint WindowProcedure(
            nint window,
            uint message,
            nint wParam,
            nint lParam);

        [DllImport(
            "user32.dll",
            EntryPoint = "CreateWindowExW",
            CharSet = CharSet.Unicode,
            SetLastError = true)]
        private static extern nint CreateWindowEx(
            uint extendedStyle,
            string className,
            string windowName,
            uint style,
            int x,
            int y,
            int width,
            int height,
            nint parent,
            nint menu,
            nint instance,
            nint parameter);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyWindow(nint window);

        [DllImport(
            "user32.dll",
            EntryPoint = "SetWindowLongPtrW",
            SetLastError = true)]
        private static extern nint SetWindowLongPtr(
            nint window,
            int index,
            nint value);

        [DllImport(
            "user32.dll",
            EntryPoint = "CallWindowProcW")]
        private static extern nint CallWindowProc(
            nint previousProcedure,
            nint window,
            uint message,
            nint wParam,
            nint lParam);

        [DllImport("user32.dll")]
        private static extern nint SetFocus(nint window);

        [DllImport("user32.dll")]
        private static extern nint SetCapture(nint window);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetClientRect(
            nint window,
            out NativeRect rect);
    }
}
