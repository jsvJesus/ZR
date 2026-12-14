using System.Collections.ObjectModel;
using System.Text.Json.Nodes;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Data;

namespace ZoneReborn.World.Items;

public sealed record CatalogV2CompatibilityResult(
    int TotalItems,
    int TotalCategories,
    long SourceFields,
    int SpawnableItems,
    int BlockedItems,
    int CustomizationItems,
    int Effects,
    int AttachmentProfiles,
    IReadOnlyList<string> Languages);

public sealed partial class ItemDatabase
{
    public bool IsV2Catalog { get; }

    public IReadOnlyList<CatalogV2Category> CatalogV2Categories { get; } =
        Array.Empty<CatalogV2Category>();

    public IReadOnlyDictionary<int, CatalogV2ItemInfo> CatalogV2Items { get; } =
        new ReadOnlyDictionary<int, CatalogV2ItemInfo>(
            new Dictionary<int, CatalogV2ItemInfo>());

    public static ItemDatabase ReadV2Catalog(
        AssetPaths assets,
        string directory,
        string language = "en",
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assets);

        lock (SyncRoot)
        {
            cancellationToken.ThrowIfCancellationRequested();

            ItemCatalogStorage storage = ItemCatalogStorage.ReadV2(
                directory,
                cancellationToken);

            return new ItemDatabase(
                assets,
                storage,
                cancellationToken,
                language: language == "ru" ? "ru" : "en");
        }
    }

    public int GetCatalogCategoryId(int typeId)
    {
        ItemDefinition item = Get(typeId);

        return CatalogV2Items.TryGetValue(typeId, out var info)
            ? info.CategoryId
            : item.CategoryId;
    }

    public string GetCatalogCategoryName(
        int typeId,
        string language = "en")
    {
        int categoryId = GetCatalogCategoryId(typeId);

        CatalogV2Category? category = CatalogV2Categories
            .FirstOrDefault(value => value.Id == categoryId);

        if (category == null)
        {
            return Categories.GetCategoryName(categoryId);
        }

        return language == "ru"
            ? category.NameRu
            : category.NameEn;
    }

    public ItemDefinition[] FindCatalogCategory(int categoryId)
    {
        return Items
            .Where(item =>
                GetCatalogCategoryId(item.TypeId) == categoryId)
            .ToArray();
    }

    public static CatalogV2CompatibilityResult VerifyV2Read(
        AssetPaths assets,
        string directory,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assets);

        lock (SyncRoot)
        {
            string legacyDirectory = Path.Combine(
                assets.Root,
                "items");

            if (File.Exists(
                    Path.Combine(
                        legacyDirectory,
                        ".catalog-pending.json")))
            {
                throw new InvalidOperationException(
                    "Recover the interrupted V1 save before testing.");
            }

            ItemCatalogStorage legacyStorage = ItemCatalogStorage.ReadLegacy(
                legacyDirectory,
                cancellationToken);

            ItemCatalogStorage v2Storage = ItemCatalogStorage.ReadV2(
                directory,
                cancellationToken);

            string? legacyVersion = legacyStorage.Manifest[
                "catalogVersion"]?.GetValue<string>();

            string? sourceVersion = v2Storage.Manifest[
                "sourceCatalogVersion"]?.GetValue<string>();

            if (legacyVersion != sourceVersion)
            {
                throw new InvalidDataException(
                    "V1 catalog changed after migration.");
            }

            if (!legacyStorage.Records.Keys.ToHashSet()
                    .SetEquals(v2Storage.Records.Keys))
            {
                throw new InvalidDataException(
                    "V1 and V2 TypeID sets do not match.");
            }

            long fields = 0;

            foreach (var entry in legacyStorage.Records)
            {
                cancellationToken.ThrowIfCancellationRequested();

                int typeId = entry.Key;

                var legacy = entry.Value;
                var migrated = v2Storage.Records[typeId];

                if (legacy.Class != migrated.Class ||
                    legacy.Data.Count != migrated.Data.Count ||
                    !EquivalentSource(
                        legacy.Data,
                        migrated.Data))
                {
                    throw new InvalidDataException(
                        $"TypeID {typeId}: typed source mismatch.");
                }

                fields += legacy.Data.Count;
            }

            if (!JsonNode.DeepEquals(
                    legacyStorage.CategoryDocument,
                    v2Storage.CategoryDocument))
            {
                throw new InvalidDataException(
                    "Legacy category document mismatch.");
            }

            if (!TypedJson.Write(legacyStorage.Effects)
                    .AsSpan()
                    .SequenceEqual(
                        TypedJson.Write(v2Storage.Effects)))
            {
                throw new InvalidDataException(
                    "Effects catalog mismatch.");
            }

            VerifyAttachmentProfiles(
                legacyStorage,
                v2Storage);

            string[] languages = ["en", "ru"];

            ItemDatabase? verified = null;

            foreach (string language in languages)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var legacy = new ItemDatabase(
                    assets,
                    legacyStorage,
                    cancellationToken,
                    language: language);

                var migrated = new ItemDatabase(
                    assets,
                    v2Storage,
                    cancellationToken,
                    language: language);

                VerifyDefinitions(
                    legacy,
                    migrated,
                    language);

                verified = migrated;
            }

            ItemDatabase database = verified
                ?? throw new InvalidOperationException(
                    "No catalog verification was performed.");

            return new CatalogV2CompatibilityResult(
                database.AllItems.Count,
                database.CatalogV2Categories.Count,
                fields,
                database.Items.Count,
                database.AllItems.Count - database.Items.Count,
                database.AllItems.Count(
                    item => item.IsCustomizationItem),
                v2Storage.Effects.Count,
                v2Storage.AttachmentProfiles.Count,
                Array.AsReadOnly(languages));
        }
    }

    private static bool EquivalentSource(
        Dictionary<object, object?> legacy,
        Dictionary<object, object?> migrated)
    {
        Dictionary<object, object?> orderedLegacy = legacy
            .OrderBy(
                pair => TypedJson.EncodeKey(pair.Key),
                StringComparer.Ordinal)
            .ToDictionary(
                pair => pair.Key,
                pair => pair.Value);

        Dictionary<object, object?> orderedMigrated = migrated
            .OrderBy(
                pair => TypedJson.EncodeKey(pair.Key),
                StringComparer.Ordinal)
            .ToDictionary(
                pair => pair.Key,
                pair => pair.Value);

        return TypedJson.Write(orderedLegacy)
            .AsSpan()
            .SequenceEqual(
                TypedJson.Write(orderedMigrated));
    }

    private static void VerifyAttachmentProfiles(
        ItemCatalogStorage legacy,
        ItemCatalogStorage migrated)
    {
        if (legacy.AttachmentProfiles.Count !=
            migrated.AttachmentProfiles.Count)
        {
            throw new InvalidDataException(
                "Attachment profile count mismatch.");
        }

        foreach (var profile in legacy.AttachmentProfiles)
        {
            if (!migrated.AttachmentProfiles.TryGetValue(
                    profile.Key,
                    out var references) ||
                !profile.Value.SequenceEqual(references))
            {
                throw new InvalidDataException(
                    $"Attachment profile mismatch: {profile.Key}");
            }
        }
    }

    private static void VerifyDefinitions(
        ItemDatabase legacy,
        ItemDatabase migrated,
        string language)
    {
        if (legacy.AllItems.Count != migrated.AllItems.Count ||
            legacy.Items.Count != migrated.Items.Count ||
            !migrated.IsV2Catalog)
        {
            throw new InvalidDataException(
                $"Database count mismatch: {language}");
        }

        foreach (ItemDefinition original in legacy.AllItems)
        {
            ItemDefinition converted = migrated.Get(original.TypeId);

            if (original.Class != converted.Class ||
                original.CategoryId != converted.CategoryId ||
                original.GameplayCategoryId !=
                    converted.GameplayCategoryId ||
                original.CategoryName != converted.CategoryName ||
                original.Name != converted.Name ||
                original.ShortName != converted.ShortName ||
                original.Description != converted.Description ||
                original.Weight != converted.Weight ||
                original.MaxStack != converted.MaxStack ||
                original.CarryWeightBonus != converted.CarryWeightBonus ||
                original.AdditionalInventorySlots !=
                    converted.AdditionalInventorySlots ||
                original.IsEnabled != converted.IsEnabled ||
                original.IsCustom != converted.IsCustom ||
                original.IsProtected != converted.IsProtected ||
                original.IsSpawnable != converted.IsSpawnable ||
                original.WearableCategory != converted.WearableCategory ||
                !original.ReferenceIssues.SequenceEqual(
                    converted.ReferenceIssues) ||
                !EquivalentIntegration(
                    original.Integration,
                    converted.Integration))
            {
                throw new InvalidDataException(
                    $"TypeID {original.TypeId}: " +
                    $"definition mismatch ({language}).");
            }

            if (!migrated.CatalogV2Items.TryGetValue(
                    original.TypeId,
                    out var info) ||
                info.Class != original.Class ||
                !migrated.CatalogV2Categories.Any(
                    category => category.Id == info.CategoryId))
            {
                throw new InvalidDataException(
                    $"TypeID {original.TypeId}: " +
                    "missing V2 category.");
            }
        }

        if (!legacy.Warnings
                .Order(StringComparer.Ordinal)
                .SequenceEqual(
                    migrated.Warnings.Order(StringComparer.Ordinal)))
        {
            throw new InvalidDataException(
                $"Catalog warnings mismatch: {language}");
        }
    }

    private static bool EquivalentIntegration(
        ItemIntegrationStatus? legacy,
        ItemIntegrationStatus? migrated)
    {
        if (legacy == null || migrated == null)
        {
            return legacy == null && migrated == null;
        }

        return legacy.IsReady == migrated.IsReady &&
               legacy.Status == migrated.Status &&
               legacy.CustomizationGroup ==
                   migrated.CustomizationGroup &&
               legacy.Issues.SequenceEqual(migrated.Issues) &&
               legacy.Slots.SequenceEqual(migrated.Slots);
    }
}
