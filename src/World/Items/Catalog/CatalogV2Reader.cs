using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using ZoneReborn.World.Data;

namespace ZoneReborn.World.Items;

internal sealed record CatalogV2ReadResult(
    string Directory,
    JsonObject Manifest,
    string Fingerprint,
    JsonObject LegacyCategories,
    List<object?> Effects,
    List<object?> Attachments,
    IReadOnlyList<CatalogV2Category> Categories,
    Dictionary<int, CatalogV2ItemInfo> Items,
    Dictionary<ItemClass, List<object?>> Tables);

internal static class CatalogV2Reader
{
    private sealed record IndexedFile(
        string Kind,
        string Sha256,
        byte[] Bytes);

    private static readonly Regex KeyPattern = new(
        "^[a-z0-9_]+$",
        RegexOptions.CultureInvariant);

    internal static CatalogV2ReadResult Read(
        string directory,
        CancellationToken cancellationToken = default)
    {
        directory = Path.GetFullPath(directory);

        byte[] manifestBytes = File.ReadAllBytes(
            TypedJson.ResolveChildPath(directory, "manifest.json"));

        JsonObject manifest = ParseObject(manifestBytes);

        if (ReadInt(manifest, "schemaVersion") !=
                CatalogV2Format.SchemaVersion ||
            ReadString(manifest, "catalogFormat") !=
                "typed-json-v2" ||
            ReadString(manifest, "packageKind") is not ("source" or "server") ||
            ReadString(manifest, "status") is not ("active" or "staged") ||
            (ReadString(manifest, "packageKind") == "server" && ReadString(manifest, "status") != "active"))
        {
            throw new InvalidDataException(
                "Expected a V2 source or authoritative server catalog.");
        }

        Dictionary<string, IndexedFile> files = ReadIndex(
            directory,
            manifest,
            cancellationToken);

        VerifyCatalogVersion(manifest, files);

        const string definitionsPath = "definitions";

        if (ReadString(manifest, "definitionsPath") != definitionsPath)
        {
            throw new InvalidDataException(
                "Invalid definitions directory.");
        }

        VerifyDefinitionIndex(directory, files);

        var format = new CatalogV2Format(
            ParseObject(
                GetFile(
                    files,
                    ReadString(manifest, "fieldGroupsPath"),
                    "migration-metadata")));

        var categories = ReadCategories(files);

        if (categories.Count != ReadInt(manifest, "categoryCount"))
        {
            throw new InvalidDataException(
                "V2 category count mismatch.");
        }

        var items = new Dictionary<int, CatalogV2ItemInfo>();

        var keys = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        var tables = Enum.GetValues<ItemClass>()
            .ToDictionary(
                itemClass => itemClass,
                _ => new List<object?>());

        foreach (var entry in files
                     .Where(pair => pair.Value.Kind == "item")
                     .OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();

            JsonObject document = ParseObject(
                entry.Value.Bytes);

            JsonObject identity = ReadObject(
                document,
                "identity");

            int typeId = ReadInt(identity, "typeId");
            int categoryId = ReadInt(identity, "categoryId");

            string key = ReadString(identity, "key");

            ItemClass itemClass = ParseClass(
                ReadString(identity, "itemClass"));

            if (typeId < 0 ||
                !KeyPattern.IsMatch(key) ||
                !key.EndsWith(
                    "_" + typeId.ToString(CultureInfo.InvariantCulture),
                    StringComparison.Ordinal) ||
                !keys.Add(key))
            {
                throw new InvalidDataException(
                    $"Invalid or duplicate item key: {key}");
            }

            if (!categories.TryGetValue(
                    categoryId,
                    out var category) ||
                !category.AllowedClasses.Contains(itemClass))
            {
                throw new InvalidDataException(
                    $"TypeID {typeId}: incompatible category.");
            }

            string categoryPath = category.Key.Replace('.', '/');

            string expectedPath =
                $"{definitionsPath}/{categoryPath}/{key}.json";

            if (entry.Key != expectedPath)
            {
                throw new InvalidDataException(
                    $"TypeID {typeId}: invalid definition path.");
            }

            JsonObject restored = format.ConvertToLegacy(document);

            using JsonDocument legacyDocument = JsonDocument.Parse(
                restored.ToJsonString(),
                new JsonDocumentOptions
                {
                    MaxDepth = 256
                });

            if (TypedJson.Decode(
                    legacyDocument.RootElement,
                    cancellationToken)
                is not Dictionary<object, object?> data)
            {
                throw new InvalidDataException(
                    $"TypeID {typeId}: invalid legacy data.");
            }

            CatalogV2Grid? grid = ReadGrid(document);

            var info = new CatalogV2ItemInfo(
                typeId,
                key,
                itemClass,
                categoryId,
                entry.Key,
                grid)
            {
                IconSettings = CatalogV2IconSettings.Read(document)
            };

            if (!items.TryAdd(typeId, info))
            {
                throw new InvalidDataException(
                    $"Duplicate TypeID: {typeId}");
            }

            tables[itemClass].Add(data);
        }

        if (items.Count != ReadInt(manifest, "totalItems"))
        {
            throw new InvalidDataException(
                "V2 item count mismatch.");
        }

        JsonObject classCounts = ReadObject(
            manifest,
            "classCounts");

        foreach (var table in tables)
        {
            if (table.Value.Count !=
                ReadInt(classCounts, table.Key.ToString()))
            {
                throw new InvalidDataException(
                    $"V2 class count mismatch: {table.Key}");
            }
        }

        JsonObject legacyCategories = ParseObject(
            GetFile(
                files,
                ReadString(manifest, "legacyCategoriesPath"),
                "legacy-category"));

        List<object?> effects = ReadTypedArray(
            GetFile(
                files,
                ReadString(manifest, "effectsPath"),
                "effects"),
            cancellationToken);

        List<object?> attachments = ReadTypedArray(
            GetFile(
                files,
                ReadString(manifest, "attachmentsPath"),
                "attachments"),
            cancellationToken);

        if (effects.Count != ReadInt(manifest, "effects"))
        {
            throw new InvalidDataException(
                "V2 effect count mismatch.");
        }

        byte[] currentManifest = File.ReadAllBytes(
            TypedJson.ResolveChildPath(directory, "manifest.json"));

        if (!manifestBytes.AsSpan().SequenceEqual(currentManifest))
        {
            throw new IOException(
                "V2 manifest changed during loading.");
        }

        return new CatalogV2ReadResult(
            directory,
            manifest,
            Hash(manifestBytes),
            legacyCategories,
            effects,
            attachments,
            Array.AsReadOnly(
                categories.Values
                    .OrderBy(category => category.Id)
                    .ToArray()),
            items,
            tables);
    }

    private static Dictionary<string, IndexedFile> ReadIndex(
        string directory,
        JsonObject manifest,
        CancellationToken cancellationToken)
    {
        var files = new Dictionary<string, IndexedFile>(
            StringComparer.Ordinal);

        var uniquePaths = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        foreach (JsonNode? node in ReadArray(manifest, "files"))
        {
            cancellationToken.ThrowIfCancellationRequested();

            JsonObject entry = node!.AsObject();

            string relative = ReadString(entry, "path");
            string kind = ReadString(entry, "kind");
            string expectedHash = ReadString(entry, "sha256");

            if (relative.Contains('\\') ||
                relative.Split('/').Any(
                    part => part is "" or "." or "..") ||
                relative is "manifest.json" or "migration-report.json" ||
                !uniquePaths.Add(relative))
            {
                throw new InvalidDataException(
                    $"Invalid or duplicate indexed path: {relative}");
            }

            string path = TypedJson.ResolveChildPath(
                directory,
                relative);

            byte[] bytes = File.ReadAllBytes(path);

            string actualHash = Hash(bytes);

            if (!string.Equals(
                    actualHash,
                    expectedHash,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException(
                    $"SHA256 mismatch: {relative}");
            }

            files.Add(
                relative,
                new IndexedFile(
                    kind,
                    actualHash,
                    bytes));
        }

        return files;
    }

    private static void VerifyCatalogVersion(
        JsonObject manifest,
        Dictionary<string, IndexedFile> files)
    {
        string content = string.Join(
            "\n",
            files.OrderBy(
                    pair => pair.Key,
                    StringComparer.Ordinal)
                .Select(pair =>
                    $"{pair.Key}:{pair.Value.Sha256}"));

        string version = Hash(
            Encoding.UTF8.GetBytes(content));

        if (version != ReadString(manifest, "catalogVersion"))
        {
            throw new InvalidDataException(
                "V2 catalog version mismatch.");
        }
    }

    private static void VerifyDefinitionIndex(
        string directory,
        Dictionary<string, IndexedFile> files)
    {
        var expected = files
            .Where(pair =>
                pair.Key.StartsWith(
                    "definitions/",
                    StringComparison.Ordinal))
            .Select(pair => pair.Key)
            .ToHashSet(StringComparer.Ordinal);

        if (files.Any(pair =>
                pair.Value.Kind is "item" or "category" &&
                !expected.Contains(pair.Key)) ||
            expected.Any(path =>
                files[path].Kind is not ("item" or "category")))
        {
            throw new InvalidDataException(
                "Invalid definition index.");
        }

        string definitionsRoot = TypedJson.ResolveChildPath(
            directory,
            "definitions");

        var actual = Directory
            .EnumerateFiles(
                definitionsRoot,
                "*",
                new EnumerationOptions
                {
                    RecurseSubdirectories = true,
                    IgnoreInaccessible = false,
                    AttributesToSkip = FileAttributes.ReparsePoint
                })
            .Select(path =>
                Path.GetRelativePath(directory, path)
                    .Replace('\\', '/'))
            .ToHashSet(StringComparer.Ordinal);

        if (!expected.SetEquals(actual))
        {
            throw new InvalidDataException(
                "Unindexed or missing definition files.");
        }
    }

    private static Dictionary<int, CatalogV2Category> ReadCategories(
        Dictionary<string, IndexedFile> files)
    {
        var categories = new Dictionary<int, CatalogV2Category>();

        var keys = new Dictionary<string, CatalogV2Category>(
            StringComparer.Ordinal);

        foreach (var entry in files.Where(
                     pair => pair.Value.Kind == "category"))
        {
            JsonObject document = ParseObject(
                entry.Value.Bytes);

            int id = ReadInt(document, "id");

            string key = ReadString(document, "key");

            if (ReadInt(document, "schemaVersion") != 2 ||
                id < CatalogV2Format.FirstCategoryId ||
                key.Split('.').Any(
                    part => !KeyPattern.IsMatch(part)) ||
                !document.ContainsKey("parentId") ||
                entry.Key !=
                    $"definitions/{key.Replace('.', '/')}/category.json")
            {
                throw new InvalidDataException(
                    $"Invalid category: {entry.Key}");
            }

            ItemClass[] classes = ReadArray(
                    document,
                    "allowedClasses")
                .Select(node =>
                    ParseClass(node!.GetValue<string>()))
                .ToArray();

            if (classes.Length == 0 ||
                classes.Distinct().Count() != classes.Length)
            {
                throw new InvalidDataException(
                    $"Invalid allowed classes: {key}");
            }

            JsonObject name = ReadObject(document, "name");

            JsonObject description = ReadObject(
                document,
                "description");

            string nameEn = ReadString(name, "en");
            string nameRu = ReadString(name, "ru");

            int sortOrder = ReadInt(document, "sortOrder");

            if (string.IsNullOrWhiteSpace(nameEn) ||
                string.IsNullOrWhiteSpace(nameRu) ||
                sortOrder < 0)
            {
                throw new InvalidDataException(
                    $"Invalid category properties: {key}");
            }

            var category = new CatalogV2Category(
                id,
                document["parentId"]?.GetValue<int>(),
                key,
                nameEn,
                nameRu,
                ReadString(description, "en"),
                ReadString(description, "ru"),
                document["icon"]?.GetValue<string>(),
                sortOrder,
                Array.AsReadOnly(classes),
                ReadBool(document, "visibleInInventory"),
                ReadBool(document, "visibleInEditor"),
                ReadBool(document, "visibleInShop"));

            if (!categories.TryAdd(id, category) ||
                !keys.TryAdd(key, category))
            {
                throw new InvalidDataException(
                    $"Duplicate category: {key}");
            }
        }

        foreach (CatalogV2Category category in categories.Values)
        {
            int separator = category.Key.LastIndexOf('.');

            if (separator < 0)
            {
                if (category.ParentId != null)
                {
                    throw new InvalidDataException(
                        $"Invalid root category: {category.Key}");
                }

                continue;
            }

            string parentKey = category.Key[..separator];

            if (!keys.TryGetValue(parentKey, out var parent) ||
                parent.Id != category.ParentId ||
                category.AllowedClasses
                    .Except(parent.AllowedClasses)
                    .Any())
            {
                throw new InvalidDataException(
                    $"Invalid category parent: {category.Key}");
            }
        }

        return categories;
    }

    private static CatalogV2Grid? ReadGrid(
        JsonObject document)
    {
        if (document["inventory"] is not JsonObject inventory ||
            !inventory.ContainsKey("gridWidth"))
        {
            return null;
        }

        return new CatalogV2Grid(
            ReadInt(inventory, "gridWidth"),
            ReadInt(inventory, "gridHeight"),
            ReadBool(inventory, "canRotate"));
    }

    private static List<object?> ReadTypedArray(
        byte[] bytes,
        CancellationToken cancellationToken)
    {
        using JsonDocument document = JsonDocument.Parse(
            bytes,
            new JsonDocumentOptions
            {
                MaxDepth = 256
            });

        return TypedJson.Decode(
                   document.RootElement,
                   cancellationToken) as List<object?>
               ?? throw new InvalidDataException(
                   "Expected typed JSON array.");
    }

    private static ItemClass ParseClass(string name)
    {
        if (!Enum.TryParse<ItemClass>(name, out var itemClass) ||
            !Enum.IsDefined(itemClass) ||
            itemClass.ToString() != name)
        {
            throw new InvalidDataException(
                $"Unknown item class: {name}");
        }

        return itemClass;
    }

    private static byte[] GetFile(
        Dictionary<string, IndexedFile> files,
        string path,
        string kind)
    {
        if (!files.TryGetValue(path, out var entry) ||
            entry.Kind != kind)
        {
            throw new InvalidDataException(
                $"Missing indexed {kind} file: {path}");
        }

        return entry.Bytes;
    }

    private static string Hash(byte[] bytes)
    {
        return Convert.ToHexString(
            SHA256.HashData(bytes)).ToLowerInvariant();
    }

    private static JsonObject ParseObject(byte[] bytes)
    {
        return JsonNode.Parse(
                   bytes,
                   documentOptions: new JsonDocumentOptions
                   {
                       MaxDepth = 256
                   }) as JsonObject
               ?? throw new InvalidDataException(
                   "Expected JSON object.");
    }

    private static JsonObject ReadObject(
        JsonObject source,
        string key)
    {
        return source[key] as JsonObject
            ?? throw new InvalidDataException(
                $"Missing object: {key}");
    }

    private static JsonArray ReadArray(
        JsonObject source,
        string key)
    {
        return source[key] as JsonArray
            ?? throw new InvalidDataException(
                $"Missing array: {key}");
    }

    private static string ReadString(
        JsonObject source,
        string key)
    {
        return source[key]?.GetValue<string>()
            ?? throw new InvalidDataException(
                $"Missing string: {key}");
    }

    private static int ReadInt(
        JsonObject source,
        string key)
    {
        return source[key]?.GetValue<int>()
            ?? throw new InvalidDataException(
                $"Missing integer: {key}");
    }

    private static bool ReadBool(
        JsonObject source,
        string key)
    {
        return source[key]?.GetValue<bool>()
            ?? throw new InvalidDataException(
                $"Missing boolean: {key}");
    }
}
