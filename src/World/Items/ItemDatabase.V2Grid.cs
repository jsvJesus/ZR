using ZoneReborn.World.Assets;

namespace ZoneReborn.World.Items;

public sealed partial class ItemDatabase
{
    public bool CanEditV2Grid(int typeId)
    {
        if (!IsV2Catalog ||
            !CatalogV2Items.TryGetValue(
                typeId,
                out var info) ||
            !TryGet(typeId, out var item) ||
            item.IsProtected)
        {
            return false;
        }

        CatalogV2Category? category =
            CatalogV2Categories.FirstOrDefault(
                value => value.Id == info.CategoryId);

        if (category == null ||
            category.Key == "system" ||
            category.Key.StartsWith(
                "system.",
                StringComparison.Ordinal))
        {
            return false;
        }

        return true;
    }

    public CatalogV2Grid? GetV2Grid(int typeId)
    {
        return CatalogV2Items.TryGetValue(
            typeId,
            out var info)
            ? info.Grid
            : null;
    }

    public void SaveV2GridSizes(
        AssetPaths assets,
        IReadOnlyDictionary<int, CatalogV2Grid> sizes)
    {
        ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(sizes);

        VerifyAssets(assets);

        lock (SyncRoot)
        {
            ItemCatalogStorage storage =
                OpenV2StructureStorage();

            var validated =
                new Dictionary<int, CatalogV2Grid>();

            foreach (var entry in sizes)
            {
                if (!CanEditV2Grid(entry.Key))
                {
                    throw new InvalidOperationException(
                        $"Grid assignment is not allowed " +
                        $"for TypeID {entry.Key}.");
                }

                CatalogV2GridRules.Validate(entry.Value);

                if (GetV2Grid(entry.Key) != null)
                {
                    throw new InvalidOperationException(
                        $"TypeID {entry.Key} already has grid dimensions.");
                }

                validated.Add(
                    entry.Key,
                    entry.Value);
            }

            storage.SaveV2GridSizes(validated);
        }
    }
}
