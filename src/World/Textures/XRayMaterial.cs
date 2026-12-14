using System.Numerics;

namespace ZoneReborn.World.Textures;

/// <summary>Original X-Ray maps remain linear, packed DDS data, never RGB normal maps.</summary>
public sealed record XRayMaterial
{
    public string BumpPath { get; init; } = "";
    public string CorrectionPath { get; init; } = "";
    public string ThmPath { get; init; } = "";
    public string BumpThmPath { get; init; } = "";
    public float Material { get; init; } = 1;
    // The SDK uses virtual height when baking normals. Do not apply it again to normals.
    public float VirtualHeight { get; init; } = 0.05f;
    public bool Parallax { get; init; }

    public Vector4 ShaderParameters(bool bumpReady, bool correctionReady) => new(
        bumpReady ? 1 : 0, correctionReady ? 1 : 0,
        bumpReady && correctionReady && Parallax ? 0.02f : 0, Material);
}
