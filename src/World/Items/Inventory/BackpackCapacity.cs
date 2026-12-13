namespace ZoneReborn.World.Items.Inventory;

public sealed record BackpackCapacity
{
    public required int AdditionalCells { get; init; }

    public required double CarryWeightBonusKg { get; init; }

    public static BackpackCapacity Empty { get; } = new()
    {
        AdditionalCells = 0,
        CarryWeightBonusKg = 0
    };
}
