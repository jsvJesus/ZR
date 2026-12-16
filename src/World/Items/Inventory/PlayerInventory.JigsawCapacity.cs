namespace ZoneReborn.World.Items.Inventory;

public sealed partial class PlayerInventory
{
    public BackpackCapacity GetJigsawBackpackCapacity()
    {
        ItemInstance? backpack =
            GetEquipped(EquipmentSlot.Backpack);

        if (backpack == null)
        {
            return BackpackCapacity.Empty;
        }

        return ResolveCapacity(backpack);
    }

    private BackpackCapacity ResolveCapacity(ItemInstance backpack)
    {
        ItemDefinition definition = _database.Get(backpack.TypeId);
        if (definition.HasBackpackCapacity)
            return BackpackCapacityRules.ResolveEquipped(definition, backpack.Condition);

        // Existing V2 items without explicit capacity still use the legacy effects.
        return new BackpackCapacity
        {
            AdditionalCells = definition.AdditionalInventorySlots,
            CarryWeightBonusKg = backpack.Condition is <= 0 && definition.ReadBool("EquipEffectDisableIfBroken")
                ? 0d : definition.CarryWeightBonus
        };
    }

    public int GetJigsawTotalCells(
        int baseCells)
    {
        return BackpackCapacityRules.CalculateTotalCells(
            baseCells,
            GetJigsawBackpackCapacity());
    }

    public double GetJigsawMaxWeight(
        double baseWeightKg)
    {
        return BackpackCapacityRules.CalculateMaxWeight(
            baseWeightKg,
            GetJigsawBackpackCapacity());
    }
}
