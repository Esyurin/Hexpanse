// 지형 셰이더가 함께 쓰는 노이즈와 조명.
#ifndef HEXPANSE_TERRAIN_COMMON_INCLUDED
#define HEXPANSE_TERRAIN_COMMON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

float Hash(float2 cell)
{
    float3 p = frac(float3(cell.xyx) * 0.1031);
    p += dot(p, p.yzx + 33.33);
    return frac((p.x + p.y) * p.z);
}

float Noise(float2 p)
{
    float2 cell = floor(p);
    float2 t = p - cell;
    t = t * t * (3.0 - 2.0 * t);
    return lerp(
        lerp(Hash(cell), Hash(cell + float2(1, 0)), t.x),
        lerp(Hash(cell + float2(0, 1)), Hash(cell + float2(1, 1)), t.x), t.y);
}

half3 GetTerrainLighting(float3 positionWS, half3 normalWS)
{
    Light light = GetMainLight(TransformWorldToShadowCoord(positionWS));
    return light.color * saturate(dot(light.direction, normalWS)) * light.shadowAttenuation + SampleSH(normalWS);
}

#endif
