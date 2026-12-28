// Screen-space ray march in the current jittered projection. The scene depth
// and the HDR source are read-only here, so reflections cannot feed back.
bool ReflectionDepth(float3 worldPosition, out float2 uv, out float separation)
{
    uv = 0.0f;
    separation = 0.0f;
    float4 clip = mul(float4(worldPosition, 1.0f), CurrentViewProjection);
    if (clip.w <= 0.001f || clip.z <= 0.0f || clip.z >= clip.w)
    {
        return false;
    }

    float2 ndc = clip.xy / clip.w;
    uv = ndc * float2(0.5f, -0.5f) + 0.5f;
    if (any(uv <= 0.0f) || any(uv >= 1.0f))
    {
        return false;
    }

    float depth = ContactDepth.Load(int3(int2(uv * Parameters.xy), 0));
    if (depth >= 0.999999f)
    {
        separation = -1.0f;
        return true;
    }

    float inverseDepth = mul(float4(ndc, depth, 1.0f), InverseViewProjection).w;
    separation = clip.w - rcp(max(inverseDepth, 0.000001f));
    return true;
}

float3 ApplyReflection(float3 hdr, float3 world, int2 pixel)
{
    float4 data = ReflectionTexture.Load(int3(pixel, 0));
    if (data.w < 0.015f)
    {
        return hdr;
    }

    // The water plane is transparent. Its height, rather than the depth of
    // the ground behind it, defines the origin of the reflected ray.
    float3 surface = data.xyz / data.w;
    float3 view = normalize(world - Camera.xyz);
    if (view.y >= -0.001f)
    {
        return hdr;
    }

    float distance = (surface.z - Camera.y) / view.y;
    if (distance <= 0.0f || distance > 100.0f)
    {
        return hdr;
    }

    float2 normalXZ = surface.xy;
    float3 normal = normalize(float3(normalXZ.x,
        sqrt(saturate(1.0f - dot(normalXZ, normalXZ))), normalXZ.y));
    float3 ray = reflect(view, normal);
    if (ray.y <= 0.001f)
    {
        return hdr;
    }

    float3 origin = Camera.xyz + view * distance + normal * 0.035f;
    int steps = AoSettings.z > 1.5f ? 24 : 12;
    float previous = 0.0f;
    [loop]
    for (int index = 1; index <= steps; ++index)
    {
        float fraction = (float)index / steps;
        float travel = 0.08f + 45.0f * fraction * fraction;
        float2 hitUv;
        float separation;
        if (!ReflectionDepth(origin + ray * travel, hitUv, separation))
        {
            break;
        }
        if (separation < 0.0f)
        {
            previous = travel;
            continue;
        }

        // Refine the crossing and reject background silhouettes with no
        // corresponding surface close to the reflected ray.
        [unroll]
        for (int refine = 0; refine < 4; ++refine)
        {
            float middle = (previous + travel) * 0.5f;
            float2 probeUv;
            float probeDepth;
            if (ReflectionDepth(origin + ray * middle, probeUv, probeDepth) && probeDepth >= 0.0f)
            {
                hitUv = probeUv;
                separation = probeDepth;
                travel = middle;
            }
            else
            {
                previous = middle;
            }
        }

        float thickness = 0.12f + travel * 0.012f;
        float confidence = 1.0f - smoothstep(thickness * 0.5f, thickness, separation);
        float2 edge = min(hitUv, 1.0f - hitUv);
        confidence *= smoothstep(0.0f, 0.06f, min(edge.x, edge.y));
        confidence *= 1.0f - smoothstep(32.0f, 45.0f, travel);
        confidence *= 1.0f - smoothstep(65.0f, 100.0f, distance);
        float3 reflected = HdrTexture.SampleLevel(PostLinearSampler, hitUv, 0).rgb;
        return lerp(hdr, reflected, saturate(data.w * confidence));
    }
    return hdr;
}
