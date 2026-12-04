using Runtime.UI.Inventory;
using ZoneReborn.World.Characters.Locomotion;
using ZoneReborn.World.Items;
using ZoneReborn.World.Items.Inventory;

namespace Runtime.Viewport
{
    public sealed partial class DxViewportHost
    {
        private sealed record PendingWeaponReload(
            PlayerInventory Inventory,
            CharacterWeaponController Controller,
            Guid WeaponId,
            InventoryCommand Command);

        private PendingWeaponReload? _pendingWeaponReload;

        public bool IsWeaponReloading { get; private set; }

        public float WeaponReloadProgress =>
            _pendingWeaponReload?.Controller
                .ReloadAnimationProgress ?? 0f;

        private void TryBeginWeaponReload()
        {
            if (!IsPlaying ||
                IsStarting ||
                IsInventoryOpen ||
                IsCharacterEditing ||
                IsPlayInspecting ||
                _inventory == null ||
                _player == null ||
                _playerStats?.IsAlive != true)
            {
                return;
            }

            if (IsUsingItem ||
                IsEquipmentChanging ||
                IsWeaponReloading ||
                _quickEquipmentTask != null)
            {
                return;
            }

            CharacterWeaponController controller =
                _player.Weapon;

            if (controller.State !=
                CharacterWeaponState.Held)
            {
                ShowItemUseNotice(
                    "Оружие должно находиться в руках.");

                return;
            }

            if (!_player.Grounded ||
                _jumpRequested ||
                _fireHeld)
            {
                return;
            }

            if (_activeInventoryWeaponId is not Guid weaponId)
            {
                return;
            }

            ItemInstance? weapon =
                _inventory.Find(weaponId);

            if (weapon == null ||
                !_inventory.IsEquippedModularWeapon(weaponId))
            {
                return;
            }

            ItemDefinition definition =
                _inventory.GetDefinition(weapon.TypeId);

            if (definition.Class != ItemClass.Weapon ||
                !definition.IsEnabled)
            {
                return;
            }

            InventoryCommand command;

            if (definition.ReadInt("BuiltinMagazine") is > 0)
            {
                ItemInstance? ammo =
                    _inventory.FindBuiltinReloadAmmo(weaponId);

                if (ammo == null)
                {
                    ShowItemUseNotice(
                        "Магазин заполнен или нет подходящих патронов.");

                    return;
                }

                command = new InventoryCommand(
                    1,
                    _inventory.Revision,
                    "loadMagazine",
                    ammo.InstanceId,
                    weaponId,
                    -1,
                    -1,
                    ammo.Quantity,
                    false);
            }
            else
            {
                ItemInstance? magazine =
                    _inventory.FindReloadMagazine(weaponId);

                if (magazine == null)
                {
                    var currentMagazine =
                        _inventory.GetMagazineView(weapon);

                    if (currentMagazine != null &&
                        currentMagazine.Capacity > 0 &&
                        currentMagazine.Count >=
                        currentMagazine.Capacity)
                    {
                        ShowItemUseNotice(
                            "Магазин уже полностью заряжен.");
                    }
                    else if (currentMagazine?.Count is > 0)
                    {
                        ShowItemUseNotice(
                            "Нет более заряженного магазина.");
                    }
                    else
                    {
                        ShowItemUseNotice(
                            "Нет подходящего заряженного магазина.");
                    }

                    return;
                }

                command = new InventoryCommand(
                    1,
                    _inventory.Revision,
                    "replaceWeaponMagazine",
                    magazine.InstanceId,
                    weaponId,
                    (int)WeaponModuleKind.Magazine,
                    -1,
                    0,
                    false);
            }

            string animationName =
                definition.ReadText(
                    "reload_weapon_animation");

            if (animationName.StartsWith(
                    "script:",
                    StringComparison.OrdinalIgnoreCase))
            {
                ShowItemUseNotice(
                    "Сценарий перезарядки ещё не подключён.");

                return;
            }

            float reloadSpeed = (float)Math.Clamp(
                1d + (definition.ReadNumber(
                    "reload_speed_mod") ?? 0d),
                0.1d,
                5d);

            if (!controller.TryStartReloadAnimation(
                    animationName,
                    reloadSpeed))
            {
                ShowItemUseNotice(
                    $"Анимация не найдена: {animationName}");

                return;
            }

            _pendingWeaponReload =
                new PendingWeaponReload(
                    _inventory,
                    controller,
                    weaponId,
                    command);

            IsWeaponReloading = true;
        }

        private void UpdateWeaponReload()
        {
            PendingWeaponReload? pending =
                _pendingWeaponReload;

            if (pending == null)
            {
                return;
            }

            if (!IsPlaying ||
                IsStarting ||
                IsInventoryOpen ||
                IsCharacterEditing ||
                IsPlayInspecting ||
                _player == null ||
                _playerStats?.IsAlive != true ||
                !_player.Grounded ||
                _jumpRequested ||
                !ReferenceEquals(
                    _inventory,
                    pending.Inventory) ||
                !ReferenceEquals(
                    _player.Weapon,
                    pending.Controller) ||
                _activeInventoryWeaponId != pending.WeaponId ||
                pending.Inventory.Revision !=
                    pending.Command.Revision ||
                pending.Controller.State !=
                    CharacterWeaponState.Held ||
                !pending.Controller.HasReloadAnimation)
            {
                CancelWeaponReload(
                    "Перезарядка прервана.");

                return;
            }

            if (!pending.Controller.IsReloadAnimationComplete)
            {
                return;
            }

            pending.Controller.StopReloadAnimation();

            _pendingWeaponReload = null;

            _quickWeaponToDraw = null;

            _quickEquipmentTask =
                ExecuteInventoryCommand(
                    pending.Inventory,
                    pending.Command,
                    fromQuickSlot: true);
        }

        private void CancelWeaponReload(
            string message = "")
        {
            PendingWeaponReload? pending =
                _pendingWeaponReload;

            if (pending == null)
            {
                return;
            }

            pending.Controller.StopReloadAnimation();

            _pendingWeaponReload = null;

            IsWeaponReloading = false;

            if (!string.IsNullOrWhiteSpace(message))
            {
                ShowItemUseNotice(message);
            }
        }
    }
}
