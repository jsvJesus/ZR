namespace ZoneReborn.World.Items.Inventory
{
    public sealed partial class PlayerInventory
    {
        public bool HelmetHasIntegratedVisor
        {
            get
            {
                var item = GetEquipped(EquipmentSlot.Helmet);

                if (item == null)
                    return false;

                var definition = _database.Get(item.TypeId);

                return EquipmentModuleRules.IsHelmet(definition) &&
                       definition.ReadBool("HasVisor");
            }
        }

        public bool IsModuleSlotAvailable(EquipmentSlot slot)
        {
            return EquipmentModuleRules.IsSlotAvailable(
                slot,
                GetEquippedDefinition);
        }

        private ItemDefinition? GetEquippedDefinition(EquipmentSlot slot)
        {
            var item = GetEquipped(slot);

            return item == null
                ? null
                : _database.Get(item.TypeId);
        }

        private bool ValidateModuleEquipment(
            IReadOnlyDictionary<EquipmentSlot, Guid> equipment)
        {
            ItemDefinition? GetDefinition(EquipmentSlot slot)
            {
                return equipment.TryGetValue(slot, out Guid id)
                    ? _database.Get(_items[id].TypeId)
                    : null;
            }

            foreach (EquipmentSlot slot in equipment.Keys)
            {
                if (!EquipmentModuleRules.IsSlotAvailable(
                        slot,
                        GetDefinition))
                {
                    return false;
                }
            }

            return true;
        }

        private bool CanEquipWithModules(
            Guid instanceId,
            EquipmentSlot target,
            EquipmentSlot[] required,
            Guid[] conflicts)
        {
            if (!IsModuleSlotAvailable(target))
            {
                return false;
            }

            if (target is EquipmentSlot.Mouth or
                EquipmentSlot.Eyes or
                EquipmentSlot.Ears or
                EquipmentSlot.Belt)
            {
                foreach (Guid conflict in conflicts)
                {
                    if (_equipment.Any(pair =>
                            pair.Value == conflict &&
                            pair.Key is EquipmentSlot.Helmet or
                                EquipmentSlot.Armor or
                                EquipmentSlot.Backpack))
                    {
                        return false;
                    }
                }
            }

            var removed = conflicts.ToHashSet();

            removed.Add(instanceId);

            var next = _equipment
                .Where(pair => !removed.Contains(pair.Value))
                .ToDictionary(pair => pair.Key, pair => pair.Value);

            foreach (EquipmentSlot slot in required)
            {
                next[slot] = instanceId;
            }

            return ValidateModuleEquipment(next);
        }

        private bool CanUnequipWithModules(Guid instanceId)
        {
            var next = _equipment
                .Where(pair => pair.Value != instanceId)
                .ToDictionary(pair => pair.Key, pair => pair.Value);

            return ValidateModuleEquipment(next);
        }
    }
}
