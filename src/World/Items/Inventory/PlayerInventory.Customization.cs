using ZoneReborn.World.Characters.Customization;

namespace ZoneReborn.World.Items.Inventory
{
    public sealed partial class PlayerInventory
    {
        private AccountSkinCollection? _accountSkins;
        private readonly Dictionary<string, int> _inventorySelectedSkins = new(StringComparer.Ordinal);

        public IReadOnlyList<int> AppearanceTypes =>
            EffectiveSelectedSkins().Select(skin => skin.ModelTypeId).Distinct().OrderBy(id => id).ToArray();

        public IReadOnlyList<int> SelectedSkinIds =>
            EffectiveSelectedSkins().Select(skin => skin.Id).OrderBy(id => id).ToArray();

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
            _inventorySelectedSkins.Clear();

            NotifyChanged();
        }

        public IReadOnlyList<SkinDefinition>
            GetAppearanceOptions()
        {
            return _accountSkins?.AvailableSkins.Where(skin =>
                    _accountSkins.Owns(skin.Id) || HoldsAppearance(skin.ModelTypeId)).ToArray()
                ?? Array.Empty<SkinDefinition>();
        }

        public bool TrySetAppearance(int skinId)
        {
            SkinDefinition? skin = _accountSkins?.FindSkin(skinId);
            if (_accountSkins == null || skin == null ||
                (!_accountSkins.Owns(skinId) && !HoldsAppearance(skin.ModelTypeId)))
            {
                return false;
            }

            if (SelectedSkinIds.Contains(skinId))
            {
                return true;
            }

            if (!_accountSkins.Owns(skinId))
            {
                _inventorySelectedSkins[skin.Group] = skinId;
                NotifyChanged();
                return true;
            }

            if (!_accountSkins.TrySelect(skinId))
            {
                return false;
            }

            _inventorySelectedSkins.Remove(skin.Group);

            NotifyChanged();

            return true;
        }

        public static bool IsAppearanceOnly(
            ItemDefinition definition)
        {
            return definition.Class == ItemClass.Cloth && ItemAppearanceRules.IsDefaultModel(definition);
        }

        private bool HoldsAppearance(int typeId) => _items.Values.Any(item => item.TypeId == typeId);

        private SkinDefinition[] EffectiveSelectedSkins()
        {
            if (_accountSkins == null) return Array.Empty<SkinDefinition>();
            var selected = _accountSkins.SelectedSkinIds.Select(_accountSkins.FindSkin)
                .OfType<SkinDefinition>().ToDictionary(skin => skin.Group, StringComparer.Ordinal);
            foreach (var pair in _inventorySelectedSkins)
                if (_accountSkins.FindSkin(pair.Value) is { } skin && HoldsAppearance(skin.ModelTypeId))
                    selected[pair.Key] = skin;
            return selected.Values.ToArray();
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
