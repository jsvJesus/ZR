using System.Text.Json;
using System.Text.Json.Nodes;
using ZoneReborn.World.Data;

namespace ZoneReborn.World.Items;

internal sealed partial class ItemCatalogStorage
{
    private static void SetV2Grid(
        JsonObject document,
        CatalogV2Grid? grid)
    {
        if (grid == null)
        {
            if (document["inventory"] is JsonObject existing)
            {
                existing.Remove("gridWidth");
                existing.Remove("gridHeight");
                existing.Remove("canRotate");

                if (existing.Count == 0)
                {
                    document.Remove("inventory");
                }
            }

            return;
        }

        CatalogV2GridRules.Validate(grid);

        if (document["inventory"] is not JsonObject inventory)
        {
            inventory = new JsonObject();
            document["inventory"] = inventory;
        }

        inventory["gridWidth"] = grid.Width;
        inventory["gridHeight"] = grid.Height;
        inventory["canRotate"] = grid.CanRotate;
    }

    internal void SaveV2GridSizes(
        IReadOnlyDictionary<int, CatalogV2Grid> sizes)
    {
        RequireWritableV2();
        if (!IsV2)
        {
            throw new InvalidOperationException(
                "Expected a V2 source catalog.");
        }

        if (sizes.Count == 0)
        {
            return;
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

        JsonObject manifest =
            current.Manifest.DeepClone().AsObject();

        JsonArray files = manifest["files"]!.AsArray();

        Dictionary<string, JsonObject> index = files
            .Select(node => node!.AsObject())
            .ToDictionary(
                entry => RequireString(entry, "path"),
                StringComparer.Ordinal);

        string groupsPath = TypedJson.ResolveChildPath(
            Directory,
            RequireString(manifest, "fieldGroupsPath"));

        var format = new CatalogV2Format(
            ReadV2Object(
                File.ReadAllBytes(groupsPath)));

        var pending = new Dictionary<string, byte[]?>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var entry in sizes.OrderBy(value => value.Key))
        {
            int typeId = entry.Key;

            CatalogV2Grid grid = entry.Value;

            CatalogV2GridRules.Validate(grid);

            if (!current.Items.TryGetValue(
                    typeId,
                    out var info))
            {
                throw new InvalidDataException(
                    $"Unknown TypeID: {typeId}");
            }

            if (info.Grid != null)
            {
                throw new InvalidOperationException(
                    $"TypeID {typeId} already has grid dimensions. " +
                    "Batch assignment cannot overwrite them.");
            }

            if (!index.TryGetValue(
                    info.RelativePath,
                    out var file) ||
                RequireString(file, "kind") != "item")
            {
                throw new InvalidDataException(
                    $"Missing item manifest entry: {typeId}");
            }

            JsonObject document =
                ReadV2Object(ReadV2IndexedFile(file));

            JsonObject originalSource =
                format.ConvertToLegacy(document);

            SetV2Grid(document, grid);

            JsonObject restoredSource =
                format.ConvertToLegacy(document);

            if (!JsonNode.DeepEquals(
                    originalSource,
                    restoredSource))
            {
                throw new InvalidDataException(
                    $"TypeID {typeId}: grid assignment " +
                    "modified legacy item properties.");
            }

            byte[] bytes =
                JsonSerializer.SerializeToUtf8Bytes(
                    document,
                    V2WriteOptions);

            JsonObject saved = ReadV2Object(bytes);

            if (!JsonNode.DeepEquals(document, saved))
            {
                throw new InvalidDataException(
                    $"TypeID {typeId}: serialization mismatch.");
            }

            string path = TypedJson.ResolveChildPath(
                Directory,
                info.RelativePath);

            pending.Add(path, bytes);

            file["sha256"] = Hash(bytes);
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

        CommitV2StructureChanges(pending);
    }
}
