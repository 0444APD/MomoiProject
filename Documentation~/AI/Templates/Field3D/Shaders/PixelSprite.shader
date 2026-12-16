// 3D 월드에 세우는 도트 스프라이트. 납작한 그림이 어느 시점에서도 '서 있는 물체'로 보이게 하는 것들:
//   1. 발(피벗)을 월드에 박고 판을 늘 카메라 쪽으로 돌린다(_Tilt 1 = 카메라와 나란히 — 위에서 봐도 도트가 찌그러지지 않는다).
//   2. 깊이를 쓴다(알파 잘라내기) — 지형에 가려지고, 피사계 심도 · 안개가 지형과 똑같이 걸린다.
//      깊이는 '발 자리에 곧게 선 면'의 것을 쓴다(BoardClip) — 카메라 쪽으로 누운 판의 윗부분이 뒤의 벽에 파묻혀 잘리지 않는다.
//      그림은 텍셀 경계만 화면 1픽셀 폭으로 섞어 읽는다(TexelSharpUV) — 배율이 정수가 아니어도 윤곽선 굵기가 고르다.
//   3. 씬의 빛을 받는다 — 판의 축으로 노말 맵을 월드로 돌려 주 광원 · 추가 광원을 받고, 그림자는 몸 가운데 한 점에서 읽는다(몸 전체가 함께 어두워진다).
//   4. 빛 쪽 가장자리 한 픽셀에 테두리 빛(뒤에서 비칠수록 세다).
//   5. 그림자를 드리운다 — 바닥 그림자는 그림을 옆으로 민 평행사변형이다: 발 선(화면의 가로 — _SpriteRight)은 그림과 그대로 겹치고,
//      위로 갈수록 빛이 가는 쪽으로 밀린다. 빛이 발 선과 나란히 와도 납작한 줄이 되지 않게 최소 깊이(_ShadowLean)만큼은 벌어진다.
//   6. 스스로 내는 빛(눈 · 보석 — 블룸이 번진다).
//   8. 몸을 가르는 그림자 경계(_Split — 트릭): 노말 맵이 없는 납작한 그림에도 빛의 방향이 읽히게, 칸의 일정 높이에서 그림을 둘로 갈라
//      위는 주 광원을 온전히 받고 아래는 덜 받는다. 경계는 빛이 오는 쪽으로 기운 대각선이고(빛이 오는 쪽이 더 아래까지 밝다) 도트 격자를 따라 계단으로 끊긴다.
//   7. 그림의 색을 지킨다 — 받는 빛의 밝기에 한도(_MaxLight)를 두어 밝은 그림이 하얗게 날아가지 않고, 빛 색이 묻는 정도(_LightTint)를 고른다.
// 그림 한 장(시트)에서 칸은 _Frame(오프셋 xy · 크기 zw), 좌우 뒤집기는 _Flip — 렌더러마다(MaterialPropertyBlock).
Shader "MomoiProject/PixelSprite"
{
    Properties
    {
        [MainTexture] _MainTex("시트(점 필터)", 2D) = "white" {}
        [Normal] _BumpMap("노말 시트", 2D) = "bump" {}
        _EmissionMap("스스로 내는 빛 시트", 2D) = "black" {}
        [MainColor] _Color("색", Color) = (1, 1, 1, 1)
        [HDR] _EmissionColor("스스로 내는 빛 색", Color) = (0, 0, 0, 0)
        _Frame("칸(오프셋 xy · 크기 zw)", Vector) = (0, 0, 1, 1)
        _Flip("좌우 뒤집기", Float) = 0
        _Cutoff("알파 자르기", Range(0, 1)) = 0.5
        _Tilt("카메라 쪽으로 눕히기(0 = 곧게 · 1 = 카메라와 나란히)", Range(0, 1)) = 1
        _Wrap("빛 감싸기(어두운 면을 덜 어둡게)", Range(0, 1)) = 0.5
        _Steps("빛 단계(0 = 부드럽게)", Range(0, 8)) = 3
        _Rim("테두리 빛", Range(0, 4)) = 1.2
        _MaxLight("받는 빛의 한도(1 = 가장 밝아도 그림 색 그대로)", Range(0.2, 8)) = 8
        _LightTint("빛 색이 묻는 정도", Range(0, 1)) = 1
        _Split("몸을 가르는 그림자 경계의 높이(0 = 끔 · 칸 높이에 대한 비율)", Range(0, 1)) = 0
        _SplitDark("경계 아래가 주 광원을 덜 받는 정도", Range(0, 1)) = 0.7
        _SplitSlant("경계가 기우는 한도(가로 1에 세로)", Range(0, 1.5)) = 0.35
        _SplitBright("경계 위를 더 밝히는 정도", Range(0, 1)) = 0.2
        _ShadowLean("바닥 그림자가 발 선에서 벌어지는 최소 깊이(키 1에 대해)", Range(0, 2)) = 0.35
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }
        Cull Off

        HLSLINCLUDE
        #include "PixelCommon.hlsl"

        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_TexelSize;
            half4 _Color;
            half4 _EmissionColor;
            float4 _Frame;
            half _Flip;
            half _Cutoff;
            half _Tilt;
            half _Wrap;
            half _Steps;
            half _Rim;
            half _MaxLight;
            half _LightTint;
            half _Split;
            half _SplitDark;
            half _SplitSlant;
            half _SplitBright;
            half _ShadowLean;
        CBUFFER_END
        float4 _SpriteRight;   // 화면(카메라)의 오른쪽 — 화면 코드가 매 프레임 넣는다. 그림자 패스에서도 스프라이트의 발 선을 알 수 있다

        struct Attributes
        {
            float4 positionOS : POSITION;   // x −0.5~0.5 · y 0~1(발이 피벗)
            float2 uv : TEXCOORD0;
        };

        #include "PixelBoard.hlsl"

        float2 FrameUV(float2 uv)
        {
            uv.x = _Flip > 0.5 ? 1.0 - uv.x : uv.x;
            return _Frame.xy + uv * _Frame.zw;
        }

        half SpriteAlpha(float2 uv)
        {
            if (uv.x < 0 || uv.x > 1 || uv.y < 0 || uv.y > 1) return 0;
            return SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, FrameUV(uv), 0).a * _Color.a;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Stencil { Ref 1 WriteMask 1 Comp Always Pass Replace }   // 스프라이트가 그려진 픽셀 표시 — 스프라이트 뒤에 깔려야 하는 반투명(잔상 등)이 Comp NotEqual로 그 위를 피한다
            AlphaToMask On   // 가장자리의 반투명을 다중 표본(MSAA)의 덮는 비율로 바꾼다 — 도트 윤곽이 계단처럼 깨지지 않는다

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 centerWS : TEXCOORD2;
                float3 right : TEXCOORD3;
                float3 up : TEXCOORD4;
                float3 back : TEXCOORD5;
                half fogFactor : TEXCOORD6;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                Board board = MakeBoard(input.positionOS.xyz, _Tilt);
                output.positionCS = BoardClip(board, input.positionOS.xyz);
                output.uv = input.uv;
                output.positionWS = board.positionWS;
                output.centerWS = board.pivotWS + float3(0, board.height * 0.5, 0);
                output.right = board.right;
                output.up = board.up;
                output.back = board.back;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = TexelSharpUV(FrameUV(input.uv), _MainTex_TexelSize.zw);
                half4 base = SAMPLE_TEXTURE2D(_MainTex, sampler_LinearClamp, uv) * _Color;
                half coverage = saturate((base.a - _Cutoff) / max(fwidth(base.a), 1e-4) + 0.5);   // 가장자리 한 픽셀만 부드럽게
                clip(coverage - 0.02);

                half3 bump = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv));
                if (_Flip > 0.5) bump.x = -bump.x;
                half3 normalWS = normalize(input.right * bump.x + input.up * bump.y + input.back * bump.z);

                // 그림자는 몸 가운데에서 빛 쪽으로 조금 나온 한 점에서(자기 그림자 판에 걸리지 않게).
                half3 lightDir = normalize(_MainLightPosition.xyz);
                float size = length(input.centerWS - input.positionWS) + 0.35;
                float3 shadowWS = input.centerWS + lightDir * max(0.5, size * 0.6);
                half3 viewWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half3 keyLight;
                half3 light;
                half lift = 1;
                float2 toLight = float2(dot(lightDir, input.right), dot(lightDir, input.up));   // 판 위에서 빛이 오는 쪽
                float2 framePixels = max(float2(1, 1), _Frame.zw * _MainTex_TexelSize.zw);
                if (_Split > 0.001)   // 몸을 가르는 그림자 경계: 위는 주 광원을 온전히, 아래는 덜
                {
                    light = PixelShade(input.positionWS, shadowWS, lightDir, viewWS, half3(1, 1, 1), 0, 1, 0, 0,
                                       GetNormalizedScreenSpaceUV(input.positionCS), keyLight);
                    float2 texel = (floor(input.uv * framePixels) + 0.5) / framePixels;      // 도트 한 칸이 통째로 한쪽에 든다
                    float slant = clamp(toLight.x / max(toLight.y, 0.2), -_SplitSlant, _SplitSlant);
                    float side = (texel.y - _Split) * framePixels.y + (texel.x - 0.5) * framePixels.x * slant;
                    half dim = side < 0 ? _SplitDark : 0;
                    light -= keyLight * dim;
                    keyLight *= 1 - dim;
                    lift = side < 0 ? 1 : 1 + _SplitBright;   // 위쪽은 한도보다 조금 더 밝게
                }
                else
                    light = PixelShade(input.positionWS, shadowWS, normalWS, viewWS, half3(1, 1, 1), 0, 1, _Steps, _Wrap,
                                       GetNormalizedScreenSpaceUV(input.positionCS), keyLight);
                light = lerp(dot(light, half3(0.299, 0.587, 0.114)).xxx, light, _LightTint);
                half limit = min(1, _MaxLight / max(max(light.r, max(light.g, light.b)), 1e-4));
                half3 color = base.rgb * light * (limit * lift);
                keyLight *= limit;

                // 테두리 빛: 빛 쪽으로 한 픽셀 옆이 비어 있으면 가장자리.
                float2 next = input.uv + normalize(toLight + float2(1e-4, 1e-4)) / framePixels;
                half edge = SpriteAlpha(next) < _Cutoff ? 1 : 0;
                edge *= smoothstep(0.12, 0.3, max(base.r, max(base.g, base.b)));   // 어두운 윤곽선은 그대로 둔다(윤곽선이 밝아지면 그림이 잘려 보인다)
                half behind = saturate(0.35 + 0.65 * (1 - dot(lightDir, input.back)));
                color += keyLight * lerp(base.rgb, half3(1, 1, 1), 0.55) * (edge * behind * _Rim);

                color += SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, uv).rgb * _EmissionColor.rgb;
                color = MixFog(color, input.fogFactor);
                return half4(color, coverage);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            float3 _LightDirection;
            float3 _LightPosition;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                Board board = MakeBoard(input.positionOS.xyz, 1);   // 기본: 빛과 나란히
            #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                float3 lightDirection = normalize(_LightPosition - board.positionWS);
            #else
                float3 lightDirection = _LightDirection;
                // 방향광: 바닥 그림자가 '그림을 옆으로 민 평행사변형'이 되게 판을 세운다 — 발 선은 화면의 가로 그대로(그림의 발 선과 겹친다),
                // 높이 축은 바닥에 드리운 그림자가 발 선에서 최소 깊이만큼은 벌어지도록 기울인다(빛이 발 선과 나란히 오면 그림자가 줄이 되어 버린다).
                float3 right = float3(_SpriteRight.x, 0, _SpriteRight.z);
                if (dot(right, right) > 0.25 && lightDirection.y > 0.05)
                {
                    right = normalize(right);
                    float3 depthAxis = float3(-right.z, 0, right.x);          // 바닥에서 발 선에 수직(카메라에서 멀어지는 쪽)
                    float2 natural = -lightDirection.xz / lightDirection.y;   // 곧게 선 판의 높이 1이 바닥에 드리우는 그림자
                    float across = dot(natural, depthAxis.xz);
                    float want = (across < 0 ? -1.0 : 1.0) * max(abs(across), _ShadowLean);
                    float3 up = float3(0, 1, 0) + depthAxis * (want - across);
                    float width = length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20));
                    board.positionWS = board.pivotWS + right * (input.positionOS.x * width) + up * (input.positionOS.y * board.height);
                }
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(board.positionWS, lightDirection, lightDirection));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                output.positionCS = positionCS;
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                clip(SpriteAlpha(input.uv) - _Cutoff);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = BoardClip(MakeBoard(input.positionOS.xyz, _Tilt), input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                clip(SpriteAlpha(input.uv) - _Cutoff);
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

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 back : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                Board board = MakeBoard(input.positionOS.xyz, _Tilt);
                output.positionCS = BoardClip(board, input.positionOS.xyz);
                output.uv = input.uv;
                output.back = board.back;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                clip(SpriteAlpha(input.uv) - _Cutoff);
                return half4(normalize(input.back), 0);
            }
            ENDHLSL
        }
    }
}
