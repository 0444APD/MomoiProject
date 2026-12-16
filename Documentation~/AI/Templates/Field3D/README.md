# 3D 필드 키트 (AI용 템플릿)

3D 배경 위에 2D 스프라이트를 세우는 탑다운 필드의 셰이더 · 코드 틀이다(프리팹이 아니다). 프로젝트에 복사해 고쳐 쓴다 — GBible 런타임에는 들어 있지 않다.

**기법의 설명 · 쓰는 법 · 매 프레임 넣는 값은 `../../Modules/Field-3D.md`에 있다.** 이 파일은 무엇이 들었는지만 적는다.

키트에 든 색 · 크기 · 세기는 **예시 값**이다. 지침이 아니며 프로젝트의 테마마다 바뀐다 — 색과 풍경의 분위기는 키트가 정하지 않는다.

| 파일 | 놓는 곳 | 무엇 |
|---|---|---|
| `Shaders/PixelBoard.hlsl` | `Assets/MomoiProject/Shaders/` | 스프라이트 판 세우기(발 피벗 · 카메라 쪽으로 눕히기)와 '발 자리에 선 면'의 깊이 |
| `Shaders/PixelCommon.hlsl` | 같은 곳 | 가리는 지형 뚫어 보기(`SeeThroughClip`) · 도트 그림의 고른 샘플링 · 빛 계산 |
| `Shaders/PixelSprite.shader` | 같은 곳 | 2D 스프라이트: 눕는 기울기 · 씬의 빛 · 몸을 가르는 그림자 경계 · 평행사변형 바닥 그림자 |
| `Shaders/PaintWorld.shader` | 같은 곳 | 붓 자국으로 색을 흔드는 지형(바닥 · 벽면 · 벽 위 · 벽 속 · 카펫 · 물 밑) |
| `Shaders/PaintWater.shader` | 같은 곳 | 반투명 물: 깊이에 따른 색 · 물가 선 |
| `Code/FieldBuilder.cs.txt` | `Assets/MomoiProject/Code/Client/` (`.cs`로) | 타일 지도 → 로우폴리 메시(바닥 · 카펫 · 벽면 · 벽 위 · 벽 속 · 물 밑 · 물) |
| `Code/FieldStrokes.cs.txt` | `Assets/MomoiProject/Code/Editor/` (`.cs`로) | 붓 자국 그림 만들기(DB 반영 스크립트에서 부른다) |

- 셰이더 다섯은 서로 `#include`하므로 한 폴더에 함께 둔다. URP(Forward+)용이다.
- 재질 · 붓 자국 그림 · 분위기 값을 담는 DB 종류 · 맵을 세우고 전역 값을 넣는 화면 코드는 프로젝트가 만든다(`Modules/Field-3D.md` 2절 · 11절).
