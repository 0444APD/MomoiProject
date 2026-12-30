# UI 키트 (AI용 템플릿)

개념마다의 속성으로 쓰는 UI Toolkit 틀이다(프리팹이 아니다). 프로젝트에 복사해 쓴다. **완성품도 화면의 짜임도 주지 않는다** — 생김새는 속성표에서 사용자가 고르고(`../../Modules/UI-Kit.md` 1절), 화면은 `UI-Design.md`의 대전제로 내용에서 짠다.

고르는 흐름 · 설치와 미리보기 판 · 색은 `UI-Kit.md`, 속성표는 `UI-Kit-Basics.md`(글 · 버튼 · 메뉴 · 줄 · 칸 · 툴팁) · `UI-Kit-Gauge.md`(슬라이더 · 베기) · `UI-Kit-Board.md`(트리 그래프 · 타일 지도) · `UI-Kit-Backdrop.md`(그라데이션 · 블러) · `UI-Kit-Shape.md`(패널 · 선 · 별 · 빛 번짐) · `UI-List.md`(목록 · 그림 자리 · 피벗 · 스크롤).

| 폴더 · 파일 | 무엇 |
|---|---|
| `Kit.uss` | 요소의 클래스와 맨 위 테마 변수(`--kit-…` — 역할마다의 색 · 모서리). 요소는 역할 변수만 쓴다 |
| `Code/*.cs.txt` | `KitPanel` 패널 · `KitLine` 선(+ `KitRule` 나누는 선 · `KitSpark` 별) · `KitFade` 그라데이션 · `KitBlur` 블러 · `KitLight` · `KitGlow` 빛(HDR 발광과 블룸) · `KitHalo` 그림자 두른 글 · `KitGauge` 슬라이더 · `KitSlash` 베기 · `KitIcon` 임시 아이콘 · `KitMask` 가장자리 마스크 · `KitScroll` 스크롤 · `KitPicture` 피벗으로 맞추는 그림 프레임 · `KitTip` 툴팁 · `KitRow` 줄 · `KitTabs` 하나 고르기 · `KitFrame` 목록 칸 · `KitSlot` 자리 칸(스킬 · 핫키 — 쿨타임) · `KitGraph` 트리 그래프 · `KitMap` 타일 지도(+ `KitMapCover` 가 보지 않은 곳의 덮개) — 서로 부르므로 모두 들인다 |
| `Resources/KitBrush.shader` | 붓터치 블러의 셰이더. 프로젝트의 `UI/Kit/Resources/`에 넣는다(`KitBlur`가 이름으로 읽는다) |
| `Resources/KitMask.shader` | 가장자리 마스크의 셰이더. 같은 폴더에 넣는다(`KitMask`가 이름으로 읽는다) |
| `Resources/KitLight.shader` · `KitLightOver.shader` | 빛의 셰이더(HDR 발광 · 블룸 · 화면에 더하기). 같은 폴더에 넣는다(`KitLight`가 이름으로 읽는다) |
| `Resources/KitMap.shader` | 타일 지도의 셰이더. 같은 폴더에 넣는다(`KitMap`이 이름으로 읽는다) |
| `Rules/PicturePivotData.cs.txt` | DB 종류 '그림 피벗'. 프로젝트의 규칙 코드 폴더에 넣는다(`KitPicture`가 읽는다) |
| `Preview.uxml` | 미리보기 판 — 고르는 동안 후보를 놓고 찍는 자리. 정해지면 비운다 |

키트는 전부 화면 UI(UI Toolkit)다 — 장면이 2D든 3D든 같게 놓인다. GBible 기법 · 틀이 무엇(화면 UI · 2D · 3D)에 닿는지는 `../../Modules/View-Scenes.md` 9절.
