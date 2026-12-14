using System.Collections.ObjectModel;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ZoneReborn.World.Items;

internal sealed partial class ItemCatalogStorage
{
    internal bool IsV2 { get; }

    internal IReadOnlyList<CatalogV2Category> V2Categories { get; } =
        Array.Empty<CatalogV2Category>();

    internal IReadOnlyDictionary<int, CatalogV2ItemInfo> V2Items { get; } =
        new ReadOnlyDictionary<int, CatalogV2ItemInfo>(
            new Dictionary<int, CatalogV2ItemInfo>());

    private ItemCatalogStorage(
        CatalogV2ReadResult source,
        CancellationToken cancellationToken)
    {
        IsV2 = true;

        Directory = source.Directory;
        Manifest = source.Manifest;

        V2Categories = source.Categories;

        V2Items = new ReadOnlyDictionary<int, CatalogV2ItemInfo>(
            source.Items);

        CategoryDocument = source.LegacyCategories;

        if (CategoryDocument["schemaVersion"]?.GetValue<int>() != 1)
        {
            throw new InvalidDataException(
                "Invalid legacy category schema.");
        }

        Categories = new ItemCategoryCatalog(
            CategoryDocument["categories"]
                ?.Deserialize<ItemCategoryDefinition[]>(JsonOptions)
            ?? throw new InvalidDataException(
                "Missing legacy categories."));

        foreach (var table in source.Tables)
        {
            cancellationToken.ThrowIfCancellationRequested();

            Tables.Add(
                table.Key,
                (new JsonObject(), table.Value));

            foreach (object? record in table.Value)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (record is not Dictionary<object, object?> data ||
                    data.GetValueOrDefault("TypeID") is not long id ||
                    id < 0 ||
                    id > int.MaxValue)
                {
                    throw new InvalidDataException(
                        "Invalid V2 TypeID.");
                }

                int typeId = (int)id;

                if (!V2Items.TryGetValue(typeId, out var info) ||
                    info.Class != table.Key ||
                    !Records.TryAdd(typeId, (table.Key, data)))
                {
                    throw new InvalidDataException(
                        $"Invalid or duplicate V2 TypeID: {typeId}");
                }

                int category =
                    data.GetValueOrDefault("Category") is long categoryId &&
                    categoryId is >= 0 and <= int.MaxValue
                        ? (int)categoryId
                        : -1;

                if (!Categories.Accepts(category, table.Key))
                {
                    throw new InvalidDataException(
                        $"TypeID {typeId}: invalid legacy category.");
                }

                if (data.TryGetValue(
                        "GameplayCategory",
                        out object? rawGameplay) &&
                    (rawGameplay is not long gameplay ||
                     gameplay < 0 ||
                     gameplay > int.MaxValue ||
                     !Categories.Accepts((int)gameplay, table.Key)))
                {
                    throw new InvalidDataException(
                        $"TypeID {typeId}: invalid gameplay category.");
                }
            }
        }

        if (Records.Count != V2Items.Count ||
            Tables.Count != Enum.GetValues<ItemClass>().Length)
        {
            throw new InvalidDataException(
                "Incomplete V2 item catalog.");
        }

        int originalCount = Records.Values.Count(
            entry => Metadata(entry.Data).CustomClass == null);

        if (Manifest["originalItems"]?.GetValue<int>() != originalCount ||
            Manifest["totalItems"]?.GetValue<int>() != Records.Count)
        {
            throw new InvalidDataException(
                "V2 original/total item count mismatch.");
        }

        Effects = source.Effects;

        foreach (object? value in Effects)
        {
            if (value is not Dictionary<object, object?> effect ||
                effect.GetValueOrDefault("EffectID") is not long id ||
                id < 0 ||
                !EffectIds.Add(id))
            {
                throw new InvalidDataException(
                    "Invalid or duplicate V2 EffectID.");
            }
        }

        LoadAttachmentProfiles(
            source.Attachments,
            "shopAttaches.json");

        PublishedIntegration = ReadPublishedIntegration();

        _loadedFingerprint = source.Fingerprint;
    }

    internal static ItemCatalogStorage ReadV2(
        string directory,
        CancellationToken cancellationToken = default)
    {
        try
        {
            directory = Path.GetFullPath(directory);

            // Published server packages are immutable and may be read-only.
            if (!File.Exists(Path.Combine(directory, ".catalog-pending.json"))
                && ReadObject(Path.Combine(directory, "manifest.json"))["packageKind"]?.GetValue<string>() == "server")
                return new ItemCatalogStorage(CatalogV2Reader.Read(directory, cancellationToken), cancellationToken);

            using FileStream writeLock =
                AcquireWriteLock(directory);

            RecoverInterruptedSave(
                directory,
                alreadyLocked: true);

            CatalogV2ReadResult source = CatalogV2Reader.Read(
                directory,
                cancellationToken);

            return new ItemCatalogStorage(
                source,
                cancellationToken);
        }
        catch (Exception exception) when (
            exception is JsonException or
                InvalidOperationException or
                FormatException or
                OverflowException)
        {
            throw new InvalidDataException(
                $"Invalid V2 catalog '{directory}': " +
                exception.Message,
                exception);
        }
    }

    internal void RequireWritableV2()
    {
        if (!IsV2 || Manifest["packageKind"]?.GetValue<string>() != "source")
            throw new InvalidOperationException("Only the source V2 catalog can be edited.");
    }

    private void LoadAttachmentProfiles(
        List<object?> profiles,
        string attachmentPath)
    {
        foreach (object? value in profiles)
        {
            if (value is not Dictionary<object, object?> profile ||
                profile.GetValueOrDefault("Name") is not string name ||
                string.IsNullOrWhiteSpace(name) ||
                profile.GetValueOrDefault("groups")
                    is not List<object?> groups ||
                AttachmentProfiles.ContainsKey(name))
            {
                throw new InvalidDataException(
                    $"{attachmentPath}: invalid or duplicate profile.");
            }

            var references = new List<int>();

            foreach (object? groupValue in groups)
            {
                if (groupValue is not Dictionary<object, object?> group ||
                    group.GetValueOrDefault("items")
                        is not List<object?> groupItems)
                {
                    throw new InvalidDataException(
                        $"{attachmentPath}, profile {name}: " +
                        "invalid component group.");
                }

                foreach (object? itemValue in groupItems)
                {
                    if (itemValue
                            is not Dictionary<object, object?> component ||
                        component.GetValueOrDefault("itemID")
                            is not long typeId ||
                        typeId < 0 ||
                        typeId > int.MaxValue)
                    {
                        throw new InvalidDataException(
                            $"{attachmentPath}, profile {name}: " +
                            "invalid itemID.");
                    }

                    references.Add((int)typeId);
                }
            }

            AttachmentProfiles.Add(name, references);
        }
    }
}
