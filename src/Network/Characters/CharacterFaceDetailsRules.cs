namespace Network.Characters;

public enum FaceShapeParameter
{
    NoseWidth = 0,
    NoseDepth = 1,
    NoseBridge = 2,
    JawHeight = 3,
    JawDepth = 4,
    CheekWidth = 5,
    CheekboneHeight = 6,
    CheekboneDepth = 7,
    MouthWidth = 8,
    UpperLip = 9,
    LowerLip = 10,
    EyeSpacing = 11,
    EyeCornerDepth = 12,
    BrowHeight = 13,
    BrowDepth = 14,
    ChinDepth = 15
}

public static class CharacterFaceDetailsRules
{
    public const int ParameterCount = 16;

    public const int ShapeLength =
        ParameterCount * 2;

    public const string DefaultColor = "default";

    public const string DefaultShape =
        "50505050505050505050505050005050";

    public static IReadOnlyList<string> SkinColors { get; } =
        Array.AsReadOnly(new[]
        {
            DefaultColor,
            "e4e4e4",
            "cfcfcf",
            "c0c0c0",
            "ccc8b5",
            "e7dcc9",
            "fddcb3",
            "f2d8bd",
            "f7d1b3",
            "e1d6ce",
            "d7c9bf",
            "cbb8ab",
            "c1ac9e"
        });

    public static IReadOnlyList<string> EyeColors { get; } =
        Array.AsReadOnly(new[]
        {
            DefaultColor,
            "bac7c9",
            "9aadaf",
            "799295",
            "62797b",
            "4a5c5e",
            "4d8091",
            "699eaf",
            "85bfd6",
            "98c2ae",
            "7cb198",
            "62977d",
            "63553d",
            "88755e",
            "b89d87"
        });

    public static bool IsValid(
        string? shape,
        string? skinColor,
        string? eyeColor)
    {
        return IsValidShape(shape) &&
               skinColor is not null &&
               eyeColor is not null &&
               SkinColors.Contains(skinColor) &&
               EyeColors.Contains(eyeColor);
    }

    public static bool IsValidShape(string? shape)
    {
        if (shape is null ||
            shape.Length != ShapeLength)
        {
            return false;
        }

        foreach (char character in shape)
        {
            if (character is < '0' or > '9')
            {
                return false;
            }
        }

        return true;
    }

    public static int GetNeutralValue(
        FaceShapeParameter parameter)
    {
        return parameter == FaceShapeParameter.BrowHeight
            ? 0
            : 50;
    }

    public static int GetValue(
        string shape,
        FaceShapeParameter parameter)
    {
        if (!IsValidShape(shape))
        {
            throw new InvalidDataException(
                "Invalid face shape.");
        }

        int index = (int)parameter;

        if (index < 0 ||
            index >= ParameterCount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(parameter));
        }

        int offset = index * 2;

        return
            (shape[offset] - '0') * 10 +
            (shape[offset + 1] - '0');
    }

    public static float ResolveValue(
        string shape,
        FaceShapeParameter parameter,
        float minimum,
        float maximum,
        float neutral = 0f)
    {
        int value = GetValue(
            shape,
            parameter);

        int midpoint = GetNeutralValue(
            parameter);

        if (value == midpoint)
        {
            return neutral;
        }

        if (value < midpoint)
        {
            float amount =
                (midpoint - value) /
                (float)midpoint;

            return neutral +
                   (minimum - neutral) * amount;
        }

        float positiveAmount =
            (value - midpoint) /
            (float)(99 - midpoint);

        return neutral +
               (maximum - neutral) *
               positiveAmount;
    }
}
