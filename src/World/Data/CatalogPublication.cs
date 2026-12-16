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
    private static readonly HashSet<string> ItemMetadata = new(StringComparer.Ordinal)
    {
        "effects.json", "shopAttaches.json", "field-groups.json", "layout-plan.json",
        "legacy/categories.json", "legacy/draft-manifest.json", "legacy/overrides.json", "legacy/source-manifest.json",
        "schemas/category-v2.schema.json", "schemas/item-v2.schema.json",
        "legacy/schemas/typed-json.schema.json", "legacy/schemas/item.schema.json", "legacy/schemas/manifest.schema.json",
        "legacy/schemas/categories.schema.json", "legacy/schemas/effects.schema.json", "legacy/schemas/integration.schema.json"
    };

    /// <summary>Local development uses the working source; deployed packages remain explicit immutable inputs.</summary>
    public static string ResolvePackageRoot(AssetPaths assets, string configuredRoot, bool serverAudience)
    {
        string applicationRoot = Path.GetFullPath(Path.Combine(assets.Root, ".."));
        string conventionalRoot = Path.Combine(applicationRoot, serverAudience ? "server-data" : "public-data");
        string configured = Path.TrimEndingDirectorySeparator(Path.GetFullPath(configuredRoot));
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        string manifestPath = Path.Combine(assets.Root, "items", "manifest.json");
        if (!configured.Equals(conventionalRoot, comparison) || !File.Exists(manifestPath)) return configured;
        using var manifest = JsonDocument.Parse(File.ReadAllBytes(manifestPath));
        var source = manifest.RootElement;
        if (!source.TryGetProperty("catalogFormat", out var format) || format.GetString() != "typed-json-v2"
            || !source.TryGetProperty("packageKind", out var kind) || kind.GetString() != "source"
            || !source.TryGetProperty("status", out var status) || status.GetString() != "active") return configured;
        var publication = Publish(assets, Path.Combine(applicationRoot, "catalog-publications"));
        return serverAudience ? publication.ServerDirectory : publication.PublicDirectory;
    }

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
        if (!database.IsV2Catalog || itemManifest["packageKind"]?.GetValue<string>() != "source"
            || itemManifest["status"]?.GetValue<string>() != "active")
            throw new InvalidDataException("Publication requires the active working V2 source catalog.");
        foreach (JsonNode? row in itemManifest["files"]?.AsArray() ?? throw new InvalidDataException("Missing item manifest files."))
        {
            string relative = row?["path"]?.GetValue<string>() ?? throw new InvalidDataException("Missing item file path.");
            string kind = row?["kind"]?.GetValue<string>() ?? throw new InvalidDataException("Missing item file kind.");
            bool definition = kind is "item" or "category" && relative.StartsWith("definitions/", StringComparison.Ordinal)
                && relative.EndsWith(".json", StringComparison.Ordinal);
            if (!definition && !ItemMetadata.Contains(relative))
                throw new InvalidDataException($"Item file outside publication allowlist: {relative}");
            byte[] bytes = ReadHash(itemRoot, relative, row!["sha256"]!.GetValue<string>());
            server.Add("packs/items/" + relative, bytes);
        }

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
            typeId = item.TypeId, itemClass = item.Class.ToString(), categoryId = database.GetCatalogCategoryId(item.TypeId),
            name = item.Name, shortName = item.ShortName, description = item.Description,
            iconPath = item.IconPath, shopIconPath = item.ShopIconPath,
            modelPath = item.ModelPath, floorModelPath = item.FloorModelPath, modelNames = item.ModelNames,
            grid = database.GetV2Grid(item.TypeId)
        }), JsonOptions));
        display.Add("packs/display/categories.json", JsonSerializer.SerializeToUtf8Bytes(database.CatalogV2Categories.Select(category => new
        {
            id = category.Id, parentId = category.ParentId, name = category.NameRu,
            nameEn = category.NameEn, nameRu = category.NameRu, icon = category.Icon, sortOrder = category.SortOrder,
            classes = category.AllowedClasses.Select(itemClass => itemClass.ToString()),
            visibleInInventory = category.VisibleInInventory, visibleInShop = category.VisibleInShop
        }), JsonOptions));
        CopyImportedModelResources(assets, database, display);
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
        try { Directory.Move(staging, destination); }
        catch (IOException) when (Directory.Exists(destination))
        {
            // Client and server can prepare the same content version concurrently.
            VerifyExisting(destination, display, server);
            string checkedStaging = Path.GetFullPath(staging);
            string checkedOutput = Path.TrimEndingDirectorySeparator(Path.GetFullPath(output)) + Path.DirectorySeparatorChar;
            if (checkedStaging.StartsWith(checkedOutput, StringComparison.OrdinalIgnoreCase)
                && Path.GetFileName(checkedStaging).StartsWith(".publication-", StringComparison.Ordinal))
                Directory.Delete(checkedStaging, recursive: true);
        }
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
            ["format"] = audience == "public-display" ? "display-json-v1" : "typed-json-v2",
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

    private static void CopyImportedModelResources(AssetPaths assets, ItemDatabase database, SortedDictionary<string, byte[]> display)
    {
        string[] prefixes = ["characters2/new_weapons/", "characters2/new_items/", "characters2/new_clothing/", "characters2/imported/"];
        string[] extensions = [".model", ".visual", ".primitives", ".dds", ".thm"];
        // Icons can live outside the model directory. Include only referenced files.
        foreach (string icon in database.AllItems.SelectMany(item => new[] { item.IconPath, item.ShopIconPath }).Distinct())
        {
            if (!icon.EndsWith(".dds", StringComparison.OrdinalIgnoreCase) ||
                !prefixes.Any(prefix => icon.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))) continue;
            string path = AssetPathResolver.Resolve(assets.Root, icon);
            string relative = Path.GetRelativePath(assets.Root, path).Replace('\\', '/');
            if (prefixes.Any(prefix => relative.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) && File.Exists(path))
                display.TryAdd("packs/" + relative, File.ReadAllBytes(path));
        }
        var directories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string reference in database.AllItems.SelectMany(item => new[] { item.ModelPath, item.FloorModelPath }.Concat(item.ModelNames)))
        {
            string relative = reference.Replace('\\', '/');
            if (!prefixes.Any(prefix => relative.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))) continue;
            string model = AssetPathResolver.Resolve(assets.Root, relative);
            string directory = Path.GetDirectoryName(model)!;
            if (!File.Exists(model) || !directories.Add(directory)) continue;
            foreach (string file in Directory.EnumerateFiles(directory, "*", new EnumerationOptions
            {
                RecurseSubdirectories = true, IgnoreInaccessible = false, AttributesToSkip = FileAttributes.ReparsePoint
            }))
            {
                if (!extensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase)) continue;
                string key = "packs/" + Path.GetRelativePath(assets.Root, file).Replace('\\', '/');
                display.TryAdd(key, File.ReadAllBytes(file));
            }
        }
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
