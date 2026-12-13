using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using ZoneReborn.World.Scene;

namespace ZoneReborn.World.Items;

public sealed record CatalogV2IconSettings(
    string ModelPath,
    float RotationX,
    float RotationY,
    float RotationZ,
    float Scale,
    float OffsetX,
    float OffsetY,
    float Exposure)
{
    public const string SectionName = "iconRender";

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    public void Validate()
    {
        if (ModelPath == null || ModelPath.Length > 1024)
        {
            throw new InvalidDataException(
                "Invalid icon model path.");
        }

        if (!string.IsNullOrWhiteSpace(ModelPath))
        {
            _ = SourceModelReader.Normalize(ModelPath);
        }

        ValidateRange(RotationX, -180f, 180f, nameof(RotationX));
        ValidateRange(RotationY, -180f, 180f, nameof(RotationY));
        ValidateRange(RotationZ, -180f, 180f, nameof(RotationZ));

        ValidateRange(Scale, 0.25f, 2f, nameof(Scale));

        ValidateRange(OffsetX, -0.5f, 0.5f, nameof(OffsetX));
        ValidateRange(OffsetY, -0.5f, 0.5f, nameof(OffsetY));

        ValidateRange(Exposure, 0.25f, 2f, nameof(Exposure));
    }

    internal static CatalogV2IconSettings? Read(
        JsonObject document)
    {
        if (!document.ContainsKey(SectionName))
        {
            return null;
        }

        if (document[SectionName] is not JsonObject section)
        {
            throw new InvalidDataException(
                "Invalid icon rendering settings.");
        }

        string[] required =
        [
            "modelPath",
            "rotationX",
            "rotationY",
            "rotationZ",
            "scale",
            "offsetX",
            "offsetY",
            "exposure"
        ];

        if (required.Any(key => !section.ContainsKey(key)))
        {
            throw new InvalidDataException(
                "Incomplete icon rendering settings.");
        }

        CatalogV2IconSettings settings =
            section.Deserialize<CatalogV2IconSettings>(Options)
            ?? throw new InvalidDataException(
                "Cannot deserialize icon rendering settings.");

        settings.Validate();

        return settings;
    }

    internal JsonObject ToJson()
    {
        Validate();

        return JsonSerializer.SerializeToNode(this, Options)!
            .AsObject();
    }

    private static void ValidateRange(
        float value,
        float minimum,
        float maximum,
        string name)
    {
        if (!float.IsFinite(value) ||
            value < minimum ||
            value > maximum)
        {
            throw new InvalidDataException(
                $"Invalid icon setting: {name}.");
        }
    }
}
