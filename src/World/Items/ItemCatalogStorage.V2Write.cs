using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using ZoneReborn.World.Data;

namespace ZoneReborn.World.Items;

internal sealed partial class ItemCatalogStorage
{
    private static readonly JsonSerializerOptions V2WriteOptions =
        new(JsonOptions)
        {
            MaxDepth = 256
        };

    internal void SaveV2ExistingItem(
        int typeId,
        CatalogV2GridEdit? gridEdit = null,
        CatalogV2IconSettings? iconSettings = null)
    {
        RequireWritableV2();
        if (!IsV2)
        {
            throw new InvalidOperationException(
                "Expected a V2 source catalog.");
        }

        if (!V2Items.TryGetValue(typeId, out var info) ||
            !Records.TryGetValue(typeId, out var record) ||
            record.Class != info.Class)
        {
            throw new InvalidDataException(
                $"Unknown or incompatible TypeID: {typeId}");
        }

        using FileStream writeLock = AcquireWriteLock(Directory);

        RecoverInterruptedSave(
            Directory,
            alreadyLocked: true);

        CatalogV2ReadResult current = CatalogV2Reader.Read(
            Directory);

        if (current.Fingerprint != _loadedFingerprint)
        {
            throw new InvalidOperationException(
                "The V2 catalog changed on disk. Reload it before saving.");
        }

        if (!current.Items.TryGetValue(typeId, out var currentInfo) ||
            currentInfo != info)
        {
            throw new InvalidOperationException(
                $"TypeID {typeId}: definition identity changed.");
        }

        string groupsPath = TypedJson.ResolveChildPath(
            Directory,
            RequireString(current.Manifest, "fieldGroupsPath"));

        var format = new CatalogV2Format(
            ReadV2Object(File.ReadAllBytes(groupsPath)));

        string itemPath = TypedJson.ResolveChildPath(
            Directory,
            info.RelativePath);

        byte[] previousItem = File.ReadAllBytes(itemPath);

        JsonObject original = ReadV2Object(previousItem);

        JsonObject legacy = ReadV2Object(
            TypedJson.Write(record.Data));

        JsonObject converted = format.ConvertToV2(
            legacy,
            info.Class,
            info.CategoryId,
            info.Key);

        if (!JsonNode.DeepEquals(
                original["identity"],
                converted["identity"]))
        {
            throw new InvalidOperationException(
                $"TypeID {typeId}: identity or category cannot be " +
                "changed through the existing item save operation.");
        }

        if (gridEdit == null)
        {
            PreserveV2Grid(
                original,
                converted);
        }
        else
        {
            SetV2Grid(
                converted,
                gridEdit.Grid);
        }

        if (iconSettings != null)
        {
            converted[CatalogV2IconSettings.SectionName] =
                iconSettings.ToJson();
        }
        else if (original[CatalogV2IconSettings.SectionName]
                 is JsonObject existingIconSettings)
        {
            converted[CatalogV2IconSettings.SectionName] =
                existingIconSettings.DeepClone();
        }

        JsonObject restored = format.ConvertToLegacy(converted);

        if (!JsonNode.DeepEquals(legacy, restored))
        {
            throw new InvalidDataException(
                $"TypeID {typeId}: conversion mismatch.");
        }

        if (JsonNode.DeepEquals(original, converted))
        {
            return;
        }

        byte[] itemBytes = JsonSerializer.SerializeToUtf8Bytes(
            converted,
            V2WriteOptions);

        JsonObject savedDocument = ReadV2Object(itemBytes);

        if (!JsonNode.DeepEquals(converted, savedDocument) ||
            !JsonNode.DeepEquals(
                legacy,
                format.ConvertToLegacy(savedDocument)))
        {
            throw new InvalidDataException(
                $"TypeID {typeId}: serialization mismatch.");
        }

        JsonObject manifest =
            current.Manifest.DeepClone().AsObject();

        JsonArray files = manifest["files"]?.AsArray()
            ?? throw new InvalidDataException(
                "V2 manifest files are missing.");

        JsonObject[] entries = files
            .Select(node => node!.AsObject())
            .Where(entry =>
                RequireString(entry, "path") == info.RelativePath)
            .ToArray();

        if (entries.Length != 1 ||
            RequireString(entries[0], "kind") != "item")
        {
            throw new InvalidDataException(
                $"TypeID {typeId}: invalid manifest entry.");
        }

        if (!string.Equals(
                RequireString(entries[0], "sha256"),
                Hash(previousItem),
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"TypeID {typeId}: source file changed.");
        }

        entries[0]["sha256"] = Hash(itemBytes);

        manifest["catalogVersion"] =
            CalculateV2CatalogVersion(files);

        string manifestPath = TypedJson.ResolveChildPath(
            Directory,
            "manifest.json");

        byte[] previousManifest =
            File.ReadAllBytes(manifestPath);

        if (Hash(previousManifest) != _loadedFingerprint)
        {
            throw new InvalidOperationException(
                "The V2 manifest changed during saving.");
        }

        byte[] manifestBytes =
            JsonSerializer.SerializeToUtf8Bytes(
                manifest,
                V2WriteOptions);

        var pending = new Dictionary<string, byte[]>(
            StringComparer.Ordinal)
        {
            [itemPath] = itemBytes,
            [manifestPath] = manifestBytes
        };

        var previous = new Dictionary<string, byte[]>(
            StringComparer.Ordinal)
        {
            [itemPath] = previousItem,
            [manifestPath] = previousManifest
        };

        CommitV2Changes(
            pending,
            previous);
    }

    private void CommitV2Changes(
        IReadOnlyDictionary<string, byte[]> pending,
        IReadOnlyDictionary<string, byte[]> previous)
    {
        string backupRelative =
            ".catalog-backup-" + Guid.NewGuid().ToString("N");

        string backupDirectory = TypedJson.ResolveChildPath(
            Directory,
            backupRelative);

        System.IO.Directory.CreateDirectory(
            backupDirectory);

        var entries = new JsonArray();

        foreach (var file in previous)
        {
            string backup =
                $"{backupRelative}/{entries.Count}.bin";

            string backupPath = TypedJson.ResolveChildPath(
                Directory,
                backup);

            WriteV2DurableFile(
                backupPath,
                file.Value);

            if (!File.ReadAllBytes(backupPath)
                    .AsSpan()
                    .SequenceEqual(file.Value))
            {
                throw new IOException(
                    $"Backup verification failed: {backupPath}");
            }

            entries.Add(new JsonObject
            {
                ["path"] = Path.GetRelativePath(
                        Directory,
                        file.Key)
                    .Replace('\\', '/'),

                ["backup"] = backup,

                ["sha256"] = Hash(file.Value)
            });
        }

        string journalPath = TypedJson.ResolveChildPath(
            Directory,
            ".catalog-pending.json");

        var journal = new JsonObject
        {
            ["schemaVersion"] = 1,
            ["backupDirectory"] = backupRelative,
            ["files"] = entries
        };

        WriteV2Atomic(
            journalPath,
            JsonSerializer.SerializeToUtf8Bytes(
                journal,
                V2WriteOptions));

        try
        {
            foreach (var file in pending)
            {
                WriteV2Atomic(
                    file.Key,
                    file.Value);

                if (!File.ReadAllBytes(file.Key)
                        .AsSpan()
                        .SequenceEqual(file.Value))
                {
                    throw new IOException(
                        $"Saved file verification failed: {file.Key}");
                }
            }

            _ = CatalogV2Reader.Read(Directory);

            File.Delete(journalPath);

            TryCleanupBackup(
                Directory,
                backupRelative,
                entries);
        }
        catch
        {
            RecoverInterruptedSave(
                Directory,
                alreadyLocked: true);

            throw;
        }
    }

    private static void PreserveV2Grid(
        JsonObject original,
        JsonObject converted)
    {
        if (original["inventory"] is not JsonObject inventory ||
            !inventory.ContainsKey("gridWidth"))
        {
            return;
        }

        if (converted["inventory"] is not JsonObject target)
        {
            target = new JsonObject();

            converted["inventory"] = target;
        }

        foreach (string key in new[]
                 {
                     "gridWidth",
                     "gridHeight",
                     "canRotate"
                 })
        {
            target[key] = inventory[key]?.DeepClone();
        }
    }

    private static string CalculateV2CatalogVersion(
        JsonArray files)
    {
        string content = string.Join(
            "\n",
            files
                .Select(node => node!.AsObject())
                .OrderBy(
                    entry => RequireString(entry, "path"),
                    StringComparer.Ordinal)
                .Select(entry =>
                    $"{RequireString(entry, "path")}:" +
                    RequireString(entry, "sha256")
                        .ToLowerInvariant()));

        return Hash(
            Encoding.UTF8.GetBytes(content));
    }

    private static void WriteV2DurableFile(
        string path,
        byte[] bytes)
    {
        using var stream = new FileStream(
            path,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None);

        stream.Write(bytes);
        stream.Flush(flushToDisk: true);
    }

    private static void WriteV2Atomic(
        string path,
        byte[] bytes)
    {
        string temporary =
            $"{path}.{Guid.NewGuid():N}.tmp";

        try
        {
            WriteV2DurableFile(
                temporary,
                bytes);

            File.Move(
                temporary,
                path,
                overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary))
            {
                File.Delete(temporary);
            }
        }
    }

    private static JsonObject ReadV2Object(byte[] bytes)
    {
        return JsonNode.Parse(
                   bytes,
                   documentOptions: new JsonDocumentOptions
                   {
                       MaxDepth = 256
                   }) as JsonObject
               ?? throw new InvalidDataException(
                   "Expected a V2 JSON object.");
    }

    private static string RequireString(
        JsonObject source,
        string key)
    {
        return source[key]?.GetValue<string>()
            ?? throw new InvalidDataException(
                $"Missing manifest property: {key}");
    }
}
