Texture2D ReticleTexture : register(t0);
SamplerState ReticleSampler : register(s0);

cbuffer ScopeConstants : register(b0)
{
    float4 Screen;
    float4 Settings;
    float4 ReticleColor;
};

struct VertexOutput
{
    float4 Position : SV_POSITION;
    float2 TexCoord : TEXCOORD0;
};

VertexOutput VSMain(uint vertexId : SV_VertexID)
{
    VertexOutput output;

    float2 uv = float2(
        (vertexId << 1) & 2,
        vertexId & 2);

    output.Position = float4(
        uv.x * 2.0f - 1.0f,
        1.0f - uv.y * 2.0f,
        0.0f,
        1.0f);

    output.TexCoord = uv;

    return output;
}

float4 PSMain(VertexOutput input) : SV_TARGET
{
    float2 center = Screen.xy * 0.5f;

    float2 offset =
        input.Position.xy - center;

    float distanceFromCenter =
        length(offset);

    float lensRadius = Settings.x;
    float reticleSize = Settings.y;
    float opacity = saturate(Settings.z);
    float blackEdge = Settings.w;

    float lensMask =
        1.0f - smoothstep(
            lensRadius - 2.0f,
            lensRadius + 2.0f,
            distanceFromCenter);

    float edgeAlpha =
        (1.0f - lensMask) *
        blackEdge *
        opacity;

    float2 reticleUv =
        offset / max(reticleSize, 1.0f) +
        float2(0.5f, 0.5f);

    float insideTexture =
        step(0.0f, reticleUv.x) *
        step(reticleUv.x, 1.0f) *
        step(0.0f, reticleUv.y) *
        step(reticleUv.y, 1.0f);

    float4 reticle =
        ReticleTexture.Sample(
            ReticleSampler,
            saturate(reticleUv));

    float reticleAlpha =
        reticle.a *
        insideTexture *
        ReticleColor.a *
        opacity;

    reticleAlpha *=
        lerp(1.0f, lensMask, blackEdge);

    float alpha =
        edgeAlpha +
        reticleAlpha * (1.0f - edgeAlpha);

    float3 color =
        saturate(ReticleColor.rgb) *
        reticleAlpha *
        (1.0f - edgeAlpha);

    return float4(
        color,
        saturate(alpha));
}
