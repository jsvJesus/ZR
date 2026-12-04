using System.Globalization;

namespace ZoneReborn.World.Characters.Locomotion;

internal static class WeaponReloadScript
{
    public static WeaponReloadSegment[]? Build(
        LocomotionLibrary library,
        string script,
        int rounds)
    {
        if (rounds <= 0 ||
            !script.StartsWith(
                "script:",
                StringComparison.Ordinal))
        {
            return null;
        }

        string[] parts = script.Split(':');

        if (parts.Length < 2)
        {
            return null;
        }

        return parts[1] switch
        {
            "Nagan" =>
                BuildLoop(
                    library,
                    "reload_REVOLVER_NAGAN",
                    rounds),

            "ReloadMossberg500" =>
                BuildLoop(
                    library,
                    "reload_MOSSBERG500",
                    rounds),

            "ReloadMOSIN" =>
                BuildManual(
                    library,
                    "reload_MOSIN",
                    parts,
                    rounds,
                    46,
                    67),

            "ReloadSKSManual" =>
                BuildManual(
                    library,
                    "reload_SKS",
                    parts,
                    rounds,
                    46,
                    67),

            "ReloadTOZ34" or
            "ReloadTOZ34Shortened" =>
                BuildManual(
                    library,
                    "reload_TOZ34",
                    parts,
                    Math.Min(rounds, 2),
                    90,
                    102),

            "ReloadRPG" =>
                BuildSingle(
                    library,
                    "reload_RPG7"),

            _ => null
        };
    }

    private static WeaponReloadSegment[]? BuildLoop(
        LocomotionLibrary library,
        string name,
        int rounds)
    {
        if (!library.Actions.TryGetValue(
                name + "_in",
                out CharacterAction? enter) ||
            !library.Actions.TryGetValue(
                name + "_loop",
                out CharacterAction? loop) ||
            !library.Actions.TryGetValue(
                name + "_out",
                out CharacterAction? exit))
        {
            return null;
        }

        var result = new List<WeaponReloadSegment>
        {
            Full(enter, 0)
        };

        for (int i = 0; i < rounds; i++)
        {
            result.Add(
                Full(loop, 1));
        }

        result.Add(
            Full(exit, 0));

        return result.ToArray();
    }

    private static WeaponReloadSegment[]? BuildManual(
        LocomotionLibrary library,
        string name,
        string[] parts,
        int rounds,
        int defaultFirst,
        int defaultLast)
    {
        if (!library.Actions.TryGetValue(
                name,
                out CharacterAction? action))
        {
            return null;
        }

        int first = defaultFirst;
        int last = defaultLast;

        if (parts.Length == 4)
        {
            if (!int.TryParse(
                    parts[2],
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out first) ||
                !int.TryParse(
                    parts[3],
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out last))
            {
                return null;
            }
        }
        else if (parts.Length != 2)
        {
            return null;
        }

        CharacterClip clip = action.Clip;

        if (clip.Direction <= 0f ||
            first < clip.FirstFrame ||
            last > clip.LastFrame ||
            first >= last)
        {
            return null;
        }

        var result =
            new List<WeaponReloadSegment>();

        if (clip.FirstFrame < first)
        {
            result.Add(
                new WeaponReloadSegment(
                    action,
                    clip.FirstFrame,
                    first,
                    0));
        }

        for (int i = 0; i < rounds; i++)
        {
            result.Add(
                new WeaponReloadSegment(
                    action,
                    first,
                    last,
                    1));
        }

        if (last < clip.LastFrame)
        {
            result.Add(
                new WeaponReloadSegment(
                    action,
                    last,
                    clip.LastFrame,
                    0));
        }

        return result.ToArray();
    }

    private static WeaponReloadSegment[]? BuildSingle(
        LocomotionLibrary library,
        string name)
    {
        if (!library.Actions.TryGetValue(
                name,
                out CharacterAction? action))
        {
            return null;
        }

        return
        [
            Full(action, 1)
        ];
    }

    private static WeaponReloadSegment Full(
        CharacterAction action,
        int insertCount)
    {
        return new WeaponReloadSegment(
            action,
            action.Clip.FirstFrame,
            action.Clip.LastFrame,
            insertCount);
    }
}
