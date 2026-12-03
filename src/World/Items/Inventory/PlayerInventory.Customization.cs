namespace ZoneReborn.World.Items.Inventory
{
    public sealed partial class PlayerInventory
    {
        private readonly HashSet<int> _appearanceTypes = new();

        public IReadOnlyList<int> AppearanceTypes =>
            _appearanceTypes.OrderBy(typeId => typeId).ToArray();

        public IReadOnlyDictionary<EquipmentSlot, ItemInstance>
            CombatEquipment =>
                _equipment
                    .Where(pair =>
                        EquipmentRules.IsEquipmentSlot(pair.Key))
                    .ToDictionary(
                        pair => pair.Key,
                        pair => _items[pair.Value]);

        public IReadOnlyDictionary<EquipmentSlot, ItemInstance>
            Customization =>
                _equipment
                    .Where(pair =>
                        EquipmentRules.IsCustomizationSlot(pair.Key))
                    .ToDictionary(
                        pair => pair.Key,
                        pair => _items[pair.Value]);

        public static bool IsAppearanceOnly(
            ItemDefinition definition)
        {
            if (definition.Class != ItemClass.Cloth)
            {
                return false;
            }

            if (definition.IsCustomizationItem)
            {
                return true;
            }

            return definition.ModelNames.Any(model =>
                model.Equals(
                    "characters2/clothing/body/body_adidas/body_adidas.model",
                    StringComparison.OrdinalIgnoreCase) ||
                model.Equals(
                    "characters2/clothing/legs/legs_adidas/legs_adidas.model",
                    StringComparison.OrdinalIgnoreCase) ||
                model.Equals(
                    "characters2/clothing/boots/boots_adidas/boots_adidas.model",
                    StringComparison.OrdinalIgnoreCase));
        }

        public static string GetAppearanceGroup(
            ItemDefinition definition)
        {
            if (!IsAppearanceOnly(definition))
            {
                return string.Empty;
            }

            EquipmentSlot[] slots =
                EquipmentRules.GetOriginalClothingSlots(definition);

            bool jacket = slots.Any(slot =>
                slot is EquipmentSlot.Body or
                    EquipmentSlot.Jacket or
                    EquipmentSlot.CosmeticBody or
                    EquipmentSlot.MiddleShirt);

            bool pants = slots.Any(slot =>
                slot is EquipmentSlot.Legs or
                    EquipmentSlot.Pants or
                    EquipmentSlot.CosmeticPants);

            bool shoes = slots.Any(slot =>
                slot is EquipmentSlot.Feet or
                    EquipmentSlot.Shoes or
                    EquipmentSlot.CosmeticShoes);

            int groups =
                (jacket ? 1 : 0) +
                (pants ? 1 : 0) +
                (shoes ? 1 : 0);

            if (groups != 1)
            {
                return string.Empty;
            }

            if (jacket)
            {
                return "Jacket";
            }

            if (pants)
            {
                return "Pants";
            }

            return "Shoes";
        }

        public IReadOnlyList<ItemDefinition> GetAppearanceOptions()
        {
            return _database.AllItems
                .Where(definition =>
                    definition.IsEnabled &&
                    definition.ModelNames.Count > 0 &&
                    GetAppearanceGroup(definition).Length > 0)
                .OrderBy(GetAppearanceGroup)
                .ThenBy(definition => definition.Name)
                .ThenBy(definition => definition.TypeId)
                .ToArray();
        }

        public bool TrySetInitialAppearance(int typeId)
        {
            return SetAppearance(typeId, false);
        }

        public bool TrySetAppearance(int typeId)
        {
            return SetAppearance(typeId, true);
        }

        private bool SetAppearance(
            int typeId,
            bool requireGroup)
        {
            if (!_database.TryGet(
                    typeId,
                    out ItemDefinition? definition) ||
                definition == null ||
                !definition.IsEnabled ||
                !IsAppearanceOnly(definition) ||
                definition.ModelNames.Count == 0)
            {
                return false;
            }

            string group =
                GetAppearanceGroup(definition);

            if (requireGroup && group.Length == 0)
            {
                return false;
            }

            EquipmentSlot[] slots =
                EquipmentRules.GetOriginalClothingSlots(definition);

            if (slots.Length == 0)
            {
                return false;
            }

            if (_appearanceTypes.Contains(typeId))
            {
                return true;
            }

            int[] conflicts = _appearanceTypes
                .Where(currentType =>
                {
                    ItemDefinition current =
                        _database.Get(currentType);

                    bool sameGroup =
                        group.Length > 0 &&
                        GetAppearanceGroup(current) == group;

                    bool sameSlots =
                        EquipmentRules
                            .GetOriginalClothingSlots(current)
                            .Intersect(slots)
                            .Any();

                    return sameGroup || sameSlots;
                })
                .ToArray();

            foreach (int conflict in conflicts)
            {
                _appearanceTypes.Remove(conflict);
            }

            _appearanceTypes.Add(typeId);

            NotifyChanged();

            return true;
        }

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

        public bool IsCustomized(Guid instanceId)
        {
            return _equipment.Any(pair =>
                pair.Value == instanceId &&
                EquipmentRules.IsCustomizationSlot(pair.Key));
        }

        public bool IsCombatEquipped(Guid instanceId)
        {
            return _equipment.Any(pair =>
                pair.Value == instanceId &&
                EquipmentRules.IsEquipmentSlot(pair.Key));
        }

        public bool TryCustomize(
            Guid instanceId,
            EquipmentSlot slot)
        {
            return false;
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
