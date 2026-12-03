namespace ZoneReborn.World.Items.Inventory
{
    public sealed partial class PlayerInventory
    {
        public IReadOnlyDictionary<EquipmentSlot, ItemInstance>
            CombatEquipment =>
                _equipment
                    .Where(pair =>
                        EquipmentRules.IsEquipmentSlot(
                            pair.Key))
                    .ToDictionary(
                        pair => pair.Key,
                        pair => _items[pair.Value]);

        public IReadOnlyDictionary<EquipmentSlot, ItemInstance>
            Customization =>
                _equipment
                    .Where(pair =>
                        EquipmentRules.IsCustomizationSlot(
                            pair.Key))
                    .ToDictionary(
                        pair => pair.Key,
                        pair => _items[pair.Value]);

        public ItemInstance? GetCustomizationItem(
            EquipmentSlot slot)
        {
            EquipmentSlot original =
                EquipmentRules.ToOriginalSlot(slot);

            if ((int)original is < 101 or > 133)
            {
                return null;
            }

            return GetEquipped(
                EquipmentRules.ToCustomizationSlot(original));
        }

        public bool IsCustomized(
            Guid instanceId)
        {
            return _equipment.Any(pair =>
                pair.Value == instanceId &&
                EquipmentRules.IsCustomizationSlot(pair.Key));
        }

        public bool IsCombatEquipped(
            Guid instanceId)
        {
            return _equipment.Any(pair =>
                pair.Value == instanceId &&
                EquipmentRules.IsEquipmentSlot(pair.Key));
        }

        public bool TryCustomize(
            Guid instanceId,
            EquipmentSlot slot)
        {
            ItemInstance? item = Find(instanceId);

            if (item == null ||
                item.Quantity != 1)
            {
                return false;
            }

            ItemDefinition definition =
                GetDefinition(item.TypeId);

            if (!definition.IsEnabled ||
                !definition.IsCustomizationItem)
            {
                return false;
            }

            EquipmentSlot original =
                EquipmentRules.ToOriginalSlot(slot);

            if ((int)original is < 101 or > 133)
            {
                return false;
            }

            return TryEquip(
                instanceId,
                EquipmentRules.ToCustomizationSlot(original));
        }

        public bool TryRemoveCustomization(
            EquipmentSlot slot)
        {
            EquipmentSlot original =
                EquipmentRules.ToOriginalSlot(slot);

            if ((int)original is < 101 or > 133)
            {
                return false;
            }

            return TryUnequip(
                EquipmentRules.ToCustomizationSlot(original));
        }
    }
}
