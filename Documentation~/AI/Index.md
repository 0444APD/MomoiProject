# GBible 목차 (늘 읽는다)

GBible(MomoiProject)로 Unity 게임을 만든다. 기획 · 만드는 방향 · 리소스 · 대사 · 레벨 배치는 개발자가 정한다. 로직 · DB 항목(레벨까지) · 화면 · 테스트 도구는 개발자의 말을 받아 AI가 만든다. 개발자는 에디터에서 읽고 · 값을 바꾸고 · 테스트한다.

[필수] 늘 지킬 것:

- **세션을 시작하면** `Start/Common.md`를 끝까지 읽고 그 1절을 한다. 그다음 아래 표에서 **지금 하는 일의 문서만** 읽는다.
- **추론은 해도 되지만 확정이 아니다.** 정하지 않은 것을 정해진 것처럼 쓰지 않는다. 뼈대에 닿거나 되돌리기 어려운 것은 멈추고 개발자와 상의해 확정받는다(`Start/Common.md` 2절).
- **새 프로젝트를 시작하자고 하면** 다른 세션 · 프로젝트의 기억을 쓰지 않는다(`Start/Flow.md` 1절).
- **개발자가 읽는 문서는 따로 없다.** 쓰는 법과 개발자가 할 일은 AI가 직접 설명한다(`Work/Explain.md`).

**읽는 법**: '끝까지'라고 적힌 문서만 끝까지 읽는다. 그 밖의 문서는 제목(`grep -n '^##' 파일`)을 보고 1절과 쓸 절만 읽는다. 이 세션에서 읽은 것은 다시 읽지 않는다. `[필수]`는 예외 없이 지키고, 표시 없는 줄은 기본이다(더 맞는 방법이 있으면 다르게 하고 이유를 보고한다).

| 지금 하는 일 | 읽을 문서 |
|---|---|
| 새 프로젝트를 시작함 · 단계를 넘어감 | `Start/Flow.md` |
| 단계 0(흡수)에서 자료 · 기획서를 받거나 아이디어를 들음 | `Start/Absorb.md`(끝까지) |
| 단계 1(시스템층)을 만듦 | `Start/Systems.md`(끝까지) |
| 단계 2(UI · 샘플)를 만듦 | `Start/ScreensSamples.md`(끝까지) |
| 콘텐츠를 더함(하나든 목록이든) · 레벨(개발자가 짤 편집 창도) · 연출 · 다듬는 기간 · 출시 | `Maintain/Requests.md` 0절과 그 절 하나 |
| 기획 변경 · 새 시스템 · 새 기믹("이것도 되게") · 하던 프로젝트를 새 기획으로 | `Maintain/Changes.md` |
| 옮기기 · 이름 바꾸기 · 지우기 · 리소스 받기 · 에러 고치기 · 시험할 자리 · 임시 더미 | `Work/Guideline.md`(끝까지) |
| 숫자를 바꿈 · 이상한 값을 찾음 | `Work/Balance.md` |
| 개발자가 쓰는 법을 물음 · 손으로 할 일이나 처음 쓰는 기능을 넘김 | `Work/Explain.md` |
| 코드 · DB 항목을 만들거나 고침(값만 바꾸거나 그림 · 소리만 넣는 일은 위의 그 줄로 끝난다) | `Modules/Core.md`(끝까지) → 그 앞의 표에서 하는 일의 것 |
| 화면을 만들거나 고침 | `Modules/UI-Design.md`(끝까지) → 그 0절의 표에서 화면에 쓸 것 |
| 3D 배경 위에 2D 스프라이트를 세우는 필드(지형 · 물 · 전장의 안개 · 그림자 · 투과) | `Modules/Field-3D.md` |
| 멀티플레이 프로젝트(열어 두기로 한 것도) | 단계 1 전에 `Modules/Multiplayer.md` 앞의 '읽을 것' |
| 통합 모니터에 보일 수치 · 객체 · 명령을 넣거나 고침(새 시스템을 만들 때마다) | `Modules/Hub-Board.md` 1~5절, DB 칸이면 6절. 켜서 볼 때 7절 |
| 질문 블럭을 올림 / 통합 모니터에서 온 말(`[붙임: …]` · `[통합 모니터 #…]`)을 받음 | `Modules/Hub.md` 1절 / 3절 |
| 개발자에게 보이는 이름을 지음 | `Modules/Naming.md` 1 · 6절과 그 종류의 절 |
| GBible 새 버전 받기 / 없는 기능이 필요함 / 깃 관계자가 고치라고 함 / 메뉴얼 고치기 | `Maintain/GBibleUpdate.md` 2 / 3 / 4 · 5 / 6절 |
| GBible 자체를 고침(라이브러리 개발) | 패키지 `HANDOVER.md` → `Maintain/LibraryDev.md` |

모듈 문서(`Modules/`) — 무엇으로 만들지 모르면 `Core-Map`에서 낱말로 찾는다:

- 뼈대: `Core`(공통 규칙) · `Core-Rules`(규칙 코드) · `Core-View`(화면 · 씬 코드) · `Core-Map`(하고 싶은 일 → 쓸 것) · `Gimmicks`(메인 룰) · `Gimmicks-List`(효과 → 부품) · `Naming`(이름) · `Setup`(설치 · 시작 설정)
- 규칙: `Data` · `Actions-Time` · `Triggers-Outcomes` · `Progress-Balance` · `Stats-Abilities` · `Statuses-Choices` · `Custom-Features` · `Save-Settings` · `Grid-Placement`
- 화면: `UI-Design`(대전제) · `UI-Code` · `UI-Kit` · `UI-Kit-Basics` · `-Gauge` · `-Backdrop` · `-Shape` · `-Board`(트리 그래프 · 미니맵) · `UI-List` · `UI-Hud` · `UI-Check` · `UI-Screens` · `View-Scenes` · `Field-3D` · `Text` · `Dialogue`(+ 확장 `Dialogue-Extend`) · `Inventory` · `Audio`
- 도구 · 온라인: `Testing-Assets`(켜서 확인 · 규칙 테스트 · 리소스) · `DB-Editor` · `Hub`(통합 모니터) · `Hub-Board` · `Multiplayer` · `Steam`

경로는 이 파일이 있는 폴더(`Documentation~/AI/`) 기준이다. 템플릿은 `Templates/`(명세서 · 결정 기록 양식 · 선택 요소 `Elements/` · UI 키트 `UI/` · 3D 필드 키트 `Field3D/` · 대화 화면 `Dialogue/`).
