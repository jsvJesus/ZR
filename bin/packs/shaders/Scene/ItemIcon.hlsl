#include "Scene/Scene.hlsl"

float4 PSItemIcon(
    PixelInput input,
    bool frontFace : SV_IsFrontFace) : SV_TARGET
{
    float4 color =
        Diffuse.Sample(SceneSampler, input.Uv) *
        MaterialColor;

    if (Parameters.x > 0.0f)
    {
        clip(color.a - Parameters.x);
        color.a = 1.0f;
    }
    else if (Parameters.y > 0.5f)
    {
        clip(color.a - 0.01f);
    }
    else
    {
        color.a = 1.0f;
    }

    float3 normal = normalize(input.Normal);

    float3 tangent =
        input.Tangent.xyz -
        normal * dot(normal, input.Tangent.xyz);

    if (Parameters.z > 0.5f &&
        dot(tangent, tangent) > 0.000001f)
    {
        tangent = normalize(tangent);

        float3 bitangent =
            cross(normal, tangent) *
            (input.Tangent.w < 0.0f ? -1.0f : 1.0f);

        float3 mapNormal =
            NormalMap.Sample(
                SceneSampler,
                input.Uv).xyz * 2.0f - 1.0f;

        normal = normalize(
            tangent * mapNormal.x +
            bitangent * mapNormal.y +
            normal * mapNormal.z);
    }

    if (!frontFace)
    {
        normal = -normal;
    }

    float3 viewDirection = normalize(
        CameraPosition.xyz - input.WorldPosition);

    float3 right = normalize(
        cross(float3(0.0f, 1.0f, 0.0f), viewDirection));

    float3 up = normalize(
        cross(viewDirection, right));

    float3 keyDirection = normalize(
        viewDirection * 0.8f -
        right * 0.45f +
        up * 0.7f);

    float3 fillDirection = normalize(
        viewDirection * 0.5f +
        right * 0.8f +
        up * 0.15f);

    float key =
        saturate(dot(normal, keyDirection));

    float fill =
        saturate(dot(normal, fillDirection));

    float lighting =
        0.48f +
        key * 0.65f +
        fill * 0.22f;

    float3 halfway = normalize(
        keyDirection + viewDirection);

    float specular =
        pow(saturate(dot(normal, halfway)), 32.0f) *
        saturate(Parameters.w) *
        key * 0.18f;

    float exposure = clamp(
    CameraPosition.w,
    0.25f,
    2.0f);

    color.rgb = saturate(
        (color.rgb * lighting + specular) * exposure);

    return color;
}
