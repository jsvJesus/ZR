using System.Collections.ObjectModel;
using System.Globalization;
using System.Numerics;

namespace ZoneReborn.World.Characters.Customization;

public sealed record StarterCamouflage(
    string Id,
    string Texture,
    Vector4 ColourR,
    Vector4 ColourG,
    Vector4 ColourB,
    Vector4 ColourA);

public static class StarterCamouflageCatalog
{
    public static IReadOnlyDictionary<string, StarterCamouflage> Items
    {
        get;
    } = new ReadOnlyDictionary<string, StarterCamouflage>(
        new Dictionary<string, StarterCamouflage>(
            StringComparer.Ordinal)
        {
            ["camo_flora"] = Create(
                "camo_flora",
                "camo_vsr-98_flora.dds",
                "#596344",
                "#343C2B",
                "#94805A",
                "#242A20"),

            ["camo_butan"] = Create(
                "camo_butan",
                "camo_butan.dds",
                "#777C50",
                "#485238",
                "#9C9876",
                "#453B31"),

            ["camo_flecktarn"] = Create(
                "camo_flecktarn",
                "camo_flecktarn.dds",
                "#576044",
                "#333B2C",
                "#946746",
                "#302921"),

            ["camo_digital"] = Create(
                "camo_digital",
                "digital_camo.dds",
                "#737B6B",
                "#48534B",
                "#A4AAA0",
                "#333A36"),

            ["camo_berezka"] = Create(
                "camo_berezka",
                "camo_berezka.dds",
                "#596747",
                "#B3B79A",
                "#596747",
                "#B3B79A"),

            ["camo_partizan"] = Create(
                "camo_partizan",
                "camo_partizan.dds",
                "#5E6847",
                "#353E2B",
                "#7C6D52",
                "#262B22"),

            ["camo_smog"] = Create(
                "camo_smog",
                "camo_smog.dds",
                "#606A63",
                "#39413C",
                "#8E958B",
                "#2A302C"),

            ["camo_tiger"] = Create(
                "camo_tiger",
                "camo_tiger.dds",
                "#6D7044",
                "#343723",
                "#88724F",
                "#23261A"),

            ["camo_tiger_stripes"] = Create(
                "camo_tiger_stripes",
                "camo_tiger_stripes.dds",
                "#6B7352",
                "#262C20",
                "#8A7A58",
                "#171A15"),

            ["camo_woodland"] = Create(
                "camo_woodland",
                "camo_woodland.dds",
                "#5B6744",
                "#2F3727",
                "#7B5C3F",
                "#1F241D")
        });

    private static StarterCamouflage Create(
        string id,
        string texture,
        string red,
        string green,
        string blue,
        string alpha)
    {
        return new StarterCamouflage(
            id,
            $"characters2/camo/{texture}",
            ParseColor(red),
            ParseColor(green),
            ParseColor(blue),
            ParseColor(alpha));
    }

    public static StarterCamouflage ApplyBaseColor(
        StarterCamouflage camouflage,
        Vector3 baseColor)
    {
        baseColor = Vector3.Clamp(
            baseColor,
            Vector3.Zero,
            Vector3.One);

        Vector3 primary = baseColor;

        Vector3 secondary = baseColor * 0.65f;

        Vector3 highlight = Vector3.Lerp(
            baseColor,
            Vector3.One,
            0.14f);

        Vector3 shadow = baseColor * 0.38f;

        return camouflage with
        {
            ColourR = new Vector4(primary, 1f),
            ColourG = new Vector4(secondary, 1f),
            ColourB = new Vector4(highlight, 1f),
            ColourA = new Vector4(shadow, 1f)
        };
    }

    private static Vector4 ParseColor(
        string hex)
    {
        uint rgb = uint.Parse(
            hex.AsSpan(1),
            NumberStyles.HexNumber,
            CultureInfo.InvariantCulture);

        return new Vector4(
            ((rgb >> 16) & 255) / 255f,
            ((rgb >> 8) & 255) / 255f,
            (rgb & 255) / 255f,
            1f);
    }
}
