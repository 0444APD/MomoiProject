# Core — 코드 · DB 작업의 공통 규칙

코드나 DB 항목을 만들거나 고칠 때 세션에 한 번 끝까지 읽는다. 그다음은 하는 일의 것만 읽는다.

| 하는 일 | 읽을 것 |
|---|---|
| 데이터 클래스 · 행동 · 규칙 함수 · Block · `[BindTo]` · DB 종류의 코드 | `Modules/Core-Rules.md`(새로 만들면 끝까지, 고치기만 하면 1절과 그 절) |
| DB 항목을 만들고 · 고치고 · 지우기 | `Modules/DB-Editor.md` 1 · 5절(ID를 바꾸거나 지우면 6절도) |
| 화면 코드 · 씬 코드 · 입력 · 카메라 | `Modules/Core-View.md`(끝까지). 화면의 모양은 `Modules/UI-Design.md` |
| 규칙 테스트 · 플레이 확인 · 테스트 명령과 상황 | `Modules/Testing-Assets.md` 1절과 그 일의 절 |
| 무엇으로 만들지 찾기 · 이미 있는 Block · DB 종류 · 정해진 숫자 | `Modules/Core-Map.md`에서 낱말로 찾는다 |

기능 하나의 API와 함정은 그 기능의 모듈 문서에 있다. 처음 쓸 때 1절(핵심 규칙)과 쓰는 절을 읽는다.

**규칙의 세기**: `[필수]` = 예외 없이 지킨다(어겨야 할 것 같으면 만들기 전에 묻는다). 표시 없음 = 기본(더 맞는 방법이 있으면 다르게 하고 보고한다). 예시(`예:` · 코드 블록 · 표의 예 칸)의 이름 · 모양 · 값은 프로젝트에 맞게 바꾸되 GBible API의 이름 · 서명 · 호출 차례는 그대로 쓴다.

## 1. 규칙 모음

먼저 세 가지(넘어야 하면 먼저 사람에게 말한다):
1. 틀리지 않고, 되돌아가지 않고, 예외가 생기지 않는다. 틀에 맞지 않는 것은 예외 코드로 덧붙이지 않고 틀을 고친다. 감싸는 형식·고유 문법은 피한다(어트리뷰트는 괜찮다).
2. 모든 게임 상태 변경은 행동(Action)으로 — 그래야 Undo·저장·리플레이·멀티가 따라온다.
3. 실행 중 리플렉션 금지(게임이 켜질 때의 무거운 준비는 괜찮다).

**데이터 바꾸기**
- [필수] 플레이어 데이터는 행동의 `Run`과 그 안에서 부르는 규칙 함수·Block·결과·`[BindTo]`에서만 바꾼다. 화면·씬 코드·코루틴·`Update`·이벤트를 받는 함수·연출 코드에서 바꾸지 않는다. 개발용 명령도 DB › 개발 명령이나 행동으로.
- [필수] 행동 안에서 기다리지 않는다(코루틴·`await`). 나중의 일은 상태 효과·예약에, 고른 뒤의 일은 `Game.Ask`의 이어서 할 행동에 쓴다.
- [필수] 게임 값을 static 변수·상태를 든 매니저 싱글턴·MonoBehaviour 필드에 두지 않는다. 씬 사이에도 static으로 넘기지 않는다 — 플레이어 데이터에 둔다.
- [필수] 세션은 받은 것을 쓴다(행동·Block의 `Game`, 컨텍스트 `c.Game`, 등록 함수의 `session`). Block·결과·`[BindTo]`·등록 함수·`Bootstrap.RegisterRules`에서 `GBibleRuntime.Game`·`GBibleRuntime.Session`을 쓰지 않는다.
- [필수] 원본(DB 항목·인스턴스)은 게임 중에 고치지 않는다. 라이브러리 키(`$statuses`·`$schedule`·`$choices`·`$world`·`stat:<ID>`·`achievement:<ID>`)를 직접 고치지 않는다.

**숫자·참조는 에디터에**
- [필수] 만드는 것은 모두 개발자가 에디터에서 읽고, 숫자·참조를 바꾸고, 시험할 수 있는 모양이어야 한다(`Modules/Core-Rules.md` 6절 · `Modules/Testing-Assets.md` 3절).
- [필수] 개발자가 바꿀 숫자(체력·피해·비용·확률·보상·성장·시간, 화면 쪽 튜닝 숫자까지)는 코드에 적지 않는다 — DB › 밸런싱 값·DB 칸·인스턴스 필드에 둔다. 코드에는 규칙 자체의 상수(덱 섞기 방식)만.
- [필수] 다른 DB 항목의 ID를 담는 `string`·`List<string>` 칸(원본·판 데이터 모두)에는 `[DataRef(typeof(종류))]`를 붙인다.
- [필수] `[BindTo]` 코드는 DB에서 이름·설명만 보이므로 그 안의 숫자는 그 항목의 칸이나 밸런싱 값에서 읽는다.

**파일·DB**
- [필수] GBible 라이브러리(`Packages/com.momoi.gbible`) 코드를 고치지 않는다. 범용 기능이 필요하면 혼자 고치지 않고 `Docs/GBibleRequests.md`에 적어 알린다(프로젝트 코드로 우회할 수 있으면 우회하고 보고). 예외: 깃 관계자가 대화로 GBible 업데이트를 말한 때(`Maintain/GBibleUpdate.md`).
- [필수] 생성 파일 `GameIds.cs`를 고치지 않는다(DB를 저장하면 다시 만들어진다). DB 에셋 파일(.asset)을 텍스트로 쓰지 않는다 — DB 반영 스크립트로 만든다(`Modules/DB-Editor.md` 5절).
- [필수] 밖에서 온 리소스와 게임 씬은 `Assets/Dev/` 아래에 둔다(리소스의 자리와 이름은 `Work/Guideline.md` 3절, 씬은 `Scenes`). 리소스는 AI가 받아 정리하고 잇는다 — 개발자에게 `Assets/` 아래의 경로를 묻거나 시키지 않는다(`Modules/Testing-Assets.md` 7절).

**개발자 몫·묻는 것**
- [필수] 씬의 레벨 배치(무엇을 어디 놓나)·대사·다이얼로그 그래프·에셋은 개발자 몫이다. AI는 데이터 모양과 연결을 만들고 직접 채우지 않는다(짚어서 시킨 물체는 놓는다, `Modules/Testing-Assets.md` 7-4). DB 항목은 레벨까지 모두 요청을 받아 AI가 만들고, 개발자는 값만 바꾼다. 게임 씬은 처음 한 번 빈 씬으로 만든 뒤에는 요청받을 때만 바꾸고, 레벨이 아닌 시스템 오브젝트(판 그리기·끌기 입력·카메라)도 씬 파일에 놓지 않는다(`Modules/Core-View.md` 1절).
- [필수] 만들기 전에 묻는다: 패키지 들이기(내려받기 — Input System·Steamworks.NET·Cinemachine …) · 문법 밖 기믹(4절) · 기획 명세서와 코드가 다를 때(코드를 맞추거나 묻는다 — 몰래 바꾸지 않는다) · 세이브 칸이 여럿일 때 어느 방식인지(`Modules/Save-Settings.md` 9절) · 인벤토리의 슬롯 수·겹치기·장비 슬롯·옮기는 법이 명세서에 없을 때(데이터 모양이라 뒤집기 비용이 크다).
- [필수] 부가 기능(현실 시간·게임 안 달력·칸 단위 맵·큰 수·되감기·시드 …)은 명세서 6절에 표시된 것만 붙인다.
- [필수] 이름을 새로 지을 때 `Modules/Naming.md` 6절 '바로잡은 이름' 표를 먼저 본다.
- [필수] 멀티이거나 멀티를 열어 두었으면(명세서 0절) 만들기 전에 `Modules/Multiplayer.md` 앞의 '읽을 것'을 읽고 처음부터 그대로 한다.

## 2. 무엇을 쓸지 고르는 순서

1. `Modules/Core-Map.md`에서 같은 일을 하는 기능을 먼저 찾아 쓴다(비슷한 것을 새로 만들지 않는다). 효과 문장은 `Modules/Gimmicks-List.md`의 갈래에 적힌 부품으로 만든다.
2. 없으면 이 순서로 만든다. 앞쪽일수록 개발자가 DB에서 읽고 값을 바꿀 수 있다.
   1. **DB Block 조합** — 트리거·조건·결과·효과·대상 Block을 DB 항목에서 조립(반영 스크립트로).
   2. **재사용 Block 하나 추가** — 효과·대상·조건·결과 클래스. 다른 항목도 쓸 수 있게 일반적으로.
   3. **그 항목 전용 `[BindTo]`** — 한 항목만의 특수한 결과. 같은 코드가 두 번째 항목에서도 필요해지면 그때 Block으로 올린다.
   4. **중간층 확장** — 규칙 함수·행동 직전 이벤트 필드·새 행동 직전 이벤트 자리.
- "가지고 있으면 발동"(유물·특성·장비 효과) = DB › 패시브 효과. "걸려 있는 동안·N턴 동안" = 상태 효과. 쿨다운 = 상태 효과 + 조건 '상태 효과 검사'. 프로젝트 DB 종류는 이것들로 안 될 때만 만든다.
- **선택 기능**(다이얼로그·인벤토리·입력·Steam)은 명세서 6절에 켠 것이면 AI가 켠다(`Modules/DB-Editor.md` 5-2 박자 0). 입력·Steam은 외부 패키지가 있어야 켜진다 — 들이기 전에 묻는다.
- **선택 요소**(상태 효과·패시브 효과·액티브 효과)의 DB 종류는 프로젝트가 템플릿에서 들여 가진다(`Modules/Stats-Abilities.md` 3절). 칸이 더 필요하면 그 클래스에 더한다.

## 3. 폴더·어셈블리·데이터와 코드

| 폴더 | 어셈블리 · 담는 것 |
|---|---|
| `Assets/MomoiProject/Code/Rules` | `MomoiProject.Rules` — 게임 규칙 전부: 데이터 클래스(RunState·Profile·원본 클래스) · 행동 · 규칙 함수 · 이벤트·행동 직전 이벤트 · Block · `[BindTo]` · 등록 함수. 키워드 그룹은 `Rules/Keywords/`(데이터 클래스와 같은 어셈블리여야 참조된다), 선택 요소는 `Rules/Elements/`, 재사용 Block(효과·대상·조건·결과)은 `Rules/Rules/<주제>Blocks.cs`(부르는 규칙 함수 옆) |
| `Assets/MomoiProject/Code/Client` | 화면·입력·연출·사운드(`Client/Screens`, `Client/Bootstrap.cs`). 규칙은 바꾸지 않고 행동만 보낸다 |
| `Assets/MomoiProject/Code/Editor` | 에디터 도구만(반영 스크립트 `Editor/Seeds/`) |
| `Assets/MomoiProject/Code/Tests` | 규칙 테스트(EditMode) — `MomoiProject.Tests`가 Rules·GBible.Core·GBible.Unity를 참조하고 Client는 참조하지 않는다. 에디터 전용이라 `#if UNITY_EDITOR` 멤버(`GameData.EditorAssignId`)도 쓴다 |

- 생성 파일 `GameIds.cs`의 자리는 플레이어 데이터 형식이 든 어셈블리 폴더의 `Generated/` — 시작 설정을 한 프로젝트는 `Assets/MomoiProject/Code/Rules/Generated/GameIds.cs`(형식이 Assembly-CSharp에 있으면 `Assets/MomoiProject/Generated/`).
- AI가 쓰는 것은 모두 `Assets/MomoiProject/` 아래다: 코드 `Code/` · 화면 `UI/` · 프리팹 `Prefabs/` · 테스트 씬 `Scenes/Test.unity` · 테스트 상황 `Data/Tests/`. `Assets` 바로 아래에 새 폴더를 만들지 않는다. 폴더·파일 이름은 영어다. 문서는 `Docs/`(명세서·결정 기록·`Source`).
- **데이터는 DB, 동작은 코드.** 같은 모양의 원본(카드·몬스터·아이템·스킬)은 코드에 클래스만 두고 하나하나는 DB › 인스턴스(또는 액티브 효과·상태 효과 같은 전용 종류)에서 만든다. 확률 표는 DB › 가중치 표, 플레이어에게 보일 글은 텍스트 표. 코드가 필요 없는 설정(세션 옵션·판 저장·씬 흐름·고정 틱·Steam)은 DB에서 정한다(코드로 같은 값을 정하지 않는다).
- **판 데이터에는 원본 ID와 바뀌는 값만**(`DeckCard { id, card, upgraded }`). 기준: "이 값이 판 중에 그 객체마다 따로 바뀔 수 있는가?" 아니면 원본에서 읽는다(복사하면 Sync·저장이 커지고, 스프라이트는 저장되지 않고, 원본을 고쳐도 반영되지 않는다). 다른 값으로 계산되는 값(합산 공격력)도 저장하지 않고 읽을 때 계산한다.
- **이름**은 `Modules/Naming.md`. DB ID는 코드에서 늘 `GameIds.종류.이름` 상수로 쓴다(오타가 컴파일에서 잡히고, ID가 바뀌면 고칠 곳이 드러난다).

## 4. 문법 밖 기믹

효과 문장을 네 부품(언제 · 누구에게 · 무엇을 · 안전장치)으로 쪼개는 법과 무엇이 문법 안인지는 `Modules/Stats-Abilities.md` 1절이다.

- [필수] 쪼개지지 않는 것은 만들기 전에 표시하고 묻는다: 무엇이 문법 밖인지, 어떻게 만들 수 있는지(화면 쪽·별도 시스템·근사), 각각의 비용. 명세서 5절에 답이 있으면 그것을 따른다.

## 5. 확인하는 길

AI는 Unity 창을 볼 수 없다. 개발자에게 묻기 전에 파일로 본다(문법은 `Modules/Testing-Assets.md` 2-1 규칙 테스트 · 2-2 플레이 · 2-7 에디터의 일).

- 규칙(행동 · 규칙 함수 · Block)을 만들거나 고치면 규칙 테스트를 하나 이상 두고, `Logs/MomoiProject/RunTests.request`를 만들어 돌린다 → `Logs/MomoiProject/TestResults.txt`.
- DB는 `Logs/MomoiProject/DbStatus.txt`가 "검증 통과"이고 '적용 전'이 남지 않았는지 본다. 컴파일 경고 · 반영 스크립트의 결과는 `Logs/Editor.log`.
- 화면을 만들거나 고치면 `Logs/MomoiProject/Play.request`로 켜서 찍은 그림을 본다.
- 단계 2 뒤에는 고친 것이 닿는 기능의 플레이 확인 묶음도 다시 돌린다(`Modules/Testing-Assets.md` 2-9).
- 응답을 끝낼 때 컴파일 검사 훅이 돈다. 오류가 나오면 고친 뒤 끝낸다(세 번 막힌 뒤에도 남으면 보고에 적는다).
