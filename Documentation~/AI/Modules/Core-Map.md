# Core-Map — 무엇으로 만드나

찾아보는 문서다. 끝까지 읽지 않고 하려는 일의 낱말로 찾는다(예: `grep -n '쿨다운\|지속' Modules/Core-Map.md`).

## 1. 하고 싶은 일 → 쓸 것 → 문서

'문서' 칸은 `Modules/` 아래 이름이다. 여기 없으면 `Modules/Core.md` 2절의 순서로 만든다. 기능·Block·행동 직전 이벤트의 이름은 DB·화면에 보이는 그대로이고, 보고할 때도 이 이름을 쓴다.

### 1-1. 데이터·행동·시간

| 하고 싶은 일 | 쓸 것 | 문서 |
|---|---|---|
| 게임 중 바뀌는 값(판·프로필) | `[Serializable]` 클래스 + DB › 플레이어 데이터(`run` = 판, `profile` = 프로필) · `Game.Data().Run` | Data |
| 값 바꾸기 · Undo · "이번 턴 처음으로" | 행동 안에서 필드를 그냥 고친다 · `session.Undo()` · `HistoryMark`·`UndoTo` | Actions-Time |
| 플레이어 입력 하나 | `GameAction` + `Game.Do` | Core-Rules 2-2 · Actions-Time |
| id로 찾기 · 새 id | `Game.Find<T>`·`All<T>(키)` · `Game.NewId`·`NewIds` | Data |
| 판 ↔ 프로필로 객체 옮기기 | 한 행동에서 빼고 넣는다 · 새 개체면 `CopyInstance` + `NewId` | Data 2-7 |
| 규칙에서 DB 항목의 칸 읽기 | `Game.Entry<T>(id)`·`Entries<T>()` | Data |
| 행동이 끝나기 직전 재계산(시야·합계) | `session.Actions.Committing` | Actions-Time |
| 결정론 난수 · N% 확률 | `Game.Random("흐름")` · `Game.Chance`·조건 '확률' | Actions-Time |
| 일시정지·배속·게임 시계 | `GameTime.Pause`·`SetSpeed` · `session.Clock` | Actions-Time |
| 실시간 게임의 같은 시간 규칙 | Bootstrap '초당 틱 수' → `session.Ticked`·`TickAlpha` | Actions-Time |
| 예상 피해 · "낼 수 없음" 이유 | `Game.Preview`·`Game.CanDo` | Actions-Time |
| 물리·충돌·투사체·미니게임 판정 | 판정 보고 행동 | Core-Rules 2-6 · Actions-Time 8절 |
| 현실 시각(오프라인 보상·스태미나·일일 초기화) | `Game.Now`·`Game.Day` · 정산은 `GBibleRuntime.RunLoaded`·새 판 행동에서 | Actions-Time |
| 시드 입력 · 일일 도전 | `GBibleRuntime.NewRun(session, RandomStreams.SeedOf(글자))` | Actions-Time |
| 수치 수십 개를 시트로 한꺼번에 | 표 파일 내보내기 · 가져오기 | Actions-Time 10절 |
| 판 이어 하기·저장·새 판 | Bootstrap '판 저장' · `GBibleRuntime.NewRun`·`StartNewRun`(행동 밖) | Save-Settings |
| 출시 뒤 저장 구조 변경 | DB › 저장 변환 · `options.Migrations` | Save-Settings |
| 세이브 슬롯 1·2·3 | `GBibleRuntime.UseSlot` · Bootstrap '세이브 슬롯이 프로필을 함께 씀' | Save-Settings |
| 판 밖의 일(로비·상점·일일 임무) | 판 밖의 행동이 프로필을 바꾼다 + '프로필도 행동마다 저장'(멀티는 서버 — Multiplayer) | Save-Settings |
| 설정(음량·언어·화면) · 키 바꾸기 | DB › 설정 + `GameSettings` · 선택 기능 입력 `GameInput` | Save-Settings |
| 게임 안 달력·시각 | 판 데이터에 날짜·시각, 하루 넘김 행동이 이벤트를 쏜다 | Data |

### 1-2. 규칙·효과

| 하고 싶은 일 | 쓸 것 | 문서 |
|---|---|---|
| 일이 일어났다고 알리기 | `[GameEvent]` + `Game.Events.Publish` · 받기 `Subscribe`(규칙)·`SubscribeAfterAction`(연출) | Triggers-Outcomes |
| 언제 → 무엇을(효과 조립) · 조건 | 트리거 → 결과 · 조건 Block · `SimpleCondition` | Triggers-Outcomes |
| 그 항목만의 결과 | `[BindTo]` 함수 · `Reward` 클래스 | Triggers-Outcomes |
| 대상의 숫자 필드 바꾸기(배수 +1·카운터 −1) | 효과 '필드 바꾸기' | Triggers-Outcomes |
| 딕셔너리 항목·목록의 id 요소 가리키기 | 필드 경로 `stock[potion]`·`units[hero].hp` | Triggers-Outcomes |
| 핵심 동사(피해·회복·이동 …) | 규칙 함수 + 행동 직전 이벤트 `Game.Intercept` | Core-Rules 2-3 · Stats-Abilities |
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
| 패시브 효과로 안 되는 "언제 → 보상" 종류(퀘스트·일일 미션) | `[Database]` `GameData` + 감시 등록 | Custom-Features 6절 |
| 자리(옆 칸·같은 줄·맞은편·석판 무늬) · 빌려 쓰기 | `Placement` · 대상 '자리로 고르기'·조건 '자리 검사' · 결과 '빌려 쓰기' | Grid-Placement |
| 칸 단위 맵 · 길찾기 · 시야 · 1e308을 넘는 수 | `Grid` · `BigNumber` | Grid-Placement |
| 열린 상자·잡은 보스·스위치 | `Game.SetWorld` · 컴포넌트 '월드 상태 연결' | View-Scenes |
| 효과로 되감기("두 턴 전으로") | `Game.MarkRewind`·`Rewind`(싱글도) | Multiplayer 6절 |
| 효과 문장을 갈래로 쪼개기 | 기믹 갈래 → 부품 | Gimmicks-List |

### 1-3. 콘텐츠·숫자·뽑기

| 하고 싶은 일 | 쓸 것 | 문서 |
|---|---|---|
| 같은 모양의 원본 여러 개(카드·몬스터·아이템) | 원본 클래스 + DB › 인스턴스 · `CopyInstance`·`InstancesOf<T>` | Data |
| 등급·속성·태그 | `[KeywordGroup]` + `[Keyword(typeof(그룹))]` | Data |
| 칸 숨기기 · 조건부로 보이기 | `[Hide]`·`[ShowIf]` | Data |
| 개발자가 고칠 숫자 · 층마다 오르는 값 | DB › 밸런싱 값 → `Game.Balance(id[, 단계])` · `BalanceSum`·`BalanceCount` | Progress-Balance |
| 드롭·보상·조우 · 천장 · 확률 공개 | DB › 가중치 표 → `Game.Roll` · '가중치 표에서 주기·고르기' · `session.Tables.Chances` | Progress-Balance |
| 보상 후보 +1 · 다시 뽑기 | `countBonus` · `Game.RerollChoice`·`CancelChoice` | Progress-Balance |
| 플레이어에게 보일 실패 | `throw Game.Fail(키, 기본 문장, (이름, 값))` | Core-Rules 2-4 · Progress-Balance |
| 한 번 달성 · 쌓는 숫자(처치 수) | DB › 도전과제 · DB › 로그 | Progress-Balance |
| AI가 DB 항목 만들기·고치기·지우기 | DB 반영 스크립트 | DB-Editor 5절 |
| 필수 칸 · 스프라이트 틀 | 필드 규칙 · 스프라이트 틀 파일 | DB-Editor |
| 스탠딩 그림 하나로 얼굴 아이콘 · 여러 크기의 칸 | DB › 그림 피벗 + `KitPicture` | UI-List 4절 |
| 끝이 부드럽게 사라지는 스크롤(막대는 옵션) | `KitScroll` | UI-List 5절 |
| 줄(설정 · 스탯 · 저장 칸) · 하나 고르기(메뉴 · 켬과 끔) · 목록 칸 | `KitRow` · `KitTabs` · `KitFrame` | UI-Kit-Basics 7 · 3절 · UI-List 1절 |
| 스킬 · 핫키 · 장비 칸 · 쿨타임 덮개 | `KitSlot`(`Cool`) | UI-Kit-Basics 8절 |
| 마우스를 올리면 뜨는 설명 | `KitTip` | UI-Kit-Basics 6절 |
| 끌어서 값을 바꾸는 슬라이더(음량 · 수량) | `kit-slider` | UI-Kit-Gauge 4절 |
| 스킬트리 · 해금 그래프 | `KitGraph` | UI-Kit-Board 1절 |
| 타일로 된 맵의 미니맵 · 전체 지도 · 가 보지 않은 곳 덮기 | `KitMap` · `KitMapCover` | UI-Kit-Board 2절 |
| 레벨·이벤트 표를 DB에 | 프로젝트 DB 종류 `[Database("층", Group = "레벨")]` | Core-Rules 6절 · DB-Editor 7절 |

### 1-4. 화면·연출·글·소리

| 하고 싶은 일 | 쓸 것 | 문서 |
|---|---|---|
| 화면 위에 화면 · 화면 바꾸기 · 여러 화면이 함께 쓰는 배경 | `GameScreens.Open`(쌓기) · `Swap`(층 바꾸기) · DB › 화면 '함께 깔 배경' | UI-Screens 3-1 |
| 화면(HUD·상점·타이틀) | UXML + DB › 화면 + `[BindTo(GameIds.Screen.X)] : GameScreen` · `ScreenSetup.Ensure` | UI-Screens |
| 값을 보이기만 하는 칸 | UXML `binding-path`(`run:gold`·`run:gold@hud.gold`·`@hud.endTurn`) | UI-Screens |
| 버튼 → 행동 · 데이터 목록 → 칸 목록 | `OnClick` · `GameScreens.Do` · `List<T>`·`Item` | UI-Screens |
| 설정·확인·고르기·일시정지·슬롯·알림 화면 | 프로젝트가 만든다 — 잇는 곳 | UI-Screens 8절 |
| 시간에 따라 바뀌는 칸 · 연출을 UI 칸 위에 | `GameScreen.Tick` · `GameView.FindElement` + `GameScreens.Overlay` | UI-Screens |
| 화면 배치 · 레이아웃 · 디자인 · 글꼴 | 대전제 · 흐름 · 무엇을 더 읽나(0절) | UI-Design |
| 씬 오브젝트 그리기(캐릭터·카드) | `GameView.Redraw`·`ViewList`·컴포넌트 '데이터 연결' | View-Scenes |
| 걷고 때리는 2D 스프라이트 캐릭터(시트의 프레임 애니메이션) | `SpriteFigure`(프로젝트에 만든다) | View-Scenes 7-7 |
| 기법이 닿는 대상(화면 UI·2D·3D) · 2D와 3D를 섞은 장면 | 대상 표 | View-Scenes 9절 |
| 연출을 차례로 · 그동안 입력 막기 · 막지 않는 연출 | `SubscribeAfterAction` → `GameView.Present` · `GameView.Busy` · `GameView.Play` | View-Scenes |
| 씬 바꾸기 | 판 데이터의 씬 필드 + Bootstrap '씬 흐름' · `GameScenes.Transition` | View-Scenes |
| 3D 배경 위의 2D 스프라이트(탑다운 필드 — 지형 · 붓 자국 · 물 · 전장의 안개 · 그림자 · 투과) | 3D 필드 키트(프로젝트에 복사) · `FieldBuilder` | Field-3D |
| 플레이어에게 보일 글 · 번역 · 조사 | 텍스트 표 · `Texts.Get` · `GameLanguage.Set` | Text |
| 대사 · 선택 · 컷신 연출 · 이야기 흐름(지도) | 선택 기능 다이얼로그 — 스토리 지도 · 장면 그래프 · 씬 모니터 | Dialogue |
| 새 연출 노드 · 무대 층 · 선택지 방식 · 지도를 게임에 잇기 | `EffectNode` · `IStageLayer` · `IChoicePresenter` · `StoryLink` | Dialogue-Extend |
| 겹치는 가방 | 선택 기능 인벤토리(하나하나 다른 아이템은 객체 목록 — Core-View 2절) | Inventory |
| 아이템을 집고 옮기고 나누는 조작 · 창고 · 상자 · 상점 · 단축키 | 기본 조작 | Inventory 5절 |
| 소리 | `GameAudio.PlayBgm`·`PlaySfx` | Audio |
| 그림 · 소리 받기 · 정리 · 스파인 · 프리팹 | `Inbox/` · DB 칸에 잇기 · DB › 프리팹 | Testing-Assets 7절 |

### 1-5. 시작·도구·테스트·온라인

| 하고 싶은 일 | 쓸 것 | 문서 |
|---|---|---|
| 새 프로젝트 준비(시작 설정·`GameIds`·세션 옵션·asmdef) | 시작 설정 · `Client/Bootstrap.cs` | Setup |
| 선택 기능 켜기 | `ProjectSettings/MomoiProject/Features.json` | Setup 9절 · DB-Editor 5-2 |
| 플레이 중 값·기록 보기와 고치기 · 이벤트 호출 | 통합 모니터 | Hub · Hub-Board · DB-Editor 10절 |
| 게임 씬 · 테스트 씬 · 테스트 상황 · 테스트 명령 · 자동 시뮬레이션 | `GameSceneSetup`·`TestSceneSetup`·`TestScenarios` · DB › 개발 명령 | Testing-Assets 3절 |
| 꺼 둔 시간·날짜 넘김 시험 | 개발 명령 '시간 › 현실 시각 +1시간'(`TestClock`) | Testing-Assets |
| 밸런싱 기준을 벗어난 값 경고 | `[BalanceCheck("기준 이름")]` | `Work/Balance.md` 3절 |
| 규칙 테스트 · Unity에 테스트·플레이 요청 | `new GameSession(…)` · `RunTests.request`·`Play.request` | Testing-Assets 2 · 4절 |
| 지금 게임 · 씬 · 오류의 상태 · 통합 모니터의 명령을 AI가 누르기 · 창 열기 · 번역 시트 · 출시됨 · 처음 상태로 되돌리기처럼 개발자가 말로 부탁한 에디터의 일 | `Editor.request` · `[EditorTask]` | Testing-Assets 2-7 |
| 멀티(시험 모드·직접 접속·친구 방·매칭큐) | `GameNet` | Multiplayer |
| Steam(도전과제·Cloud·친구 방) | 선택 기능 Steam · `GameSteam` | Steam |

## 2. 이미 있는 Block

코드 없이 DB에서 조립한다. 자세한 칸은 Triggers-Outcomes·Stats-Abilities·Statuses-Choices·Custom-Features·Grid-Placement.
- 트리거: 이벤트 받기 · 조건 충족 · 사용 · 행동 직전 이벤트 받기 · AND/OR/NOT.
- 조건: 필드 검사 · 플레이어 데이터 검사 · 배열·리스트 항목 검사 · 비교(로그 값) · 도전과제 달성 · 상태 효과 검사 · 확률(%) · 사용자 필드 검사 · 자리 검사(다이얼로그를 켜면 이야기 플래그 · 이야기 숫자).
- 결과: 플레이어 데이터에 주기 · 로그에 기록 · 대상에게 효과 · 선택 요구 · 행동 직전 이벤트 고치기 · 이벤트 쏘기 · 비용 내기 · 가중치 표에서 주기 · 가중치 표에서 고르기 · 빌려 쓰기(다이얼로그를 켜면 이야기 플래그 정하기 · 이야기 숫자 더하기 · 이야기 노드 끝내기).
- 대상: 사용자 자신 · 플레이어 데이터 목록 · 이벤트의 개체 · 조건으로 거르기 · 상태 효과로 거르기 · 무작위 n개 · 정렬해서 n개 · 자리로 고르기(이어 붙이면 차례로).
- 효과: 상태 효과 걸기·풀기·줄이기 · 스탯 보정 · 스탯 보정 떼기 · 필드 바꾸기. 피해·회복 같은 동사 효과는 프로젝트가 `Effect<T>`로 만든다.

## 3. DB 종류

문서의 'DB › 이름'은 그 DB 종류다. 개발자가 통합 모니터 › DB에서 보는 것은 값이 채워진 종류이고, 나머지는 AI가 다룬다(`Modules/DB-Editor.md` 2절).

| 종류 | 형식 | 상수 | 문서 |
|---|---|---|---|
| Bootstrap 칸 | `GameDatabase`(항목이 아니라 DB 에셋의 값) | — | Setup |
| 키워드 · 클래스 · 이벤트 | (코드) | — | Data · Triggers-Outcomes |
| 플레이어 데이터 · 설정 · 로그 | `PlayerDataEntry` · `SettingData` · `StatData` | `GameIds.PlayerData`·`Setting`·`Stat` | Data · Save-Settings · Progress-Balance |
| 화면 설정 · 도전과제 | `ScreenSettingsData`(하나만) · `AchievementData` | — · `GameIds.Achievement` | UI-Screens · Progress-Balance |
| 액티브 효과 · 상태 효과 · 패시브 효과(선택 요소) | 프로젝트의 `AbilityData`·`StatusData`·`PassiveData`(규격 `IUsableData`·`IStatusData`·`IPassiveData`) | `GameIds.Ability`·`Status`·`Passive` | Stats-Abilities · Statuses-Choices · Custom-Features |
| 밸런싱 값 · 가중치 표 | `BalanceData` · `WeightTableData` | `GameIds.Balance`·`WeightTable` | Progress-Balance |
| 화면 · 인스턴스 · 프리팹 | `ScreenData` · `InstanceData` · `PrefabData` | `GameIds.Screen`·`Instance`·`Prefab` | UI-Screens · Data · Testing-Assets |
| 스프라이트 틀 | `SpriteFrameData` | `GameIds.SpriteFrame` · `GameIds.SpriteSize.<틀>.<크기>` | DB-Editor |
| (프로젝트가 만든 종류) | `GameData` 상속 + `[Database]` | `GameIds.<이름>` | Custom-Features |
| 개발 명령 · 저장 변환 · Steam | `DebugCommandData` · `SaveMigrationData` · `SteamData` | — | Testing-Assets · Save-Settings · Steam |
| 다이얼로그 시스템 › 이야기 설정 · 대화 배경 | `StorySettingsData` · `StoryBackgroundData`(선택 기능) | — | Dialogue |

- DB 항목이 적용되면 `GameIds.cs`가 다시 만들어지고, 상수는 그 뒤 Unity가 다시 컴파일해야 쓸 수 있다(`Modules/DB-Editor.md` 5-2). 상수 칸이 '—'인 종류도 항목이 있으면 `GameIds.<클래스 이름에서 Data를 뺀 것>`(`GameIds.DebugCommand` …)이 생긴다. 항목 이름(플레이어에게 보일 글)은 텍스트 `<ID>.name`.
- 'DB' 그룹의 로직 종류와 도전과제·로그는 항목이 없으면 탭이 숨는다(반영 스크립트로 항목을 만들면 나타난다).
- DB는 열 때·바뀔 때 검증한다. 오류가 하나라도 있으면 빌드가 막힌다.

## 4. 정해진 숫자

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

## 5. 구조와 한 판의 흐름

```
GBible.Core (Unity 없음 — 서버·테스트에서도 돈다)
  GameSession ─ Data · Actions(행동·Undo) · Events · Triggers · Journal · Abilities · Attributes · Statuses
                · Schedules · Choices · Balance · Tables · World · Stats · Achievements · Random · Clock
  GameApi(= Game) ─ 게임 코드의 창구
GBible.Unity ─ GBibleRuntime · DB(GameData 종류) · GameView · GameScreens · ViewList · GameSettings · GameScenes
               · GameTime · GameAudio · Texts · GameLanguage
선택 기능(AI가 Features.json으로 켠다): 다이얼로그 · 인벤토리 · 입력(키 바꾸기) · Steam
선택 요소(상태 효과 · 패시브 효과 · 액티브 효과): 엔진은 GBible, DB 종류는 프로젝트가 템플릿에서 들인다
에디터: 통합 모니터(대화 · 질문 · 지금 · DB · 기록 · 명령) · 시작 설정 · DB 반영 스크립트 · 표 파일
테스트: 테스트 씬 · 테스트 상황 · 테스트 명령 · 자동 시뮬레이션
멀티: NetServer · NetClient · NetHub(매칭큐) · 전송(메모리·WebSocket·Steam 릴레이) · GameNet · NetTransformSync
```

- **켤 때**: `GBibleRuntime.Start`가 DB를 읽어 세션을 만든다 — Bootstrap 옵션 → `Configuring` → 세션 → DB의 정의 등록·프로필 불러오기 → `SessionCreated`(모든 세션 — `Bootstrap.RegisterRules`) → `Started`(화면 세션에만 — `Bootstrap.Started`) → '시작할 때 이어 하기'면 판 불러오기(→ `RunLoaded`), 아니면 새 판 행동. 그래서 판 데이터를 읽는 켤 때 일은 `Started`가 아니라 `RunLoaded`·새 판 행동에서 한다.
- **한 바퀴**: 입력 → `Game.Do(행동)` → ① 대상 필드를 id로 지금 데이터에서 다시 찾는다 → ② `Run`: 값을 바꾸고 이벤트를 쏜다(이벤트를 받는 규칙·트리거 결과도 여기서 돈다 — `Publish`는 받는 쪽을 모두 부른 뒤 돌아온다) → ③ 끝: Sync가 Undo 한 단위로 기록하고 조건을 다시 평가한다 → 연출이 ③ 뒤에 이벤트를 쏜 순서대로 받는다 → 프레임 끝에 화면이 바뀐 값을 한 번 그린다. 실패하면 ②의 변경이 모두 취소되고 연출은 오지 않는다.
- 세션은 씬과 상관없이 산다(DontDestroyOnLoad의 `[MomoiProject]` 오브젝트). 씬을 바꿔도 플레이어 데이터·Undo 이력·로그는 그대로다.
