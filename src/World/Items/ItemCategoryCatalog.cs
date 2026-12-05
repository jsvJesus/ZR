using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace ZoneReborn.World.Items;

public sealed record ItemCategoryDefinition
{
    public int Id { get; init; }
    public int? ParentId { get; init; }
    public string Name { get; init; } = "";
    public string LocalizationKey { get; init; } = "";
    public IReadOnlyList<ItemClass> Classes { get; init; } = Array.Empty<ItemClass>();
    [JsonExtensionData] public Dictionary<string, System.Text.Json.JsonElement>? AdditionalData { get; init; }
}

public sealed class ItemCategoryCatalog
{
    private readonly Dictionary<int, ItemCategoryDefinition> _byId;
    public IReadOnlyList<ItemCategoryDefinition> Categories { get; }

    internal ItemCategoryCatalog(IEnumerable<ItemCategoryDefinition> categories)
    {
        _byId = new();
        foreach (var category in categories)
        {
            if (category.Id < 0 || string.IsNullOrWhiteSpace(category.Name) || category.Classes.Count == 0 ||
                category.Classes.Any(value => !Enum.IsDefined(value)) || !_byId.TryAdd(category.Id, category with { Classes = Array.AsReadOnly(category.Classes.ToArray()) }))
                throw new InvalidDataException($"Invalid or duplicate category {category.Id}.");
        }
        foreach (var category in _byId.Values)
        {
            var visited = new HashSet<int> { category.Id };
            var current = category;
            while (current.ParentId is int parent)
            {
                if (!visited.Add(parent) || !_byId.TryGetValue(parent, out var ancestor))
                    throw new InvalidDataException($"Category {category.Id}: missing parent or parent cycle at {parent}.");
                if (current.Classes.Except(ancestor.Classes).Any())
                    throw new InvalidDataException($"Category {current.Id}: classes are incompatible with parent {parent}.");
                current = ancestor;
            }
        }
        Categories = Array.AsReadOnly(_byId.Values.OrderBy(value => value.Id).ToArray());
    }

    public bool TryGet(int id, out ItemCategoryDefinition? category) => _byId.TryGetValue(id, out category);
    public string GetCategoryName(int id) => _byId.TryGetValue(id, out var category) ? category.Name : $"Category #{id}";
    internal bool Accepts(int id, ItemClass itemClass) => _byId.TryGetValue(id, out var category) && category.Classes.Contains(itemClass);
}
