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
        _Meander ("Meander", Range(0, 0.2)) = 0.15
        _InnerMeander ("Inner Meander", Range(0, 0.4)) = 0.12

        [Header(Color)]
        _ShallowColor ("Shallow", Color) = (0.42, 0.82, 0.86, 1)
        _DeepColor ("Deep", Color) = (0.13, 0.5, 0.72, 1)
        _FoamColor ("Foam", Color) = (0.95, 1, 1, 1)
        _BankColor ("Bank", Color) = (0.86, 0.77, 0.55, 1)
        _WallColor ("Bank Wall", Color) = (0.5, 0.4, 0.28, 1)

        [Header(Flow)]
        _FlowSpeed ("Flow Speed", Range(0, 2)) = 0.35
        _FoamWidth ("Foam Width", Range(0, 0.1)) = 0.025

        // 타일의 상태 테두리. RiverMaterials가 밑의 타일 머티리얼에서 옮긴다.
        [HideInInspector] _StateColor ("State Color", Color) = (1, 1, 1, 1)
        [HideInInspector] _StateRim ("Rim", Float) = 0
        [HideInInspector] _StateRimWidth ("Rim Width", Float) = 0.06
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

            #include "TerrainCommon.hlsl"

            // 타일 중심에서 변의 중점까지의 거리. 타일 크기 1 기준이다.
            #define EDGE_DISTANCE 0.8660254
            // 이웃한 두 타일의 중심 사이 거리.
            #define TILE_SPACING (EDGE_DISTANCE * 2.0)

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _FoamColor;
                half4 _BankColor;
                half4 _WallColor;
                half4 _StateColor;
                float _HalfWidth;
                float _LakeRadius;
                float _BankWidth;
                float _BankDepth;
                float _Wobble;
                float _Meander;
                float _InnerMeander;
                float _FlowSpeed;
                float _FoamWidth;
                float _StateRim;
                float _StateRimWidth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 uv : TEXCOORD0; // x: 이어진 방향의 비트, yz: 타일 크기 1 기준의 위치, w: 윗면의 변까지 거리
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 uv : TEXCOORD1;
            };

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

            // 물길을 구불구불하게 만들려고 위치를 옮기는 양. 월드 좌표로 정하므로 이웃 타일과 이어진다.
            // 변에서는 타일 밖으로 나가지 않을 만큼만, 타일 안쪽에서는 더 크게 휜다. edge는 변까지의 거리다.
            float2 GetMeander(float2 world, float edge)
            {
                float2 bend = float2(sin(world.y * 3.1 + sin(world.x * 1.3) * 1.2), sin(world.x * 2.7 + sin(world.y * 1.1 + 2.0) * 1.2));
                return bend * (_Meander + _InnerMeander * smoothstep(0.0, 0.6, edge));
            }

            // 이웃 타일의 중심까지 이어진 선까지의 거리. 물길이 휘면 옆 타일에 속한 부분도 이 타일에 그려진다.
            float GetSegmentDistance(float2 p, float2 direction)
            {
                return length(p - direction * clamp(dot(p, direction), 0.0, TILE_SPACING));
            }

            bool HasPath(int mask, int index)
            {
                return ((mask >> (index % 6)) & 1) != 0;
            }

            // 서로 이웃한 강 타일 셋의 중심을 이은 삼각형까지의 거리. 안쪽이 음수다. 강이 뭉친 곳은 이 삼각형을 채워 호수로 만든다.
            // 나머지 한 변은 언제나 타일 밖이라 중심에서 뻗는 두 변만 본다. 세 타일이 같은 삼각형을 구하므로 경계에서 이어진다.
            float GetLakeDistance(float2 p, int mask)
            {
                float lake = 10.0;
                for (int i = 0; i < 6; i++)
                {
                    if (HasPath(mask, i) && HasPath(mask, i + 1))
                    {
                        float2 from = GetDirection(i);
                        float2 to = GetDirection(i + 1);
                        float inside = min(dot(p, float2(-from.y, from.x)), dot(p, float2(to.y, -to.x)));
                        float outside = min(length(p - from * max(dot(p, from), 0.0)), length(p - to * max(dot(p, to), 0.0)));
                        lake = min(lake, inside > 0.0 ? -inside : outside);
                    }
                }

                return lake;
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

                return min(shore, GetLakeDistance(p, mask)) - _HalfWidth;
            }

            // 호수에 닿지 않은 물길인지. 그런 물길에만 흐르는 물결을 그린다.
            bool IsStream(int mask, int index)
            {
                return HasPath(mask, index) && !HasPath(mask, index + 1) && !HasPath(mask, index + 5);
            }

            // 흐름을 따라 길게 늘인 물결. 마주 보는 두 방향은 같은 쪽으로 흘러 타일이 바뀌어도 이어진다. 호수에는 잔잔한 물결을 섞는다.
            float GetStreaks(float2 p, float2 world, int mask)
            {
                float time = _Time.y * _FlowSpeed;
                float still = (Noise(world * 5.0 + time) + Noise(world * 5.0 - time * 0.7 + 17.0)) * 0.5;
                float lakeWeight = 2.0 * exp(-max(GetLakeDistance(p, mask), 0.0) * 12.0);
                float sum = lakeWeight * (still - 0.06); // 물결을 드문드문 남긴다.
                float weightSum = lakeWeight + 0.0001;
                for (int axis = 0; axis < 3; axis++)
                {
                    float2 direction = GetDirection(axis);
                    float distance = 10.0;
                    if (IsStream(mask, axis))
                    {
                        distance = GetSegmentDistance(p, direction);
                    }

                    if (IsStream(mask, axis + 3))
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
                float2 world = input.positionWS.xz;
                float2 meander = GetMeander(world, input.uv.w);
                float2 p = input.uv.yz + meander;

                float wobble = (Noise(world * 3.5) + Noise(world * 8.0) * 0.5 - 0.75) * 2.0 * _Wobble;
                float shore = GetShore(p, mask) + wobble;
                float pixel = max(fwidth(shore), 0.0005);

                // 카메라가 앞쪽에서 비스듬히 보므로 뒤쪽 둑의 벽만 보인다.
                float water = GetShore(p + float2(0.0, _BankDepth), mask) + wobble;
                water = max(water, shore);

                float streaks = GetStreaks(p, world + meander, mask);
                float depth = saturate(-water / _HalfWidth);
                half3 color = lerp(_ShallowColor.rgb, _DeepColor.rgb, smoothstep(0.1, 0.8, depth));
                color = lerp(color, lerp(_ShallowColor.rgb, _FoamColor.rgb, 0.45), smoothstep(0.7, 0.76, streaks) * 0.75);

                // 물가를 따라 넓어졌다 좁아지는 거품.
                float foam = _FoamWidth * (0.7 + 0.6 * sin(_Time.y * 1.6 + Noise(world * 4.0) * 12.0));
                color = lerp(color, _FoamColor.rgb, 1.0 - smoothstep(foam, foam + pixel * 1.5, -water));

                color = lerp(color, _WallColor.rgb, smoothstep(-pixel, pixel, water));
                color = lerp(color, _BankColor.rgb, smoothstep(-pixel, pixel, shore));

                // 옅은 상태 색은 물색과 섞이면 탁해지므로 테두리만 그린다.
                float edgePixel = max(fwidth(input.uv.w), 0.0005);
                float rim = 1.0 - smoothstep(_StateRimWidth, _StateRimWidth + edgePixel, input.uv.w);
                color = lerp(color, _StateColor.rgb, rim * _StateRim);

                float alpha = 1.0 - smoothstep(_BankWidth - pixel, _BankWidth + pixel, shore);
                return half4(color * GetTerrainLighting(input.positionWS, half3(0, 1, 0)), alpha);
            }
            ENDHLSL
        }
    }
}
