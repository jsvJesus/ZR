Texture2D InventoryTexture : register(t0);
SamplerState InventorySampler : register(s0);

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
    return InventoryTexture.Sample(
        InventorySampler,
        input.TexCoord);
}

float4 PSPreview(VertexOutput input) : SV_TARGET
{
    float4 character = InventoryTexture.Sample(
        InventorySampler,
        input.TexCoord);

    float2 uv = input.TexCoord;
    float2 position = (uv - float2(0.5f, 0.45f)) * float2(2.0f, 1.6f);
    float vignette = saturate(1.0f - dot(position, position));
    float3 background = lerp(
        float3(0.035f, 0.035f, 0.035f),
        float3(0.145f, 0.148f, 0.152f),
        vignette);

    float2 ground = (uv - float2(0.5f, 0.94f)) * float2(3.3f, 18.0f);
    background += 0.045f * saturate(1.0f - dot(ground, ground));
    float2 shadow = (uv - float2(0.5f, 0.94f)) * float2(5.0f, 40.0f);
    background *= 1.0f - 0.85f * saturate(1.0f - dot(shadow, shadow));

    float3 color =
        character.rgb +
        background * (1.0f - character.a);

    return float4(
        saturate(color),
        1.0f);
}
