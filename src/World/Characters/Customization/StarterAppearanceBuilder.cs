using System.Collections.ObjectModel;
using System.Globalization;
using System.Numerics;
using ZoneReborn.World.Assets;

namespace ZoneReborn.World.Characters.Customization;

public static class StarterAppearanceBuilder
{
    public static IReadOnlyDictionary<string, string> Colors { get; } =
        new ReadOnlyDictionary<string, string>(new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["olive"] = "#74764C",
            ["sand"] = "#B6A07A",
            ["brown"] = "#6E5140",
            ["khaki"] = "#87815B",
            ["blue_gray"] = "#677780",
            ["graphite"] = "#41474B",
            ["navy"] = "#303E56",
            ["gray"] = "#858888",
            ["black"] = "#242628",
            ["dark_gray"] = "#45474A",
            ["white"] = "#C5C3B9",
            ["burgundy"] = "#612F39"
        });

    public static CharacterAsset Build(
        AssetPaths assets,
        CharacterEquipmentCatalog catalog,
        CharacterAsset template,
        int torsoType,
        int legsType,
        int bootsType,
        string torsoColor,
        string legsColor,
        string bootsColor,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(template);
        token.ThrowIfCancellationRequested();

        var modelColors = new Dictionary<string, Vector3>(StringComparer.OrdinalIgnoreCase);
        AddSlot(torsoType, 117, torsoColor);
        AddSlot(legsType, 119, legsColor);
        AddSlot(bootsType, 123, bootsColor);

        var selections = catalog.Compose(new CharacterOutfit([torsoType, legsType, bootsType]));
        var rebuilt = CharacterLoader.Rebuild(assets, selections, template, token);
        var meshes = new CharacterMesh[rebuilt.Meshes.Length];
        for (int index = 0; index < meshes.Length; index++)
        {
            token.ThrowIfCancellationRequested();
            CharacterMesh mesh = rebuilt.Meshes[index];
            if (!modelColors.TryGetValue(Normalize(mesh.SourceModel), out Vector3 color) ||
                IsSkinMaterial(mesh.MaterialName))
            {
                meshes[index] = mesh;
                continue;
            }

            CharacterSurfaceMaterial surface = mesh.Surface;
            meshes[index] = surface.ColourMaskPath != null && surface.DiffuseMaskPath != null
                ? mesh with
                {
                    Surface = surface with
                    {
                        ColourR = new Vector4(color, surface.ColourR.W),
                        ColourG = new Vector4(color, surface.ColourG.W),
                        ColourB = new Vector4(color, surface.ColourB.W),
                        ColourA = new Vector4(color, surface.ColourA.W)
                    }
                }
                : mesh with
                {
                    DiffuseColor = new Vector4(
                        mesh.DiffuseColor.X * color.X,
                        mesh.DiffuseColor.Y * color.Y,
                        mesh.DiffuseColor.Z * color.Z,
                        mesh.DiffuseColor.W)
                };
        }

        token.ThrowIfCancellationRequested();
        return rebuilt with { Meshes = meshes };

        void AddSlot(int typeId, int slot, string colorId)
        {
            token.ThrowIfCancellationRequested();
            CharacterEquipmentItem? item = catalog.Items.FirstOrDefault(candidate => candidate.TypeId == typeId);
            if (item == null || item.IsWeapon || item.Slots.Length != 1 || item.Slots[0] != slot)
                throw new InvalidDataException($"Item {typeId} is not available for clothing slot {slot}.");
            if (colorId == null || !Colors.TryGetValue(colorId, out string? hex) ||
                !uint.TryParse(hex.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint rgb))
                throw new InvalidDataException($"Unknown clothing color '{colorId}'.");

            var color = new Vector3((rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255) / 255f;
            foreach (string model in item.Models)
            {
                token.ThrowIfCancellationRequested();
                if (!modelColors.TryAdd(Normalize(model), color))
                    throw new InvalidDataException($"Clothing model '{model}' occupies multiple appearance slots.");
            }
        }
    }

    private static string Normalize(string path) => path.Replace('\\', '/').TrimStart('/');

    private static bool IsSkinMaterial(string material)
    {
        // "skinned" denotes skeletal animation, so match only explicit body materials.
        foreach (string name in new[] { "skin", "head", "face", "hand", "hands", "teeth", "mannude" })
            if (material.Equals(name, StringComparison.OrdinalIgnoreCase) ||
                material.StartsWith(name + "_", StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }
}
