using ZoneReborn.World.Assets;
using ZoneReborn.World.Data;

namespace ZoneReborn.World.Items;

public sealed partial class ItemDatabase
{
    public int SaveV2Category(
        AssetPaths assets,
        CatalogV2Category definition)
    {
        ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(definition);

        VerifyAssets(assets);

        lock (SyncRoot)
        {
            ItemCatalogStorage storage =
                OpenV2StructureStorage();

            string? icon = ValidateV2CategoryIcon(
                assets,
                definition.Icon);

            return storage.SaveV2CategoryDefinition(
                definition with
                {
                    Icon = icon
                });
        }
    }

    private static string? ValidateV2CategoryIcon(
        AssetPaths assets,
        string? icon)
    {
        if (string.IsNullOrWhiteSpace(icon))
        {
            return null;
        }

        string relative =
            icon.Trim().Replace('\\', '/');

        if (relative.Split('/').Any(
                part => part is "" or "." or ".."))
        {
            throw new InvalidDataException(
                "Invalid category icon path.");
        }

        string path = TypedJson.ResolveChildPath(
            assets.Root,
            relative);

        string extension = Path.GetExtension(path);

        if (!extension.Equals(
                ".png",
                StringComparison.OrdinalIgnoreCase) &&
            !extension.Equals(
                ".dds",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                "Category icons must use PNG or DDS.");
        }

        if (!File.Exists(path))
        {
            throw new FileNotFoundException(
                $"Category icon was not found: {relative}",
                path);
        }

        return relative;
    }
}
