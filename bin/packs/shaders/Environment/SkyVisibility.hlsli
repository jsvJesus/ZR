// Diffuse bounce light retained under roofs, shared with the GTAO composition.
static const float ShelteredAmbient = 0.22f;

cbuffer EnvironmentSkyShadow : register(b3)
{
    row_major float4x4 EnvironmentSkyShadowMatrix;
    float4 EnvironmentSkyShadowParams;
};

Texture2D<float> EnvironmentSkyShadowTexture : register(t23);
SamplerComparisonState EnvironmentSkyShadowSampler : register(s8);

float SkyVisibility(float3 worldPosition)
{
    if (EnvironmentSkyShadowParams.x < 0.5f)
    {
        return 1.0f;
    }

    float4 lightPosition = mul(
        float4(worldPosition, 1.0f),
        EnvironmentSkyShadowMatrix);

    if (lightPosition.w <= 0.0f)
    {
        return 1.0f;
    }

    float3 projected =
        lightPosition.xyz / lightPosition.w;

    float2 uv = float2(
        projected.x * 0.5f + 0.5f,
        0.5f - projected.y * 0.5f);

    if (any(uv < 0.0f) ||
        any(uv > 1.0f) ||
        projected.z <= 0.0f ||
        projected.z >= 1.0f)
    {
        return 1.0f;
    }

    float texel = 1.0f /
        max(EnvironmentSkyShadowParams.y, 1.0f);

    float visibility = 0.0f;

    [unroll]
    for (int y = -1; y <= 1; y++)
    {
        [unroll]
        for (int x = -1; x <= 1; x++)
        {
            float2 offset =
                float2(x, y) * texel;

            visibility +=
                EnvironmentSkyShadowTexture.SampleCmpLevelZero(
                    EnvironmentSkyShadowSampler,
                    uv + offset,
                    projected.z -
                        EnvironmentSkyShadowParams.z);
        }
    }

    return saturate(visibility / 9.0f);
}

// Estimate indirect light from openings beside the receiver. The overhead
// visibility remains separate so lateral light cannot uncover the sun.
float SideSkyVisibility(float3 worldPosition, float3 normal)
{
    float3 projected = mul(float4(worldPosition, 1.0f), EnvironmentSkyShadowMatrix).xyz;
    float2 uv = projected.xy * float2(0.5f, -0.5f) + 0.5f;
    float2 scale = float2(EnvironmentSkyShadowMatrix._11, EnvironmentSkyShadowMatrix._32);
    float2 uvPerMeter = float2(0.5f, -0.5f) * scale;
    float depthPerMeter = EnvironmentSkyShadowMatrix._23;

    float total = 0.0f;
    float weightSum = 0.0f;
    [unroll]
    for (int i = 0; i < 8; ++i)
    {
        float angle = i * 0.7853981634f;
        float2 direction = float2(cos(angle), sin(angle));
        float distance = (i & 1) == 0 ? 1.5f : 6.0f;
        float2 tap = uv + direction * distance * uvPerMeter;
        float weight = saturate(0.6f + dot(normal.xz, direction));
        float reference = projected.z + depthPerMeter * (0.25f * distance)
            - EnvironmentSkyShadowParams.z;
        float visible = EnvironmentSkyShadowTexture.SampleCmpLevelZero(
            EnvironmentSkyShadowSampler, tap, reference);
        total += weight * visible;
        weightSum += weight;
    }

    return saturate(total / max(weightSum, 0.001f));
}

float SurfaceSkyVisibility(
    float3 worldPosition,
    float3 surfaceNormal,
    out float ambientFactor)
{
    // Move steep receivers out of the wall's own depth footprint.
    // Keep the offset local so underground surfaces stay under their roof.
    float wall = 1.0f - smoothstep(0.15f, 0.5f, abs(surfaceNormal.y));
    float offset = min(0.25f, EnvironmentSkyShadowParams.w * 1.5f);
    float3 probe = worldPosition + float3(0.0f, 0.05f, 0.0f);
    probe.xz += surfaceNormal.xz * (offset * wall);
    float sky = SkyVisibility(probe);
    float openness = sky;
    if (sky < 0.99f && EnvironmentSkyShadowParams.x > 0.5f)
    {
        float side = SideSkyVisibility(probe, surfaceNormal);
        openness = max(sky, smoothstep(0.0f, 0.75f, side) * 0.85f);
    }
    ambientFactor = lerp(ShelteredAmbient, 1.0f, openness);
    return sky;
}

