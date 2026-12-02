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

    float2 position =
        input.TexCoord - float2(0.5f, 0.5f);

    float vignette = saturate(
        1.0f - length(
            position * float2(1.5f, 1.2f)));

    float3 background = lerp(
        float3(0.045f, 0.050f, 0.040f),
        float3(0.115f, 0.125f, 0.095f),
        vignette);

    float3 color =
        character.rgb +
        background * (1.0f - character.a);

    return float4(
        saturate(color),
        1.0f);
}
