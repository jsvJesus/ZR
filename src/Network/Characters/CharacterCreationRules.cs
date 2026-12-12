using System.Text;
using Network.Messages;

namespace Network.Characters;

public sealed record CharacterFactionOptions(
    string Id,
    IReadOnlyList<int> TorsoTypes,
    IReadOnlyList<int> LegsTypes,
    IReadOnlyList<int> BootsTypes,
    IReadOnlyList<string> Colors,
    bool AvailableAtCreation = false);

public static class CharacterCreationRules
{
    private static readonly IReadOnlyList<string> CamouflageIds =
        Array.AsReadOnly(new[]
        {
            "camo_flora",
            "camo_butan",
            "camo_flecktarn",
            "camo_digital",
            "camo_berezka",
            "camo_partizan",
            "camo_smog",
            "camo_tiger",
            "camo_tiger_stripes",
            "camo_woodland"
        });

    public static IReadOnlyList<CharacterFactionOptions> Factions { get; } =
        Array.AsReadOnly(new[]
        {
            Options(
                "wind",
                [30100, 31010],
                [30105],
                [56020, 56010],
                ["olive", "sand", "brown", "khaki"]),

            Options(
                "order",
                [36030, 27010],
                [36035, 30080],
                [56010, 56020],
                ["blue_gray", "graphite", "navy", "gray"]),

            Options(
                "syndicate",
                [35010, 27520],
                [30060, 27525],
                [52040, 54810],
                ["black", "dark_gray", "white", "burgundy"])
        });

    public static CharacterFactionOptions? FindFaction(
        string? id)
    {
        return Factions.FirstOrDefault(
            faction => string.Equals(
                faction.Id,
                id,
                StringComparison.Ordinal));
    }

    public static bool IsStarterFaction(
        string? factionId)
    {
        return FindFaction(factionId) is
        {
            AvailableAtCreation: true
        };
    }

    public static bool TryValidateCreation(
        CharacterCreateRequest request,
        out string errorCode)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!IsStarterFaction(request.FactionId))
        {
            errorCode = "invalid_appearance";

            return false;
        }

        return TryValidate(
            request,
            out errorCode);
    }

    public static IReadOnlyList<string> GetCamouflageIds(
        string? factionId,
        int typeId)
    {
        bool allowed = factionId switch
        {
            "wind" => typeId is 30100 or 30105,
            "order" => typeId is 36030 or 27010 or 36035 or 30080,
            _ => false
        };

        return allowed
            ? CamouflageIds
            : Array.Empty<string>();
    }

    public static string NormalizeName(
        string? name)
    {
        if (name is null || name.Length > 128)
        {
            return string.Empty;
        }

        try
        {
            return name.Trim().Normalize(
                NormalizationForm.FormKC);
        }
        catch (ArgumentException)
        {
            return string.Empty;
        }
    }

    public static bool TryValidate(
        CharacterCreateRequest request,
        out string errorCode)
    {
        ArgumentNullException.ThrowIfNull(request);

        string name = NormalizeName(request.Name);

        if (name.Length is < 3 or > 24 ||
            !char.IsLetter(name[0]) ||
            name.Any(character =>
                !char.IsLetterOrDigit(character) &&
                character is not ('_' or '-')))
        {
            errorCode = "invalid_name";
            return false;
        }

        if (!CharacterFaceRules.IsValid(
                request.HairType,
                request.BeardType,
                request.MustacheType,
                request.HairColor))
        {
            errorCode = "invalid_appearance";
            return false;
        }

        if (!CharacterFaceDetailsRules.IsValid(
                request.FaceShape,
                request.SkinColor,
                request.EyeColor))
        {
            errorCode = "invalid_appearance";

            return false;
        }

        CharacterFactionOptions? faction =
            FindFaction(request.FactionId);

        if (faction is null ||
            !faction.TorsoTypes.Contains(request.TorsoType) ||
            !faction.LegsTypes.Contains(request.LegsType) ||
            !faction.BootsTypes.Contains(request.BootsType))
        {
            errorCode = "invalid_appearance";
            return false;
        }

        if (!IsClothingStyleAllowed(
                faction,
                request.TorsoType,
                request.TorsoColor) ||
            !IsClothingStyleAllowed(
                faction,
                request.LegsType,
                request.LegsColor) ||
            !faction.Colors.Contains(request.BootsColor))
        {
            errorCode = "invalid_appearance";
            return false;
        }

        errorCode = string.Empty;
        return true;
    }

    private static bool IsClothingStyleAllowed(
        CharacterFactionOptions faction,
        int typeId,
        string styleId)
    {
        if (string.IsNullOrWhiteSpace(styleId) ||
            styleId.Length > 32)
        {
            return false;
        }

        if (faction.Colors.Contains(styleId))
        {
            return true;
        }

        IReadOnlyList<string> camouflages =
            GetCamouflageIds(faction.Id, typeId);

        // Compatibility with previously saved characters.
        if (camouflages.Contains(styleId))
        {
            return true;
        }

        int separator = styleId.IndexOf('+');

        if (separator <= 0 ||
            separator >= styleId.Length - 1)
        {
            return false;
        }

        string colorId = styleId[..separator];
        string camouflageId = styleId[(separator + 1)..];

        return faction.Colors.Contains(colorId) &&
               camouflages.Contains(camouflageId);
    }

    private static CharacterFactionOptions Options(
        string id,
        int[] torso,
        int[] legs,
        int[] boots,
        string[] colors)
    {
        bool availableAtCreation =
            id is "wind" or "order" or "syndicate";

        return new CharacterFactionOptions(
            id,
            Array.AsReadOnly(torso),
            Array.AsReadOnly(legs),
            Array.AsReadOnly(boots),
            Array.AsReadOnly(colors),
            availableAtCreation);
    }
}
