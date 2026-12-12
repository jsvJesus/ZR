using ZoneReborn.World.Items.Inventory;

namespace ZoneReborn.World.Characters
{
    public sealed partial class CharacterEquipmentCatalog
    {
        public bool IsInventoryEquipment(int typeId)
        {
            if (!_database.TryGet(typeId, out var definition) ||
                definition == null)
            {
                return false;
            }

            if (EquipmentRules.GetWearableCategory(definition) !=
                WearableCategory.Equipment)
            {
                return false;
            }

            return EquipmentRules.GetAllowedSlots(definition).Length > 0;
        }
    }
}
