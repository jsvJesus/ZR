using System.Text.Json;

namespace ZoneReborn.World.Items.Inventory
{
    public static class EquipmentRules
    {
        public static EquipmentSlot[] GetAllowedSlots(
            ItemDefinition definition)
        {
            ArgumentNullException.ThrowIfNull(definition);

            if (definition.Class == ItemClass.Weapon)
            {
                int weaponSlot = definition.WeaponSlot ??
                    (definition.GunType is 1 or 2 ? 2 : 1);

                return weaponSlot switch
                {
                    1 =>
                    [
                        EquipmentSlot.PrimaryWeapon,
                        EquipmentSlot.SecondaryPrimaryWeapon
                    ],

                    2 =>
                    [
                        EquipmentSlot.SecondaryWeapon
                    ],

                    _ => Array.Empty<EquipmentSlot>()
                };
            }

            if (definition.Class != ItemClass.Cloth)
            {
                return Array.Empty<EquipmentSlot>();
            }

            if (definition.TypeId is
                11010 or 11020 or 11025 or 11030 or 11035)
            {
                return Array.Empty<EquipmentSlot>();
            }

            JsonElement? property =
                definition.GetProperty("SlotType");

            if (property is not JsonElement value ||
                value.ValueKind != JsonValueKind.Array)
            {
                return Array.Empty<EquipmentSlot>();
            }

            var result = new List<EquipmentSlot>();

            foreach (JsonElement element in value.EnumerateArray())
            {
                if (element.ValueKind != JsonValueKind.Number ||
                    !element.TryGetInt32(out int slotId))
                {
                    continue;
                }

                if (slotId < 101 ||
                    slotId > 133 ||
                    !Enum.IsDefined(typeof(EquipmentSlot), slotId))
                {
                    continue;
                }

                var slot = (EquipmentSlot)slotId;

                if (!result.Contains(slot))
                {
                    result.Add(slot);
                }
            }

            return result.ToArray();
        }

        public static EquipmentSlot[] GetRequiredSlots(
            ItemDefinition definition,
            EquipmentSlot target)
        {
            EquipmentSlot[] allowed =
                GetAllowedSlots(definition);

            if (!allowed.Contains(target))
            {
                return Array.Empty<EquipmentSlot>();
            }

            if (definition.Class == ItemClass.Weapon)
            {
                return [target];
            }

            return allowed;
        }

        public static bool IsWeaponSlot(
            EquipmentSlot slot)
        {
            return slot is
                EquipmentSlot.PrimaryWeapon or
                EquipmentSlot.SecondaryPrimaryWeapon or
                EquipmentSlot.SecondaryWeapon;
        }

        public static bool CanEquip(
            ItemDefinition definition,
            EquipmentSlot slot)
        {
            return definition.IsEnabled &&
                   GetAllowedSlots(definition).Contains(slot);
        }
    }
}
