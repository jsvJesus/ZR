using System.Text.Json.Nodes;

namespace ZoneReborn.World.Items;

public sealed class CatalogV2Format
{
    public const int SchemaVersion = 2;
    public const int FirstCategoryId = 1000;

    private static readonly HashSet<string> IdentityFields =
        new(StringComparer.Ordinal)
        {
            "TypeID",
            "Category",
            "GameplayCategory"
        };

    private static readonly HashSet<string> GridFields =
        new(StringComparer.Ordinal)
        {
            "gridWidth",
            "gridHeight",
            "canRotate"
        };

    private static readonly HashSet<string> AllowedGroups =
        new(StringComparer.Ordinal)
        {
            "localization",
            "inventory",
            "resources",
            "equipment",
            "durability",
            "weapon",
            "attachments",
            "economy",
            "rules"
        };

    private readonly Dictionary<string, string> _fieldGroups =
        new(StringComparer.Ordinal);

    public CatalogV2Format(JsonObject groups)
    {
        if (!AllowedGroups.SetEquals(
                groups.Select(group => group.Key)))
        {
            throw new InvalidDataException(
                "Invalid catalog field groups.");
        }

        foreach (var group in groups)
        {
            if (group.Value is not JsonArray fields)
            {
                throw new InvalidDataException(
                    $"Invalid field group: {group.Key}");
            }

            foreach (JsonNode? field in fields)
            {
                string name = field?.GetValue<string>()
                    ?? throw new InvalidDataException(
                        $"Missing field name: {group.Key}");

                if (string.IsNullOrWhiteSpace(name) ||
                    IdentityFields.Contains(name) ||
                    GridFields.Contains(name) ||
                    !_fieldGroups.TryAdd(name, group.Key))
                {
                    throw new InvalidDataException(
                        $"Invalid or duplicate field: {name}");
                }
            }
        }
    }

    public JsonObject ConvertToV2(
        JsonObject legacy,
        ItemClass itemClass,
        int categoryId,
        string key)
    {
        ArgumentNullException.ThrowIfNull(legacy);

        int typeId = ReadRequiredInt(legacy, "TypeID");

        int legacyCategoryId = ReadRequiredInt(
            legacy,
            "Category");

        if (typeId < 0 ||
            legacyCategoryId < 0 ||
            categoryId < FirstCategoryId ||
            !Enum.IsDefined(itemClass) ||
            string.IsNullOrWhiteSpace(key))
        {
            throw new InvalidDataException(
                $"Invalid item identity: {typeId}");
        }

        var identity = new JsonObject
        {
            ["typeId"] = typeId,
            ["key"] = key,
            ["itemClass"] = itemClass.ToString(),
            ["categoryId"] = categoryId,
            ["legacyCategoryId"] = legacyCategoryId
        };

        if (legacy.ContainsKey("GameplayCategory"))
        {
            identity["gameplayCategoryId"] =
                ReadRequiredInt(
                    legacy,
                    "GameplayCategory");
        }

        var result = new JsonObject
        {
            ["schemaVersion"] = SchemaVersion,
            ["identity"] = identity
        };

        var source = new JsonObject();

        foreach (var property in legacy)
        {
            if (IdentityFields.Contains(property.Key))
            {
                continue;
            }

            if (GridFields.Contains(property.Key))
            {
                throw new InvalidDataException(
                    $"TypeID {typeId}: reserved field " +
                    property.Key);
            }

            if (_fieldGroups.TryGetValue(
                    property.Key,
                    out string? groupName))
            {
                if (result[groupName] is not JsonObject group)
                {
                    group = new JsonObject();

                    result[groupName] = group;
                }

                group.Add(
                    property.Key,
                    property.Value?.DeepClone());
            }
            else
            {
                source.Add(
                    property.Key,
                    property.Value?.DeepClone());
            }
        }

        result["source"] = source;

        return result;
    }

    public JsonObject ConvertToLegacy(JsonObject item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (ReadRequiredInt(item, "schemaVersion") !=
            SchemaVersion)
        {
            throw new InvalidDataException(
                "Unsupported item schema version.");
        }

        JsonObject identity = ReadRequiredObject(
            item,
            "identity");

        int typeId = ReadRequiredInt(identity, "typeId");

        int categoryId = ReadRequiredInt(
            identity,
            "categoryId");

        int legacyCategoryId = ReadRequiredInt(
            identity,
            "legacyCategoryId");

        if (typeId < 0 ||
            categoryId < FirstCategoryId ||
            legacyCategoryId < 0)
        {
            throw new InvalidDataException(
                $"Invalid item identity: {typeId}");
        }

        var legacy = new JsonObject
        {
            ["TypeID"] = typeId,
            ["Category"] = legacyCategoryId
        };

        if (identity.ContainsKey("gameplayCategoryId"))
        {
            legacy["GameplayCategory"] =
                ReadRequiredInt(
                    identity,
                    "gameplayCategoryId");
        }

        JsonObject source = ReadRequiredObject(
            item,
            "source");

        foreach (var property in source)
        {
            if (IdentityFields.Contains(property.Key) ||
                GridFields.Contains(property.Key) ||
                _fieldGroups.ContainsKey(property.Key))
            {
                throw new InvalidDataException(
                    $"TypeID {typeId}: misplaced source field " +
                    property.Key);
            }

            legacy.Add(
                property.Key,
                property.Value?.DeepClone());
        }

        foreach (var section in item)
        {
            if (section.Key is
                "schemaVersion" or "identity" or "source")
            {
                continue;
            }

            if (section.Key == CatalogV2IconSettings.SectionName)
            {
                _ = CatalogV2IconSettings.Read(item);
                continue;
            }

            if (!AllowedGroups.Contains(section.Key) ||
                section.Value is not JsonObject group)
            {
                throw new InvalidDataException(
                    $"TypeID {typeId}: invalid section " +
                    section.Key);
            }

            if (section.Key == "inventory")
            {
                ValidateGrid(group);
            }

            foreach (var property in group)
            {
                if (section.Key == "inventory" &&
                    GridFields.Contains(property.Key))
                {
                    continue;
                }

                if (!_fieldGroups.TryGetValue(
                        property.Key,
                        out string? expectedGroup) ||
                    expectedGroup != section.Key)
                {
                    throw new InvalidDataException(
                        $"TypeID {typeId}: invalid field location " +
                        $"{section.Key}/{property.Key}");
                }

                if (legacy.ContainsKey(property.Key))
                {
                    throw new InvalidDataException(
                        $"TypeID {typeId}: duplicate field " +
                        property.Key);
                }

                legacy.Add(
                    property.Key,
                    property.Value?.DeepClone());
            }
        }

        return legacy;
    }

    private static void ValidateGrid(JsonObject inventory)
    {
        int declared = GridFields.Count(
            inventory.ContainsKey);

        if (declared == 0)
        {
            return;
        }

        if (declared != GridFields.Count ||
            ReadRequiredInt(inventory, "gridWidth") < 1 ||
            ReadRequiredInt(inventory, "gridHeight") < 1 ||
            inventory["canRotate"] is not JsonValue rotation ||
            !rotation.TryGetValue<bool>(out _))
        {
            throw new InvalidDataException(
                "Invalid inventory grid definition.");
        }

        CatalogV2GridRules.Validate(
            new CatalogV2Grid(
                ReadRequiredInt(inventory, "gridWidth"),
                ReadRequiredInt(inventory, "gridHeight"),
                inventory["canRotate"]!.GetValue<bool>()));
    }

    private static JsonObject ReadRequiredObject(
        JsonObject source,
        string key)
    {
        return source[key] as JsonObject
            ?? throw new InvalidDataException(
                $"Missing object: {key}");
    }

    private static int ReadRequiredInt(
        JsonObject source,
        string key)
    {
        if (source[key] is JsonValue value &&
            value.TryGetValue<int>(out int result))
        {
            return result;
        }

        throw new InvalidDataException(
            $"Missing or invalid integer: {key}");
    }
}
