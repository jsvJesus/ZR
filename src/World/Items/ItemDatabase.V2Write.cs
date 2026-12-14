using ZoneReborn.World.Assets;

namespace ZoneReborn.World.Items;

public sealed partial class ItemDatabase
{
    public ItemDatabase SaveV2Item(
        AssetPaths assets,
        int typeId,
        ItemOverride itemOverride,
        CancellationToken cancellationToken = default,
        CatalogV2GridEdit? gridEdit = null,
        CatalogV2IconSettings? iconSettings = null)
    {
        ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(itemOverride);

        if (!IsV2Catalog)
        {
            throw new InvalidOperationException(
                "Expected a V2 catalog snapshot.");
        }

        VerifyAssets(assets);
        iconSettings?.Validate();

        if (gridEdit != null)
        {
            if (!CanEditV2Grid(typeId))
            {
                throw new InvalidOperationException(
                    $"Grid editing is not allowed for TypeID {typeId}.");
            }

            if (gridEdit.Grid is { } grid)
            {
                CatalogV2GridRules.Validate(grid);
            }
        }

        lock (SyncRoot)
        {
            cancellationToken.ThrowIfCancellationRequested();

            ItemCatalogStorage storage =
                ItemCatalogStorage.ReadV2(
                    SourceDirectory,
                    cancellationToken);
            storage.RequireWritableV2();

            if (storage.Fingerprint() != _fingerprint)
            {
                throw new InvalidOperationException(
                    "The V2 catalog changed on disk. Reload it before saving.");
            }

            if (!storage.V2Items.ContainsKey(typeId) ||
                !storage.Records.ContainsKey(typeId))
            {
                throw new KeyNotFoundException(
                    $"Unknown V2 TypeID: {typeId}");
            }

            Dictionary<object, object?> previousSource =
                storage.Records[typeId].Data;

            ApplyChanges(
                storage,
                assets,
                typeId,
                itemOverride);

            Dictionary<object, object?> updatedSource =
                storage.Records[typeId].Data;

            if (!previousSource.ContainsKey("GameplayCategory") &&
                Equals(
                    previousSource.GetValueOrDefault("Category"),
                    updatedSource.GetValueOrDefault("Category")) &&
                Equals(
                    previousSource.GetValueOrDefault("Category"),
                    updatedSource.GetValueOrDefault("GameplayCategory")))
            {
                updatedSource.Remove("GameplayCategory");
            }

            foreach (var record in storage.Records)
            {
                ValidateCategory(
                    storage,
                    record.Value.Data,
                    record.Value.Class,
                    record.Key);
            }

            cancellationToken.ThrowIfCancellationRequested();

            storage.SaveV2ExistingItem(
                typeId,
                gridEdit,
                iconSettings);

            ItemCatalogStorage updated =
                ItemCatalogStorage.ReadV2(
                    SourceDirectory);

            return new ItemDatabase(
                assets,
                updated,
                CancellationToken.None,
                language: _localization.Language);
        }
    }
}
