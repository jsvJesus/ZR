namespace ZoneReborn.World.Characters
{
    public sealed partial class CharacterEquipmentCatalog
    {
        internal CharacterPartSelection[] ComposeStarterAppearance(
            int torsoType, int legsType, int bootsType)
        {
            // Starter clothing is selected by appearance slot, independently of inventory eligibility.
            CharacterEquipmentItem[] clothing =
            [
                GetAppearanceItem(torsoType, 117),
                GetAppearanceItem(legsType, 119),
                GetAppearanceItem(bootsType, 123)
            ];
            return ComposeParts(clothing, raisedHoodType: null, weaponType: null);
        }

        public CharacterEquipmentItem GetAppearanceItem(
            int typeId,
            int expectedSlot)
        {
            CharacterEquipmentItem item = Find(typeId);

            var definition = _database.Get(typeId);

            if (!definition.IsEnabled)
            {
                throw new InvalidDataException(
                    $"Appearance item {typeId} is disabled.");
            }

            if (item.IsWeapon)
            {
                throw new InvalidDataException(
                    $"Appearance item {typeId} is a weapon.");
            }

            if (item.SlotTypes.Length != 1 ||
                item.SlotTypes[0] != expectedSlot)
            {
                throw new InvalidDataException(
                    $"Appearance item {typeId} does not match slot {expectedSlot}.");
            }

            if (item.ModelNames.Length == 0)
            {
                throw new InvalidDataException(
                    $"Appearance item {typeId} has no models.");
            }

            return item;
        }
    }
}
