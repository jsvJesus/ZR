using System.Text.Json;
using ZoneReborn.World.Items;
using ZoneReborn.World.Items.Inventory;

namespace ZoneReborn.World.Characters.Customization;

/// <summary>Maps compatible SO appearance definitions to account-owned skins, without equipment slots.</summary>
public static class ItemAppearanceRules
{
    public static string? GetGroup(ItemDefinition item)
    {
        if (item.TypeId <= 0 || item.Class != ItemClass.Cloth || item.ModelNames.Count == 0 ||
            item.TypeId is 0 or 11010 or 11020 or 11021 or 11025 or 11030 or 11031 or 11035)
            return null;

        if (IsDefaultModel(item))
            return GroupForSlots(EquipmentRules.GetOriginalClothingSlots(item));

        // An explicit cosmetic label must never silently discard protection, capacity or effects.
        if (HasPositiveValue(item.Defence) || HasPositiveValue(item.EquipEffect) ||
            item.AdditionalInventorySlots > 0 || item.CarryWeightBonus > 0 ||
            EquipmentModuleRules.GetSlots(item) != null ||
            item.ReadText("WearableCategory").Equals("Equipment", StringComparison.OrdinalIgnoreCase))
            return null;

        EquipmentSlot[] slots = EquipmentRules.GetOriginalClothingSlots(item);
        if (slots.Any(slot => slot is EquipmentSlot.Helmet or EquipmentSlot.Armor or
                EquipmentSlot.Vest or EquipmentSlot.Backpack or EquipmentSlot.Belt))
            return null;

        return GroupForSlots(slots);
    }

    public static bool IsDefaultModel(ItemDefinition item) => !item.IsCustom && item.TypeId is (27520 or 27525 or 54810) && item.ModelNames.Any(model =>
        model.Equals("characters2/clothing/body/body_adidas/body_adidas.model", StringComparison.OrdinalIgnoreCase) ||
        model.Equals("characters2/clothing/legs/legs_adidas/legs_adidas.model", StringComparison.OrdinalIgnoreCase) ||
        model.Equals("characters2/clothing/boots/boots_adidas/boots_adidas.model", StringComparison.OrdinalIgnoreCase));

    public static string? GroupForSlots(IReadOnlyList<EquipmentSlot> slots)
    {
        if (slots.Count == 0) return null;
        string? group = null;
        foreach (EquipmentSlot slot in slots)
        {
            string? current = slot switch
            {
                EquipmentSlot.Body or EquipmentSlot.UnderwearBody or EquipmentSlot.Undershirt or
                    EquipmentSlot.MiddleShirt or EquipmentSlot.Jacket or EquipmentSlot.CosmeticBody => "Jacket",
                EquipmentSlot.Legs or EquipmentSlot.UnderwearLegs or EquipmentSlot.Underpants or
                    EquipmentSlot.Pants or EquipmentSlot.CosmeticPants => "Pants",
                EquipmentSlot.Feet or EquipmentSlot.UnderwearFoot or EquipmentSlot.Shoes or
                    EquipmentSlot.CosmeticShoes => "Shoes",
                EquipmentSlot.Head => "Head",
                EquipmentSlot.Hands or EquipmentSlot.Gloves or EquipmentSlot.CosmeticGloves => "Hands",
                EquipmentSlot.Hair => "Hair",
                EquipmentSlot.Moustache => "Moustache",
                EquipmentSlot.Beard => "Beard",
                EquipmentSlot.Eyes => "Eyes",
                EquipmentSlot.Mouth => "Mouth",
                EquipmentSlot.Ears => "Ears",
                EquipmentSlot.Hat or EquipmentSlot.CosmeticHat => "Hat",
                _ => null
            };
            if (current == null || (group != null && current != group)) return null;
            group = current;
        }
        return group;
    }

    private static bool HasPositiveValue(JsonElement? element)
    {
        if (element is not JsonElement value) return false;
        return value.ValueKind switch
        {
            JsonValueKind.Number => value.TryGetDouble(out double number) && double.IsFinite(number) && number > 0,
            JsonValueKind.Array => value.EnumerateArray().Any(child => HasPositiveValue(child)),
            JsonValueKind.Object => value.EnumerateObject().Any(property => HasPositiveValue(property.Value)),
            _ => false
        };
    }
}
