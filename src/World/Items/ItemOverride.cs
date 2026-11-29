namespace ZoneReborn.World.Items
{
    public sealed record ItemOverride
    {
        public string? Name { get; init; }

        public string? Description { get; init; }

        public bool? DropOnDeath { get; init; }

        public int? MaxStack { get; init; }
    }
}
