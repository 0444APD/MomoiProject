// 무대의 초점(피사계 심도) — 초점에서 먼 인물 · 소품 스프라이트를 흐리게 그린다(StoryStage가 거리 차이만큼 _Blur를 준다).
// _Blur: 흐림 반지름(그림 크기에 대한 비율, 0 = 또렷). 그림 둘레가 투명하지 않은 색 상자도 흐려 보이게 가장자리를 함께 부드럽게 한다.
// 표시 패스: 알파가 반 넘는 칸에 스텐실 비트 128을 _StencilMark로 적는다 — 인물이면 128(화면 색이 인물 값으로), 아니면 0(앞을 가린 소품이 인물 표시를 지운다).
Shader "GBible/StageBlur"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Blur ("Blur", Float) = 0
        [IntRange] _StencilMark ("인물 표시(128 = 인물, 0 = 아님)", Range(0, 255)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "CanUseSpriteAtlas" = "True" "PreviewType" = "Plane" }
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;
            float _Blur;

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = TransformObjectToHClip(v.vertex.xyz);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float r = max(_Blur, 0.0);
                float aspect = _MainTex_TexelSize.w > 0 ? _MainTex_TexelSize.z / _MainTex_TexelSize.w : 1.0;
                float2 step = float2(r / max(aspect, 0.0001), r);
                float4 sum = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * 2.0;
                float weight = 2.0;
                // 원판 두 바퀴(8 + 8).
                [unroll] for (int k = 0; k < 8; k++)
                {
                    float a = k * 0.785398;
                    float2 d = float2(cos(a), sin(a));
                    sum += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv + d * step * 0.5);
                    sum += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv + d * step);
                    weight += 2.0;
                }
                float4 c = sum / weight;
                // 가장자리를 부드럽게(색 상자처럼 둘레까지 칠해진 그림).
                float2 edge = min(i.uv, 1.0 - i.uv);
                float soft = r > 0.0001 ? saturate(min(edge.x * aspect, edge.y) / r) : 1.0;
                c.a *= soft;
                return c * i.color;
            }
            ENDHLSL
        }

        Pass
        {
            Name "Mark"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ColorMask 0
            Stencil { Ref [_StencilMark] WriteMask 128 Comp Always Pass Replace }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = TransformObjectToHClip(v.vertex.xyz);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a * i.color.a - 0.5);
                return 0;
            }
            ENDHLSL
        }
    }
}
