#include "Environment/SurfaceOutput.hlsli"

cbuffer EnvironmentLighting : register(b1)
{
    float4 EnvironmentSun;
    float4 EnvironmentSunColor;
    float4 EnvironmentAmbient; // rgb: ambient light, w: rain intensity
    float4 EnvironmentFog;
    float4 EnvironmentCamera; // xyz: position, w: elapsed seconds
};

#include "Environment/SunShadow.hlsli"

#include "Environment/SkyVisibility.hlsli"

float ShadowVisibility(float3 worldPosition, float overhead)
{
    float visibility = SunShadowVisibility(worldPosition, EnvironmentCamera.xyz, overhead);

    // Apply full occlusion under a roof, while preserving
    // the user-defined shadow strength outdoors.
    float strength = lerp(
        1.0f,
        saturate(EnvironmentShadowParams.y),
        overhead);

    return lerp(
        1.0f,
        visibility,
        strength);
}

float3 ShadeEnvironment(
    float3 surfaceColor,
    float3 normal,
    float3 worldPosition,
    out float3 ambientContribution,
    out float sunlightVisibility)
{
    float3 n = normalize(normal);

    float diffuse = saturate(
        dot(n, EnvironmentSun.xyz));

    float ambientFactor;
    float skyVisibility = SurfaceSkyVisibility(worldPosition, n, ambientFactor);
    sunlightVisibility = ShadowVisibility(worldPosition, skyVisibility);

    // Reflected daylight fills outdoor shadows and surfaces facing away from the sun.
    float daylight = saturate(EnvironmentSun.w * 2.0f);
    float bounce = (1.0f - diffuse * sunlightVisibility) * daylight;
    float3 ambientLighting = EnvironmentAmbient.rgb * ambientFactor *
        (1.0f + 0.35f * bounce * ambientFactor);

    float3 directLighting =
        EnvironmentSunColor.rgb *
        EnvironmentSun.w *
        diffuse *
        sunlightVisibility;

    float3 result = surfaceColor *
        (ambientLighting + directLighting);

    float distanceToCamera = length(
        worldPosition - EnvironmentCamera.xyz);

    float fog = 1.0f - exp(
        -max(EnvironmentFog.w, 0.0f) *
        distanceToCamera);

    ambientContribution = surfaceColor * ambientLighting * (1.0f - saturate(fog));

    return lerp(
        result,
        // Outdoor fog must not add full daylight to a covered tunnel.
        EnvironmentFog.rgb * ambientFactor,
        saturate(fog));
}

float3 ShadeEnvironment(float3 surfaceColor, float3 normal, float3 worldPosition, out float3 ambient)
{
    float visibility;
    return ShadeEnvironment(surfaceColor, normal, worldPosition, ambient, visibility);
}
