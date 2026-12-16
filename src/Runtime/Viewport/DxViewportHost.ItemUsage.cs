using Runtime.UI.Inventory;
using ZoneReborn.World.Items;
using ZoneReborn.World.Items.Inventory;
using ZoneReborn.World.Items.Usage;

namespace Runtime.Viewport
{
    public sealed partial class DxViewportHost
    {
        private sealed class PendingItemUse
        {
            public required PlayerInventory Inventory { get; init; }

            public required ItemInstance Item { get; init; }

            public required ItemUseDefinition Definition { get; init; }

            public required string Name { get; init; }

            public float Elapsed { get; set; }

            public float LastHealth { get; set; }
        }

        private PendingItemUse? _pendingItemUse;

        private Task<InventoryCommandResult>? _quickEquipmentTask;

        private Guid? _quickWeaponToDraw;

        private string _itemUseNotice = string.Empty;

        private float _itemUseNoticeRemaining;

        public bool IsUsingItem => _pendingItemUse != null;

        public bool IsItemMovementBlocked =>
            _pendingItemUse?.Definition.BlocksMovement == true;

        public float ItemUseProgress =>
            _pendingItemUse is { } pending
                ? Math.Clamp(
                    pending.Elapsed /
                    Math.Max(0.001f, pending.Definition.Duration),
                    0f,
                    1f)
                : 0f;

        private bool TryBeginItemUse(
            Guid instanceId,
            out string error)
        {
            error = string.Empty;

            if (!IsPlaying ||
                IsStarting ||
                IsCharacterEditing ||
                IsPlayInspecting ||
                _inventory == null ||
                _playerStats?.IsAlive != true ||
                _player == null)
            {
                error = "Использование предметов недоступно.";

                return false;
            }

            if (IsUsingItem ||
                IsEquipmentChanging ||
                IsWeaponReloading)
            {
                error = "Другое действие уже выполняется.";

                return false;
            }

            if (!_player.Grounded ||
                _jumpRequested ||
                _fireHeld)
            {
                error = "Сейчас предмет нельзя использовать.";

                return false;
            }

            ItemInstance? item =
                _inventory.Find(instanceId);

            if (item == null ||
                !_inventory.CanConsume(item))
            {
                error = "Предмет нельзя использовать.";

                return false;
            }

            ItemDefinition definition =
                _inventory.GetDefinition(item.TypeId);

            ItemUseDefinition? usage =
                ItemUseDefinition.Read(definition);

            if (usage == null)
            {
                error = "Использование предмета не поддерживается.";

                return false;
            }

            if (usage.Food > 0f &&
                _playerStats.Satiety > 0.9f)
            {
                error = "Персонаж не голоден.";

                return false;
            }

            if (usage.Water > 0f &&
                _playerStats.Hydration > 0.9f)
            {
                error = "Персонаж не испытывает жажды.";

                return false;
            }

            _pendingItemUse = new PendingItemUse
            {
                Inventory = _inventory,
                Item = item,
                Definition = usage,
                Name = definition.Name,
                LastHealth = _playerStats.HitPoints
            };

            _aimHeld = false;
            _fireHeld = false;

            _itemUseNotice = string.Empty;
            _itemUseNoticeRemaining = 0f;

            return true;
        }

        private void SelectEquippedWeapon(
            EquipmentSlot slot)
        {
            if (_inventory == null ||
                _player == null ||
                _playerStats?.IsAlive != true ||
                IsInventoryOpen ||
                IsWeaponReloading ||
                IsUsingItem ||
                IsEquipmentChanging ||
                _quickEquipmentTask != null)
            {
                return;
            }

            ItemInstance? item =
                _inventory.GetEquipped(slot);

            if (item == null)
            {
                return;
            }

            ItemDefinition definition =
                _inventory.GetDefinition(item.TypeId);

            if (!definition.IsEnabled ||
                definition.Class != ItemClass.Weapon)
            {
                return;
            }

            if (_activeInventoryWeaponId ==
                item.InstanceId)
            {
                SetCharacterWeaponInHands(true);

                return;
            }

            StartQuickEquipment(
                item,
                "selectWeapon",
                drawWeapon: true);
        }

        private void UpdateItemUsage(float deltaTime)
        {
            if (_itemUseNoticeRemaining > 0f)
            {
                _itemUseNoticeRemaining -= deltaTime;

                if (_itemUseNoticeRemaining <= 0f)
                {
                    _itemUseNotice = string.Empty;
                }
            }

            UpdateWeaponReload();
            UpdateQuickEquipment();

            PendingItemUse? pending =
                _pendingItemUse;

            if (pending == null)
            {
                return;
            }

            var stats = _playerStats;

            if (!IsPlaying ||
                IsCharacterEditing ||
                IsPlayInspecting ||
                stats?.IsAlive != true ||
                _player == null ||
                !ReferenceEquals(_inventory, pending.Inventory) ||
                !pending.Inventory.CanConsume(pending.Item))
            {
                CancelItemUse(
                    "Использование предмета отменено.");

                return;
            }

            bool moving =
                IsPressed(KeyW) ||
                IsPressed(KeyA) ||
                IsPressed(KeyS) ||
                IsPressed(KeyD);

            bool sprintRequested =
                moving && IsPressed(KeyShift);

            if (_jumpRequested ||
                _fireHeld ||
                _aimHeld ||
                sprintRequested ||
                !_player.Grounded ||
                stats.HitPoints < pending.LastHealth)
            {
                CancelItemUse(
                    "Использование предмета прервано.");

                return;
            }

            pending.LastHealth = stats.HitPoints;

            pending.Elapsed += deltaTime;

            if (pending.Elapsed <
                pending.Definition.Duration)
            {
                return;
            }

            CompleteItemUse(pending);
        }

        private void CompleteItemUse(
            PendingItemUse pending)
        {
            var stats = _playerStats;

            if (stats?.IsAlive != true ||
                !ReferenceEquals(_inventory, pending.Inventory))
            {
                CancelItemUse();

                return;
            }

            if (!pending.Inventory.TryConsume(pending.Item))
            {
                CancelItemUse(
                    "Предмет больше недоступен.");

                return;
            }

            _pendingItemUse = null;

            ItemUseDefinition definition =
                pending.Definition;

            if (definition.Healing > 0f)
            {
                stats.Heal(definition.Healing);
            }

            if (definition.Food > 0f)
            {
                stats.RestoreSatiety(definition.Food);
            }

            if (definition.Water > 0f)
            {
                stats.RestoreHydration(definition.Water);
            }

            var unsupported = new List<int>();

            foreach (ItemUseEffect effect in definition.Effects)
            {
                if (Random.Shared.NextSingle() >= effect.Chance)
                {
                    continue;
                }

                if (!stats.ConsumableEffects.Apply(
                        stats,
                        effect.EffectId,
                        effect.Power))
                {
                    unsupported.Add(effect.EffectId);
                }
            }

            string message =
                $"Использовано: {pending.Name}";

            if (unsupported.Count > 0)
            {
                message +=
                    $". Неподдерживаемые эффекты: " +
                    string.Join(", ", unsupported.Distinct());
            }

            ShowItemUseNotice(message);
        }

        private void CancelItemUse(
            string message = "")
        {
            if (_pendingItemUse == null)
            {
                return;
            }

            _pendingItemUse = null;

            if (message.Length > 0)
            {
                ShowItemUseNotice(message);
            }
        }

        private void ShowItemUseNotice(
            string message)
        {
            _itemUseNotice = message;

            _itemUseNoticeRemaining = 4f;
        }

        private void UseQuickSlot(int index)
        {
            if (_inventory == null ||
                _playerStats?.IsAlive != true ||
                _player == null)
            {
                return;
            }

            if (IsUsingItem ||
                IsEquipmentChanging ||
                IsWeaponReloading)
            {
                ShowItemUseNotice(
                    "Другое действие уже выполняется.");

                return;
            }

            ItemInstance? item =
                _inventory.GetQuickSlot(index);

            if (item == null)
            {
                return;
            }

            ItemDefinition definition =
                _inventory.GetDefinition(item.TypeId);

            if (!definition.IsEnabled)
            {
                ShowItemUseNotice(
                    "Предмет отключён.");

                return;
            }

            if (ItemUseDefinition.Read(definition) != null)
            {
                if (!TryBeginItemUse(
                        item.InstanceId,
                        out string error))
                {
                    ShowItemUseNotice(error);
                }

                return;
            }

            bool equipped =
                _inventory.IsEquipped(item.InstanceId);

            if (definition.Class == ItemClass.Weapon)
            {
                if (equipped &&
                    _activeInventoryWeaponId == item.InstanceId)
                {
                    SetCharacterWeaponInHands(
                        !_player.Weapon.RequestedHeld);

                    return;
                }

                StartQuickEquipment(
                    item,
                    equipped ? "selectWeapon" : "autoEquip",
                    drawWeapon: true);

                return;
            }

            if (definition.Class == ItemClass.Cloth)
            {
                if (equipped)
                {
                    EquipmentSlot slot = _inventory.Equipment
                        .First(pair =>
                            pair.Value.InstanceId == item.InstanceId)
                        .Key;

                    StartQuickEquipment(
                        item,
                        "unequip",
                        drawWeapon: false,
                        slot: (int)slot);
                }
                else
                {
                    StartQuickEquipment(
                        item,
                        "autoEquip",
                        drawWeapon: false);
                }

                return;
            }

            ShowItemUseNotice(
                "Действие этого предмета ещё не реализовано.");
        }

        private void StartQuickEquipment(
            ItemInstance item,
            string action,
            bool drawWeapon,
            int slot = -1)
        {
            if (_inventory == null ||
                _quickEquipmentTask != null)
            {
                return;
            }

            var command = new InventoryCommand(
                1,
                _inventory.Revision,
                action,
                item.InstanceId,
                null,
                slot,
                -1,
                0,
                false);

            _quickWeaponToDraw = drawWeapon
                ? item.InstanceId
                : null;

            _quickEquipmentTask =
                ExecuteInventoryCommand(
                    _inventory,
                    command,
                    fromQuickSlot: true);
        }

        private void UpdateQuickEquipment()
        {
            if (_quickEquipmentTask is not
                { IsCompleted: true } completed)
            {
                return;
            }

            _quickEquipmentTask = null;

            Guid? weaponId = _quickWeaponToDraw;

            _quickWeaponToDraw = null;

            bool wasReloading =
                IsWeaponReloading;

            IsWeaponReloading = false;

            try
            {
                InventoryCommandResult result =
                    completed.GetAwaiter().GetResult();

                if (!result.Ok)
                {
                    ShowItemUseNotice(result.Message);

                    return;
                }

                if (wasReloading)
                {
                    ShowItemUseNotice(
                        "Оружие перезаряжено.");

                    return;
                }

                if (weaponId.HasValue &&
                    _activeInventoryWeaponId == weaponId &&
                    _playerStats?.IsAlive == true)
                {
                    SetCharacterWeaponInHands(true);
                }
            }
            catch (Exception exception)
            {
                ShowItemUseNotice(exception.Message);
            }
        }

        private bool HandleItemUsageInput(
            uint message,
            nint wParam,
            nint lParam)
        {
            if (!IsPlaying ||
                IsStarting ||
                IsCharacterEditing ||
                IsPlayInspecting ||
                _inventory == null)
            {
                return false;
            }

            int key = (int)wParam;

            if (message == WmKillFocus)
            {
                CancelWeaponReload(
                    "Перезарядка отменена.");

                CancelItemUse(
                    "Использование предмета отменено.");

                return false;
            }

            if (message is not (WmKeyDown or WmKeyUp))
            {
                return false;
            }

            bool firstPress =
                (lParam.ToInt64() & (1L << 30)) == 0;

            if (key == 0x58 && IsWeaponReloading)
            {
                if (message == WmKeyDown && firstPress)
                {
                    CancelWeaponReload(
                        "Перезарядка отменена.");
                }

                return true;
            }

            if (key == 0x58 && IsUsingItem)
            {
                if (message == WmKeyDown && firstPress)
                {
                    CancelItemUse(
                        "Использование предмета отменено.");
                }

                return true;
            }

            if (IsInventoryOpen)
            {
                return false;
            }

            bool pressed =
                message == WmKeyDown && firstPress;

            switch (key)
            {
                case 0x52:
                    if (pressed)
                    {
                        TryBeginWeaponReload();
                    }

                    return true;

                case 0x31:
                    if (pressed)
                    {
                        SelectEquippedWeapon(
                            EquipmentSlot.PrimaryWeapon);
                    }

                    return true;

                case 0x32:
                    if (pressed)
                    {
                        SelectEquippedWeapon(
                            EquipmentSlot.SecondaryPrimaryWeapon);
                    }

                    return true;

                case 0x33:
                    if (pressed)
                    {
                        SelectEquippedWeapon(
                            EquipmentSlot.SecondaryWeapon);
                    }

                    return true;

                case 0x34:
                case 0x42:
                    return true;
            }

            int quickIndex = key switch
            {
                0x35 => 0,
                0x36 => 1,
                0x37 => 2,
                0x38 => 3,
                0x39 => 4,
                0x30 => 5,
                _ => -1
            };

            if (quickIndex >= 0)
            {
                if (pressed)
                {
                    UseQuickSlot(quickIndex);
                }

                return true;
            }

            return false;
        }

        private InventoryUsageView ReadItemUsageView()
        {
            bool reloading =
                _pendingWeaponReload != null;

            string actionName = reloading
                ? "Перезарядка оружия"
                : _pendingItemUse?.Name ?? string.Empty;

            float progress = reloading
                ? WeaponReloadProgress
                : ItemUseProgress;

            return new InventoryUsageView(
                IsInventoryOpen,
                IsUsingItem || reloading,
                actionName,
                (int)Math.Clamp(
                    progress * 100f,
                    0f,
                    100f),
                _itemUseNotice,
                EquipmentOpen: IsInventoryOpen && _equipmentOpen);
        }

        private void ReleaseItemUsage()
        {
            CancelWeaponReload();

            IsWeaponReloading = false;

            _pendingItemUse = null;

            _quickEquipmentTask = null;
            _quickWeaponToDraw = null;

            _itemUseNotice = string.Empty;
            _itemUseNoticeRemaining = 0f;
        }
    }
}
