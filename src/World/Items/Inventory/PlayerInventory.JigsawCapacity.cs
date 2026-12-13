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

        ItemDefinition definition =
            _database.Get(backpack.TypeId);

        return BackpackCapacityRules.ResolveEquipped(
            definition,
            backpack.Condition);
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
