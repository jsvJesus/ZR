using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Items;

namespace ZoneReborn.World.Data;

public sealed record CatalogPublicationResult(string Version, string PublicDirectory, string ServerDirectory, int PublicFiles, int ServerFiles);

/// <summary>Creates a local, versioned publication preview. It never deploys or uploads files.</summary>
public static class CatalogPublication
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    private static readonly HashSet<string> ItemFiles = new(StringComparer.Ordinal)
    {
        "definitions/ammo.json", "definitions/artifacts.json", "definitions/consumables.json",
        "definitions/clothing.json", "definitions/explosives.json", "definitions/gadgets.json",
        "definitions/loot.json", "definitions/parts.json", "definitions/weapons.json", "effects.json"
    };
    private static readonly HashSet<string> ItemSchemas = new(StringComparer.Ordinal)
    {
        "schemas/typed-json.schema.json", "schemas/item.schema.json", "schemas/manifest.schema.json",
        "schemas/categories.schema.json", "schemas/effects.schema.json", "schemas/integration.schema.json"
    };

    public static CatalogPublicationResult Publish(AssetPaths assets, string outputDirectory)
    {
        ArgumentNullException.ThrowIfNull(assets);
        string output = Path.GetFullPath(outputDirectory);
        string assetRoot = Path.GetFullPath(assets.Root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if ((output.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar).StartsWith(assetRoot, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
            throw new InvalidDataException("Choose a publication directory outside the working packs directory.");

        // A fresh editor snapshot validates current files and reflects saved edits.
        string itemRoot = Path.Combine(assets.Root, "items");
        string itemManifestPath = Path.Combine(itemRoot, "manifest.json");
        byte[] capturedManifest = File.ReadAllBytes(itemManifestPath);
        ItemDatabase database = ItemDatabase.ReadForEditor(assets);
        JsonObject itemManifest = JsonNode.Parse(capturedManifest)?.AsObject()
            ?? throw new InvalidDataException("Missing item manifest.");
        string catalogVersion = itemManifest["catalogVersion"]?.GetValue<string>()
            ?? throw new InvalidDataException("Item catalog has no version.");
        var server = new SortedDictionary<string, byte[]>(StringComparer.Ordinal);
        var display = new SortedDictionary<string, byte[]>(StringComparer.Ordinal);
        foreach (JsonNode? row in itemManifest["files"]?.AsArray() ?? throw new InvalidDataException("Missing item manifest files."))
        {
            string relative = row?["path"]?.GetValue<string>() ?? throw new InvalidDataException("Missing item file path.");
            if (!ItemFiles.Contains(relative)) throw new InvalidDataException($"Item file outside publication allowlist: {relative}");
            byte[] bytes = ReadHash(itemRoot, relative, row!["sha256"]!.GetValue<string>());
            server.Add("packs/items/" + relative, bytes);
        }
        if (server.Count != ItemFiles.Count) throw new InvalidDataException("Item publication requires all nine classes and effects exactly once.");
        string categoryPath = itemManifest["categoriesPath"]?.GetValue<string>() ?? "categories.json";
        if (categoryPath != "categories.json") throw new InvalidDataException("Unexpected category publication path.");
        server.Add("packs/items/categories.json", ReadHash(itemRoot, categoryPath, itemManifest["categoriesSha256"]!.GetValue<string>()));
        if (itemManifest["attachmentsPath"]?.GetValue<string>() != "shopAttaches.json")
            throw new InvalidDataException("Unexpected attachment profile publication path.");
        server.Add("packs/items/shopAttaches.json", ReadHash(itemRoot, "shopAttaches.json", itemManifest["attachmentsSha256"]!.GetValue<string>()));
        var schemaPaths = new HashSet<string>(StringComparer.Ordinal);
        foreach (JsonNode? schema in itemManifest["schemaFiles"]?.AsArray() ?? throw new InvalidDataException("Missing item schema index."))
        {
            string relative = schema?["path"]?.GetValue<string>() ?? "";
            if (!ItemSchemas.Contains(relative) || !schemaPaths.Add(relative))
                throw new InvalidDataException($"Unexpected or duplicate item schema: {relative}");
            server.Add("packs/items/" + relative, ReadHash(itemRoot, relative, schema!["sha256"]!.GetValue<string>()));
        }
        if (!schemaPaths.SetEquals(ItemSchemas)) throw new InvalidDataException("Item schema index is incomplete.");

        byte[] integration = JsonSerializer.SerializeToUtf8Bytes(new
        {
            schemaVersion = 1, catalogVersion,
            items = database.AllItems.OrderBy(item => item.TypeId).Select(item => new
            {
                typeId = item.TypeId, isReady = RequireIntegration(item).IsReady && item.ReferenceIssues.Count == 0, status = item.ReferenceIssues.Count == 0 ? RequireIntegration(item).Status : "blocked-references",
                issues = RequireIntegration(item).Issues.Concat(item.ReferenceIssues).ToArray(), slots = RequireIntegration(item).Slots, customizationGroup = RequireIntegration(item).CustomizationGroup
            })
        }, JsonOptions);
        server.Add("packs/items/integration.json", integration);
        itemManifest["packageKind"] = "server";
        itemManifest["integrationPath"] = "integration.json";
        itemManifest["integrationSha256"] = Hash(integration);
        server.Add("packs/items/manifest.json", Encoding.UTF8.GetBytes(itemManifest.ToJsonString(JsonOptions)));

        // Only these known display fields cross the public boundary. Unknown
        // source fields, mechanics, cost/rewards, effects, editor data and shop
        // group probabilities stay in the authoritative package.
        display.Add("packs/display/items.json", JsonSerializer.SerializeToUtf8Bytes(database.AllItems.OrderBy(item => item.TypeId).Select(item => new
        {
            typeId = item.TypeId, itemClass = item.Class.ToString(), categoryId = item.CategoryId,
            name = item.Name, shortName = item.ShortName, description = item.Description,
            iconPath = item.IconPath, shopIconPath = item.ShopIconPath,
            modelPath = item.ModelPath, floorModelPath = item.FloorModelPath, modelNames = item.ModelNames
        }), JsonOptions));
        display.Add("packs/display/categories.json", JsonSerializer.SerializeToUtf8Bytes(database.Categories.Categories.Select(category => new
        {
            id = category.Id, parentId = category.ParentId, name = category.Name,
            localizationKey = category.LocalizationKey, classes = category.Classes.Select(itemClass => itemClass.ToString())
        }), JsonOptions));
        string npcPath = Path.Combine(assets.Root, "config", "npc-catalog.json");
        if (File.Exists(npcPath))
        {
            byte[] npcBytes = File.ReadAllBytes(npcPath);
            using JsonDocument npcs = JsonDocument.Parse(npcBytes);
            var records = npcs.RootElement.GetProperty("records").EnumerateObject()
                .Where(record => record.Name != "!!default")
                .Select(record => new
                {
                    templateId = record.Name,
                    npcId = record.Value.GetProperty("npcID").GetInt32(),
                    englishName = NpcText(record.Value, "en_name"), russianName = NpcText(record.Value, "ru_name"),
                    headPreset = NpcText(record.Value, "head_preset_name")
                }).ToArray();
            display.Add("packs/display/npcs.json", JsonSerializer.SerializeToUtf8Bytes(records, JsonOptions));
            server.Add("packs/config/npc-catalog.json", npcBytes);
        }
        CopySubsystem(assets.Root, "data", "public", display);
        string projectRoot = Path.GetFullPath(Path.Combine(assets.Root, "..", ".."));
        string privateRoot = Path.Combine(projectRoot, "server", "Data");
        if (Directory.Exists(privateRoot)) CopySubsystemRoot(privateRoot, "server-private", "Data", server);
        if (!File.ReadAllBytes(itemManifestPath).AsSpan().SequenceEqual(capturedManifest))
            throw new InvalidDataException("Item catalog changed during publication; retry after the save completes.");

        // The same digest identifies the complete pair, including private data
        // and the readiness snapshot, without disclosing private file names.
        string version = Hash(Encoding.UTF8.GetBytes("publication-v2\n" + string.Join("\n", display.Select(file => "public/" + file.Key + ":" + Hash(file.Value))
            .Concat(server.Select(file => "server/" + file.Key + ":" + Hash(file.Value))))));
        display.Add("manifest.json", PackageManifest(version, catalogVersion, "public-display", display));
        server.Add("manifest.json", PackageManifest(version, catalogVersion, "server", server, Hash(display["manifest.json"])));
        string destination = TypedJson.ResolveChildPath(output, version);
        if (Directory.Exists(destination))
        {
            VerifyExisting(destination, display, server);
            return new(version, Path.Combine(destination, "public"), Path.Combine(destination, "server"), display.Count, server.Count);
        }
        Directory.CreateDirectory(output);
        string staging = TypedJson.ResolveChildPath(output, ".publication-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(staging);
        // Staging is deliberately retained on failure for diagnosis; no partial
        // version directory becomes visible to consumers.
        WriteFiles(Path.Combine(staging, "public"), display);
        WriteFiles(Path.Combine(staging, "server"), server);
        Directory.Move(staging, destination);
        return new(version, Path.Combine(destination, "public"), Path.Combine(destination, "server"), display.Count, server.Count);
    }

    private static byte[] PackageManifest(string version, string catalogVersion, string audience, SortedDictionary<string, byte[]> files, string? publicManifestSha256 = null)
    {
        JsonObject manifest = new()
        {
            ["schemaVersion"] = 1,
            ["dataVersion"] = version,
            ["catalogVersion"] = catalogVersion,
            ["audience"] = audience,
            ["format"] = audience == "public-display" ? "display-json-v1" : "typed-json-v1",
            ["files"] = JsonSerializer.SerializeToNode(files.Select(file => new { path = file.Key, sha256 = Hash(file.Value) }), JsonOptions)
        };
        if (audience == "server")
            manifest["publicManifestSha256"] = publicManifestSha256
                ?? throw new InvalidDataException("A server package requires the public manifest hash.");
        return JsonSerializer.SerializeToUtf8Bytes(manifest, JsonOptions);
    }

    private static byte[] ReadHash(string root, string relative, string expected)
    {
        byte[] bytes = File.ReadAllBytes(TypedJson.ResolveChildPath(root, relative));
        if (Hash(bytes) != expected) throw new InvalidDataException($"{root}/{relative}: checksum mismatch.");
        return bytes;
    }

    private static void CopySubsystem(string packsRoot, string relative, string audience, SortedDictionary<string, byte[]> files) =>
        CopySubsystemRoot(Path.Combine(packsRoot, relative), audience, "packs/" + relative, files);

    private static void CopySubsystemRoot(string root, string audience, string prefix, SortedDictionary<string, byte[]> files)
    {
        byte[] bytes = File.ReadAllBytes(Path.Combine(root, "manifest.json"));
        using JsonDocument document = JsonDocument.Parse(bytes);
        JsonElement manifest = document.RootElement;
        if (manifest.GetProperty("schemaVersion").GetInt32() != 1 || manifest.GetProperty("audience").GetString() != audience ||
            manifest.GetProperty("policy").GetString() != "explicit-public-allowlist-v1")
            throw new InvalidDataException($"{root}: incompatible subsystem manifest.");
        foreach (JsonElement row in manifest.GetProperty("files").EnumerateArray())
        {
            string relative = row.GetProperty("path").GetString()!;
            if (audience == "public" && (relative != "cameras/tracker_global.json" || row.GetProperty("sourcePath").GetString() != "sdk/scripts/common/data/items_pyson/tracker_global.pyson"))
                throw new InvalidDataException($"{root}/{relative}: source is not approved for public distribution.");
            if (audience == "server-private" && !relative.StartsWith("imported/", StringComparison.Ordinal))
                throw new InvalidDataException($"{root}/{relative}: private distribution accepts imported snapshots only.");
            files.Add(prefix + "/" + relative, ReadHash(root, relative, row.GetProperty("sha256").GetString()!));
            string schema = row.GetProperty("schema").GetString()!;
            if (audience == "public" && schema != "schemas/cameras.schema.json")
                throw new InvalidDataException($"{root}/{schema}: schema is outside the public allowlist.");
            if (!schema.StartsWith("schemas/", StringComparison.Ordinal) || !schema.EndsWith(".schema.json", StringComparison.Ordinal))
                throw new InvalidDataException($"{root}: invalid subsystem schema path.");
            byte[] schemaBytes = ReadHash(root, schema, row.GetProperty("schemaSha256").GetString()!);
            if (files.TryGetValue(prefix + "/" + schema, out byte[]? priorSchema) && !priorSchema.AsSpan().SequenceEqual(schemaBytes))
                throw new InvalidDataException($"{root}/{schema}: conflicting schema checksum.");
            files.TryAdd(prefix + "/" + schema, schemaBytes);
        }
        files.Add(prefix + "/manifest.json", bytes);
    }

    private static void WriteFiles(string root, SortedDictionary<string, byte[]> files)
    {
        foreach (var file in files)
        {
            string path = TypedJson.ResolveChildPath(root, file.Key);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using FileStream stream = new(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            stream.Write(file.Value);
        }
    }

    private static void VerifyExisting(string root, SortedDictionary<string, byte[]> display, SortedDictionary<string, byte[]> server)
    {
        foreach (var audience in new[] { ("public", display), ("server", server) })
        {
            string directory = TypedJson.ResolveChildPath(root, audience.Item1);
            var expected = audience.Item2.Keys.ToHashSet(StringComparer.Ordinal);
            foreach (var file in audience.Item2) ReadHash(directory, file.Key, Hash(file.Value));
            if (Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories).Any(path => !expected.Contains(Path.GetRelativePath(directory, path).Replace('\\', '/'))))
                throw new InvalidDataException($"{directory}: existing publication contains extra files; retained unchanged.");
        }
    }

    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private static ItemIntegrationStatus RequireIntegration(ItemDefinition item) => item.Integration
        ?? throw new InvalidDataException($"TypeID {item.TypeId}: missing integration audit.");

    private static string NpcText(JsonElement value, string property) =>
        value.TryGetProperty(property, out JsonElement text) && text.ValueKind == JsonValueKind.String ? text.GetString() ?? "" : "";
}
