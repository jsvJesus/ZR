Texture2D HudTexture : register(t0);
SamplerState HudSampler : register(s0);

static const float2 AtlasSize = float2(
    450.0f,
    288.0f);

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

float4 SampleRegion(
    float2 texCoord,
    float2 origin,
    float2 size)
{
    float2 pixelPosition =
        origin + texCoord * size;

    pixelPosition = clamp(
        pixelPosition,
        origin + 0.5f,
        origin + size - 0.5f);

    return HudTexture.Sample(
        HudSampler,
        pixelPosition / AtlasSize);
}

float4 PSMain(VertexOutput input) : SV_TARGET
{
    return SampleRegion(
        input.TexCoord,
        float2(0.0f, 0.0f),
        float2(400.0f, 64.0f));
}

float4 PSEffects(VertexOutput input) : SV_TARGET
{
    return SampleRegion(
        input.TexCoord,
        float2(0.0f, 64.0f),
        float2(192.0f, 64.0f));
}

float4 PSCompass(VertexOutput input) : SV_TARGET
{
    return SampleRegion(
        input.TexCoord,
        float2(0.0f, 128.0f),
        float2(450.0f, 96.0f));
}

float4 PSInteraction(VertexOutput input) : SV_TARGET
{
    return SampleRegion(
        input.TexCoord,
        float2(0.0f, 224.0f),
        float2(450.0f, 64.0f));
}
