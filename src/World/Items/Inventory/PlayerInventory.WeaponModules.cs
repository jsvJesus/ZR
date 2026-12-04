namespace ZoneReborn.World.Items.Inventory
{
    public sealed partial class PlayerInventory
    {
        public bool IsEquippedModularWeapon(Guid weaponId)
        {
            return
                GetEquipped(EquipmentSlot.PrimaryWeapon)?.InstanceId == weaponId ||
                GetEquipped(EquipmentSlot.SecondaryPrimaryWeapon)?.InstanceId == weaponId;
        }

        public IReadOnlyList<int> GetCompatibleWeaponModuleTypes(
            ItemInstance weapon,
            WeaponModuleKind kind)
        {
            if (!IsEquippedModularWeapon(weapon.InstanceId) ||
                weapon.WeaponModules.ContainsKey(kind))
            {
                return Array.Empty<int>();
            }

            return _database.AllItems
                .Where(definition =>
                    definition.IsSpawnable &&
                    WeaponModuleRules.GetKind(definition) == kind &&
                    CanAttachWeaponModule(weapon, definition, kind))
                .Select(definition => definition.TypeId)
                .ToArray();
        }

        public bool CanAttachWeaponModule(
            ItemInstance weapon,
            ItemDefinition module,
            WeaponModuleKind kind)
        {
            if (!IsEquippedModularWeapon(weapon.InstanceId) ||
                weapon.Quantity != 1 ||
                weapon.WeaponModules.ContainsKey(kind) ||
                WeaponModuleRules.GetKind(module) != kind)
            {
                return false;
            }

            ItemDefinition weaponDefinition =
                _database.Get(weapon.TypeId);

            var definitions = weapon.WeaponModules.ToDictionary(
                pair => pair.Key,
                pair => _database.Get(pair.Value.TypeId));

            definitions.Add(kind, module);

            return WeaponModuleRules.CanFit(
                weaponDefinition,
                definitions);
        }

        public bool TryAttachWeaponModule(
            Guid weaponId,
            Guid moduleId,
            WeaponModuleKind kind)
        {
            if (weaponId == moduleId ||
                !_backpack.Contains(moduleId) ||
                !_items.TryGetValue(weaponId, out ItemInstance? weapon) ||
                !_items.TryGetValue(moduleId, out ItemInstance? module) ||
                module.Quantity != 1 ||
                module.WeaponModules.Count != 0)
            {
                return false;
            }

            ItemDefinition moduleDefinition =
                _database.Get(module.TypeId);

            if (!CanAttachWeaponModule(
                    weapon,
                    moduleDefinition,
                    kind))
            {
                return false;
            }

            var modules = weapon.WeaponModules.ToDictionary(
                pair => pair.Key,
                pair => pair.Value);

            modules.Add(kind, module);

            ItemInstance updatedWeapon =
                weapon.WithWeaponModules(modules);

            _backpack.Remove(moduleId);
            _items.Remove(moduleId);

            ReplaceQuickSlotReferences(moduleId, null);

            _items[weaponId] = updatedWeapon;

            NotifyChanged();

            return true;
        }

        public bool CanDetachWeaponModule(
            ItemInstance weapon,
            WeaponModuleKind kind)
        {
            if (!IsEquippedModularWeapon(weapon.InstanceId) ||
                FreeSlots == 0 ||
                !weapon.WeaponModules.TryGetValue(
                    kind,
                    out ItemInstance? module) ||
                _items.ContainsKey(module.InstanceId))
            {
                return false;
            }

            ItemDefinition definition =
                _database.Get(module.TypeId);

            if (!definition.ReadBool("CanDetach"))
            {
                return false;
            }

            var remaining = weapon.WeaponModules
                .Where(pair => pair.Key != kind)
                .ToDictionary(
                    pair => pair.Key,
                    pair => _database.Get(pair.Value.TypeId));

            return WeaponModuleRules.CanFit(
                _database.Get(weapon.TypeId),
                remaining);
        }

        public bool TryDetachWeaponModule(
            Guid weaponId,
            Guid moduleId,
            WeaponModuleKind kind)
        {
            if (!_items.TryGetValue(weaponId, out ItemInstance? weapon) ||
                !weapon.WeaponModules.TryGetValue(
                    kind,
                    out ItemInstance? module) ||
                module.InstanceId != moduleId ||
                !CanDetachWeaponModule(weapon, kind))
            {
                return false;
            }

            var modules = weapon.WeaponModules.ToDictionary(
                pair => pair.Key,
                pair => pair.Value);

            modules.Remove(kind);

            ItemInstance updatedWeapon =
                weapon.WithWeaponModules(modules);

            _items.Add(module.InstanceId, module);
            _backpack.Add(module.InstanceId);

            _items[weaponId] = updatedWeapon;

            NotifyChanged();

            return true;
        }
    }
}
