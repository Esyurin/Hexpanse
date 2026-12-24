// 육각 타일. 윗면은 풀밭, 옆면은 흙층이고, 타일의 상태는 테두리와 옅은 색으로 보여 준다.
// 무늬는 월드 좌표로 정하므로 타일마다 다르고 이웃과 이어진다. 텍스처를 쓰지 않는다.
Shader "Hexpanse/Tile"
{
    Properties
    {
        [Header(State)]
        _StateColor ("State Color", Color) = (0.2, 0.5, 0.95, 1)
        _StateTint ("Tint", Range(0, 1)) = 0
        _StateRim ("Rim", Range(0, 1)) = 0
        _StateRimWidth ("Rim Width", Range(0, 0.2)) = 0.06
        _StateGlow ("Glow", Range(0, 1)) = 0

        [Header(Grass)]
        _GrassColor ("Grass", Color) = (0.42, 0.6, 0.27, 1)
        _GrassDarkColor ("Grass Dark", Color) = (0.32, 0.5, 0.24, 1)

        [Header(Side)]
        _DirtColor ("Dirt", Color) = (0.5, 0.37, 0.25, 1)
        _DirtDarkColor ("Dirt Dark", Color) = (0.36, 0.26, 0.19, 1)
    }

    HLSLINCLUDE
    #include "TerrainCommon.hlsl"

    CBUFFER_START(UnityPerMaterial)
        half4 _StateColor;
        half4 _GrassColor;
        half4 _GrassDarkColor;
        half4 _DirtColor;
        half4 _DirtDarkColor;
        float _StateTint;
        float _StateRim;
        float _StateRimWidth;
        float _StateGlow;
    CBUFFER_END
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Name "Tile"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0; // x: 윗면의 변까지 거리, y: 옆면의 위에서부터 깊이 (0~1)
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            half3 GetGrass(float2 world)
            {
                float patches = Noise(world * 1.1) * 0.6 + Noise(world * 3.1 + 40.0) * 0.4;
                return lerp(_GrassDarkColor.rgb, _GrassColor.rgb, smoothstep(0.32, 0.62, patches));
            }

            half3 GetDirt(float2 along, float depth)
            {
                float wave = Noise(along * 5.0) * 0.16;
                half3 color = lerp(_DirtColor.rgb, _DirtDarkColor.rgb, smoothstep(0.52, 0.56, depth + wave));
                return color * lerp(1.0, 0.8, depth);
            }

            half3 ApplyState(half3 color, float edgeDistance)
            {
                float pixel = max(fwidth(edgeDistance), 0.0005);
                float rim = (1.0 - smoothstep(_StateRimWidth, _StateRimWidth + pixel, edgeDistance)) * _StateRim;
                float glow = exp(-edgeDistance * 11.0) * _StateGlow;
                // 무늬의 밝기 차이를 남기면서 색을 옮긴다.
                half3 state = _StateColor.rgb * (0.75 + 0.5 * dot(color, half3(0.3, 0.59, 0.11)) / 0.5);
                color = lerp(color, state, saturate(max(_StateTint, glow)));
                return lerp(color, _StateColor.rgb, rim);
            }

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 world = input.positionWS.xz;
                half3 normal = normalize(input.normalWS);
                half3 top = ApplyState(GetGrass(world), input.uv.x);

                // 풀이 옆면 위쪽을 들쭉날쭉하게 덮는다.
                float depth = input.uv.y;
                float lip = 0.14 + 0.2 * Noise(world * 9.0);
                half3 side = GetDirt(world, depth);
                side = lerp(top * 0.82, side, smoothstep(lip, lip + 0.05, depth));

                half3 color = normal.y > 0.3 ? top : side;
                return half4(color * GetTerrainLighting(input.positionWS, normal), 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #include "TerrainShadowCaster.hlsl"
            ENDHLSL
        }
    }
}
