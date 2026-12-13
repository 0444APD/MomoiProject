# 테스트 · 에셋

이 문서는 두 가지를 다룬다.
- **테스트**: AI가 Unity를 읽고 돌리는 길(요청 파일 → 결과 파일), 테스트 씬·테스트 명령·테스트 상황, 규칙 테스트, 자동 시뮬레이션, 디버깅.
- **에셋**: 임시 에셋과 넣을 것 목록, 에셋 관리 창, AI가 만드는 프리팹, 스파인 들이기.

AI는 Unity 창을 누르거나 볼 수 없다. 규칙 테스트·플레이 확인·화면 캡처는 모두 2절의 요청 파일로 한다. 다른 문서가 "플레이 요청"·"테스트 요청"이라고 하면 2절이다.

## 1. 핵심 규칙

- AI가 만든다: 테스트 씬 · 테스트 명령 · 테스트 상황을 만들 명령 · 규칙 테스트(3·4절) · 프리팹 · 임시 에셋과 넣을 것 목록(7절). 개발자는 그것으로 플레이하고, 상황을 저장하고, 버그를 알리고(상황 이름을 붙여서), 그림·소리를 가져온다.
- [필수] 개발자가 값(몇 개 · 어느 인스턴스)을 바꿔야 하는 명령은 `[BindTo]`가 아니라 결과 Block으로 만든다(`[BindTo]` 명령에는 값 칸이 없다). 코드에 숫자를 적은 `[BindTo]` 명령은 값이 늘 같은 것(적 모두 처치)과 행동 실행만.
- 로직 샘플과 요청으로 더한 조각마다 얻기·쓰기·걸기 테스트 명령을 만든다.
- 규칙(행동 · 규칙 함수 · Block)을 만들거나 고치면 규칙 테스트를 하나 이상 둔다(`Assets/MomoiProject/Code/Tests`).
- 버그 보고는 같은 상황을 테스트 상황·규칙 테스트로 재현한 뒤(고치기 전에 실패하는지 보고) 고친다.
- 반응 시험은 값을 덮어쓰지 않고 이벤트를 쏜다(같은 이벤트를 받는 다른 기능도 게임처럼 반응한다).
- 테스트 도구(명령 · 패널 · 테스트 씬)는 출시 빌드에 없다. 게임 기능(치트 코드)으로 쓰지 않는다.
- Unity를 연 채로 배치 모드(`-batchmode`)를 쓰지 않는다. 개발자에게 Test Runner를 누르라고 하기 전에 요청 파일로 한다.
- 개발자가 Unity에서 작업하는 중에는 플레이 요청을 하지 않는다(플레이에 들어간다).
- [필수] 플레이 요청은 DB '적용 전' 창을 건너뛰고 **적용된 데이터로** 돈다. 적용(Ctrl+S)은 개발자 몫이라 AI가 대신 고르지 않는다.
- 화면을 만들거나 고치면 플레이 둘러보기가 오류 없이 끝나고 그림이 UI 가이드(`Modules/UI-Design.md`)대로일 때까지 고친 뒤 넘긴다.

## 2. AI가 Unity를 읽고 돌리는 길

에디터가 1초마다 `Logs/MomoiProject/` 아래 요청 파일을 본다. 요청 하나에 한 번 에셋을 새로 읽는다(방금 쓴 코드·UXML·USS가 컴파일된다 — Unity는 창을 볼 때만 저절로 새로 읽는다). 도메인을 다시 읽으면 이어서 한다. 처리가 끝나면 요청 파일을 지우고 결과 파일을 쓴다.

| 요청 | 결과 | 하는 일 |
|---|---|---|
| `Logs/MomoiProject/RunTests.request` | `Logs/MomoiProject/TestResults.txt` | 새로 읽기 + EditMode 규칙 테스트(2-1) |
| `Logs/MomoiProject/Play.request` | `Logs/MomoiProject/PlayResults.txt` + `Logs/MomoiProject/Captures/` | 플레이 + 단계 + 캡처·녹화(2-2) |
| `Logs/MomoiProject/Stop.request` | `Logs/MomoiProject/StopResults.txt` | 켜 둔 플레이 멈추기(2-6) |
| `Logs/MomoiProject/GameView.request` | `Logs/MomoiProject/GameViewResults.txt` | 게임 뷰를 고정 해상도로 · 되돌리기(2-6) |

- 요청 파일이 남아 있으면 아직 돌지 못한 것이다: 플레이 중 · 컴파일 중 · 모달 창(대응은 `Modules/Core.md` 1절) · Unity가 닫힘.
- 새 DB 반영 스크립트의 `GameIds` 상수를 기다릴 때도 `RunTests.request`로 새로 읽기를 부른다(`Modules/Core.md` 10절 박자).
- DB 상태는 `Logs/MomoiProject/DbStatus.txt`(검증 오류·경고 · '적용 전' 변경), Unity 로그는 `Logs/Editor.log`(컴파일 경고·`[MomoiProject]` 알림·반영 스크립트 결과)에서 읽는다.

### 2-1. 규칙 테스트 — `RunTests.request` → `TestResults.txt`

1. AI가 `Logs/MomoiProject/RunTests.request`를 만든다. 내용:
   - 비우면: 프로젝트의 EditMode 테스트 어셈블리(Assets 아래 코드이고 NUnit을 참조하는 것).
   - `all`: GBible 테스트까지.
   - 어셈블리 이름을 줄마다: 그것만. `#`으로 시작하는 줄은 건너뛴다.
2. 에디터가 새로 읽는다. 컴파일 오류면 `상태: 컴파일 오류 — 테스트를 돌리지 못했습니다(…)`를 쓰고 끝낸다.
3. EditMode 테스트를 돌리고 `TestResults.txt`에 쓴다:
   - 첫 줄 `# 테스트 결과 — 시각`
   - 둘째 줄 `상태: 모두 통과 — …` 또는 `상태: 실패 n · 통과 m …`
   - 실패한 테스트마다 이름 · 메시지 · 호출 위치 몇 줄.
   - Test Framework 패키지가 없으면 `상태: Test Framework 패키지(com.unity.test-framework)가 없어 …`.

- 개발자가 Test Runner 창에서 직접 돌린 실행은 결과 파일에 쓰지 않는다.

### 2-2. 플레이 — `Play.request` → `PlayResults.txt` · `Captures/`

AI가 `Logs/MomoiProject/Play.request`에 한 줄에 단계 하나씩 적는다. `#` 뒤는 주석, 빈 줄은 건너뛴다. 단계 이름은 아래 그대로(소문자)다. 모르는 단계는 그 줄만 `✗ 모르는 단계(…)`로 남는다.

| 단계 | 하는 일 |
|---|---|
| `scene <경로>` | 플레이할 씬. 비우면 테스트 씬 `Assets/MomoiProject/Scenes/Test.unity`, 그것도 없으면 지금 씬. 어디에 적어도 플레이 전에 정해지고 여럿이면 마지막 것 |
| `scenario <이름>` | 테스트 상황 불러오기(없으면 `✗ 없는 테스트 상황`) |
| `wait <초>` | 실제 초만큼 기다린다(숫자가 아니면 1초) |
| `command <DB ID · 버튼 이름 · 분류/이름>` | 테스트 명령. DB › 개발 명령의 ID면 그 버튼 이름으로 찾고, 코드로 등록한 명령은 이름. 없으면 `✗ 없는 명령` |
| `open <화면 ID> [값]` · `close <화면 ID>` · `back` | 화면 열기 · 닫기 · 뒤로(Esc — 닫을 것이 없으면 `할 일 없음`) |
| `click <화면 ID>/<요소 이름>[@n]` | 요소 누르기(같은 이름의 n번째, 0부터). Button은 '제출', 그 밖은 클릭 이벤트. 목록 칸은 `tile@0`처럼. 화면이 안 열렸거나 요소가 없거나 숨겨졌거나 꺼져 있으면 ✗ |
| `speed <배속>` | 게임 속도 |
| `capture <이름> [배]` | 게임 화면을 `Logs/MomoiProject/Captures/<이름>.png`로(이름을 비우면 시각, 크기는 게임 뷰). 배 = 2~4면 UI를 그 배수 해상도로 다시 그려 찍는다(얇은 선·작은 글을 볼 때 — 월드 장면은 빠진다) |
| `record <이름> [초] [fps]` | 지금부터 게임 화면(UI 포함)을 녹화해 `Captures/<이름>.mp4`(2-3) |
| `screens` | 열린 화면 목록을 결과에 |
| `menu <메뉴 경로>` | 에디터 메뉴 누르기(예: `menu MomoiProject/DB` — 찍을 창을 연다). 없으면 `✗ 없는 메뉴` |
| `capturewindow <이름> <창 제목>` | 에디터 창(DB · 모니터 · 프로젝트 도구 창)을 `Captures/<이름>.png`로 — 창이 그린 그대로(가린 것 없이). 창은 제목이 같은 것, 없으면 제목에 그 글이 든 것 |
| `clickwindow <창 제목>/<요소>[@n]` | 에디터 창의 요소 누르기. 요소는 이름, 없으면 버튼 · 이름표의 글 |
| `setwindow <창 제목>/<칸> = <값>` | 에디터 창의 칸에 값 넣기. 칸은 이름 또는 칸 이름표, 값은 글 · `on` · `off` · 숫자 |
| `testpanel off` · `testpanel on` | 테스트 패널 숨기기 · 보이기(기본은 숨김 — 그림을 가리지 않게) |
| `net test [지연] [봇 수]` · `net off` | 멀티 시험 모드를 켠다(`GameNet.StartTestMode` — 이 화면이 같은 프로그램 안 서버의 클라이언트가 되고, 메시지가 지연(기본 0.1초)을 두고 오간다. 봇 = 화면 없는 클라이언트 수) · 혼자 하기로(`Modules/Multiplayer.md` 10절) |

**타이밍**: 첫 단계는 플레이에 들어가고 1.5초 뒤에 돈다. 단계 사이는 0.25초, `capture` · `menu` 뒤는 0.5초, `capturewindow`는 창을 다시 그린 0.7초 뒤에 찍는다. 더 기다릴 곳에는 `wait`.

**기본 화면의 버튼 이름**(`click`이 찾는다): 확인 `no` · `yes`, 고르기 `option-<후보 ID>` · `reroll` · `skip` · `ok`, 일시정지 `resume` · `settings` · `toTitle` · `quit`, 슬롯 `slot-<이름>` · `use` · `delete`, 설정 `nav-<n>` · `reset`, 닫기 `close`.

**처리 순서**
1. 새로 읽기. 코드가 다시 컴파일되면 프로젝트 UXML을 한 번 더 읽고(새 요소·속성을 모른 채 남지 않게), 아직 돌지 않은 DB 반영 스크립트도 먼저 돌린다(새 화면이 이 플레이에 들어가게). 컴파일 오류면 그렇게 쓰고 끝낸다.
2. 열린 씬에 저장하지 않은 변경이 있으면 시작하지 않는다(개발자의 작업을 덮지 않는다).
3. 플레이에 들어간다. DB '적용 전' 창은 띄우지 않고 적용된 데이터로 돈다. 이 플레이 동안만 Run In Background를 켠다(꺼져 있으면 창이 포커스를 잃은 동안 게임이 멈춰 카메라 바탕색만 찍힌다). 끝나면 원래 값으로.
4. 단계를 돌린 뒤 플레이를 멈추고 처음 씬으로 돌아간다. 플레이에 들어가지 못하면(다른 도구가 막음) 5초 뒤 까닭을 쓰고 요청을 지운다.

**`PlayResults.txt` 형식**
- 첫 줄 `# 플레이 결과 — 시각`
- 상태 줄: `상태: 끝남 — 모든 단계를 돌렸습니다.` · `상태: 끝남 — 실패한 단계가 있습니다(아래 ✗).` · `상태: 중간에 멈춤 — n/m번 단계까지 …`(플레이가 바깥에서 멈춤 — 개발자 · 2-6) · 시작하지 못한 까닭(`컴파일 오류` · `열린 씬에 저장하지 않은 변경` · `씬이 없습니다` · `플레이에 들어가지 못했습니다`).
- 이어서: 씬 · DB '적용 전' 건수 · 새로 읽을 때 난 오류(XML로 읽히지 않는 UXML은 경로와 함께) · 단계마다 `번호. 단계 — 결과`(실패는 `✗`) · 그동안의 콘솔 오류·경고(같은 것은 처음 한 번, 코드 자리와 함께).

**둘러보기 기본**: 화면을 만든 뒤 화면마다 한 장, 상호작용(고르기 → 쓰기 → 대상)마다 앞뒤 한 장. PNG는 AI가 그림으로 읽는다.

```
# 예: 로비 → 정비 → 런 → 아이템을 캐릭터에게
wait 2
capture 10-lobby
command test.startRun
wait 1.5
command test.giveBread
open storage
click storage/tile@0
click storage/act-use
capture 20-targeting
click runHud/member@0
wait 2
capture 21-used
# 움직임: 창고를 여는 순간을 1초 녹화(영상 + 모음 그림)
record 30-storage-open 1.0
wait 0.15
open storage
wait 1.2
```

### 2-3. 녹화 — `record`

- 기본 2초 · 30fps(1~60) · 너비 1280까지. Unity에 든 인코더 `MediaEncoder`를 쓴다(설치 없음).
- `record` 다음 단계는 녹화와 **함께** 돈다(`record` 뒤에 `open`·`click` …을 적는다).
- 녹화 중의 다음 `record`는 앞 녹화가 끝날 때까지 기다린다. 모든 단계가 끝나도 녹화가 끝난 뒤 플레이를 멈춘다.
- AI가 볼 수 있게 고르게 뽑은 칸 16개를 한 장으로 `Captures/<이름>-frames.png`에 둔다(왼쪽 위부터 4열). 칸마다의 시각과 실제로 잡은 수는 결과에 있다.
- 움직임(나타나기 · 사라지기 · 자리 옮김)은 `record`로 확인한다: 모음 그림에서 칸마다의 투명도·자리로 시간과 방향을 본다(`Modules/UI-Design.md`).
- 실제로 잡은 수가 칸 수보다 많이 적으면(결과에 '끊겨 보일 수 있음') 에디터가 느린 것이다 → 짧게(1초 안팎) 나눠 찍는다.

### 2-4. 영상 요청 루틴

UI 애니메이션 · 캐릭터·스킬 이펙트와 모션 · 파티클 같은 연출은 **개발자가 요청할 때만** mp4로 보낸다(작업할 때마다 올리지 않는다).

- 그 순간 0.2초쯤 앞에서 `record <이름> <초>`를 적고, 그 뒤에 그 순간을 일으키는 단계를 적는다(그 상황이 없으면 테스트 명령을 먼저 만든다). 움직임 하나는 1~1.5초, 흐름은 3초 안팎, 30fps(빠른 이펙트는 60).
- 결과와 모음 그림을 먼저 보고(단계 실패 · 콘솔 오류 · '끊겨 보일 수 있음'이면 고쳐 다시 찍는다) `Captures/<이름>.mp4`를 보낸다.

### 2-5. 패키지 자동 받기(`PackageSync`)

- `Packages/manifest.json`이 `packages-lock.json`보다 새로우면 Unity 창이 뒤에 있어도 GBible이 다시 푼다(2초마다, 요청 파일 처리 전에도). 다 들어온 뒤 요청을 이어서 한다. 코드가 컴파일되지 않아도 돈다.
- `Logs/Editor.log`에 `[MomoiProject] Packages/manifest.json이 바뀌어 패키지를 다시 풉니다`가 남는다. 개발자에게 창을 눌러 달라고 하지 않는다.

### 2-6. 플레이 멈추기 · 게임 뷰 해상도

- **`Stop.request`**: 개발자가 켜 둔 플레이가 컴파일 · 테스트 · 플레이 요청을 막을 때 AI가 멈춘다. 내용은 비워도 되고, 적으면 결과에 까닭으로 남는다. 플레이 중이 아니면 아무것도 하지 않는다. 멈추면 그 플레이의 상태가 사라지므로 꼭 필요할 때만 쓰고 보고에 적는다.
- **`GameView.request`**: 한 줄 `1920x1080`(그 크기의 고정 해상도로) 또는 `restore`(개발자가 쓰던 크기로). 게임 뷰가 작게 도킹돼 있어 캡처 · 녹화의 글이 읽히지 않을 때 찍기 전에 바꾸고, 찍은 뒤 되돌린다.

## 3. 테스트 씬 · 테스트 명령 · 테스트 상황 만들기

### 3-1. 테스트 씬

단계 1에서 **한 반영 스크립트**로 게임 씬 → 테스트 씬 차례로 만든다(`GameSceneSetup.Ensure` 다음 `TestSceneSetup.Ensure` — 예는 `Modules/Setup.md` 2절). 둘 다 이미 있으면 건너뛴다.

- `TestSceneSetup.Ensure(path, copyFrom, scenario)`: `copyFrom` 씬을 복사해 `Assets/MomoiProject/Scenes/Test.unity`를 만들고 '[테스트]' 오브젝트에 `TestScene`을 붙인다. `copyFrom`이 없으면 빈 씬이 되므로 **게임 씬을 먼저** 만든다. 저장하지 않은 새 씬에 바뀐 것이 있으면 예외 — 씬을 저장·닫은 뒤 다음 컴파일에서 다시 돈다.
- 메뉴 **MomoiProject › 테스트 씬 열기**.

**컴포넌트 `TestScene`**(오브젝트 '[테스트]') 칸: 시작 상황(`scenario`) · 시드 · 따로 슬롯(`separateSlot`) · 속도 · 패널 · 멀티플레이(`multiplayer`, 지연 · 화면 없는 클라이언트 수 · 포트 · 주소).

**`Awake`에서 하는 일**(실행 순서 −10000, 다른 컴포넌트보다 먼저):
1. `GameScenes.Hold = true` — 판 데이터의 씬 필드가 달라도 테스트 씬에 머문다.
2. `separateSlot`이면 `GBibleRuntime.UseSlot("test", remember: false)` — 개발자의 실제 저장을 건드리지 않는다.
3. `scenario`가 있으면 `TestScenarios.Load(session, scenario, seed)`. 비었거나 불러오지 못하면(경고 "테스트 상황 '…'를 불러오지 못해 새 판으로 시작합니다") `GBibleRuntime.StartNewRun(session, seed)`.
4. `GameTime.SetSpeed(speed)`. `multiplayer`가 혼자가 아니면 멀티로 시작한다.

출시 빌드(`Debug.isDebugBuild` 거짓이고 에디터 아님)에서는 아무것도 하지 않는다.

**테스트 패널**(플레이 중 F1): 시간(×0.5~×4 · 멈춤) · Undo · 새 판 · 멀티 · 리플레이 · 테스트 상황(저장 · 불러오기) · 테스트 명령(분류별 버튼). 모니터 › 명령 탭에도 같은 테스트 상황 패널이 있다.

### 3-2. 테스트 명령(DB › 개발 › 개발 명령)

항목 하나 = 버튼 하나(모니터 명령 탭 · 테스트 패널). 로직 쪽 종류(`DebugCommandData`, ID 앞부분 `command`)라 AI가 반영 스크립트로 만들고(`Staging.Add(typeof(DebugCommandData), "goldPlus100")` → 칸을 채운다), 개발자는 문장 안의 값만 바꾼다. 분류(`category`)로 묶는다(예 "판" · "조각" · "적" · "상황").

| 칸 | 뜻 |
|---|---|
| `label` | 버튼 이름(비우면 ID) |
| `category` | 분류(기본 "개발") |
| `description` | 마우스를 올리면 보이는 글 |
| `outcomes` | 결과 Block 목록: 플레이어 데이터에 주기 · 이벤트 쏘기 · 로그에 기록 · 대상에게 효과 · 코딩한 결과 …(`Modules/Triggers-Outcomes.md`) |

- 무엇을 만드나: **주입**(인스턴스를 목록에 넣기 · 자원 주기 · 패시브 효과 얻기 · 상태 효과 걸기 · 적 만들기)과 **발동**(이벤트 쏘기)을 결과 Block으로.
- 누르면 결과 전체가 행동 하나(`DeveloperEditAction`, 타임라인 "[개발] 버튼 이름")로 돈다 — 기록되고 Undo된다.
- 숫자 칸에 '값'을 적으면 증감 대신 그 값으로 정한다(예 천장 89로).
- 결과도 `[BindTo]`도 없으면 검증 오류 "결과가 없습니다(무엇을 할지)."
- '다' 박자에서 만든 행동·Block을 쓰는 명령은 반영 스크립트 파일을 박자에 맞게 나눈다(`Modules/Core.md` 박자).

**코드가 필요한 명령 — DB 항목 + `[BindTo]`**(`GameIds` 상수가 생긴 다음 박자에 쓴다) — 규칙 함수를 거쳐야 하는 명령과 행동을 실행하는 명령('행동 실행' Block은 없다 — 안에서 `c.Game.Do(new 행동 { … })`)만. 결과 칸은 잠기고 함수가 결과가 된다(행동 하나라 Undo).

```csharp
[BindTo(GameIds.DebugCommand.KillAll)]
static void KillAll(TriggerContext c)          // 체력을 0으로 덮어쓰면 처치 이벤트·로그가 돌지 않는다 → 피해 규칙을 거친다
{
    foreach (var enemy in Rules.LivingEnemies(c.Game).ToArray()) Rules.Damage(c.Game, c.Game.Data().Run.hero, enemy, 9999);
}
```

- 값이 필요한데 기본 Block으로 안 되면, 그 동작을 값 칸이 있는 프로젝트 결과 Block(`Reward`)으로 만들어 명령의 결과 칸에 넣는다(`Modules/Triggers-Outcomes.md`).

**코드로 등록 — `session.Debug.Register(분류, 이름, 동작, 설명)`**: DB 항목으로 안 되는 것(행동 밖에서 할 일 — `CaptureSnapshot` 등)만. DB에 보이지 않는다.
- 자리: 판 데이터를 바꾸는 명령은 `Client/Bootstrap.cs`의 `RegisterRules`(모든 세션 — 멀티 서버에도 온다), 화면만 쓰는 명령(배속 · 봇 조종)은 `Started`(화면 세션만). 멀티에서 어느 쪽에서 도는지는 `Modules/Multiplayer.md`.
- [필수] 값을 바꾸는 명령은 안에서 `session.Do(new DeveloperEditAction { label = "골드 +100", Edit = () => … })`처럼 행동으로 감싼다(DB 항목처럼 저절로 감싸지지 않는다). 행동 밖에서 바꾸면 Undo되지 않고 덮어쓰기 경고가 난다.
- `if (Debug.isDebugBuild)`로 감싸지 않는다 — 출시 빌드는 `session.Debug.Enabled`가 거짓이라 `Register`가 아무것도 하지 않고 DB 항목도 등록되지 않는다(`new GameSession`으로 직접 만든 세션은 기본 참).
- 같은 분류·이름이면 덮어쓴다. 명령은 세션마다 등록된다(플레이 시작·슬롯 바꾸기 때 다시). 명령의 예외는 콘솔에 찍히고 창은 계속 돈다.
- 모니터에 이미 있는 것(시드 기록 · 도전과제 달성 · 기본 명령 — `Modules/DB-Editor.md` 10절)은 만들지 않는다.

### 3-3. 테스트 상황(`TestScenarios`)

지금 판(세션 구역 · 난수 · 게임 시각)과 프로필(메타 구역)의 스냅숏 파일이다.

- 개발자가 패널·모니터에서 저장한다. AI는 명세서·버그 보고의 상황을 **테스트 명령으로 만들어 두고** 저장 방법을 알린다. 예: 명령 '상황: 보스 직전'(층 10 · 카드 20장 · 유물 셋) → 개발자가 눌러 "보스 직전"으로 저장 → `TestScene` 시작 상황.
- `Save(session, 이름)`: `{ kind, name, savedAt, realNow, run = session.ExportRun(), meta = session.ExportMeta() }` JSON. 에디터는 `Assets/MomoiProject/Data/Tests/<이름>.json`(프로젝트와 함께 커밋), 개발 빌드는 `<persistentDataPath>/MomoiProject/Tests/`.
- `Load(session, 이름, seed = null)`: 프로필 → 판(`ImportMeta` → `ImportRun`). Undo 이력은 비워진다. `seed`를 주면 난수만 그 시드로. `realNow`가 있으면 현실 시각을 그 순간으로(`TestClock.SetNow`). 끝에 `GBibleRuntime.NotifyRunLoaded(session)`. 못 읽으면 저널에 이유를 남기고 `false`(던지지 않는다). 판에서 실패하면 프로필도 되돌린다.
- 행동 밖에서 부른다(행동 안이면 예외).
- 개발 빌드에는 `Assets/MomoiProject/Data/Tests/*.json`이 `StreamingAssets/MomoiProject/Tests/`로 들어간다(읽기 전용, 출시 빌드 제외). 같은 이름이면 기기에 저장한 것을 쓴다. Android·WebGL은 기기 저장분만 보인다.
- 데이터 클래스가 바뀌면 옛 상황은 경고·빈 값이 생길 수 있다 → 다시 저장한다(저장 변환처럼 맞추지 않는다).
- 멀티 클라이언트·리플레이에서는 저장·불러오기를 못 한다(서버·혼자일 때).

| 멤버 | 하는 일 |
|---|---|
| `TestScenarios.Folder` · `PathOf(이름)` · `Exists` · `Names()` · `BundledFolder` | 저장 위치 · 목록 · 빌드에 넣은 상황 |
| `Save` · `Load(session, 이름, seed)` · `Delete(이름)` | 저장 · 불러오기 · 지우기(저장한 것만) |
| `Simulate(…)` · `SaveReport(report, 이름)` | 5절 |
| `GBibleRuntime.UseSlot(슬롯, remember: false)` · `NotifyRunLoaded(session)` | 기억하지 않는 슬롯 · 판을 불러온 알림 |
| `TestClock.Offset` · `Shift(시간)` · `SetNow(utc)` · `Reset()` · `Now` | 테스트용 현실 시각 옮기기(개발 빌드·에디터에서 `Game.Now`에 얹힘, 플레이마다 0). 규칙은 `Game.Now`만 읽는다 |

## 4. 규칙 테스트

- 파일은 `Assets/MomoiProject/Code/Tests`. asmdef(`MomoiProject.Tests`)는 시작 설정이 만들었다 — Rules · `GBible.Core` · `GBible.Unity` · 켠 데이터 모듈 · Test Runner · NUnit을 참조한다. 화면 코드(Client)는 부를 수 없다(규칙이 Rules에 있어야 하는 이유).
- 세션을 손으로 만든다: `new GameSession(new SessionOptions { Seed = 7 })`. 넣지 않은 것은 없는 것이다(없는 밸런싱 값·상태 효과를 쓰면 "[MomoiProject] 없는 … '…'입니다" 예외, 정의하지 않은 패시브 효과는 발동하지 않는다).
- DB 수치를 넣지 않고 테스트에 필요한 수치만 넣는다(개발자가 DB를 바꿔도 테스트가 흔들리지 않는다).
- 게임과 같이 행동을 실행하고 값을 본다. Undo(`session.Undo()` 뒤 값)도 본다.
- 플레이어용 실패(`Game.Fail`·`Game.Pay`)는 `Assert.Throws<GameFailure>`(NUnit은 정확한 형식만 잡는다). "어떤 실패든"은 `Assert.Catch<InvalidOperationException>`.

| 넣을 것 | 테스트에서 |
|---|---|
| 플레이어 데이터 | `session.Data.Define(키, 구역, 처음 값, 이름)` |
| 밸런싱 값 | `session.Balance.Define(id, 값, 곡선 = null)` |
| 상태 효과 · 패시브 효과 · 가중치 표 | `session.Statuses.Define(StatusDefinition)` · `session.Passives.Define(PassiveDefinition)` · `session.Tables.Define(WeightTableDefinition)` — DB 항목 객체가 있으면 `ToDefinition()` |
| 액티브 효과 | `session.Abilities.Define(AbilityDefinition)` (DB 항목이면 `ToUsable()`) |
| 인스턴스 원본 | `session.DefineInstance(id, 원본)`(사용 기능이 붙은 원본은 `Game.Use`용으로 함께 등록) |
| `Game.Entry<T>(id)`로 읽는 DB 항목 | `CreateInstance<T>()` + `EditorAssignId(id)` → `session.Entries = id => …` |
| 플레이어마다 데이터(멀티) | `session.Data.DefinePerPlayer(키, DataZone.Session, 형식, 처음 값, 이름, ownerOnly, account, serverOnly)` → `AddPlayer(1)`·`AddPlayer(2)` → 행동은 `actorId = 2`, 밖은 `using (session.ActingAs(2))`(본보기 `Packages/com.momoi.gbible/Tests/Editor/PerPlayerDataTests.cs`) |
| 서버·클라이언트 함께(멀티) | `new MemoryNetwork { Manual = true }` + `NetServer`(`net.Server()`) + `NetClient`(`net.Client()`) → `net.Advance`·`server.Update`·`client.Update`를 몇 번(본보기 `NetTests.cs`). 서버 규칙은 Rules의 `ServerRules`로 같은 함수를 건다 |

```csharp
[SetUp]
public void SetUp()
{
    _session = new GameSession(new SessionOptions { Seed = 7 });
    _session.Data.Define(GameIds.PlayerData.Run.Id, DataZone.Session, new RunState(), "판");
    _session.Balance.Define(GameIds.Balance.StartHp, 70);
    _session.DefineInstance(GameIds.Instance.Goblin, new MonsterData { maxHp = 20, attackPattern = new List<int> { 6 } });
}

[Test]
public void 에너지가_모자라면_아무것도_바뀌지_않는다()
{
    Game.Do(new StartRun());                              // Game => _session.Game
    var battle = Game.Data().Run.battle; battle.energy = 0;   // 시험 준비(행동 밖)
    var hand = new List<string>(battle.hand);
    Assert.Throws<GameFailure>(() => Game.Do(new PlayCard { card = Rules.CardOf(Game, hand[0]) }));
    CollectionAssert.AreEqual(hand, Game.Data().Run.battle.hand);
}
```

- **시간 흘리기 — `session.Advance(초)`**: 고정 틱이면 한 틱씩 `EndFrame`을 불러 시간 규칙(예약 · 상태 효과 주기 · `pulse` · `Ticked`)이 실제처럼 돈다. `EndFrame(1.0)`을 직접 부르면 한 프레임 한도(`TickLimit`, 보통 8틱)에서 잘린다. `GBibleRuntime` 없이 만든 세션은 프레임이 흐르지 않는다.
- "이 행동을 하면?"만 보고 상태를 그대로 두려면 `Game.Preview(행동, g => 읽기)`.
- 자주 둘 테스트: 같은 시드면 같은 결과(세션 둘 비교) · 행동 뒤 Undo하면 전부 돌아옴 · 실패하면 아무것도 안 바뀜 · 메인 룰은 자리 순서가 결과를 바꾸는 경우 하나.
- 이벤트 시험은 `session.SimulateEvents`(이벤트 목록을 행동 하나로 쏜다) · `session.TrySimulateAchievement`(트리거로 달성).
- 화면은 규칙 테스트로 보지 않는다 — 플레이 요청(2-2)으로 본다.
- Test Runner 실행 동안만 테스트 어셈블리의 형식(`[BindTo]`·키워드)을 넣는다(`GameAssemblies.KeepTests`). 평소 DB 창·검증에는 섞이지 않는다. Test Framework(`com.unity.test-framework` 1.1 이상, `GBIBLE_TEST_FRAMEWORK`)가 있을 때만 돈다.

## 5. 자동 시뮬레이션(`TestScenarios.Simulate`)

같은 상황을 시드만 바꿔 여러 번 돌려 밸런스 숫자(승률 · 평균 턴)를 본다.

```csharp
var report = TestScenarios.Simulate(session, "보스 직전", runs: 200,
    step: s => AutoPlay.Step(s),                     // 플레이어의 한 수(프로젝트가 만든다, Game.Do). 판이 끝나면 false
    measure: s => new Dictionary<string, double> { ["win"] = Rules.Won(s) ? 1 : 0, ["turns"] = s.Game.Data().Run.turn });
Debug.Log(report.ToText());                         // "win: 평균 0.62 · 최소 0 · 최대 1" …
TestScenarios.SaveReport(report);                   // Tests/Reports/보스 직전-날짜.csv
```

- `Simulate(session, 상황, runs, step, measure, maxSteps = 1000, firstSeed = 1)` → `TestReport`(`Average(열)` · `Min` · `Max` · `Failures` · `ToText()` · `ToCsv()` — 엑셀용 UTF-8 BOM). 회차마다 시드는 `firstSeed + i`.
- `step`·`measure`가 예외를 던지면 그 회차는 `Failures`로 세고 다음으로. 상황을 못 불러오면 거기서 멈춘다. 끝나면(도중에 던져도) 처음 시드로 다시 연다.
- 라이브 세션에서 돈다. 턴제에 맞다. 실시간은 화면 판정을 `step`이 근사해야 한다.
- `step`에서 선택 대기(`Game.Ask`)가 생기면 답(`Game.Answer`)까지 `step`이 한다(안 하면 `maxSteps`까지 헛돈다).
- 회차마다 현실 시각이 상황을 저장한 순간에서 시작한다. 현실 시각 규칙(오프라인 보상·일일 초기화)은 `step`이 `TestClock.Shift`로 옮기며 시험한다.

## 6. 디버깅

모니터 탭별 조작은 `Modules/DB-Editor.md` 10절.

- **같은 판 다시 만들기**: DB › 시작 파일 › Bootstrap의 **개발 빌드에서 시드 고정**을 켠다(모니터 머리에 "시드 …"). 버그 직전을 테스트 상황으로 저장한다(`run.json`은 "행동마다 저장"이면 늘 덮인다).
- **원인 찾기**(개발자와 함께): 모니터 타임라인에서 값 하나로 거르고 묶어 보면 바뀐 줄의 **인과 관계**가 보인다. 실패한 행동은 행동 탭.
- **Undo로 앞뒤 비교**: 난수도 돌아가므로 같은 난수에서 값을 바꿔 다시 해 본다. Redo는 없다.
- 멀티는 시험 모드(지연 0.1 이상) + 모니터 머리에서 서버 세션 고르기(`Modules/Multiplayer.md` 10절). 실시간 액션(Undo 방식 "스냅샷")은 `session.CaptureSnapshot()`을 부르는 명령을 두고 일시정지·1프레임·배속으로 늦춰 본다.

**`[MomoiProject]` 경고 대응**(쌓아 두지 않는다 — 보이면 고친다)

| 경고(요약) | 대응 |
|---|---|
| Undo '…'가 행동 밖에서 바뀐 값을 덮었습니다 | 되돌릴 변경은 행동 안에서 |
| '…'이(가) Modify를 거치지 않고 바뀌었습니다 · 예전 방식(리플렉션)으로 비교합니다 · 값이 큽니다 | 행동 안에서 고치거나 `Modify` · `[Serializable]`·`List`·`Dictionary`로(`HashSet`·중첩 컬렉션 X), `com.unity.nuget.mono-cecil` 확인 · 자주 바뀌는 부분은 다른 키로 |
| 정의되지 않은 플레이어 데이터 '…' | 반영 스크립트로 만든다. 테스트는 `Define`을 먼저 |
| … '…'을(를) 찾을 수 없습니다(행동 '…'의 '…') · id가 비어 있는 … | 대상이 사라졌다(지연 실행이면 `Find`로 먼저 확인) · 새 객체는 행동 안에서 `Game.NewId` |
| …에 string id 필드가 없어 Find로 찾을 수 없습니다 · 행동 '…'의 처리기가 없습니다 | `public string id;`를 더한다 · `Run`을 쓰거나 처리기를 등록 |
| 트리거 사슬·행동 직전 이벤트 사슬 16단계 초과 · 조건 연쇄 평가 16회 초과 | 같은 이벤트를 다시 만들지 않게 거른다 · 서로를 조건으로 보는 항목을 끊는다 |
| [BindTo("…")]: 이 ID의 DB 항목이 없어 연결되지 않았습니다 | 반영 스크립트로 항목을 만들고 ID는 `GameIds` 상수로 |
| 구독자 오류 (클래스.함수) | 받는 함수를 고친다(대개 사라진 화면 오브젝트를 `Dispose`하지 않음) |
| …: 저장할 수 없는 참조입니다 | 플레이어 데이터에는 ID, 그림은 원본 인스턴스에서 |
| 개발 중 데이터 구조가 바뀌어 run.json을 초기화했습니다 | 개발 중엔 정상(`.reset-<시각>.json`). 출시 뒤엔 저장 변환(`Modules/Save-Settings.md`) |
| 판 끝 이벤트 '…'를 찾을 수 없습니다 | Bootstrap 화면에서 그 칸을 다시 고른다 |
| 필수 값이 비어 있습니다 · 읽기 코드가 없어 리플렉션으로 읽습니다 · 매개변수 없는 생성자가 없어 … | `[Serializable]`·`[GameEvent]`를 붙인다 · 생성자를 둔다 |
| [다국어] 텍스트가 없습니다 · 화면에 `[fail.…]` | 원문 표에 키를 더한다(`MomoiProject → 다국어 → 번역 검사`) · `Game.Fail`에 기본 문장 |
| GameDatabase를 찾을 수 없습니다 | 시작 설정을 적용하거나 DB 창을 한 번 연다 |
| 비용: 없는 플레이어 데이터 · 없는 상태 효과 '…' | `GameIds.PlayerData.X.Id` · 반영 스크립트로 만들고 `GameIds.Status` 상수 |
| 행동 안에서는 미리보기를 할 수 없습니다 | `Game.Preview`·`CanDo`는 화면 코드(행동 밖)에서 |

## 7. 에셋 관리

메뉴 **MomoiProject › 에셋 관리**. 탭: 넣을 것 · 목록(종류별, '쓰는 곳 n' · '바꾸기…' · '위치') · 안 쓰는 것 · 폴더 정돈. 탐색기에서 끌어 놓으면 가져오기.

**종류별 폴더**: 그림 `Assets/Dev/Art` · 소리 `Assets/Dev/Audio` · 글꼴 `Assets/Dev/Fonts` · 모델 `Assets/Dev/Models` · 프리팹 `Assets/Dev/Prefabs` · 씬 `Assets/Dev/Scenes` · 머티리얼 `Assets/Dev/Materials` · 애니메이션 `Assets/Dev/Animations` · UI `Assets/Dev/UI` · 영상 `Assets/Dev/Video`. 글꼴은 GBible 기본 Pretendard가 저절로 들어가고 바꿀 때만 개발자가 가져온다.

### 7-1. 임시 에셋과 넣을 것(AI — 반영 스크립트에서)

```csharp
[DbSeed("1")]
static void Art()
{
    var art = AssetRequests.Sprite("Assets/Dev/Art/Cards/fireball.png", 256, 256, "카드 '파이어볼' 그림", "주황 불꽃, 카드 틀 안쪽");
    AssetRequests.Audio("Assets/Dev/Audio/Sfx/hit.wav", "맞을 때 효과음", seconds: 0.3f);
    AssetRequests.Request("Assets/Dev/Fonts/Title.ttf", "타이틀 로고 글꼴", note: "붓글씨 느낌");   // 임시 파일 없이 목록만
    // 원본 스프라이트 칸에 바로 넣는다: new CardDef { art = AssetDatabase.LoadAssetAtPath<Sprite>(art) }
}
```

- 임시 그림 = 단색 PNG를 Sprite(한 장짜리)로, 임시 소리 = 무음 WAV(`seconds` 기본 0.5초). 목록은 `Assets/MomoiProject/Data/AssetRequests.json`(프로젝트와 함께 커밋).
- 이미 파일이 있으면(옮겼어도 — GUID로 찾는다) 만들지 않고 설명만 고친다. 다시 돌아도 안전하다. 함수는 지금 경로를 돌려준다.
- 상태는 저절로 정해진다(`AssetRequests.StateOf`): '파일 없음' · '종류가 다릅니다' · '아직 임시 에셋' · 넣음(✓).
- 개발자는 그 줄의 '파일 넣기…'·'다시 넣기…'로 진짜 파일을 고른다 — **같은 경로에 내용을 덮어 GUID가 그대로**라 씬·프리팹·DB가 모두 새 것을 쓴다.

### 7-2. 프리팹(AI가 만든다)

개발자는 리소스(스프라이트 시트 · 애니메이션 클립 · 소리)를 종류별 폴더에 두고 양식(무엇이 붙나)을 말로 준다. AI가 반영 스크립트로 `Assets/MomoiProject/Prefabs/`(시스템 폴더 — 에셋 관리 목록 밖)에 만든다. `Assets/Dev/Prefabs`는 개발자가 따로 가져온 프리팹(에셋 스토어 등) 자리다.

```csharp
[DbSeed("1")]   // 양식이 바뀌면 "2" — 같은 경로에 다시 만든다(GUID 그대로, 씬에 놓인 것도 따라온다)
static void Hero()
{
    const string folder = "Assets/MomoiProject/Prefabs";
    EditorDatabase.EnsureFolder(folder);
    var root = new GameObject("Hero");
    root.AddComponent<SpriteRenderer>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Dev/Art/Hero/hero.png");
    // Animator: AnimatorController.CreateAnimatorControllerAtPath(folder + "/Hero.controller") + AddMotion(Assets/Dev/Animations/Hero/*.anim)
    root.AddComponent<CircleCollider2D>().radius = 0.3f;
    var prefab = PrefabUtility.SaveAsPrefabAsset(root, folder + "/Hero.prefab");
    Object.DestroyImmediate(root);
    if (EditorDatabase.Instance.FindById("heroPrefab") != null) return;            // DB › 프리팹 항목은 처음 한 번만
    ((PrefabData)EditorDatabase.Staging.Add(typeof(PrefabData), "heroPrefab")).prefab = prefab;
}
// 화면 코드: Game.Entry<PrefabData>(GameIds.Prefab.HeroPrefab).prefab
```

- 프리팹은 '적용 전'을 거치지 않는다. 크기·위치도 양식의 일부라 바꿀 때는 양식에 반영해 다시 만든다. 튜닝 숫자(속도·사거리)는 원본 칸·밸런싱 값에 둔다(다시 만들면 덮인다).

### 7-3. 창이 하는 일

- **관리 대상**: `Assets/` 아래에서 시스템 폴더(`Assets/MomoiProject` · `Plugins` · `StreamingAssets` · `Editor` · `Resources` · `TextMesh Pro` · `Settings` · `_Unused` 등)와 코드를 뺀 것. 종류는 확장자로(`AssetTools.KindOf`).
- **가져오기**(`AssetTools.Import`): 종류별 폴더로 복사(`.meta` 빼고). 같은 이름이면 `이름 1.png`.
- **바꾸기**(`AssetTools.Replace`): 같은 종류만(기타는 같은 확장자만). 확장자가 다르면 `MoveAsset`으로 바꿔(GUID 유지) 덮는다. **Undo가 없다**(Git으로 되돌린다).
- **쓰는 곳**(`UsedBy`): 의존(`GetDependencies`)을 거꾸로 묶은 표.
- **안 쓰는 것**(`Unused`): `Assets/Dev` 안에서 뿌리(빌드 씬 · `Assets/Dev`의 씬 · `Assets/MomoiProject` · `Resources` · DB 항목 · Addressables · 넣을 것 목록)에서 닿지 않는 것. **코드가 경로 글자로 불러오는 것은 연결이 안 보인다.** 옮기면 `Assets/Dev/_Unused/<원래 경로>`(지우지 않음), 목록 `MomoiProjectBackups/<시각>-unused/moves.tsv` — '마지막 옮기기 되돌리기'.
- **폴더 정돈**(`Misplaced`·`Tidy`): `Assets/Dev` 안에서 종류별 폴더 밖의 에셋을 그 폴더로(하위 폴더 모양 유지 — `Assets/Dev/Cards/a.png` → `Assets/Dev/Art/Cards/a.png`). 코드 든 폴더 · 씬 옆 같은 이름 폴더 · `Resources` · Addressables는 건드리지 않는다. 목록 `…-tidy/moves.tsv` — '마지막 정돈 되돌리기'(`UndoMoves`).
- 스프라이트를 자를 크기는 스프라이트 틀로 정한다(`Modules/DB-Editor.md` 12절).

| 멤버 | 하는 일 |
|---|---|
| `AssetRequests.Sprite(path, w, h, 쓰는 곳, 느낌)` · `Audio(path, 쓰는 곳, seconds, 느낌)` · `Request(path, 쓰는 곳, 크기, 느낌)` | 임시 에셋 + 넣을 것 |
| `AssetRequests.Load()` · `PathOf(줄)` · `StateOf(줄)` · `Refresh()` · `Put(줄, 파일)` · `MarkDone(path)` · `Remove(path)` | 목록 · 지금 경로 · 상태 · 맞추기 · 파일 넣기 · 넣음 표시 · 줄 지우기(파일은 그대로) |
| `AssetTools.Import` · `Replace` · `UsedBy` · `Unused` · `MoveToUnused` · `Misplaced` · `Tidy` · `LastMoveLog(tag)` · `UndoMoves(log)` · `FolderFor(kind)` · `KindOf(path)` · `EnsureFolder` | `tag` = `"unused"` · `"tidy"` |

## 8. 스파인 들이기(Spine — 외부 런타임)

스파인 캐릭터는 개발자가 스파인 에디터에서 내보낸 파일로 들어온다. AI는 런타임 패키지를 들이고, 가져오기 설정을 맞추고, 띄워서 확인한다. 개발자의 내보내기 설정은 사람용 가이드 `Documentation~/Guide/06-Assets.md`.

- 내보낸 파일만으로 되는 것: 재생 · 섞기 · 스킨 · 부착물 바꾸기 · 이벤트 · 뼈 따라가기 · 조종 뼈 움직이기. 뼈·메시·키 고치기와 다시 내보내기(버전 · 알파 방식 · 아틀라스)는 스파인 에디터가 있어야 한다(개발자).
- 아래 버전 숫자는 2026-10 기준 예다. 버전이 바뀌면 굵은 규칙을 따르고 숫자는 그때 다시 확인한다.

### 8-1. 버전 호환

- **런타임은 파일과 앞 두 자리(major.minor)가 같아야 한다.** 끝자리(patch)는 달라도 된다. 파일 버전은 JSON 맨 앞 `"skeleton": { … "spine": "4.2.43" }`, 바이너리는 머리 몇 바이트 뒤의 글자(`4.2.33`).
- **런타임마다 지원 Unity 범위가 다르다.** 받기 전에 공식 다운로드 페이지(`esotericsoftware.com/spine-unity-download`)에서 지원 범위와 최신 날짜를 확인한다.
- **고르는 순서**: ① 파일 버전의 런타임이 프로젝트 Unity를 지원하면 그것 ② 아니면 개발자에게 지원되는 버전으로 다시 내보낼 수 있는지 묻는다 ③ 파일만 있으면 그 런타임을 들여와 고친다(8-3).
- **런타임 버전마다 기본값(알파 방식 등)이 다르다.** 넣을 때마다 8-4로 확인한다.
- **버전을 올릴 때**: 파일을 새 에디터로 다시 내보내고 manifest 주소 끝(`#x.y`)을 바꾼다. 8-3으로 고친 사본이 있으면 새 버전이 그 Unity를 지원하는지 보고 사본을 지운 뒤 git 주소로 되돌린다.

| 런타임 | 공식 지원 Unity | 알파 기본 | Unity 6000.6에서 |
|---|---|---|---|
| 4.3 | 6000.4까지 | 스트레이트 | 확인 안 함 |
| 4.2 | 6000.3까지 | PMA | 4.2.120은 컴파일 오류 → 8-3으로 고쳐 씀 |

### 8-2. 설치(AI)

1. [필수] 먼저 묻는다: 받을 것(git 주소 두 개) · 버전 · 넣을 프로젝트.
2. `Packages/manifest.json`의 `dependencies`에 두 줄(`<버전>` = `4.2` · `4.3` …):
   ```json
   "com.esotericsoftware.spine.spine-csharp": "https://github.com/EsotericSoftware/spine-runtimes.git?path=spine-csharp/src#<버전>",
   "com.esotericsoftware.spine.spine-unity": "https://github.com/EsotericSoftware/spine-runtimes.git?path=spine-unity/Assets/Spine#<버전>",
   ```
   unitypackage는 쓰지 않는다(`Assets/Spine`·`Assets/Spine Examples`가 생긴다).
3. 패키지는 GBible이 저절로 받는다(2-5). 다 들어왔는지는 `Logs/Editor.log`의 `[MomoiProject] … 패키지를 다시 풉니다`와 `Packages/packages-lock.json`의 새 줄로 본다.
4. `Logs/Editor.log`에 `error CS`가 없는지 본다. 있으면 8-3.
5. [필수] 스파인은 처음 돌 때 `Assets/Editor/SpineSettings.asset`을 만든다. 경로가 스파인 코드에 고정돼 있어 옮기지 않는다(폴더 규칙의 예외 — 프로젝트와 함께 커밋).

### 8-3. 지원 범위 밖 Unity에서 옛 런타임을 쓸 때

1. `Library/PackageCache/com.esotericsoftware.spine.spine-unity@…`를 `Packages/com.esotericsoftware.spine.spine-unity`로 복사한다(embedded 패키지 — 함께 커밋). manifest에서 그 줄을 지우고 다시 푼다.
2. **`error CS`만 고친다**(경고는 둔다). 대개 Unity가 오류로 막은 옛 API다(`CS0619 … obsolete`).
3. **고치는 법은 직접 짓지 않는다.** 같은 저장소의 새 버전 브랜치가 같은 줄을 어떻게 바꿨는지 보고 따른다. 새 줄은 `#if UNITY_xxxx_OR_NEWER` 쪽, 옛 줄은 `#else` 쪽에 남긴다.
4. 다시 컴파일한다. spine-csharp는 Unity API를 쓰지 않아 대개 git 그대로 둔다.
5. 이 사본은 git으로 저절로 바뀌지 않는다(올릴 때는 8-1).

예: Unity 6000.6 · spine-unity 4.2.120은 `Object.GetInstanceID()`가 막혀 4.3 브랜치를 따라 고쳤다. UI 실험실(`UITemplateLab`)의 `Packages/com.esotericsoftware.spine.spine-unity`가 그 사본이다 — 같은 버전이면 복사해 쓴다.

### 8-4. 알파 — PMA인지 스트레이트인지

어긋나면 가장자리가 검거나 하얗게 뜬다.
- **아는 법**: 4.x 아틀라스(`.atlas.txt`)에 `pma:true` 줄이 있으면 PMA, 없으면 스트레이트. 밖에서 받은 파일은 픽셀로 본다 — 반투명 픽셀에서 RGB가 알파보다 큰 칸이 많으면 스트레이트(PMA는 늘 RGB ≤ 알파).
- **파일을 넣기 전에** `Assets/Editor/SpineSettings.asset`을 고친다(.meta가 없는 새 텍스처를 가져올 때만 적용된다).
  - 스트레이트: `textureSettingsReference` = 패키지 `Editor/spine-unity/Editor/ImporterPresets/StraightAlphaPreset.preset` 경로. `blendModeMaterialMultiply`·`Screen`·`Additive` = 패키지 `Runtime/spine-unity/SkeletonDataModifierAssets/BlendModeMaterials/`의 `SkeletonStraight…` 머티리얼(`{fileID: 2100000, guid: <.meta의 guid>, type: 2}`).
  - PMA: `textureSettingsReference`를 비우고(또는 `PMATexturePreset.preset`), 블렌드 머티리얼은 `SkeletonPMA…`.
- **확인**: 스트레이트면 생긴 머티리얼에 `_StraightAlphaInput: 1`, 텍스처 .meta에 `sRGBTexture: 1`·`alphaIsTransparency: 1`. 잘못 들어왔으면 생긴 에셋과 텍스처 .meta를 지우고 다시 넣는다.

### 8-5. 넣을 파일

- 자리는 `Assets/Dev/Art/Spine/<이름>/`.
- 뼈대 데이터는 **하나만**(`.skel.bytes` 또는 `.json`). 둘 다 넣으면 `_SkeletonData`가 두 벌 생긴다.
- `.skel`·`.atlas`는 `.skel.bytes`·`.atlas.txt`로 바꿔 넣는다(그대로면 못 읽는다).
- `.spine`(에디터 프로젝트 파일)은 넣지 않는다. 밖에서 받은 자료(다른 게임에서 나온 파일 등)는 저장소에 넣지 않는다(`.gitignore`).

### 8-6. 띄우기 · 재생 · 애니메이션 맵핑

- 파일을 넣으면 `<이름>_SkeletonData.asset`이 생긴다. 화면·DB 칸·씬 오브젝트가 이 에셋을 참조로 가진다(경로 글자로 찾지 않는다). 코드로는 `SkeletonAnimation.NewSkeletonAnimationGameObject(데이터)`. 월드 장면에 둔다.
- 트랙: 0번은 바탕 — `SetAnimation(0, 시작, false)` → `AddAnimation(0, 반복, true, 0)`. 1번 위는 덧입히기(조종·표정·반응) — 켜고 끌 때 섞는다(`SetEmptyAnimation`·`AddEmptyAnimation` + `MixDuration`). 그냥 바꾸면 한 프레임에 튄다.
- [필수] 코드는 역할(시작 · 기본 반복 · 조종 시작 · 조종 끝 · 반응 …)만 알고, 역할마다 쓸 애니메이션은 캐릭터의 DB 칸에 둔다(개발자가 이름을 바꾸거나 갈아 끼운다). 조종 뼈의 맵핑(뼈 → 따라가는 제약 → 세기 애니메이션 → 범위)도 같은 칸에.
- 이름은 데이터에서 읽는다: `데이터.GetSkeletonData(true)`의 `Animations`·`Bones`·`Skins`. 없는 이름이면 경고하고 첫 애니메이션으로.
- 확인용 테스트 명령을 애니메이션마다 저절로 만든다(`spine.play.<이름>` — `session.Debug.Register`). 예: UI 실험실 `Code/Client/Lab/Spine/SpineLab.cs`.

### 8-7. 조종 뼈 — 조이스틱식

조종 뼈 = 다른 뼈들이 IK·transform 제약으로 따라가는 뼈(예 `Touch_Point` 고개·얼굴, `Touch_Eye` 눈동자, `HandFollow` 손). 마우스로 움직인다. **고개는 훨씬 덜 돌린다** — 범위를 작게 잡아 몇 도만 돌게 한다(크게 잡으면 IK 목표가 목·머리 회전축을 넘어 고개가 꺾이거나 뒤집힌다).

1. **데이터에서 찾는다**: 제약의 `target`이 되는 뼈, 그 제약의 세기(mix)를 올리고 내리는 애니메이션(`Look_01_M`·`LookEnd_01_M`). 세기가 셋업에 이미 있는 뼈(시선)는 애니메이션이 필요 없다.
2. **입력**: 가운데 = 조종 뼈의 셋업 자리. 포인터까지 거리를 **화면 px 반지름**으로 나누고 1을 넘으면 1로 자른다(화면 px로 잡지 않으면 몇 px만에 끝까지 가서 테두리에서 방향이 확 바뀐다). 정사영 카메라면 `Screen.height / (orthographicSize × 2)`로 px → 유닛. 그 값에 범위를 곱한다(방향마다 다르게 — 좌우·위 `reach`, 아래 `reachDown`, IK가 꺾이는 쪽만 좁힌다).
3. **출력**: 시작할 때 `skeleton.SetToSetupPose()` → `UpdateWorldTransform(Physics.None)` → `parent.GetWorldToLocalMatrix`로 부모 행렬을 한 번 잡는다. 매 프레임 애니메이션 적용 뒤(`SkeletonAnimation.UpdateLocal`) 오프셋을 그 행렬로 바꿔 뼈의 로컬 x·y에 더한다(키가 있는 뼈는 그 값에, 없는 뼈는 처음 값에). **지금 자세로 화면 자리를 고정(`bone.SetPositionSkeletonSpace`)하면 튄다** — 조종 뼈가 머리의 자식이면 되먹임이 생긴다.
4. **움직임**: 오프셋은 `Vector2.SmoothDamp(현재, 목표, ref 속도, smoothTime, maxSpeed)`(뼈마다 최고 속도). 누르면 조종 애니메이션을 위 트랙에 **섞어서** 켠다: 트랙이 비어 있으면 `SetEmptyAnimation(트랙, 0)` → `AddAnimation(…).MixDuration = mixTime`. 그냥 `SetAnimation`하면 IK 세기가 한 프레임에 올라 고개가 확 돈다.
5. **놓으면** 끝 애니메이션 + `AddEmptyAnimation`(같은 섞임 시간). 오프셋이 0으로 돌아오면 뼈를 원래 값으로 되돌린다(키 없는 뼈는 옮긴 값이 남는다).
6. **범위 정하기**: 고개 뼈는 방향마다 각도를 재며 갑자기 뛰기 전까지, 그 안에서 작게. 시선 뼈는 흰자와 눈동자 폭 차이(아틀라스 크기 ÷ 아틀라스 `scale`)의 반쪽에서 70% 정도.
7. **시선 뼈는 잡지 않는다** — 누르는 동안 어디서든 포인터를 따라가고 놓으면 돌아온다. 화면(UI) 칸 위의 포인터는 보내지 않는다.

- 예시 값(캐릭터 하나에 맞춘 것): 반지름 160px · `smoothTime` 0.25 · `mixTime` 0.3 · 얼굴 `reach` 1 · `reachDown` 0.5 · `maxSpeed` 1.2(고개 약 ±5°) · 시선 `reach` 1.
- 예: UI 실험실 `Code/Client/Lab/Spine/` — `SpineDrag.cs`(구현) · `SpineDragMarkers.cs`(표시: 점 = 지금 자리, 십자 = 가운데, 고리 = 목표, 타원 = 범위, 흐린 원 = 반지름) · `SpineLab.cs`(명령 `spine.drag.*`·`spine.markers`). **값을 맞출 때는 표시를 켜고 본다.**

### 8-8. 그 밖

- 스파인을 부르는 프로젝트 코드는 asmdef 참조에 `spine-unity`·`spine-csharp`를 더한다(선택 기능 동기화가 지우지 않는다).
- URP: 기본 셰이더 `Spine/Skeleton`은 URP에서도 그린다(빛 안 받음). 빛을 받으려면 `com.esotericsoftware.spine.urp-shaders`.
- 화면(UI Toolkit) 안: 4.3부터 `com.esotericsoftware.spine.ui-toolkit`(아직 써 보지 않음). 없으면 월드 장면에. `SkeletonGraphic`(UGUI)은 그때 묻는다.
- 확인: 테스트 명령으로 띄우고 플레이 요청 `capture`로 찍는다. 카메라는 데이터 범위(`SkeletonData.X·Y·Width·Height` × 크기)에 맞춘다. 카메라 뼈가 든 데이터는 애니메이션이 화면을 확대·이동한다(오류 아님).
- 라이선스: 스파인 런타임을 넣은 제품은 사용자마다 스파인 에디터 라이선스가 있어야 한다(Spine Runtimes License). 출시 전에 개발자에게 알린다.

## 9. 주의할 점

- 테스트 씬에서 '따로 슬롯'을 끄면 개발자의 실제 저장으로 돈다(판 저장이 덮일 수 있다).
- 플레이 요청이 시작하지 않음 → 열린 씬에 저장 안 한 변경, 컴파일 오류, 플레이 중. 그림이 바탕색뿐 → 화면이 안 열렸거나(단계 결과의 ✗를 본다) 첫 `wait`가 짧다.
