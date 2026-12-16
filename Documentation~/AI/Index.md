# GBible 목차 (늘 읽는다)

GBible(MomoiProject)로 Unity 게임을 만든다. 로직 · DB 항목 · 화면 · 테스트 도구는 AI가 코드와 DB 반영 스크립트로 만들고, 개발자는 에디터에서 읽고 · 숫자를 바꾸고 · 대사 그래프와 레벨을 만들고 · 리소스를 넣고 · 테스트한다. [필수] 세션을 시작하면 결정 기록 `Docs/Decisions.md`를 읽고(정한 것은 다시 묻지 않는다) GBible 버전을 확인한 뒤(`Maintain/GBibleUpdate.md` 2절), 아래 표에서 **지금 하는 일의 문서만** 읽는다. [필수] 기획은 넘겨짚지 않는다 — 자료 · 답에 없는 것은 추천을 붙여 묻고, 확정한 것은 바로 결정 기록에 적는다. [필수] 한 일 · 고친 것은 어디에도 적지 않는다 — 푸는 데 큰 비용이 든 문제만 `Docs/Troubles.md`에(`Start/Flow.md` 5절). [필수] 개발자가 `/think-momoi`를 직접 입력하면 늘 새 프로젝트다 — 다른 세션 · 프로젝트의 기억을 쓰지 않는다(`Start/Flow.md` 1절). 문서의 `[필수]`는 예외 없이 지키고, 표시 없는 줄은 기본이다(더 맞는 방법이 있으면 다르게 하고 이유를 보고한다). 질문 · 결정 기록 · 답의 양식은 모든 단계에서 `Start/Flow.md` 5~7절을 따른다.

| 지금 하는 일 | 읽을 문서 |
|---|---|
| 새 프로젝트(단계 0 흡수 → 1 시스템층 → 2 UI · 샘플) | `Start/Flow.md` → 단계마다 `Start/Absorb.md` · `Start/Systems.md` · `Start/ScreensSamples.md`. 명세서는 `Start/SpecGuide.md` |
| 단계 2 뒤의 요청(콘텐츠 · 레벨 · 연출 · 밸런싱 · 버그 · 출시) | `Maintain/Requests.md` |
| 기획 변경 · 새 기믹 | `Maintain/Changes.md` |
| GBible 업데이트 받기 · 수정 요청 · 깃 관계자의 대화 업데이트 | `Maintain/GBibleUpdate.md` |
| GBible 자체를 고침(라이브러리 개발) | 패키지 `HANDOVER.md` → `Maintain/LibraryDev.md` |
| 코드 · DB 항목을 만들거나 고침 | `Modules/Core.md`를 세션에 한 번 끝까지 → 쓰는 기능의 모듈 문서(그 기능을 처음 쓸 때) |
| 화면을 만들거나 고침 | `Modules/UI-Design.md` |
| 3D 배경 위에 2D 스프라이트를 세우는 필드(지형 · 물 · 전장의 안개 · 그림자 · 투과) | `Modules/Field-3D.md` |
| 개발자에게 보이는 이름을 지음 | `Modules/Naming.md` |
| 멀티플레이 프로젝트 | 단계 1 전에 `Modules/Multiplayer.md` |

모듈 문서(`Modules/`) — 무엇이 어느 문서에 있는지는 `Core.md` 2절 지도:

- 뼈대: `Core`(공통 규칙 · 지도) · `Naming`(이름) · `Gimmicks`(기믹 갈래 · 메인 룰) · `Setup`(설치 · 시작 설정)
- 규칙: `Data` · `Actions-Time` · `Triggers-Outcomes` · `Progress-Balance` · `Stats-Abilities` · `Statuses-Choices` · `Custom-Features` · `Save-Settings` · `Grid-Placement`
- 화면: `UI-Design` · `UI-Screens` · `View-Scenes` · `Field-3D` · `Text` · `Dialogue`(+ 확장 `Dialogue-Extend`) · `Inventory` · `Audio`
- 도구 · 온라인: `DB-Editor` · `Testing-Assets` · `Multiplayer` · `Steam`

경로는 이 파일이 있는 폴더(`Documentation~/AI/`) 기준이다. 템플릿은 `Templates/`(명세서 · 결정 기록 양식 · 선택 요소 `Elements/` · UI 키트 `UI/` · 3D 필드 키트 `Field3D/` · 대화 화면 `Dialogue/`).
