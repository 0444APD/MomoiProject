// 붓으로 칠한 듯한 3D 지형.
//   붓 자국 그림(_StrokeMap) — 거친 붓 자국을 무작위 색으로 겹쳐 그린, 이어 붙는 그림. 색 자체를 칠하지 않고 '자국마다 다른 무작위 값'으로 쓴다:
//     바탕 색(_BaseColor × 꼭짓점 색)의 색상 · 채도 · 밝기를 자국마다 조금씩 흔들어 손으로 칠한 얼룩을 만든다(작은 자국 + 큰 얼룩 두 겹).
//     자국 몇 개는 덧칠 색(_AccentColor)으로 통째로 바꾼다(바닥의 잎 · 풀의 밝은 점 같은 포인트).
//   타일 톤 — 꼭짓점 색의 알파가 1보다 작은 만큼(1 − 알파) 그 칸의 채도를 올리고 밝기를 조금 내린다(색을 '아래'가 아니라 '오른쪽 아래'로 당긴다 — 칙칙해지지 않는다).
//   빛 — 밝은 곳과 그늘 두 단계. 경계는 붓 자국을 따라 흔들려서 칠한 것처럼 보이고, 그늘에는 검정 대신 색(_ShadeColor)이 든다.
//   면 — _Facet이면 삼각형마다 한 방향으로 각지게 빛을 받는다(로우폴리). 메시의 꼭짓점을 조금씩 어긋나게 둔 울퉁불퉁함이 면으로 드러난다.
// 그림은 월드 자리로 입힌다(UV를 쓰지 않는다). 가리는 벽 뚫어 보기는 깊이 패스에서도 같은 판정으로 솎는다.
Shader "MomoiProject/PaintWorld"
{
    Properties
    {
        [MainColor] _BaseColor("바탕 색", Color) = (1, 1, 1, 1)
        _StrokeMap("붓 자국(무작위 색 · 이어 붙는 그림)", 2D) = "gray" {}
        _StrokeSize("붓 자국 그림 한 장의 크기(m)", Float) = 6
        _PatchSize("큰 얼룩 한 장의 크기(m)", Float) = 19
        _SideStretch("옆면에서 붓 자국을 세로로 늘리는 배율", Float) = 1
        _HueVary("색상 흔들림", Range(0, 0.3)) = 0.05
        _SatVary("채도 흔들림", Range(0, 1)) = 0.25
        _ValueVary("밝기 흔들림", Range(0, 1)) = 0.2
        _ToneSat("타일 톤 — 채도를 올리는 정도", Range(0, 0.5)) = 0.12
        _ToneValue("타일 톤 — 밝기를 내리는 정도", Range(0, 0.5)) = 0.05
        _AccentColor("덧칠 색(알파 = 진하기)", Color) = (1, 1, 1, 1)
        _AccentAmount("덧칠 양", Range(0, 0.5)) = 0
        _AccentSize("덧칠 자국 그림 한 장의 크기(m)", Float) = 3
        _ShadeColor("그늘에 드는 색", Color) = (0.25, 0.18, 0.36, 1)
        _ShadeEdge("빛과 그늘의 경계", Range(-1, 1)) = 0.12
        _ShadeSoft("경계의 부드러움", Range(0.01, 1)) = 0.1
        _EdgeWobble("경계가 붓 자국을 따라 흔들리는 정도", Range(0, 1)) = 0.3
        _Form("면의 기울기에 따른 밝기 차", Range(0, 1)) = 0.2
        [Toggle] _Facet("면을 각지게(로우폴리)", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "PixelCommon.hlsl"

            TEXTURE2D(_StrokeMap); SAMPLER(sampler_StrokeMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _AccentColor;
                half4 _ShadeColor;
                float _StrokeSize;
                float _PatchSize;
                float _SideStretch;
                float _AccentSize;
                half _HueVary;
                half _SatVary;
                half _ValueVary;
                half _ToneSat;
                half _ToneValue;
                half _AccentAmount;
                half _ShadeEdge;
                half _ShadeSoft;
                half _EdgeWobble;
                half _Form;
                half _Facet;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half fogFactor : TEXCOORD2;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                output.color = input.color;
                return output;
            }

            half3 Lambert(Light light, half3 normalWS)
            {
                return light.color * (light.distanceAttenuation * saturate(dot(normalWS, light.direction)));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                SeeThroughClip(input.positionCS, input.positionWS);
                half3 meshNormal = normalize(input.normalWS);
                half3 normalWS = meshNormal;
                if (_Facet > 0.5)   // 삼각형의 실제 방향(화면 미분) — 꼭짓점을 어긋나게 둔 만큼 면마다 빛이 달라진다
                {
                    float3 faceNormal = cross(ddy(input.positionWS), ddx(input.positionWS));
                    float size = length(faceNormal);
                    if (size > 1e-12)
                    {
                        faceNormal /= size;
                        normalWS = dot(faceNormal, meshNormal) < 0 ? -faceNormal : faceNormal;
                    }
                }

                // 붓 자국을 입힐 평면: 메시가 준 방향(벽면은 축에 나란하다)에서 가장 가까운 축
                half3 weight = abs(meshNormal);
                float2 uv;
                if (weight.y >= weight.x && weight.y >= weight.z) uv = input.positionWS.xz;
                else
                {
                    uv = weight.x >= weight.z ? input.positionWS.zy : input.positionWS.xy;
                    uv.y /= max(0.01, _SideStretch);
                }
                half3 stroke = SAMPLE_TEXTURE2D(_StrokeMap, sampler_StrokeMap, uv / max(0.01, _StrokeSize)).rgb;
                half3 blot = SAMPLE_TEXTURE2D(_StrokeMap, sampler_StrokeMap, uv.yx / max(0.01, _PatchSize) + 0.37).rgb;
                half3 vary = (stroke - 0.5) * 0.7 + (blot - 0.5) * 0.6;

                half3 albedo = input.color.rgb * _BaseColor.rgb;
                half3 hsv = RgbToHsv(albedo);
                hsv.x = frac(hsv.x + vary.r * _HueVary + 1.0);
                half tone = saturate(1.0 - input.color.a);   // 타일 톤: 채도를 올리고 밝기를 조금 내린다
                hsv.y = saturate(hsv.y * (1.0 + vary.b * _SatVary) + tone * _ToneSat);
                hsv.z = max(0.0, hsv.z * (1.0 + vary.g * _ValueVary) * (1.0 - tone * _ToneValue));
                albedo = HsvToRgb(hsv);
                if (_AccentAmount > 0.001)   // 덧칠: 자국 몇 개를 통째로 다른 색으로
                {
                    half3 dab = SAMPLE_TEXTURE2D(_StrokeMap, sampler_StrokeMap, uv / max(0.01, _AccentSize) + 0.11).rgb;
                    half pick = smoothstep(1.0 - _AccentAmount, 1.0 - _AccentAmount + 0.03, dab.r);
                    albedo = lerp(albedo, _AccentColor.rgb * (0.9 + dab.g * 0.2), pick * _AccentColor.a);
                }

                // 주 광원: 밝은 곳과 그늘 두 단계 — 경계는 붓 자국만큼 흔들린다
                float3 shadowWS = input.positionWS + normalWS * 0.03;
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(shadowWS));
                half wobble = (stroke.g - 0.5) * _EdgeWobble;
                half ndl = dot(normalWS, mainLight.direction);
                half bright = smoothstep(_ShadeEdge - _ShadeSoft, _ShadeEdge + _ShadeSoft, ndl + wobble);
                half strength = GetMainLightShadowParams().x;
                half open = saturate((mainLight.shadowAttenuation - (1.0 - strength)) / max(strength, 1e-3));   // 그림자 진하기와 무관하게 0~1로
                bright *= smoothstep(0.5 - _ShadeSoft, 0.5 + _ShadeSoft, open + wobble * 0.6);
                half form = 1.0 - _Form + _Form * saturate(ndl);
                half3 light = SampleSH(normalWS) + mainLight.color * (bright * form) + _ShadeColor.rgb * (1.0 - bright);

            #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float3 positionWS = input.positionWS;
                uint lightCount = GetAdditionalLightsCount();
                #if USE_CLUSTER_LIGHT_LOOP
                for (uint directional = 0; directional < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); directional++)
                    light += Lambert(GetAdditionalLight(directional, positionWS, half4(1, 1, 1, 1)), normalWS);
                #endif
                LIGHT_LOOP_BEGIN(lightCount)
                    light += Lambert(GetAdditionalLight(lightIndex, positionWS, half4(1, 1, 1, 1)), normalWS);
                LIGHT_LOOP_END
            #endif

                half3 color = MixFog(albedo * light, input.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "PixelCommon.hlsl"

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                SeeThroughClip(input.positionCS, input.positionWS);
                return input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "PixelCommon.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; half3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                SeeThroughClip(input.positionCS, input.positionWS);
                return half4(normalize(input.normalWS), 0);
            }
            ENDHLSL
        }
    }
}
