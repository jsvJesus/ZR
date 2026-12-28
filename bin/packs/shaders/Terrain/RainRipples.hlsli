// World-space rings stay fixed on the surface as the camera moves.
float2 RainRippleSlope(float3 worldPosition, float exposure)
{
    float rain = saturate(EnvironmentAmbient.w);
    float distance = length(worldPosition - EnvironmentCamera.xyz);
    if (rain < 0.01f || distance > 36.0f || exposure < 0.01f)
    {
        return 0.0f;
    }

    float2 grid = worldPosition.xz * 2.0f;
    float2 cell = floor(grid);
    float2 slope = 0.0f;
    [unroll]
    for (int y = -1; y <= 1; ++y)
    {
        [unroll]
        for (int x = -1; x <= 1; ++x)
        {
            float2 id = cell + float2(x, y);
            float3 hash = frac(float3(id.xyx) * float3(0.1031f, 0.1030f, 0.0973f));
            hash += dot(hash, hash.yxz + 33.33f);
            float3 random = frac((hash.xxy + hash.yzz) * hash.zyx);
            float2 delta = grid - id - random.xy;
            float radius = length(delta);
            float age = frac(EnvironmentCamera.w * (0.8f + random.x * 0.55f) + random.z);
            float ring = radius - age * (0.48f + random.y * 0.38f);
            float envelope = (1.0f - smoothstep(0.0f, 0.14f, abs(ring))) *
                smoothstep(0.02f, 0.09f, age) * (1.0f - age);
            slope += delta / max(radius, 0.001f) * (sin(ring * 38.0f) * envelope);
        }
    }

    return slope * (0.065f * rain * exposure * (1.0f - smoothstep(18.0f, 36.0f, distance)));
}
