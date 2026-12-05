namespace Runtime.Gameplay.Loot
{
    internal sealed record LootInteractionView(
        string Name,
        string Action,
        bool Searching,
        float Progress);
}
