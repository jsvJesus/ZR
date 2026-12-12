namespace Network.Characters;

public sealed record FaceModelOption(
    int TypeId,
    string? Model,
    string? TintMatter,
    string? TintName);

public static class CharacterFaceRules
{
    private const string Root =
        "characters2/clothing/ManNude";

    public const string DefaultHairColor = "534a40";

    public static IReadOnlyList<FaceModelOption> Hair { get; } =
        Array.AsReadOnly(new FaceModelOption[]
        {
            new(0, null, null, null),

            HairOption(10600, "Hair_1"),
            HairOption(10601, "Hair_2"),
            HairOption(10602, "Hair_3"),
            HairOption(10603, "Hair_4"),
            HairOption(10604, "Hair_5")
        });

    public static IReadOnlyList<FaceModelOption> Beards { get; } =
        Array.AsReadOnly(new FaceModelOption[]
        {
            new(0, null, null, null),

            BeardOption(10900, "Beard_1"),
            BeardOption(10901, "Beard_2"),
            BeardOption(10902, "Beard_5")
        });

    public static IReadOnlyList<FaceModelOption> Mustaches { get; } =
        Array.AsReadOnly(new FaceModelOption[]
        {
            new(0, null, null, null),

            MustacheOption(10800, "Mustache_1"),
            MustacheOption(10801, "Mustache_2"),
            MustacheOption(10802, "Mustache_3")
        });

    public static IReadOnlyList<string> HairColors { get; } =
        Array.AsReadOnly(new[]
        {
            "e1e0e0",
            "c1b9ae",
            "9b8e7d",
            "796d5e",
            "534a40",
            "515253",
            "2a2a2a",
            "161616",
            "261807",
            "31271b",
            "5a412e",
            "a5653a",
            "ce9964",
            "f1dda0",
            "a48f64"
        });

    public static bool IsValid(
        int hairType,
        int beardType,
        int mustacheType,
        string? hairColor)
    {
        return Hair.Any(option => option.TypeId == hairType) &&
               Beards.Any(option => option.TypeId == beardType) &&
               Mustaches.Any(option => option.TypeId == mustacheType) &&
               hairColor is not null &&
               HairColors.Contains(hairColor);
    }

    private static FaceModelOption HairOption(
        int typeId,
        string name)
    {
        return new FaceModelOption(
            typeId,
            $"{Root}/Hair/{name}/{name}.model",
            "hair_skinned",
            "HairCustomizable");
    }

    private static FaceModelOption BeardOption(
        int typeId,
        string name)
    {
        return new FaceModelOption(
            typeId,
            $"{Root}/Beard/{name}/{name}.model",
            "beard_skinned",
            "BeardCustomizable");
    }

    private static FaceModelOption MustacheOption(
        int typeId,
        string name)
    {
        return new FaceModelOption(
            typeId,
            $"{Root}/Mustache/{name}/{name}.model",
            "moustache_skinned",
            "MoustacheCustomizable");
    }
}
