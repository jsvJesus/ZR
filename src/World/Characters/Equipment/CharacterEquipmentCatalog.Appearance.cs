namespace ZoneReborn.World.Characters
{
    public sealed partial class CharacterEquipmentCatalog
    {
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
