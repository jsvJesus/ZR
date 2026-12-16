using System.Runtime.InteropServices;

namespace Runtime.Viewport
{
    public sealed partial class DxViewportHost
    {
        private const int KeyInventory = 0x49;
        private const int KeyEquipment = 0x55;
        private const int KeyEscape = 0x1B;

        private const uint WmInventoryDoubleClick =
            0x0203;

        private bool _inventoryOpen;
        private bool _equipmentOpen;
        private bool _inventoryEscapeHeld;
        private bool _inventoryPointerCaptured;

        public bool IsInventoryOpen =>
            _inventoryOpen;

        public event Action<bool>?
            InventoryVisibilityChanged;

        public void SetInventoryOpen(bool open) => SetInventoryOpen(open, equipment: false);

        private void SetInventoryOpen(bool open, bool equipment)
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
                if (open && _equipmentOpen != equipment)
                {
                    ReleaseInventoryPointer();
                    _renderer?.CancelInventoryInteraction();
                    _equipmentOpen = equipment;
                    _openedLoot = null;
                }
                return;
            }

            _renderer?.TakeInventoryCloseRequest();

            _inventoryOpen = open;
            _equipmentOpen = open && equipment;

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
                CancelEquipmentChange();
                ReleaseInventoryPointer();

                _renderer?.CloseInventoryWindow();
                _openedLoot = null;

                if (_windowHandle != nint.Zero)
                {
                    SetFocus(_windowHandle);
                }
            }

            InventoryVisibilityChanged?.Invoke(open);
        }

        private void PublishInventoryUi()
        {
            if (_renderer is null)
            {
                return;
            }

            if (_renderer.TakeInventoryCloseRequest() &&
                _inventoryOpen)
            {
                SetInventoryOpen(false);
            }

            UpdateEquipmentChange();
            RefreshInventoryAppearance();

            bool available =
                IsPlaying &&
                !IsStarting &&
                !IsCharacterEditing &&
                !IsPlayInspecting &&
                _inventory is not null &&
                _localPlayerProfile is not null;

            _renderer.InventoryCommandExecutor = available
                ? (inventory, command) =>
                    ExecuteInventoryCommand(
                        inventory,
                        command)
                : null;

            _renderer.InventoryUsage =
                ReadItemUsageView();

            _renderer.LootContainer =
                available && IsInventoryOpen
                    ? _openedLoot
                    : null;

            _renderer.SetInventorySnapshot(
                available ? _inventory : null,
                available ? _localPlayerProfile : null,
                _playerStats?.MaxWeight ?? 0f);
        }

        private void ReleaseInventoryPointer()
        {
            if (!_inventoryPointerCaptured)
            {
                return;
            }

            _inventoryPointerCaptured = false;

            ReleaseCapture();
        }

        private void ReleaseInventoryWindow()
        {
            bool wasOpen = _inventoryOpen;

            _inventoryOpen = false;
            _equipmentOpen = false;
            _inventoryEscapeHeld = false;
            _openedLoot = null;

            CancelEquipmentChange();
            ReleaseInventoryPointer();
            _renderer?.ClearInventory();

            if (wasOpen)
            {
                InventoryVisibilityChanged?.Invoke(false);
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

                if ((key == KeyInventory || key == KeyEquipment) && IsPlaying)
                {
                    return true;
                }
            }

            if (message == WmKeyDown)
            {
                bool firstPress =
                    (lParam.ToInt64() &
                     (1L << 30)) == 0;

                if (_inventoryOpen && key == 0x52) // R
                {
                    if (firstPress)
                        _renderer?.RotateInventoryItem();
                    return true;
                }

                if ((key == KeyInventory || key == KeyEquipment) &&
                    IsPlaying &&
                    !IsCharacterEditing &&
                    !IsPlayInspecting)
                {
                    if (firstPress)
                    {
                        bool equipment = key == KeyEquipment;
                        bool open = !_inventoryOpen || _equipmentOpen != equipment;
                        SetInventoryOpen(open, equipment);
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
                        if (_inventoryPointerCaptured)
                        {
                            ReleaseInventoryPointer();
                            _renderer?.CancelInventoryInteraction();
                            return true;
                        }

                        SetInventoryOpen(false);

                        return true;
                    }
                }
            }

            if (!_inventoryOpen)
            {
                return false;
            }

            if (message == WmInventoryDoubleClick)
            {
                message = WmLeftDown;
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

                case WmKillFocus:
                    ReleaseInventoryPointer();

                    _renderer?.CancelInventoryInteraction();

                    return false;

                case WmCaptureChanged:
                    if (_inventoryPointerCaptured)
                    {
                        _inventoryPointerCaptured = false;

                        _renderer?.CancelInventoryInteraction();
                    }

                    return true;

                case WmLeftDown:
                    SetFocus(window);

                    _inventoryPointerCaptured = true;

                    SetCapture(window);

                    ForwardInventoryMouse(
                        window,
                        message,
                        wParam,
                        lParam);

                    return true;

                case WmLeftUp:
                    try
                    {
                        ForwardInventoryMouse(
                            window,
                            message,
                            wParam,
                            lParam);
                    }
                    finally
                    {
                        ReleaseInventoryPointer();
                    }

                    return true;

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
