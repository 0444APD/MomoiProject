// GBible UI 키트 — 블룸을 거친 빛(KitLight.shader)을 화면에 더하는 UI Toolkit 재질. Assets/MomoiProject/UI/Kit/Resources/에 둔다(이름으로 읽는다).
// 덮어 칠하지 않고 더한다(밝은 곳은 넘치지 않게 — 스크린). 1보다 밝은 빛은 색을 지키며 눌러 담고, 센 곳일수록 흰빛에 가까운 심이 된다.
Shader "Hidden/MomoiProject/KitLightOver"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "PreviewType" = "Plane" "isCustomUITKShader" = "true" }
        Pass
        {
            Cull Off ZWrite Off
            Blend One OneMinusSrcColor, Zero One

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_local _ _UIE_FORCE_GAMMA
            #pragma multi_compile_local _ _UIE_TEXTURE_SLOT_COUNT_4 _UIE_TEXTURE_SLOT_COUNT_2 _UIE_TEXTURE_SLOT_COUNT_1
            #pragma multi_compile_local _ _UIE_RENDER_TYPE_SOLID _UIE_RENDER_TYPE_TEXTURE _UIE_RENDER_TYPE_TEXT _UIE_RENDER_TYPE_GRADIENT
            #include "Internal/UnityUIE.cginc"

            v2f vert(appdata_t v) { return uie_std_vert(v); }

            half4 frag(v2f i) : SV_Target
            {
                float3 light = SampleTextureSlot(i.typeTexSettings.y, i.uvClip.xy).rgb;
                float peak = max(light.r, max(light.g, light.b));
                clip(peak - 0.0004);
                float bright = 1 - exp(-peak);
                float3 shown = lerp(light / peak * bright, bright, smoothstep(0.8, 5.0, peak) * 0.6);   // 색을 지키며 누르고, 센 빛의 심은 흰빛으로
                shown *= i.color.a * uie_fragment_clip(i.uvClip.zw);
                #if UIE_COLORSPACE_GAMMA
                shown = LinearToGammaSpace(shown);
                #endif
                float2 at = i.pos.xy;
                float noise = frac(52.9829189 * frac(dot(at, float2(0.06711056, 0.00583715)))) - 0.5;  // 어두운 끝이 띠로 보이지 않게 한 단계 안에서 흩는다
                float3 rough = shown < 0.02 ? 0.0004 : 0.002;
                return half4(max(0, shown + noise * rough * step(0.0005, peak)), 0);
            }
            ENDCG
        }
    }
}
