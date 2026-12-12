using System.Collections.ObjectModel;
using System.Globalization;
using System.Numerics;
using Network.Characters;
using Network.Messages;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Characters;
using ZoneReborn.World.Textures.Dds;

namespace Client.Views.MainMenu;

internal static class CharacterFaceDetails
{
    private const string EyeMask =
        "characters2/clothing/ManNude/Textures/Eye_mask.dds";

    public static object BuildCatalog()
    {
        return new
        {
            DefaultShape =
                CharacterFaceDetailsRules.DefaultShape,

            DefaultColor =
                CharacterFaceDetailsRules.DefaultColor,

            SkinColors =
                CharacterFaceDetailsRules.SkinColors,

            EyeColors =
                CharacterFaceDetailsRules.EyeColors,

            Controls = Enum
                .GetValues<FaceShapeParameter>()
                .Select(parameter => new
                {
                    Index = (int)parameter,

                    Label =
                        $"faceShape{parameter}",

                    Neutral =
                        CharacterFaceDetailsRules
                            .GetNeutralValue(parameter)
                })
                .ToArray()
        };
    }

    public static CharacterAsset Apply(
        AssetPaths assets,
        CharacterAsset character,
        CharacterCreateRequest selection,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(character);
        ArgumentNullException.ThrowIfNull(selection);

        if (!CharacterFaceDetailsRules.IsValid(
                selection.FaceShape,
                selection.SkinColor,
                selection.EyeColor))
        {
            throw new InvalidDataException(
                "Invalid character face details.");
        }

        token.ThrowIfCancellationRequested();

        IReadOnlyDictionary<string, Matrix4x4> transforms =
            BuildTransforms(
                selection.FaceShape);

        ValidateHead(
            character,
            transforms);

        bool changeSkin =
            selection.SkinColor !=
            CharacterFaceDetailsRules.DefaultColor;

        bool changeEyes =
            selection.EyeColor !=
            CharacterFaceDetailsRules.DefaultColor;

        Vector3 skinColor = changeSkin
            ? ParseColor(selection.SkinColor)
            : Vector3.One;

        Vector3 eyeColor = changeEyes
            ? ParseColor(selection.EyeColor)
            : Vector3.One;

        string? eyeMaskPath = null;

        if (changeEyes)
        {
            eyeMaskPath =
                AssetPathResolver.Resolve(
                    assets.Root,
                    EyeMask);

            DdsReader.Read(eyeMaskPath);
        }

        bool skinApplied = false;
        bool eyesApplied = false;

        var meshes =
            new CharacterMesh[character.Meshes.Length];

        for (int index = 0;
             index < meshes.Length;
             index++)
        {
            token.ThrowIfCancellationRequested();

            CharacterMesh mesh =
                character.Meshes[index];

            if (changeSkin &&
                mesh.Surface.UsesSkinTint)
            {
                mesh = mesh with
                {
                    DiffuseColor = new Vector4(
                        skinColor,
                        mesh.DiffuseColor.W)
                };

                skinApplied = true;
            }

            if (changeEyes &&
                mesh.MaterialName.Equals(
                    "Eyes_skinned",
                    StringComparison.OrdinalIgnoreCase))
            {
                mesh = mesh with
                {
                    Surface = mesh.Surface with
                    {
                        UseIrisTint = true,

                        DiffuseMaskPath =
                            eyeMaskPath,

                        ColourMaskPath = null,

                        ColourR = new Vector4(
                            eyeColor,
                            1f)
                    }
                };

                eyesApplied = true;
            }

            meshes[index] = mesh;
        }

        if (changeSkin && !skinApplied)
        {
            throw new InvalidDataException(
                "Skin material was not found.");
        }

        if (changeEyes && !eyesApplied)
        {
            throw new InvalidDataException(
                "Eye material was not found.");
        }

        return character with
        {
            FaceTransforms = transforms,
            Meshes = meshes
        };
    }

    private static IReadOnlyDictionary<string, Matrix4x4>
        BuildTransforms(string shape)
    {
        var transforms =
            new Dictionary<string, Matrix4x4>(
                StringComparer.Ordinal);

        Move(
            FaceShapeParameter.NoseWidth,
            Vector3.UnitX,
            -0.003f,
            0.003f,
            "Nose_Left",
            "Nose_Right");

        Move(
            FaceShapeParameter.NoseDepth,
            Vector3.UnitZ,
            -0.004f,
            0.0025f,
            "Nose_Left",
            "Nose_Right");

        Move(
            FaceShapeParameter.NoseBridge,
            Vector3.UnitX,
            -0.011f,
            0.008f,
            "Nose_Center");

        Move(
            FaceShapeParameter.JawHeight,
            Vector3.UnitY,
            -0.0025f,
            0.0025f,
            "Jaw");

        Move(
            FaceShapeParameter.JawDepth,
            Vector3.UnitZ,
            -0.003f,
            0.003f,
            "Jaw");

        Move(
            FaceShapeParameter.CheekWidth,
            Vector3.UnitX,
            -0.008f,
            0.009f,
            "Cheek_Left",
            "Cheek_Right");

        Move(
            FaceShapeParameter.CheekboneHeight,
            Vector3.UnitY,
            -0.004f,
            0.004f,
            "CheekBones_Top_Left",
            "CheekBones_Top_Right");

        Move(
            FaceShapeParameter.CheekboneDepth,
            Vector3.UnitZ,
            -0.0019f,
            0.0043f,
            "Cheekbones_Front_Left",
            "Cheekbones_Front_Right");

        Move(
            FaceShapeParameter.MouthWidth,
            Vector3.UnitX,
            -0.003f,
            0.003f,
            "Lip_Left",
            "Lip_Right");

        ScaleZ(
            FaceShapeParameter.UpperLip,
            0.5f,
            1.7f,
            "Lip_Top_Left",
            "Lip_Top_Right",
            "Lip_Top_Center");

        ScaleZ(
            FaceShapeParameter.LowerLip,
            0.5f,
            1.5f,
            "Lip_Bottom_Left",
            "Lip_Bottom_Right",
            "Lip_Bottom_Center");

        Move(
            FaceShapeParameter.EyeSpacing,
            Vector3.UnitY,
            -0.002f,
            0.002f,
            "Eye_Base_Left",
            "Eye_Base_Right");

        Move(
            FaceShapeParameter.EyeCornerDepth,
            Vector3.UnitZ,
            -0.003f,
            0.003f,
            "Eye_Left_OutAngle",
            "Eye_Right_OutAngle");

        Move(
            FaceShapeParameter.BrowHeight,
            Vector3.UnitX,
            0f,
            0.0045f,
            "Brow_Left",
            "Brow_Right");

        Move(
            FaceShapeParameter.BrowDepth,
            Vector3.UnitZ,
            -0.003f,
            0.005f,
            "Brow_Left",
            "Brow_Right");

        Move(
            FaceShapeParameter.ChinDepth,
            Vector3.UnitZ,
            -0.015f,
            0.01f,
            "Chin_Bottom");

        return new ReadOnlyDictionary<string, Matrix4x4>(
            transforms);

        void Move(
            FaceShapeParameter parameter,
            Vector3 axis,
            float minimum,
            float maximum,
            params string[] bones)
        {
            float amount =
                CharacterFaceDetailsRules.ResolveValue(
                    shape,
                    parameter,
                    minimum,
                    maximum);

            if (amount == 0f)
            {
                return;
            }

            Matrix4x4 matrix =
                Matrix4x4.CreateTranslation(
                    axis * amount);

            foreach (string bone in bones)
            {
                AddTransform(
                    bone,
                    matrix);
            }
        }

        void ScaleZ(
            FaceShapeParameter parameter,
            float minimum,
            float maximum,
            params string[] bones)
        {
            float scale =
                CharacterFaceDetailsRules.ResolveValue(
                    shape,
                    parameter,
                    minimum,
                    maximum,
                    neutral: 1f);

            if (scale == 1f)
            {
                return;
            }

            Matrix4x4 matrix =
                Matrix4x4.CreateScale(
                    1f,
                    1f,
                    scale);

            foreach (string bone in bones)
            {
                AddTransform(
                    bone,
                    matrix);
            }
        }

        void AddTransform(
            string bone,
            Matrix4x4 matrix)
        {
            if (transforms.TryGetValue(
                    bone,
                    out Matrix4x4 previous))
            {
                transforms[bone] =
                    previous * matrix;
            }
            else
            {
                transforms.Add(
                    bone,
                    matrix);
            }
        }
    }

    private static void ValidateHead(
        CharacterAsset character,
        IReadOnlyDictionary<string, Matrix4x4> transforms)
    {
        if (transforms.Count == 0)
        {
            return;
        }

        CharacterMesh head =
            character.Meshes.FirstOrDefault(
                mesh => mesh.MaterialName.Equals(
                    "Head_skinned",
                    StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidDataException(
                "Character head was not found.");

        HashSet<string> nodes =
            head.Rig.Nodes
                .Select(node => node.Name)
                .ToHashSet(StringComparer.Ordinal);

        foreach (string bone in transforms.Keys)
        {
            if (!nodes.Contains(bone))
            {
                throw new InvalidDataException(
                    $"Face bone '{bone}' was not found.");
            }
        }
    }

    private static Vector3 ParseColor(string color)
    {
        uint rgb = uint.Parse(
            color,
            NumberStyles.HexNumber,
            CultureInfo.InvariantCulture);

        return new Vector3(
            (rgb >> 16) & 255,
            (rgb >> 8) & 255,
            rgb & 255) / 255f;
    }
}
