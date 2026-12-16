// 붓 터치 방식의 물: 물 면의 색은 그대로 두고 반투명하게 그려 물 밑의 구조(절벽 · 바닥)가 비친다.
//   깊이 — 물 면 아래로 장면이 얼마나 깊은지(카메라 깊이 텍스처로 잰다)에 따라 얕은 곳은 바탕 색 · 많이 비치고, 깊은 곳은 깊은 색 · 덜 비친다.
//   물가 선 — 물 면이 다른 면(물가의 절벽 등)과 만나는 곳을 밝은 색 선으로 칠한다. 선은 붓 자국만큼 흔들린다.
//   색의 흔들림 · 덧칠 · 빛은 PaintWorld와 같은 방식(붓 자국 그림을 자국마다 다른 무작위 값으로 쓴다).
// 깊이 텍스처가 필요하다(URP 에셋의 Depth Texture). 물은 깊이를 쓰지 않고 불투명한 것들 뒤에 그린다.
Shader "MomoiProject/PaintWater"
{
    Properties
    {
        [MainColor] _BaseColor("물 색(얕은 곳)", Color) = (0.36, 0.76, 0.74, 1)
        _DeepColor("깊은 곳의 색", Color) = (0.16, 0.46, 0.70, 1)
        _DepthRange("깊은 색이 되는 깊이(m)", Float) = 2.2
        _ShallowAlpha("얕은 곳의 진하기(낮을수록 밑이 비친다)", Range(0, 1)) = 0.5
        _DeepAlpha("깊은 곳의 진하기", Range(0, 1)) = 0.9
        _ShoreColor("물가 선 색(알파 = 진하기)", Color) = (0.88, 0.98, 0.95, 0.9)
        _ShoreWidth("물가 선 두께(m)", Float) = 0.14
        _StrokeMap("붓 자국(무작위 색 · 이어 붙는 그림)", 2D) = "gray" {}
        _StrokeSize("붓 자국 그림 한 장의 크기(m)", Float) = 9
        _PatchSize("큰 얼룩 한 장의 크기(m)", Float) = 31
        _HueVary("색상 흔들림", Range(0, 0.3)) = 0.04
        _SatVary("채도 흔들림", Range(0, 1)) = 0.2
        _ValueVary("밝기 흔들림", Range(0, 1)) = 0.14
        _AccentColor("덧칠 색 — 물결(알파 = 진하기)", Color) = (0.62, 0.9, 0.84, 0.7)
        _AccentAmount("덧칠 양", Range(0, 0.5)) = 0.1
        _AccentSize("덧칠 자국 그림 한 장의 크기(m)", Float) = 4
        _ShadeColor("그늘에 드는 색", Color) = (0.12, 0.22, 0.4, 1)
        _ShadeSoft("그늘 경계의 부드러움", Range(0.01, 1)) = 0.1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_StrokeMap); SAMPLER(sampler_StrokeMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _DeepColor;
                half4 _ShoreColor;
                half4 _AccentColor;
                half4 _ShadeColor;
                float _DepthRange;
                float _ShoreWidth;
                float _StrokeSize;
                float _PatchSize;
                float _AccentSize;
                half _ShallowAlpha;
                half _DeepAlpha;
                half _HueVary;
                half _SatVary;
                half _ValueVary;
                half _AccentAmount;
                half _ShadeSoft;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float eyeDepth : TEXCOORD1;
                half fogFactor : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.eyeDepth = -TransformWorldToView(output.positionWS).z;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // 물 밑의 장면: 물 면 아래로 얼마나 깊은지(세로) · 보는 방향으로 얼마나 두꺼운지
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float rawDepth = SampleSceneDepth(screenUV);
                float sceneEye = LinearEyeDepth(rawDepth, _ZBufferParams);
            #if !UNITY_REVERSED_Z
                rawDepth = lerp(UNITY_NEAR_CLIP_VALUE, 1, rawDepth);
            #endif
                float3 sceneWS = ComputeWorldSpacePosition(screenUV, rawDepth, UNITY_MATRIX_I_VP);
                float below = max(0.0, input.positionWS.y - sceneWS.y);
                float thick = max(0.0, sceneEye - input.eyeDepth);
                half deep = saturate(below / max(0.01, _DepthRange));

                float2 uv = input.positionWS.xz;
                half3 stroke = SAMPLE_TEXTURE2D(_StrokeMap, sampler_StrokeMap, uv / max(0.01, _StrokeSize)).rgb;
                half3 blot = SAMPLE_TEXTURE2D(_StrokeMap, sampler_StrokeMap, uv.yx / max(0.01, _PatchSize) + 0.37).rgb;
                half3 vary = (stroke - 0.5) * 0.7 + (blot - 0.5) * 0.6;

                half3 albedo = lerp(_BaseColor.rgb, _DeepColor.rgb, deep);
                half3 hsv = RgbToHsv(albedo);
                hsv.x = frac(hsv.x + vary.r * _HueVary + 1.0);
                hsv.y = saturate(hsv.y * (1.0 + vary.b * _SatVary));
                hsv.z = max(0.0, hsv.z * (1.0 + vary.g * _ValueVary));
                albedo = HsvToRgb(hsv);
                half alpha = lerp(_ShallowAlpha, _DeepAlpha, deep);
                if (_AccentAmount > 0.001)   // 물결: 자국 몇 개를 통째로 밝게
                {
                    half3 dab = SAMPLE_TEXTURE2D(_StrokeMap, sampler_StrokeMap, uv / max(0.01, _AccentSize) + 0.11).rgb;
                    half pick = smoothstep(1.0 - _AccentAmount, 1.0 - _AccentAmount + 0.03, dab.r) * _AccentColor.a;
                    albedo = lerp(albedo, _AccentColor.rgb * (0.9 + dab.g * 0.2), pick);
                    alpha = max(alpha, pick * 0.85);
                }

                // 물가 선: 다른 면과 만나는 곳(두께가 얇은 곳) — 붓 자국만큼 들쭉날쭉
                half shore = 1.0 - smoothstep(_ShoreWidth * 0.55, _ShoreWidth, thick + (stroke.b - 0.5) * _ShoreWidth * 0.7);
                shore *= _ShoreColor.a;
                albedo = lerp(albedo, _ShoreColor.rgb, shore);
                alpha = max(alpha, shore);

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half strength = GetMainLightShadowParams().x;
                half open = saturate((mainLight.shadowAttenuation - (1.0 - strength)) / max(strength, 1e-3));
                half bright = smoothstep(0.5 - _ShadeSoft, 0.5 + _ShadeSoft, open + (stroke.g - 0.5) * 0.2);
                half3 light = SampleSH(half3(0, 1, 0)) + mainLight.color * bright + _ShadeColor.rgb * (1.0 - bright);

                half3 color = MixFog(albedo * light, input.fogFactor);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
