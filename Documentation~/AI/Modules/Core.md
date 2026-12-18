# Core — 코드 작업의 공통 규칙

코드·DB 항목을 만들거나 고치는 모든 작업의 공통 규칙과 지도다. 코드 작업을 시작할 때 세션에 한 번 끝까지 읽는다. 기능 하나의 API·조리법은 2절 지도가 가리키는 모듈 문서에 있다(그 기능을 처음 쓸 때 읽는다). 코드와 DB 항목은 AI가 만들고, 개발자는 에디터(DB·모니터)에서 읽고 밸런싱 값을 바꾸고 테스트한다.

**규칙의 세기**: `[필수]` = 예외 없이 지킨다(어겨야 할 것 같으면 만들기 전에 묻는다). 표시 없음 = 기본(더 맞는 방법이 있으면 다르게 하고 보고한다). 예시(`예:`·코드 블록·표의 예 칸)의 이름·모양·값은 프로젝트에 맞게 바꾸되 GBible API 이름·서명·호출 차례는 그대로 쓴다. `Modules/UI-Design.md`는 문법 절만 기술 규칙이고 디자인 전제는 권장이다.

## 1. [필수] 규칙 모음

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

**데이터 모양**
- [필수] 데이터 클래스는 그 클래스·부모·안쪽 클래스·리스트 요소 클래스까지 모두 `[Serializable]`. 이벤트는 `[GameEvent]`, 행동 직전 이벤트는 `[Intent]`.
- [필수] 컬렉션은 `List<T>`·`T[]`·`Dictionary<K, V>`(키는 글자·정수·enum)만. `HashSet`·`Queue`·`Stack`·`LinkedList`·중첩 컬렉션(`List<List<int>>`)·`float` 키는 쓰지 않는다. 플레이어 데이터 하나의 값은 클래스다(값 자체가 `List<T>`면 클래스로 감싼다). `List<T>`·`Dictionary`를 상속하지 않는다(`class Deck : List<Card>` 대신 `List<Card> cards` 필드).
- [필수] 컬렉션 인스턴스는 한 곳에서만 가리킨다(나눠 줄 때는 `new List<T>(원본)`). 다른 플레이어 데이터 키의 객체는 id로 가리킨다 — 두 키가 같은 객체를 동시에 가리키게 두지 않는다(옮기기는 된다, 6-5).
- [필수] 플레이어 데이터에 에셋(스프라이트·프리팹·ScriptableObject) 참조를 넣지 않고 DB ID를 넣는다.
- [필수] 행동 필드에 Unity 객체·델리게이트·데이터 밖 객체를 넣지 않는다. 대상은 데이터 안의 id 있는 객체, DB 원본은 원본 ID 글자다.
- [필수] 주고받는 클래스(데이터·행동·이벤트)에 `#if UNITY_EDITOR` 필드를 두지 않는다(에디터와 빌드의 필드 차례가 달라 읽기가 어긋난다). 이벤트는 클래스로 만든다(구조체 이벤트도 쏠 수는 있지만 멀티에서 클라이언트에 보낼 수 없다).
- [필수] 텍스트 인자는 `Texts.Get("키", ("gold", 10))` 꼴, 이벤트는 `new X { … }`로 만든다. 익명 객체(`new { gold = 10 }`)·`Activator.CreateInstance`·`PublishObject`는 리플렉션이다(도구·콘솔 명령에서만).

**규칙 코드(Rules 어셈블리)**
- [필수] 씬·실행 API(MonoBehaviour·GameObject·씬·`Time`·`Input`·`Physics`·`UnityEngine.Random`)를 쓰지 않는다. 데이터에 쓰는 Unity 형식(`GameData`·`Sprite` 칸·`[SerializeField]`)은 된다. 서버·테스트에서도 같은 코드가 돈다.
- [필수] 규칙 난수는 행동 안에서 `Game.Random("흐름 이름")`만 쓴다(확률은 `Game.Chance`). 행동 밖에서 `Game.Random`·`Game.Roll`을 부르지 않는다. 연출 난수는 거꾸로 `UnityEngine.Random`이다(`Game.Random`을 쓰면 Undo가 연출 소비까지 되감아 규칙 결과가 달라진다).
- [필수] 현실 시각은 `Game.Now`·`Game.Day(초기화 시각)`·`Game.Week()`, 게임 시간은 `session.Clock`. `DateTime.Now`·`Time.time`은 규칙에 쓰지 않는다. 쿨다운 시각도 `session.Clock.Time` 기준으로 적는다(되감을 때 함께 돌아간다).

**숫자·참조는 에디터에**
- [필수] 개발자가 바꿀 숫자(체력·피해·비용·확률·보상·성장·시간, 화면 쪽 튜닝 숫자까지)는 코드에 적지 않는다 — DB › 밸런싱 값·DB 칸·인스턴스 필드에 둔다. 코드에는 규칙 자체의 상수(덱 섞기 방식)만.
- [필수] 다른 DB 항목의 ID를 담는 `string`·`List<string>` 칸(원본·판 데이터 모두)에는 `[DataRef(typeof(종류))]`를 붙인다.
- [필수] `[BindTo]` 코드는 DB에서 이름·설명만 보이므로 그 안의 숫자는 그 항목의 칸이나 밸런싱 값에서 읽는다.

**파일·DB**
- [필수] GBible 라이브러리(`Packages/com.momoi.gbible`) 코드를 고치지 않는다. 범용 기능이 필요하면 혼자 고치지 않고 `Docs/GBibleRequests.md`에 적어 알린다(프로젝트 코드로 우회할 수 있으면 우회하고 보고). 예외: 깃 관계자가 대화로 GBible 업데이트를 말한 때(`Maintain/GBibleUpdate.md`).
- [필수] 생성 파일 `GameIds.cs`를 고치지 않는다(DB를 저장하면 다시 만들어진다).
- [필수] DB 에셋 파일(.asset)을 텍스트로 쓰지 않는다 — DB 반영 스크립트로 만든다(10절).
- [필수] 반영 스크립트는 이미 있는 항목을 건너뛴다(밸런싱 값은 비어 있는 칸만 채운다). Bootstrap 칸은 지금 값이 기본값일 때만 넣는다(10절).
- [필수] `Assets/Dev`는 개발자 폴더다(안의 폴더 = DB 'Dev' 탭). 요청받을 때만 만들거나 바꾼다. 예외: 넣을 에셋 자리(`Assets/Dev/Art`·`Dev/Audio`·`Dev/Fonts` …). 게임 씬은 `Assets/Dev/Scenes`에 둔다.
- [필수] 코드로 거는 규칙 등록은 `Bootstrap.RegisterRules`에 둔다(9절).

**개발자 몫·묻는 것**
- [필수] 레벨 배치(씬에 무엇을 어디 놓나)·대사·다이얼로그 그래프·에셋은 개발자 몫이다. AI는 데이터 모양과 연결을 만들고 직접 채우지 않는다(예시는 하나 — 그 밖에는 요청받을 때). 레벨이 아닌 시스템 오브젝트(판 그리기·끌기 입력·카메라)도 씬 파일에 놓지 않는다(8절).
- [필수] 만들기 전에 묻는다: 패키지 들이기(내려받기 — Input System·Steamworks.NET·Cinemachine …) · 문법 밖 기믹(13절) · 기획 명세서와 코드가 다를 때(코드를 맞추거나 묻는다 — 몰래 바꾸지 않는다) · 세이브 칸이 여럿일 때 어느 방식인지(14절) · 인벤토리의 슬롯 수·겹치기·장비 슬롯·옮기는 법이 명세서에 없을 때(데이터 모양이라 뒤집기 비용이 크다).
- [필수] 명세서 "문법에 안 맞는 기믹" 칸의 답을 따른다. 부가 기능(현실 시간·게임 안 달력·칸 단위 맵·큰 수·되감기·시드 …)은 명세서 6절에 표시된 것만 붙인다.
- [필수] 세션마다 결정 기록 `Docs/Decisions.md`를 먼저 읽는다(질문·결정 기록 규칙은 `Start/Flow.md`).
- [필수] 이름을 새로 지을 때 `Modules/Naming.md` 6절 '바로잡은 이름' 표를 먼저 본다.
- [필수] 멀티(명세서 0절 '있음')면 `Modules/Multiplayer.md`를 끝까지 읽고 처음부터 그대로 한다(14절).
- [필수] 에디터가 모달 창에서 멈추면 창 내용을 읽어 알리고 단추는 대신 고르지 않는다(고른다면 아무것도 바꾸지 않는 '취소'만 — 보고한다).
- 보고는 `Start/Flow.md`의 답의 양식으로 하고, 기획 명세서와 달라진 점을 알린다.

## 2. 지도 — 하고 싶은 일 → 쓸 것 → 문서

문서는 `Modules/` 아래 이름이다. 여기 없는 것을 새로 만들기 전에 4절 순서를 따른다. 기능·Block·메뉴·행동 직전 이벤트 이름은 DB·화면에 보이는 그대로이고, 보고할 때도 이 이름을 쓴다.

### 2-1. 데이터·행동·시간

| 하고 싶은 일 | 쓸 것 | 문서 |
|---|---|---|
| 게임 중 바뀌는 값(판·프로필) | `[Serializable]` 클래스 + DB › 플레이어 데이터(`run` = 판, `profile` = 프로필) · `Game.Data().Run` | Data |
| 값 바꾸기 · Undo · "이번 턴 처음으로" | 행동 안에서 필드를 그냥 고친다 · `session.Undo()` · `HistoryMark`·`UndoTo` | Actions-Time |
| 플레이어 입력 하나 | `GameAction` + `Game.Do`(6-2) | Actions-Time |
| id로 찾기 · 새 id | `Game.Find<T>`·`All<T>(키)` · `Game.NewId`·`NewIds` | Data |
| 판 ↔ 프로필로 객체 옮기기 | 한 행동에서 빼고 넣는다(6-5) · 새 개체면 `CopyInstance` + `NewId` | Data |
| 규칙에서 DB 항목의 칸 읽기 | `Game.Entry<T>(id)`·`Entries<T>()` | Data |
| 행동이 끝나기 직전 재계산(시야·합계) | `session.Actions.Committing` | Actions-Time |
| 결정론 난수 · N% 확률 | `Game.Random("흐름")` · `Game.Chance`·조건 '확률' | Actions-Time |
| 일시정지·배속·게임 시계 | `GameTime.Pause`·`SetSpeed` · `session.Clock` | Actions-Time |
| 실시간 게임의 같은 시간 규칙 | Bootstrap '초당 틱 수' → `session.Ticked`·`TickAlpha` | Actions-Time |
| 예상 피해 · "낼 수 없음" 이유 | `Game.Preview`·`Game.CanDo` | Actions-Time |
| 물리·충돌·투사체·미니게임 판정 | 판정 보고 행동(6-6) | Actions-Time |
| 현실 시각(오프라인 보상·스태미나·일일 초기화) | `Game.Now`·`Game.Day` · 정산은 `GBibleRuntime.RunLoaded`·새 판 행동에서 | Actions-Time |
| 시드 입력 · 일일 도전 | `GBibleRuntime.NewRun(session, RandomStreams.SeedOf(글자))` | Actions-Time |
| 수치 수십 개를 시트로 한꺼번에 | DB 목록의 CSV 가져오기 | Actions-Time |
| 판 이어 하기·저장·새 판 | Bootstrap '판 저장' · `GBibleRuntime.NewRun`·`StartNewRun`(행동 밖) | Save-Settings |
| 출시 뒤 저장 구조 변경 | DB › 개발 › 저장 변환 · `options.Migrations` | Save-Settings |
| 세이브 슬롯 1·2·3 | `GBibleRuntime.UseSlot` · Bootstrap '세이브 슬롯이 프로필을 함께 씀' | Save-Settings |
| 판 밖의 일(로비·상점·일일 임무) | 판 밖의 행동이 프로필을 바꾼다 + '프로필도 행동마다 저장'(멀티는 서버 — Multiplayer) | Save-Settings |
| 설정(음량·언어·화면) · 키 바꾸기 | DB › 설정 + `GameSettings` · 선택 기능 입력 `GameInput` | Save-Settings |
| 게임 안 달력·시각 | 판 데이터에 날짜·시각, 하루 넘김 행동이 이벤트를 쏜다 | Data |

### 2-2. 규칙·효과

| 하고 싶은 일 | 쓸 것 | 문서 |
|---|---|---|
| 일이 일어났다고 알리기 | `[GameEvent]` + `Game.Events.Publish` · 받기 `Subscribe`(규칙)·`SubscribeAfterAction`(연출) | Triggers-Outcomes |
| 언제 → 무엇을(효과 조립) · 조건 | 트리거 → 결과 · 조건 Block · `SimpleCondition` | Triggers-Outcomes |
| 그 항목만의 결과 | `[BindTo]` 함수 · `Reward` 클래스 | Triggers-Outcomes |
| 대상의 숫자 필드 바꾸기(배수 +1·카운터 −1) | 효과 '필드 바꾸기' | Triggers-Outcomes |
| 딕셔너리 항목·목록의 id 요소 가리키기 | 필드 경로 `stock[potion]`·`units[hero].hp` | Triggers-Outcomes |
| 핵심 동사(피해·회복·이동 …) | 규칙 함수 + 행동 직전 이벤트 `Game.Intercept`(6-3) | Stats-Abilities |
| "받는 피해 −5"·막기·두 배·대신 맞기·빚 | 트리거 '행동 직전 이벤트 받기' + 결과 '행동 직전 이벤트 고치기' · 값 틀 `{user}`·`{stacks}`·`{event:경로}` … | Stats-Abilities |
| 스탯과 보정 | 숫자 필드 + `Game.Attribute` · 장비·유물은 패시브 효과 '가진 동안 스탯 보정' · 버프는 상태 효과 | Stats-Abilities |
| 비용 내기 | `Game.Pay`·`TryPay`·`CanPay` · 결과 '비용 내기' | Stats-Abilities |
| 스킬·아이템 쓰기 · 되는 조각만 쓰기 · 한 번 더 발동 | 액티브 효과·사용 기능 → `Game.Use`·`TryUse`·`CanUse` · '사용'의 `times` | Stats-Abilities |
| 효과 수치 2배(Lumin·Critical) | 행동 직전 이벤트 '효과 배율' · 프로젝트 Block은 `Use.Context.Power`를 곱한다 | Stats-Abilities |
| 대상 고르기(가장 약한 적·무작위 2·때린 쪽) | 기본 대상 Block · `TargetSelector<T>` | Stats-Abilities |
| 독·화상·보호막(중첩·지속) · 쿨다운 · 정화 | DB › 상태 효과 · `Game.ApplyStatus` · 행동 직전 이벤트 '상태 효과 걸기' | Statuses-Choices |
| "3턴 뒤 폭발"·"2초 뒤" | 상태 효과의 끝날 때 결과 · `Game.ScheduleAfter`·`ScheduleOn` | Statuses-Choices |
| 플레이어가 고르기("1장 버리기") | `Game.Ask` + `[Chosen]` · 결과 '선택 요구' | Statuses-Choices |
| 가지고 있으면 발동(유물·특성·장비 효과) | DB › 패시브 효과 · `Game.Owned` | Custom-Features |
| 놓인 순서대로 · 가진 동안 +N · N초마다 · 순간마다 다른 결과 | 패시브 효과 `perElement`·`modifiers`·`pulse`·`rules` | Custom-Features |
| 패시브 효과로 안 되는 "언제 → 보상" 종류(퀘스트·일일 미션) | `[Database]` `GameData` + 감시 등록(9절) | Custom-Features |
| 자리(옆 칸·같은 줄·맞은편·석판 무늬) · 빌려 쓰기 | `Placement` · 대상 '자리로 고르기'·조건 '자리 검사' · 결과 '빌려 쓰기' | Grid-Placement |
| 칸 단위 맵 · 길찾기 · 시야 · 1e308을 넘는 수 | `Grid` · `BigNumber` | Grid-Placement |
| 열린 상자·잡은 보스·스위치 | `Game.SetWorld` · 컴포넌트 '월드 상태 연결' | View-Scenes |
| n턴 되돌리기 기믹 | `Game.MarkRewind`·`Rewind` | Multiplayer |
| 효과 문장을 갈래로 쪼개기 | 기믹 갈래 → 부품 | Gimmicks |

### 2-3. 콘텐츠·숫자·뽑기

| 하고 싶은 일 | 쓸 것 | 문서 |
|---|---|---|
| 같은 모양의 원본 여러 개(카드·몬스터·아이템) | 원본 클래스 + DB › 인스턴스 · `CopyInstance`·`InstancesOf<T>` | Data |
| 등급·속성·태그 | `[KeywordGroup]` + `[Keyword(typeof(그룹))]` | Data |
| 칸 숨기기 · 조건부로 보이기 | `[Hide]`·`[ShowIf]` | Data |
| 개발자가 고칠 숫자 · 층마다 오르는 값 | DB › 밸런싱 값 → `Game.Balance(id[, 단계])` · `BalanceSum`·`BalanceCount` | Progress-Balance |
| 드롭·보상·조우 · 천장 · 확률 공개 | DB › 가중치 표 → `Game.Roll` · '가중치 표에서 주기·고르기' · `session.Tables.Chances` | Progress-Balance |
| 보상 후보 +1 · 다시 뽑기 | `countBonus` · `Game.RerollChoice`·`CancelChoice` · `GameScreens.Reroll` | Progress-Balance |
| 플레이어에게 보일 실패 | `throw Game.Fail(키, 기본 문장, (이름, 값))`(6-4) | Progress-Balance |
| 한 번 달성 · 쌓는 숫자(처치 수) | DB › 도전과제 · DB › 로그 | Progress-Balance |
| AI가 DB 항목 만들기·고치기·지우기 | DB 반영 스크립트(10절) | DB-Editor |
| 필수 칸 · 스프라이트 틀 | 필드 규칙 · 스프라이트 틀 파일 | DB-Editor |
| 개발자가 추가·삭제하는 DB 종류(레벨·이벤트 표) | `[Database(…, DeveloperAuthored = true)]`(11절) | DB-Editor |

### 2-4. 화면·연출·글·소리

| 하고 싶은 일 | 쓸 것 | 문서 |
|---|---|---|
| 화면(HUD·상점·타이틀) | UXML + DB › 화면 + `[BindTo(GameIds.Screen.X)] : GameScreen` · `ScreenSetup.Ensure` | UI-Screens |
| 값을 보이기만 하는 칸 | UXML `binding-path`(`run:gold`·`run:gold@hud.gold`·`@hud.endTurn`) | UI-Screens |
| 버튼 → 행동 · 데이터 목록 → 칸 목록 | `OnClick` · `GameScreens.Do` · `List<T>`·`Item` | UI-Screens |
| 고르기 창·확인·설정·슬롯·일시정지·알림 | 기본 화면(새로 만들지 않는다) | UI-Screens |
| 시간에 따라 바뀌는 칸 · 연출을 UI 칸 위에 | `GameScreen.Tick` · `GameView.FindElement` + `GameScreens.Overlay` | UI-Screens |
| 화면 배치 · 레이아웃 · 디자인 · 글꼴 | UI 키트 · UI 가이드 규칙 | UI-Design |
| 씬 오브젝트 그리기(캐릭터·카드) | `GameView.Redraw`·`ViewList`·컴포넌트 '데이터 연결' | View-Scenes |
| 기법이 닿는 대상(화면 UI·2D·3D) · 2D와 3D를 섞은 장면 | 대상 표 | View-Scenes 9절 |
| 연출을 차례로 · 그동안 입력 막기 · 막지 않는 연출 | `SubscribeAfterAction` → `GameView.Present` · `GameView.Busy` · `GameView.Play` | View-Scenes |
| 씬 바꾸기 | 판 데이터의 씬 필드 + Bootstrap '씬 흐름' · `GameScenes.Transition` | View-Scenes |
| 3D 배경 위의 2D 스프라이트(탑다운 필드 — 지형 · 붓 자국 · 물 · 전장의 안개 · 그림자 · 투과) | 3D 필드 키트(프로젝트에 복사) · `FieldBuilder` | Field-3D |
| 플레이어에게 보일 글 · 번역 · 조사 | 텍스트 표 · `Texts.Get` · `GameLanguage.Set` | Text |
| 대사 · 선택 · 컷신 연출 · 이야기 흐름(지도) | 선택 기능 다이얼로그 — 스토리 지도 · 장면 그래프 · 씬 모니터 | Dialogue |
| 새 연출 노드 · 무대 층 · 선택지 방식 · 지도를 게임에 잇기 | `EffectNode` · `IStageLayer` · `IChoicePresenter` · `StoryLink` | Dialogue-Extend |
| 겹치는 가방 | 선택 기능 인벤토리(하나하나 다른 아이템은 8절) | Inventory |
| 소리 | `GameAudio.PlayBgm`·`PlaySfx` | Audio |
| 그림·소리 자리 · 넣을 것 목록 · 스파인 · 프리팹 | `AssetRequests` · 에셋 관리 · DB › 프리팹(8절) | Testing-Assets |

### 2-5. 시작·도구·테스트·온라인

| 하고 싶은 일 | 쓸 것 | 문서 |
|---|---|---|
| 새 프로젝트 준비(시작 설정·`GameIds`·세션 옵션·asmdef) | 시작 설정 · `Client/Bootstrap.cs` | Setup |
| 선택 기능 켜기 | `ProjectSettings/MomoiProject/Features.json`(10절 박자 0) | Setup |
| 플레이 중 값·기록 보기 · 이벤트 호출 | 모니터 | DB-Editor |
| 게임 씬 · 테스트 씬 · 테스트 상황 · 테스트 명령 · 자동 시뮬레이션 | `GameSceneSetup`·`TestSceneSetup`·`TestScenarios` · DB › 개발 명령(12절) | Testing-Assets |
| 꺼 둔 시간·날짜 넘김 시험 | 개발 명령 '시간 › 현실 시각 +1시간'(`TestClock`) | Testing-Assets |
| 규칙 테스트 · Unity에 테스트·플레이 요청 | `new GameSession(…)` · `RunTests.request`·`Play.request`(12절) | Testing-Assets |
| 멀티(시험 모드·직접 접속·친구 방·매칭큐) | `GameNet` | Multiplayer |
| Steam(도전과제·Cloud·친구 방) | 선택 기능 Steam · `GameSteam` | Steam |

### 2-6. 진행 문서 — 언제 무엇을

| 지금 하는 일 | 문서 |
|---|---|
| 새 프로젝트 — 단계 지도·질문 규칙·결정 기록·답의 양식 | `Start/Flow.md` |
| 기획 명세서의 칸 → GBible | `Start/SpecGuide.md` |
| 단계 1 시스템층 순서 | `Start/Systems.md`(박자는 10절) |
| 단계 2 화면 · 로직 샘플 · 넘겨주기 | `Start/ScreensSamples.md` |
| 콘텐츠·레벨 디자인·연출·밸런싱·출시 요청 | `Maintain/Requests.md` |
| 변경 요청 · 버그 재현 · 이름 바로잡기 | `Maintain/Changes.md` |
| GBible 버전 확인 · 수정 요청 · 메뉴얼을 고치라는 지시 | `Maintain/GBibleUpdate.md` |

### 2-7. DB 종류

| 사이드바 그룹 › 탭 | 형식 | 상수 | 문서 |
|---|---|---|---|
| 시작 파일 › Bootstrap | `GameDatabase`(항목이 아니라 DB 에셋의 값) | — | Setup |
| 요소 › 키워드 · 클래스 · 이벤트 | (코드 — 읽기 전용 목록) | — | Data · Triggers-Outcomes |
| 요소 › 플레이어 데이터 · 설정 · 로그 | `PlayerDataEntry` · `SettingData` · `StatData` | `GameIds.PlayerData`·`Setting`·`Stat` | Data · Save-Settings · Progress-Balance |
| 개발 › 화면 설정 · 도전과제 | `ScreenSettingsData`(하나만) · `AchievementData` | — · `GameIds.Achievement` | UI-Screens · Progress-Balance |
| DB › 액티브 효과 · 상태 효과 · 패시브 효과(선택 요소) | 프로젝트의 `AbilityData`·`StatusData`·`PassiveData`(규격 `IUsableData`·`IStatusData`·`IPassiveData`) | `GameIds.Ability`·`Status`·`Passive` | Stats-Abilities · Statuses-Choices · Custom-Features |
| DB › 밸런싱 값 · 가중치 표 | `BalanceData` · `WeightTableData` | `GameIds.Balance`·`WeightTable` | Progress-Balance |
| DB › 화면 · 인스턴스 · 프리팹 | `ScreenData` · `InstanceData` · `PrefabData` | `GameIds.Screen`·`Instance`·`Prefab` | UI-Screens · Data · Testing-Assets |
| (파일 — Dev) 스프라이트 틀 | `SpriteFrameData` | `GameIds.SpriteFrame` · `GameIds.SpriteSize.<틀>.<크기>` | DB-Editor |
| 데이터 › (프로젝트 종류) | `GameData` 상속 + `[Database]` | `GameIds.<이름>` | Custom-Features |
| 개발 › 개발 명령 · 저장 변환 · Steam | `DebugCommandData` · `SaveMigrationData` · `SteamData` | — | Testing-Assets · Save-Settings · Steam |
| 다이얼로그 시스템 › 이야기 설정 · 대화 배경 | `StorySettingsData` · `StoryBackgroundData`(선택 기능) | — | Dialogue |

- DB 항목이 적용되면 `GameIds.cs`가 다시 만들어지고, 상수는 그 뒤 Unity가 다시 컴파일해야 쓸 수 있다(10절). 상수 칸이 '—'인 종류도 항목이 있으면 `GameIds.<클래스 이름에서 Data를 뺀 것>`(`GameIds.DebugCommand` …)이 생긴다. 항목 이름(플레이어에게 보일 글)은 텍스트 `<ID>.name`.
- 'DB' 그룹의 로직 종류와 도전과제·로그는 항목이 없으면 탭이 숨는다(반영 스크립트로 항목을 만들면 나타난다).
- DB는 열 때·바뀔 때 검증한다. 오류가 하나라도 있으면 빌드가 막힌다.

## 3. 구조와 한 판의 흐름

```
GBible.Core (Unity 없음 — 서버·테스트에서도 돈다)
  GameSession ─ Data · Actions(행동·Undo) · Events · Triggers · Journal · Abilities · Attributes · Statuses
                · Schedules · Choices · Balance · Tables · World · Stats · Achievements · Random · Clock
  GameApi(= Game) ─ 게임 코드의 창구
GBible.Unity ─ GBibleRuntime · DB(GameData 종류) · GameView · GameScreens · ViewList · GameSettings · GameScenes
               · GameTime · GameAudio · Texts · GameLanguage
선택 기능(AI가 Features.json으로 켠다): 다이얼로그 · 인벤토리 · 입력(키 바꾸기) · Steam
선택 요소(상태 효과 · 패시브 효과 · 액티브 효과): 엔진은 GBible, DB 종류는 프로젝트가 템플릿에서 들인다(4절)
에디터: DB 창(구조 잠금 — EditorPolicy) · 모니터 · 에셋 관리 · 시작 설정 · DB 반영 스크립트 · CSV
테스트: 테스트 씬 · 테스트 상황 · 테스트 명령 · 자동 시뮬레이션
멀티: NetServer · NetClient · NetHub(매칭큐) · 전송(메모리·WebSocket·Steam 릴레이) · GameNet · NetTransformSync
```

- **켤 때**: `GBibleRuntime.Start`가 DB를 읽어 세션을 만든다 — Bootstrap 옵션 → `Configuring` → 세션 → DB의 정의 등록·프로필 불러오기 → `SessionCreated`(모든 세션 — `Bootstrap.RegisterRules`) → `Started`(화면 세션에만 — `Bootstrap.Started`) → '시작할 때 이어 하기'면 판 불러오기(→ `RunLoaded`), 아니면 새 판 행동. 그래서 판 데이터를 읽는 켤 때 일은 `Started`가 아니라 `RunLoaded`·새 판 행동에서 한다.
- **한 바퀴**: 입력 → `Game.Do(행동)` → ① 대상 필드를 id로 지금 데이터에서 다시 찾는다 → ② `Run`: 값을 바꾸고 이벤트를 쏜다(이벤트를 받는 규칙·트리거 결과도 여기서 돈다 — `Publish`는 받는 쪽을 모두 부른 뒤 돌아온다) → ③ 끝: Sync가 Undo 한 단위로 기록하고 조건을 다시 평가한다 → 연출이 ③ 뒤에 이벤트를 쏜 순서대로 받는다 → 프레임 끝에 화면이 바뀐 값을 한 번 그린다. 실패하면 ②의 변경이 모두 취소되고 연출은 오지 않는다.
- 세션은 씬과 상관없이 산다(DontDestroyOnLoad의 `[MomoiProject]` 오브젝트). 씬을 바꿔도 플레이어 데이터·Undo 이력·로그는 그대로다.

## 4. 무엇을 쓸지 고르는 순서

1. 2절 지도에서 같은 일을 하는 기능을 먼저 찾아 쓴다(비슷한 것을 새로 만들지 않는다). 효과 문장은 `Modules/Gimmicks.md`의 갈래로 쪼개 갈래에 적힌 부품으로 만든다.
   - "가지고 있으면 발동"(유물·특성·장비 효과) = DB › 패시브 효과. "걸려 있는 동안·N턴 동안" = 상태 효과. 쿨다운 = 상태 효과 + 조건 '상태 효과 검사'. 프로젝트 DB 종류는 이것들로 안 될 때만.
2. 없으면 이 순서로 만든다. 앞쪽일수록 개발자가 DB에서 읽고 값을 바꿀 수 있다.
   1. **DB Block 조합** — 트리거·조건·결과·효과·대상 Block을 DB 항목에서 조립(반영 스크립트로).
   2. **재사용 Block 하나 추가** — 효과·대상·조건·결과 클래스. 다른 항목도 쓸 수 있게 일반적으로.
   3. **그 항목 전용 `[BindTo]`** — 한 항목만의 특수한 결과.
   4. **중간층 확장** — 규칙 함수·행동 직전 이벤트 필드·새 행동 직전 이벤트 자리.
3. **선택 기능(다이얼로그·인벤토리·입력·Steam)은 AI가 켠다**: 명세서 6절에 켠 것이면 `ProjectSettings/MomoiProject/Features.json`의 `enabled`에 ID(`dialogue`·`inventory`·`input`·`steam`)를 더한다(차례는 10절 박자 0). 입력·Steam은 외부 패키지(Input System·Steamworks.NET)가 있어야 켜진다 — 들이기 전에 묻는다.
4. **선택 요소**(상태 효과·패시브 효과·액티브 효과)의 DB 종류는 GBible에 없고 프로젝트가 가진다. 시스템 목록이 쓰기로 했으면 단계 1에서 템플릿 `Packages/com.momoi.gbible/Documentation~/AI/Templates/Elements/{StatusData,PassiveData,AbilityData}.cs.txt`를 `Assets/MomoiProject/Code/Rules/Elements/<이름>.cs`로 복사한다. 칸이 더 필요하면 그 클래스에 더한다(프로젝트 변경이라 묻지 않고 보고만). 엔진은 규격(`IStatusData`·`IPassiveData`·`IUsableData`)만 보므로 더한 칸은 프로젝트 규칙이 DB 항목에서 직접 읽는다(`Modules/Stats-Abilities.md`).

**기본 Block(코드 없이 DB에서)** — 자세한 칸은 Triggers-Outcomes·Stats-Abilities·Statuses-Choices·Custom-Features·Grid-Placement.
- 트리거: 이벤트 받기 · 조건 충족 · 사용 · 행동 직전 이벤트 받기 · AND/OR/NOT.
- 조건: 필드 검사 · 플레이어 데이터 검사 · 배열·리스트 항목 검사 · 로그 비교 · 도전과제 달성 · 상태 효과 검사 · 확률(%) · 사용자 필드 검사 · 자리 검사(다이얼로그를 켜면 이야기 플래그 · 이야기 숫자).
- 결과: 플레이어 데이터에 주기 · 로그에 기록 · 대상에게 효과 · 선택 요구 · 행동 직전 이벤트 고치기 · 이벤트 쏘기 · 비용 내기 · 가중치 표에서 주기 · 가중치 표에서 고르기 · 빌려 쓰기(다이얼로그를 켜면 이야기 플래그 정하기 · 이야기 숫자 더하기 · 이야기 노드 끝내기).
- 대상: 사용자 자신 · 플레이어 데이터 목록 · 이벤트의 개체 · 조건으로 거르기 · 상태 효과로 거르기 · 무작위 n개 · 정렬해서 n개 · 자리로 고르기(이어 붙이면 차례로).
- 효과: 상태 효과 걸기·풀기·줄이기 · 스탯 보정 · 스탯 보정 떼기 · 필드 바꾸기. 피해·회복 같은 동사 효과는 프로젝트가 `Effect<T>`로 만든다.

**코드로 만드는 Block의 뼈대**

| 종류 | 상속 · 쓰는 것 |
|---|---|
| 효과 | `Effect<T>` · `protected override void Apply(T target)` — 사용자 `User<T>()`, 수치에 `Use.Context.Power`를 곱한다 |
| 대상 | `TargetSelector<T>` · `protected override IEnumerable<T> Select(IEnumerable<T> targets, T user)` — 고르기만 하고 값은 바꾸지 않는다 |
| 조건 | `SimpleCondition` · `protected override bool Check()` — 값을 바꾸지 않는다. 트리거 순간은 `Context` |
| 결과(코드) | `Reward` · `Grant(GameSession)` + `Effect`(`RewardEffect.Reversible`) + `Describe(INameResolver)` — 셋 다 추상이라 하나라도 빠지면 CS0534 |
| 항목 하나의 결과 | `[BindTo(id)]` static void 함수 · 매개변수 `()`·`(이벤트 e)`·`(TriggerContext c)`·`(이벤트 e, TriggerContext c)` |

- Block 클래스에는 `[Serializable, BlockInfo("표시 이름", Category = …, Description = …, Sentence = "…{필드}…")]`. 필드에는 `[FieldLabel("한글")]`.
- 네임스페이스: `[DataRef]`·`[Database]`·`GameData`·`InstanceData`·`GameDatabase`와 DB 종류(`BalanceData`·`ScreenData`·`PrefabData` …)는 `GBible.Data`, 나머지 어트리뷰트(`[BindTo]`·`[BlockInfo]`·`[FieldLabel]`·`[KeywordGroup]`·`[Hide]` …)와 `Game`·`GameView`·`GameScreens`는 `GBible`. `using GBible.Data;`를 빼면 CS0246. 생성 상수는 `using GBible.Ids;`.

## 5. 폴더·어셈블리·데이터와 코드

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

## 6. 행동과 규칙 함수 — GameApi로 꺼내 고치기

### 6-1. `Game`을 얻는 곳

| 위치 | 쓰는 것 |
|---|---|
| 행동·효과·대상·조건 Block 안 | 물려받은 `Game` 속성(그 세션의 것, `Run`이 도는 동안만 들어 있다) |
| `[BindTo]`·`Reward` · 등록 함수 | 컨텍스트 `c.Game` · `Grant(session)`의 `session.Game` · 받은 `session` |
| 화면 코드·씬 코드 | `GameScreen`의 `Game` · MonoBehaviour는 `GBibleRuntime.Game` |
| 테스트·서버·시뮬레이션 | `session.Game` |

꺼내기: `Game.Data().Run`(생성 접근자 — 이름은 플레이어 데이터 ID의 파스칼 표기) · `Game.Find<T>(id)` · `Game.All<T>()`·`All<T>(키)` · 단순 값은 `Game.Get<T>(키)`·`Set(키, 값)`. 클래스 값은 꺼내서 안쪽 필드를 고친다.

### 6-2. 행동

```csharp
[Serializable, BlockInfo("카드 내기")]
public class PlayCard : GameAction
{
    public DeckCard card;     // 대상은 객체 그대로(기록·전송에는 id만)
    public Fighter target;    // 없을 수 있으면 null
    protected override void Run()
    {
        var run = Game.Data().Run;
        var data = Rules.CardData(Game, card.card);                    // 고정 값은 원본에서 읽기만
        var battle = run.battle ?? throw Game.Fail("fail.notInBattle", "전투 중이 아닙니다.");
        Game.Pay(GameIds.PlayerData.Run.Id, "battle.energy", data.cost, what: "energy.name");
        battle.hand.Remove(card.id);                                   // 그냥 고친다 — 끝에 Sync가 기록
        Game.Use(card.card, run.hero, target);                         // 행동 안의 행동
        Game.Events.Publish(new CardPlayed { cardId = card.id });
        if (battle.enemies.Count == 0) Game.Do(new WinBattle());
    }
}
// 부르는 쪽: 화면 OnClick("play", () => new PlayCard { … }) · 코드 Game.Do(new PlayCard { … })
```

- 행동 하나 = 플레이어 입력 하나 = Undo 한 단위 = 네트워크 한 묶음. 등록 없이 `Game.Do`로 돈다(처리기를 밖에 두는 `session.Actions.Register<T>`도 있다 — 한 형식에 하나, `RegisterRules`에서).
- **대상 필드**: `public string id;`가 있고 플레이어 데이터 안에 있는 클래스(와 그 목록)는 객체로 넣는다. 실행 직전에 id로 지금 객체를 다시 찾아 넣으므로 Undo·불러오기 뒤의 옛 객체를 넣어도 된다. 그 사이 대상이 사라졌으면 플레이어용 실패 `momoi.fail.targetGone` "대상이 이미 없습니다."로 아무것도 바뀌지 않는다. id가 빈 새 객체를 넣어도 실패한다.
- 그 밖의 필드: 숫자·글자·bool·enum·원본 ID 글자(`[DataRef]`)·id 없는 작은 클래스(값으로 복사). 행동 필드에는 입력(고른 대상·선택지)을 싣고, 개발자가 바꿀 숫자는 밸런싱 값에서 읽는다.
- 행동 안에서 새 개체를 만들면 id는 `Game.NewId("접두어")`(여럿이면 `Game.NewIds`). id는 플레이어 데이터 전체에서 하나다(형식이 달라도 겹치지 않게 — 접두어로).
- 한 행동 안에서 같은 객체를 `Game.Find`로 여러 번 찾지 않는다(찾을 때마다 데이터 전체를 훑는다) — 한 번 찾아 변수로. 틱마다 많이 찾으면 목록을 한 번 꺼내 id → 객체 사전을 만들거나 `All<T>(키)`로 좁힌다. 화면도 `Game.All`을 프레임에 한 번만 부른다.
- **실패 = 전체 취소.** 안 되는 순간 던진다 — 바꾼 값·난수가 모두 되돌아가고 Undo 이력에 들어가지 않는다(검사를 미리 다 할 필요가 없다). 조용히 `return`하지 않는다(값이 안 바뀐 행동도 Undo 이력에 한 칸 남는다).
- **행동 안의 행동**: 안에서 `Game.Do`·`Game.Use`를 부르면 바깥 행동의 일부로 그 자리에서 돈다. Undo·Sync·조건 평가는 바깥 하나, 안쪽(이벤트를 받은 규칙·트리거 결과 포함)이 던지면 바깥 전체가 취소된다. 한 입력에 따라오는 단계(공격 → 반격)는 바깥 행동 안에서 `Game.Do`, 나중에 일어나는 것은 상태 효과·예약, 플레이어가 따로 누르는 것은 행동 두 번. 공통 단계는 혼자서도 입력이 될 수 있으면 행동(카드 뽑기 — 개발 명령으로 혼자 돈다), 아니면 함수(피해 계산).
- `Describe()`(타임라인 글, 안 쓰면 "표시 이름 (대상 id들)") · `Visibility`(`Public`·`Private`·`Developer`).

### 6-3. 규칙 함수와 행동 직전 이벤트 자리

- 규칙 함수는 보통 `public static class Rules`의 static 함수다(첫 인자 `GameApi game` — 주제마다 `XxxRules`로 나눠도 되고 `GameApi` 확장 메서드도 된다). 행동·Block·`[BindTo]`·적의 공격이 같은 함수를 불러 계산이 한 곳에만 있다.
- 장르의 **핵심 규칙 함수**(명세서의 기본 동사: 피해·회복·죽음·사용·비용·뽑기·이동·획득 …)는 일을 하기 직전에 행동 직전 이벤트를 `Game.Intercept`에 통과시키고, 돌려받은 값으로 일을 한다. 새 기믹마다 `if (hasThornArmor) …`를 더하지 않는다.

```csharp
[Serializable, Intent("피해")]
public class DamageIntent { public string sourceId, targetId; public int amount; public string kind; public bool cancelled; }

public static void Damage(GameApi game, Fighter source, Fighter target, int amount, string kind)
{
    var hit = game.Intercept(new DamageIntent { sourceId = source?.id, targetId = target.id, amount = amount, kind = kind });
    if (hit.cancelled || hit.amount <= 0) return;   // 원래 인자가 아니라 돌려받은 값으로
    target.hp -= hit.amount;
    game.Events.Publish(new DamageDealt { targetId = target.id, amount = hit.amount });
}
```

- 행동 직전 이벤트의 필드는 기믹이 고칠 만한 것 전부: 주체·대상 id, 양, 종류, 횟수, `cancelled`. 필드를 나중에 더해도 기존 것은 그대로 돈다. 받는 항목이 없으면 `Intercept`는 바로 돌아온다.
- 이벤트는 일이 끝난 뒤(실제로 바뀐 값으로) 쏜다. 함수 하나에 보통 행동 직전 이벤트 하나·이벤트 하나.
- GBible이 이미 자리를 둔 동작: **사용**(`Game.Use`·`TryUse`) · **효과 배율**(기본 효과 Block이 곱하고 프로젝트 효과 Block은 `Use.Context.Power`를 곱한다) · **비용 지불**(`Game.Pay`·`TryPay`) · **상태 효과 걸기**(`Game.ApplyStatus`·효과 '상태 효과 걸기') · **확률**(`Game.Chance`·조건 '확률'). 이 동작은 이 함수로만 한다 — 확률을 `Game.Random(…).Chance`로 굴리거나 상태 효과 목록을 직접 고치면 행동 직전 이벤트가 붙지 않는다.
- 핵심 동사가 다루는 값(호감도·체력)을 다이얼로그·DB 결과가 바꿀 때는 '플레이어 데이터에 주기'로 필드를 고치지 않는다(행동 직전 이벤트를 건너뛴다). 그 규칙 함수를 부르는 프로젝트 결과 Block(`Reward` — `ChangeAffection { character, amount }` → `Rules.ChangeAffection`)을 Rules에 두고 그것을 고른다.

### 6-4. 숫자·비용·실패

- 숫자: `Game.Balance(GameIds.Balance.X)`, 층·레벨마다 변하면 곡선 + `Game.Balance(id, 단계)`. 무게 있는 뽑기는 DB › 가중치 표 + `Game.Roll`.
- 스탯은 숫자 필드 + 보정(읽기 `Game.Attribute`). 보정을 필드에 직접 더하지 않는다(벗을 때 되돌릴 수 없다). 장비·유물처럼 가진 동안 붙는 것 = 패시브 효과 '가진 동안 스탯 보정'(읽을 때 계산 — 잃으면 저절로 빠진다), 버프·디버프 = 상태 효과의 스탯 보정. `Game.AddModifier`·`RemoveModifiers`는 그 밖에 코드가 잠깐 거는 보정에만 쓰고 장비에 쓰지 않는다.
- 비용: 직접 빼지 않고 `Game.Pay(키, 경로, 양, what: "energy.name", forId: 무엇을 위한, user: 내는 쪽)` — 비용 행동 직전 이벤트를 거치고 모자라면 플레이어용 실패(`momoi.fail.notEnough`). 틱 묶음 행동 안의 "되면 낸다"는 `Game.TryPay`(모자라면 바꾸지 않고 거짓). 화면의 미리 확인은 `Game.CanPay`·`Game.CanDo`(`CanPay`는 행동 직전 이벤트 전 값이라 규칙 판정에 쓰지 않는다).
- 실패:
  - 플레이어에게 보일 것(모자람·조건 안 맞음·지금 못 함) → `throw Game.Fail("fail.키", "기본 문장 {값}", ("값", x))`. `Game.Fail`은 예외를 만들기만 하니 `throw`를 붙인다. 텍스트 표에 키가 있으면 번역된다.
  - 프로그래머 실수(없는 ID·잘못된 상태) → `throw new InvalidOperationException("…")`. 플레이어에게 보이지 않는다.
  - 액티브 효과·아이템의 사용 조건이 안 맞을 때의 글은 그 항목의 '쓸 수 없을 때 글'(`failText`, 텍스트 키). 비우면 라이브러리 기본 글.
- 화면은 실패를 따로 잡지 않는다: `OnClick`·`GameScreens.Do`가 `GameFailure`의 글을 알림으로 보이고, 그 밖의 예외는 콘솔에 드러난다.

### 6-5. 기록되는 방식(Mirror)

- 필드·리스트·딕셔너리를 감싸기 없이 그냥 고친다. 시스템이 사본(Mirror)과 비교해(Sync — 행동 시작·끝, `Modify` 끝, 프레임 끝) 바뀐 곳만 기록한다(ChangeSet: 앞으로 = 새 값 → 멀티 전송, 뒤로 = 옛 값 → Undo). 행동 밖의 변경도 기록은 되지만 Undo·전송이 없고, 마지막 행동과 겹치면 Undo가 덮으며 "행동 밖에서 바뀐 값을 덮었습니다" 경고가 남는다.
- 한 키 안에서는 같은 객체를 두 곳에서 가리키거나 서로 가리켜도 된다(변경은 한 번, Undo·받는 쪽도 같은 인스턴스). 리스트에서 빠졌던 객체는 Undo하면 원래 인스턴스로 돌아온다. 리스트에 더하기·빼기·순서 바꾸기는 행동 안에서(밖에서 하면 앞 행동의 Undo가 막힌다).
- **다른 키로 옮기기는 된다**: 한 행동 안에서 한 키의 목록에서 빼고 다른 키의 목록에 넣으면(판 ↔ 프로필 — 탈출해서 창고로, 창고에서 꺼내 판으로) 같은 객체·같은 id 그대로 옮겨진다. Undo하면 제자리로, 옮긴 뒤 고친 값도 새 키에서 Undo되고, 저장에는 새 키 쪽에만 남는다.
- 규칙이 Dictionary를 훑는 순서에 기대지 않는다(Undo·저장·멀티에서 달라질 수 있다 — 차례가 필요하면 List).
- 구조체에는 객체·컬렉션 필드를 넣지 않는다(클래스로). 지역 변수로 꺼낸 구조체 복사본을 고치면 원본은 그대로다.
- 데이터 클래스의 `Dictionary` 필드에는 public이어도 `[UnityEngine.SerializeField]`를 붙인다(안 붙이면 Unity 6.6 분석기 경고 UAC1015).
- `Game.Set(키, new 값)`은 넘긴 값의 내용을 지금 객체에 복사해 덮는다 — 넘긴 객체는 데이터 밖이니 이어서 고칠 것은 다시 꺼낸 값(`Game.Data().Run`)에.
- `[Serializable]`이 없는 형식은 예전 방식(리플렉션 비교, 느림)으로 돌고 경고한다. 콘솔·타임라인의 "예전 방식(리플렉션)"·"읽기 코드가 없어 리플렉션으로 읽습니다"·"저장할 수 없는 참조입니다" 경고는 놓치지 않는다.
- 객체가 수만 개를 넘으면 자주 바뀌는 부분을 다른 플레이어 데이터로 나눈다(턴제·카드 게임은 신경 쓰지 않아도 된다). 매 프레임 바뀌는 위치·속도는 데이터에 두지 않는다(6-6).

### 6-6. 판정 보고 행동 · 메인 룰

- **판정 보고 행동**: 물리·충돌·투사체·미니게임처럼 화면이 정하는 판정은 화면(Client)이 하고 결과(누가 누구를 맞혔나·잡았나·성공)를 행동 하나로 보낸다. 실시간이면 틱마다 묶는다(예: `Strike { hits }`). 묶음 안의 대상은 객체가 아니라 **id 글자**로 두고 행동 안에서 지금 없는 것은 건너뛴다(같은 틱에 먼저 쓰러진 하나 때문에 묶음 전체가 targetGone으로 실패하지 않게). 위치·속도는 화면 쪽, 한 번 정해지는 값(폭발 지점)은 행동 필드로.
- 개체 수백(순수 탄막·이펙트·경험치 보석)은 화면 쪽 오브젝트 풀로 두고 규칙에는 수와 결과만. 단 상태 효과(화상·얼림)나 DB 기믹이 걸리는 적·투사체는 판 데이터의 가벼운 목록(id·원본·hp·필요한 칸 — 위치는 화면 쪽)에 둔다(상태 효과는 판 데이터 객체에만 걸린다).
- **메인 룰**(조각이 자리에 놓이고 정해진 순서로 발동하는 게임의 뼈대)은 기본으로 `Modules/Gimmicks.md`의 메인 룰 모양으로 만든다: 조각 = 판 데이터의 객체 목록(고유 `id` + 원본 ID 필드), 자리 = 목록 + 줄 길이(`Placement`), 순서 = 메인 룰 행동이 단계마다 이벤트를 쏘거나 자리 순서로 돌며 `Game.TryUse`. 메인 룰 코드는 단계·순서·공식만 갖고 조각 하나하나의 효과는 DB(패시브 효과·액티브 효과)에 둔다.

## 7. 이벤트·시간·선택으로 잇기

- 다른 기능이 반응할 만한 일(처치·획득·턴 끝·판 끝)은 그 일이 일어나는 모든 자리에서 이벤트로 쏜다. 반응하는 쪽(도전과제·로그·유물·상태 효과)은 이벤트를 받는 트리거로 만든다(DB 조립 우선) — 쏘는 쪽이 받는 쪽을 직접 부르지 않는다. 같은 순간에 이르는 길이 둘이면(턴 끝 버튼·마지막 적 처치) 두 길 모두에서 쏘되 두 번 쏘지 않는다.
- 이벤트 필드에는 받는 쪽이 거를 수 있게 주체·대상 id와 양을 넣는다(객체 대신 id). 상속으로 종류를 나누지 않는다(필드로 나누고 값 조건으로 거른다).
- 결과가 다시 이벤트·행동 직전 이벤트를 쏘아 끝없이 도는 고리를 만들지 않는다(16단계에서 끊기고 경고 "… 사슬이 16단계를 넘어 끊었습니다").
- 받는 법이 둘이다: `Subscribe`는 규칙용(쏜 자리, 행동 안에서 — 바꾼 것은 그 행동의 일부, 멀티 클라이언트에서는 불리지 않는다), `SubscribeAfterAction`은 연출·화면용(바깥 행동이 성공한 뒤 쏜 순서대로, 멀티 클라이언트에도 온다).
- **턴제**: 턴은 행동(`EndTurn`)과 이벤트(`TurnEnded`)로 흐른다. "N턴 동안·N턴 뒤"는 상태 효과(이벤트 횟수 지속·끝날 때 결과), 상태 없이 "나중에 이 행동"만이면 `Game.ScheduleOn<이벤트>(횟수, 행동)`.
- **실시간**: DB › Bootstrap의 고정 틱을 켠다. 시간 지속은 상태 효과(게임 시간, 주기(초)로 N초마다 결과), 가진 동안 N초마다는 패시브 효과 '주기(초)'(멈추기·앞당기기·리셋이 있는 카운터는 조각 필드 + 틱 행동), 나중 일은 `Game.ScheduleAfter(초, 행동)`. 틱마다의 가벼운 규칙은 `session.Ticked`에서 `Game.Do`로(등록은 9절). 이동·물리는 화면 쪽이고 규칙에 필요한 결과만 판정 보고 행동으로. 실시간 예산: 판 저장은 'N초마다', 연출은 `GameView.Play`(대기열 밖, 입력을 막지 않는다), Undo 방식은 '스냅샷'.
- 예약: 이벤트 예약(`ScheduleOn`)은 그 이벤트를 쏜 행동 안에서 돌아 함께 Undo된다. 시간 예약(`ScheduleAfter`)은 프레임 끝에 행동 하나("예약 실행")로 따로 돈다. 실행할 때 대상이 없으면 실행하지 않고 지운다. 걸린 상태 효과·예약은 플레이어 데이터라 Undo·저장·멀티가 따라온다 — 코루틴·타이머의 `Game.Do`는 저장되지 않고 Undo해도 멈추지 않으니 쓰지 않는다.
- 조각의 자리(한 줄·격자·보드)는 `Placement`(목록 + 줄 길이). 목록 순서 = 발동 순서이므로 순서가 열 우선인 보드(와일드프로스트)는 목록을 열 우선으로 담는다. 칸 단위로 움직이는 맵은 `Grid`.
- **플레이어 선택**: 행동 도중 플레이어가 골라야 하면 기다리지 않고 `Game.Ask(안내, 후보, new 이어서할행동())`. 고른 뒤 할 일은 모두 이어서 할 행동(`[Chosen]` 필드)에 쓴다(`Ask` 다음 줄은 고르기 전에 돈다). 안내 글은 텍스트 키. 화면은 `Game.Choice`를 보여 주고 `Game.Answer`로 답한다(기다리는 동안 `GameView.Busy`).
- 뽑기의 후보(풀)는 저장하지 않고 뽑을 때 만든다: 진행·해금은 가중치 표 줄의 조건, 판에서 생긴 것은 목록 줄, 가진 것은 뺄 목록, 규칙이 계산한 후보는 `Game.Roll(풀, …, stream: "쓰는 곳 이름")`. 같은 stream 이름을 두 곳에서 쓰지 않는다(한쪽을 고치면 다른 쪽 결과가 바뀐다). 다시 뽑기는 행동 하나(비용·남은 횟수를 내고 `Game.RerollChoice` 또는 `CancelChoice` 뒤 다시 `Ask`).
- 난수 흐름 이름은 쓰임 하나에 하나(`"deck"`·`"loot"`·`"ai"`).

## 8. 규칙과 화면의 경계

화면 코드(Client)는 세 가지만 한다.
- **읽기**: `Game.Data()`·`Find`로 그릴 때마다 다시 꺼낸다(쥐고 있던 객체는 불러오기 뒤 옛 인스턴스일 수 있다 — 행동에 넣는 것은 괜찮다). 값만 보이는 칸은 UXML `binding-path`. 화면 코드에 규칙 계산을 복사하지 않는다 — 예상 값·"낼 수 없음" 이유는 `Game.Preview(행동, g => 읽기)`·`Game.CanDo(행동, out 이유)`(행동 밖에서, 그릴 때 한 번).
- **보내기**: 입력을 행동 하나로 바꿔 `OnClick("이름", () => new 행동())`·`GameScreens.Do(() => …)`(MonoBehaviour면 `Game.Do`)로 넘기는 데까지. `GameView.Busy`(연출 중·선택 대기·대사가 열려 있음·`GameView.AddBusy`로 더한 때)면 받지 않는다. Undo 버튼은 `Game.Session.Undo()`(행동이 아니라 화면 일).
- **받기**: 연출은 `session.Events.SubscribeAfterAction<이벤트>(e => GameView.Present(연출(e)))`. 받은 `IDisposable`은 화면 코드면 `Own(…)`, MonoBehaviour면 `OnDisable`에서 `Dispose`한다(세션은 씬보다 오래 산다). 연결은 `Bootstrap.Started`나 화면 코드에(9절의 규칙 등록과 나눈다). 연출 시간은 `GameView.Wait`·`GameView.DeltaTime`(손으로 만든 대기열·`WaitForSeconds`를 쓰지 않는다). [필수] `done()` 콜백 연출은 `done`을 부른다(안 부르면 연출 대기열이 제한 시간(기본 30초)까지 멈춘다).

그 밖의 경계:
- 화면은 `Modules/UI-Design.md`(디자인 전제·문법·UI 키트)와 `Modules/UI-Screens.md`(UXML·DB › 화면·화면 코드·binding-path·기본 화면)를 따른다. UXML·USS·화면 코드는 AI가 쓰고 프리팹·인스펙터 연결은 쓰지 않는다. 다른 UI 방식(UGUI 프리팹·UI 에셋)은 들이지 않는다.
- 씬에 놓이는 것(캐릭터·카드 오브젝트)은 `GameView.Redraw(그리기, 키…)`·`ViewList`·컴포넌트 '데이터 연결'로 프레임 끝에 한 번 그린다(값이 바뀔 때마다·`Update`에서 그리지 않는다). 데이터 id로 찾을 때는 `GameView.Find<T>(id)`(오브젝트)·`GameView.FindElement(id)`(UI 칸), 잠깐 띄우는 요소는 `GameScreens.Overlay`에.
- **씬 전환**은 화면이 직접 하지 않는다(`SceneManager.LoadScene`을 부르지 않는다): 행동이 판 데이터의 씬 필드(`run.scene = "Battle"`)를 바꾸고 Bootstrap '씬 흐름'이 연다(반영 스크립트에서 `EditorSetSceneFlow(GameIds.PlayerData.Run.Id, "scene", "Title")`). 매칭큐의 로비 ↔ 방은 접속 상태라 씬 흐름으로 바꾸지 않는다(`Modules/Multiplayer.md`).
- **프리팹은 AI가 만든다**: 개발자가 말로 준 양식(스프라이트·애니메이션·충돌체·크기)대로 반영 스크립트에서 `PrefabUtility.SaveAsPrefabAsset`(애니메이션은 `AnimatorController`에 개발자가 둔 클립을 연결)으로 `Assets/MomoiProject/Prefabs/`에 만들고 DB › 프리팹(`PrefabData`)에 등록한다. 화면 코드는 `Game.Entry<PrefabData>(GameIds.Prefab.X).prefab`로 읽는다(인스펙터 연결 없음). 개발자는 프리팹을 만지지 않고 리소스만 `Assets/Dev/Art`·`Assets/Dev/Animations`에 둔다. 양식이 바뀌면 반영 스크립트 버전을 올려 같은 경로에 다시 만든다(GUID 그대로). 리소스가 없으면 임시 에셋(11절)으로.
- **시스템 오브젝트**(판 그리기·끌기 입력·카메라)는 DB › 프리팹으로 만들고 씬이 열릴 때 코드가 만든다: `Bootstrap.Started`에서 지금 씬을 보고, 그 뒤는 `SceneManager.sceneLoaded`로 그 씬일 때 `Instantiate(Game.Entry<PrefabData>(GameIds.Prefab.X).prefab)`(다르게 하면 보고). 테스트 씬은 `TestScene.sourceScene`으로 어느 게임 씬인지 안다.
- **화면 쪽 도구(UI·입력·카메라·이동)는 프로젝트의 `Client`에 만든다**(GBible 코드에 넣지 않는다. 입력·카메라·이동은 GBible 수정 요청도 하지 않는다 — UI·시각 효과 가운데 일반화할 만한 기법은 틀로 넣을지 묻는다, `Modules/UI-Design.md` 2-1):
  - 입력: 키·패드는 Input System 동작(선택 기능 '입력'을 켰으면 `GameInput.Use(동작 에셋)`), 화면 버튼은 UI Toolkit.
  - 월드를 누르기 전에 화면 칸 위인지 본다(화면 칸 위에서 누른 것은 월드로 보내지 않는다):
    ```csharp
    public static bool OverScreen(Vector2 screen)   // Pointer.current.position(왼쪽 아래가 원점) — 입력을 켜지 않았으면 Input.mousePosition
    {
        var root = GameScreens.Overlay?.parent;
        if (root?.panel == null) return false;
        var picked = root.panel.Pick(RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screen.x, Screen.height - screen.y)));
        return picked != null && picked != root && root.Contains(picked);
    }
    ```
  - 누른 오브젝트 → 데이터: 오브젝트를 만들 때(`ViewList`의 bind) 데이터 id를 담는 프로젝트 컴포넌트(`Client/DataTag.cs` — `public string id`)를 채워 두고, 맞은 것(`Physics.Raycast`·`Physics2D.GetRayIntersection` — 2D·3D를 섞으면 가까운 것, `Modules/View-Scenes.md`의 `WorldPointer.Pick`)에서 `GetComponentInParent<DataTag>()` → `Game.Find<T>(id)`로 찾은 객체를 행동 필드에 넣는다.
  - 이동: 위치가 규칙 데이터인 게임(칸·턴제)은 행동이 칸을 바꾸고 화면은 연출로 옮긴다(`GameView.Present`). 실시간 액션은 위치가 화면 쪽이고 규칙에는 판정 보고 행동만 보낸다. 멀티면 `NetTransformSync`.
  - 카메라: 보통 Client의 컴포넌트 하나(따라가기·경계·확대). 흔들기·확대 연출은 `GameView.Present`·`Play` 안에서.
  - 3D 배경 위에 2D 스프라이트를 세우는 필드: 기법은 `Modules/Field-3D.md`, 셰이더·메시 만들기는 3D 필드 키트(`Templates/Field3D/`)를 복사해 고쳐 쓴다(GBible 런타임에는 없다).
  - 인벤토리·슬롯 UI: 데이터는 인벤토리·자리, UI는 `List<T>` 목록 칸. 선택 기능 인벤토리는 같은 원본을 개수로 겹치는 것(슬롯 = 원본 ID + 개수)이다 — **아이템이 하나하나 다르면**(무작위 접사·내구도·강화 수치) 판 데이터의 객체 목록(고유 `id` + 원본 ID + 바뀌는 값) + 규칙 함수(슬롯 수·겹치기·나누기). 옮기기(끌어 놓기·두 번 누르기)는 놓는 순간 행동 하나, 끄는 동안에는 화면만 움직인다. 놓을 수 있는지는 `Game.CanDo`로 미리 보인다.

## 9. 규칙 등록 — Bootstrap

코드로 거는 규칙(행동 처리기 `session.Actions.Register` · 고유 기능 감시 `session.Triggers.Register` · 규칙이 받는 이벤트 · 틱 규칙 `session.Ticked` · 데이터를 바꾸는 코드 개발 명령)은 Rules의 등록 함수(`XxxRules.Register(GameSession session)`)에 두고, 시작 설정이 만든 `Client/Bootstrap.cs`의 `RegisterRules`에서 한 번 부른다. 규칙 테스트는 세션을 만든 뒤 같은 함수를 부른다. 기능마다 `[RuntimeInitializeOnLoadMethod]`를 따로 두지 않는다.

```csharp
[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]   // 세션은 첫 씬 전에 만들어진다 — Awake는 늦다
static void Hook()
{
    GBibleRuntime.Configuring += Configure;      // 세션을 만들기 직전: 화면에서 고를 수 없는 것만(값을 계산하는 저장 변환 options.Migrations 등)
    GBibleRuntime.SessionCreated += RegisterRules;
    GBibleRuntime.Started += Started;
}
static void RegisterRules(GameSession session) { /* 모든 세션: XxxRules.Register(session) … 받은 session만 쓴다 */ }
static void Started(GameSession session) { /* 화면 세션만: SubscribeAfterAction → GameView.Present · GameScreens.Reroll · GameSettings.Changed · GameInput.Use */ }
```

- `RegisterRules`(`SessionCreated`)는 **모든 세션**(화면 세션·멀티 서버·시험 모드의 서버와 봇·매칭 방·서버 빌드)이 DB로 만들어진 직후 온다(새 판 행동보다 먼저). [필수] 규칙 등록을 `Started`(화면 세션에만 온다)에 두지 않고, `GameNet.ServerStarted`·`RoomStarting`에서 다시 부르지 않는다(두 번 발동). 안에서는 받은 `session`을 쓴다 — 그때 `GBibleRuntime.Session`은 아직 그 세션이 아니다. DB에 있는 플레이어 데이터는 이미 정의되어 있어 `Define`하지 않는다.
- `Started`는 화면 세션에만, 준비가 끝난 뒤(판 불러오기보다 먼저) 온다. 세이브 슬롯을 바꾸면(`UseSlot`) 세션이 새로 만들어져 둘 다 다시 온다 — 세션이 아닌 정적 알림(`GameSettings.Changed`)에는 `-=` 뒤 `+=`.
- 코드(`Configuring`)가 DB › Bootstrap 값을 바꾸면 코드가 이기고 타임라인에 남는다. 저장 변환은 반드시 `Configuring`에서 등록한다.
- 프로젝트 고유 기능의 등록 함수는 `[BindTo]` 연결을 스스로 확인한다(`BoundOutcomes.Has(id) ? BoundOutcomes.Create(id) : 항목.outcomes`)·결과는 `session.Triggers.RunOutcomes`로 돌린다 — 자세히 `Modules/Custom-Features.md` 6절.

## 10. DB 반영 스크립트와 한 응답 안의 박자

AI는 Unity 창을 누를 수 없다. DB 항목은 **DB 반영 스크립트**로 만든다: `Assets/MomoiProject/Code/Editor/Seeds/<주제>Seeds.cs`의 매개변수 없는 static 함수에 `[DbSeed("버전")]`을 붙이면 컴파일이 끝나고 에디터가 한가해질 때 GBible이 한 번 돌린다(버전이 바뀐 것만 다시 — 기록 `ProjectSettings/MomoiProject/DbSeeds.json`).

```csharp
using GBible; using GBible.Data; using GBible.EditorTools;
static class AchievementSeeds
{
    [DbSeed("1")]   // 내용을 바꾸면 "2"로
    static void FirstWin()
    {
        if (EditorDatabase.Instance.FindById("firstWin") != null) return;   // 이미 있으면 건너뛴다
        var a = (AchievementData)EditorDatabase.Staging.Add(typeof(AchievementData), "firstWin");
        a.trigger = new EventTrigger { eventType = typeof(BattleWon).FullName };
    }
}
```

- **반영 스크립트가 바꾼 것은 모두 저절로 적용된다**: 새 항목(`Staging.Add`)·고치기(`Work`)·지우기(`Remove`)·ID 바꾸기(`Rename`), 안에서 부른 도구(`ScreenSetup.Ensure`·`FontSetup.Replace` …)의 고치기까지. 개발자에게 Ctrl+S를 부탁하지 않는다. 예외 하나: 개발자가 DB 창에서 고치다 저장하지 않은 항목을 반영 스크립트도 고치면 그 번의 고치기·지우기는 '적용 전'으로 남고 콘솔 경고가 알린다 — 그때만 보고에 Ctrl+S를 적는다(새 항목은 그때도 적용). 메뉴 `MomoiProject › 개발 › DB 반영 스크립트 — 바로 적용`을 끄면 모두 '적용 전'(`ProjectSettings/MomoiProject/DbSeedOptions.json`).
- 함수 하나 = 주제 하나(종류 하나·콘텐츠 묶음 하나)가 기본. using은 `GBible`·`GBible.Data`·`GBible.EditorTools`(효과 '필드 바꾸기'의 `FieldChange`와 겹치지 않게 에디터 쪽은 `DraftFieldChange`).
- **이미 있는 항목은 건너뛴다**(1절). 구조(Block·참조 칸의 종류)를 고쳐야 하면 버전을 올리고 `EditorDatabase.Staging.Work(항목)`으로 작업본을 받아 그 칸만 고친다(숫자 칸은 건드리지 않는다).
- **하나만 두는 설정 종류**(`[Database(…, Single = true)]` — 화면 설정·Steam …)는 에디터가 기본값으로 하나 만든다. ID로 찾아 `Add`하지 않고(ID가 다르면 둘이 생긴다) `EditorDatabase.Instance.OfType<T>().FirstOrDefault()`로 찾아 `Work`로 고친다(없을 때만 `Add`).
- **지우기**는 버전을 올리고 `Staging.Remove(항목)` — 사용처를 막지 않으므로 가리키는 칸과 그 ID를 쓰는 코드(`GameIds` 상수)를 먼저 고친다. **ID 바꾸기**는 `Staging.Rename(항목, 새 ID)`(가리키는 `[DataRef]` 칸이 함께 바뀐다) — 코드의 상수 이름도 바꾼다(새로 읽기 뒤).
- **Bootstrap 칸**(Undo 방식·판 저장·판 끝 이벤트·시작할 때 이어 하기·새 판 행동·고정 틱·씬 흐름·세이브 슬롯이 프로필을 함께 씀)은 항목이 아니라 DB 에셋의 값이다: `AssetDatabase.LoadAssetAtPath<GameDatabase>(EditorDatabase.DatabaseAssetPath)`로 꺼내 결정한 값을 `EditorSet…`으로 넣고 `EditorUtility.SetDirty`·`AssetDatabase.SaveAssetIfDirty`(이벤트·행동은 `typeof(X).FullName`, 함수 목록은 `Modules/Setup.md`). [필수] '적용 전'을 거치지 않으므로 **지금 값이 기본값(`ScriptableObject.CreateInstance<GameDatabase>()`의 값)일 때만 넣는다** — 기본값이 아니면 개발자가 고른 것이라 넣지 않고, 결정 기록과 다르면 보고에 적어 묻는다. 결정이 바뀌어 다시 넣어야 하면 개발자에게 알리고 버전을 올린다.
- **Run In Background**(Player Settings): 실시간·방치형·멀티는 같은 반영 스크립트에서 `PlayerSettings.runInBackground = true`.
- **밸런싱 값**은 표시 이름·메모·입력 칸 주석·묶음을 함께 만든다(`Modules/Naming.md` 5절).
- **값이 많은 것**(밸런싱 값·카드·몬스터 수치·가중치 표 줄)은 CSV도 된다: 첫 칸 `id`, 나머지 칸 이름 = 필드 이름(묶음 `curve.step`, 목록 `entries[0].weight`). 개발자가 그 탭의 **CSV › CSV 가져오기**로 넣는다. Block 칸은 CSV에 없다.
- 플레이어 데이터 `run`·`profile`은 시작 설정이 만들었다 — 필드는 그 클래스에 더하고, 새 키만 반영 스크립트로(`PlayerDataEntry`). 화면은 반영 스크립트에서 `ScreenSetup.Ensure()`를 먼저 부르고 화면 항목의 `layout`을 `AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/MomoiProject/UI/Screens/….uxml")`로 넣는다.
- 사람이 누르는 메뉴(`[MenuItem("…/DB 추가/…")]`)로 항목을 만들지 않는다. 메뉴 `MomoiProject › 개발 › DB 반영 스크립트 모두 다시 돌리기`는 안전하다(이미 있는 항목은 건너뛴다).

**한 응답 안의 박자** — 선택 기능의 형식과 새 항목의 `GameIds` 상수(와 `Game.Data()`의 새 키 접근자)는 Unity가 다시 컴파일한 뒤에야 생긴다. 상수를 쓰는 코드를 반영 스크립트와 함께 넣으면 컴파일이 깨져 반영 스크립트도 돌지 않는다. 그래서 Unity가 열려 있으면 이 차례로 넣는다(단계 1의 쓰임은 `Start/Systems.md`).

| 박자 | 넣는 것 · 하는 것 |
|---|---|
| 0 기능 켜기 | 켤 선택 기능이 있을 때만: `Features.json`의 `enabled`에 ID를 더하고, 같은 박자에 그 기능의 형식을 쓰지 않는 스크립트를 하나 이상 넣거나 고친다(`Features.json`만 고치면 도메인을 다시 읽지 않아 심볼이 켜지지 않는다) → 새로 읽기 → `ProjectSettings/ProjectSettings.asset`의 `scriptingDefineSymbols`에 `GBIBLE_<기능>`, `Client/MomoiProject.Client.asmdef`의 `references`에 `GBible.<기능>`이 생긴 것을 본 뒤 가로. 그 기능의 형식(`Inventory`·`Dialogues` …)을 쓰는 코드는 이 박자에 넣지 않는다 |
| 가 형식 · 반영 스크립트 | 상수 없이 컴파일되는 것: 데이터 클래스 · 원본 클래스 · 이벤트 · 행동 직전 이벤트 · UXML · 반영 스크립트(프로젝트 형식은 `typeof(X)`, ID는 그 스크립트 안의 글자) |
| 나 새로 읽기 | `Logs/MomoiProject/RunTests.request`를 만들고 `GameIds.cs`에 쓸 상수가 모두 생길 때까지 다시 읽는다 |
| 다 상수를 쓰는 코드 | 규칙 함수 · 행동 · Block · `[BindTo]` · 화면 코드. 반영 스크립트가 여기서 만든 행동·Block을 형식으로 쓰면(Bootstrap '새 판 행동' · 개발 명령의 결과 Block) 그 반영 스크립트도 여기서 넣고 **나를 한 번 더** 돈 뒤 그 항목의 상수를 쓰는 코드를 넣는다 |
| 라 테스트 | 규칙 테스트 — `RunTests.request` → `Logs/MomoiProject/TestResults.txt` |

- 반영 스크립트 파일은 박자에 맞게 나눈다: 가에서 넣는 것(밸런싱 값·플레이어 데이터 키·화면·상태 효과)과 다에서 넣는 것(개발 명령·새 판 행동)을 다른 파일(예: `<주제>Seeds.cs`·`<주제>CommandSeeds.cs`)로. 섞으면 가에서 컴파일되지 않는다.
- 새로 읽기: Unity는 요청을 받으면 에셋을 새로 읽어 컴파일하고 테스트를 돌린 뒤 요청 파일을 지운다. 지워지지 않고 남으면 Unity가 닫혔거나 플레이 중·멈춘 것이다. 지워졌는데 상수가 없으면 잠시 뒤 다시 읽고(반영 스크립트는 컴파일 뒤 에디터가 한가해질 때 돈다), 그래도 없으면 `Logs/Editor.log`에서 반영 스크립트 오류를 본다.
- Unity가 닫혀 있으면 첫 박자(0 또는 가)만 넣고 응답을 끝내 개발자에게 Unity를 열어 달라고 한다. 상수 대신 ID 글자를 코드에 쓰지 않는다.

## 11. 개발자가 읽고 바꿀 수 있는 모양

개발자는 코드를 읽지 않는다. 에디터(DB·모니터)에서 읽고, 밸런싱 값을 바꾸고, 테스트한다. DB는 구조를 잠그고 값만 연다(`EditorPolicy` — 잠긴 곳에 "구조(블록·항목 추가·삭제)는 AI에게 요청하세요."가 보인다).

| 누가 | 무엇을 |
|---|---|
| AI | 클래스(어떤 칸이 있나)·행동·Block·`[BindTo]`·프로젝트 DB 종류·로직 쪽 DB 항목과 Block 조립(반영 스크립트)·키워드·화면·프리팹·테스트 도구, 텍스트 키 |
| 개발자 | 값(밸런싱 값·DB 칸·Block 문장 안의 숫자·참조·인스턴스 필드)·레벨 배치·다이얼로그 그래프·에셋·플레이어에게 보일 글의 원문·시험. 로직 쪽 항목의 추가·삭제·로직 변경은 말로 요청한다 |

- **숫자는 에디터에**(1절). 화면 쪽 튜닝 숫자(이동 속도·사거리·끌기를 일으키는 거리)도 원본 인스턴스의 칸이나 밸런싱 값에 두고 프리팹 컴포넌트 필드에 두지 않는다(프리팹은 AI가 다시 만들어 값이 덮인다).
- **고르는 값은 키워드·enum, 가리키는 것은 참조.** 여러 개 고르는 태그·이벤트 조건으로 거르는 값·늘거나 순서가 바뀔 목록은 키워드(`[KeywordGroup]` + `[Keyword(typeof(그룹))]` — 목록은 코드가 원본이고 DB › 키워드 탭은 읽기 전용, 이름을 바꿀 때는 상수 이름만 바꾸고 저장되는 값은 그대로). 규칙 코드가 값마다 다르게 도는 닫힌 목록은 enum(DB에 저장되면 값은 끝에만 더한다).
- "보상으로 줄 아이템"·"소환할 적"·"걸 상태 효과"는 `[DataRef(typeof(…))]` 칸(드롭다운 · 없는 ID 검증 · 지울 때 사용처 표시 · ID를 바꾸면 따라 바뀜). 인스턴스를 가리키면 `[DataRef(typeof(원본 클래스))]`(그 클래스의 인스턴스만), 클래스를 가리지 않으면 `typeof(InstanceData)`, 선택 요소는 규격(`typeof(IStatusData)`). 비우는 것이 뜻이 있는 칸(적 편성의 빈 칸, 비우면 끄는 표)만 `Optional = true`. 그 밖의 고르기 칸: `[PlayerDataRef]`·`[StatRef]`·`[AchievementRef]`·`[EventTypeRef]`·`[FieldPathRoot]`+`[FieldPath]`.
- **효과는 DB에서 문장으로 읽히게.** 가능하면 Block으로 조립한다. 모든 Block에 `[BlockInfo]` 표시 이름·`Category`·`Description`(꼭 적는다 — 개발자가 목록에서 읽는다), 칸이 있으면 `Sentence = "{amount} 피해"`(`{필드}` 자리가 누르면 바뀌는 칸). 행동·이벤트·행동 직전 이벤트에도 한글 표시 이름.
- **칸 정리**: 개발자가 볼 필요 없는 칸 `[Hide]`, 다른 칸에 따라 의미가 생기는 칸 `[ShowIf(nameof(필드), 값)]`, 있을 수도 없을 수도 있는 기능 `[SerializeReference]` 기능 필드(붙이고 떼기는 반영 스크립트로), 뜻이 모자란 칸 `[FieldLabel("한글")]`. 게임 중에 바뀌는 값은 원본이 아니라 판 데이터 클래스에.
- **검사를 검증에 넣는다**: DB 종류는 `ValidateData(IValidationContext)`(안쪽 트리거·결과의 `Validate`도 이어 부른다), Block은 `Validate`. `context.Error`는 빌드를 막고 `context.Warning`은 표시만. 문장은 개발자가 읽고 고칠 수 있게. 비면 안 되는 칸은 필드 규칙의 '필수', 그림 칸은 스프라이트 틀(틀 파일은 `Assets/Dev`라 개발자에게 요청 — `Modules/DB-Editor.md`).
- **개발자 몫은 개발자 도구로**(1절):
  - 레벨 데이터: DB에서 배치하게 하려면 프로젝트 DB 종류에 `[Database("층", Group = "레벨", DeveloperAuthored = true)]` — 이 종류만 개발자가 추가·삭제·ID 바꾸기를 할 수 있다(인스턴스는 잠겨 있어 레벨 배치에 쓰지 않는다). 맵 모양만 보이는 게임(실시간 액션)은 보통 Unity 씬·타일맵에 두고 스폰 지점·이벤트 칸은 컴포넌트로 만들어 규칙 데이터로 읽힌다. **규칙이 지형을 읽는 칸 게임**(택틱스·퍼즐·로그라이크)은 지형을 이 레벨 DB 종류의 칸(글자 줄 `rows` 등)에 둔다 — 규칙(서버·규칙 테스트 포함)은 씬을 읽지 않는다. 타일맵으로 그리게 하려면 AI가 '타일맵 → 그 DB 항목' 굽기 도구를 만든다. **대화 중심 게임**의 레벨 배치는 이벤트 표(`DeveloperAuthored` 종류 — 언제·어디서·조건·열 다이얼로그)와 다이얼로그 그래프다.
  - 에셋: 그림·소리가 필요한 곳은 반영 스크립트에서 `AssetRequests.Sprite(경로, 너비, 높이, 쓰는 곳, 느낌)`·`Audio(경로, 쓰는 곳, 초)`·`Request(경로, 쓰는 곳)`로 임시 에셋과 넣을 것 목록을 만든다. 화면·DB는 그 경로를 바로 쓴다 — 개발자가 에셋 관리에서 진짜 파일을 넣으면(같은 자리·GUID 유지) 다시 연결할 필요가 없다. 경로는 종류별 폴더(그림 `Assets/Dev/Art`·소리 `Assets/Dev/Audio`·글꼴 `Assets/Dev/Fonts` …). 보고에 "넣을 에셋(경로·크기·쓰는 곳)"을 적는다.
- 플레이어에게 보일 이름은 텍스트 `<ID>.name`이다 — 반영 스크립트에서 `TextSheetTools.FillCodexNames(TextSheetTools.EnsureSettings())`로 키를 만들고 원문은 명세서·개발자 답으로 채운다. 넘길 때는 시험하는 법과 검증 오류 찾는 법(사이드바 아래 "검증 오류 n건" — 검색 칸에 `invalid`)을 알린다.

## 12. 테스트할 수 있게 · 검증 · 보고

**규칙 테스트** — 규칙(행동·규칙 함수·Block)을 만들거나 고치면 `Tests`에 테스트를 하나 이상 둔다. 세션을 손으로 만든다: `new GameSession(new SessionOptions { Seed = 1 })` → 플레이어 데이터 `Data.Define` · 밸런싱 값 `session.Balance.Define` · 상태 효과 `session.Statuses.Define(StatusDefinition)` · 패시브 효과 `session.Passives.Define(PassiveDefinition)` · 가중치 표 `session.Tables.Define(WeightTableDefinition)`(DB 항목 객체를 만들었으면 `ToDefinition()`) · 액티브 효과 `session.Abilities.Define(항목.ToUsable())` · 원본 `session.DefineInstance(id, 값)`(사용 기능이 붙은 원본은 `Game.Use(인스턴스 ID, …)`용으로도 등록) · 규칙이 `Game.Entry`로 읽는 DB 항목은 `ScriptableObject.CreateInstance<T>()` + `EditorAssignId(id)`로 만들어 `session.Entries`·`EntriesOfType`에. 그다음 Rules의 등록 함수를 부른다.
- 플레이어용 실패는 `Assert.Throws<GameFailure>`(NUnit은 정확한 형식만 잡는다). Undo 뒤의 값(`session.Undo()`)과, 한 입력에 따라오는 단계가 Undo 한 번에 돌아가는지도 본다.
- 시간이 흐르는 규칙(예약·상태 효과 주기·`Ticked`)은 `session.Advance(초)`로 흘린다(`EndFrame` 한 번은 8틱에서 잘린다).
- 멀티 규칙 테스트는 `Modules/Multiplayer.md`(플레이어마다 데이터 `DefinePerPlayer`·`AddPlayer`·`actorId`·`session.ActingAs`).

**Unity 상태는 파일로 읽는다**(AI는 창을 볼 수 없다 — 개발자에게 묻기 전에 본다).
- DB 상태 `Logs/MomoiProject/DbStatus.txt` — 검증 오류·경고·'적용 전' 변경(컴파일 뒤·DB가 바뀔 때 다시 쓰인다).
- Unity 로그 `Logs/Editor.log`(Unity 6.6은 프로젝트 안) — 컴파일 경고·`[MomoiProject]` 알림·반영 스크립트 결과.
- 테스트 돌리기: `Logs/MomoiProject/RunTests.request`를 만든다(비우면 프로젝트 테스트, `all`이면 GBible 것까지, 줄마다 어셈블리 이름) → `Logs/MomoiProject/TestResults.txt`(통과·실패, 메시지·호출 위치). Unity를 연 채로 배치 모드(`-batchmode`)는 쓰지 않는다.
- 화면 플레이: `Logs/MomoiProject/Play.request`(열기·누르기·테스트 명령·찍기·`record` 단계)를 만들고 `Logs/MomoiProject/PlayResults.txt`와 찍은 그림(`Captures/*.png`)을 읽는다(단계 문법은 `Modules/Testing-Assets.md`). 화면을 만들거나 고치면 둘러보기가 오류 없이 끝나고 그림이 `Modules/UI-Design.md`대로일 때까지 고친 뒤 넘긴다. 요청 파일이 오래 남으면 에디터가 모달 창에서 멈춘 것이다(1절).
- 응답을 끝낼 때 컴파일 검사 훅(`.claude/hooks/compile-check.ps1`)이 돈다. 오류가 나오면 고친 뒤 끝낸다(세 번 막힌 뒤에도 남으면 보고에 적는다).

**개발자가 런타임에 시험할 환경**을 프로젝트마다 만든다(자세히 `Modules/Testing-Assets.md`).
- **테스트 씬**: 단계 1에서 한 반영 스크립트로 `GameSceneSetup.Ensure("Assets/Dev/Scenes/<이름>.unity", firstInBuild: true)`(없을 때만 빈 씬(카메라·빛) + 빌드 목록) 다음 `TestSceneSetup.Ensure(copyFrom: 그 경로, scenario: "")` — 게임 씬을 복사해 `Assets/MomoiProject/Scenes/Test.unity`를 만들고 컴포넌트 `TestScene`(시작 상황·시드·따로 슬롯·시간 배속·테스트 패널)을 붙인다. 이미 있으면 건너뛰고 `copyFrom`이 없으면 빈 씬이 되므로 **게임 씬을 먼저** 만든다. 게임 씬은 이때만 AI가 만들고 그 뒤 배치는 개발자 몫이다.
- **테스트 명령** = DB › 개발 명령(`DebugCommandData`): 주입(인스턴스 넣기·자원 주기·패시브 효과 얻기·상태 효과 걸기·적 만들기)과 발동(이벤트 쏘기)을 결과 Block으로 조립한다 — 문장 안의 값은 개발자가 드롭다운으로 바꾼다. 기본 Block이 없는 것(프로젝트 행동 실행)만 그 항목의 `[BindTo]`(안에서 `Game.Do(new 행동())`) — `[BindTo]` 명령에는 값 칸이 없으므로 값이 필요한 명령은 프로젝트 결과 Block(`Reward`)으로. 모두 행동으로 돌아 Undo·기록이 남는다. 반영 스크립트로 만들고 `category`로 묶는다(예: "판"·"조각"·"적"·"상황").
- **테스트 상황** = 지금 플레이어 데이터·시드·게임 시각을 이름 붙여 저장한 파일(`TestScenarios`, `Assets/MomoiProject/Data/Tests/`). 개발자가 패널·모니터에서 저장한다. AI는 명세서 13절·버그 보고의 상황을 테스트 명령으로 만들어 두고 저장 방법을 알린다. 규칙 테스트는 같은 상황을 코드로 다시 만든다.
- 로직 샘플과 요청으로 더한 조각마다 얻기·쓰기·걸기 테스트 명령을 만든다.
- 테스트 도구는 출시 빌드에 들어가지 않는다(`session.Debug.Enabled`가 거짓이면 명령이 생기지 않고, `TestScene`은 개발 빌드에서만 패널을 띄운다).

## 13. 문법 밖 기믹

- 효과는 보통 "언제(즉시·발동·지연·지속) + 누구에게(대상 고르기) + 무엇을(데이터 바꾸기·만들기/없애기·행동 직전 이벤트·선택 요구·비용) + 안전장치(연쇄 제한)"로 쪼갠다. 쪼개지면 4절 순서로 만든다.
- 문법 안으로 보는 것: 화면이 판정하고 결과를 행동으로 보내는 것(물리 충돌·투사체 반사·벽에 부딪힘·미니게임 — 판정 보고 행동), 같은 세션 안의 되감기(`session.UndoTo(지점)`), 현실 시각(`Game.Now`), 큰 수(`BigNumber`).
- [필수] 쪼개지지 않는 것(저장을 넘어 과거로 되감기, 되감은 뒤 난수를 다시 굴리기, 규칙이 화면의 결과 없이 물리 결과를 알아야 하는 것 …)은 만들기 전에 표시하고 묻는다: 무엇이 문법 밖인지, 어떻게 만들 수 있는지(화면 쪽·별도 시스템·근사), 각각의 비용.

## 14. 데이터 구역·저장·멀티

- 판(한 번의 플레이)에만 있는 것은 **Session** 구역(기본 `run` = RunState), 판이 끝나도 남는 것은 **Meta** 구역(기본 `profile` = Profile). 새 플레이어 데이터는 DB › 플레이어 데이터에 반영 스크립트로 만들고 구역을 고른다.
- 저장은 DB › Bootstrap의 판 저장 설정대로 저절로 된다 — 저장 코드를 쓰지 않는다. 새 판은 **행동 밖**에서 `GBibleRuntime.NewRun(session, 시드)`(판 값을 처음으로 + 판 저장 파일 지움 — 행동 안에서 부르면 예외) 다음 새 판 행동, 또는 `StartNewRun`(새 판 행동만 돌리면 지난 판의 값·Undo 기록·`run.json`이 남는다). 판을 여는 일은 게임에서 한 번만 돈다(Bootstrap '시작할 때 이어 하기' + '새 판 행동', 또는 타이틀 화면). 이어 하기 뒤에는 판이 이미 끝난 판인지 판 데이터 값으로 본다(자세히 `Modules/Save-Settings.md`).
- 세이브 슬롯이 여럿이면 `GBibleRuntime.UseSlot`. 기본은 슬롯 하나 = 프로필 + 판 묶음이라 칸마다 프로필이 따로다. 판이 끝나도 남는 것(앨범·해금·본 엔딩)이 칸을 넘어 함께인 게임은 Bootstrap '세이브 슬롯이 프로필을 함께 씀'(프로필 하나 + 판 N칸). 어느 쪽인지는 만들기 전에 묻는다(1절).
- [필수] 출시 뒤 저장 구조를 바꾸면 DB › 개발 › 저장 변환에 줄을 더한다(필드 이름을 바꾸기 전에 확인). DB 항목 ID가 든 글자 필드에 `[DataRef]`를 붙여 두면 ID를 바꿔도 따라간다.
- 기기마다 하나인 것(음량·언어·화면·키)은 DB › 설정(`GameSettings`). [필수] 판 규칙에 영향을 주는 값은 설정에 두지 않는다.
- **멀티**(1절): `Modules/Multiplayer.md`를 그대로 따른다(나중에 고치면 데이터 구조부터 바뀐다). 요지: 판정은 행동 안에서만 · 플레이어마다 칸(숨길 것은 Owner 키) · 서버 규칙(`Validate`) · 연출은 `SubscribeAfterAction` · 실시간 움직임은 `NetTransformSync` · 시험 모드로 지연을 넣어 확인. [필수] **데이터 귀속**: 기기(클라이언트)에는 설정만, 도전과제는 Steam 계정, 그 밖의 모든 것은 서버다 — 멀티 게임의 진행을 클라이언트 프로필에 두지 않는다(위의 판·프로필 구분은 혼자 하기와 서버 세션 안의 것이다).

## 15. 정해진 숫자

| 무엇 | 값 |
|---|---|
| Undo 보관 수(행동 단위) | 새 DB 기본 200(Bootstrap, 0 = 제한 없음 — 옛 값이 계속 쌓인다) |
| 상태 효과 주기가 밀렸을 때 한 번에 | 8번 |
| 가중치 표 안쪽 표 깊이 | 8 |
| 고정 틱 한 프레임 최대 | 8틱(배속이면 8 × 올림(배속), 최대 128틱 — `GameSession.TickLimit`, 남은 시간은 버림) |
| 플레이 중 DB 반영(밸런싱 값·가중치 표) | 0.5초 |
| 화면 기준 크기 | 1920×1080(px) |
| 알림 | 2.5초, 최대 4줄 |
| 연출 `done` 기다림 · 코루틴 연출의 한 걸음 | 30초(실제 초, 게임이 멈춘 동안은 세지 않음 — 넘으면 경고 후 다음) |
| 기록(Journal) 보관 줄 수 | 기본 4096줄(고리 버퍼 — Bootstrap › 고급 '기록 보관 줄 수') |
| 정수로 맞추는 반올림 | 0에서 먼 쪽(2.5 → 3, −2.5 → −3 — `GameNumbers.Round`). `Get<int>`·정수 필드에 넣는 값·중첩·곡선·설정 단위·Steam INT 통계가 모두 같다 |
| 숫자 비교의 같음 | 차이 1e-9 이하(1000을 넘는 수는 그 크기의 1e-12배 — `FieldOps.Near`). 일치·이상·이하·초과·미만·비용이 모두 같다(0.1 × 10 = 1) |

## 16. 자주 틀리는 것

틀린 것 → 고칠 것. 본문에 있는 것은 다시 적지 않았다.

1. 값 칸을 화면 코드로 그렸다 → UXML `binding-path`. 코드가 글을 쓰는 Label에 `binding-path`도 달면 다시 그릴 때마다 덮인다(둘 중 하나만).
2. 같은 ID에 `[BindTo]`를 둘 → 모두 돌고 순서가 정해지지 않는다(검증 경고).
3. 인스턴스(원본) 칸에 조건·트리거 Block을 두려 함 → 인스턴스에는 사용 기능(`Usable`)만. 발동이 필요하면 패시브 효과·상태 효과·프로젝트 DB 종류.
4. 놓인 순서가 결과를 바꾸는 조각을 보통 패시브 효과로 → 등록 순서로 발동한다. '놓인 것마다'(`perElement`)를 켠다.
