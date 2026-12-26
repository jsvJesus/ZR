namespace Runtime.UI.Inventory
{
    internal sealed record InventoryUsageView(
        bool Open,
        bool Active,
        string Name,
        int Progress,
        string Notice,
        bool EquipmentOpen = false,
        string EquipmentTab = "equipment")
    {
        public bool HasInteractiveWidgets => Open || EquipmentOpen;
    }
}
