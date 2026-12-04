namespace ZoneReborn.World.Items.Inventory
{
    public sealed record WeaponModulePlacement(
        WeaponModuleKind Kind,
        WeaponModuleKind? ParentKind,
        int NodeId,
        ItemDefinition Definition);
}
