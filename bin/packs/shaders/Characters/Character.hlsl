#include "Environment/Lighting.hlsli"
#include "Scene/MaterialSurface.hlsli"

cbuffer CharacterConstants : register(b0)
{
    row_major float4x4 World;
    row_major float4x4 ViewProjection;
    float4 DiffuseColor;
    float4 ColourR;
    float4 ColourG;
    float4 ColourB;
    float4 ColourA;
    float4 PatternScaleShift;
    float4 PatternOptions;
    float4 OpacityScaleShift;
    float4 SurfaceOptions;
    float4 NormalOptions;
    float4 XRayParameters;
};

Texture2D Diffuse : register(t0);
Texture2D DiffuseMask : register(t1);
Texture2D ColourMask : register(t2);
Texture2D OpacityMask : register(t3);
Texture2D NormalMap : register(t4);
Texture2D CorrectionMap : register(t5);

SamplerState SurfaceSampler : register(s0);

struct VertexInput
{
    float3 Position : POSITION;
    float3 Normal : NORMAL;
    float2 Uv : TEXCOORD0;
    float2 Uv2 : TEXCOORD1;
};

struct PixelInput
{
    float4 Position : SV_POSITION;
    float3 Normal : NORMAL;
    float2 Uv : TEXCOORD0;
    float2 Uv2 : TEXCOORD1;
    float3 RelativeWorld : TEXCOORD2;
};

PixelInput VSMain(VertexInput input)
{
    PixelInput output;

    float4 position = mul(
        float4(input.Position, 1),
        World
    );

    output.Position = mul(
        position,
        ViewProjection
    );

    output.RelativeWorld = position.xyz;

    output.Normal = mul(
        float4(input.Normal, 0),
        World
    ).xyz;

    output.Uv = input.Uv;
    output.Uv2 = input.Uv2;

    return output;
}

SurfaceOutput PSMain(PixelInput input, bool frontFace : SV_IsFrontFace)
{
    MaterialSurface surface = SampleMaterialSurface(Diffuse, NormalMap, CorrectionMap, SurfaceSampler,
        input.Uv, DerivativeMaterialFrame(normalize(input.Normal), input.RelativeWorld, input.Uv),
        -input.RelativeWorld, NormalOptions.x > 0.5f, NormalOptions.y, XRayParameters);
    float4 color = surface.Color;
    if (!frontFace && NormalOptions.x > 0.5f) surface.Normal = -surface.Normal;

    color.rgb *= DiffuseColor.rgb;

    if (PatternOptions.w > 2.5)
    {
        float3 irisMask = saturate(
            DiffuseMask.Sample(
                SurfaceSampler,
                input.Uv
            ).rgb
        );

        color.rgb *= lerp(
            float3(1.0, 1.0, 1.0),
            ColourR.rgb,
            irisMask
        );
    }
    else if (PatternOptions.w > 0.5)
    {
        float2 uv = lerp(
            input.Uv,
            input.Uv2,
            PatternOptions.z
        ) * PatternScaleShift.xy;

        uv = float2(
            uv.x * PatternOptions.x -
            uv.y * PatternOptions.y,

            uv.x * PatternOptions.y +
            uv.y * PatternOptions.x
        ) + PatternScaleShift.zw;

        float4 weights = ColourMask.Sample(
            SurfaceSampler,
            uv
        ) * float4(
            ColourR.a,
            ColourG.a,
            ColourB.a,
            ColourA.a
        );

        float total = dot(
            weights,
            float4(1, 1, 1, 1)
        );

        float3 backgroundTint = PatternOptions.w > 1.5? ColourA.rgb: float3(1, 1, 1);

        float3 tint = (
            weights.r * ColourR.rgb +
            weights.g * ColourG.rgb +
            weights.b * ColourB.rgb +
            weights.a * ColourA.rgb +
            backgroundTint * max(1 - total, 0)
        ) / max(total, 1);

        float3 coverage = saturate(
            DiffuseMask.Sample(
                SurfaceSampler,
                input.Uv
            ).rgb
        );

        color.rgb *= lerp(
            float3(1, 1, 1),
            tint,
            coverage
        );
    }

    if (SurfaceOptions.x > 0.5)
    {
        color.a *= DiffuseColor.a;
        float2 opacityUv =
            input.Uv * OpacityScaleShift.xy +
            OpacityScaleShift.zw;

        color.a *= OpacityMask.Sample(
            SurfaceSampler,
            opacityUv
        ).r;

        clip(color.a - SurfaceOptions.y);
    }
    else
    {
        color.a = 1;
    }

    // Character visibility when the TPS camera approaches
    // the player's body because of scene collisions.
    color.a *= saturate(SurfaceOptions.z);

    if (SurfaceOptions.w > 0.5f)
    {
        float3 normal = surface.Normal;

        float3 keyDirection = normalize(
            float3(-0.45f, 0.75f, 0.65f));

        float3 fillDirection = normalize(
            float3(0.65f, 0.35f, 0.50f));

        float3 rimDirection = normalize(
            float3(0.15f, 0.60f, -0.80f));

        float keyLight = saturate(
            dot(normal, keyDirection));

        float fillLight = saturate(
            dot(normal, fillDirection));

        float rimLight = saturate(
            dot(normal, rimDirection));

        float3 lighting =
            float3(0.44f, 0.45f, 0.43f) +
            keyLight * float3(0.66f, 0.63f, 0.58f) +
            fillLight * float3(0.20f, 0.23f, 0.25f) +
            rimLight * float3(0.16f, 0.18f, 0.15f);

        color.rgb = saturate(
            color.rgb * lighting);
        float3 view = -input.RelativeWorld * rsqrt(max(dot(input.RelativeWorld, input.RelativeWorld), 0.000001f));
        float3 halfway = normalize(keyDirection + view);
        color.rgb += surface.Gloss * pow(saturate(dot(normal, halfway)), surface.SpecularPower) * keyLight;

        color.rgb *= NormalOptions.z;
        if (SurfaceOptions.w < 1.5f)
        {
            color.a = 1.0f;
        }

        return MakeSurfaceOutput(
            color,
            float3(0.0f, 0.0f, 0.0f));
    }

    float3 worldPosition =
        input.RelativeWorld + EnvironmentCamera.xyz;

    float3 ambient;
    float visibility;
    color.rgb = ShadeEnvironment(
        color.rgb,
        surface.Normal,
        worldPosition,
        ambient,
        visibility
    );
    if (surface.Gloss > 0)
    {
        float3 view = -input.RelativeWorld * rsqrt(max(dot(input.RelativeWorld, input.RelativeWorld), 0.000001f));
        float3 light = normalize(EnvironmentSun.xyz);
        float3 halfway = normalize(light + view);
        color.rgb += surface.Gloss * pow(saturate(dot(surface.Normal, halfway)), surface.SpecularPower)
            * saturate(dot(surface.Normal, light)) * visibility * EnvironmentSun.w;
    }

    return MakeSurfaceOutput(color, ambient);
}
