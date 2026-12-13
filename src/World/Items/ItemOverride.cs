using System.Text.Json;
using System.Text.Json.Serialization;
using ZoneReborn.World.Items.Inventory;

namespace ZoneReborn.World.Items;

public sealed record ItemOverride
{
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData
    {
        get;
        init;
    }

    public string? Name { get; init; }

    public string? Description { get; init; }

    public bool? DropOnDeath { get; init; }

    public int? MaxStack { get; init; }

    public bool? Enabled { get; init; }

    public ItemClass? CustomClass { get; init; }

    public int? TemplateTypeId { get; init; }

    public Dictionary<string, string>? Properties { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public BackpackCapacity? BackpackCapacity { get; init; }
}
