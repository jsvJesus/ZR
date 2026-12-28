#include "Terrain/RainRipples.hlsli"

struct WetSurface
{
    float wetness;
    float puddle;
    float3 waterNormal;
    float2 drops;
};

float3 WetHash(float2 cell)
{
    float3 p = frac(float3(cell.xyx) * float3(0.1031f, 0.1030f, 0.0973f));
    p += dot(p, p.yxz + 33.33f);
    return frac((p.xxy + p.yzz) * p.zyx);
}

float WetNoise(float2 uv)
{
    float2 cell = floor(uv);
    float2 f = frac(uv);
    f = f * f * (3.0f - 2.0f * f);
    float a = WetHash(cell).x;
    float b = WetHash(cell + float2(1, 0)).x;
    float c = WetHash(cell + float2(0, 1)).x;
    float d = WetHash(cell + float2(1, 1)).x;
    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}

float PuddleCoverage(float2 position, float moisture, float depression)
{
    float scale = max(WeatherPattern.y, 1.0f);
    float2 uv = position / scale;
    float3 seed = WetHash(floor(uv));
    float asphalt = WeatherOptions.z;
    float chance = saturate(WeatherPattern.z * (0.85f + 0.65f * asphalt) + depression * 0.28f);
    float accumulation = smoothstep(0.0f, 0.09f, chance - seed.z);
    if (accumulation <= 0.0f) return 0.0f;

    // Keep each footprint inside its cell, with an irregular shoreline.
    float2 center = 0.5f + (seed.xy - 0.5f) * 0.22f;
    float radius = lerp(0.055f, 0.31f, seed.x * seed.x) * lerp(0.75f, 1.0f, asphalt);
    float2 delta = frac(uv) - center;
    float angle = seed.z * 6.2831853f;
    float2 axis = float2(cos(angle), sin(angle));
    delta = float2(dot(delta, axis), dot(delta, float2(-axis.y, axis.x)));
    delta.y *= lerp(1.0f, 1.9f, seed.y);
    float edgeNoise = WetNoise(uv * 9.0f) * 0.7f + WetNoise(uv * 24.0f) * 0.3f;
    float shape = length(delta) + (edgeNoise - 0.5f) * 0.12f * WeatherPattern.x;
    float waterline = radius * smoothstep(0.15f, 0.9f, moisture) * accumulation;
    return 1.0f - smoothstep(waterline * 0.76f, waterline + 0.008f, shape);
}

float Runoff(float2 position, float2 downhill, float slope, float moisture)
{
    if (slope <= 0.025f) return 0.0f;
    float2 across = float2(-downhill.y, downhill.x);
    float2 uv = float2(dot(position, across), dot(position, downhill));
    float speed = lerp(0.16f, 0.85f, saturate(slope * 3.0f));
    float channel = WetNoise(uv * float2(3.0f, 0.28f));
    float stream = WetNoise(float2(uv.x * 4.0f, (uv.y - EnvironmentCamera.w * speed) * 1.8f));
    float flow = smoothstep(0.67f, 0.86f, channel) * lerp(0.35f, 1.0f, stream);
    return flow * smoothstep(0.025f, 0.11f, slope) * moisture;
}

WetSurface EvaluateWetSurface(float3 world, float3 surface, float depression)
{
    WetSurface result;
    result.wetness = 0.0f;
    result.puddle = 0.0f;
    result.drops = 0.0f;
    result.waterNormal = float3(0.0f, 1.0f, 0.0f);

    float moisture = saturate(WeatherPattern.w);
    if (moisture <= 0.001f && (WeatherOptions.x < 0.5f || EnvironmentAmbient.w < 0.01f))
        return result;

    // Rain reaches the entire exposed layer. The clearance avoids sampling
    // the terrain itself in the overhead depth map on uneven ground.
    float exposure = SkyVisibility(world + float3(0.0f, 0.45f, 0.0f));
    result.wetness = saturate(WeatherSurface.x) * exposure;
    if (WeatherOptions.x > 0.5f && exposure > 0.01f)
        result.drops = RainRippleSlope(world, exposure) * saturate(surface.y);

    if (WeatherPattern.z > 0.0f && moisture > 0.15f && exposure > 0.01f)
    {
        float slope = length(surface.xz) / max(surface.y, 0.05f);
        float flatness = 1.0f - smoothstep(0.018f, 0.075f, slope);
        float pool = flatness > 0.0f ? PuddleCoverage(world.xz, moisture, depression) * flatness : 0.0f;
        float2 downhill = surface.xz / max(length(surface.xz), 0.0001f);
        float flow = Runoff(world.xz, downhill, slope, moisture);
        result.puddle = saturate(pool + flow * 0.38f * saturate(WeatherPattern.z * 3.0f)) * exposure;
        result.waterNormal = normalize(lerp(float3(0, 1, 0), surface, flow));
    }

    result.waterNormal = normalize(result.waterNormal + float3(result.drops.x, 0, result.drops.y));
    return result;
}

float3 WetNormal(float3 normal, WetSurface wet)
{
    normal.xz += wet.drops * 0.45f;
    return normalize(lerp(normal, wet.waterNormal, wet.puddle));
}

float4 ApplySurfaceWater(float3 world, float3 view, float3 normal, WetSurface wet,
    inout float3 color, inout float3 ambient)
{
    float2 ripple = wet.drops;
    float splash = saturate(length(ripple) * 4.0f) * (1.0f - wet.puddle);
    color += EnvironmentAmbient.rgb * splash * 0.16f;

    // A wet film retains the texture; standing water has a much smoother surface.
    float film = wet.wetness * lerp(0.045f, 0.13f, WeatherOptions.z);
    float amount = lerp(film, 1.0f, wet.puddle);
    if (amount < 0.001f) return 0.0f;

    float3 reflectedNormal = normalize(lerp(normal, wet.waterNormal, 0.55f * wet.wetness));
    float facing = saturate(dot(view, reflectedNormal));
    float fresnel = 0.04f + 0.96f * pow(1.0f - facing, 5.0f);
    float reflection = WeatherOptions.y * amount * (0.45f + 0.55f * fresnel);
    float3 reflected = reflect(-view, reflectedNormal);
    float3 sky = lerp(EnvironmentFog.rgb, EnvironmentAmbient.rgb * 1.5f, saturate(reflected.y));
    float transmission = lerp(1.0f, 0.55f, wet.puddle) * (1.0f - reflection);
    color = color * transmission + sky * reflection;
    ambient *= transmission;
    return float4(reflectedNormal.xz, world.y, 1.0f) * reflection;
}
