// GBible UI 키트 — 타일 지도(KitMap)를 칠하는 UI Toolkit 재질. Assets/MomoiProject/UI/Kit/Resources/에 둔다(이름으로 읽는다). 요소 하나를 통째로 이 셰이더가 그린다.
//   _Map     칸마다 한 픽셀 = 그 칸의 색(감마 값 그대로). 투명한 칸은 뒤가 비친다.
//   _Seen    칸마다 1 = 지금 보임, 0 = 시야 밖(무채색 · _Looks.z배로 어둡게).
//   _Cleared 덮개가 지워진 정도. 지워지는 경계는 덮개 텍스처의 결을 따라 흔들린다 — 둥근 구멍이 아니라 문질러 지운 자국이 된다.
Shader "Hidden/MomoiProject/KitMap"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "PreviewType" = "Plane" "isCustomUITKShader" = "true" }
        Pass
        {
            Cull Off ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_local _ _UIE_FORCE_GAMMA
            #pragma multi_compile_local _ _UIE_TEXTURE_SLOT_COUNT_4 _UIE_TEXTURE_SLOT_COUNT_2 _UIE_TEXTURE_SLOT_COUNT_1
            #pragma multi_compile_local _ _UIE_RENDER_TYPE_SOLID _UIE_RENDER_TYPE_TEXTURE _UIE_RENDER_TYPE_TEXT _UIE_RENDER_TYPE_GRADIENT
            #include "Internal/UnityUIE.cginc"

            sampler2D _Map, _Seen, _Cleared, _Cover;
            float4 _Size;      // 가로 칸 · 세로 칸 · 요소의 크기(px)
            float4 _View;      // 가운데에 놓일 칸 자리(xy) · 한 칸의 크기(px) · 덮개 한 장이 덮는 칸 수
            half4 _Looks;      // 덮개가 있나 · 덮개의 제 색을 쓰나 · 시야 밖의 밝기 배율
            half4 _CoverLow, _CoverHigh;

            v2f vert(appdata_t v) { return uie_std_vert(v); }

            half Bright(half3 color) { return dot(color, half3(0.299, 0.587, 0.114)); }

            half4 frag(v2f i) : SV_Target
            {
                float2 at = float2(i.uvClip.x, 1 - i.uvClip.y);                   // 요소 안의 자리(왼쪽 위가 0)
                float2 place = _View.xy + (at - 0.5) * _Size.zw / _View.z;        // 이 픽셀이 지도의 어느 칸 자리인가
                bool inside = all(place >= 0) && all(place < _Size.xy);

                half4 color = 0;
                if (inside)
                {
                    float2 tile = (floor(place) + 0.5) / _Size.xy;
                    color = tex2Dlod(_Map, float4(tile, 0, 0));
                    half seen = smoothstep(0.35, 0.65, tex2Dlod(_Seen, float4(tile, 0, 0)).r);
                    color.rgb = lerp((Bright(color.rgb) * _Looks.z).xxx, color.rgb, seen);
                }

                // 덮개: 크고 작은 두 겹의 명도를 섞어 같은 무늬가 되풀이되는 것이 눈에 띄지 않게 한다
                half4 near = tex2D(_Cover, place / _View.w), wide = tex2D(_Cover, place.yx / (_View.w * 2.4) + 0.37);
                #if !UIE_COLORSPACE_GAMMA
                near.rgb = LinearToGammaSpace(near.rgb);
                wide.rgb = LinearToGammaSpace(wide.rgb);
                #endif
                half grain = Bright(near.rgb);
                half clear = inside ? tex2D(_Cleared, place / _Size.xy).r : 0;
                half cover = 1 - smoothstep(0.42, 0.58, clear + (grain - 0.5) * 0.55 * step(0.001, clear) * step(clear, 0.999));
                cover *= _Looks.x;
                half4 paint = lerp(lerp(_CoverLow, _CoverHigh, smoothstep(0.25, 0.75, grain * 0.6 + Bright(wide.rgb) * 0.4)), near, _Looks.y);

                half shown = color.a * (1 - cover), over = cover * paint.a, alpha = shown + over;
                color.rgb = (color.rgb * shown + paint.rgb * over) / max(alpha, 0.001);
                color.a = alpha * i.color.a * uie_fragment_clip(i.uvClip.zw);
                #if !UIE_COLORSPACE_GAMMA
                color.rgb = GammaToLinearSpace(color.rgb);
                #endif
                return color;
            }
            ENDCG
        }
    }
}
