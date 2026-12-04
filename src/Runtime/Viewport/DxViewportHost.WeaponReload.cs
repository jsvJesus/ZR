using Runtime.UI.Inventory;
using ZoneReborn.World.Characters.Locomotion;
using ZoneReborn.World.Items;

namespace Runtime.Viewport
{
    public sealed partial class DxViewportHost
    {
        public bool IsWeaponReloading { get; private set; }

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

            if (_player.Weapon.State !=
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
                    _inventory.FindBuiltinReloadAmmo(
                        weaponId);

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
                    _inventory.FindReloadMagazine(
                        weaponId);

                if (magazine == null)
                {
                    var currentMagazine =
                        _inventory.GetMagazineView(weapon);

                    if (currentMagazine != null &&
                        currentMagazine.Capacity > 0 &&
                        currentMagazine.Count >= currentMagazine.Capacity)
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
                    "reloadWeapon",
                    weaponId,
                    null,
                    -1,
                    -1,
                    0,
                    false);
            }

            _quickWeaponToDraw = null;

            IsWeaponReloading = true;

            _quickEquipmentTask =
                ExecuteInventoryCommand(
                    _inventory,
                    command,
                    fromQuickSlot: true);
        }
    }
}
