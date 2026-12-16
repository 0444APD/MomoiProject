// 3D 월드에 세우는 스프라이트 판: 발(피벗)을 월드에 박고 보는 쪽으로 세운다(PixelSprite · PixelGhost가 함께 쓴다).
// 판은 x −0.5~0.5 · y 0~1의 네모(발이 피벗)이고 크기는 오브젝트의 배율이다.
#ifndef MOMOI_PIXEL_BOARD
#define MOMOI_PIXEL_BOARD

struct Board
{
    float3 positionWS;
    float3 pivotWS;
    float3 right;
    float3 up;
    float3 back;     // 판에서 보는 쪽으로
    float height;
};

// 보는 쪽(카메라 · 그림자 패스에서는 빛)의 축으로 판을 세운다.
Board MakeBoard(float3 positionOS, half tilt)
{
    Board board;
    board.pivotWS = TransformObjectToWorld(float3(0, 0, 0));
    float width = length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20));
    board.height = length(float3(UNITY_MATRIX_M._m01, UNITY_MATRIX_M._m11, UNITY_MATRIX_M._m21));
    board.right = normalize(UNITY_MATRIX_V[0].xyz);
    board.up = normalize(lerp(float3(0, 1, 0), UNITY_MATRIX_V[1].xyz, tilt));
    board.back = normalize(cross(board.right, board.up));
    if (dot(board.back, UNITY_MATRIX_V[2].xyz) < 0) board.back = -board.back;
    board.positionWS = board.pivotWS + board.right * (positionOS.x * width) + board.up * (positionOS.y * board.height);
    return board;
}

// 화면 자리는 누운 판 그대로, 깊이는 '발 자리에 곧게 선 면' 위의 같은 화면 자리 것으로(카메라에서 그 점으로 가는 빛줄기가 선 면과 만나는 곳).
// 발보다 뒤에 있는 벽은 그림을 가리지 못하고, 발보다 앞에 있는 것만 가린다 — 2D 게임의 '발 기준 앞뒤 정렬'과 같다.
float4 BoardClip(Board board, float3 positionOS)
{
    float4 clip = TransformWorldToHClip(board.positionWS);
    float3 forward = -UNITY_MATRIX_V[2].xyz;
    float3 flat = float3(forward.x, 0, forward.z);
    float flatLength = length(flat);
    if (flatLength < 0.05 || unity_OrthoParams.w > 0.5) return clip;   // 똑바로 내려다보거나 직교 카메라: 그대로
    flat /= flatLength;
    float3 ray = board.positionWS - _WorldSpaceCameraPos;
    float along = dot(ray, flat);
    if (along < 1e-3) return clip;
    float reach = clamp(dot(board.pivotWS - _WorldSpaceCameraPos, flat) / along, 0.3, 1.0);
    float4 standing = TransformWorldToHClip(_WorldSpaceCameraPos + ray * reach);
    clip.z = standing.z / standing.w * clip.w;
    return clip;
}

#endif
