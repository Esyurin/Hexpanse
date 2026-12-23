// 타일 윗면에 덮는 강. 물길이 이어진 방향(UV0.x의 비트)에서 물가까지의 거리를 구해 둑, 물, 거품을 칠한다.
// 물결과 물가의 굴곡은 월드 좌표로 정하므로 이웃 타일과 이어진다. 텍스처를 쓰지 않는다.
Shader "Hexpanse/River"
{
    Properties
    {
        [Header(Shape)]
        _HalfWidth ("Water Half Width", Range(0.05, 0.4)) = 0.21
        _LakeRadius ("Lake Radius", Range(0.1, 0.6)) = 0.4
        _BankWidth ("Bank Width", Range(0, 0.2)) = 0.07
        _BankDepth ("Bank Depth", Range(0, 0.2)) = 0.06
        _Wobble ("Shore Wobble", Range(0, 0.1)) = 0.035

        [Header(Color)]
        _ShallowColor ("Shallow", Color) = (0.42, 0.82, 0.86, 1)
        _DeepColor ("Deep", Color) = (0.13, 0.5, 0.72, 1)
        _FoamColor ("Foam", Color) = (0.95, 1, 1, 1)
        _BankColor ("Bank", Color) = (0.86, 0.77, 0.55, 1)
        _WallColor ("Bank Wall", Color) = (0.5, 0.4, 0.28, 1)

        [Header(Flow)]
        _FlowSpeed ("Flow Speed", Range(0, 2)) = 0.35
        _FoamWidth ("Foam Width", Range(0, 0.1)) = 0.025
    }

    SubShader
    {
        // 불투명 단계에서 타일 바로 뒤에 섞어 그려야 아이콘 스프라이트보다 먼저 그려진다.
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+50" "IgnoreProjector" = "True" }

        Pass
        {
            Name "River"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            // 타일 중심에서 변의 중점까지의 거리. 타일 크기 1 기준이다.
            #define EDGE_DISTANCE 0.8660254

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _FoamColor;
                half4 _BankColor;
                half4 _WallColor;
                float _HalfWidth;
                float _LakeRadius;
                float _BankWidth;
                float _BankDepth;
                float _Wobble;
                float _FlowSpeed;
                float _FoamWidth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 uv : TEXCOORD0; // x: 이어진 방향의 비트, yz: 타일 크기 1 기준의 위치
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 uv : TEXCOORD1;
            };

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

            float2 GetDirection(int index)
            {
                float angle = index * (PI / 3.0);
                return float2(cos(angle), sin(angle));
            }

            float SmoothMin(float a, float b, float k)
            {
                float h = saturate(0.5 + 0.5 * (b - a) / k);
                return lerp(b, a, h) - k * h * (1.0 - h);
            }

            float GetSegmentDistance(float2 p, float2 direction)
            {
                return length(p - direction * clamp(dot(p, direction), 0.0, EDGE_DISTANCE));
            }

            // 물가까지의 거리. 물 안쪽이 음수다. 물길이 만나는 곳은 둥글게 잇는다.
            float GetShore(float2 p, int mask)
            {
                if (mask == 0)
                {
                    return length(p) - _LakeRadius;
                }

                float shore = 10.0;
                for (int i = 0; i < 6; i++)
                {
                    if ((mask >> i) & 1)
                    {
                        shore = SmoothMin(shore, GetSegmentDistance(p, GetDirection(i)), 0.12);
                    }
                }

                return shore - _HalfWidth;
            }

            // 흐름을 따라 길게 늘인 물결. 마주 보는 두 방향은 같은 쪽으로 흘러 타일이 바뀌어도 이어진다.
            float GetStreaks(float2 p, float2 world, int mask)
            {
                float time = _Time.y * _FlowSpeed;
                float sum = 0.0;
                float weightSum = 0.0001;
                for (int axis = 0; axis < 3; axis++)
                {
                    float2 direction = GetDirection(axis);
                    float distance = 10.0;
                    if ((mask >> axis) & 1)
                    {
                        distance = GetSegmentDistance(p, direction);
                    }

                    if ((mask >> (axis + 3)) & 1)
                    {
                        distance = min(distance, GetSegmentDistance(p, -direction));
                    }

                    float weight = exp(-distance * 12.0);
                    float2 flow = float2(dot(world, direction), dot(world, float2(-direction.y, direction.x)));
                    // 위에서 아래로 흐르게 하고, 가로 물길은 오른쪽으로 흐른다.
                    float sign = axis == 0 ? -1.0 : 1.0;
                    sum += weight * Noise(float2(flow.x * 2.0 + sign * time * 2.0, flow.y * 17.0));
                    weightSum += weight;
                }

                float still = (Noise(world * 5.0 + time) + Noise(world * 5.0 - time * 0.7 + 17.0)) * 0.5;
                return mask == 0 ? still : sum / weightSum;
            }

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                int mask = (int)round(input.uv.x);
                float2 p = input.uv.yz;
                float2 world = input.positionWS.xz;

                float wobble = (Noise(world * 3.5) + Noise(world * 8.0) * 0.5 - 0.75) * 2.0 * _Wobble;
                float shore = GetShore(p, mask) + wobble;
                float pixel = max(fwidth(shore), 0.0005);

                // 카메라가 앞쪽에서 비스듬히 보므로 뒤쪽 둑의 벽만 보인다.
                float water = GetShore(p + float2(0.0, _BankDepth), mask) + wobble;
                water = max(water, shore);

                float streaks = GetStreaks(p, world, mask);
                float depth = saturate(-water / _HalfWidth);
                half3 color = lerp(_ShallowColor.rgb, _DeepColor.rgb, smoothstep(0.1, 0.8, depth));
                color = lerp(color, lerp(_ShallowColor.rgb, _FoamColor.rgb, 0.45), smoothstep(0.7, 0.76, streaks) * 0.75);

                // 물가를 따라 넓어졌다 좁아지는 거품.
                float foam = _FoamWidth * (0.7 + 0.6 * sin(_Time.y * 1.6 + Noise(world * 4.0) * 12.0));
                color = lerp(color, _FoamColor.rgb, 1.0 - smoothstep(foam, foam + pixel * 1.5, -water));

                color = lerp(color, _WallColor.rgb, smoothstep(-pixel, pixel, water));
                color = lerp(color, _BankColor.rgb, smoothstep(-pixel, pixel, shore));

                Light light = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half3 lighting = light.color * saturate(light.direction.y) * light.shadowAttenuation + SampleSH(half3(0, 1, 0));
                float alpha = 1.0 - smoothstep(_BankWidth - pixel, _BankWidth + pixel, shore);
                return half4(color * lighting, alpha);
            }
            ENDHLSL
        }
    }
}
