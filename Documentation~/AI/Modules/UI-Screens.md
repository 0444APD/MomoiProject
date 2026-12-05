# 화면(UI Toolkit) — 화면 시스템

HUD · 메뉴 · 팝업 · 상점 · 타이틀처럼 UI Toolkit으로 만드는 화면의 **기술**을 다룬다: DB › 화면 · 열기 · 닫기 · 층 · binding-path · 화면 코드(`GameScreen`) · 입력 → 행동 · 목록 칸 · 기본 화면.
화면의 디자인 · 움직임과 UI 키트는 `Modules/UI-Design.md`가 가진다(화면을 만들면 그 문서도 읽는다 — 순서는 2-2, 문법은 3절). 씬에 놓이는 오브젝트 · 연출 대기열 · 씬 흐름은 `Modules/View-Scenes.md`.

## 1. 핵심 규칙

- [필수] 화면이 가격 같은 규칙 값을 행동 필드에 넣지 않는다(`new BuyCard { source, price = … }` 금지). 행동은 무엇을 할지만 받고 값은 규칙이 원본 · 밸런싱 값에서 읽는다. 화면은 같은 값을 읽어 보이기만 한다(10-2).
- 토글 · 슬라이더의 binding-path는 값을 **보이기만** 한다. 플레이어가 바꾼 값은 `RegisterValueChangedCallback`에서 행동으로 보낸다. 설정(기기마다의 값)은 플레이어 데이터가 아니라 `GameSettings.Set`이다(기본 설정 화면이 한다).
- [필수] DB › 화면 설정 칸을 AI가 바꿀 때는 새로 만들지 않고 `EditorDatabase.Staging.Work(항목)`으로 작업본을 받아 그 칸만 바꾼다(2-3).
- [필수] 라이브러리 `Resources/MomoiProject/Screens.uss`는 고치지 않는다. 바꿀 것은 테마 USS에서 덮는다.
- 고르기 창 · 확인 · 설정 · 세이브 슬롯 · 일시정지 · 알림은 기본 화면(8절)을 쓰고 새로 만들지 않는다.
- 화면은 "UXML · USS 파일 + DB 항목 + 화면 코드"로 끝나고 인스펙터에서 연결할 것이 없다. 그림 · 소리 같은 에셋만 사람이 넣는다. 프로젝트에 UGUI(`UnityEngine.UI`)를 들이지 않는다.
- 화면 코드에 `try`/`catch`나 `Busy` 검사를 쓰지 않는다. `OnClick` · `GameScreens.Do`가 한다(6절).

## 2. 화면 하나 만들기

화면 하나 = UXML(모양) + DB › 화면 항목(층 · 뒷배경 · 뒤로로 닫기 · 열 씬 …) + 필요하면 화면 코드(`[BindTo(GameIds.Screen.X)] class X : GameScreen`). 코드 없는 화면은 그대로 열린다(`PlainScreen`).

1. `Assets/MomoiProject/UI/Screens/<이름>.uxml`, 목록이 있으면 `Assets/MomoiProject/UI/Items/<칸 이름>.uxml`. 값 칸은 binding-path, 버튼 · 목록 컨테이너에는 `name`. USS · 클래스 · 배치의 문법은 `Modules/UI-Design.md` 3절.
2. DB 반영 스크립트(`Modules/Core.md`)에 화면 항목을 더한다. `ScreenSetup.Ensure()`를 먼저 부른다.
3. Unity가 다시 읽게 한다(AI는 `Logs/MomoiProject/RunTests.request`). 반영 스크립트가 돌아 새 항목이 저절로 적용되고, 다시 컴파일되면 `GameIds.Screen.X`가 생긴다.
4. 버튼 · 목록이 있으면 그다음 `Assets/MomoiProject/Code/Client/Screens/<이름>.cs`(상수가 생기기 전에는 넣지 않는다 — `Modules/UI-Design.md` 3-1).
5. 그림 자리는 임시 그림으로 채운다(`AssetRequests.Sprite` — `Modules/UI-Design.md` 3-9).
6. `Play.request`로 둘러보고 찍은 그림을 `Modules/UI-Design.md` 2-3 · 6절대로 확인한다.

```csharp
// Assets/MomoiProject/Code/Editor/Seeds/ScreenSeeds.cs — DB 반영 스크립트(컴파일 뒤 저절로 돈다)
[DbSeed("1")]
static void Screens()
{
    ScreenSetup.Ensure();
    Add("battleHud", "Assets/MomoiProject/UI/Screens/BattleHud.uxml", ScreenLayer.Base, back: false, scene: "Battle");
    Add("shop", "Assets/MomoiProject/UI/Screens/Shop.uxml", ScreenLayer.Window, back: true);
}

static void Add(string id, string uxml, ScreenLayer layer, bool back, string scene = null, ScreenBackdrop backdrop = ScreenBackdrop.Plain)
{
    if (EditorDatabase.Instance.FindById(id) != null) return;   // 이미 있으면 건너뛴다(개발자가 맞춘 값을 덮지 않는다)
    var screen = (ScreenData)EditorDatabase.Staging.Add(typeof(ScreenData), id);
    screen.layout = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(uxml);
    screen.layer = layer;
    screen.backdrop = backdrop;     // 화면에 맞게 고른다
    screen.closeOnBack = back;
    if (scene != null) screen.scenes.Add(scene);
    // 프로젝트 USS 한 파일을 모든 화면에: screen.styles.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/MomoiProject/UI/Screens/<프로젝트>.uss"));
}
```

### 2-1. 화면 준비 — `ScreenSetup.Ensure()`

AI가 화면 반영 스크립트 맨 앞에서 부른다(메뉴는 없다). 파일 · 항목이 이미 있으면 건너뛴다. 시작 설정을 마친 프로젝트는 에디터를 열 때 DB › 화면 설정 항목이 없으면 이것을 불러 항목을 바로 저장한다.

| 만드는 것 | 뜻 |
|---|---|
| `Assets/MomoiProject/UI/DefaultTheme.tss` | UI Toolkit 기본 테마(버튼 · 슬라이더의 기본 모양) |
| `Assets/MomoiProject/UI/PanelSettings.asset` | 1920×1080 기준 화면 맞춤 + 위 테마 |
| `Assets/MomoiProject/UI/Theme.uss` | 프로젝트 테마(`--momoi-…` 변수) |
| `Assets/MomoiProject/UI/Screens/` · `Assets/MomoiProject/UI/Items/` | 화면 UXML · USS, 목록 칸 UXML 폴더 |
| DB › 화면 설정 `screenSettings` | 위 Panel Settings · 테마가 연결된 항목. 반영 스크립트에서 새로 만들면 저절로 적용, 에디터를 열 때 만들면 바로 저장. 항목은 있는데 연결만 빠졌으면 그 칸만 채운 작업본('적용 전' — 개발자가 Ctrl+S) |
| 글꼴 에셋 | '글꼴' · '글꼴 에셋' 칸이 둘 다 비었으면 GBible 기본 글꼴 세 벌을 만들어 넣는다(9절) |

### 2-2. DB › 화면(사이드바 DB 그룹)

화면 항목은 AI가 반영 스크립트로 만든다(DB 창은 이 종류의 추가 · 삭제를 잠근다). 개발자는 칸의 값을 바꾼다. ID 상수는 `GameIds.Screen.X`(ID `battleHud` → `GameIds.Screen.BattleHud`).

| 칸 | 툴팁 | 값 |
|---|---|---|
| `layout` | UXML | 화면 UXML |
| `styles` | 더할 USS | 이 화면의 트리에만 붙는 USS |
| `items` | 목록 칸 UXML | 목록 한 칸 UXML들(코드 `Item("파일 이름")`) |
| `layer` | 층 | `바탕(HUD)` / `창(메뉴)`(기본) / `팝업(위에 뜨는 창)` / `알림(입력을 막지 않음)` |
| `backdrop` | 뒷배경 | `일반 배경`(기본) / `블러(뒤를 흐리게)` / `UI 배경(화면 전체를 덮음)` — 화면에 맞게 고른다 |
| `blockInput` | 아래 입력 막기 | 창일 때. 기본 켬 |
| `closeOnBack` | 뒤로(Esc)로 닫기 | 기본 켬. HUD는 끈다 |
| `pauseTime` | 열린 동안 게임 시간 멈춤 | 기본 끔 |
| `scenes` | 열 씬 | 씬 이름들. 그 씬이면 열고 아니면 닫는다(3절) |
| `openOnStart` | 게임이 켜지면 열기 | 기본 끔 |

- 검증: UXML이 없으면 오류. '게임이 켜지면 열기'와 '열 씬'을 함께 켜면 경고.

### 2-3. DB › 화면 설정(사이드바 개발 그룹 — 항목 하나)

| 칸 | 툴팁 | 값 |
|---|---|---|
| `panelSettings` | Panel Settings | `Assets/MomoiProject/UI/PanelSettings.asset` |
| `theme` | 테마 USS | 모든 화면에 붙는 USS 목록 |
| `font` | 글꼴 | 한글이 든 TTF · OTF(굵은 글은 가짜 굵게) |
| `fontAsset` | 글꼴 에셋 | TextCore Font Asset. 넣으면 `font`보다 먼저. 비면 화면 준비가 GBible 기본을 넣는다 |
| `choiceWindow` | 고르기 창 저절로 | 기본 켬(8절) |
| `pauseWhileChoosing` | 고르는 동안 게임 시간 멈춤 | 기본 끔(8절) |
| `failureToast` | 실패를 알림으로 | 기본 켬 |
| `pauseMenu` | Esc로 일시정지 메뉴 | 기본 끔 |

- 항목은 하나만 둔다(둘 이상이면 첫 항목). 검증: Panel Settings가 비면 경고, 글꼴 · 글꼴 에셋이 둘 다 비면 경고(기기에 따라 한글이 빈 네모로 보인다), 테마 USS에 빈 칸이 있으면 오류.
- **AI가 이 칸을 바꿀 때**: 항목은 보통 에디터를 열 때 이미 만들어져 있으므로 작업본을 받아 그 칸만 바꾼다 — 반영 스크립트가 끝나면 바로 적용된다. 개발자가 이 항목을 고치다 저장하지 않았으면 '적용 전'으로 남고 경고가 뜬다(그때만 보고의 '알릴 것'에 Ctrl+S를 적는다). 반영 스크립트는 버전마다 한 번만 돌므로 "이미 켜져 있으면" 같은 검사는 필요 없다.

```csharp
[DbSeed("1")]
static void ScreenOptions()
{
    ScreenSetup.Ensure();
    var settings = EditorDatabase.Instance.OfType<ScreenSettingsData>().First();
    var work = (ScreenSettingsData)EditorDatabase.Staging.Work(settings);   // 이미 있던 항목이면 작업본, 방금 만든 새 항목이면 그대로
    work.pauseWhileChoosing = true;                                         // 레벨업 고르는 동안 시간 멈춤
    work.pauseMenu = true;                                                  // Esc로 일시정지 메뉴
    EditorDatabase.Staging.Touch();
}
```

## 3. 열기 · 닫기 · 층

```
게임이 켜짐(GBibleRuntime.Start)
  └ GameScreens.Initialize: DB › 화면 · 화면 설정을 읽고 화면 코드를 한 번 만든다([BindTo] 클래스 — 리플렉션은 여기서만)
       '게임이 켜지면 열기' 화면 · 지금 씬의 '열 씬' 화면을 연다
GameScreens.Open(GameIds.Screen.Shop)
  └ UXML을 만들어 그 층에 붙인다(팝업 · 막는 창은 뒤에 덮개) → binding-path 칸을 모은다
  └ 화면 코드 OnOpen(버튼 잇기 · 목록 만들기)
  └ 프레임 끝: binding-path 칸에 값 → Draw        ← 그 키의 데이터 · 언어가 바뀔 때마다 다시(연출이 끝난 뒤)
Esc(뒤로) → GameScreens.Back: 맨 위 창 · 팝업을 닫는다
선택 대기가 생김 → 기본 고르기 창이 저절로 → 답하면 닫힘
```

- `GameScreens.Open(id, 값)`은 화면을 열고 화면 코드를 돌려준다. **이미 열려 있으면 그대로** 돌려준다(같은 화면이 둘 열리지 않는다 — 다시 열려면 닫고 연다). 넘긴 값은 화면 코드의 `Argument`.
- DB에 없는 ID면 `InvalidOperationException`이다. `GameIds.Screen` 상수를 쓴다.
- **층**: 바탕(HUD) · 창(메뉴) · 팝업 · 알림 순으로 위다. 같은 층에서는 나중에 연 것이 위다.
- **아래 입력 막기**: 팝업은 늘 덮개(뒷배경)로 아래를 막는다. 창은 '아래 입력 막기'가 켜져 있으면 막는다. 바탕 · 알림은 막지 않는다. 화면의 빈 곳(배경이 없는 곳)은 클릭이 아래로 지나간다. 층별 쓰임과 버튼 포커스 규칙은 `Modules/UI-Design.md` 3-7.
- **뒤로(Esc)**: `GameScreens.Back()`이 맨 위의 창 · 팝업 하나를 닫는다. 그 화면의 '뒤로로 닫기'가 꺼져 있으면 아무것도 안 한다(고르기 창). 닫을 창 · 팝업이 없고 'Esc로 일시정지 메뉴'가 켜져 있으면 일시정지 메뉴를 연다. Esc 키(옛 입력 관리자를 쓸 때, 또는 Input System 패키지가 있고 새 입력만 쓸 때)와 UI의 취소 이벤트가 `Back`을 부른다(같은 프레임에 두 번 와도 한 번). 입력(키 바꾸기) 기능의 "뒤로" 동작에도 `GameScreens.Back()`을 잇는다.
- Esc를 다른 뜻(키 바꾸기의 취소)으로 쓰는 동안은 `using (GameScreens.HoldBack()) { … }`(또는 받은 것을 나중에 `Dispose`)로 뒤로를 막는다. 놓은 그 프레임까지 막혀 같은 Esc가 창을 닫거나 일시정지 메뉴를 열지 않는다(`GameInput.Rebind`가 이렇게 한다). 겹쳐 잡을 수 있다.
- **시간 멈춤**: '열린 동안 게임 시간 멈춤'이면 열 때 `GameTime.Pause("화면 ID")`, 닫을 때 `Resume`. 일시정지 메뉴가 이것이다.
- **열 씬**: 씬이 바뀌면(Single) 그 씬이 목록에 있는 화면을 열고 없는 화면을 닫는다. 목록이 빈 화면은 씬과 상관없다. 이름 끝의 `*`는 앞부분이 같은 씬 모두다(`Dungeon*` = `Dungeon1` · `Dungeon2` · `DungeonBoss` — `*`는 끝에만 쓴다). 테스트 씬은 씬 이름(`Test`)과 함께 복사해 온 게임 씬 이름(`TestScene.sourceScene` — `TestSceneSetup.Ensure(copyFrom: …)`이 넣는다)으로도 맞추므로 '열 씬'에는 게임 씬 이름(`Battle`)만 적는다.
- **게임이 켜지면 열기**: 처음 한 번 연다(닫으면 다시 열지 않는다).
- **움직임**: 열고 닫을 때 `ScreenMotion`이 붙는다(`Modules/UI-Design.md` 4절). 닫는 화면은 사라지는 움직임 뒤에 트리를 떼고, 그동안 누름은 막힌다. 화면 안의 패널을 보이고 숨길 때 `style.display`를 직접 바꾸지 않는다(`ScreenMotion.Show(요소, 참거짓)`).
- 닫는 순서: 화면 코드 `OnClose` → `Own`으로 맡긴 것 정리(목록 등) → 버튼 연결 끊기 → 트리 제거(사라지는 움직임 뒤). 화면 코드 인스턴스는 **게임이 켜질 때 한 번 만들어** 두고 열 때마다 다시 쓴다 → 필드는 `OnOpen`에서 새로 채운다.
- `OnOpen` 안에서 `Close()`하면 그 자리에서 닫히고(`OnClose` · 정리 · `Closed`) 다시 그리기를 걸지 않으며 `Opened`도 쏘지 않는다.
- `OnClose` 안에서 같은 화면을 다시 열어도 된다(확인 창을 Esc로 닫았더니 '아니오'가 다시 띄움). 정리는 닫힌 쪽의 것만 하고 새로 연 화면은 열린 채 남는다. 알림 순서는 `Closed`(닫힌 쪽) → `Opened`(새로 연 쪽).

## 4. 값 잇기 — binding-path

UXML 칸(Label · Button · ProgressBar · Toggle · Slider)의 `binding-path` 속성에 적는다. 코드가 없다(`ScreenBinding`이 읽는다).

| 연결 글 | 보이는 것 | 예 |
|---|---|---|
| `키:경로` | 플레이어 데이터 `키`의 `경로` 값. 목록이면 개수 | `<ui:Label binding-path="run:gold" />` → `99` |
| `키` | 값 전체 | `binding-path="turn"` |
| `키:경로@텍스트키` | 값을 텍스트 키의 틀(`{value}`)에 넣은 글 | `binding-path="run:gold@hud.gold"`, 텍스트 `hud.gold` = "골드 {value}" → `골드 99` |
| `@텍스트키` | 번역된 글(언어가 바뀌면 다시) | `<ui:Button binding-path="@hud.endTurn" />` → `턴 끝` |

- 틀이 없고 칸의 원래 글자(`text`)에 `{value}`가 있으면 원래 글자를 틀로 쓴다: `<ui:Label binding-path="run:battle.energy" text="에너지 {value} / 3" />`.
- 칸마다: 글자 칸(Label · Button)은 글. **ProgressBar**는 값(`value` — 최댓값 `high-value`는 UXML이나 코드에서) + 틀이 있으면 `title`. **Toggle**은 참거짓. **Slider · SliderInt**는 숫자 + 틀이 있으면 이름표(`label`). 토글 · 슬라이더는 보이기만 한다(바꿔도 알림을 보내지 않는다).
  - 틀이 있다 = 텍스트 키가 있거나 원래 글(ProgressBar의 `title`, 토글 · 슬라이더의 `label`)에 `{value}`가 있다.
  - 값은 데이터를 가리킬 때만 넣는다. 토글 · 슬라이더에 `@텍스트키`만 적으면 이름표만 번역하고 값은 건드리지 않는다(`<ui:Toggle binding-path="@hud.auto" />`).
- 경로는 필드 경로 문법이다(`hero.hp`, `battle.energy`, 목록 펼치기 `deck[].upgraded`는 첫 값 — `Modules/Triggers-Outcomes.md`). 없는 키 · 경로면 빈 글(0)이다.
- 키에 `:`이 든 플레이어 데이터(로그 · 도전과제 · 플레이어별 키 — `stat:kills`)는 정의된 가장 긴 앞부분을 키로 보고 나머지를 경로로 읽는다.
- 숫자는 소수 둘째 자리까지(`0.##`), 목록은 개수, 참거짓은 `True`/`False`(글로 보일 때는 텍스트 키 틀을 쓴다).
- **enum**은 틀 없이 보일 때 텍스트 표에 **`<enum 형식 이름>.<값>`** 키(`TimeOfDay.Morning` = "아침")가 있으면 그 글, 없으면 코드 이름(`Morning`)이다. AI는 enum 값마다 이 키를 원문 표에 더한다(`Modules/Text.md` 2절의 반영 스크립트). 틀 안(`@텍스트키` · `{value}`)에서는 코드 이름이 들어가므로 `{value, select, Morning {아침} other {밤}}`으로 바꾸거나 틀 없는 칸을 따로 둔다.
- **시간 서식(`03:25`)은 binding-path로 안 된다.** 숫자는 `0.##`이고 틀의 `{t, time}`은 `DateTime`만 받는다. 화면 코드 `Tick`에서 나눠 넣는다: `_time.text = Texts.Get("hud.time", ("m", (int)(t / 60)), ("s", (int)(t % 60)));`(텍스트 `hud.time` = `{m, number, 00}:{s, number, 00}`, `t` = 게임 시계에서 잰 초).
- **다시 그리는 때**: 그 화면의 binding-path에 쓴 키가 바뀔 때(화면 코드의 `Watch`가 있으면 그 키), 그리고 언어가 바뀔 때. 연출 대기열이 재생 중이면 끝난 뒤(`WaitForPresentation`이 거짓이면 바로). 멀티의 플레이어마다 데이터는 이름 그대로(`hand:cards`) 적는다 — 이 화면 플레이어의 몫(`hand:2`)을 읽고 그 몫이 바뀌면 다시 그린다.
- **다시 그리기는 키 단위다.** 그 키 안의 어느 값이 바뀌어도 그 키를 보는 화면 전체(binding-path · `Draw` · 키를 준 목록의 bind)가 다시 그려진다. 실시간 게임에서 틱마다 바뀌는 데이터(적 목록 · hp)를 HUD가 보는 키(`run`)에 함께 두면 HUD가 틱마다(초당 30번) 다시 그려진다 → 그런 것은 다른 키(`arena`)에 두고 HUD의 `Watch` · binding-path · 목록 키는 느린 키만 본다. 매 프레임 바뀌는 칸은 `Tick`에서 게임 시계를 읽는다.
- binding-path는 **화면을 열 때 UXML에 있던 칸만** 읽는다. 목록 칸(나중에 만드는 칸) 안의 binding-path는 쓰지 않는다 — 목록의 bind에서 채운다. 코드가 쓰는 Label에는 binding-path를 달지 않는다(`Modules/UI-Design.md` 3-3).
- 틀린 글(`:gold`, `run@`)은 없는 것으로 친다. 값을 넣다 예외가 나면 경고를 남기고 다음 칸으로 간다.
- 화면 밖(테스트 · 서버)에서도 같은 규칙으로 읽는다: `ScreenBinding.Parse("run:gold@hud.gold")` → `Key` · `Path` · `TextKey` · `HasData`, `Read(session)` · `Text(session, 틀)`.

## 5. 화면 코드 — `GameScreen`

```csharp
[BindTo(GameIds.Screen.Shop)]
public class ShopScreen : GameScreen
{
    protected override void OnOpen() { … }                 // 버튼 · 목록 잇기(열 때마다 — 새 트리)
    protected override void Draw() { … }                   // binding-path로 안 되는 칸(데이터 · 언어가 바뀔 때)
    protected override void Tick(float deltaTime) { … }    // 시간에 따라 바뀌는 칸(열려 있는 동안 매 프레임)
    protected override void OnClose() { … }                // 정리할 것이 있으면
}
```

- **`Draw`와 `Tick`**: `Draw`는 값이 바뀔 때(프레임 끝에 한 번), `Tick`은 열려 있는 동안 매 프레임 끝이다. 데이터는 그대로인데 시간에 따라 바뀌는 칸(쿨다운 원 · 남은 시간)은 `Tick`에서 그린다. `deltaTime`은 실제 시간(초, `Time.unscaledDeltaTime`)이라 일시정지 · 배속과 상관없다 — 게임 시간으로 남은 시간을 보이려면 `deltaTime`을 쌓지 말고 그때마다 게임 시계(`Game.Session.Clock.Time`)를 읽는다. 예외는 콘솔에 찍히고 다른 화면은 계속 돈다.
- **덮어쓰기**: `Watch` · `WaitForPresentation` · `OnOpen` · `Draw` · `Tick` · `OnClose`는 `protected internal virtual`이다. 프로젝트 화면 코드(다른 어셈블리 `MomoiProject.Client`)에서는 **`protected override`**로 덮는다. `public override` · `protected internal override`는 CS0507이다.
- 화면에 잇는 클래스는 `GameScreen`을 상속하고 매개변수 없는 생성자가 있어야 한다(아니면 게임이 켜질 때 경고하고 코드 없는 화면으로 연다). 다른 DB 항목(액티브 효과 · 결과)의 `[BindTo]`와 같은 어트리뷰트다.

| 멤버 | 뜻 |
|---|---|
| `Id` · `Root` · `Argument` · `Data` · `IsOpen` · `Game` | ID · 이 화면의 트리 · `Open(id, 값)`의 값 · DB 항목 · 열렸나 · `GBibleRuntime.Game` |
| `string[] Watch` | 다시 그릴 키. 기본 null = binding-path에 쓴 키들(그것도 없으면 아무 키나), 빈 배열 = 아무 키나. 정하면 binding-path 칸도 이 키가 바뀔 때만 다시 채운다. 예: `protected override string[] Watch => new[] { GameIds.PlayerData.Run.Id };` |
| `bool WaitForPresentation` | 연출이 끝난 뒤에 그리나(기본 참 — 끄려면 `protected override bool WaitForPresentation => false;`). 화면 하나 전체에 걸린다 — 연출 뒤에 바뀔 칸(체력)과 바로 바뀔 칸(에너지)은 다른 화면 항목으로 나눈다 |
| `OnOpen()` · `Draw()` · `Tick(float deltaTime)` · `OnClose()` · `Close()` | 위 · 이 화면 닫기 |
| `T Q<T>(name)` · `VisualElement Q(name)` | 이름으로 찾기. 없으면 예외(화면 ID · 이름 · 형식을 알려 준다) |
| `OnClick(name 또는 Button, Func<GameAction>)` | 버튼 → 행동(6절) |
| `OnClick(name 또는 Button, Action)` | 버튼 → 화면 일(`Close` · `() => GameScreens.Open(GameScreens.Settings)` — `Busy`여도 돈다) |
| `ElementList<T> List<T>(container, item, items, bind, keys…)` | 목록 칸(7절). 닫으면 저절로 정리 |
| `VisualTreeAsset Item(name)` | 목록 칸 UXML을 **파일 이름**(확장자 없이)으로 찾는다 — DB › 화면의 '목록 칸 UXML', 또는 화면 UXML의 `<ui:Template name="CardItem" src="../Items/CardItem.uxml" />`(`name` 속성이 아니라 `src`의 파일 이름). 없으면 예외 |
| `T Own<T>(T disposable)` | 닫을 때 `Dispose`할 것(이벤트 구독 · `GameView.Redraw` …) |

## 6. 입력 → 행동

`OnClick(버튼, () => 행동)`과 `GameScreens.Do(() => 행동)`는 같다:

1. 게임이 없거나 `GameView.Busy`(연출 중 · 선택 대기 중 · 대사가 열림)면 아무것도 하지 않는다.
2. `Game.Do(행동)`.
3. 플레이어용 실패(`GameFailure` — `Game.Fail` · `Game.Pay` 모자람 · `Game.Use` 조건, `Modules/Progress-Balance.md`)면 그 글을 **알림**으로 보인다('실패를 알림으로', 끄면 경고 로그).
4. 프로그래머 실수(`InvalidOperationException`)는 그대로 던진다(콘솔에 보인다).

- 행동을 만드는 함수는 누를 때마다 돈다(그 순간의 데이터로 대상을 찾는다). 대상(덱 카드 · 적)은 객체 그대로 넣어도 된다 — 행동이 실행 직전에 id로 지금 객체를 다시 찾는다(Undo · 불러오기 뒤에도 맞는 것이 나간다). 원본(물약 등)은 원본 ID다.
- 버튼이 아닌 입력(드래그해서 놓기 · 키 · 월드 누르기)은 그 자리에서 `GameScreens.Do(() => …)`.
- 선택을 기다리는 동안에도 보내야 하는 버튼(고르기 창 안의 다시 뽑기)은 `GameScreens.Do(() => 행동, whileChoosing: true)` — 연출 중에는 그래도 막는다.
- 버튼이 아닌 입력 창구가 `GameFailure`를 잡았으면 `GameScreens.ShowFailure(message)`로 같은 방식으로 보인다.
- `Busy`인지에 따라 버튼을 흐리게 하는 것은 `Tick`에서(`Modules/View-Scenes.md` 3-3).

**예상 값 · 낼 수 없는 이유** — 화면이 규칙을 따로 계산하지 않는다. `Game.CanDo(행동, out 이유)` · `Game.Preview(행동, g => 읽기)`가 행동을 실제로 해 보고 결과만 읽은 뒤 모두 되돌린다(기록 · Undo · `SubscribeAfterAction` 연출 · 도전과제가 남지 않고 난수도 돌아간다 — `Modules/Actions-Time.md`).

```csharp
public string Hint(DeckCard card)        // 핸드 칸 bind에서 카드마다 한 번 → 칸의 tooltip
{
    var game = GBibleRuntime.Game;
    var target = Rules.LivingEnemies(game).FirstOrDefault();
    var play = new PlayCard { card = card, target = target };
    if (!game.CanDo(play, out var reason)) return reason;                        // 실패 글은 지금 언어
    if (target == null) return "";
    var before = target.hp;
    var after = game.Preview(play, g => g.Find<Enemy>(target.id)?.hp ?? 0);     // 쓰러지면 전투에서 빠져 못 찾는다
    return before > after ? Texts.Get("hint.damage", ("amount", before - after)) : "";
}
```

- 행동 밖(화면 코드)에서만 부른다(행동 안이면 예외). `Draw` · bind 안은 된다(데이터 변경 알림을 보내지 않는다). 행동을 통째로 돌리므로 `Tick`에서 매 프레임 부르지 않는다.
- 규칙 코드가 게임 밖으로 나가는 일(분석 전송 등)을 하면 `Game.IsPreviewing`일 때 건너뛴다.

## 7. 목록 칸 — `ElementList`

```csharp
var hand = List<string>("hand", Item("CardItem"), () => Game.Data().Run.battle?.hand ?? new List<string>(), DrawCard, GameIds.PlayerData.Run.Id);
// OnCreate의 둘째 인자는 항목 — 글자 목록이면 그 글자(id), 객체 목록(List<DeckCard>)이면 그 객체
hand.OnCreate = (element, id) => element.Q<Button>("card").clicked += () => GameScreens.Do(() => new PlayCard { card = Rules.CardOf(Game, id) });
hand.OnRemove = (element, done) => { element.AddToClassList("card--gone"); element.schedule.Execute(done).StartingIn(250); };
```

- 항목 id(글자면 그대로, `id`가 있는 객체면 `id`)마다 목록 칸 UXML을 하나 만든다. 같은 id가 여럿이면 `id#2`처럼 따로. `id`가 없는 항목(`int` 목록 · `id` 없는 클래스)은 자리 번호(`"$0"`, `"$1"` …)로 잇는다(순서가 바뀌면 다른 항목으로 다시 그려진다). 데이터 순서대로 놓는다. 칸에는 `.momoi-item` 클래스가 붙는다.
- 값이 바뀌면 bind를 다시 돈다(키를 주면 그 키가 바뀔 때만).
- 항목이 사라지면 칸을 없앤다. `OnRemove`가 있으면 연출 대기열에서 그 연출 뒤에. 차례가 왔을 때 목록이 정리됐거나(화면을 닫음) 칸이 화면에서 떨어졌으면 연출 없이 바로 없앤다(떨어진 칸에서는 `schedule` · 전환이 돌지 않아 `done()`이 오지 않는다). 정리하면 사라지는 중인 칸도 치우고 도는 연출의 `done()`을 기다리지 않는다. `ClearPresentation`이면 차례를 기다리던 칸을 그 자리에서 치운다.
- 만든 칸은 `GameView.RegisterElement(id)`로 등록된다 → 연출이 `GameView.FindElement(id)`로 찾는다(화면에 붙어 있을 때만, 10-4). 자리 번호로 이은 칸은 등록하지 않는다(`Find("$0")`로). 직접 만든 요소도 `RegisterElement(id, 요소)` · `UnregisterElement(id)`.
- `OnCreate`(처음 bind 전, 칸과 항목)에서 칸 안의 버튼을 잇는다(bind에서 이으면 그릴 때마다 겹친다). 칸 안의 요소는 `element.Q<…>()`로 찾는다(화면의 `Q`가 아니다).
- `OnCreate` · bind가 예외를 내면 콘솔에 찍히고 그 칸 · 다른 칸은 계속 그린다.

| 멤버 | 뜻 |
|---|---|
| 생성자 `(container, item, items, bind, [waitForPresentation = true,] keys…)` | `item`이 null이면 빈 `VisualElement` |
| `OnCreate`(`Action<VisualElement, TItem>`) · `OnRemove`(`Action<VisualElement, Action>`) | 위 |
| `Find(id)` · `Find(item)` · `Elements` | 칸 찾기 |
| `Dispose()` | 칸을 모두 없애고 구독을 끊는다(`GameScreen.List`로 만들면 닫을 때 저절로) |

## 8. 기본 화면

| ID (`GameScreens.…`) | 층 · 뒤로 | 하는 일 | 여는 법 |
|---|---|---|---|
| `Choice`(`momoi.choice`) | 팝업 · 닫히지 않음 · '고르는 동안 게임 시간 멈춤'을 켜면 시간 멈춤 | 지금 기다리는 선택(`Game.Choice`)의 안내 글 · 후보 버튼(버튼 안 설명 글 `.momoi-option__desc`). 하나만 고르면 누르는 즉시 답하고, 여럿이면 고른 뒤 확인. 최소 0이면 건너뛰기. `GameScreens.Reroll`이 행동을 돌려주면 '다시 뽑기'. 틀린 답은 '실패를 알림으로'를 따른다 | **저절로**: 선택 대기가 생기면 열리고 없어지면 닫힌다('고르기 창 저절로'). 연 프레임에 바로 그린다 |
| `Confirmation`(`momoi.confirm`) | 팝업 · 아니오 | 글 + 예/아니오 | `GameScreens.Confirm(글, 예, 아니오)` |
| `Settings`(`momoi.settings`) | 창 · 닫기 | 나눈 화면(`ScreenUi.Split` — 분류 목록(비운 분류는 '일반')과 그 분류의 항목). 켜기/끄기 → 토글, 숫자 → 슬라이더(0~1이면 %), 선택지 → 드롭다운(언어 · 해상도는 자동 목록), 글 → 입력칸. 바꾸면 바로 `GameSettings.Set`. 슬라이더는 끄는 동안 적용만(`Set(id, 값, save: false)`) 하고 놓을 때 · 포커스를 잃을 때 · 창을 닫을 때 `settings.json`에 쓴다(`GameSettings.Flush()`). '기본값으로'(확인 후 `ResetAll`) | `GameScreens.Open(GameScreens.Settings)` |
| `Slots`(`momoi.slots`) | 창 · 닫기 | 나눈 화면 — 슬롯 목록(이름 + 요약 · 지금 슬롯 표시)과 고른 슬롯의 요약(`GBibleRuntime.SlotSummary`) · 플레이 시간 · 저장한 때(`yyyy-MM-dd HH:mm`). '이 슬롯으로' → `UseSlot` 후 `picked`. '지우기'(확인 후 — 지금 슬롯 · 빈 슬롯은 없음) | `GameScreens.Open(GameScreens.Slots, new SlotsRequest { count = 3, picked = … })` |
| `Pause`(`momoi.pause`) | 창 · 닫기 · 시간 멈춤 | 계속하기 · 설정 · 타이틀로(`GameScreens.QuitToTitle`이 있을 때) · 게임 종료 | `Open(GameScreens.Pause)` 또는 Esc('Esc로 일시정지 메뉴') |
| (알림) | 알림 | 한 줄 알림, 기본 2.5초, 최대 4줄. 입력을 막지 않는다 | `GameScreens.Toast(글)` |

- 모양은 테마 USS에서 바꾼다(`Modules/UI-Design.md` 5-5). 프로젝트 화면에서 같은 나눈 짜임이 필요하면 `ScreenUi.Split` · `NavItem`을 써도 된다.
- **고르기 창의 설명 글**: 후보마다 텍스트 `<후보 id>.desc`가 있으면 이름 아래에 보인다. 때마다 달라야 하면(무기 레벨마다) 후보의 `detail`(`ChoiceCandidate.detail` — `<id>.desc`보다 먼저)에 그 키를 넣는다. 둘 다 없으면 이름만. 이름은 선택 대기의 보일 글(비우면 `<id>.name`, `Modules/Statuses-Choices.md`).
- **고르는 동안 게임 시간 멈춤**(기본 끔): 켜면 고르기 창이 떠 있는 동안 `GameTime.Pause`. 실시간 레벨업 선택에서 켠다. `Time.timeScale`이라 시간 예약 · 초 지속 · 고정 틱과 함께 **연출도 멈춘다** → 턴제는 끈다. 화면 코드의 `Tick`(실제 시간)은 계속 돈다.
- **바꾸기**: 같은 ID로 DB › 화면 항목을 만들면 그 항목이 쓰인다. `[BindTo("momoi.settings")]` 클래스가 없으면 기본 코드가 그 UXML 위에 그린다(USS만 바꾸고 싶을 때). 통째로 바꾸려면 `[BindTo]`로 코드도 잇는다.
- **고르기 창을 바꿨을 때 '고르기 창 저절로'**: 같은 ID(`momoi.choice`)로 바꿨으면 **켜 둔다**(저절로 여는 것이 이 ID라 끄면 안 열린다). 다른 ID로 따로 만들어 직접 열 때만 끈다(켜 두면 둘 다 뜬다). 같은 ID의 항목에서는 그 항목의 칸이 쓰인다: 층은 `팝업`, '뒤로(Esc)로 닫기'는 끈다(켜 두면 Esc로 닫혀도 선택 대기가 남아 다음 프레임에 다시 열린다), 시간 멈춤은 그 항목의 '열린 동안 게임 시간 멈춤'이다.
- **글**: 텍스트 키가 있으면 그 번역, 없으면 한국어 기본 글. 출시 언어마다 표에 넣는다. 언어가 바뀌면 열린 기본 화면은 고정 글까지 다시 만든다. 설정 항목 이름은 `<설정 ID>.name`, 분류 이름은 분류 글자(텍스트 키면 번역).

| 텍스트 키 | 기본 글 |
|---|---|
| `momoi.ui.ok` · `momoi.ui.yes` · `momoi.ui.no` · `momoi.ui.close` · `momoi.ui.skip` | 확인 · 예 · 아니오 · 닫기 · 건너뛰기 |
| `momoi.ui.choose` · `momoi.ui.chooseCount` · `momoi.ui.chooseRange` · `momoi.ui.reroll` | 고르기 · {count}개를 고르세요 · {min}~{max}개를 고르세요 · 다시 뽑기 |
| `momoi.ui.settings` · `momoi.ui.resetAll` · `momoi.ui.resetAllAsk` · `momoi.ui.noSettings` · `momoi.ui.general` | 설정 · 기본값으로 · 모든 설정을 기본값으로 되돌릴까요? · 설정 항목이 없습니다(DB › 설정). · 일반 |
| `momoi.ui.slots` · `momoi.ui.slotName` · `momoi.ui.currentSlot` · `momoi.ui.emptySlotShort` | 세이브 슬롯 · 슬롯 {slot} · 지금 슬롯 · 빈 슬롯 |
| `momoi.ui.playTime` · `momoi.ui.savedAt` · `momoi.ui.slotState` · `momoi.ui.notSavedYet` · `momoi.ui.useSlot` · `momoi.ui.delete` · `momoi.ui.deleteSlotAsk` | 플레이 시간 · 저장한 때 · 상태 · 아직 저장하지 않았습니다 · 이 슬롯으로 · 지우기 · 슬롯 {slot}을(를) 지울까요? |
| `momoi.ui.pause` · `momoi.ui.resume` · `momoi.ui.toTitle` · `momoi.ui.quit` | 일시정지 · 계속하기 · 타이틀로 · 게임 종료 |

## 9. 루트 · USS 순서 · 글꼴

- 첫 화면을 열 때 `[MomoiProject] 화면` 오브젝트(DontDestroyOnLoad)에 UIDocument 하나를 만든다(정렬 100 — 프로젝트의 다른 UIDocument보다 위). Panel Settings는 DB › 화면 설정의 것. 없으면 경고하고 테마 없는 임시 설정으로 띄운다(기본 컨트롤 모양이 빠진다 → 2-1).
- 루트에 붙는 USS 순서: 라이브러리 기본(`Resources/MomoiProject/Screens.uss`) → 테마 USS(위에서부터). 뒤의 것이 이긴다. 기본값은 라이브러리 `Screens.uss`의 `:root`다.
- 화면마다 '더할 USS'는 루트가 아니라 **그 화면의 트리**에 붙어 그 화면 안에만 닿는다. 겹침 층(`GameScreens.Overlay`)에 띄운 요소에는 닿지 않으므로 그 요소의 클래스는 테마 USS에 둔다(`Modules/UI-Design.md` 3-2).
- 화면 크기: Panel Settings가 1920×1080 기준으로 늘이고 줄인다(가로세로 반반 맞춤). UXML은 1920×1080 기준 px.
- **글꼴**: '글꼴 에셋'(TextCore Font Asset — 굵기 표 Font Weights에 굵은 글꼴 에셋을 이으면 진짜 굵은 글)이 있으면 그것을, 없으면 '글꼴'(TTF · OTF — 굵은 글은 가짜 굵게)을 모든 화면에 쓴다.
  - 기본은 GBible 글꼴이다. 화면 준비가 두 칸이 다 비었으면 패키지의 Pretendard(SIL OFL 1.1 — `Fonts/Pretendard`)로 `Assets/MomoiProject/UI/Fonts/`에 글꼴 에셋 세 벌(Regular · SemiBold · Bold — 굵기 표 600 · 700 연결)을 만들어(`FontSetup.Defaults`) '글꼴 에셋'에 넣는다. 반영 스크립트 안에서 부르면 돌고 나서 바로 적용된다.
  - 프로젝트가 글꼴을 바꾸면 `FontSetup.Replace(regular, semiBold, bold, 설정)` — GBible 기본 에셋은 `Fonts/Default/`로 빼 두고(지우지 않는다) 새 세 벌이 화면 설정 · 다이얼로그 프리팹 칸을 덮는다. `FontSetup.Restore()`가 되돌리고, `FontSetup.Current()`가 지금 세 벌을 준다.
- 확인: 플레이 중 하이어라키의 `[MomoiProject] 화면` › UIDocument를 UI Toolkit Debugger(Window › UI Toolkit › Debugger)로 보면 층 · 화면 트리(`momoi-layer-…` › 화면 ID)가 보인다.

## 10. 상황별

### 10-1. 전투 HUD — UXML + DB + 화면 코드

`Assets/MomoiProject/UI/Screens/BattleHud.uxml`(클래스 · 배치는 `Modules/UI-Design.md`, 여기서는 이름과 연결만):

```xml
<ui:UXML xmlns:ui="UnityEngine.UIElements">
    <ui:Template name="CardItem" src="../Items/CardItem.uxml" />
    <ui:VisualElement class="cd-hud" picking-mode="Ignore">            <!-- 덮는 감싸개는 Ignore: 아래 월드를 누를 수 있게 -->
        <ui:Label binding-path="run:gold@hud.gold" />
        <ui:Label binding-path="run:battle.energy@hud.energy" />
        <ui:Label name="hp" />                                       <!-- 값 둘(체력/최대)은 Draw가 -->
        <ui:VisualElement name="hand" />
        <ui:Button name="undo" binding-path="@hud.undo" />
        <ui:Button name="end-turn" binding-path="@hud.endTurn" />
    </ui:VisualElement>
</ui:UXML>
```

목록 칸 `Assets/MomoiProject/UI/Items/CardItem.uxml`: `<ui:Button name="card">` 안에 `<ui:Label name="cost" />` · `<ui:Label name="title" />`. DB › 화면 `battleHud`: 층 `바탕(HUD)` · 뒤로로 닫기 끔 · 열 씬 `Battle`.

```csharp
// Assets/MomoiProject/Code/Client/Screens/BattleHud.cs
[BindTo(GameIds.Screen.BattleHud)]
public class BattleHud : GameScreen
{
    protected override void OnOpen()
    {
        OnClick("end-turn", () => new EndTurn());
        OnClick("undo", () => { if (!GameView.Busy) Game.Session.Undo(); });   // Undo는 화면 일 — 연출 중에는 막는다
        var hand = List<string>("hand", Item("CardItem"), () => Game.Data().Run.battle?.hand ?? new List<string>(), (element, id) =>
        {
            var deckCard = Rules.CardOf(Game, id);
            element.Q<Label>("cost").text = Rules.CardData(Game, deckCard.card).cost.ToString();
            element.Q<Label>("title").text = Texts.NameOf(deckCard.card);
        }, GameIds.PlayerData.Run.Id);
        hand.OnCreate = (element, id) => element.Q<Button>("card").clicked +=
            () => GameScreens.Do(() => new PlayCard { card = Rules.CardOf(Game, id) });
    }

    protected override void Draw()   // binding-path로 안 되는 칸만
    {
        var hero = Game.Data().Run.hero;
        Q<Label>("hp").text = Texts.Get("hud.hp", ("hp", hero.hp), ("max", hero.maxHp));
    }
}
```

### 10-2. 상점 — 목록 + 사기

```csharp
// 화면 코드의 OnOpen — 가격은 표시만(행동과 같은 밸런싱 값을 읽는다), 행동에는 무엇을 살지만 보낸다
var goods = List<ShopItem>("goods", Item("GoodsItem"), () => Game.Data().Run.shop, (element, item) =>
{
    element.Q<Label>("title").text = Texts.NameOf(item.card);
    element.Q<Label>("price").text = Price().ToString();
    element.EnableInClassList("goods--sold", item.sold);
}, GameIds.PlayerData.Run.Id);
goods.OnCreate = (element, item) => element.Q<Button>("buy").clicked +=
    () => GameScreens.Do(() => new BuyCard { source = item.card });

int Price() => (int)Game.Balance(GameIds.Balance.ShopCardPrice, Game.Data().Run.floor);
// 규칙: BuyCard.Run이 같은 밸런싱 값으로 가격을 읽고 Game.Pay(GameIds.PlayerData.Run.Id, "gold", price, what: "gold.name") → run.deck.Add(…)
```

- 물건마다 가격이 다르면 원본에 가격을 두고 행동이 읽는다. 상점이 열릴 때 정해지는 가격(무작위 할인)이면 상점을 여는 행동이 판 데이터(`run.shop[i].price`)에 적고 `BuyCard`가 판 데이터에서 그 물건을 찾아 읽는다.

### 10-3. 타이틀 — 이어 하기 · 새 게임 · 슬롯 · 설정 · 종료

```csharp
[BindTo(GameIds.Screen.Title)]
public class TitleScreen : GameScreen
{
    protected override void OnOpen()
    {
        OnClick("continue", () => GBibleRuntime.LoadRun(GBibleRuntime.Session));   // 행동이 아니라 Action 쪽(bool은 버린다)
        OnClick("new", NewGame);
        OnClick("slots", () => GameScreens.Open(GameScreens.Slots, new SlotsRequest { count = 3 }));
        OnClick("settings", () => GameScreens.Open(GameScreens.Settings));
        OnClick("quit", GameScreens.Quit);
    }

    protected override void Draw() => Q<Button>("continue").SetEnabled(GBibleRuntime.HasSavedRun);

    void NewGame()
    {
        GBibleRuntime.NewRun(Game.Session);      // 1) 행동 밖에서: 판 값을 처음 값으로, Undo 기록과 run.json을 지운다
        Game.Do(new StartRun());                 // 2) 그다음 새 판을 여는 행동
    }
}
```

- DB › 화면 `title`: 층 `창(메뉴)` · 뒤로로 닫기 끔 · 열 씬 `Title`.
- **'새 게임'은 `NewRun` 다음 `StartRun`이다.** `StartRun`만 보내면 `StartRun`이 다시 채우지 않는 지난 판의 값(세션 구역의 다른 플레이어 데이터 — 월드 상태 등) · Undo 기록 · `run.json`이 남아, 화면은 새 판인데 '이어 하기'는 예전 판이 된다. `NewRun`을 행동 안에서 부르면 예외라 화면 일로 둘을 차례로 부른다.
- `NewGame`은 `Action` 쪽이라 `Busy`를 보지 않고 실패 알림도 없다. `StartRun`이 플레이어용 실패를 던질 수 있으면 `GameScreens.Do(() => new StartRun())`로 부른다.
- 판을 둔 채 타이틀로 나가는 법은 `Modules/View-Scenes.md` 7-3.

### 10-4. 피해 숫자를 적 칸 위에 — `FindElement` · `Overlay`

```csharp
Own(Game.Session.Events.SubscribeAfterAction<DamageDealt>(e => GameView.Present(done =>
{
    var target = GameView.FindElement(e.targetId);              // ElementList가 적 id로 등록한 칸
    if (target == null) { done(); return; }
    var number = new Label(e.amount.ToString());
    number.AddToClassList("damage-number");                     // 클래스는 테마 USS에(겹침 층)
    var at = target.worldBound.center;                          // 패널 좌표 — 같은 패널의 Overlay에 그대로
    number.style.position = Position.Absolute;
    number.style.left = at.x;
    number.style.top = at.y;
    GameScreens.Overlay.Add(number);
    number.schedule.Execute(() => { number.RemoveFromHierarchy(); done(); }).StartingIn(600);
})));
```

## 11. GameScreens API

| 멤버 | 뜻 |
|---|---|
| `GameScreen Open(string id, object argument = null)` | 연다(열려 있으면 그대로). 화면 코드를 돌려준다 |
| `bool Close(string id)` · `Close(GameScreen)` · `CloseAll(ScreenLayer? layer = null)` | 닫는다(열려 있었으면 참) · 그 층(비우면 전부)을 나중에 연 것부터 |
| `bool IsOpen(id)` · `GameScreen Get(id)` · `T Get<T>()` · `All` | 열렸나 · 열린 화면 코드 · 열린 화면들 |
| `bool Back()` · `IDisposable HoldBack()` | 뒤로(막혀 있으면 거짓) · 뒤로를 잠시 막기(3절) |
| `bool Do(Func<GameAction> make, bool whileChoosing = false)` · `ShowFailure(string message)` | 6절 |
| `Func<PendingChoice, GameAction> Reroll` | 고르기 창의 '다시 뽑기'가 보낼 행동(null을 돌려주면 버튼을 숨김) |
| `Toast(string text, float seconds = 2.5f)` · `Confirm(message, yes, no = null, yesText = null, noText = null)` | 알림(텍스트 키면 번역) · 예/아니오 팝업 |
| `VisualElement Overlay` | 맨 위 겹침 층(입력을 막지 않음). 잠깐 띄우는 요소(피해 숫자 · 씬 전환 막)를 여기에 |
| `Action QuitToTitle` · `Quit()` | 일시정지 메뉴 '타이틀로'가 할 일 · 게임 끄기(에디터에서는 플레이 멈춤) |
| `event Opened` · `Closed`(`Action<GameScreen>`) | 열고 닫을 때 |
| `Choice` · `Confirmation` · `Settings` · `Slots` · `Pause` | 기본 화면 ID |

## 12. 주의할 점

- 경고 "Panel Settings가 없어 테마 없는 임시 설정으로…" · 슬라이더 · 토글 모양이 없음 · 한글이 □ → 화면 준비가 안 됐다. 반영 스크립트에서 `ScreenSetup.Ensure()`.
- 버튼을 눌러도 아무 일 없음 → `GameView.Busy`(연출 · 선택 대기 · 대사). 고르기 창이 떠 있는지 본다.
- 버튼이 두 번 돈다 → 생성자나 `Draw`에서 `clicked +=`했다. `OnOpen`(열 때마다 새 트리)이나 `OnCreate`(칸마다 한 번)에서 잇는다.
- 반영 스크립트로 화면 설정 칸을 켰는데 그대로 → '적용 전'이다. `DbStatus.txt`를 보고 Ctrl+S를 알린다.
- '새 게임' 뒤 '이어 하기'가 예전 판을 엶 → `StartRun`만 보냈다(10-3).
- 설정 슬라이더 값이 띄엄띄엄 → 설정의 '단위'가 0보다 크다. 의도한 것이다.
