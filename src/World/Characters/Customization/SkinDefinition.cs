namespace ZoneReborn.World.Characters.Customization
{
    public sealed record SkinDefinition(
        int Id,
        string Name,
        string Group,
        int ModelTypeId,
        bool IsDefault = false);
}
