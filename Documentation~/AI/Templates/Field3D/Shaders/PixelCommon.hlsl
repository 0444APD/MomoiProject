// 3D 필드의 공통 계산: 도트 그림에 3D 빛을 입히기 · 가리는 지형 뚫어 보기(스프라이트 · 지형 셰이더가 함께 쓴다).
//   TexelSnap — 빛 · 그림자를 화면 픽셀이 아니라 그림의 텍셀 가운데에서 계산한다 → 그림자 가장자리 · 반사가 도트 격자를 따라 끊긴다.
//   PixelShade — 주변광 + 주 광원(그림자) + 추가 광원(Forward+). 단계(steps)를 주면 밝기가 계단으로 끊긴다.
#ifndef MOMOI_PIXEL_COMMON
#define MOMOI_PIXEL_COMMON

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// uv를 그 텍셀의 가운데로 옮긴 만큼 월드 자리도 옮긴다(화면 미분으로 uv → 월드를 푼다).
float3 TexelSnap(float3 positionWS, float2 uv, float2 textureSize)
{
    float2 center = (floor(uv * textureSize) + 0.5) / textureSize;
    float2 delta = center - uv;
    float2 dx = ddx(uv);
    float2 dy = ddy(uv);
    float det = dx.x * dy.y - dy.x * dx.y;
    if (abs(det) < 1e-12) return positionWS;
    float2 step = float2(delta.x * dy.y - dy.x * delta.y, dx.x * delta.y - delta.x * dx.y) / det;
    step = clamp(step, -4.0, 4.0);   // 비스듬히 볼 때 튀지 않게
    return positionWS + ddx(positionWS) * step.x + ddy(positionWS) * step.y;
}

// 가리는 지형 뚫어 보기: 따라가는 대상의 몸을 가리는 조각만 솎아 낸다.
//   _SeeFocus.xyz = 대상의 몸 가운데(월드) · _SeeFocus.w = 뚫는 모양의 세로 반지름(m · 0이면 끔) · _SeeWide = 가로 반지름(m) · _SeeGround = 발의 높이.
// 판정은 모두 '대상의 발 자리에 카메라를 보고 곧게 선 면' 위에서 한다 — 카메라에서 그 조각으로 가는 빛줄기를 그 면까지 이어,
//   ① 조각이 면보다 앞(카메라 쪽)에 있거나(스프라이트의 앞뒤 정렬과 같은 기준), 면보다 뒤라도 '옆 벽'이면 —
//      옆 벽 = 대상의 발 선(발 자리를 지나는 화면 가로줄)을 가로지르는 벽. 조각의 가로 자리에서 발 선 위의 자리가 벽이면 그 조각은 대상 옆으로 지나가는 벽의 일부다.
//      발 선 위의 그 자리가 트여 있으면(바닥 · 물) 대상 뒤에 따로 선 벽이라 건드리지 않는다. 그래서 벽 옆에 붙으면 원 전체가 뚫리고, 벽 앞에 서면 뒤의 벽은 그대로다.
//      (던전의 타일 지도 _SeeMap을 읽는다 — 없으면 앞에 있는 것만 뚫는다.)
//   ② 조각 자체가 바닥 높이가 아니고(대상 앞쪽의 바닥 · 낮은 턱 · 물은 건드리지 않는다 — 바닥보다 높이 솟은 것은 벽의 윗면이든 옆면이든 가리지 않고 뚫는다.
//      '빛줄기가 발밑으로 지나가는 조각은 뺀다'로 하면 벽 옆면의 아랫부분이 원 안에 뚫리지 않고 남아 캐릭터 앞에 걸린다),
//   ③ 빛줄기가 면과 만나는 곳이 몸 가운데 둘레의 원 안이면 솎는다. 원은 면 위에서 미터로 재므로 카메라가 가깝든 멀든 대상에 대한 크기가 같다.
//      가운데(_SeeCore 비율 안)는 깨끗하게 뚫고, 그 밖은 가장자리 방식(_SeeEdge)대로 채운다:
//      0 = 점무늬(화면 3픽셀짜리 점이 바깥으로 갈수록 촘촘 — 도트 그림에 어울린다) · 1 = 또렷한 원(경계에서 딱 끊는다) · 2 = 부드럽게(픽셀마다 다른 문턱 — 고운 그라데이션으로 보인다).
// 화면 코드가 매 프레임 전역 값으로 넣는다(Shader.SetGlobal…).
float4 _SeeFocus;
float _SeeGround;
float _SeeWide;
float _SeeEdge;              // 가장자리 방식: 0 점무늬 · 1 또렷한 원 · 2 부드럽게
float _SeeCore;              // 깨끗하게 뚫는 가운데의 비율(0~1 · 0이면 기본 0.55)
TEXTURE2D(_SeeMap);          // 타일 지도: 트인 칸(바닥 · 물) = 1 · 벽 = 0 (맵을 세울 때 넣는다 — 칸마다 한 픽셀 · 점 필터)
float4 _SeeMapInfo;          // xy = 월드 xz → 지도 uv 배율 · w = 지도가 있다(1)
float _WorldPixelsPerUnit;   // 도트 지형 텍스처의 1m에 픽셀 수(0이면 재질 값)
half4 _VoidColor;            // 맵 바깥 · 벽 속의 색(도트 지형 — 카메라 배경색과 같게 넣는다)

static const float SeeBayer[16] = { 0.0 / 16, 8.0 / 16, 2.0 / 16, 10.0 / 16, 12.0 / 16, 4.0 / 16, 14.0 / 16, 6.0 / 16,
                                    3.0 / 16, 11.0 / 16, 1.0 / 16, 9.0 / 16, 15.0 / 16, 7.0 / 16, 13.0 / 16, 5.0 / 16 };

void SeeThroughClip(float4 positionCS, float3 positionWS)
{
    if (_SeeFocus.w <= 0 || _SeeWide <= 0) return;
    float3 forward = -UNITY_MATRIX_V[2].xyz;
    float3 flat = float3(forward.x, 0, forward.z);
    float flatLength = length(flat);
    if (flatLength < 0.05) return;                                  // 똑바로 내려다보면 가릴 것이 없다
    flat /= flatLength;
    float3 ray = positionWS - _WorldSpaceCameraPos;
    float along = dot(ray, flat);
    if (along < 1e-3) return;
    float planeAlong = dot(_SeeFocus.xyz - _WorldSpaceCameraPos, flat);
    if (positionWS.y < _SeeGround + 0.12) return;                   // ② 바닥 높이의 것(바닥 · 낮은 턱 · 물)
    float3 right = float3(flat.z, 0, -flat.x);
    if (planeAlong - along < 0.03)                                  // ① 선 면보다 뒤: 옆 벽만(발 선을 가로지르는 벽)
    {
        if (_SeeMapInfo.w < 0.5) return;
        float side = dot(positionWS - _SeeFocus.xyz, right);
        float3 onLine = _SeeFocus.xyz + right * (side + (side < 0 ? -0.2 : 0.2));   // 발 선 위의 같은 가로 자리(벽 쪽으로 조금 더 — 벽 밑동이 바닥 칸으로 불룩한 만큼)
        if (SAMPLE_TEXTURE2D_LOD(_SeeMap, sampler_PointClamp, onLine.xz * _SeeMapInfo.xy, 0).r > 0.5) return;   // 트여 있다 — 대상 뒤에 따로 선 벽
    }
    float3 hit = _WorldSpaceCameraPos + ray * (planeAlong / along); // 빛줄기가 선 면과 만나는 곳(뒤의 조각은 거꾸로 이어서)
    float2 offset = float2(dot(hit - _SeeFocus.xyz, right) / _SeeWide, (hit.y - _SeeFocus.y) / _SeeFocus.w);
    float ring = length(offset);
    if (ring >= 1) return;                                          // ③ 원 밖
    if (_SeeEdge > 0.5 && _SeeEdge < 1.5) clip(-1);                 // 또렷한 원: 원 안은 모두 뚫는다
    float keep = smoothstep(_SeeCore > 0 ? _SeeCore : 0.55, 1.0, ring);   // 가운데는 깨끗하게, 바깥으로 갈수록 채운다
    if (_SeeEdge > 1.5)                                             // 부드럽게: 픽셀마다 다른 문턱(고른 잡음)
    {
        clip(keep - frac(52.9829189 * frac(dot(positionCS.xy, float2(0.06711056, 0.00583715)))) - 0.01);
        return;
    }
    uint2 cell = uint2(positionCS.xy / 3.0) % 4;                    // 점무늬: 화면 3픽셀짜리 점
    clip(keep - SeeBayer[cell.y * 4 + cell.x] - 0.03);
}

// 도트 그림을 어느 배율에서도 고르게: 텍셀 안쪽은 한 색 그대로, 텍셀 경계에서만 화면 1픽셀 폭으로 섞는다(선형 필터 샘플러로 읽는다).
// 점 필터는 배율이 정수가 아니면 1텍셀 윤곽선이 줄마다 굵기가 달라 끊겨 보인다.
float2 TexelSharpUV(float2 uv, float2 textureSize)
{
    float2 texel = uv * textureSize;
    float2 seam = floor(texel + 0.5);
    float2 width = max(fwidth(texel), 1e-5);
    return (seam + clamp((texel - seam) / width, -0.5, 0.5)) / textureSize;
}

half Banded(half value, half steps)
{
    return steps > 0.5 ? floor(value * steps + 0.5) / steps : value;
}

half3 PixelOneLight(Light light, half3 normalWS, half3 viewWS, half3 albedo, half specular, half gloss, half steps, half wrap)
{
    half ndl = saturate((dot(normalWS, light.direction) + wrap) / (1.0 + wrap));
    half3 radiance = light.color * (light.distanceAttenuation * light.shadowAttenuation * Banded(ndl, steps));
    half3 halfway = SafeNormalize(light.direction + viewWS);
    half highlight = specular * pow(saturate(dot(normalWS, halfway)), max(1.0, gloss));
    return (albedo + highlight) * radiance;
}

// positionWS: 빛 거리 · 추가 광원용 자리, shadowWS: 주 광원 그림자를 읽을 자리. keyLight: 주 광원 색 × 그림자(테두리 빛 등에 쓴다).
half3 PixelShade(float3 positionWS, float3 shadowWS, half3 normalWS, half3 viewWS, half3 albedo, half specular, half gloss, half steps, half wrap,
                 float2 screenUV, out half3 keyLight)
{
    half3 color = albedo * SampleSH(normalWS);

    Light mainLight = GetMainLight(TransformWorldToShadowCoord(shadowWS));
    keyLight = mainLight.color * (mainLight.distanceAttenuation * mainLight.shadowAttenuation);
    color += PixelOneLight(mainLight, normalWS, viewWS, albedo, specular, gloss, steps, wrap);

#if defined(_ADDITIONAL_LIGHTS)
    InputData inputData = (InputData)0;
    inputData.positionWS = positionWS;
    inputData.normalizedScreenSpaceUV = screenUV;
    uint lightCount = GetAdditionalLightsCount();
    #if USE_CLUSTER_LIGHT_LOOP
    for (uint directional = 0; directional < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); directional++)
    {
        Light light = GetAdditionalLight(directional, positionWS, half4(1, 1, 1, 1));
        color += PixelOneLight(light, normalWS, viewWS, albedo, specular, gloss, steps, wrap);
    }
    #endif
    LIGHT_LOOP_BEGIN(lightCount)
        Light light = GetAdditionalLight(lightIndex, positionWS, half4(1, 1, 1, 1));
        color += PixelOneLight(light, normalWS, viewWS, albedo, specular, gloss, steps, wrap);
    LIGHT_LOOP_END
#endif
    return color;
}

#endif
