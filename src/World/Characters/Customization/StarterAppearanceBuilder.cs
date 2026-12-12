using System.Collections.ObjectModel;
using System.Globalization;
using System.Numerics;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Textures.Dds;

namespace ZoneReborn.World.Characters.Customization;

public static class StarterAppearanceBuilder
{
    public static IReadOnlyDictionary<string, string> Colors { get; } =
        new ReadOnlyDictionary<string, string>(
            new Dictionary<string, string>(StringComparer.Ordinal)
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
        CancellationToken token,
        IReadOnlyList<CharacterPartSelection>? faceParts = null,
        Vector3? hairColor = null)
    {
        ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(template);

        token.ThrowIfCancellationRequested();

        var modelStyles =
            new Dictionary<string, AppearanceStyle>(
                StringComparer.OrdinalIgnoreCase);

        var camouflageSlots = new HashSet<int>();
        var appliedCamouflageSlots = new HashSet<int>();

        var camouflagePaths =
            new Dictionary<string, string>(
                StringComparer.Ordinal);

        AddSlot(torsoType, 117, torsoColor);
        AddSlot(legsType, 119, legsColor);
        AddSlot(bootsType, 123, bootsColor);

        CharacterPartSelection[] selections = catalog.Compose(
            new CharacterOutfit(
                [torsoType, legsType, bootsType]));

        var faceModels = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        var renderedFaceModels = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        if (faceParts is { Count: > 0 })
        {
            if (hairColor is null)
            {
                throw new InvalidDataException(
                    "Face hair color is missing.");
            }

            foreach (CharacterPartSelection part in faceParts)
            {
                token.ThrowIfCancellationRequested();

                faceModels.Add(
                    Normalize(part.Model));
            }

            selections = selections
                .Concat(faceParts)
                .ToArray();
        }

        Vector3 faceTint = hairColor ?? Vector3.One;

        var rebuilt = CharacterLoader.Rebuild(
            assets,
            selections,
            template,
            token);

        var meshes = new CharacterMesh[rebuilt.Meshes.Length];

        for (int index = 0; index < meshes.Length; index++)
        {
            token.ThrowIfCancellationRequested();

            CharacterMesh mesh = rebuilt.Meshes[index];

            string sourceModel = Normalize(mesh.SourceModel);

            if (faceModels.Contains(sourceModel))
            {
                meshes[index] = mesh with
                {
                    FirstPersonVisible = false,

                    DiffuseColor = new Vector4(
                        faceTint,
                        mesh.DiffuseColor.W)
                };

                renderedFaceModels.Add(sourceModel);

                continue;
            }

            if (!modelStyles.TryGetValue(
                    Normalize(mesh.SourceModel),
                    out AppearanceStyle style) ||
                IsSkinMaterial(mesh.MaterialName))
            {
                meshes[index] = mesh;
                continue;
            }

            CharacterSurfaceMaterial surface = mesh.Surface;

            if (style.Camouflage is { } camouflage)
            {
                if (surface.DiffuseMaskPath is null)
                {
                    meshes[index] = mesh;
                    continue;
                }

                string camouflagePath =
                    ResolveCamouflage(camouflage);

                meshes[index] = mesh with
                {
                    Surface = surface with
                    {
                        ColourMaskPath = camouflagePath,
                        UseCamouflageBackground = style.HasBaseColor,

                        ColourR = camouflage.ColourR,
                        ColourG = camouflage.ColourG,
                        ColourB = camouflage.ColourB,
                        ColourA = camouflage.ColourA
                    }
                };

                appliedCamouflageSlots.Add(style.Slot);

                continue;
            }

            Vector3 color = style.Color;

            if (surface.ColourMaskPath is not null &&
                surface.DiffuseMaskPath is not null)
            {
                meshes[index] = mesh with
                {
                    Surface = surface with
                    {
                        ColourR = new Vector4(
                            color,
                            surface.ColourR.W),

                        ColourG = new Vector4(
                            color,
                            surface.ColourG.W),

                        ColourB = new Vector4(
                            color,
                            surface.ColourB.W),

                        ColourA = new Vector4(
                            color,
                            surface.ColourA.W)
                    }
                };
            }
            else
            {
                meshes[index] = mesh with
                {
                    DiffuseColor = new Vector4(
                        mesh.DiffuseColor.X * color.X,
                        mesh.DiffuseColor.Y * color.Y,
                        mesh.DiffuseColor.Z * color.Z,
                        mesh.DiffuseColor.W)
                };
            }
        }

        if (!renderedFaceModels.SetEquals(faceModels))
        {
            throw new InvalidDataException(
                "One or more face models could not be rendered.");
        }

        foreach (int slot in camouflageSlots)
        {
            if (!appliedCamouflageSlots.Contains(slot))
            {
                throw new InvalidDataException(
                    $"Camouflage mask is unavailable for slot {slot}.");
            }
        }

        token.ThrowIfCancellationRequested();

        return rebuilt with
        {
            Meshes = meshes
        };

        void AddSlot(
            int typeId,
            int slot,
            string styleId)
        {
            token.ThrowIfCancellationRequested();

            CharacterEquipmentItem item =
                catalog.GetAppearanceItem(typeId, slot);

            AppearanceStyle style;

            if (string.IsNullOrWhiteSpace(styleId))
            {
                throw new InvalidDataException(
                    $"Appearance style is missing for item {typeId}.");
            }

            int separator = styleId.IndexOf('+');

            string camouflageId = separator >= 0
                ? styleId[(separator + 1)..]
                : styleId;

            if (StarterCamouflageCatalog.Items.TryGetValue(
                    camouflageId,
                    out StarterCamouflage? camouflage))
            {
                if (slot is not (117 or 119))
                {
                    throw new InvalidDataException(
                        $"Camouflage is not supported for slot {slot}.");
                }

                Vector3 baseColor = Vector3.One;
                bool hasBaseColor = separator >= 0;

                if (hasBaseColor)
                {
                    string colorId = styleId[..separator];

                    if (!Colors.TryGetValue(colorId, out string? baseHex))
                    {
                        throw new InvalidDataException(
                            $"Unknown camouflage base color '{colorId}'.");
                    }

                    baseColor = ParseColor(baseHex);

                    camouflage =
                        StarterCamouflageCatalog.ApplyBaseColor(
                            camouflage,
                            baseColor);
                }

                style = new AppearanceStyle(
                    slot,
                    baseColor,
                    camouflage,
                    hasBaseColor);

                camouflageSlots.Add(slot);
            }
            else if (Colors.TryGetValue(
                         styleId,
                         out string? hex))
            {
                style = new AppearanceStyle(
                    slot,
                    ParseColor(hex),
                    null);
            }
            else
            {
                throw new InvalidDataException(
                    $"Unknown appearance style '{styleId}' for item {typeId}.");
            }

            foreach (string model in item.ModelNames)
            {
                token.ThrowIfCancellationRequested();

                string normalizedModel = Normalize(model);

                if (modelStyles.TryGetValue(
                        normalizedModel,
                        out AppearanceStyle existing))
                {
                    if (existing != style)
                    {
                        throw new InvalidDataException(
                            $"Conflicting appearance styles for model '{model}'.");
                    }

                    continue;
                }

                modelStyles.Add(normalizedModel, style);
            }
        }

        string ResolveCamouflage(StarterCamouflage camouflage)
        {
            if (camouflagePaths.TryGetValue(
                    camouflage.Id,
                    out string? existing))
            {
                return existing;
            }

            token.ThrowIfCancellationRequested();

            string path = AssetPathResolver.Resolve(
                assets.Root,
                camouflage.Texture);

            DdsReader.Read(path);

            camouflagePaths.Add(camouflage.Id, path);

            return path;
        }
    }

    private static Vector3 ParseColor(string hex)
    {
        uint rgb = uint.Parse(
            hex.AsSpan(1),
            NumberStyles.HexNumber,
            CultureInfo.InvariantCulture);

        return new Vector3(
            (rgb >> 16) & 255,
            (rgb >> 8) & 255,
            rgb & 255) / 255f;
    }

    private static string Normalize(string path)
    {
        return path.Replace('\\', '/').TrimStart('/');
    }

    private static bool IsSkinMaterial(string material)
    {
        foreach (string name in new[]
        {
            "skin",
            "head",
            "face",
            "hand",
            "hands",
            "teeth",
            "mannude"
        })
        {
            if (material.Equals(
                    name,
                    StringComparison.OrdinalIgnoreCase) ||
                material.StartsWith(
                    name + "_",
                    StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private readonly record struct AppearanceStyle(
        int Slot,
        Vector3 Color,
        StarterCamouflage? Camouflage,
        bool HasBaseColor = false);
}
