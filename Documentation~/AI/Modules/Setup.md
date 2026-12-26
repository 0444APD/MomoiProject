# 시작하기 — 설치 · 자동 시작 · Bootstrap · GameIds · 선택 기능 · Claude Code 파일

GBible을 Unity 프로젝트에 넣고, 시작 설정이 무엇을 만드는지, 게임이 켜질 때 세션이 어떻게 준비되는지, 그 준비에 게임 코드를 어디에 끼우는지(Bootstrap)를 다룬다.
새 프로젝트를 시작할 때, Bootstrap 칸·`Bootstrap.cs`를 고칠 때, 선택 기능을 켤 때, `GameIds` 상수가 안 보일 때 읽는다.
코드 안의 이름(네임스페이스·어셈블리·클래스)은 `GBible`, 버튼·창에 보이는 이름은 `MomoiProject`다. 언제 무엇을 만드나는 `Start/Systems.md` 1절이 가진다.

## 1. 핵심 규칙

- [필수] 패키지 폴더(`Packages/com.momoi.gbible`) 안에는 게임 코드를 두지 않는다(통합 모니터의 이벤트 · 행동 목록은 `Assets/MomoiProject/Code` 안의 스크립트에서 모은다).
- [필수] 개발자가 바꿀 시작 숫자(체력·골드·슬롯 수)는 클래스 초기값에 적지 않고 판을 여는 행동(`StartRun`)이 밸런싱 값에서 넣는다.
- [필수] 같은 세션에 같은 등록을 두 번 하면 두 번 발동한다. `RegisterRules`에서 부른 등록 함수를 `Started`·`GameNet.ServerStarted`·`RoomStarting`에서 또 부르지 않는다.
- [필수] 게임 씬은 단계 1에서 반영 스크립트로 **처음 한 번만** 만든다. 그 뒤 배치는 개발자 몫이다(2절).
- Bootstrap 칸에 있는 값을 코드(`Configuring`)로 또 정하지 않는다. 코드가 이겨서 칸의 값이 먹지 않는다.

## 2. 설치와 시작 설정

1. (개발자) 저장소를 `Packages/com.momoi.gbible`에 받는다(embedded 패키지 — 원격 `https://github.com/0444APD/MomoiProject`, 배포 브랜치 `master`): `git clone https://github.com/0444APD/MomoiProject.git Packages/com.momoi.gbible`. 게임 프로젝트가 git 저장소면 `git submodule add`로 같은 자리에. Package Manager의 git URL 설치는 쓰지 않는다(`Library/PackageCache/…@<해시>`에 읽기 전용으로 들어가 AI가 읽는 문서 경로가 업데이트마다 바뀐다). 업데이트는 그 폴더에서 `git pull`.
2. Unity 6(6000.6.3f1 · 6000.7.0f1에서 확인)으로 연다. 렌더 파이프라인은 URP를 전제한다(Unity 6 새 프로젝트의 기본 — 내장 렌더 파이프라인으로 만든 프로젝트는 Graphics 설정에 URP 에셋을 넣는다). URP와 `com.unity.nuget.mono-cecil`은 `package.json` 의존성이라 저절로 들어온다(mono-cecil이 없으면 플레이어 데이터 비교가 예전 방식(리플렉션)으로 돌고 경고가 남는다). 외부 에셋(Odin·DOTween)은 필요 없다.
3. 시작 설정 창이 저절로 열린다(닫았으면 상단 도구 줄의 MomoiProject 버튼이 적용할 때까지 이 창을 연다). 개발자는 Product Name·언어만 고르고 적용한다. **쓸 기능(9절)과 Undo 방식(5절)은 고르지 않는다** — AI가 단계 0의 기획 질문(명세서 1절 시간·되돌리기, 6절 부가 기능)으로 정해 단계 1에서 넣는다.
4. (개발자) 자료를 대화에 붙이거나 `Docs/Source`에 넣고 "이 자료로 새 프로젝트를 시작하자"고 말한다. 자료 없이 떠오른 것만 말해도 된다.
5. 플레이하면 DontDestroyOnLoad 아래에 `[MomoiProject]`(세션 진행)과 `[오디오]` 오브젝트가 생긴다.

시작 설정이 만드는 것(이미 있는 파일·항목은 덮지 않으므로 다시 적용해도 안전하다):

| 위치 | 내용 |
|---|---|
| `Assets/MomoiProject/Code/Rules · Client · Editor · Tests` | asmdef `MomoiProject.*`, 네임스페이스 `MomoiProject`. `Rules/PlayerData.cs`(`RunState`·`Profile`), `Client/Bootstrap.cs`(6절), Editor·Tests의 자리 표시 파일(스크립트가 생기면 지워도 된다) |
| `Assets/MomoiProject/Data/` | DB 항목 에셋(`<종류 폴더>/<ID>.asset`, 종류 폴더는 영어), `Resources/MomoiProject/`(`GameDatabase`·다국어 설정), `Texts/`, `PlayerData/run.asset`·`profile.asset` |
| `Assets/MomoiProject/` 그 밖 | `UI/`(화면 UXML·USS) · `Scenes/Test.unity`(테스트 씬 — `TestSceneSetup.Ensure`가 만든다) · `link.xml`(3절) · `Code/Rules/Generated/GameIds.cs`(8절). 시스템·AI가 쓰는 곳이라 개발자는 들어가지 않는다 |
| `Assets/Dev/` | 밖에서 온 리소스(`Dev/Art` · `Dev/Audio` …, AI가 정리한다 — `Modules/Testing-Assets.md` 7절)와 게임 씬 `Dev/Scenes`(Unity 기본 `Assets/Scenes`는 여기로 옮겨진다. 배치는 개발자가 한다) |
| `Inbox/`(프로젝트 폴더 바로 아래) | 개발자가 밖에서 가져온 파일을 담는 폴더. `Assets/` 밖이라 Unity가 읽지 않고, 든 것은 저장소에 올라가지 않는다(에디터를 열 때 저절로 생긴다) |
| `ProjectSettings/MomoiProject/` | 팀이 함께 쓰는 설정: `Features.json`(9절) · `Ids.json`(8절) · `DbSeeds.json`(반영 스크립트가 돈 버전) · `ProjectCode.json` … |
| 프로젝트 루트 | `CLAUDE.md` · `.claude/` · `Docs/PlanningSpec.md` · `Docs/Decisions.md`(12절) |

**게임 씬 만들기 — `GameSceneSetup.Ensure(경로, firstInBuild)`**(`GBible.EditorTools`, 에디터 전용). 시작 설정은 게임 씬을 만들지 않는다. 없을 때만 빈 씬(카메라·빛)을 만들고(있으면 건드리지 않는다), 빌드 목록에 없으면 더한다. `firstInBuild: true`면 빌드 목록 맨 앞(켤 때 여는 씬). 돌려주는 값은 새로 만들었는지다. 같은 스크립트에서 이어 `TestSceneSetup.Ensure(copyFrom: 그 경로)`가 그 씬을 복사해 테스트 씬을 만든다(`Modules/Testing-Assets.md`).

```csharp
// Assets/MomoiProject/Code/Editor/Seeds/SceneSeeds.cs
[DbSeed("1")]
static void Scenes()
{
    GameSceneSetup.Ensure("Assets/Dev/Scenes/Battle.unity", firstInBuild: true);
    TestSceneSetup.Ensure(copyFrom: "Assets/Dev/Scenes/Battle.unity");
}
```

- 씬이 여럿이면 씬마다 한 줄, 켤 때 여는 씬 하나만 `firstInBuild: true`. 씬 흐름(`Modules/View-Scenes.md`)을 쓰면 그 뒤로는 흐름이 씬을 연다.
- 저장하지 않은 새 씬에 바뀐 것이 있으면 만들지 못하고 예외("지금 열린 씬이 저장하지 않은 새 씬이라 …")를 던진다. 반영 스크립트는 '돌았다'로 기록되지 않아, 씬을 저장하거나 닫으면 다음 컴파일 뒤 다시 돈다.

## 3. 코드 폴더 · 어셈블리

| 폴더(asmdef) | 내용 | 참조 |
|---|---|---|
| `Rules`(`MomoiProject.Rules`) | 게임 규칙 — 데이터 클래스·행동·이벤트·Block·`[BindTo]` 함수·키워드 그룹(`Rules/Keywords`) | `GBible.Core`·`GBible.Unity`, 켠 모듈 중 데이터 형식을 내놓는 것(`GBible.Inventory`) |
| `Client`(`MomoiProject.Client`) | Unity에 붙는 코드 — 화면(`Client/Screens`)·입력·연출·`Bootstrap.cs` | Rules·`GBible.Core`·`GBible.Unity`·켠 모듈 전부 |
| `Editor`(`MomoiProject.Editor`) | DB 반영 스크립트(`Editor/Seeds/<주제>Seeds.cs`)·에디터 도구 | 위 둘 + `GBible.Editor`(+ 켠 모듈의 에디터 어셈블리). Editor 전용 |
| `Tests`(`MomoiProject.Tests`) | 규칙 테스트(Rules만 참조) | Rules·`GBible.Core`·`GBible.Unity`·켠 데이터 모듈·Test Runner·NUnit |

- Rules에서 Client를 부르면 컴파일 오류다.
- 하위 폴더는 자유다. 켠 모듈의 asmdef 참조는 저절로 맞춰진다(예외: `Unity.InputSystem` — `Modules/Save-Settings.md` 11절).
- 빌드에 들어가는 `MomoiProject.*` 어셈블리를 새로 만들면 `link.xml`에 `<assembly fullname="…" preserve="all" />`을 더한다.

**라이브러리 어셈블리**: `GBible.Core`(`Runtime/Core`, Unity 없이도 컴파일) · `GBible.Unity`(`Runtime/Unity`) · `GBible.Editor` · `GBible.Dialogue`(+`.Editor`) · `GBible.Inventory` · `GBible.Input`(`Unity.InputSystem` 참조) · `GBible.Steam`(`com.rlabrecque.steamworks.net`, PC·에디터) — 모두 자동 참조. `Unity.GBible.CodeGen`(에디터 전용)은 자동 참조가 아니다. asmdef 없는 `Assembly-CSharp`는 자동 참조라 할 일이 없다.

**Mirror 비교 코드** — 플레이어 데이터는 Mirror(시스템이 든 사본)와 비교해 바뀐 곳만 기록한다. 비교 코드는 `Unity.GBible.CodeGen`이 컴파일할 때 `GBible.Core`와 그것을 참조하는 어셈블리의 `[Serializable]` 클래스·구조체에 만든다 — 플레이어 데이터 클래스는 `GBible.Core`를 참조하는 어셈블리에 둔다. 비교 코드가 없거나 mono-cecil이 없으면 예전 방식(리플렉션, 느림)으로 돌고 "예전 방식(리플렉션)으로 비교합니다" 경고가 남는다. Unity 버전을 올린 뒤에는 코어 테스트(`MirrorTests`)로 확인한다.

**코드 줄이기(Managed Stripping)** — IL2CPP의 줄이기는 리플렉션으로만 찾는 것을 지워 빌드에서만 조용히 망가뜨린다. 생성 코드는 `[Preserve]`로 저절로 남고, 게임 코드는 시작 설정이 만든 `Assets/MomoiProject/link.xml`(없을 때만 만든다, 지우면 에디터를 열 때 다시)이 `MomoiProject.*`·`Assembly-CSharp`를 통째로 남긴다. 줄이기 단계가 Low 이상인데 link.xml이 없거나 빠진 어셈블리가 있으면 빌드 직전에 경고만 낸다(전용 서버 빌드는 Server 대상의 단계를 본다).

## 4. 런타임 자동 시작 — `GBibleRuntime`

첫 씬을 불러오기 전(`BeforeSceneLoad`)에 `GBibleRuntime.Start()`가 세션 하나를 만든다. 씬에 아무것도 둘 필요가 없다. 서버·테스트·시뮬레이션은 `new GameSession(new SessionOptions { … })`로 직접 만든다.

0. 설정 파일(`settings.json`)을 읽어 적용 대상을 적용하고(화면은 저장된 값이 있을 때만), 마지막으로 쓴 슬롯을 정한다(`Modules/Save-Settings.md` 9·10절).
1. `Mirror.Initialize()` — 비교 코드를 모은다(리플렉션은 켤 때 여기서 한 번).
2. `[BindTo]` 코드 결과를 모은다(모양이 틀린 함수는 콘솔 경고).
3. `GameDatabase.Load()` → `SessionOptions`에 Bootstrap 칸과 DB › 저장 변환 표(버전 순서)를 넣은 뒤 `Configuring`을 쏜다. 코드가 칸의 값을 바꾸면 기록에 "코드(Configuring)가 Bootstrap 칸의 세션 옵션을 바꿨습니다: …".
4. `new GameSession(options)`. 이때부터 경고·오류 기록이 콘솔로도 나간다. `session.Debug.Enabled = Debug.isDebugBuild`.
5. DB로 플레이어 데이터·로그·인스턴스·필수 값·상태 효과·밸런싱 값·가중치 표·액티브 효과·사용 기능 인스턴스·도전과제·개발 명령을 등록한다. `[BindTo("ID")]`의 ID가 DB에 없으면 경고 "[BindTo("…")]: 이 ID의 DB 항목이 없어 연결되지 않았습니다".
6. 저장 호환 검사(개발 중이면 맞지 않는 저장 파일만 옆으로), ID 이름 바꾸기 이력 적용, 프로필 불러오기.
7. `SessionCreated`(모든 세션). 이때 `GBibleRuntime.Session`은 아직 비어 있다.
8. 기본 개발 명령(저장·시간) 등록, `GBibleRuntime.Session`을 이 세션으로.
9. `[MomoiProject]` 오브젝트가 매 프레임 `LateUpdate`에서 `session.EndFrame`(슬롯을 바꿔도 오브젝트는 하나).
10. 씬 흐름(`GameScenes.Follow`)과 화면(DB › 화면) 준비(화면 없는 실행이면 건너뜀).
11. `Started`(화면 세션에만). '시작할 때 이어 하기'면 그 뒤 판을 불러오거나 새 판 행동.

- **따로 만드는 세션** `GBibleRuntime.CreateSession()`(멀티 시험 모드의 서버·봇, 매칭 방)은 1~7만 거친다(프로필 불러오기·저장 호환 검사 없음). `SessionCreated`는 오고 `Started`는 오지 않는다. 방장·서버 빌드(`StartDedicated`)는 화면 세션을 서버로 열므로 `Started`도 온다.
- **끝낼 때**(`OnApplicationQuit`, 에디터 플레이 멈춤 포함): `Stopping` → 판·프로필 저장 → `Stopped`(`Modules/Save-Settings.md` 3절).
- `GameDatabase`를 찾지 못하면 기록 경고 "GameDatabase를 찾을 수 없습니다. …"를 남기고 빈 세션으로 시작한다.
- 씬 코드의 `Awake`·`Start` 때는 세션이 이미 있다. 도메인 리로드를 끈 설정에서도 `SubsystemRegistration`에서 세션·이벤트 연결을 비우므로 연결은 매 플레이 다시 한다.

| `GBibleRuntime` | 뜻 |
|---|---|
| `Session` · `Game` | 지금 세션(시작 전 `null`) · 그 `GameApi`(클라이언트 편의용 정적 입구 — 씬 코드는 `GameApi Game => GBibleRuntime.Game;`, 서버·시뮬레이션 코드는 세션마다 `session.Game`) |
| `Start()` · `CreateSession()` | 세션을 만들어 돌려준다(있으면 그것) · 따로 만드는 세션 |
| `SavePath` · `RunSavePath` · `HasSavedRun` · `SaveProfile` · `SaveRun` · `LoadRun` · `NewRun` · `StartNewRun` · `DeleteRun` · `AutoSaveRun` | `Modules/Save-Settings.md` 4절 |
| `Configuring` · `SessionCreated` · `Started` · `Stopping` · `Stopped` · `Saving` · `RunLoaded` | 6절 · `Modules/Save-Settings.md` 5절 |

## 5. Bootstrap 칸

DB 항목이 아니라 DB 에셋(`GameDatabase`)의 값이다. 창은 없다 — 개발자가 물으면 지금 값을 읽어 주고, 바꾸는 것은 AI가 한다(이 절의 끝).

| 칸 | `SessionOptions` · 뜻 | 기본 |
|---|---|---|
| Undo 방식(행동 단위·스냅샷·쓰지 않음) | `History` — `HistoryMode.Actions`(턴제·퍼즐) / `Snapshots`(실시간, 간격마다 스냅샷 되감기) / `None`(기록 비용 없음). 게임 코드는 어느 방식이든 `session.Undo()` | 행동 단위 |
| Undo 보관 수 | `HistoryLimit`(0 = 제한 없음, 메모리가 는다). 직접 만든 세션의 기본은 0 | 200 |
| 스냅샷 간격(초) · 스냅샷 보관 수 | `SnapshotInterval`(게임 시간) · `SnapshotLimit`. 간격 × 개수 = 되감을 수 있는 시간 | 1초 · 30개 |
| 개발 빌드에서 시드 고정 + 시드 | 개발 빌드(에디터 플레이 포함)에서만 `Seed`. 출시 빌드는 늘 지금 시각(`DateTime.UtcNow.Ticks`) | 끔 |
| Undo 끊는 이벤트 | 그 이벤트를 쏜 바깥 행동이 끝나면 `session.ClearUndo()`(예: 턴 끝) | 없음 |
| 판 저장 · 저장 간격(초) · 판 저장 이벤트 · 판 끝 이벤트 · 프로필도 행동마다 저장 | `Modules/Save-Settings.md` 3절 | 끌 때 저장 · 30 · 없음 · 없음 · 끔 |
| 시작할 때 이어 하기 + 새 판 행동 | `Started` 뒤 `LoadRun`, 없으면 `session.Do(new 새 판 행동())` | 끔 |
| 세이브 슬롯이 프로필을 함께 씀 | `Modules/Save-Settings.md` 9절 | 끔 |
| 고정 틱(실시간) › 초당 틱 수 | `TickRate`. 켜면 게임 시간이 1/틱 초씩 흐르고 예약·지속·`session.Ticked`가 틱마다(`Modules/Actions-Time.md`) | 0(끔) |
| 씬 흐름 › 플레이어 데이터 · 필드 · 빈 값일 때 씬 | `Started` 직전 `GameScenes.Follow(키, 필드, 빈 값일 때 씬)`(`Modules/View-Scenes.md`) | 쓰지 않음 |
| 고급 › 기록 보관 줄 수 · 개발 빌드에서 Modify 누락 검사 | `JournalCapacity`(넘치면 오래된 줄부터) · `DetectUntrackedChanges`(비싸다, 개발 빌드에서만) | 4096 · — |

- 화면에 없는 옵션: `TimeZone`(날짜 번호를 셀 시간대 — 비우면 싱글은 이 컴퓨터, 멀티는 UTC) · `RealClock`(현실 시각 출처) · 값을 계산하는 저장 변환(`Migrations.Add`). 이것과 조건에 따른 변경("데모 빌드는 Undo를 끈다")만 `Configuring`(6절)에서 코드로 바꾼다.
- **Run In Background**는 Bootstrap 칸이 아니라 Player Settings다. 실시간·방치형·멀티는 같은 반영 스크립트에서 `PlayerSettings.runInBackground = true;`(틱 수·저장 간격처럼 AI가 정한다).
- 출시 상태(출시됨)는 `Modules/Save-Settings.md` 7절.

**AI가 값을 넣는 법** — 반영 스크립트에서 DB 에셋을 꺼내 `EditorSet…`(에디터 전용)으로 결정 기록의 답과 개발자에게 보이지 않는 구현 값(`Modules/Actions-Time.md` 9-2)을 넣고 `EditorUtility.SetDirty` + `AssetDatabase.SaveAssetIfDirty`. [필수] '적용 전'을 거치지 않으므로 지금 값이 기본값(`ScriptableObject.CreateInstance<GameDatabase>()`의 값)일 때만 넣는다 — 다르면 개발자가 고른 값이니 그대로 두고, 결정 기록과 다르면 보고에 적어 묻는다. 결정이 바뀌어 다시 넣을 때는 기본값 대신 앞 버전이 넣은 값과 견주고 버전을 올린다.

| 함수 | 칸 |
|---|---|
| `EditorSetHistory(Undo 방식, 보관 수 = null)` | Undo 방식 하나만(다른 칸은 그대로) |
| `EditorSetSessionOptions(방식, 보관 수, 스냅샷 간격, 스냅샷 보관 수, 시드 고정, 시드)` | 여섯 칸을 함께(바꾸지 않을 칸은 지금 값을 넘긴다) |
| `EditorSetSaveOptions(판 저장, 판 끝 이벤트, profileEachAction)` · `EditorSetSaveTiming(N초, 저장 이벤트)` | 판 저장 |
| `EditorSetFlowOptions(Undo 끊는 이벤트, 시작할 때 이어 하기, 새 판 행동)` | 흐름 |
| `EditorSetTickRate(초당 틱 수)` · `EditorSetSlotsShareProfile(bool)` · `EditorSetSceneFlow(키, 필드, 빈 값일 때 씬)` | 틱 · 슬롯 · 씬 흐름 |

- 이벤트·행동은 형식 전체 이름(`typeof(X).FullName`). 지금 값은 읽기 속성 `History` · `HistoryLimit` · `SnapshotInterval` · `SnapshotLimit` · `FixSeedInDevelopment` · `DevelopmentSeed` · `RunSave` · `RunEndEvent` · `SaveProfileEachAction` · `RunSaveInterval` · `RunSaveEvent` · `UndoBoundaryEvent` · `ContinueOnStart` · `NewRunAction` · `TickRate` · `SlotsShareProfile` · `SceneKey` · `ScenePath` · `EmptyScene`.
- 새 판 행동을 넣는 스크립트는 그 행동이 생긴 뒤의 박자에 넣는다(`Modules/DB-Editor.md` 5-2).

```csharp
[DbSeed("1")]
static void Bootstrap()
{
    var database = AssetDatabase.LoadAssetAtPath<GameDatabase>(EditorDatabase.DatabaseAssetPath);
    if (database == null) return;
    var defaults = ScriptableObject.CreateInstance<GameDatabase>();
    if (database.RunSave == defaults.RunSave && database.RunEndEvent == defaults.RunEndEvent)   // 기본값과 같을 때만
        database.EditorSetSaveOptions(RunSaveMode.AfterEachAction, typeof(RunEnded).FullName, profileEachAction: false);
    else Debug.Log("[MomoiProject] Bootstrap 판 저장은 개발자가 고른 값 그대로 둡니다(결정 기록과 다르면 보고).");
    Object.DestroyImmediate(defaults);
    EditorUtility.SetDirty(database);
    AssetDatabase.SaveAssetIfDirty(database);
}
```

## 6. `Client/Bootstrap.cs` — 시작·끝 알림

시작 설정이 만든 파일에 세 함수가 `[RuntimeInitializeOnLoadMethod(AfterAssembliesLoaded)]`인 `Hook`으로 연결되어 있다. 할 일은 이 함수 안에 더하고 기능마다 따로 `Hook`을 두지 않는다. `MonoBehaviour.Awake`에서 연결하면 늦다(세션이 이미 있다 — 따로 연결해야 하면 `AfterAssembliesLoaded`나 `BeforeSplashScreen`에서).

| 함수 | 알림 | 오는 때 |
|---|---|---|
| `Configure` | `Configuring`(`Action<SessionOptions>`) | 세션을 만들기 직전(세션은 아직 없다). 거의 쓰지 않는다: 값을 계산하는 저장 변환·조건에 따른 옵션 변경만 |
| `RegisterRules` | `SessionCreated` | **모든 세션**(화면 세션 · 멀티 서버 · 시험 모드의 서버와 봇 · 매칭 방 · 서버 빌드)이 DB로 만들어진 직후. DB 정의 등록·프로필 불러오기 뒤, 새 판 행동보다 먼저 |
| `Started` | `Started` | **화면 세션에만**, 준비가 끝난 뒤. 그 뒤에 판을 불러온다('시작할 때 이어 하기') |

| `RegisterRules`(규칙 쪽) | `Started`(화면 쪽) |
|---|---|
| 프로젝트 고유 기능의 감시 연결 한 줄(`RelicRules.Register(session, GameDatabase.Load()?.All<RelicData>())` — 등록 내용은 Rules) | 화면 세션 전체에 걸 연출 받기(`SubscribeAfterAction` → `GameView.Present`. 화면 하나에 딸린 연출은 그 화면의 `OnOpen`) |
| 행동 처리기(따로 둘 때만 — `Modules/Actions-Time.md` 2-5) | 화면·기기 설정·입력 연결(`GameSettings.Changed` · `GameInput.Use`) |
| 규칙이 받는 이벤트(`session.Events.Subscribe<T>`)·틱 규칙(`session.Ticked` — 값은 그 안에서 행동으로) | 화면만 쓰는 개발 명령(시간 배속·봇 조종) |
| 데이터·규칙을 바꾸는 코드 개발 명령(`session.Debug.Register`) | 판을 불러온 뒤 할 일의 연결(`GBibleRuntime.RunLoaded`, 정적이라 `-=` 뒤 `+=`) |
| 코드로만 정의하는 플레이어 데이터(`session.Data.Define`, DB에 둘 수 있으면 DB로) · 패시브·상태 효과를 코드로 직접 등록하는 것 | 프로필만 보는 켤 때 일(일일 초기화) |

- 켤 때 정산(`Settle`)은 `Started`에서 바로 하지 않는다. 판은 `Started` 다음에 불러오므로 이어 하기는 `RunLoaded`에서, 새 판은 새 판 행동 안에서 정산한다(`Modules/Actions-Time.md` 오프라인 보상).
- 어디에서도 하지 않는 것: DB에 있는 플레이어 데이터 정의 · 처음 값 넣기(`StartRun`이나 클래스 초기값) · DB 개발 명령·패시브·상태·액티브 효과 등록(DB 항목이라 저절로).
- `RegisterRules`에서는 받은 `session`(`session.Game`)만 쓴다. `GBibleRuntime.Session`·`Game`은 아직 그 세션이 아니다(화면 세션이면 `null`, 서버 세션을 만들 때면 화면 세션).
- 둘 다 화면 세션이 새로 만들어질 때마다 다시 온다(`UseSlot`·`DeleteSlot`, `GameNet.Join`·`Leave`). 세션 등록은 그대로 두고, 세션이 아닌 정적 이벤트(`GameSettings.Changed` 등)에 거는 것만 `-=` 뒤 `+=`.
- 받는 쪽은 하나씩 불린다. 하나가 예외를 던져도 콘솔에 남기고 나머지와 시작 처리는 계속한다(`Configuring`이면 그 받는 쪽의 옵션만 빠진다).
- `Stopping`(끄기 직전·슬롯을 바꾸거나 지울 때, 저장보다 먼저 — `Modules/Save-Settings.md` 5절) · `Stopped`(저장이 끝난 뒤 — 외부 서비스에 알릴 때). 모바일 강제 종료면 오지 않는다.
- 예전에 만든 `Bootstrap.cs`에 `RegisterRules`가 없으면 `GBibleRuntime.SessionCreated += RegisterRules;`와 함수를 더하고 `Started`에 있던 규칙 등록을 옮긴다.
- 씬이 바뀌어도 남는 매니저가 `Started`를 놓쳤을 수 있으면 `if (GBibleRuntime.Session != null) Bind(GBibleRuntime.Session);`으로 먼저 본다.

**판·프로필 클래스** — DB › 플레이어 데이터의 `run`(세션 구역, `RunState`)·`profile`(메타 구역, `Profile`)은 시작 설정이 만든다. 두 클래스는 `Rules/PlayerData.cs`의 빈 `[Serializable]` 클래스(GBible 타입이 아닌 프로젝트 클래스)다 — 필드를 채운다. 필드 초기값이 새 판의 시작 상태다(개발자가 바꿀 숫자는 넣지 않는다 — 1절). 진행 중인 판이 있는지는 판 데이터의 값으로 알린다(예: `public bool IsActive => floor > 0;`). 파일 위치는 자유이고, 클래스 이름을 바꾸면 DB 항목의 값 형식도 바꾼다. 게임 코드에서 `session.Data.Define`하지 않는다(DB로 정의해야 `GameIds` 접근자·ID 이력·저장 호환 검사가 따라온다 — `Define`은 손으로 만든 테스트 세션용). 자세히는 `Modules/Data.md`.

## 7. `GameDatabase` — 런타임 데이터 목록

모든 DB 항목의 목록 에셋(`Assets/MomoiProject/Data/Resources/MomoiProject/GameDatabase.asset`). 직접 편집하지 않는다 — DB 변경이 적용될 때·`GameData` 에셋이 추가·삭제·이동될 때 저절로 맞춰진다. 저장 안 한('적용 전') 변경은 없다.

- `GameDatabase.Load()`(없으면 `null`) · `All<T>()` · `Entries` · `IsReleased`(출시 상태) · `Renames`(ID 이력). `Resources.Load`는 한 번만 하고 들고 있는다.
- 화면·연출 코드(Client)가 DB를 훑을 때 쓴다. 규칙 코드(Rules)는 `Game.Entry<T>(id)`·`Game.Entries<T>()`로 읽는다(서버·테스트가 세션에 항목을 넣을 수 있게).
- `GameData.Id` — 항목은 ID로만 식별한다(`DisplayName`도 ID). 보일 이름은 `Texts.NameOf(id)`(텍스트 `<id>.name`).
- 인스턴스 원본은 고치지 않는다. 고칠 사본은 `session.CopyInstance(id)`.

## 8. `GameIds` — 식별자 코드

DB의 모든 ID를 C# 상수로 만든 생성 파일(네임스페이스 `GBible.Ids`).

- **만들어지는 때**: DB 변경이 **적용될 때**(반영 스크립트 · 표 파일 가져오기) 적용된 항목만으로. 내용이 같으면 파일을 건드리지 않고, 바뀌면 Unity가 다시 컴파일한다. 플레이·컴파일 중이면 끝난 뒤.
- 새 상수는 **파일에 생긴 것을 본 뒤에** 쓴다(차례는 `Modules/DB-Editor.md` 5-2).
- 위치: 플레이어 데이터 값 형식이 든 asmdef 폴더의 `Generated/` — 시작 설정을 한 프로젝트는 `Assets/MomoiProject/Code/Rules/Generated/`. 형식이 `Assembly-CSharp`에 있거나 없으면 `Assets/MomoiProject/Generated/`. 한 번 만든 뒤 저절로 옮기지 않는다(옮길 자리가 생기면 경고). `ProjectSettings/MomoiProject/Ids.json`의 `folder`로 정할 수 있다.
- 코드로 다시 만들려면 `GameIdsGenerator.Generate(force: true)`(에디터).
- **이름**: ID를 점·밑줄로 나눠 조각 첫 글자를 대문자로 잇는다(`player.gold` → `PlayerGold`, `seoa.talk1` → `SeoaTalk1`). 이미 있던 상수는 지난 이름을 그대로 쓴다. 다른 이름을 원하면 ID를 바꾼다.
- **분류**: DB 종류 클래스 이름에서 끝의 `Data`를 뺀 것(`AchievementData` → `Achievement`, `StatData` → `Stat`, `WeightTableData` → `WeightTable`, `SettingData` → `Setting`). 플레이어 데이터만 `PlayerData`. 짧은 이름이 같은 종류가 둘이면 전체 이름 순으로 뒤의 것에 `_2`(`Location_2`).
- 플레이어 데이터 = `PlayerDataKey<T>`(`.Id`가 글자, `string`으로 암시 변환. `store.Get(GameIds.PlayerData.PlayerGold)`). 그 밖 = `const string`(`[BindTo(GameIds.Achievement.FirstHunt)]` 같은 어트리뷰트 인자에도). 같은 파일의 `PlayerDataView`로 `Game.Data().PlayerGold += 100`.
- 값 형식을 그 위치에서 참조할 수 없으면 그 플레이어 데이터는 `const string`이 되고 `Game.Data()`에서 빠진다(`Ids.json`의 `folder`를 그 asmdef 쪽으로).
- 키워드는 `GameIds`에 없다. 키워드 그룹 코드의 상수가 곧 ID다.

## 9. 선택 기능 — `Features.json` · `GameFeatures`

| 기능(ID) | 스크립팅 심볼 | 어셈블리 | 켜면 생기는 것 |
|---|---|---|---|
| 다이얼로그 시스템(`dialogue`) | `GBIBLE_DIALOGUE` | `GBible.Dialogue`(+`.Editor`) | DB 종류 이야기 설정 · 대화 배경, 통합 모니터 › 명령의 `씬 모니터 열기` |
| 인벤토리 시스템(`inventory`) | `GBIBLE_INVENTORY` | `GBible.Inventory` | 값 형식에 `Inventory`·`InventorySlot` |
| 입력(키 바꾸기)(`input`) | `GBIBLE_INPUT` | `GBible.Input`(Input System 패키지가 있을 때만) | `GameInput` |
| Steam(`steam`) | `GBIBLE_STEAM` | `GBible.Steam`(Steamworks.NET 패키지가 있을 때만) | DB › Steam |

- 켜는 기준은 명세서 6절(부가 기능)이다. 꺼진 모듈은 빌드에 들어가지 않는다.
- **켜기: `ProjectSettings/MomoiProject/Features.json`(`{ "enabled": ["dialogue", "inventory", "input", "steam"] }` — 켠 ID만)의 `enabled`에 ID를 더한다.** Unity가 열려 있으면 `Editor.request`의 `선택 기능 켜기 <ID>` · `선택 기능 끄기 <ID>`로 바로 맞춘다. 켜고 끄는 버튼은 없다 — 개발자가 말하면 AI가 한다.
- 심볼·asmdef 참조는 에디터가 스크립트를 다시 읽을 때(컴파일 뒤 도메인 다시 읽기) 이 파일에 맞춰진다. **파일만 고쳐서는 다시 읽기가 일어나지 않는다** — 같은 박자에 그 기능의 형식을 쓰지 않는 스크립트를 넣거나 고친다. 심볼이 바뀌면 한 번 더 컴파일된다.
- 그 기능의 형식을 쓰는 코드는 그 컴파일이 끝난 뒤에 쓴다. 먼저 쓰면 컴파일이 실패해 도메인을 다시 읽지 않으므로 심볼이 영영 켜지지 않는다(차례는 `Modules/DB-Editor.md` 5-2).
- 심볼은 지금 플랫폼·빌드 대상·PC(Standalone)·서버(Dedicated Server)에 넣고 빼며, 다른 플랫폼으로 바꾸면 그 플랫폼에도 맞춘다.
- 모듈을 쓰는 게임 코드는 `#if GBIBLE_DIALOGUE`처럼 감싸면 모듈을 꺼도 깨지지 않는다. 감싸지 않은 코드는 끌 때 컴파일 오류다.
- 끄면 그 기능의 데이터 에셋은 남고, 다시 켜면 돌아온다. 코드 폴더(`Optional/Dialogue`)를 지우면 `선택 기능 켜기`가 실패한다("…의 코드가 이 프로젝트에 없습니다").
- 에디터 코드 `GameFeatures`(`GBible.EditorTools`): `Find("dialogue")` · `IsEnabled` · `IsActive`(켜져 있고 컴파일까지 끝남) · `SetEnabled` · `Changed`.

## 10. 처음 확인 · 설정 순서

단계 1의 차례는 `Start/Systems.md` 1절, 박자는 `Modules/DB-Editor.md` 5-2를 따른다. 넘길 때 개발자에게 볼 것을 알린다: 통합 모니터 › 지금의 '세션'(난수 시드), 모든 값의 `run`·`profile`과 초기값, 명령의 테스트 명령 → 값 변화와 기록 "[개발] …" → 위 줄의 **되돌리기**로 되돌아감.

## 11. 처음 상태로 되돌리기

`처음 상태로 되돌리기`(`Modules/Testing-Assets.md` 2-7) — 프로젝트를 "막 만들고 GBible과 필요한 에셋만 설치한" 상태로 되돌린다. 개발자가 말했을 때만 AI가 부르고, 확인 창 두 번은 개발자가 누른다.

- **처음 상태 기록**: 프로젝트 폴더의 `MomoiProjectBaseline/`(Assets·ProjectSettings·Packages 사본, GBible 제외). 깨끗한 프로젝트를 처음 열 때(시작 설정 창 전) 저절로 남고, `처음 상태 기록`으로 덮어쓸 수 있다.
- **하는 일**: Assets·ProjectSettings·Packages를 기록대로 되돌리고(기록에 없는 파일은 치운다), 저장 파일(`persistentDataPath/MomoiProject` 전체)·PlayerPrefs·프로젝트 폴더의 시스템 파일(`CLAUDE.md`·`.claude/`·`Docs/PlanningSpec.md`·`Docs/Decisions.md`·`steam_appid.txt` — AI가 예전 결정을 따르지 않게)도 치운다. `Docs/Source`·`Packages/com.momoi.gbible`·`ProjectVersion.txt`·`Library`·`UserSettings`는 그대로. 기록이 없으면 시스템이 만든 것만 치울지 묻는다.
- 치운 것은 모두 `MomoiProjectBackups/<시각>/`로 옮긴다(되돌리려면 Unity를 닫고 덮어쓴다). 플레이 중에는 못 하고, 끝나면 Unity를 다시 연다.
- git을 쓰면 `MomoiProjectBaseline/`은 올리고 `MomoiProjectBackups/`는 올리지 않는 편이 낫다.

## 12. Claude Code 파일

시작 설정을 적용하면 프로젝트 루트에 Claude Code가 쓸 파일을 만든다. 에디터를 열 때마다 패키지 경로·템플릿이 바뀌었으면 다시 맞춘다. AI 문서는 프로젝트로 복사하지 않고 패키지(`Documentation~/AI/`)에서 읽는다.

| 파일 | 하는 일 | 다시 맞출 때 |
|---|---|---|
| `CLAUDE.md` | 세션마다 읽힌다. 두세 줄 + `@{{GBIBLE}}/Documentation~/AI/Index.md` 하나만 불러온다 — **늘 읽는 문서는 `AI/Index.md` 하나**이고, Index가 작업마다 읽을 문서를 고른다 | `<!-- MomoiProject:begin -->`~`end` 칸만 다시 쓴다. 칸 밖에 쓴 것은 그대로 |
| `.claude/hooks/compile-check.sh` · `compile-check.ps1` | 응답을 끝낼 때(Stop 훅) 프로젝트 코드를 컴파일하고 UXML을 XML로 읽어 본다. 오류가 있으면 고친 뒤 다시 끝낸다 | 통째로 |
| `.claude/hooks/hub-say.sh` | 통합 모니터에서 보낸 말 가운데 모드가 받지 못한 것을 켜져 있는 대화에 넣는다(`Modules/Hub.md` 4절) | 통째로 |
| `.claude/hooks/hub-ask.sh` | 허락과 선택지를 통합 모니터에도 띄우고, 거기서 누른 답을 돌려준다 | 통째로 |
| `.claude/skills/hub-link/`(파일 셋) | Claude Code의 모드. 말 넣기 · 붙인 것을 앱에 그리기 · 멈추기 · 모델과 노력 · 사용량 · 새 대화 시작 · 쓰는 중인 답을 통합 모니터와 잇는다. 대화를 켤 때 읽힌다 | 통째로 |
| `.claude/settings.json` | 위 세 훅을 부르는 줄 | 없는 줄만 더한다. 다른 설정은 그대로 |
| `Docs/PlanningSpec.md` | 기획 명세서 빈 양식 — `AI/Templates/PlanningSpec.md`에서 복사(AI가 자료로 채우고 묻는다. 개발자가 채워 와도 된다) | 없을 때만 |
| `Docs/Decisions.md` | 결정 기록 — `AI/Templates/Decisions.md`에서(개발자의 답·승인으로 확정한 것 `D-n`, 답을 기다리는 추천은 '확인 기다리는 것') | 없을 때만 |

- 템플릿은 패키지 `Documentation~/AI/Templates`(`CLAUDE.block.md`·`PlanningSpec.md`·`Decisions.md`), 훅의 원본은 `Tools~/`의 `compile-check.sh` · `compile-check.ps1` · `hub-say.sh` · `hub-ask.sh` · `hub-link/`다. `{{GBIBLE}}` 자리에 프로젝트에서 본 패키지 경로(`Packages/com.momoi.gbible`)가 들어간다.
- **컴파일 검사의 훅 한 줄은 `sh "$CLAUDE_PROJECT_DIR/.claude/hooks/compile-check.sh"`로 두 OS에서 같다.** Windows에서는 Git Bash가 이 줄을 돌려 `.ps1`로 넘긴다 — Git Bash가 없으면 훅이 돌지 않으므로 Unity 콘솔·`Logs/Editor.log`로 확인한다.
- **검사 내용**: Unity가 만든 `.csproj`의 참조·심볼을 빌려 `Assets` 아래 asmdef마다 그 폴더의 `.cs`를 직접 컴파일한다(Unity를 연 채로도, 방금 만든 파일도. asmdef 밖은 `Assembly-CSharp`·`-Editor`로). **디스크에 있는 그대로 보므로 아직 `GameIds.cs`에 없는 상수·아직 켜지지 않은 기능의 형식은 오류다**(8·9절). 마지막 통과 뒤 바뀐 파일이 없으면 바로 끝난다. Unity 폴더는 `ProjectVersion.txt`의 버전으로 Hub 폴더에서 찾고, 못 찾으면 환경 변수 `MOMOI_UNITY_EDITOR_DATA`(Windows `…\Editor\Data` · macOS `…/Unity.app/Contents`)를 쓴다. Unity·컴파일러를 못 찾으면 알리고 막지 않는다. csproj가 아직 없는 새 asmdef는 건너뛴다(Unity가 한 번 컴파일한 뒤부터).
- **UXML**: `Assets`·패키지 아래 모든 `.uxml`을 XML로 읽어 보고, 읽히지 않으면(흔히 주석 안의 `--`) 경로·줄과 함께 막는다. 그런 UXML은 Unity가 가져오지 못해 화면이 예전 모습이나 빈 채로 열린다. 같은 오류로 세 번 넘게 막지는 않는다.
- 손으로 돌리기: `sh .claude/hooks/compile-check.sh --always`(Windows PowerShell에서는 `powershell -NoProfile -ExecutionPolicy Bypass -File .claude/hooks/compile-check.ps1 -Always`).
- **말 넣기 훅**: 대화마다 하나가 뒤에서 기다린다(1초에 한 번 폴더를 본다). `SessionStart` · `UserPromptSubmit` · `PostToolUse` · `Stop` · `StopFailure`에 같은 줄이 들어가고, [필수] `"async": true`와 `"asyncRewake": true`를 함께 둔다 — `async`가 없으면 대화가 열릴 때 멈추고 첫말이 사라진다. 대화를 연 직후 3초는 모드에 양보한다. 같은 대화를 여러 곳에 켜 두었으면 마지막에 쓴 곳이 받는다(모드도 같다).
- **모드의 시험**: `claude plugin test Packages/com.momoi.gbible/Tools~/hub-link`(그리는 법, `register.test.ts`), `claude plugin validate …`(양식). 시험 파일은 프로젝트로 복사되지 않는다.
- **허락 훅**: `PermissionRequest`에 한 줄. 통합 모니터가 열려 있지 않거나 답이 없으면 아무 답도 하지 않는다 — 앱의 허락 창이 평소대로 남는다. 창과의 길은 이 컴퓨터 안(127.0.0.1)에서만 열리고, 주소와 열쇠는 `Logs/MomoiProject/Hub/port.txt`에 있다(커밋되지 않는 폴더).
- **맞추지 않기**: 파일 `ProjectSettings/MomoiProject/ClaudeFiles.off`를 만들어 두면 만들지도 고치지도 않는다. 지우면 다음 컴파일 뒤 다시 맞춘다.
- `.claude/settings.json`을 읽지 못하면(손으로 쓴 JSON 오류) 건드리지 않고 경고한다. JSON을 고치면 다음 컴파일 뒤 다시 맞춘다.

## 13. 주의할 점

- 규칙 등록을 `Started`에 둠 → 멀티 서버·봇 세션에서 빠진다. `RegisterRules`에 둔다(6절).
- 빌드에서만 행동이 서버에서 거절되거나 이벤트가 빠지거나 화면이 안 됨 → 코드 줄이기. 새 `MomoiProject.*` 어셈블리를 `link.xml`에 더했는지 본다(3절).
