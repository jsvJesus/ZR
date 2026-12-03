using ZoneReborn.World.Characters.Customization;

namespace ZoneReborn.World.Items.Inventory
{
    public sealed partial class PlayerInventory
    {
        private AccountSkinCollection? _accountSkins;

        public IReadOnlyList<int> AppearanceTypes =>
            _accountSkins?.SelectedModelTypes ??
            Array.Empty<int>();

        public IReadOnlyList<int> SelectedSkinIds =>
            _accountSkins?.SelectedSkinIds ??
            Array.Empty<int>();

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

        public void ConfigureSkins(
            AccountSkinCollection collection)
        {
            ArgumentNullException.ThrowIfNull(
                collection);

            _accountSkins = collection.Copy();

            NotifyChanged();
        }

        public IReadOnlyList<SkinDefinition>
            GetAppearanceOptions()
        {
            return _accountSkins?.OwnedSkins ??
                   Array.Empty<SkinDefinition>();
        }

        public bool TrySetAppearance(int skinId)
        {
            if (_accountSkins == null ||
                !_accountSkins.Owns(skinId))
            {
                return false;
            }

            if (_accountSkins.IsSelected(skinId))
            {
                return true;
            }

            if (!_accountSkins.TrySelect(skinId))
            {
                return false;
            }

            NotifyChanged();

            return true;
        }

        public static bool IsAppearanceOnly(
            ItemDefinition definition)
        {
            if (definition.Class != ItemClass.Cloth)
            {
                return false;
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

        public bool IsCombatEquipped(Guid instanceId)
        {
            return _equipment.Any(pair =>
                pair.Value == instanceId &&
                EquipmentRules.IsEquipmentSlot(
                    pair.Key));
        }

        public bool IsCustomized(Guid instanceId)
        {
            return false;
        }

        public ItemInstance? GetCustomizationItem(
            EquipmentSlot slot)
        {
            return null;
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
            return false;
        }
    }
}
