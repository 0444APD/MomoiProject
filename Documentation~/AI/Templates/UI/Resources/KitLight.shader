// GBible UI 키트 — UI의 빛(KitLight)이 쓰는 후처리 셰이더. Assets/MomoiProject/UI/Kit/Resources/에 둔다(이름으로 읽는다).
// 빛나는 모양만 HDR 버퍼(반정밀 실수 — 1보다 밝은 값이 그대로 남는다)에 그리고, 절반씩 줄여 가며 흐린 뒤(블룸) 다시 키우며 더한다. 화면에 더하는 것은 KitLightOver.shader.
Shader "Hidden/MomoiProject/KitLight"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        CGINCLUDE
        #pragma target 3.5
        #include "UnityCG.cginc"

        UNITY_DECLARE_TEX2D(_Source);
        float4 _Source_TexelSize;

        struct screen { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };

        screen whole(uint id : SV_VertexID)
        {
            screen o;
            float2 p = float2((id << 1) & 2, id & 2);
            o.vertex = float4(p * 2 - 1, 0, 1);
            #if UNITY_UV_STARTS_AT_TOP
            o.uv = float2(p.x, 1 - p.y);
            #else
            o.uv = p;
            #endif
            return o;
        }

        float3 At(float2 uv) { return UNITY_SAMPLE_TEX2D(_Source, uv).rgb; }
        ENDCG

        // 0 빛나는 모양: 색 × 세기(HDR). 겹친 곳은 더 밝은 쪽을 남긴다(겹쳐 그은 선이 두 배로 밝아지지 않게)
        Pass
        {
            BlendOp Max Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            sampler2D _Shape;
            float2 _Stage;   // 화면의 크기(UI 좌표)
            float _Pixel;    // UI 좌표 1이 이 버퍼의 몇 픽셀인가

            struct shape { float3 at : POSITION; float4 tone : TEXCOORD0; float2 uv : TEXCOORD1; float4 clip : TEXCOORD2; float4 frame : TEXCOORD3; float4 fade : TEXCOORD4; };
            struct v2f { float4 vertex : SV_POSITION; float3 tone : TEXCOORD0; float2 uv : TEXCOORD1; float2 at : TEXCOORD2; float4 clip : TEXCOORD3; float4 frame : TEXCOORD4; float4 fade : TEXCOORD5; };

            v2f vert(shape v)
            {
                v2f o;
                float2 p = v.at.xy / _Stage * 2 - 1;
                #if UNITY_UV_STARTS_AT_TOP
                o.vertex = float4(p.x, p.y, 0, 1);
                #else
                o.vertex = float4(p.x, -p.y, 0, 1);
                #endif
                o.tone = v.tone.rgb;
                o.uv = v.uv;
                o.at = v.at.xy;
                o.clip = v.clip;
                o.frame = v.frame;
                o.fade = v.fade;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 inside = min(i.at - i.clip.xy, i.clip.zw - i.at) * _Pixel + 0.5;                                   // 잘린 자리(스크롤 …) 밖은 빛나지 않는다
                float show = saturate(inside.x) * saturate(inside.y) * tex2D(_Shape, i.uv).a;
                float4 far = float4(i.at.y - i.frame.y, i.frame.w - i.at.y, i.at.x - i.frame.x, i.frame.z - i.at.x);   // 마스크(KitMask)의 네 변까지
                float4 t = saturate(far / max(i.fade, 0.001));
                t = lerp(1, t * t * (3 - 2 * t), step(0.001, i.fade));
                return float4(i.tone * show * t.x * t.y * t.z * t.w, 1);
            }
            ENDCG
        }

        // 1 절반으로 줄이며 흐리기(13곳)
        Pass
        {
            CGPROGRAM
            #pragma vertex whole
            #pragma fragment frag
            float4 frag(screen i) : SV_Target
            {
                float2 d = _Source_TexelSize.xy;
                float3 c = At(i.uv) * 0.125;
                c += (At(i.uv + d * float2(-1, -1)) + At(i.uv + d * float2(1, -1)) + At(i.uv + d * float2(-1, 1)) + At(i.uv + d * float2(1, 1))) * 0.125;
                c += (At(i.uv + d * float2(-2, 0)) + At(i.uv + d * float2(2, 0)) + At(i.uv + d * float2(0, -2)) + At(i.uv + d * float2(0, 2))) * 0.0625;
                c += (At(i.uv + d * float2(-2, -2)) + At(i.uv + d * float2(2, -2)) + At(i.uv + d * float2(-2, 2)) + At(i.uv + d * float2(2, 2))) * 0.03125;
                return float4(c, 1);
            }
            ENDCG
        }

        // 2 키우며 더하기: 이 층의 빛 × 몫 + 더 넓은 층의 빛
        Pass
        {
            CGPROGRAM
            #pragma vertex whole
            #pragma fragment frag
            UNITY_DECLARE_TEX2D(_Wide);
            float4 _Wide_TexelSize;
            float2 _Mix;   // 이 층의 몫 · 넓은 층의 몫

            float3 Tent(float2 uv)
            {
                float2 d = _Wide_TexelSize.xy;
                float3 c = UNITY_SAMPLE_TEX2D(_Wide, uv).rgb * 4;
                c += (UNITY_SAMPLE_TEX2D(_Wide, uv + float2(-d.x, 0)).rgb + UNITY_SAMPLE_TEX2D(_Wide, uv + float2(d.x, 0)).rgb + UNITY_SAMPLE_TEX2D(_Wide, uv + float2(0, -d.y)).rgb + UNITY_SAMPLE_TEX2D(_Wide, uv + float2(0, d.y)).rgb) * 2;
                c += UNITY_SAMPLE_TEX2D(_Wide, uv - d).rgb + UNITY_SAMPLE_TEX2D(_Wide, uv + d).rgb + UNITY_SAMPLE_TEX2D(_Wide, uv + float2(-d.x, d.y)).rgb + UNITY_SAMPLE_TEX2D(_Wide, uv + float2(d.x, -d.y)).rgb;
                return c / 16;
            }

            float4 frag(screen i) : SV_Target { return float4(At(i.uv) * _Mix.x + Tent(i.uv) * _Mix.y, 1); }
            ENDCG
        }
    }
}
