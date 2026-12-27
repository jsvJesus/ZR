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

        private bool CollectDisplacedModules(
            Dictionary<EquipmentSlot, Guid> equipment,
            HashSet<Guid> displaced)
        {
            ItemDefinition? GetDefinition(EquipmentSlot slot)
            {
                return equipment.TryGetValue(slot, out Guid id)
                    ? _database.Get(_items[id].TypeId)
                    : null;
            }

            bool armorChanged = _equipment.GetValueOrDefault(EquipmentSlot.Armor) !=
                equipment.GetValueOrDefault(EquipmentSlot.Armor);
            foreach (var (slot, id) in equipment)
            {
                if (EquipmentModuleRules.IsSlotAvailable(slot, GetDefinition))
                    continue;

                if (!armorChanged || slot is not (EquipmentSlot.ArmorPlate or
                    EquipmentSlot.Artifact1 or EquipmentSlot.Artifact2 or EquipmentSlot.Artifact3))
                    return false;

                displaced.Add(id);
            }

            return true;
        }

        private bool CanEquipWithModules(
            Guid instanceId,
            EquipmentSlot target,
            EquipmentSlot[] required,
            HashSet<Guid> conflicts)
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

            return CollectDisplacedModules(next, conflicts);
        }

        private bool CanUnequipWithModules(Guid instanceId, HashSet<Guid> displaced)
        {
            var next = _equipment
                .Where(pair => pair.Value != instanceId)
                .ToDictionary(pair => pair.Key, pair => pair.Value);

            return CollectDisplacedModules(next, displaced);
        }
    }
}
