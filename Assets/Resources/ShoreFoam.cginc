#ifndef SEENONE_SHORE_FOAM
#define SEENONE_SHORE_FOAM
UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);

// Perspective camera: eye Z is not ray length. Convert the depth gap
// to metres below the water plane, including at the screen edges.
float WaterColumn(float4 screen, float cameraHeight)
{
    float raw = SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(screen));
    float sceneZ = LinearEyeDepth(raw);
    float eyeZ = max(screen.w, 0.0001);
    float column = max(sceneZ - eyeZ, 0.0) * abs(cameraHeight) / eyeZ;
    // Neither sky nor an invalid near-plane sample is a shallow beach.
    return (sceneZ >= _ProjectionParams.z * 0.995 || sceneZ < eyeZ - 0.01) ? 100.0 : column;
}

float ShoreHash(float2 p)
{
    float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

float ShoreNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(ShoreHash(i), ShoreHash(i + float2(1,0)), f.x),
                lerp(ShoreHash(i + float2(0,1)), ShoreHash(i + 1.0), f.x), f.y);
}

float ShoreAlpha(float2 worldXZ, float depth, float cameraHeight, float distanceToWater)
{
    UNITY_BRANCH
    if (depth >= 0.82 || cameraHeight <= 0.0 || distanceToWater >= 72.0)
        return 0.0;

    float t = _Time.y;
    float2 p = mul(float2x2(0.8, -0.6, 0.6, 0.8), worldXZ) * 1.35;
    float broad = ShoreNoise(p + t * float2(0.16, -0.09));
    float2 q = mul(float2x2(1.53, 1.47, -1.47, 1.53), p) + broad * 0.85;
    float mid = ShoreNoise(q + t * float2(-0.22, 0.31));
    float fine = ShoreNoise(q.yx * 2.13 + t * float2(0.45, 0.23));
    float detail = lerp(fine, 0.5, smoothstep(12.0, 34.0, distanceToWater));
    float foam = dot(float3(broad, mid, detail), float3(0.46, 0.34, 0.20));
    float shore = 1.0 - smoothstep(0.04, 0.82, depth);
    float coverage = smoothstep(0.36, 0.66, foam + 0.18 * shore - depth * 0.32);
    return coverage * shore * (1.0 - smoothstep(34.0, 72.0, distanceToWater))
        * smoothstep(0.0, 0.08, cameraHeight);
}
#endif
