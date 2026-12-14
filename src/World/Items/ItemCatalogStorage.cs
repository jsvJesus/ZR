using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using ZoneReborn.World.Data;

namespace ZoneReborn.World.Items;

/// <summary>One validated disk snapshot. Mutations are made on a fresh private copy.</summary>
internal sealed partial class ItemCatalogStorage
{
    internal static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };
    internal string Directory { get; }
    internal JsonObject Manifest { get; }
    internal Dictionary<ItemClass, (JsonObject Manifest, List<object?> Records)> Tables { get; } = new();
    internal Dictionary<int, (ItemClass Class, Dictionary<object, object?> Data)> Records { get; } = new();
    internal List<object?> Effects { get; }
    internal HashSet<long> EffectIds { get; } = new();
    internal IReadOnlyDictionary<int, ItemIntegrationStatus>? PublishedIntegration { get; }
    internal Dictionary<string, List<int>> AttachmentProfiles { get; } = new(StringComparer.Ordinal);
    internal JsonObject CategoryDocument { get; }
    internal ItemCategoryCatalog Categories { get; set; }
    private readonly string _loadedFingerprint;

    private ItemCatalogStorage(string directory, CancellationToken cancellationToken)
    {
        Directory = Path.GetFullPath(directory);
        RecoverInterruptedSave(Directory);
        string manifestPath = Path.Combine(Directory, "manifest.json");
        Manifest = ReadObject(manifestPath);
        if (Manifest["schemaVersion"]?.GetValue<int>() != 1 || Manifest["catalogFormat"]?.GetValue<string>() != "typed-json-v1" ||
            string.IsNullOrWhiteSpace(Manifest["catalogVersion"]?.GetValue<string>()))
            throw new InvalidDataException($"{manifestPath}: unsupported schemaVersion/catalogFormat or missing catalogVersion.");
        var schemaPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (JsonNode? value in Manifest["schemaFiles"]?.AsArray() ?? throw new InvalidDataException($"{manifestPath}: missing schemaFiles."))
        {
            var schemaEntry = value?.AsObject() ?? throw new InvalidDataException($"{manifestPath}: invalid schema entry.");
            string schemaPath = VerifiedPath(schemaEntry, "path", "sha256");
            if (!schemaPaths.Add(schemaPath)) throw new InvalidDataException($"{manifestPath}: duplicate schema path {schemaPath}.");
            using var schema = JsonDocument.Parse(File.ReadAllBytes(schemaPath));
            if (schema.RootElement.ValueKind != JsonValueKind.Object) throw new InvalidDataException($"{schemaPath}: expected schema object.");
        }
        if (schemaPaths.Count < 6) throw new InvalidDataException($"{manifestPath}: incomplete schema index.");
        string categoryPath = VerifiedPath(Manifest, "categoriesPath", "categoriesSha256");
        CategoryDocument = ReadObject(categoryPath);
        if (CategoryDocument["schemaVersion"]?.GetValue<int>() != 1)
            throw new InvalidDataException($"{categoryPath}: unsupported category schemaVersion.");
        Categories = new ItemCategoryCatalog(CategoryDocument["categories"]?.Deserialize<ItemCategoryDefinition[]>(JsonOptions)
            ?? throw new InvalidDataException($"{categoryPath}: missing categories."));
        List<object?>? effects = null;
        var seenPaths = new HashSet<string>(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
        foreach (JsonNode? node in Manifest["files"]?.AsArray() ?? throw new InvalidDataException($"{manifestPath}: missing files."))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var entry = node?.AsObject() ?? throw new InvalidDataException($"{manifestPath}: invalid file record.");
            string path = VerifiedPath(entry, "path", "sha256");
            if (!seenPaths.Add(path)) throw new InvalidDataException($"{manifestPath}: duplicate file path {path}.");
            if (TypedJson.Read(path, cancellationToken) is not List<object?> records || entry["count"]?.GetValue<int>() != records.Count)
                throw new InvalidDataException($"{path}: invalid catalog array/count.");
            string name = entry["class"]?.GetValue<string>() ?? "";
            if (name == "EFFECTS")
            {
                if (effects != null) throw new InvalidDataException($"{path}: duplicate EFFECTS catalog.");
                effects = records;
                continue;
            }
            if (!Enum.TryParse(name, true, out ItemClass itemClass) || !Enum.IsDefined(itemClass) || !Tables.TryAdd(itemClass, (entry, records)))
                throw new InvalidDataException($"{path}: unknown or duplicate item class '{name}'.");
            foreach (object? record in records)
            {
                if (record is not Dictionary<object, object?> data || data.GetValueOrDefault("TypeID") is not long id || id < 0 || id > int.MaxValue)
                    throw new InvalidDataException($"{path}: invalid TypeID.");
                if (!Records.TryAdd((int)id, (itemClass, data))) throw new InvalidDataException($"{path}: duplicate TypeID {id}.");
                int category = data.GetValueOrDefault("Category") is long categoryId && categoryId is >= 0 and <= int.MaxValue ? (int)categoryId : -1;
                if (!Categories.Accepts(category, itemClass)) throw new InvalidDataException($"{path}, TypeID {id}: missing or incompatible category {category}.");
                if (data.TryGetValue("GameplayCategory", out object? rawGameplay) &&
                    (rawGameplay is not long gameplay || gameplay < 0 || gameplay > int.MaxValue || !Categories.Accepts((int)gameplay, itemClass)))
                    throw new InvalidDataException($"{path}, TypeID {id}: missing or incompatible gameplay category.");
            }
        }
        if (Tables.Count != Enum.GetValues<ItemClass>().Length || effects == null)
            throw new InvalidDataException($"{manifestPath}: all nine classes and effects must be declared.");
        Effects = effects;
        if (Manifest["effects"]?.GetValue<int>() != effects.Count)
            throw new InvalidDataException($"{manifestPath}: effects count mismatch.");
        foreach (object? value in Effects)
            if (value is not Dictionary<object, object?> effect || effect.GetValueOrDefault("EffectID") is not long id || id < 0 || !EffectIds.Add(id))
                throw new InvalidDataException($"{manifestPath}: invalid/duplicate EffectID.");
        int originalCount = Records.Values.Count(entry => Metadata(entry.Data).CustomClass == null);
        if (Manifest["originalItems"]?.GetValue<int>() != originalCount ||
            Manifest["totalItems"] is JsonNode total && total.GetValue<int>() != Records.Count)
            throw new InvalidDataException($"{manifestPath}: original/total item count mismatch.");

        string attachmentPath = VerifiedPath(
            Manifest,
            "attachmentsPath",
            "attachmentsSha256");

        if (TypedJson.Read(
                attachmentPath,
                cancellationToken) is not List<object?> profiles)
        {
            throw new InvalidDataException(
                $"{attachmentPath}: expected profile array.");
        }

        LoadAttachmentProfiles(profiles, attachmentPath);

        PublishedIntegration = ReadPublishedIntegration();
        _loadedFingerprint = Fingerprint();
    }

    private IReadOnlyDictionary<int, ItemIntegrationStatus>? ReadPublishedIntegration()
    {
        if (Manifest["packageKind"]?.GetValue<string>() != "server") return null;
        string integrationPath = VerifiedPath(Manifest, "integrationPath", "integrationSha256");
        JsonObject snapshot = ReadObject(integrationPath);
        if (snapshot["schemaVersion"]?.GetValue<int>() != 1 || snapshot["catalogVersion"]?.GetValue<string>() != Manifest["catalogVersion"]?.GetValue<string>())
            throw new InvalidDataException($"{integrationPath}: integration/catalog version mismatch.");
        var statuses = new Dictionary<int, ItemIntegrationStatus>();
        foreach (JsonNode? node in snapshot["items"]?.AsArray() ?? throw new InvalidDataException($"{integrationPath}: missing items."))
        {
            int id = node?["typeId"]?.GetValue<int>() ?? -1;
            var status = node?.Deserialize<ItemIntegrationStatus>(JsonOptions);
            if (status == null || status.Issues == null || status.Slots == null || string.IsNullOrWhiteSpace(status.Status) || status.IsReady && status.Issues.Count != 0 ||
                !Records.ContainsKey(id) || !statuses.TryAdd(id, status))
                throw new InvalidDataException($"{integrationPath}: invalid/duplicate integration TypeID {id}.");
        }
        if (statuses.Count != Records.Count) throw new InvalidDataException($"{integrationPath}: incomplete integration snapshot.");
        return statuses;
    }


    internal static ItemCatalogStorage Read(string directory, CancellationToken cancellationToken = default)
    {
        var storage = ReadV2(directory, cancellationToken);
        if (storage.Manifest["status"]?.GetValue<string>() != "active")
            throw new InvalidDataException("The working item catalog must be active V2.");
        return storage;
    }

    // Kept solely for explicit offline migration/recovery operations.
    internal static ItemCatalogStorage ReadLegacy(string directory, CancellationToken cancellationToken = default)
    {
        try { return new ItemCatalogStorage(directory, cancellationToken); }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or FormatException or OverflowException)
        { throw new InvalidDataException($"Invalid item catalog '{directory}': {exception.Message}", exception); }
    }

    private static JsonObject ReadObject(string path)
    {
        // The typed reader also rejects duplicate keys instead of silently selecting one.
        _ = TypedJson.Read(path);
        return JsonNode.Parse(File.ReadAllBytes(path)) as JsonObject ?? throw new InvalidDataException($"{path}: expected JSON object.");
    }

    private string VerifiedPath(JsonObject entry, string pathField, string hashField)
    {
        string relative = entry[pathField]?.GetValue<string>() ?? throw new InvalidDataException($"{Directory}: missing {pathField}.");
        string path = TypedJson.ResolveChildPath(Directory, relative);
        string hash = entry[hashField]?.GetValue<string>() ?? "";
        if (hash.Length != 64 || !hash.All(Uri.IsHexDigit) || !Hash(File.ReadAllBytes(path)).Equals(hash, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"{path}: SHA-256 mismatch or invalid {hashField}.");
        return path;
    }

    internal static ItemOverride Metadata(Dictionary<object, object?> source)
    {
        if (!source.TryGetValue("_editor", out object? value)) return new();
        return JsonSerializer.Deserialize<ItemOverride>(TypedJson.Write(value), JsonOptions)
            ?? throw new InvalidDataException("Invalid _editor metadata.");
    }

    internal static void SetMetadata(
        Dictionary<object, object?> source,
        ItemOverride metadata)
    {
        var updated =
            (Dictionary<object, object?>)TypedJson.Decode(
                JsonSerializer.SerializeToElement(
                    metadata with
                    {
                        Properties = null
                    },
                    JsonOptions))!;

        if (source.GetValueOrDefault("_editor")
            is Dictionary<object, object?> previous)
        {
            foreach (var pair in previous)
            {
                if (!updated.ContainsKey(pair.Key))
                {
                    updated[pair.Key] = pair.Value;
                }
            }
        }

        if (metadata.BackpackCapacity == null)
        {
            updated.Remove("backpackCapacity");
        }

        source["_editor"] = updated;
    }

    internal void Put(ItemClass itemClass, Dictionary<object, object?> data)
    {
        int id = checked((int)(long)data["TypeID"]!);
        if (Records.TryGetValue(id, out var previous))
        {
            if (previous.Class != itemClass) throw new InvalidDataException($"TypeID {id} belongs to {previous.Class}.");
            int index = Tables[itemClass].Records.IndexOf(previous.Data);
            Tables[itemClass].Records[index] = data;
        }
        else Tables[itemClass].Records.Add(data);
        Records[id] = (itemClass, data);
    }

    internal void Save()
    {
        if (IsV2) throw new InvalidOperationException("Use the V2 transactional save operations for the working catalog.");
        if (IsV2)
        {
            throw new InvalidOperationException(
                "V2 catalog is read-only until V2 storage is enabled.");
        }

        if (PublishedIntegration != null) throw new InvalidOperationException("Published server catalogs are read-only; edit and republish the source catalog.");
        using var writeLock = AcquireWriteLock(Directory);
        if (_loadedFingerprint != ReadFingerprint(Directory)) throw new InvalidOperationException("The catalog changed on disk. Reload it before saving.");
        // The rollback journal is durable before any destination changes. A process
        // interrupted between files is rolled back before the next catalog read.
        var pending = new Dictionary<string, byte[]>();
        foreach (var table in Tables.Values)
        {
            byte[] bytes = TypedJson.Write(table.Records);
            string path = TypedJson.ResolveChildPath(Directory, table.Manifest["path"]!.GetValue<string>());
            table.Manifest["sha256"] = Hash(bytes);
            table.Manifest["count"] = table.Records.Count;
            pending.Add(path, bytes);
        }
        CategoryDocument["categories"] = JsonSerializer.SerializeToNode(Categories.Categories, JsonOptions);
        byte[] categories = JsonSerializer.SerializeToUtf8Bytes(CategoryDocument, JsonOptions);
        pending.Add(TypedJson.ResolveChildPath(Directory, Manifest["categoriesPath"]!.GetValue<string>()), categories);
        Manifest["categoriesSha256"] = Hash(categories);
        Manifest["catalogVersion"] = Guid.NewGuid().ToString("N");
        Manifest["totalItems"] = Records.Count;
        string manifestPath = Path.Combine(Directory, "manifest.json");
        pending.Add(manifestPath, JsonSerializer.SerializeToUtf8Bytes(Manifest, JsonOptions));
        var previous = pending.Keys.ToDictionary(path => path, File.ReadAllBytes);
        string backupRelative = ".catalog-backup-" + Guid.NewGuid().ToString("N");
        string backupDirectory = TypedJson.ResolveChildPath(Directory, backupRelative);
        System.IO.Directory.CreateDirectory(backupDirectory);
        var entries = new JsonArray();
        foreach (var file in previous)
        {
            string backup = backupRelative + "/" + entries.Count + ".bin";
            File.WriteAllBytes(TypedJson.ResolveChildPath(Directory, backup), file.Value);
            entries.Add(new JsonObject { ["path"] = Path.GetRelativePath(Directory, file.Key).Replace('\\', '/'), ["backup"] = backup, ["sha256"] = Hash(file.Value) });
        }
        string journal = Path.Combine(Directory, ".catalog-pending.json");
        TypedJson.WriteAtomic(journal, JsonSerializer.SerializeToUtf8Bytes(new JsonObject { ["schemaVersion"] = 1, ["backupDirectory"] = backupRelative, ["files"] = entries }, JsonOptions));
        try
        {
            foreach (var file in pending) TypedJson.WriteAtomic(file.Key, file.Value);
            // Removing the journal commits the full set; orphaned backups are safe.
            File.Delete(journal);
            TryCleanupBackup(Directory, backupRelative, entries);
        }
        catch
        {
            RecoverInterruptedSave(Directory, alreadyLocked: true);
            throw;
        }
    }

    private static FileStream AcquireWriteLock(string directory) =>
        new(TypedJson.ResolveChildPath(directory, ".catalog-write.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);

    private static void RecoverInterruptedSave(
        string directory,
        bool alreadyLocked = false)
    {
        string journal = TypedJson.ResolveChildPath(
            directory,
            ".catalog-pending.json");

        if (!File.Exists(journal))
        {
            return;
        }

        using var writeLock = alreadyLocked
            ? null
            : AcquireWriteLock(directory);

        JsonObject pending = ReadObject(journal);

        int version = pending["schemaVersion"]?.GetValue<int>() ?? 0;

        string backupDirectory =
            pending["backupDirectory"]?.GetValue<string>() ?? "";

        if (version is not (1 or 2) ||
            !backupDirectory.StartsWith(
                ".catalog-backup-",
                StringComparison.Ordinal) ||
            backupDirectory.Contains('/') ||
            backupDirectory.Contains('\\'))
        {
            throw new InvalidDataException(
                $"{journal}: invalid rollback journal.");
        }

        JsonArray entries = pending["files"]?.AsArray()
            ?? throw new InvalidDataException(
                $"{journal}: missing rollback entries.");

        var restore = new Dictionary<string, byte[]?>(
            StringComparer.OrdinalIgnoreCase);

        var backups = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        foreach (JsonNode? entry in entries)
        {
            string relative =
                entry?["path"]?.GetValue<string>() ?? "";

            string backup =
                entry?["backup"]?.GetValue<string>() ?? "";

            bool missing =
                entry?["missing"]?.GetValue<bool>() ?? false;

            if (!backup.StartsWith(
                    backupDirectory + "/",
                    StringComparison.Ordinal) ||
                relative.StartsWith(".", StringComparison.Ordinal) ||
                relative.Contains('\\') ||
                relative.Split('/').Any(
                    part => part is "" or "." or "..") ||
                missing && version != 2)
            {
                throw new InvalidDataException(
                    $"{journal}: invalid rollback path.");
            }

            string path = TypedJson.ResolveChildPath(
                directory,
                relative);

            string backupPath = TypedJson.ResolveChildPath(
                directory,
                backup);

            byte[] bytes = File.ReadAllBytes(backupPath);

            if (!backups.Add(backupPath) ||
                !Hash(bytes).Equals(
                    entry?["sha256"]?.GetValue<string>(),
                    StringComparison.OrdinalIgnoreCase) ||
                missing && bytes.Length != 0 ||
                !restore.TryAdd(
                    path,
                    missing ? null : bytes))
            {
                throw new InvalidDataException(
                    $"{journal}: corrupt or duplicate rollback entry.");
            }
        }

        foreach (var file in restore)
        {
            if (file.Value == null)
            {
                File.Delete(file.Key);
            }
            else
            {
                TypedJson.WriteAtomic(
                    file.Key,
                    file.Value);
            }
        }

        File.Delete(journal);

        TryCleanupBackup(
            directory,
            backupDirectory,
            entries);
    }

    private static void TryCleanupBackup(string directory, string backupDirectory, JsonArray entries)
    {
        try { CleanupBackup(directory, backupDirectory, entries); }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { /* Committed data remains valid; retain harmless backup. */ }
    }

    private static void CleanupBackup(
        string directory,
        string backupDirectory,
        JsonArray entries)
    {
        foreach (JsonNode? entry in entries)
        {
            string relative =
                entry!["backup"]!.GetValue<string>();

            string path = TypedJson.ResolveChildPath(
                directory,
                relative);

            File.Delete(path);
            File.Delete(path + ".next");
        }

        string backupPath = TypedJson.ResolveChildPath(
            directory,
            backupDirectory);

        System.IO.Directory.Delete(backupPath);
    }

    internal string Fingerprint()
    {
        return IsV2
            ? _loadedFingerprint
            : Fingerprint(Directory, Manifest);
    }

    internal static string ReadFingerprint(string directory)
    {
        // V2 validates every indexed file, including nested definitions and grids.
        return Read(directory).Fingerprint();
    }

    private static string Fingerprint(string directory, JsonObject manifest)
    {
        IEnumerable<string> paths = (manifest["files"]?.AsArray() ?? throw new InvalidDataException($"{directory}: missing manifest files.")).Select(node => node!["path"]!.GetValue<string>())
            .Concat((manifest["schemaFiles"]?.AsArray() ?? throw new InvalidDataException($"{directory}: missing schema index.")).Select(node => node!["path"]!.GetValue<string>()))
            .Concat(new[] { "manifest.json", manifest["categoriesPath"]!.GetValue<string>(), manifest["attachmentsPath"]!.GetValue<string>() });
        if (manifest["packageKind"]?.GetValue<string>() == "server") paths = paths.Append(manifest["integrationPath"]!.GetValue<string>());
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (string relative in paths.OrderBy(value => value, StringComparer.Ordinal))
        {
            hash.AppendData(System.Text.Encoding.UTF8.GetBytes(relative));
            hash.AppendData(SHA256.HashData(File.ReadAllBytes(TypedJson.ResolveChildPath(directory, relative))));
        }
        return Convert.ToHexString(hash.GetHashAndReset());
    }

    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
}
