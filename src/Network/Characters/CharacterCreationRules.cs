using System.Text;
using Network.Messages;

namespace Network.Characters;

public sealed record CharacterFactionOptions(
    string Id,
    IReadOnlyList<int> TorsoTypes,
    IReadOnlyList<int> LegsTypes,
    IReadOnlyList<int> BootsTypes,
    IReadOnlyList<string> Colors);

public static class CharacterCreationRules
{
    public static IReadOnlyList<CharacterFactionOptions> Factions { get; } = Array.AsReadOnly(new[]
    {
        Options("wind", [30100, 31010], [30105], [56020, 56030], ["olive", "sand", "brown", "khaki"]),
        Options("order", [36030, 27010], [36035, 30080], [56010, 56020], ["blue_gray", "graphite", "navy", "gray"]),
        Options("syndicate", [35010, 27520], [30060, 27525], [52040, 54810], ["black", "dark_gray", "white", "burgundy"])
    });

    public static CharacterFactionOptions? FindFaction(string? id) =>
        Factions.FirstOrDefault(faction => string.Equals(faction.Id, id, StringComparison.Ordinal));

    public static string NormalizeName(string? name)
    {
        if (name is null || name.Length > 128) return string.Empty;
        try { return name.Trim().Normalize(NormalizationForm.FormKC); }
        catch (ArgumentException) { return string.Empty; }
    }

    public static bool TryValidate(CharacterCreateRequest request, out string errorCode)
    {
        ArgumentNullException.ThrowIfNull(request);
        string name = NormalizeName(request.Name);
        if (name.Length is < 3 or > 24 || !char.IsLetter(name[0]) ||
            name.Any(character => !char.IsLetterOrDigit(character) && character is not ('_' or '-')))
        {
            errorCode = "invalid_name";
            return false;
        }

        CharacterFactionOptions? faction = FindFaction(request.FactionId);
        if (faction is null || !faction.TorsoTypes.Contains(request.TorsoType) ||
            !faction.LegsTypes.Contains(request.LegsType) || !faction.BootsTypes.Contains(request.BootsType) ||
            !faction.Colors.Contains(request.TorsoColor) || !faction.Colors.Contains(request.LegsColor) ||
            !faction.Colors.Contains(request.BootsColor))
        {
            errorCode = "invalid_appearance";
            return false;
        }

        errorCode = string.Empty;
        return true;
    }

    private static CharacterFactionOptions Options(string id, int[] torso, int[] legs, int[] boots, string[] colors) =>
        new(id, Array.AsReadOnly(torso), Array.AsReadOnly(legs), Array.AsReadOnly(boots), Array.AsReadOnly(colors));
}
