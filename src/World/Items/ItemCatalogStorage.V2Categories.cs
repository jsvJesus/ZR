using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using ZoneReborn.World.Data;

namespace ZoneReborn.World.Items;

internal sealed partial class ItemCatalogStorage
{
    private static readonly Regex V2CategoryKeyPattern = new(
        "^[a-z0-9_]{1,60}(\\.[a-z0-9_]{1,60})*$",
        RegexOptions.CultureInvariant);

    private static readonly Regex ReservedDirectoryPattern = new(
        "^(con|prn|aux|nul|com[1-9]|lpt[1-9])$",
        RegexOptions.CultureInvariant |
        RegexOptions.IgnoreCase);

    internal int SaveV2CategoryDefinition(
        CatalogV2Category definition)
    {
        RequireWritableV2();
        if (!IsV2)
        {
            throw new InvalidOperationException(
                "Expected a V2 source catalog.");
        }

        using FileStream writeLock =
            AcquireWriteLock(Directory);

        RecoverInterruptedSave(
            Directory,
            alreadyLocked: true);

        CatalogV2ReadResult current =
            CatalogV2Reader.Read(Directory);

        if (current.Fingerprint != _loadedFingerprint)
        {
            throw new InvalidOperationException(
                "The V2 catalog changed on disk. Reload it before saving.");
        }

        bool creating = definition.Id == 0;

        CatalogV2Category? original = creating
            ? null
            : current.Categories.FirstOrDefault(
                category => category.Id == definition.Id);

        if (!creating && original == null)
        {
            throw new InvalidDataException(
                $"Unknown category ID: {definition.Id}");
        }

        if (creating)
        {
            int id = checked(
                current.Categories
                    .Select(category => category.Id)
                    .DefaultIfEmpty(
                        CatalogV2Format.FirstCategoryId - 1)
                    .Max() + 1);

            definition = definition with
            {
                Id = id
            };
        }

        definition = NormalizeV2Category(definition);

        ValidateV2CategoryDefinition(
            current,
            definition,
            original);

        JsonObject manifest =
            current.Manifest.DeepClone().AsObject();

        JsonArray files = manifest["files"]!.AsArray();

        string newRelative =
            GetV2CategoryFilePath(definition.Key);

        string newPath = TypedJson.ResolveChildPath(
            Directory,
            newRelative);

        byte[] categoryBytes =
            JsonSerializer.SerializeToUtf8Bytes(
                BuildV2CategoryDocument(definition),
                V2WriteOptions);

        var pending = new Dictionary<string, byte[]?>(
            StringComparer.OrdinalIgnoreCase);

        if (creating)
        {
            EnsureV2TargetAvailable(newPath);

            pending.Add(
                newPath,
                categoryBytes);

            files.Add(new JsonObject
            {
                ["path"] = newRelative,
                ["sha256"] = Hash(categoryBytes),
                ["kind"] = "category"
            });

            manifest["categoryCount"] =
                current.Categories.Count + 1;
        }
        else if (original!.Key == definition.Key)
        {
            JsonObject entry = files
                .Select(node => node!.AsObject())
                .Single(value =>
                    RequireString(value, "path") == newRelative &&
                    RequireString(value, "kind") == "category");

            byte[] previous = ReadV2IndexedFile(entry);

            if (JsonNode.DeepEquals(
                    ReadV2Object(previous),
                    ReadV2Object(categoryBytes)))
            {
                return definition.Id;
            }

            pending.Add(
                newPath,
                categoryBytes);

            entry["sha256"] = Hash(categoryBytes);
        }
        else
        {
            PrepareV2CategoryMove(
                original,
                definition,
                files,
                pending,
                categoryBytes);
        }

        manifest["catalogVersion"] =
            CalculateV2CatalogVersion(files);

        string manifestPath = TypedJson.ResolveChildPath(
            Directory,
            "manifest.json");

        if (Hash(File.ReadAllBytes(manifestPath)) !=
            _loadedFingerprint)
        {
            throw new InvalidOperationException(
                "The V2 manifest changed during saving.");
        }

        pending.Add(
            manifestPath,
            JsonSerializer.SerializeToUtf8Bytes(
                manifest,
                V2WriteOptions));

        foreach (var file in pending)
        {
            if (file.Value != null)
            {
                System.IO.Directory.CreateDirectory(
                    Path.GetDirectoryName(file.Key)!);
            }
        }

        CommitV2StructureChanges(pending);

        return definition.Id;
    }

    private static CatalogV2Category NormalizeV2Category(
        CatalogV2Category definition)
    {
        return definition with
        {
            Key = definition.Key.Trim(),

            NameEn = definition.NameEn.Trim(),
            NameRu = definition.NameRu.Trim(),

            DescriptionEn = definition.DescriptionEn.Trim(),
            DescriptionRu = definition.DescriptionRu.Trim(),

            Icon = string.IsNullOrWhiteSpace(definition.Icon)
                ? null
                : definition.Icon.Trim().Replace('\\', '/'),

            AllowedClasses = Array.AsReadOnly(
                definition.AllowedClasses
                    .OrderBy(value => value)
                    .ToArray())
        };
    }

    private static void ValidateV2CategoryDefinition(
        CatalogV2ReadResult current,
        CatalogV2Category definition,
        CatalogV2Category? original)
    {
        if (definition.Id < CatalogV2Format.FirstCategoryId ||
            !V2CategoryKeyPattern.IsMatch(definition.Key) ||
            definition.Key.Split('.').Any(
                part => ReservedDirectoryPattern.IsMatch(part)))
        {
            throw new InvalidDataException(
                "Invalid category ID or system key.");
        }

        if (string.IsNullOrWhiteSpace(definition.NameEn) ||
            string.IsNullOrWhiteSpace(definition.NameRu) ||
            definition.SortOrder < 0)
        {
            throw new InvalidDataException(
                "Category names and sort order are invalid.");
        }

        var classes =
            definition.AllowedClasses.ToHashSet();

        if (classes.Count == 0 ||
            classes.Count != definition.AllowedClasses.Count ||
            classes.Any(value => !Enum.IsDefined(value)))
        {
            throw new InvalidDataException(
                "Invalid category classes.");
        }

        if (current.Categories.Any(category =>
                category.Id != definition.Id &&
                string.Equals(
                    category.Key,
                    definition.Key,
                    StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidDataException(
                "A category with this key already exists.");
        }

        if (definition.ParentId is int parentId)
        {
            CatalogV2Category parent = current.Categories
                .FirstOrDefault(value => value.Id == parentId)
                ?? throw new InvalidDataException(
                    "Unknown parent category.");

            if (parent.Id == definition.Id ||
                original != null &&
                parent.Key.StartsWith(
                    original.Key + ".",
                    StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "A category cannot be moved into its own subtree.");
            }

            int separator = definition.Key.LastIndexOf('.');

            if (separator < 0 ||
                definition.Key[..separator] != parent.Key)
            {
                throw new InvalidDataException(
                    "Category key does not match its parent.");
            }

            if (!classes.IsSubsetOf(parent.AllowedClasses))
            {
                throw new InvalidDataException(
                    "Category classes must be allowed by the parent.");
            }
        }
        else if (definition.Key.Contains('.'))
        {
            throw new InvalidDataException(
                "A root category cannot contain a parent path.");
        }

        foreach (CatalogV2ItemInfo item in current.Items.Values)
        {
            if (item.CategoryId == definition.Id &&
                !classes.Contains(item.Class))
            {
                throw new InvalidDataException(
                    $"Category contains incompatible TypeID {item.TypeId}.");
            }
        }

        foreach (CatalogV2Category child in current.Categories)
        {
            if (child.ParentId == definition.Id &&
                !classes.IsSupersetOf(child.AllowedClasses))
            {
                throw new InvalidDataException(
                    $"Category contains incompatible child {child.Key}.");
            }
        }
    }

    private void PrepareV2CategoryMove(
        CatalogV2Category original,
        CatalogV2Category definition,
        JsonArray files,
        Dictionary<string, byte[]?> pending,
        byte[] categoryBytes)
    {
        string oldPrefix =
            $"definitions/{original.Key.Replace('.', '/')}/";

        string newPrefix =
            $"definitions/{definition.Key.Replace('.', '/')}/";

        string newDirectory = TypedJson.ResolveChildPath(
            Directory,
            newPrefix.TrimEnd('/'));

        if (System.IO.Directory.Exists(newDirectory) &&
            System.IO.Directory.EnumerateFileSystemEntries(
                newDirectory).Any())
        {
            throw new IOException(
                "Target category directory is not empty.");
        }

        if (newPrefix.StartsWith(
                oldPrefix,
                StringComparison.OrdinalIgnoreCase) ||
            oldPrefix.StartsWith(
                newPrefix,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Overlapping category paths are not supported.");
        }

        JsonObject[] entries = files
            .Select(node => node!.AsObject())
            .Where(entry =>
                RequireString(entry, "path").StartsWith(
                    oldPrefix,
                    StringComparison.Ordinal))
            .ToArray();

        if (entries.Length == 0)
        {
            throw new InvalidDataException(
                "The category has no indexed files.");
        }

        foreach (JsonObject entry in entries)
        {
            string oldRelative =
                RequireString(entry, "path");

            string newRelative =
                newPrefix + oldRelative[oldPrefix.Length..];

            string oldPath = TypedJson.ResolveChildPath(
                Directory,
                oldRelative);

            string newPath = TypedJson.ResolveChildPath(
                Directory,
                newRelative);

            EnsureV2TargetAvailable(newPath);

            byte[] bytes = ReadV2IndexedFile(entry);

            string kind = RequireString(entry, "kind");

            if (kind == "category")
            {
                if (oldRelative ==
                    GetV2CategoryFilePath(original.Key))
                {
                    bytes = categoryBytes;
                }
                else
                {
                    JsonObject child =
                        ReadV2Object(bytes);

                    string key = RequireString(
                        child,
                        "key");

                    if (!key.StartsWith(
                            original.Key + ".",
                            StringComparison.Ordinal))
                    {
                        throw new InvalidDataException(
                            $"Invalid child category: {key}");
                    }

                    child["key"] =
                        definition.Key + key[original.Key.Length..];

                    bytes =
                        JsonSerializer.SerializeToUtf8Bytes(
                            child,
                            V2WriteOptions);
                }
            }
            else if (kind != "item")
            {
                throw new InvalidDataException(
                    $"Unexpected definition kind: {kind}");
            }

            pending.Add(
                newPath,
                bytes);

            pending.Add(
                oldPath,
                null);

            entry["path"] = newRelative;
            entry["sha256"] = Hash(bytes);
        }
    }

    private byte[] ReadV2IndexedFile(JsonObject entry)
    {
        string relative = RequireString(
            entry,
            "path");

        string path = TypedJson.ResolveChildPath(
            Directory,
            relative);

        byte[] bytes = File.ReadAllBytes(path);

        if (!string.Equals(
                Hash(bytes),
                RequireString(entry, "sha256"),
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                $"Catalog file changed: {relative}");
        }

        return bytes;
    }

    private static void EnsureV2TargetAvailable(
        string path)
    {
        if (File.Exists(path) ||
            System.IO.Directory.Exists(path))
        {
            throw new IOException(
                $"Target already exists: {path}");
        }
    }

    private static string GetV2CategoryFilePath(
        string key)
    {
        return
            $"definitions/{key.Replace('.', '/')}/category.json";
    }

    private static JsonObject BuildV2CategoryDocument(
        CatalogV2Category definition)
    {
        var classes = new JsonArray();

        foreach (ItemClass itemClass in definition.AllowedClasses)
        {
            classes.Add(itemClass.ToString());
        }

        return new JsonObject
        {
            ["schemaVersion"] =
                CatalogV2Format.SchemaVersion,

            ["id"] = definition.Id,

            ["key"] = definition.Key,

            ["parentId"] = definition.ParentId.HasValue
                ? JsonValue.Create(definition.ParentId.Value)
                : null,

            ["name"] = new JsonObject
            {
                ["en"] = definition.NameEn,
                ["ru"] = definition.NameRu
            },

            ["description"] = new JsonObject
            {
                ["en"] = definition.DescriptionEn,
                ["ru"] = definition.DescriptionRu
            },

            ["icon"] = definition.Icon,

            ["sortOrder"] = definition.SortOrder,

            ["allowedClasses"] = classes,

            ["visibleInInventory"] =
                definition.VisibleInInventory,

            ["visibleInEditor"] =
                definition.VisibleInEditor,

            ["visibleInShop"] =
                definition.VisibleInShop
        };
    }
}
