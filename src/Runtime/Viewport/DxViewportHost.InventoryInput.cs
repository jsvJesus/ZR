using Runtime.UI.Widgets;
using System.Runtime.InteropServices;

namespace Runtime.Viewport
{
    public sealed partial class DxViewportHost
    {
        private const int KeyInventory = 0x49;
        private const int KeyEquipment = 0x55;
        private const int KeyAchievements = 0x4F;
        private const int KeyCharacteristics = 0x50;
        private const int KeyEscape = 0x1B;

        private const uint WmInventoryDoubleClick =
            0x0203;

        private readonly WidgetManager _widgets = new();
        private GameWidget Bag { get; }
        private GameWidget Gear { get; }
        private GameWidget LootPanel { get; }
        private string _equipmentTab = "equipment";
        private bool _inventoryEscapeHeld;
        private bool _inventoryPointerCaptured;

        public bool IsInventoryOpen => Bag.IsOpen;
        public bool HasInteractiveWidgets => _widgets.HasInteractiveWidgets;

        public event Action<bool>?
            InventoryVisibilityChanged;

        public void SetInventoryOpen(bool open) => ChangeWidget(Bag, open);

        private void ChangeWidget(GameWidget widget, bool open, string tab = "equipment")
        {
            if (open && (!IsPlaying || IsStarting || IsCharacterEditing ||
                         IsPlayInspecting || _inventory == null))
                return;

            bool wasInteractive = HasInteractiveWidgets;
            bool wasOpen = widget.IsOpen;
            if (widget.IsOpen != open)
                _widgets.Toggle(widget);
            else if (open)
                _widgets.BringToFront(widget);

            bool tabChanged = widget == Gear && _equipmentTab != tab;
            if (tabChanged)
                _equipmentTab = tab;

            if (wasOpen != widget.IsOpen && widget == Bag)
            {
                if (!open)
                {
                    _openedLoot = null;
                    _widgets.Close(LootPanel);
                }
                InventoryVisibilityChanged?.Invoke(open);
            }

            if (wasOpen != widget.IsOpen || tabChanged)
            {
                ReleaseInventoryPointer();
                if (HasInteractiveWidgets)
                    _renderer?.CancelInventoryInteraction();
            }

            if (wasInteractive == HasInteractiveWidgets)
                return;

            if (!HasInteractiveWidgets)
            {
                RestoreGameInput();
                return;
            }

            _pressedKeys.Clear();
            ReleasePlayerInput();
            ReleasePlayMouse(true);
            SetCursor(LoadCursor(nint.Zero, (nint)32512));
        }

        private void CloseInteractiveWidgets()
        {
            if (!HasInteractiveWidgets)
                return;

            bool bagWasOpen = IsInventoryOpen;
            _widgets.CloseAll();
            _openedLoot = null;
            _equipmentTab = "equipment";
            ReleaseInventoryPointer();
            RestoreGameInput();
            if (bagWasOpen)
                InventoryVisibilityChanged?.Invoke(false);
        }

        private void RestoreGameInput()
        {
            _pressedKeys.Clear();
            ReleasePlayerInput();
            CancelEquipmentChange();
            _renderer?.CloseInventoryWindow();
            UpdatePlayMouseCapture();
        }

        private void HandleWidgetEvent(WidgetEvent change)
        {
            if (change.Action == "layout")
            {
                _widgets.UpdateLayout(change.Id, change.X, change.Y, change.Width, change.Height);
                return;
            }

            var widget = _widgets.Find(change.Id);
            if (widget == null || !widget.IsOpen)
                return;

            if (change.Action == "close")
                ChangeWidget(widget == LootPanel ? Bag : widget, false);
            else if (change.Action == "front")
                _widgets.BringToFront(widget);
            else if (widget == Gear && change.Action is
                     "equipment" or "achievements" or "characteristics" or "customization")
                ChangeWidget(Gear, true, change.Action);
        }

        private void PublishInventoryUi()
        {
            if (_renderer is null)
            {
                return;
            }

            while (_renderer.TakeWidgetEvent() is { } change)
                HandleWidgetEvent(change);

            if (LootPanel.IsOpen != (_openedLoot != null && IsInventoryOpen))
                _widgets.Toggle(LootPanel);

            _renderer.Widgets = _widgets;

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

            _renderer.InventoryUsage = ReadItemUsageView();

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
            bool wasOpen = IsInventoryOpen;
            _widgets.CloseAll();
            _equipmentTab = "equipment";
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

            if (message == WmKillFocus)
                _inventoryEscapeHeld = false;

            bool widgetShortcut =
                (key is KeyInventory or KeyEquipment or KeyAchievements or KeyCharacteristics) &&
                IsPlaying && !IsCharacterEditing && !IsPlayInspecting;

            if (message is WmKeyUp or WmSysKeyUp)
            {
                if (key == KeyEscape &&
                    _inventoryEscapeHeld)
                {
                    _inventoryEscapeHeld = false;

                    return true;
                }

                if (widgetShortcut)
                {
                    return true;
                }
            }

            if (message == WmKeyDown)
            {
                bool firstPress =
                    (lParam.ToInt64() &
                     (1L << 30)) == 0;

                if (HasInteractiveWidgets && key == 0x52) // R
                {
                    if (firstPress)
                        _renderer?.RotateInventoryItem();
                    return true;
                }

                if (widgetShortcut)
                {
                    if (firstPress)
                    {
                        if (key == KeyInventory)
                            SetInventoryOpen(!IsInventoryOpen);
                        else
                        {
                            string tab = key switch
                            {
                                KeyAchievements => "achievements",
                                KeyCharacteristics => "characteristics",
                                _ => "equipment"
                            };
                            bool open = key != KeyEquipment || !Gear.IsOpen || _equipmentTab != tab;
                            ChangeWidget(Gear, open, tab);
                        }
                    }

                    return true;
                }

                if (key == KeyEscape)
                {
                    if (_inventoryEscapeHeld)
                    {
                        return true;
                    }

                    if (HasInteractiveWidgets)
                    {
                        _inventoryEscapeHeld = true;
                        if (_inventoryPointerCaptured)
                        {
                            ReleaseInventoryPointer();
                            _renderer?.CancelInventoryInteraction();
                            return true;
                        }

                        CloseInteractiveWidgets();

                        return true;
                    }
                }
            }

            if (!HasInteractiveWidgets)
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

            if (!GetClientRect(window, out var client))
                return;

            _renderer?.SendInventoryMouse(
                client.Right - client.Left,
                client.Bottom - client.Top,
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
