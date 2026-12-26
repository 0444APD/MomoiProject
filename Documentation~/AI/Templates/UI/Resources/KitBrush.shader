// GBible UI 키트 — 붓터치 블러(KitBlur kind="Brush")가 쓰는 셰이더. Assets/MomoiProject/UI/Kit/Resources/에 둔다(이름으로 읽는다).
// 앞 단계(블러)로 흐린 그림을 짧은 붓자국 두 겹(중간 · 작은 것)으로 다시 칠한다. 붓자국 하나는 그 가운데 점의 색 한 가지다.
// 붓자국의 자리는 그림과 상관없으므로 지도 한 장에 미리 적어 두고(두 번째 패스 — 처음 한 번), 매 프레임에는 지도를 읽어 색만 가져온다(첫 번째 패스).
Shader "MomoiProject/KitBrush"
{
    Properties { _MainTex ("그림", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Cull Off ZWrite Off ZTest Always Blend Off

        // ── 칠하기: UI Toolkit 필터 ──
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
            sampler2D_float _Strokes;   // 붓자국 지도: 왼쪽 반 = 작은 겹, 오른쪽 반 = 중간 겹
            float4 _Map;      // 지도 한 겹의 변(px) · 작은 겹의 칸(px) · 중간 겹의 칸(px) · 지도 배율 ÷ 화면 배율
            float4 _Finish;   // 종이 결 · 색 공간 바꿈(0 그대로 · 1 감마→선형 · 2 선형→감마)

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            v2f vert(UIEFilterAppData v)
            {
                UIEFilterVertex f = UIEGetFilterVertex(v);
                v2f o;
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.vertex = f.position;
                o.uv = f.uv;
                return o;
            }

            float4 Read(float2 px)
            {
                return tex2Dlod(_MainTex, float4(UIEClampToFilterSource(px * _MainTex_TexelSize.xy, _MainTex_TexelSize), 0, 0));
            }

            // 한 겹의 색과 덮은 정도(a). 지도의 값: x = 덮은 정도(정수부) + 맨 위 붓자국의 가운데까지 가로, y = 세로, zw = 그 아래 붓자국(없으면 -1).
            float4 Layer(float2 p, float2 q, float side, float cell, out float cover)
            {
                float2 at = (fmod(floor(q), _Map.x) + 0.5) / _Map.x;
                float4 m = tex2Dlod(_Strokes, float4((at.x + side) * 0.5, at.y, 0, 0));
                float reach = 6.0 * cell / _Map.w;
                float top = floor(m.x) / 63.0;
                float4 above = Read(p + (float2(frac(m.x), m.y) - 0.5) * reach);
                cover = top;
                if (top > 0.99 || m.z < 0) return above;
                cover = 1;
                return lerp(Read(p + (m.zw - 0.5) * reach), above, top);
            }

            float Noise(float2 p) { return frac(52.9829189 * frac(dot(p, float2(0.06711056, 0.00583715)))) + frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453) - 1.0; }

            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float2 p = i.uv * _MainTex_TexelSize.zw;
                float2 q = p * _Map.w;
                float cover;
                float4 c = Layer(p, q, 0, _Map.y, cover);
                if (cover < 0.99)
                {
                    float below;
                    float4 mid = Layer(p, q, 1, _Map.z, below);
                    if (below < 0.99) mid = lerp(Read(p), mid, below);
                    c = lerp(mid, c, cover);
                }
                c.rgb += Noise(floor(p)) * 0.5 * _Finish.x * c.rgb * (c.a - c.rgb) * 4.0;
                if (_Finish.y > 1.5) c.rgb = LinearToGammaSpace(c.rgb);
                else if (_Finish.y > 0.5) c.rgb = GammaToLinearSpace(c.rgb);
                return c;
            }
            ENDCG
        }

        // ── 붓자국 지도: 지도의 점마다 둘레 25칸의 붓자국에서 맨 위의 것과 그 아래 것을 찾는다. 가장자리가 이어지도록 칸 번호를 되돌린다 ──
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"

            float4 _Brush;   // 폭 · 길이(px) · 기울기 · 기울기의 흔들림(라디안)
            float4 _Map;     // 지도 한 겹의 변(px) · 작은 겹의 칸(px) · 중간 겹의 칸(px)
            float _Soft;     // 붓자국 가장자리의 부드러움(px)

            float4 Hash(float2 p)
            {
                float4 q = frac(float4(p.xyxy) * float4(0.1031, 0.1030, 0.0973, 0.1099));
                q += dot(q, q.wzxy + 33.33);
                return frac((q.xxyz + q.yzzw) * q.zywx);
            }

            float4 frag(v2f_img i) : SV_Target
            {
                float side = i.uv.x >= 0.5 ? 1 : 0;
                float2 p = float2(i.uv.x * 2 - side, i.uv.y) * _Map.x;
                float cell = side > 0 ? _Map.z : _Map.y, size = cell / _Map.y, seed = side > 0 ? 17 : 53;
                float count = round(_Map.x / cell);
                float2 home = floor(p / cell);
                float best = -1, next = -1, cover = 0;
                float2 bestAt = p, nextAt = p;
                for (int y = -2; y <= 2; y++)
                for (int x = -2; x <= 2; x++)
                {
                    float2 id = home + float2(x, y), key = id - count * floor(id / count);
                    float4 h = Hash(key + seed), k = Hash(key.yx + seed * 1.7 + 11.3);
                    float2 at = (id + h.xy) * cell;
                    float angle = _Brush.z + (k.x + k.y + k.z - 1.5) * 2 * _Brush.w;
                    float2 dir = float2(cos(angle), sin(angle));
                    float reach = _Brush.y * size * lerp(0.62, 1.38, h.w) * 0.5, radius = _Brush.x * size * lerp(0.72, 1.28, k.w) * 0.5;
                    float2 d = p - at;
                    float c = saturate(0.5 - (length(d - dir * clamp(dot(d, dir), -reach, reach)) - radius) / _Soft);
                    if (c <= 0) continue;
                    if (h.z > best)
                    {
                        if (cover > 0.5) { next = best; nextAt = bestAt; }
                        best = h.z; bestAt = at; cover = c;
                    }
                    else if (h.z > next && c > 0.5) { next = h.z; nextAt = at; }
                }
                float2 a = clamp((bestAt - p) / (6 * cell) + 0.5, 0.001, 0.999), b = clamp((nextAt - p) / (6 * cell) + 0.5, 0.001, 0.999);
                return float4(floor(cover * 63 + 0.5) + a.x, a.y, next >= 0 ? b.x : -1, b.y);
            }
            ENDCG
        }
    }
}
