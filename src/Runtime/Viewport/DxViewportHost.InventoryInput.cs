using System.Runtime.InteropServices;

namespace Runtime.Viewport
{
    public sealed partial class DxViewportHost
    {
        private const int KeyInventory = 0x49;
        private const int KeyEscape = 0x1B;

        private bool _inventoryOpen;
        private bool _inventoryEscapeHeld;

        public bool IsInventoryOpen =>
            _inventoryOpen;

        public event Action<bool>?
            InventoryVisibilityChanged;

        public void SetInventoryOpen(bool open)
        {
            if (open &&
                (!IsPlaying ||
                 IsStarting ||
                 IsCharacterEditing ||
                 IsPlayInspecting ||
                 _inventory == null))
            {
                return;
            }

            if (_inventoryOpen == open)
            {
                return;
            }

            _renderer?.TakeInventoryCloseRequest();

            _inventoryOpen = open;

            _pressedKeys.Clear();

            ReleasePlayerInput();

            if (open)
            {
                ReleasePlayMouse(true);

                SetCursor(
                    LoadCursor(
                        nint.Zero,
                        (nint)32512));
            }
            else
            {
                _renderer?.SetInventorySnapshot(
                    null,
                    string.Empty,
                    0f);

                if (_windowHandle != nint.Zero)
                {
                    SetFocus(_windowHandle);
                }
            }

            InventoryVisibilityChanged?.Invoke(open);
        }

        private void PublishInventoryUi()
        {
            if (_renderer == null)
            {
                return;
            }

            if (_renderer.TakeInventoryCloseRequest() &&
                _inventoryOpen)
            {
                SetInventoryOpen(false);
            }

            _renderer.SetInventorySnapshot(
                _inventoryOpen
                    ? _inventory
                    : null,
                PlayerName,
                _playerStats?.MaxWeight ?? 0f);
        }

        private void ReleaseInventoryWindow()
        {
            bool wasOpen = _inventoryOpen;

            _inventoryOpen = false;
            _inventoryEscapeHeld = false;

            _renderer?.ClearInventory();

            if (wasOpen)
            {
                InventoryVisibilityChanged?.Invoke(
                    false);
            }
        }

        private bool HandleInventoryInput(
            nint window,
            uint message,
            nint wParam,
            nint lParam)
        {
            int key = (int)wParam;

            if (message is WmKeyUp or WmSysKeyUp)
            {
                if (key == KeyEscape &&
                    _inventoryEscapeHeld)
                {
                    _inventoryEscapeHeld = false;

                    return true;
                }

                if (key == KeyInventory && IsPlaying)
                {
                    return true;
                }
            }

            if (message == WmKeyDown)
            {
                bool firstPress =
                    (lParam.ToInt64() &
                     (1L << 30)) == 0;

                if (key == KeyInventory &&
                    IsPlaying &&
                    !IsCharacterEditing &&
                    !IsPlayInspecting)
                {
                    if (firstPress)
                    {
                        SetInventoryOpen(
                            !_inventoryOpen);
                    }

                    return true;
                }

                if (key == KeyEscape)
                {
                    if (_inventoryEscapeHeld)
                    {
                        return true;
                    }

                    if (_inventoryOpen)
                    {
                        _inventoryEscapeHeld = true;

                        SetInventoryOpen(false);

                        return true;
                    }
                }
            }

            if (!_inventoryOpen)
            {
                return false;
            }

            switch (message)
            {
                case WmKeyDown:
                case WmKeyUp:
                    return true;

                case WmSysKeyDown:
                case WmSysKeyUp:
                    return key != 0x73;

                case WmSetCursor:
                    SetCursor(
                        LoadCursor(
                            nint.Zero,
                            (nint)32512));

                    return true;

                case WmLeftDown:
                case WmLeftUp:
                case WmRightDown:
                case WmRightUp:
                case WmMouseMove:
                case WmMouseWheel:
                    ForwardInventoryMouse(
                        window,
                        message,
                        wParam,
                        lParam);

                    return true;

                default:
                    return false;
            }
        }

        private void ForwardInventoryMouse(
            nint window,
            uint message,
            nint wParam,
            nint lParam)
        {
            int x = ReadX(lParam);
            int y = ReadY(lParam);

            int delta = 0;

            int buttons =
                (int)(wParam.ToInt64() & 0xFFFF);

            if (message == WmMouseWheel)
            {
                var point = new NativePoint
                {
                    X = x,
                    Y = y
                };

                if (!InventoryScreenToClient(
                        window,
                        ref point))
                {
                    return;
                }

                x = point.X;
                y = point.Y;

                delta = unchecked(
                    (short)(
                        (wParam.ToInt64() >> 16) &
                        0xFFFF));
            }

            if (message is WmLeftDown or WmRightDown)
            {
                SetFocus(window);
            }

            _renderer?.SendInventoryMouse(
                message,
                x,
                y,
                delta,
                buttons);
        }

        [DllImport(
            "user32.dll",
            EntryPoint = "ScreenToClient")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool InventoryScreenToClient(
            nint window,
            ref NativePoint point);
    }
}
