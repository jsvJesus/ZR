using System.Text.Json;
using System.Text.Json.Nodes;
using ZoneReborn.World.Data;

namespace ZoneReborn.World.Items;

internal sealed partial class ItemCatalogStorage
{
    internal void SaveV2Structure(
        CatalogV2ItemInfo target)
    {
        RequireWritableV2();
        if (!IsV2 ||
            !Records.TryGetValue(target.TypeId, out var record) ||
            record.Class != target.Class)
        {
            throw new InvalidOperationException(
                "Invalid V2 structure operation.");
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

        CatalogV2Category category = current.Categories
            .FirstOrDefault(value => value.Id == target.CategoryId)
            ?? throw new InvalidDataException(
                "Unknown target category.");

        if (!category.AllowedClasses.Contains(target.Class))
        {
            throw new InvalidDataException(
                "Incompatible target category.");
        }

        string expectedPath =
            $"definitions/{category.Key.Replace('.', '/')}/" +
            $"{target.Key}.json";

        if (target.RelativePath != expectedPath)
        {
            throw new InvalidDataException(
                "Invalid target item path.");
        }

        bool creating = !current.Items.TryGetValue(
            target.TypeId,
            out var originalInfo);

        if (!creating &&
            (originalInfo!.Class != target.Class ||
             originalInfo.Key != target.Key ||
             originalInfo.Grid != target.Grid))
        {
            throw new InvalidOperationException(
                "Cannot change item identity during a move.");
        }

        if (!creating &&
            originalInfo!.CategoryId == target.CategoryId)
        {
            return;
        }

        if (creating &&
            current.Items.Values.Any(item =>
                string.Equals(
                    item.Key,
                    target.Key,
                    StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidDataException(
                "Duplicate item key.");
        }

        string targetPath = TypedJson.ResolveChildPath(
            Directory,
            target.RelativePath);

        if (File.Exists(targetPath) ||
            System.IO.Directory.Exists(targetPath))
        {
            throw new IOException(
                $"Target path already exists: {targetPath}");
        }

        string groupsPath = TypedJson.ResolveChildPath(
            Directory,
            RequireString(
                current.Manifest,
                "fieldGroupsPath"));

        var format = new CatalogV2Format(
            ReadV2Object(
                File.ReadAllBytes(groupsPath)));

        JsonObject document;

        string? previousPath = null;

        JsonObject legacy = ReadV2Object(
            TypedJson.Write(record.Data));

        if (creating)
        {
            document = format.ConvertToV2(
                legacy,
                target.Class,
                target.CategoryId,
                target.Key);

            if (target.Grid is { } grid)
            {
                if (document["inventory"] is not JsonObject inventory)
                {
                    inventory = new JsonObject();

                    document["inventory"] = inventory;
                }

                inventory["gridWidth"] = grid.Width;
                inventory["gridHeight"] = grid.Height;
                inventory["canRotate"] = grid.CanRotate;
            }
            if (target.IconSettings is { } iconSettings)
                document[CatalogV2IconSettings.SectionName] = iconSettings.ToJson();
        }
        else
        {
            previousPath = TypedJson.ResolveChildPath(
                Directory,
                originalInfo!.RelativePath);

            document = ReadV2Object(
                File.ReadAllBytes(previousPath));

            document["identity"]!
                .AsObject()["categoryId"] = target.CategoryId;
        }

        if (!JsonNode.DeepEquals(
                legacy,
                format.ConvertToLegacy(document)))
        {
            throw new InvalidDataException(
                $"TypeID {target.TypeId}: source conversion mismatch.");
        }

        byte[] itemBytes =
            JsonSerializer.SerializeToUtf8Bytes(
                document,
                V2WriteOptions);

        JsonObject saved = ReadV2Object(itemBytes);

        if (!JsonNode.DeepEquals(document, saved) ||
            !JsonNode.DeepEquals(
                legacy,
                format.ConvertToLegacy(saved)))
        {
            throw new InvalidDataException(
                $"TypeID {target.TypeId}: serialization mismatch.");
        }

        JsonObject manifest =
            current.Manifest.DeepClone().AsObject();

        JsonArray files = manifest["files"]!.AsArray();

        if (!creating)
        {
            JsonObject oldEntry = files
                .Select(node => node!.AsObject())
                .Single(entry =>
                    RequireString(entry, "path") ==
                    originalInfo!.RelativePath &&
                    RequireString(entry, "kind") == "item");

            files.Remove(oldEntry);
        }

        files.Add(new JsonObject
        {
            ["path"] = target.RelativePath,
            ["sha256"] = Hash(itemBytes),
            ["kind"] = "item"
        });

        manifest["totalItems"] = Records.Count;

        manifest["originalItems"] = Records.Values.Count(
            entry => Metadata(entry.Data).CustomClass == null);

        var classCounts = new JsonObject();

        foreach (ItemClass itemClass in Enum.GetValues<ItemClass>())
        {
            classCounts[itemClass.ToString()] =
                Records.Values.Count(
                    entry => entry.Class == itemClass);
        }

        manifest["classCounts"] = classCounts;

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

        var pending = new Dictionary<string, byte[]?>(
            StringComparer.OrdinalIgnoreCase)
        {
            [targetPath] = itemBytes
        };

        if (previousPath != null)
        {
            pending.Add(
                previousPath,
                null);
        }

        pending.Add(
            manifestPath,
            JsonSerializer.SerializeToUtf8Bytes(
                manifest,
                V2WriteOptions));

        CommitV2StructureChanges(pending);
    }

    private void CommitV2StructureChanges(
        IReadOnlyDictionary<string, byte[]?> pending)
    {
        string backupRelative =
            ".catalog-backup-" + Guid.NewGuid().ToString("N");

        string backupDirectory = TypedJson.ResolveChildPath(
            Directory,
            backupRelative);

        System.IO.Directory.CreateDirectory(
            backupDirectory);

        var entries = new JsonArray();

        foreach (var file in pending)
        {
            bool exists = File.Exists(file.Key);

            byte[] previous = exists
                ? File.ReadAllBytes(file.Key)
                : Array.Empty<byte>();

            string backup =
                $"{backupRelative}/{entries.Count}.bin";

            string backupPath = TypedJson.ResolveChildPath(
                Directory,
                backup);

            WriteV2DurableFile(
                backupPath,
                previous);

            if (!File.ReadAllBytes(backupPath)
                    .AsSpan()
                    .SequenceEqual(previous))
            {
                throw new IOException(
                    "Structure backup verification failed.");
            }

            if (file.Value != null)
            {
                WriteV2DurableFile(
                    backupPath + ".next",
                    file.Value);

                if (!File.ReadAllBytes(backupPath + ".next")
                        .AsSpan()
                        .SequenceEqual(file.Value))
                {
                    throw new IOException(
                        "Staged file verification failed.");
                }
            }

            entries.Add(new JsonObject
            {
                ["path"] = Path.GetRelativePath(
                        Directory,
                        file.Key)
                    .Replace('\\', '/'),

                ["backup"] = backup,

                ["sha256"] = Hash(previous),

                ["missing"] = !exists
            });
        }

        string journalPath = TypedJson.ResolveChildPath(
            Directory,
            ".catalog-pending.json");

        var journal = new JsonObject
        {
            ["schemaVersion"] = 2,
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
            foreach (JsonNode? node in entries)
            {
                JsonObject entry = node!.AsObject();

                string path = TypedJson.ResolveChildPath(
                    Directory,
                    RequireString(entry, "path"));

                string backup = TypedJson.ResolveChildPath(
                    Directory,
                    RequireString(entry, "backup"));

                byte[]? bytes = pending[path];

                if (bytes == null)
                {
                    File.Delete(path);

                    continue;
                }

                File.Move(
                    backup + ".next",
                    path,
                    overwrite:
                        entry["missing"]!.GetValue<bool>() == false);

                if (!File.ReadAllBytes(path)
                        .AsSpan()
                        .SequenceEqual(bytes))
                {
                    throw new IOException(
                        $"Saved structure file differs: {path}");
                }
            }

            CatalogV2ReadResult verified =
                CatalogV2Reader.Read(Directory);

            _ = new ItemCatalogStorage(
                verified,
                CancellationToken.None);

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
}
