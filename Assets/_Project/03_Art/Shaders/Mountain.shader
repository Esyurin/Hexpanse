// 산. 면마다 정한 종류(UV0.x: 0 바위, 1 눈, 2 풀)와 밝기(UV0.y)로 칠한다. 텍스처를 쓰지 않는다.
Shader "Hexpanse/Mountain"
{
    Properties
    {
        _RockColor ("Rock", Color) = (0.5, 0.47, 0.46, 1)
        _RockLowColor ("Rock Low", Color) = (0.34, 0.31, 0.31, 1)
        _SnowColor ("Snow", Color) = (0.93, 0.96, 1, 1)
        _GrassColor ("Grass", Color) = (0.36, 0.55, 0.25, 1)
        _LowHeight ("Low Height", Float) = 0.3
        _HighHeight ("High Height", Float) = 0.7
    }

    HLSLINCLUDE
    #include "TerrainCommon.hlsl"

    CBUFFER_START(UnityPerMaterial)
        half4 _RockColor;
        half4 _RockLowColor;
        half4 _SnowColor;
        half4 _GrassColor;
        float _LowHeight;
        float _HighHeight;
    CBUFFER_END
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Name "Mountain"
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
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half3 color : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);

                // 기슭으로 갈수록 어두워져 땅에 묻힌 느낌을 준다.
                half3 rock = lerp(_RockLowColor.rgb, _RockColor.rgb, saturate((input.positionOS.y - _LowHeight) / (_HighHeight - _LowHeight)));
                half3 color = input.uv.x < 0.5 ? rock : input.uv.x < 1.5 ? _SnowColor.rgb : _GrassColor.rgb;
                output.color = color * input.uv.y;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(input.color * GetTerrainLighting(input.positionWS, normalize(input.normalWS)), 1.0);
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
