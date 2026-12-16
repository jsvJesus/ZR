using System.Security.Cryptography;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Scene.Import;

namespace ZoneReborn.World.Items;

public static class ItemIconImporter
{
    public static string FromFile(AssetPaths assets, ItemDefinition item, string source)
    {
        if (Path.GetExtension(source).ToLowerInvariant() is not (".png" or ".dds"))
            throw new InvalidDataException("Выберите иконку в формате PNG или DDS.");

        return Import(assets, item, ModelTextureImporter.ToDds(File.ReadAllBytes(source)));
    }

    public static string FromRgba(AssetPaths assets, ItemDefinition item, int width, int height, byte[] pixels) =>
        Import(assets, item, ModelTextureImporter.RgbaDds(width, height, pixels));

    private static string Import(AssetPaths assets, ItemDefinition item, byte[] dds)
    {
        string folder = item.Class switch
        {
            ItemClass.Weapon => "new_weapons",
            ItemClass.Cloth => "new_clothing",
            _ => "new_items"
        };

        // Keep the saved icon intact until Save Changes commits the new reference.
        string hash = Convert.ToHexStringLower(SHA256.HashData(dds));
        string relative = $"characters2/{folder}/icons/item_{item.TypeId}-{hash}.dds";
        ModelTextureImporter.PublishFile(
            AssetPathResolver.Resolve(assets.Root, relative), dds, CancellationToken.None);
        return relative;
    }
}
