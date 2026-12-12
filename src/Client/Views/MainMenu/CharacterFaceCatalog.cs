using System.Globalization;
using System.Numerics;
using Network.Characters;
using Network.Messages;
using ZoneReborn.World.Characters;

namespace Client.Views.MainMenu;

internal static class CharacterFaceCatalog
{
    public static object Build()
    {
        return new
        {
            Hair = BuildOptions(
                CharacterFaceRules.Hair),

            Beards = BuildOptions(
                CharacterFaceRules.Beards),

            Mustaches = BuildOptions(
                CharacterFaceRules.Mustaches),

            HairColors =
                CharacterFaceRules.HairColors,

            DefaultHairColor =
                CharacterFaceRules.DefaultHairColor,

            Details =
                CharacterFaceDetails.BuildCatalog()
        };
    }

    public static CharacterPartSelection[] BuildParts(
        CharacterCreateRequest selection)
    {
        ArgumentNullException.ThrowIfNull(selection);

        if (!CharacterFaceRules.IsValid(
                selection.HairType,
                selection.BeardType,
                selection.MustacheType,
                selection.HairColor))
        {
            throw new InvalidDataException(
                "Invalid face appearance selection.");
        }

        var parts = new List<CharacterPartSelection>(3);

        AddPart(
            parts,
            CharacterFaceRules.Hair,
            selection.HairType);

        AddPart(
            parts,
            CharacterFaceRules.Beards,
            selection.BeardType);

        AddPart(
            parts,
            CharacterFaceRules.Mustaches,
            selection.MustacheType);

        return parts.ToArray();
    }

    public static Vector3 GetHairColor(string color)
    {
        if (!CharacterFaceRules.HairColors.Contains(color))
        {
            throw new InvalidDataException(
                $"Invalid hair color '{color}'.");
        }

        uint rgb = uint.Parse(
            color,
            NumberStyles.HexNumber,
            CultureInfo.InvariantCulture);

        return new Vector3(
            (rgb >> 16) & 255,
            (rgb >> 8) & 255,
            rgb & 255) / 255f;
    }

    private static object[] BuildOptions(
        IReadOnlyList<FaceModelOption> options)
    {
        return options.Select((option, index) => new
        {
            option.TypeId,

            Name = option.TypeId == 0
                ? new CreationText(
                    "Без модели",
                    "None")
                : new CreationText(
                    $"Вариант {index}",
                    $"Style {index}")
        }).ToArray();
    }

    private static void AddPart(
        List<CharacterPartSelection> parts,
        IReadOnlyList<FaceModelOption> options,
        int typeId)
    {
        if (typeId == 0)
        {
            return;
        }

        FaceModelOption option = options.Single(
            item => item.TypeId == typeId);

        if (option.Model is null ||
            option.TintMatter is null ||
            option.TintName is null)
        {
            throw new InvalidDataException(
                $"Incomplete face model {typeId}.");
        }

        var tints = new Dictionary<string, string>(
            StringComparer.Ordinal)
        {
            [option.TintMatter] = option.TintName
        };

        parts.Add(
            new CharacterPartSelection(
                option.Model,
                tints)
            {
                FirstPersonVisible = false
            });
    }
}
