#include "Environment/Lighting.hlsli"
#include "Scene/MaterialSurface.hlsli"

cbuffer SceneConstants : register(b0)
{
    row_major float4x4 ViewProjection;
    float4 MaterialColor;
    float4 CameraPosition;
    float4 Parameters;
    float4 XRayParameters;
    float4 WeatherSurface;
    float4 WeatherPattern;
    float4 WeatherOptions;
};

#include "Terrain/WetSurface.hlsli"

Texture2D Diffuse : register(t0);
Texture2D NormalMap : register(t1);
Texture2D CorrectionMap : register(t2);
SamplerState SceneSampler : register(s0);

struct VertexInput
{
    float3 Position : POSITION;
    float3 Normal : NORMAL;
    float2 Uv : TEXCOORD0;
    float4 Tangent : TANGENT;
    float4 World0 : WORLD0;
    float4 World1 : WORLD1;
    float4 World2 : WORLD2;
    float4 World3 : WORLD3;
};

struct PixelInput
{
    float4 Position : SV_POSITION;
    float3 WorldPosition : TEXCOORD1;
    float3 Normal : NORMAL;
    float2 Uv : TEXCOORD0;
    float4 Tangent : TEXCOORD2;
};

PixelInput VSMain(VertexInput input)
{
    PixelInput output;

    float4x4 world = float4x4(
        input.World0,
        input.World1,
        input.World2,
        input.World3);

    float4 position = mul(
        float4(input.Position, 1),
        world);

    output.Position = mul(position, ViewProjection);
    output.WorldPosition = position.xyz;

    float3 x = input.World0.xyz;
    float3 y = input.World1.xyz;
    float3 z = input.World2.xyz;

    float determinant = dot(x, cross(y, z));
    float handedness = determinant < 0 ? -1 : 1;

    float3 normal = (
        input.Normal.x * cross(y, z)
        + input.Normal.y * cross(z, x)
        + input.Normal.z * cross(x, y)
    ) * handedness;

    output.Normal = dot(normal, normal) > 0.0000001
        ? normalize(normal)
        : float3(0, 1, 0);

    float3 tangent = mul(
        float4(input.Tangent.xyz, 0),
        world).xyz;

    output.Tangent = float4(
        tangent,
        input.Tangent.w * handedness);

    output.Uv = input.Uv;

    return output;
}

SurfaceOutput PSMain(
    PixelInput input,
    bool frontFace : SV_IsFrontFace)
{
    if (CameraPosition.w > 0.0f)
    {
        float distanceFade = 1.0f - smoothstep(CameraPosition.w * 0.75f,
            CameraPosition.w, length(input.WorldPosition - CameraPosition.xyz));
        float dither = frac(52.9829189f * frac(dot(floor(input.Position.xy),
            float2(0.06711056f, 0.00583715f))));
        clip(distanceFade - max(dither, 0.00001f));
    }

    MaterialSurface surface = SampleMaterialSurface(Diffuse, NormalMap, CorrectionMap, SceneSampler,
        input.Uv, MakeMaterialFrame(input.Normal, input.Tangent), CameraPosition.xyz - input.WorldPosition,
        Parameters.z > 0.5f, Parameters.w, XRayParameters);
    float4 color = surface.Color * MaterialColor;

    if (Parameters.x > 0)
        clip(color.a - Parameters.x);
    else if (Parameters.y > 0.5)
        clip(color.a - 0.01);
    else
        color.a = 1;

    float3 n = surface.Normal;

    if (!frontFace)
        n = -n;

    // Road strips use an up normal for lighting. Their actual slope comes from geometry.
    float3 face = cross(ddx(input.WorldPosition), ddy(input.WorldPosition));
    float3 slopeNormal = dot(face, face) > 1e-16f ? normalize(face) : float3(0, 1, 0);
    if (slopeNormal.y < 0.0f) slopeNormal = -slopeNormal;
    WetSurface wet = EvaluateWetSurface(input.WorldPosition, slopeNormal, 0.0f);
    if (wet.wetness > 0.0f || wet.puddle > 0.0f || any(wet.drops != 0.0f))
    {
        n = WetNormal(n, wet);
        color.rgb *= 1.0f - wet.wetness * WeatherSurface.y;
    }

    float3 lightDirection = normalize(
        EnvironmentSun.xyz);

    float facingLight = saturate(
        dot(n, lightDirection));

    float visibility;

    float3 ambient;
    color.rgb = ShadeEnvironment(
        color.rgb,
        n,
        input.WorldPosition,
        ambient,
        visibility);

    float3 viewDirection = CameraPosition.xyz
        - input.WorldPosition;

    viewDirection *= rsqrt(
        max(dot(viewDirection, viewDirection), 0.000001));

    float3 halfway = lightDirection + viewDirection;

    halfway *= rsqrt(
        max(dot(halfway, halfway), 0.000001));

    float gloss = lerp(surface.Gloss, WeatherSurface.w, wet.wetness);
    float power = lerp(surface.SpecularPower, 2.0f / max(0.01f, WeatherSurface.z * WeatherSurface.z), wet.wetness);
    float specular = gloss
        * pow(saturate(dot(n, halfway)), power)
        * facingLight
        * visibility
        * EnvironmentSun.w;

    color.rgb += specular;

    float4 reflection = ApplySurfaceWater(input.WorldPosition, viewDirection, n, wet, color.rgb, ambient);
    SurfaceOutput output = MakeSurfaceOutput(color, ambient);
    output.Reflection = reflection;
    return output;
}
