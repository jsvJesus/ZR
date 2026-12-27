using System.Text.Json;
using ZoneReborn.World.Characters.Customization;

namespace ZoneReborn.World.Items.Inventory
{
    public static class EquipmentRules
    {
        public const int CustomizationSlotOffset = 1000;

        public static WearableCategory GetWearableCategory(
            ItemDefinition definition)
        {
            ArgumentNullException.ThrowIfNull(definition);

            if (EquipmentModuleRules.GetSlots(definition) != null)
            {
                return WearableCategory.Equipment;
            }

            if (definition.Class == ItemClass.Weapon)
            {
                return WearableCategory.Equipment;
            }

            if (definition.Class != ItemClass.Cloth)
            {
                return WearableCategory.None;
            }

            if (ItemAppearanceRules.GetGroup(definition) != null)
            {
                return WearableCategory.Customization;
            }

            EquipmentSlot[] slots =
                GetOriginalClothingSlots(definition);

            if (slots.Length == 0)
            {
                return WearableCategory.None;
            }

            if (slots.Contains(EquipmentSlot.Backpack))
            {
                return WearableCategory.Equipment;
            }

            string category =
                definition.ReadText("WearableCategory");

            if (category.Equals(
                    "Equipment",
                    StringComparison.OrdinalIgnoreCase))
            {
                return WearableCategory.Equipment;
            }

            if (category.Equals(
                    "None",
                    StringComparison.OrdinalIgnoreCase))
            {
                return WearableCategory.None;
            }

            if (slots.Any(slot =>
                    slot is
                        EquipmentSlot.Helmet or
                        EquipmentSlot.Armor or
                        EquipmentSlot.Vest))
            {
                return WearableCategory.Equipment;
            }

            if (HasPositiveValue(definition.Defence))
            {
                return WearableCategory.Equipment;
            }

            return WearableCategory.None;
        }

        public static EquipmentSlot[] GetOriginalClothingSlots(
            ItemDefinition definition)
        {
            ArgumentNullException.ThrowIfNull(definition);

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
                    !Enum.IsDefined(
                        typeof(EquipmentSlot),
                        slotId))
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

            if (PlayerInventory.IsAppearanceOnly(definition))
            {
                return Array.Empty<EquipmentSlot>();
            }

            EquipmentSlot[]? moduleSlots =
                EquipmentModuleRules.GetSlots(definition);

            if (moduleSlots != null)
            {
                return moduleSlots;
            }

            WearableCategory category = GetWearableCategory(definition);

            if (category == WearableCategory.None)
            {
                return Array.Empty<EquipmentSlot>();
            }

            EquipmentSlot[] slots =
                GetOriginalClothingSlots(definition);

            if (category == WearableCategory.Customization ||
                PlayerInventory.IsAppearanceOnly(definition))
            {
                return Array.Empty<EquipmentSlot>();
            }

            // A built-in belt reserves the belt slot, but the vest is equipped via Armor.
            if (slots.Contains(EquipmentSlot.Armor) && slots.Contains(EquipmentSlot.Belt))
                slots = slots.Where(slot => slot != EquipmentSlot.Belt).ToArray();

            return slots.Where(PlayerInventory.IsVisibleEquipmentSlot).ToArray();
        }

        public static EquipmentSlot[] GetRequiredSlots(
            ItemDefinition definition,
            EquipmentSlot target)
        {
            EquipmentSlot[] allowed = GetAllowedSlots(definition);

            if (!allowed.Contains(target))
            {
                return Array.Empty<EquipmentSlot>();
            }

            if (definition.Class == ItemClass.Weapon ||
                EquipmentModuleRules.UsesIndependentSlot(definition))
            {
                return [target];
            }

            if (target == EquipmentSlot.Armor &&
                GetOriginalClothingSlots(definition).Contains(EquipmentSlot.Belt))
                return [.. allowed, EquipmentSlot.Belt];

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

        public static bool IsCustomizationSlot(
            EquipmentSlot slot)
        {
            int id = (int)slot;

            return id is >= 1101 and <= 1133;
        }

        public static bool IsEquipmentSlot(EquipmentSlot slot)
        {
            int id = (int)slot;

            return IsWeaponSlot(slot) ||
                   id is >= 101 and <= 133 ||
                   id is >= 201 and <= 206;
        }

        public static EquipmentSlot ToCustomizationSlot(
            EquipmentSlot slot)
        {
            if (IsCustomizationSlot(slot))
            {
                return slot;
            }

            int id = (int)slot;

            if (id is < 101 or > 133)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(slot));
            }

            return (EquipmentSlot)(
                id + CustomizationSlotOffset);
        }

        public static EquipmentSlot ToOriginalSlot(
            EquipmentSlot slot)
        {
            return IsCustomizationSlot(slot)
                ? (EquipmentSlot)(
                    (int)slot - CustomizationSlotOffset)
                : slot;
        }

        public static bool CanEquip(
            ItemDefinition definition,
            EquipmentSlot slot)
        {
            return definition.IsEnabled &&
                   GetAllowedSlots(definition).Contains(slot);
        }

        private static bool HasPositiveValue(
            JsonElement? element)
        {
            if (element is not JsonElement value)
            {
                return false;
            }

            switch (value.ValueKind)
            {
                case JsonValueKind.Number:
                    return value.TryGetDouble(out double number) &&
                           double.IsFinite(number) &&
                           number > 0d;

                case JsonValueKind.Array:
                    foreach (JsonElement child in value.EnumerateArray())
                    {
                        if (HasPositiveValue(child))
                        {
                            return true;
                        }
                    }

                    break;

                case JsonValueKind.Object:
                    foreach (JsonProperty property in value.EnumerateObject())
                    {
                        if (HasPositiveValue(property.Value))
                        {
                            return true;
                        }
                    }

                    break;
            }

            return false;
        }
    }
}
