using System.Text.Json.Nodes;
using ZoneReborn.World.Items;

namespace Editor.Items;

public sealed partial class ItemEditorWindow
{
    private readonly Dictionary<string, string>
        _v2PropertyGroups = new(StringComparer.Ordinal);

    private static readonly string[] V2PropertyGroupOrder =
    [
        "identity",
        "localization",
        "inventory",
        "resources",
        "equipment",
        "durability",
        "weapon",
        "attachments",
        "economy",
        "rules",
        "source"
    ];

    private static readonly Dictionary<string, string>
        V2PropertyGroupNames = new(StringComparer.Ordinal)
        {
            ["identity"] =
                "IDENTITY / ИДЕНТИФИКАЦИЯ",

            ["localization"] =
                "LOCALIZATION / ЛОКАЛИЗАЦИЯ",

            ["inventory"] =
                "INVENTORY / ИНВЕНТАРЬ",

            ["resources"] =
                "RESOURCES / РЕСУРСЫ",

            ["equipment"] =
                "EQUIPMENT / ЭКИПИРОВКА",

            ["durability"] =
                "DURABILITY / ПРОЧНОСТЬ",

            ["weapon"] =
                "WEAPON / ОРУЖИЕ",

            ["attachments"] =
                "ATTACHMENTS / МОДУЛИ",

            ["economy"] =
                "ECONOMY / ЭКОНОМИКА",

            ["rules"] =
                "RULES / ИГРОВЫЕ ПРАВИЛА",

            ["source"] =
                "SOURCE / ОРИГИНАЛЬНЫЕ СВОЙСТВА"
        };

    private void LoadV2PropertyGroups(
        ItemDatabase database)
    {
        _v2PropertyGroups.Clear();

        if (!UsesV2Catalog)
        {
            return;
        }

        string manifestPath = Path.Combine(
            database.SourceDirectory,
            "manifest.json");

        JsonObject manifest = JsonNode.Parse(
                File.ReadAllText(manifestPath))
            ?.AsObject()
            ?? throw new InvalidDataException(
                "Invalid V2 manifest.");

        string relative =
            manifest["fieldGroupsPath"]?.GetValue<string>()
            ?? throw new InvalidDataException(
                "Missing V2 field groups.");

        string path =
            ZoneReborn.World.Data.TypedJson.ResolveChildPath(
                database.SourceDirectory,
                relative);

        JsonObject groups = JsonNode.Parse(
                File.ReadAllText(path))
            ?.AsObject()
            ?? throw new InvalidDataException(
                "Invalid V2 field groups.");

        foreach (var group in groups)
        {
            if (!V2PropertyGroupNames.ContainsKey(group.Key) ||
                group.Value is not JsonArray fields)
            {
                throw new InvalidDataException(
                    $"Unknown V2 property group: {group.Key}");
            }

            foreach (JsonNode? node in fields)
            {
                string field =
                    node?.GetValue<string>()
                    ?? throw new InvalidDataException(
                        "Missing V2 property name.");

                if (!_v2PropertyGroups.TryAdd(
                        field,
                        group.Key))
                {
                    throw new InvalidDataException(
                        $"Duplicate V2 property group: {field}");
                }
            }
        }
    }

    private string GetV2PropertyGroup(
        ItemPropertyField field)
    {
        string path = field.Path;

        int separator = path.IndexOfAny(
            new[] { '/', '[' });

        string root = separator >= 0
            ? path[..separator]
            : path;

        if (root is
            "TypeID" or
            "Category" or
            "GameplayCategory")
        {
            return "identity";
        }

        return _v2PropertyGroups.TryGetValue(
            root,
            out string? group)
            ? group
            : "source";
    }

    private IEnumerable<ItemPropertyField>
        GetOrderedV2PropertyFields(ItemDefinition item)
    {
        IEnumerable<ItemPropertyField> fields =
            item.GetEditableFields();

        if (!UsesV2Catalog)
        {
            return fields;
        }

        return fields.OrderBy(field =>
        {
            string group = GetV2PropertyGroup(field);

            int index = Array.IndexOf(
                V2PropertyGroupOrder,
                group);

            return index >= 0
                ? index
                : V2PropertyGroupOrder.Length;
        });
    }
}
