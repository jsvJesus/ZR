using ZoneReborn.World.Items.Weapons;

namespace ZoneReborn.World.Items.Inventory
{
    public sealed partial class PlayerInventory
    {
        public bool CanReplaceWeaponMagazine(
            ItemInstance weapon,
            ItemDefinition magazine)
        {
            if (!IsEquippedModularWeapon(weapon.InstanceId) ||
                weapon.Quantity != 1 ||
                !WeaponModuleRules.CanUseMagazine(
                    _database.Get(weapon.TypeId),
                    magazine))
            {
                return false;
            }

            ItemInstance? installed =
                weapon.GetWeaponModule(
                    WeaponModuleKind.Magazine);

            if (installed != null &&
                !_database.Get(installed.TypeId)
                    .ReadBool("CanDetach"))
            {
                return false;
            }

            var definitions = weapon.WeaponModules.ToDictionary(
                pair => pair.Key,
                pair => _database.Get(pair.Value.TypeId));

            definitions[WeaponModuleKind.Magazine] =
                magazine;

            return WeaponModuleRules.CanFit(
                _database.Get(weapon.TypeId),
                definitions);
        }

        public int GetBuiltinReloadCount(
            Guid weaponId,
            Guid ammoId)
        {
            ItemInstance? weapon =
                Find(weaponId);

            ItemInstance? ammo =
                Find(ammoId);

            if (weapon == null ||
                ammo == null ||
                !IsEquippedModularWeapon(weaponId) ||
                !_backpack.Contains(ammoId))
            {
                return 0;
            }

            ItemDefinition weaponDefinition =
                _database.Get(weapon.TypeId);

            if (weaponDefinition.ReadInt(
                    "BuiltinMagazine") is not > 0)
            {
                return 0;
            }

            ItemDefinition? magazineDefinition =
                WeaponMagazineRules.GetMagazineDefinition(
                    _database,
                    weapon);

            if (magazineDefinition == null ||
                !magazineDefinition.IsEnabled)
            {
                return 0;
            }

            ItemDefinition ammoDefinition =
                _database.Get(ammo.TypeId);

            if (!WeaponMagazineRules.CanLoadAmmo(
                    magazineDefinition,
                    ammoDefinition))
            {
                return 0;
            }

            if (weapon.MagazineState is { } state &&
                state.AmmoTypeId != ammo.TypeId)
            {
                return 0;
            }

            int capacity =
                WeaponMagazineRules.GetCapacity(
                    magazineDefinition,
                    ammoDefinition);

            int available = Math.Max(
                0,
                capacity - weapon.LoadedAmmoCount);

            return Math.Min(
                available,
                ammo.Quantity);
        }

        public ItemInstance? FindReloadMagazine(Guid weaponId)
        {
            ItemInstance? weapon = Find(weaponId);

            if (weapon == null ||
                !IsEquippedModularWeapon(weaponId))
            {
                return null;
            }

            ItemInstance? installed =
                weapon.GetWeaponModule(
                    WeaponModuleKind.Magazine);

            int currentCount =
                installed?.LoadedAmmoCount ?? 0;

            return Backpack
                .Where(item =>
                    item.Quantity == 1 &&
                    item.LoadedAmmoCount > currentCount &&
                    CanReplaceWeaponMagazine(
                        weapon,
                        _database.Get(item.TypeId)))
                .OrderByDescending(item =>
                    item.LoadedAmmoCount)
                .ThenByDescending(item =>
                    item.Condition ?? 0d)
                .FirstOrDefault();
        }

        public bool TryReplaceWeaponMagazine(
            Guid weaponId,
            Guid magazineId)
        {
            if (weaponId == magazineId ||
                !_items.TryGetValue(
                    weaponId,
                    out ItemInstance? weapon) ||
                !_items.TryGetValue(
                    magazineId,
                    out ItemInstance? magazine) ||
                magazine.Quantity != 1 ||
                magazine.WeaponModules.Count != 0)
            {
                return false;
            }

            int backpackIndex =
                _backpack.IndexOf(magazineId);

            if (backpackIndex < 0 ||
                !CanReplaceWeaponMagazine(
                    weapon,
                    _database.Get(magazine.TypeId)))
            {
                return false;
            }

            ItemInstance? previous =
                weapon.GetWeaponModule(
                    WeaponModuleKind.Magazine);

            if (previous != null &&
                (previous.InstanceId == magazineId ||
                 _items.ContainsKey(previous.InstanceId)))
            {
                return false;
            }

            var modules = weapon.WeaponModules.ToDictionary(
                pair => pair.Key,
                pair => pair.Value);

            modules[WeaponModuleKind.Magazine] =
                magazine;

            ItemInstance updatedWeapon =
                weapon.WithWeaponModules(modules);

            _items.Remove(magazineId);

            ReplaceQuickSlotReferences(
                magazineId,
                null);

            if (previous != null)
            {
                _items.Add(
                    previous.InstanceId,
                    previous);

                _backpack[backpackIndex] =
                    previous.InstanceId;
            }
            else
            {
                _backpack.RemoveAt(backpackIndex);
            }

            _items[weaponId] =
                updatedWeapon;

            if (_equipmentPreviewOwner != null)
            {
                _modulePreviewChanged = true;
            }

            NotifyChanged();

            return true;
        }

        public bool TryReloadWeapon(Guid weaponId)
        {
            ItemInstance? magazine =
                FindReloadMagazine(weaponId);

            return magazine != null &&
                   TryReplaceWeaponMagazine(
                       weaponId,
                       magazine.InstanceId);
        }

        public ItemInstance? FindBuiltinReloadAmmo(
            Guid weaponId)
        {
            ItemInstance? weapon =
                Find(weaponId);

            if (weapon == null ||
                !IsEquippedModularWeapon(weaponId))
            {
                return null;
            }

            ItemDefinition weaponDefinition =
                _database.Get(weapon.TypeId);

            if (weaponDefinition.ReadInt(
                    "BuiltinMagazine") is not > 0)
            {
                return null;
            }

            ItemDefinition? magazineDefinition =
                WeaponMagazineRules.GetMagazineDefinition(
                    _database,
                    weapon);

            if (magazineDefinition == null ||
                !magazineDefinition.IsEnabled)
            {
                return null;
            }

            WeaponMagazineState? state =
                weapon.MagazineState;

            return Backpack
                .Where(item =>
                {
                    ItemDefinition ammo =
                        _database.Get(item.TypeId);

                    return
                        WeaponMagazineRules.CanLoadAmmo(
                            magazineDefinition,
                            ammo) &&

                        (state == null ||
                         state.AmmoTypeId == item.TypeId) &&

                        WeaponMagazineRules.GetCapacity(
                            magazineDefinition,
                            ammo) > weapon.LoadedAmmoCount;
                })
                .OrderByDescending(item =>
                    item.Quantity)
                .FirstOrDefault();
        }
    }
}
