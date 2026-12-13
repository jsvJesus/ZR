namespace Runtime.UI.Items;

public sealed record ItemIconSettings(
    float RotationX = 0f,
    float RotationY = 0f,
    float RotationZ = 0f,
    float Scale = 1f,
    float OffsetX = 0f,
    float OffsetY = 0f,
    float Exposure = 1f)
{
    public static ItemIconSettings Default { get; } = new();

    public void Validate()
    {
        ValidateRange(RotationX, -180f, 180f, nameof(RotationX));
        ValidateRange(RotationY, -180f, 180f, nameof(RotationY));
        ValidateRange(RotationZ, -180f, 180f, nameof(RotationZ));
        ValidateRange(Scale, 0.25f, 2f, nameof(Scale));
        ValidateRange(OffsetX, -0.5f, 0.5f, nameof(OffsetX));
        ValidateRange(OffsetY, -0.5f, 0.5f, nameof(OffsetY));
        ValidateRange(Exposure, 0.25f, 2f, nameof(Exposure));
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
            throw new ArgumentOutOfRangeException(
                name,
                value,
                $"Expected a value between {minimum} and {maximum}.");
        }
    }
}
