namespace ZoneReborn.World.Items
{
    public sealed record ItemOverride
    {
        [System.Text.Json.Serialization.JsonExtensionData]
        public Dictionary<string, System.Text.Json.JsonElement>? AdditionalData { get; init; }

        public string? Name { get; init; }

        public string? Description { get; init; }

        public bool? DropOnDeath { get; init; }

        public int? MaxStack { get; init; }

        public bool? Enabled { get; init; }

        public ItemClass? CustomClass { get; init; }

        public int? TemplateTypeId { get; init; }

        public Dictionary<string, string>? Properties { get; init; }
    }
}
