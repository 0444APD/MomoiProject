// GBible UI 키트 — 가장자리를 투명하게 하는 마스크(KitMask · 스크롤 끝의 KitScroll)가 쓰는 셰이더. Assets/MomoiProject/UI/Kit/Resources/에 둔다(이름으로 읽는다).
// 요소와 그 안의 것을 통째로 그린 그림을 받아, 네 변에서 정한 폭만큼 알파를 0 → 1로 잇는다. 뒤에 무엇이 있든(그림 · 블러 · 게임) 색을 덮지 않고 그대로 비친다.
Shader "MomoiProject/KitMask"
{
    Properties { _MainTex ("그림", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType" = "Transparent" }
        Cull Off ZWrite Off ZTest Always Blend Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "UnityUIEFilter.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _Edges;    // 위 · 아래 · 왼쪽 · 오른쪽의 폭(px — 0 = 자르지 않은 변)
            float4 _Finish;   // 색 공간 바꿈(0 그대로 · 1 감마→선형 · 2 선형→감마)

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 far : TEXCOORD1;   // 이 점에서 위 · 아래 · 왼쪽 · 오른쪽 변까지(px)
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            v2f vert(UIEFilterAppData v)
            {
                UIEFilterVertex f = UIEGetFilterVertex(v);
                v2f o;
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.vertex = f.position;
                o.uv = f.uv;
                #if defined(UNITY_INSTANCING_ENABLED)
                float4 r = GetFilterUVRect(0);
                #else
                float4 r = GetFilterUVRect(GetFilterRectIndex(v));
                #endif
                float2 size = r.zw * _MainTex_TexelSize.zw, at = (f.uv - r.xy) * _MainTex_TexelSize.zw;   // uv의 y는 아래에서 위로
                o.far = float4(size.y - at.y, at.y, at.x, size.x - at.x);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 c = tex2D(_MainTex, UIEClampToFilterSource(i.uv, _MainTex_TexelSize));
                float4 t = saturate(i.far / max(_Edges, 0.001));
                t = lerp(1, t * t * (3 - 2 * t), step(0.001, _Edges));
                c *= t.x * t.y * t.z * t.w;   // 색은 알파가 곱해진 값이라 함께 줄인다
                if (_Finish.x > 0.5 && c.a > 0.0001)
                {
                    float3 rgb = c.rgb / c.a;
                    c.rgb = (_Finish.x > 1.5 ? LinearToGammaSpace(rgb) : GammaToLinearSpace(rgb)) * c.a;
                }
                return c;
            }
            ENDCG
        }
    }
}
