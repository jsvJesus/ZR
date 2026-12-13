namespace ZoneReborn.World.Items.Inventory;

public static class BackpackCapacityRules
{
    public const int MaximumAdditionalCells = 1024;

    public const double MaximumCarryWeightBonusKg = 1000d;

    public static bool IsBackpack(ItemDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        return definition.Class == ItemClass.Cloth &&
               !definition.IsProtected &&
               EquipmentRules.GetAllowedSlots(definition)
                   .Contains(EquipmentSlot.Backpack);
    }

    public static void Validate(
        BackpackCapacity capacity)
    {
        ArgumentNullException.ThrowIfNull(capacity);

        if (capacity.AdditionalCells is
            < 0 or > MaximumAdditionalCells)
        {
            throw new InvalidDataException(
                $"Additional cells must be between 0 and " +
                $"{MaximumAdditionalCells}.");
        }

        if (!double.IsFinite(capacity.CarryWeightBonusKg) ||
            capacity.CarryWeightBonusKg < 0 ||
            capacity.CarryWeightBonusKg >
                MaximumCarryWeightBonusKg)
        {
            throw new InvalidDataException(
                $"Carry weight bonus must be between 0 and " +
                $"{MaximumCarryWeightBonusKg} kg.");
        }
    }

    public static void Validate(
        ItemDefinition definition,
        BackpackCapacity capacity)
    {
        ArgumentNullException.ThrowIfNull(definition);

        if (!IsBackpack(definition))
        {
            throw new InvalidDataException(
                $"TypeID {definition.TypeId}: " +
                "backpack capacity is only available " +
                "for backpack equipment.");
        }

        Validate(capacity);
    }

    public static BackpackCapacity ResolveEquipped(
        ItemDefinition definition,
        double? condition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        BackpackCapacity capacity =
            definition.BackpackCapacity
            ?? throw new InvalidOperationException(
                $"TypeID {definition.TypeId}: " +
                "backpack capacity has not been configured.");

        Validate(definition, capacity);

        if (condition is <= 0 &&
            definition.ReadBool("EquipEffectDisableIfBroken"))
        {
            return capacity with
            {
                CarryWeightBonusKg = 0d
            };
        }

        return capacity;
    }

    public static int CalculateTotalCells(
        int baseCells,
        BackpackCapacity capacity)
    {
        if (baseCells < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(baseCells));
        }

        Validate(capacity);

        return checked(
            baseCells + capacity.AdditionalCells);
    }

    public static double CalculateMaxWeight(
        double baseWeightKg,
        BackpackCapacity capacity)
    {
        if (!double.IsFinite(baseWeightKg) ||
            baseWeightKg < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(baseWeightKg));
        }

        Validate(capacity);

        double total =
            baseWeightKg + capacity.CarryWeightBonusKg;

        if (!double.IsFinite(total))
        {
            throw new OverflowException(
                "Maximum carry weight overflow.");
        }

        return total;
    }

    public static int CalculateRows(
        int totalCells,
        int columns)
    {
        ValidateLayout(
            totalCells,
            columns);

        return (int)(
            ((long)totalCells + columns - 1) / columns);
    }

    public static int CalculateLastRowCells(
        int totalCells,
        int columns)
    {
        ValidateLayout(
            totalCells,
            columns);

        int remaining = totalCells % columns;

        return remaining == 0
            ? columns
            : remaining;
    }

    private static void ValidateLayout(
        int totalCells,
        int columns)
    {
        if (totalCells < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(totalCells));
        }

        if (columns < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(columns));
        }
    }
}
