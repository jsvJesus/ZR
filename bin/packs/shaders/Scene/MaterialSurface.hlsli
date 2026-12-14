#ifndef MATERIAL_SURFACE_INCLUDED
#define MATERIAL_SURFACE_INCLUDED

// X-Ray legacy packing, verified against OpenXRay shaders/gl/sload.h and
// Anomaly xrRender/ETextureParams.cpp. All packed maps use linear UNORM views.
struct MaterialFrame
{
    float3 N;
    float3 T;
    float3 B;
};

MaterialFrame MakeMaterialFrame(float3 normal, float4 tangent)
{
    MaterialFrame frame;
    frame.N = normalize(normal);
    float3 t = tangent.xyz - frame.N * dot(frame.N, tangent.xyz);
    if (dot(t, t) < 0.000001f)
        t = cross(abs(frame.N.y) < 0.99f ? float3(0, 1, 0) : float3(1, 0, 0), frame.N);
    frame.T = normalize(t);
    frame.B = cross(frame.N, frame.T) * (tangent.w < 0 ? -1 : 1);
    return frame;
}

// Character vertices are already skinned on the CPU. Reconstruct the UV frame
// from the deformed surface, including mirrored UVs, without changing skin data.
MaterialFrame DerivativeMaterialFrame(float3 normal, float3 position, float2 uv)
{
    float3 dx = ddx(position), dy = ddy(position);
    float2 ux = ddx(uv), uy = ddy(uv);
    float det = ux.x * uy.y - ux.y * uy.x;
    float3 t = dx * uy.y - dy * ux.y;
    float3 b = dy * ux.x - dx * uy.x;
    float sign = det < 0 ? -1 : 1;
    t *= sign;
    b *= sign;
    return MakeMaterialFrame(normal, float4(t, dot(cross(normal, t), b) < 0 ? -1 : 1));
}

struct MaterialSurface
{
    float4 Color;
    float3 Normal;
    float Gloss;
    float SpecularPower;
};

MaterialSurface SampleMaterialSurface(Texture2D diffuse, Texture2D normalMap, Texture2D correctionMap,
    SamplerState samplerState, float2 uv, MaterialFrame frame, float3 toEye,
    bool normalReady, float legacySpecular, float4 xray)
{
    float2 gx = ddx(uv), gy = ddy(uv);
    float3 view = toEye * rsqrt(max(dot(toEye, toEye), 0.000001f));
    if (xray.x > 0.5f && xray.y > 0.5f && xray.z > 0)
    {
        // Height lives in bump# ALPHA, never in bump RGB or diffuse alpha.
        float height = correctionMap.SampleGrad(samplerState, uv, gx, gy).a;
        float2 eye = float2(dot(view, frame.T), dot(view, frame.B));
        uv += (height - 0.5f) * xray.z * eye;
    }

    MaterialSurface surface;
    surface.Color = diffuse.SampleGrad(samplerState, uv, gx, gy);
    surface.Normal = frame.N;
    surface.Gloss = saturate(legacySpecular);
    surface.SpecularPower = 32.0f;
    if (normalReady)
    {
        float4 bump = normalMap.SampleGrad(samplerState, uv, gx, gy);
        float3 mapNormal;
        if (xray.x > 0.5f)
        {
            // Nu.wzy + (NuE.xyz - 1). With no error map, E=0.5 is
            // neutral: the first map alone encodes normal*0.5+0.5.
            float3 error = xray.y > 0.5f ? correctionMap.SampleGrad(samplerState, uv, gx, gy).xyz : float3(0.5f, 0.5f, 0.5f);
            mapNormal = bump.wzy + error - 1.0f;
            mapNormal.z *= 0.5f; // X-Ray legacy sload normal contrast.
            surface.Gloss = bump.r * bump.r;
            // X-Ray uses a material lookup. Approximate its Blinn/Phong lobe
            // with our existing lighting, retaining the THM material coordinate.
            surface.SpecularPower = lerp(16.0f, 96.0f, saturate(xray.w / 3.0f));
        }
        else mapNormal = bump.xyz * 2.0f - 1.0f;
        float3 mapped = frame.T * mapNormal.x + frame.B * mapNormal.y + frame.N * mapNormal.z;
        if (dot(mapped, mapped) > 0.000001f) surface.Normal = normalize(mapped);
    }
    return surface;
}

#endif
