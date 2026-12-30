# 화면 연결 · 연출 · 씬 흐름 · 월드 상태

규칙(행동)은 즉시 끝나고 화면은 그 결과를 시간을 두고 따라간다. 씬 오브젝트를 데이터대로 그리는 법(`GameView.Redraw` · `ViewList` · 데이터 연결), 연출(`GameView.Present` 대기열 · `GameView.Play`), 입력 막기(`Busy`), 씬 흐름(`GameScenes`), 월드 상태(`Game.SetWorld`)를 다룬다.
HUD · 메뉴 · 팝업(UI Toolkit 화면)은 `Modules/UI-Screens.md`, 그 디자인은 `Modules/UI-Design.md`다. 이 문서의 코드는 모두 프로젝트 Client 폴더(`Assets/MomoiProject/Code/Client`)에 둔다.

## 1. 핵심 규칙

- 연출은 `session.Events.SubscribeAfterAction<이벤트>`로 받아 **턴제는 `GameView.Present`, 실시간은 `GameView.Play`**로 튼다(3절). 바로 받는 쪽(`Events.Subscribe`)은 규칙용이다 — 실패한 행동 · 미리보기에서도 불린다.
- [필수] 씬과 월드 상태는 행동 안에서만 바꾼다: 씬은 판 데이터의 씬 필드로(화면 코드가 `SceneManager.LoadScene`으로 열지 않는다 — 5절), 월드 상태는 `Game.SetWorld`로(6절).
- [필수] 완료 콜백 연출은 끝나는 길마다 `done()`을 부른다. 안 부르면 대기열이 제한 시간(기본 30초)까지 멈춘다.
- 연출 안의 시간은 `GameView.DeltaTime` · `GameView.Wait(초)`로 잰다. `WaitForSeconds` · `Time.deltaTime`은 속도 · 건너뛰기를 따르지 않는다.
- 구독 · `GameView.Redraw` · `ViewList`는 정리한다(화면 코드는 `Own(…)`, MonoBehaviour는 `OnDisable`/`OnDestroy`에서 `Dispose`). 등록은 씬보다 오래 살아 사라진 오브젝트를 계속 부른다.
- HUD · 글 · 메뉴 · 떠오르는 숫자는 UI Toolkit, 씬에 놓이는 캐릭터 · 카드 · 상자는 월드 오브젝트(2D는 SpriteRenderer, 3D는 모델 프리팹 — 한 씬에 섞어도 된다)다(`Modules/UI-Hud.md` 2절). 다시 그리기 · 연출 대기열 · `Busy`는 두 쪽이 함께 쓴다. GBible의 기법 · 틀이 무엇(화면 UI · 2D · 3D)에 닿는지는 9절.

## 2. 흐름과 시간

```
입력(버튼 · 월드 누르기)
  └ GameScreens.Do(카드 내기)        Busy면 무시. 아니면 Game.Do — 끝나면 데이터는 이미 최종 모습
행동 성공
  └ SubscribeAfterAction 받는 쪽      쏜 순서대로
       └ GameView.Present(피해 숫자)  대기열에 쌓이고 곧 재생
프레임 끝(LateUpdate)
  연출이 남았다 → 연출을 기다리는 다시 그리기(ViewList · 데이터 연결 · 화면 · 월드 상태 연결 · 씬 흐름)를 미룬다
  … 대기열이 빈다 …
  └ 적 목록이 사라진 적을 찾는다 → OnRemove → "죽는 모습"이 대기열에 → 끝나면 오브젝트를 없앤다
```

- 행동은 연출을 기다리지 않는다. 연출 중에도 `Game.Do`는 실행된다 — 입력을 막는 것은 화면의 일이다(3-3).

받을 알림 고르기:

| 이럴 때 | 이것 |
|---|---|
| 데이터 · 언어가 바뀌면 다시 그린다 | UI는 화면의 `binding-path` · `Draw`, 씬 오브젝트는 `GameView.Redraw`(프레임 끝 한 번) |
| 무엇이 바뀌었는지(한 장 추가 · 하나 제거)에 따라 다르게 | `session.Data.DataChanged`(키 + `DataChange` 목록: Set · Insert · Remove · Reorder, 경로(`units[#12].hp`), 옛 값 · 새 값). 알림마다 오므로 모았다가 프레임 끝에 반영 |
| 바뀐 키만 | `session.Data.Changed`(`Action<string>`) |
| 다른 쪽(서버 · 클라이언트)에 보낸다 | `session.Data.Synced`(ChangeSet) — 화면용이 아니다 |
| 일어난 일(피해 · 처치)에 맞춰 연출 | `session.Events.SubscribeAfterAction<T>` |
| 행동이 끝났을 때 한 번 | `session.Actions.Executed`(`ActionRecord`, 안쪽 행동이면 `Nested`가 참) |
| 실패해 취소된 행동 | `session.Actions.TransactionAborted` |

값을 읽는 곳: 판 · 전투 값은 `Game.Data().Run`, 비용 · 그림 같은 고정 값은 원본 인스턴스(원본 ID로 읽기만), 보일 이름은 텍스트 `<ID>.name`(`Modules/Text.md`). 매 프레임 움직이는 위치 · 애니메이션은 Client 쪽 MonoBehaviour 필드다(플레이어 데이터에 넣지 않는다).

`SubscribeAfterAction`이 오는 때:
- 바깥 행동이 성공한 뒤 쏜 순서대로. 실패하면 버린다. 받는 순간은 늘 행동 밖이고 데이터는 최종 모습이다.
- 안쪽 행동(`Game.Use` · `Game.Do(new WinBattle())`)이 쏜 것도 바깥 행동이 끝날 때 함께 온다.
- 행동 밖에서 쏜 이벤트(행동 뒤의 도전과제 달성 등)는 바로 온다. 미리보기(`Game.Preview`)에서 쏜 것은 오지 않는다.
- 멀티 클라이언트에서는 규칙이 서버에서 돌아 `Subscribe`가 아예 오지 않는다. 연출은 이것으로만 받는다.
- `Dispose`하면 아직 넘기지 않은 것도 버린다. 이미 대기열에 넣은 것은 대기열이 튼다.

## 3. 연출 — 대기열(`Present`)과 대기열 밖(`Play`)

### 3-1. 둘의 구분

대기열은 턴제용이다. 실시간 게임에서 맞을 때마다 `Present`로 넣으면 숫자가 줄을 서서 늦게 뜨고, 그동안 `IsPresenting` · `Busy`가 참이라 **화면 입력이 계속 막힌다**. 실시간 연출은 `Play`로 튼다.

| | `GameView.Present`(대기열) | `GameView.Play`(대기열 밖) |
|---|---|---|
| 도는 순서 | 넣은 순서대로 하나씩. 앞이 끝나야 다음 | 부른 즉시, 여럿이 동시에 |
| `IsPresenting` · `Busy` | 남아 있는 동안(재생 중 포함) 참 → 입력을 막는다 | 상관없다(입력을 막지 않는다) |
| 다시 그리기(연출 기다리기) | 끝날 때까지 미룬다 | 미루지 않는다 |
| `Presented` · `SkipPresentation` · `ClearPresentation` | 따른다 | 상관없다(`ClearPresentation`도 멈추지 않는다) |
| 시간(`DeltaTime` · `Wait`) | 속도 · 건너뛰기 반영 | 같다(대기열을 건너뛰는 동안이면 함께 ×10) |
| 게임 시작 전(호스트 없음) | 넣어 두었다가 호스트가 생기면 튼다 | 틀지 않고 경고를 남긴다(`GBibleRuntime.Started` 뒤에 부른다) |
| 쓰는 곳 | 턴제의 피해 숫자 · 카드 이동 · 죽는 모습 | 실시간의 맞는 효과 · 피해 숫자, 방치형의 클릭 숫자 |

- 둘 다 `[MomoiProject]` 오브젝트가 돌려 씬이 바뀌어도 계속 돈다. 씬 오브젝트(카메라 · 대상)가 먼저 없어질 수 있는 연출은 돌면서 `null`인지 본다.
- `ViewList` · `ElementList`의 `OnRemove`는 대기열에 들어간다. 실시간 적 목록은 `OnRemove`를 비우고(그림은 그 프레임 끝에 바로 없어진다), 죽는 모습은 그림의 자리를 먼저 읽어 `Play`로 그 자리에 따로 튼다(7-4).
- 실시간에서 입력을 정말 막아야 하는 창(레벨업 고르기)은 선택 대기다(`Game.IsWaiting` → `Busy`, `Modules/Statuses-Choices.md`).

### 3-2. 연출 하나

| 넣는 것 | 끝나는 때 |
|---|---|
| 코루틴 `Present(IEnumerator)` · `Play(IEnumerator)` | 코루틴이 끝날 때. 안쪽 `yield return Inner()`도 기다린다. 부를 때마다 새 코루틴(`Show(e)`)을 넘긴다. `null`이면 무시 |
| 완료 콜백 `Present(done => …, timeout = 30f)` · `Play(…)` | `done()`을 부를 때. `timeout`(실제 시간 초) 안에 안 오면 경고 후 다음으로. 0이면 끝없이 기다린다 |
| 쉬기 `Present(초)` | 그 시간(속도 반영) |

- 연출 하나가 예외를 내면 콘솔에 찍히고 그 연출만 끝난다. 대기열은 계속 돈다. 안쪽 코루틴의 예외는 그 안쪽만 끝나고 바깥은 다음 줄부터 이어 간다.
- **진행이 멈춘 연출**: 한 걸음(`yield` 하나)이 실제 30초(일시정지 중은 세지 않음) 넘게 끝나지 않으면 경고 후 버린다. 흔한 원인은 `yield return x.StartCoroutine(…)`이다(x가 없어지거나 꺼지거나 예외로 멈추면 Unity가 기다리던 쪽을 깨우지 않는다) — 안쪽 연출은 `yield return Inner()`로 직접 넘긴다. `yield return null`로 매 프레임 나아가는 연출은 길어도 넘기지 않는다. 원래 긴 기다림(`WaitForSecondsRealtime(40)`)은 `yield return null`로 나누거나 완료 콜백 연출로 한다.

### 3-3. Busy · 속도 · 건너뛰기 · 버리기

- `GameView.Busy` = `IsPresenting`(대기열이 남음) 또는 `Game.IsWaiting`(선택 대기) 또는 `AddBusy`로 더한 검사. `OnClick` · `GameScreens.Do`는 `Busy`면 행동을 보내지 않는다. `Game.Do` 자체는 막지 않는다.
- `AddBusy(Func<bool>)`: 입력을 막을 때를 더한다(예: 컷신 `() => Cutscene.IsPlaying`). 플레이를 시작할 때마다 비워지므로 `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]` 함수에서 더한다. 같은 대리자는 한 번만 들어간다. 검사가 예외를 던지면 콘솔에 남기고 거짓으로 본다.
- `Busy`는 플레이어 데이터가 아니라 다시 그리기가 오지 않는다. 버튼을 흐리게 하려면 화면 코드의 `Tick`에서 `SetEnabled(!GameView.Busy)`(또는 `Presented`를 받는다).
- 대기열이 비면(마지막 연출이 끝난 순간) `Presented` 이벤트가 온다.
- 속도 `PresentationSpeed`: 기본 1(2 = 두 배), 매 플레이 시작 때 1로 돌아간다. `DeltaTime` = `Time.deltaTime` × 속도(건너뛰기 중이면 ×10). 애니메이터는 `animator.speed = GameView.PresentationSpeed`로 맞춘다. 설정의 전투 속도는 `Modules/Save-Settings.md`.
- `SkipPresentation()`: 남은 연출을 ×10으로(대기열이 비면 원래 속도). 화면 일이라 `OnClick("skip", GameView.SkipPresentation)`처럼 `Action` 쪽으로 잇는다.
- `ClearPresentation()`: 남은 연출을 버리고, 재생 중인 것은 다음 `yield`에서 멈춘다(씬을 직접 떠날 때). 멈춘 코루틴의 `finally`(`using`)는 돈다 → 만든 오브젝트는 `try { … } finally { Destroy(…); }`(UI 요소면 `RemoveFromHierarchy()`)로 치운다. `ViewList` · `ElementList`의 차례를 기다리던 사라짐은 그 자리에서 없앤다. `Presented`도 쏜다. 씬 흐름이 씬을 여는 중이면 그것은 끝까지 연다(5절). `Play`로 튼 것은 그대로 돈다.
- 게임 시간: `DeltaTime` · `Wait`는 게임 시간이라, 일시정지(`Time.timeScale` 0) · `GameTime.Pause`(다이얼로그 · 일시정지 메뉴)면 연출도 멈춘다. 멈추면 안 되는 것(메뉴 페이드)은 대기열 밖에서 `Time.unscaledDeltaTime`을 쓴다. 화면 코드의 `Tick`은 실제 시간이다.

### 3-4. 행동 하나 안의 여러 단계(매치-3 연쇄 · 연속 공격)

행동이 끝난 뒤의 판 데이터는 마지막 모습뿐이다. 중간 모습이 필요하면 단계 이벤트(지움 · 떨어짐 · 한 번의 공격)에 **그때의 사본**(칸마다 id · 색, 그때의 체력 등 그리는 데 필요한 값)을 싣는다. 화면은 받은 이벤트를 차례로 `Present`에 넣어 그 사본으로 그리고, 판 데이터를 읽는 다시 그리기는 연출이 끝난 뒤 마지막 모습을 그린다. 사본은 보낼 수 있는 필드(`[Serializable]` 클래스 · 목록 — `Modules/Multiplayer.md`)로 둔다.

### 3-5. API

| 멤버 | 뜻 |
|---|---|
| `Present(IEnumerator)` · `Present(Action<Action> step, float timeout = 30f)` · `Present(float seconds)` | 대기열에 넣기(3-2) |
| `Play(IEnumerator)` · `Play(Action<Action> step, float timeout = 30f)` | 대기열 밖에서 바로 |
| `bool IsPresenting` | 남은 연출이 있다(재생 중 포함). `Play`는 세지 않는다 |
| `bool Busy` · `void AddBusy(Func<bool>)` | 3-3 |
| `event Action Presented` | 대기열이 비었을 때 |
| `float PresentationSpeed` · `float DeltaTime` · `IEnumerator Wait(float)` | 속도 · 이번 프레임 연출 시간 · 연출 안의 기다리기(`yield return GameView.Wait(0.5f)`) |
| `void SkipPresentation()` · `void ClearPresentation()` | 3-3 |

## 4. 다시 그리기 · 씬 오브젝트

### 4-1. `GameView.Redraw`

```csharp
void OnEnable()  => _view = GameView.Redraw(Draw, GameIds.PlayerData.Run.Id);                                  // 연출을 기다린다
void OnEnable()  => _gold = GameView.Redraw(DrawGold, waitForPresentation: false, GameIds.PlayerData.Run.Id);  // 늘 지금 값
void OnDisable() => _view?.Dispose();
```

- 등록한 프레임 끝에 처음 한 번 그린다. 이것은 연출 중이어도 기다리지 않는다(새 화면 · 새 씬은 그 전 모습이 없다). 그 뒤로는 보는 키의 값이나 언어가 바뀐 프레임 끝(`LateUpdate`, 행동 밖)에 **한 번만**. 키를 비우면 어느 값이 바뀌어도. 행동이 실행 중이면 다음 프레임으로 미룬다.
- 알림은 한 행동에도 여러 번 온다(중간 Sync · 실패의 되돌림 · Undo). 표시만 해 두고 프레임 끝에 모아 한 번 그린다. 직접 `_dirty` 표시 · `Data.Changed` · `GameLanguage.Changed` · `LateUpdate`로 같은 일을 만들지 않는다.
- 기본은 연출을 기다린다(대기열이 빈 뒤의 프레임 끝까지 미룸). 골드 · 에너지처럼 늘 지금 값이어야 하는 것은 `waitForPresentation: false`.
- 키는 `GameIds.PlayerData.X.Id`(또는 ID 글자). 라이브러리 키(`ChoiceSystem.Key`, `WorldStateSystem.SessionKey` …)도 된다. 멀티의 플레이어마다 데이터는 이름 그대로(`bag`) 적어도 이 화면 플레이어 몫(`bag:2`)이 바뀌면 그린다.
- 세션이 바뀌면(슬롯 바꾸기 · 다시 시작) 새 세션에 다시 이어 모두 다시 그린다. 그리는 함수의 예외는 콘솔에 찍히고 다른 것은 계속 그린다.
- `RedrawAll()`: 플레이어 데이터 · 언어가 아닌 값(설정 값 등)이 바뀌어 다시 그려야 할 때. 그런 값은 바뀌어도 다시 그리기가 오지 않는다(에디터에서 플레이 중 밸런싱 값을 고치면 GBible이 부른다).
- **씬 흐름은 맨 뒤에 돈다**: 프레임 끝에 다른 다시 그리기를 모두 돈 뒤 연출이 남았는지 다시 보고 씬을 본다. 그래서 같은 프레임에 목록이 넣은 사라짐(마지막 적의 죽는 모습)이 끝난 뒤에 씬을 연다(먼저 열면 죽는 모습을 틀 오브젝트가 씬과 함께 없어진다).

### 4-2. `ViewList<TItem, TView>` — 데이터 목록 ↔ 프리팹 목록

```csharp
_enemies = new ViewList<Enemy, EnemyView>(enemyPrefab, enemyRoot,
    () => Game.Data().Run.battle?.enemies,                                              // null이면 빈 목록 → 모두 없앤다
    (view, enemy) => view.Show(enemy, Game.Data().Run.battle.enemies.IndexOf(enemy)),   // 매번. 놓일 자리는 bind가 정한다
    GameIds.PlayerData.Run.Id);
_enemies.OnCreate = (view, enemy) => view.GetComponent<DataTag>().id = enemy.id;       // 한 번: 누르기용 id · 이벤트 잇기
_enemies.OnRemove = (view, done) => view.PlayDeath(done);                               // 대기열에서. done() 뒤에 없앤다
void OnDestroy() => _enemies?.Dispose();
```

- 다시 그리기 위에서 돈다(보는 키 · 연출 기다리기 규칙이 같다). 그릴 때마다 목록을 훑어 항목마다:
  1. 열쇠: 글자 항목은 그 글자, `id`가 있는 객체는 `id`. `id`가 없는 항목(정수 목록 · `id` 없는 클래스)은 자리 번호(`"$0"`, `"$1"` …)다 — 순서가 바뀌면 다른 항목으로 다시 그려지고 등록되지 않는다(`Find` 불가). 같은 열쇠가 또 나오면 `"id#2"`, `"id#3"`.
  2. 없으면 프리팹을 부모 아래에 만들고, 첫 번째 것은 `GameView.Register(id)`로 등록하고 `OnCreate`를 부른다.
  3. 목록 순서대로 sibling 순서를 맞추고 `bind`. sibling 순서는 월드 위치를 바꾸지 않는다 — `transform.localPosition`은 `bind`가 정한다.
- 목록에 없는 열쇠의 오브젝트는 등록을 지운 뒤 없앤다. `OnRemove`가 있으면 대기열에 넣어 `OnRemove(view, done)` → `done()` 뒤에 없앤다. 차례가 왔을 때 목록이 이미 정리됐거나(`Dispose`) 오브젝트가 없어졌으면 연출 없이 바로 없앤다.
- 죽는 모습이 도는 동안 그 적은 등록이 지워져 `GameView.Find(id)`가 `null`이다. 그 그림을 눌러도 `Game.Find<Enemy>`가 `null`이라 아무것도 보내지 않는다.
- `bind`는 그릴 때마다 불린다 → 이벤트 잇기(`+=`)는 반드시 `OnCreate`에서. 오브젝트에는 객체가 아니라 id만 둔다(누를 때 `Game.Find`로 지금 객체를 찾아 행동 필드에 넣는다).
- `OnCreate` · `bind`의 예외는 콘솔에 찍히고 나머지는 계속 그린다. `Dispose()`는 다시 그리기를 끊고 만든 오브젝트를 모두 없앤다(`OnRemove` 없이, 도는 `OnRemove`의 `done()`도 기다리지 않는다).
- `TView`는 프리팹의 컴포넌트 형식(`where TView : Component`)이다. 프리팹이 `null`이면 `ArgumentNullException`. 항목마다 오브젝트를 따로 두려면 항목 클래스에 `public string id;`.
- 핸드(덱 카드 id 글자 목록)는 `ViewList<string, CardView>` — 글자 자체가 열쇠다. 같은 열쇠의 둘째는 `Find`에 등록되지 않는다(`Views["burningBlood#2"]`로 찾는다).

| 멤버 | 뜻 |
|---|---|
| `ViewList(TView prefab, Transform parent, Func<IEnumerable<TItem>> items, Action<TView, TItem> bind, params string[] keys)` | 만든다(연출을 기다린다) |
| `ViewList(…, bool waitForPresentation, params string[] keys)` | 기다릴지 정한다 |
| `Action<TView, TItem> OnCreate` · `Action<TView, Action> OnRemove` | 새로 만든 직후(처음 `bind` 전) · 사라질 때 연출(비우면 바로 없앤다) |
| `Views` · `ViewOf(string id)` · `ViewOf(TItem item)` | 지금 오브젝트들 · 그 항목의 오브젝트(자리 번호 항목은 `ViewOf("$0")`, 없으면 `null`) |
| `Dispose()` | 위 |

### 4-3. 화면 오브젝트 찾기 — `GameView.Register` · `Find`

- `Register(string id, GameObject view)`(같은 id면 바꾼다, 빈 id · `null`은 무시) · `Unregister(id, view = null)`(view를 주면 그 오브젝트로 등록됐을 때만) · `Find(id)` · `Find<T>(id) where T : Component`. 오브젝트가 없어졌으면 `Find`가 `null`을 돌려주고 등록을 지운다.
- 연출이 "그 적의 그림"을 찾을 때 쓴다(`GameView.Find(e.targetId)`). `ViewList`가 만든 것은 저절로 등록된다. 주인공처럼 하나뿐인 것은 `Awake`에서 직접 등록한다(`GameView.Register("hero", gameObject)`).
- UI Toolkit 칸은 `GameView.RegisterElement` · `UnregisterElement` · `FindElement`다(`ElementList`가 등록 — `Modules/UI-Screens.md` 7절).

### 4-4. 컴포넌트 '데이터 연결'(`DataBinding`) — 코드 없이 필드 하나

씬에 놓인 오브젝트가 값 하나를 따를 때 붙인다. 붙이는 것도 AI가 한다: 프리팹 · 씬을 만드는 에디터 코드에서 `AddComponent<DataBinding>()` → 칸 채우기 → 받을 쪽은 `UnityEventTools.AddPersistentListener(binding.onBool, target.SetActive)`(씬에 놓는 법 `Modules/Testing-Assets.md` 7-4). HUD의 글 · 게이지는 이것이 아니라 화면의 `binding-path`다.

| 칸 | 값 |
|---|---|
| `key` · `path` | 플레이어 데이터 ID · 필드 경로(비우면 값 전체). 예: `run` · `battle.energy` |
| `format` | 글자 틀(기본 `"{value}"`). 텍스트 키를 적으면 그 키의 번역된 틀. 값 이름은 `value` 하나 |
| `waitForPresentation` | 연출이 끝난 뒤 바꾼다(기본 켬) |
| `onText`(`string`) · `onNumber`(`float`) · `onBool`(`bool`) | UnityEvent. 값을 그대로 넘기는 연결은 `AddPersistentListener`다(`AddBoolPersistentListener`처럼 형식이 붙은 것은 적어 둔 값만 넘긴다) |

- `onNumber`: 참거짓은 1/0, 숫자 글자는 그 숫자, 못 바꾸면 0. `onBool`: 참거짓이면 그대로, 아니면 숫자가 0이 아니거나 글자가 비지 않으면 참.
- 값이 목록이면 `{value}`는 개수다. 경로 중간이 비면(전투 밖의 `battle.energy`) 값이 없다. 켜고 끄기는 `OnEnable`에서 정해진다. 코드로 붙이면 `OnEnable` 전에 칸을 채운다.

## 5. 씬 흐름 — `GameScenes`

판 데이터의 씬 필드를 화면이 따라 연다. 씬을 바꾸는 것은 장면이 통째로 바뀔 때(타이틀 → 전투)뿐이다. 같은 장면 위의 메뉴 · 창은 씬이 아니라 화면의 층으로 바꾼다(`Modules/UI-Screens.md` 3-1).

켜기: Bootstrap 칸의 **씬 흐름**(`Modules/Setup.md` 5절). 칸은 `플레이어 데이터`(씬 이름이 든 키 — `(쓰지 않음)`이면 끔) · `필드(씬 이름이 든 글자)`(`scene` · `map.scene`, 비우면 값 전체) · `빈 값일 때 씬`(새 판 · 판 끝으로 비었을 때 열 씬, 보통 타이틀, 비우면 열지 않음). AI가 반영 스크립트의 `EditorSetSceneFlow(키, 필드, 빈 값일 때 씬)`로 넣는다. 코드로는 `GameScenes.Follow(GameIds.PlayerData.Run.Id, "scene", emptyScene: "Title")`. Bootstrap에 정해 두면 런타임이 `Started` 직전에 `Follow`를 부른다.

- 행동이 그 필드를 바꾸면(`run.scene = "Battle"`) 키가 바뀐 프레임 끝에 마지막 값 하나를 읽어(씬 이름 `Battle` 또는 경로 `Assets/…/Battle.unity`) 지금 씬과 다르면 연다. 이어 하기는 그 판의 씬을, 새 판 · 판 끝(빈 값)은 '빈 값일 때 씬'을 열고, Undo로 값이 돌아가면 씬도 돌아간다. 화면이 씬을 직접 열면 씬 흐름이 다음에 판 값의 씬으로 되돌린다.
- Build Settings 목록에 없는 씬이면 열지 않고 기록에 경고를 남긴다.
- **연출이 끝난 뒤에 연다**(처음 열기도 기다린다). 여는 동안은 대기열의 한 칸이라 `Busy`다(입력이 막힌다). `ClearPresentation()`도 여는 중인 씬은 멈추지 않는다. 다 열면 `GameScenes.Loaded(씬 이름)` — 열지 못하면 쏘지 않고 경고를 남긴다.
- 전환 연출 `GameScenes.Transition = load => Fade(load)`: 씬 열기를 그 코루틴으로 감싼다(안에서 `yield return load`). `load`를 돌리지 않고 끝나면(연출 안 예외 · `yield return load` 빠뜨림) 경고 후 전환 없이 연다.
- `Transition` · `Loaded`는 매 플레이 시작 때 비워진다 → `Bootstrap.Started`에서 플레이마다 넣는다.
- 테스트 씬(`TestScene`, `Modules/Testing-Assets.md`)을 플레이하는 동안은 `GameScenes.Hold`가 참이라 씬을 바꾸지 않는다 — 씬 전환은 게임 씬에서 확인한다. 슬롯을 바꾸면 런타임이 다시 따라간다.
- 전투가 끝난 뒤 Undo로 전투 씬에 돌아가지 않게 하려면 Bootstrap 칸의 'Undo 끊는 이벤트'를 `전투 승리`로 둔다(`Modules/Setup.md`).

| 멤버 | 뜻 |
|---|---|
| `Follow(string key, string path, string emptyScene = null)` · `Stop()` | 따라가기 시작(앞의 것은 그만둔다) · 그만 |
| `Func<IEnumerator, IEnumerator> Transition` | 전환 연출. 비우면 바로 연다 |
| `event Action<string> Loaded` | 씬을 연 뒤(전환까지 끝난 뒤) |
| `string Current` · `bool Hold` | 지금 씬 이름 · 참이면 씬을 바꾸지 않는다 |

## 6. 월드 상태 — 씬에 놓인 것의 상태

열린 상자 · 쓰러뜨린 보스 · 켜 둔 스위치를 이름 → 글자 값으로 기억한다. 플레이어 데이터라 Undo · 판 저장 · 멀티플레이가 그대로다.

- `Game.SetWorld(이름, 값)`: 판 값(`$world`, 세션 구역 — 새 판이면 사라진다). `permanent: true`면 프로필 값(`$world.meta`, 메타 구역 — 남는다). 처음 바꿀 때 키가 저절로 정의된다.
- `Game.World(이름)`: **판 값이 프로필 값보다 앞선다.** 둘 다 없으면 `null`. `Game.WorldFlag(이름)`: 값이 있고 `"false"` · `"0"`이 아니면 참.
- `SetWorld(이름, true)`는 `"true"`를 넣는다. `SetWorld(이름, false)`(또는 값 `null`)는 그 구역의 값을 지운다 — 단 판 값을 끌 때 같은 이름의 프로필 값이 있으면 지우는 대신 `"false"`를 둔다(이번 판에서는 꺼지고, 새 판이면 프로필 값이 다시 보인다). `ClearWorld(이름)`은 두 구역 모두 지운다.
- 이름이 비면 `ArgumentException`. 이름은 **"씬 이름.오브젝트 이름"**(`Map.chest3`)으로 짓는다 — 씬마다 같은 오브젝트 이름이 있어도 겹치지 않는다.
- `session.World`(`WorldStateSystem`): `Get` · `Set` · `Clear`(= `Game.World` · `SetWorld` · `ClearWorld`), `static IsTrue(value)`(`WorldFlag`의 판정), `SessionKey` `"$world"` · `MetaKey` `"$world.meta"`(다시 그리기 키). 통합 모니터 › 지금의 모든 값의 "월드 상태" · "영구 월드 상태" › `values`에서 본다.

컴포넌트 **'월드 상태 연결'**(`WorldStateBinding`, 붙이는 법은 4-4):

| 칸 | 값 |
|---|---|
| `id` | 월드 상태 이름 |
| `value` | 이 값일 때 '맞음'. 비우면 `WorldFlag`가 참일 때 맞음 |
| `showWhenMatched` · `hideWhenMatched`(`GameObject[]`) | 맞을 때 켤 것 · 끌 것(아니면 반대) |
| `onMatched`(`bool`) · `onValue`(`string`, 없으면 빈 글자) | 켜고 끈 뒤 부르는 이벤트 |

- 붙은 오브젝트 자신은 켜고 끄지 않는다(끄면 다시 켤 수 없다) → 부모에 붙이고 자식을 대상으로 둔다.
- 다시 그리기 위에서 돌아 연출을 기다리고, 씬을 다시 열거나 판을 불러와도 그 상태로 보인다.

## 7. 상황별

예제는 카드 던전 기준이다. 아래 Client 파일을 한 번 두고 여러 예제가 함께 쓴다(MonoBehaviour는 파일 하나에 하나, 파일 이름 = 클래스 이름).

```csharp
// Client/DataTag.cs — 프리팹에 붙이고 ViewList.OnCreate가 채운다 → 누른 것에서 Game.Find<T>(id)
public class DataTag : MonoBehaviour { public string id; }

// Client/WorldPointer.cs — 월드 누르기: 화면(UI Toolkit) 칸 위면 월드로 보내지 않는다
public static class WorldPointer
{
    public static Vector2 Position => Pointer.current != null ? Pointer.current.position.ReadValue() : Vector2.zero;   // 왼쪽 아래가 원점
    public static bool Pressed => Pointer.current != null && Pointer.current.press.wasPressedThisFrame;

    public static bool OverScreen(Vector2 screen)
    {
        var root = GameScreens.Overlay?.parent;   // 화면 층들을 담은 뿌리
        if (root?.panel == null) return false;
        var picked = root.panel.Pick(RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screen.x, Screen.height - screen.y)));
        return picked != null && picked != root && root.Contains(picked);
    }

    // 그 자리에서 맞은 충돌체의 부모 쪽으로 T. 2D(Collider2D)와 3D(Collider)를 함께 보고 카메라에 가까운 것 — 정사영 · 원근 카메라 모두.
    public static T Pick<T>(Vector2 screen) where T : Component
    {
        var camera = Camera.main;
        if (camera == null || OverScreen(screen)) return null;
        var ray = camera.ScreenPointToRay(screen);
        var flat = Physics2D.GetRayIntersection(ray);
        Component hit = flat.collider;
        if (Physics.Raycast(ray, out var solid) && (hit == null || solid.distance < flat.distance)) hit = solid.collider;
        return hit != null ? hit.GetComponentInParent<T>() : null;
    }
}

// Client/WorldPopup.cs — 월드 자리 위로 떠오르는 숫자: 겹침 층의 Label을 매 프레임 월드 → 패널 좌표로 옮긴다
public static class WorldPopup
{
    public static IEnumerator Rise(string text, Vector3 at, float seconds = 0.5f, float height = 1f)
    {
        var overlay = GameScreens.Overlay;
        if (overlay == null) yield break;
        var label = new Label(text) { pickingMode = PickingMode.Ignore };
        label.AddToClassList("cd-pop");
        overlay.Add(label);
        try
        {
            for (float t = 0; t < seconds; t += GameView.DeltaTime)
            {
                var camera = Camera.main;
                if (camera == null) yield break;                       // 씬이 바뀌었다
                var p = RuntimePanelUtils.CameraTransformWorldToPanel(overlay.panel, at + Vector3.up * (height * t / seconds), camera);
                label.style.left = p.x;
                label.style.top = p.y;
                yield return null;
            }
        }
        finally { label.RemoveFromHierarchy(); }                       // 멈춰도(ClearPresentation · 예외) 치운다
    }
}
```

- `Pointer`는 Input System 패키지다(Active Input Handling이 새 Input System만이면 `UnityEngine.Input`은 예외를 낸다). Client asmdef의 `references`에 `"Unity.InputSystem"`을 더한다.
- `cd-pop` · `cd-curtain` 같은 겹침 층(`GameScreens.Overlay`) 요소의 클래스는 테마 USS에 둔다(`Modules/UI-Code.md` 2절).

### 7-1. 피해 숫자(턴제) — `SubscribeAfterAction` → `Present`

```csharp
public class DamagePopups : MonoBehaviour
{
    [SerializeField] AudioClip hitSound;
    IDisposable _onHit;

    void OnEnable() => _onHit = GBibleRuntime.Session.Events.SubscribeAfterAction<DamageDealt>(e => GameView.Present(Show(e)));
    void OnDisable() => _onHit?.Dispose();

    IEnumerator Show(DamageDealt e)
    {
        var target = GameView.Find(e.targetId);
        if (target == null) yield break;                                                   // 화면에 없는 대상
        GameAudio.PlaySfx(hitSound, pitch: UnityEngine.Random.Range(0.95f, 1.05f));       // 소리도 대기열 안 — 숫자와 같은 차례
        yield return WorldPopup.Rise(Texts.Get("popup.damage", e), target.transform.position);   // [GameEvent] 객체를 값 묶음으로
    }
}
```

- 사이를 띄우려면 `GameView.Present(0.1f)`를 함께 넣는다.
- 죽는 모습(`OnRemove`의 `PlayDeath(done)`): 애니메이션 트리거 → `yield return GameView.Wait(0.6f)` → `done()`.

### 7-2. 월드 누르기와 입력 막기

```csharp
// Client/BattleInput.cs — 적을 누르면 대상으로 고르고, 카드를 누르면 고른 적(없으면 첫 적)에게 낸다
public class BattleInput : MonoBehaviour
{
    string _targetId;        // 화면에만 있는 고르기 상태(규칙 데이터가 아니다)

    void Update()
    {
        if (!WorldPointer.Pressed) return;
        var tag = WorldPointer.Pick<DataTag>(WorldPointer.Position);     // HUD 칸 위면 null
        if (tag == null) return;
        var game = GBibleRuntime.Game;
        if (game.Find<Enemy>(tag.id) != null) { _targetId = tag.id; return; }
        var card = game.Find<DeckCard>(tag.id);
        if (card == null) return;                                         // 사라지는 중인 그림(데이터에서 이미 빠졌다)
        var target = game.Find<Enemy>(_targetId) ?? Rules.LivingEnemies(game).FirstOrDefault();
        GameScreens.Do(() => new PlayCard { card = card, target = target });   // Busy면 무시, 플레이어용 실패는 알림
    }
}
```

- 입력은 버튼이든 월드든 `OnClick` · `GameScreens.Do`로 보낸다. `Game.Do`를 직접 부르면 `Busy` 검사와 실패 알림이 빠진다.
- Undo 버튼은 행동이 아닌 화면 일이라 `Busy`여도 돈다 → `if (!GameView.Busy)`로 막거나 `GameView.ClearPresentation()` 뒤에 Undo한다(되돌린 데이터와 남은 연출이 섞이지 않게).
- 연출 넘기기: 화면 UXML 맨 끝에 화면 전체를 덮는 빈 칸(`name="skip"`)을 두고 `OnOpen`에서 `PointerDownEvent` → `GameView.SkipPresentation()`, `Tick`에서 `_skip.pickingMode = GameView.IsPresenting ? PickingMode.Position : PickingMode.Ignore`(연출 중에만 누름을 받는다).
- 판을 여는 일(이어 하기 · 새 판)은 입력 코드가 아니라 Bootstrap 칸 '시작할 때 이어 하기' 또는 타이틀 화면이 한다(`Modules/UI-Screens.md` 10-3).

### 7-3. 씬 흐름 — 맵 · 전투 · 타이틀

준비: Build Settings에 `Title` · `Map` · `Battle` → `RunState`에 `public string scene = "";` → Bootstrap 씬 흐름: `run` · `scene` · `Title`. 규칙은 `StartBattle` 끝에 `run.scene = "Battle"`, `WinBattle` 끝에 `"Map"`, `EndRun` 끝에 `""`.

페이드(막은 겹침 층에 깐다 — 씬이 바뀌어도 남는다):

```csharp
// Client/SceneFade.cs — Bootstrap.Started에서: GameScenes.Transition = SceneFade.Fade;
public static class SceneFade
{
    public static IEnumerator Fade(IEnumerator load)
    {
        var curtain = new VisualElement { pickingMode = PickingMode.Ignore };   // 행동 입력은 여는 동안의 Busy가 막는다
        curtain.AddToClassList("cd-curtain");                                   // 화면 전체 · 검정(테마 USS)
        GameScreens.Overlay?.Add(curtain);
        try
        {
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime * 4) { curtain.style.opacity = t; yield return null; }   // 일시정지와 상관없이
            curtain.style.opacity = 1;
            yield return load;                                                  // 씬 열기
            for (float t = 1; t > 0; t -= Time.unscaledDeltaTime * 4) { curtain.style.opacity = t; yield return null; }
        }
        finally { curtain.RemoveFromHierarchy(); }                              // 예외로 멈춰도 검은 막이 남지 않게
    }
}
```

씬마다 배경음은 `GameScenes.Loaded += scene => GameAudio.PlayBgm(…)`(이것도 `Bootstrap.Started`에서).

**타이틀로(판을 둔 채 나감)**: 화면 코드가 `Title`을 직접 열지 않는다. 행동 쌍으로 씬 필드를 비우고 이어 할 씬은 다른 필드(`RunState`의 `resumeScene`)에 둔다 — `SuspendRun`은 `run.resumeScene = run.scene; run.scene = "";`(판은 그대로라 판 끝 이벤트를 쏘지 않는다), `ResumeRun`은 `resumeScene`이 비었으면 실패하고, 아니면 `run.scene = run.resumeScene; run.resumeScene = "";`.

```csharp
// 타이틀 화면의 '이어 하기'
OnClick("continue", () =>
{
    if (string.IsNullOrEmpty(Game.Data().Run.resumeScene)) GBibleRuntime.LoadRun(Game.Session);    // 이번 실행에서 나간 판이 없으면 파일에서
    if (!string.IsNullOrEmpty(Game.Data().Run.resumeScene)) GameScreens.Do(() => new ResumeRun());   // 나간 판이면 그 씬으로
});
```

- 나간 판은 살아 있는 판이라 판 저장 설정대로 저장된다. 끄고 다시 켜 `LoadRun`하면 씬 필드가 빈 채라 타이틀에 머물고 `ResumeRun`이 그 씬을 연다(싸우던 중 꺼서 씬 필드가 찬 저장이면 `LoadRun`만으로 열린다). '이어 하기' 버튼은 `resumeScene`이 있거나 `GBibleRuntime.HasSavedRun`일 때 켠다(판 저장이 '끌 때'면 나간 판이 아직 파일에 없을 수 있다).
- '새 게임'은 그대로 `NewRun` → `StartRun`(나간 판은 지워진다).

### 7-4. 실시간 — 대기열 밖 연출(`Play`)

입력은 한 번도 막히지 않는다. 이벤트 `FoeHit { foeId, amount }` · `FoeKilled { foeId }`는 판정 보고 행동이 쏜다(`Modules/Actions-Time.md`).

```csharp
// 적 목록: 기다리지 않는 다시 그리기 + OnRemove 없음 → 쓰러진 적은 그 프레임 끝에 바로 없어진다(대기열 · Busy 없음)
_foes = new ViewList<ArenaFoe, FoeView>(foePrefab, foeRoot,
    () => GBibleRuntime.Session.Data.Get<ArenaState>("arena").foes,
    (view, foe) => view.Show(foe),
    waitForPresentation: false, "arena");

// 받는 쪽: 행동 직후라 그림은 아직 있다(없애는 것은 프레임 끝) → 자리를 먼저 읽어 둔다
_onHit = events.SubscribeAfterAction<FoeHit>(e =>
{
    var view = GameView.Find(e.foeId);
    if (view != null) GameView.Play(WorldPopup.Rise(e.amount.ToString(), view.transform.position, 0.4f));   // 겹침 층 — 적이 없어져도 남는다
});
_onKill = events.SubscribeAfterAction<FoeKilled>(e =>
{
    var view = GameView.Find(e.foeId);
    if (view != null) GameView.Play(Smoke(view.transform.position));   // Smoke: Instantiate → yield return GameView.Wait(0.8f) → null이 아니면 Destroy
});
```

- 숫자를 적에 매달면(적의 자식 · 매 프레임 따라가기) 적이 쓰러진 프레임 끝에 함께 없어지거나 따라갈 곳을 잃는다. 겹침 층에 따로 만들고 자리만 읽는다.
- 틱마다 바뀌는 데이터(`arena`)는 HUD가 보는 키와 나눈다(`Modules/UI-Screens.md` 4절).

### 7-5. 월드 상태 — 상자 · 보스 · 레버

```csharp
[Serializable, BlockInfo("상자 열기")]
public class OpenChest : GameAction
{
    public string chest;                     // 월드 상태 이름("Map.chest3")

    protected override void Run()
    {
        if (Game.World(chest) == "opened") throw Game.Fail("fail.chestOpened", "이미 연 상자입니다.");
        Game.SetWorld(chest, "opened");
        var drop = Game.Roll(GameIds.WeightTable.ChestDrop);
        if (drop != null) Game.Data().Run.relics.Add(drop);
    }
}
// 레버 당기기: Game.SetWorld(lever, !Game.WorldFlag(lever));
// 보스(WinBattle 안 — 이번 판에 다시 안 나옴): Game.SetWorld("Map.boss", true);
// 마을 문(다음 판에도 열림): Game.SetWorld("Village.gate", "open", permanent: true);
```

- 연결 예: 상자(부모)의 '월드 상태 연결'에 `id` `Map.chest3` · `value` `opened` · `showWhenMatched` 열린 뚜껑 · `hideWhenMatched` 닫힌 뚜껑. 보스 · 레버처럼 참거짓이면 `value`를 비운다.
- 누르기: 상자(Collider2D가 있는 부모)에 `Chest` 컴포넌트(`public string Id => $"{gameObject.scene.name}.{gameObject.name}";`)를 두고, 맵 씬의 월드 누르기 한 곳이 `WorldPointer.Pick<Chest>` → `GameScreens.Do(() => new OpenChest { chest = chest.Id })`.

### 7-6. 씬에 놓은 것을 규칙 데이터로(레벨 읽기)

개발자가 씬에 놓는 스폰 지점 · 상자 내용처럼 규칙이 알아야 하는 배치(레벨 데이터)는, 씬이 열릴 때 화면 쪽이 모아 **보고 행동 하나**로 보낸다. 규칙은 그 행동으로 판 데이터에 개체를 만들고, 읽은 레벨을 판 데이터에 표시해 **한 번만** 읽는다(씬에 돌아오거나 이어 하기로 다시 열려도 두 번 만들지 않는다).

```csharp
// Client/SpawnPoint.cs — 개발자가 씬에 놓는다
public class SpawnPoint : MonoBehaviour
{
    public string foe = "goblin";        // 적 원본(DB › 인스턴스) ID — 글자 칸이라 없는 ID는 LoadLevel이 오류로 알린다
    public int count = 1;
}

// Client/LevelReporter.cs — 레벨 씬마다 하나
public class LevelReporter : MonoBehaviour
{
    void Start()                         // 씬이 열린 뒤(이어 하기면 판을 불러온 뒤)
    {
        var game = GBibleRuntime.Game;
        var test = FindFirstObjectByType<TestScene>();                                  // 테스트 씬이면 복사해 온 게임 씬 이름으로
        var scene = test != null && !string.IsNullOrEmpty(test.sourceScene) ? test.sourceScene : gameObject.scene.name;
        if (game == null || game.Data().Run.loadedLevels.Contains(scene)) return;     // 이미 읽은 레벨
        var spawns = FindObjectsByType<SpawnPoint>(FindObjectsSortMode.None)
            .OrderBy(p => p.name)                                                      // 늘 같은 차례(같은 id)
            .Select(p => new LevelSpawn { foe = p.foe, count = p.count, x = p.transform.position.x, y = p.transform.position.y })
            .ToList();
        game.Do(new LoadLevel { scene = scene, spawns = spawns });
    }
}

// Rules/LevelActions.cs
[Serializable] public class LevelSpawn { public string foe; public int count; public float x, y; }

[Serializable, BlockInfo("레벨 읽기")]
public class LoadLevel : GameAction
{
    public string scene;
    public List<LevelSpawn> spawns = new List<LevelSpawn>();

    protected override void Run()
    {
        var run = Game.Data().Run;
        if (run.loadedLevels.Contains(scene)) throw new InvalidOperationException($"이미 읽은 레벨입니다: {scene}");
        run.loadedLevels.Add(scene);                                   // RunState: public List<string> loadedLevels
        foreach (var spawn in spawns)
            for (var i = 0; i < spawn.count; i++)
            {
                var foe = Game.Session.CopyInstance(spawn.foe) as Foe
                          ?? throw new InvalidOperationException($"[레벨 {scene}] 없는 적 원본 '{spawn.foe}'입니다.");
                foe.id = Game.NewId("foe");
                foe.x = spawn.x; foe.y = spawn.y;                      // 한 번 정해지는 값이라 행동 필드로 넘긴다
                run.foes.Add(foe);
            }
    }
}
```

- 자리는 판 데이터가 된 뒤 규칙의 것이다. 적이 움직이는 실시간 게임이면 처음 자리만 넘기고 그 뒤 위치는 화면 쪽이다.
- 상자 내용(어느 가중치 표에서 뽑나) · 사건 칸도 같은 행동의 필드로 함께 보낸다. 열림 여부만이면 월드 상태로 충분하다.

### 7-7. 스프라이트 시트 캐릭터

걷고 때리는 2D 캐릭터는 시트 한 장을 칸으로 나누고, 행동마다 이어진 칸 몇 개를 차례로 보인다. Animator는 쓰지 않는다 — 행동이 몇 개뿐이면 상태를 규칙이 이미 알고 있다. 시트는 자르지 않고 그대로 들여(`Modules/Testing-Assets.md` 7-1) 칸 크기와 자리를 DB에 적는다.

```csharp
[Serializable] public class SpriteSheetSpec            // 캐릭터 · 몬스터 DB의 칸 하나
{
    public Texture2D sheet;
    public int cellWidth = 64, cellHeight = 64;
    [Tooltip("칸의 아래 끝에서 발바닥까지(px)")] public int foot;
    public float pixelsPerUnit = 64f;
    public List<SpriteAction> actions = new List<SpriteAction>();   // 첫 줄 = 가만히
}
[Serializable] public class SpriteAction
{
    [Tooltip("idle · walk · attack · hit · dead …")] public string name = "idle";
    [Tooltip("시트의 몇째 줄(위가 0) · 몇째 칸부터 · 몇 칸")] public int row, start, count = 1;
    public float fps = 8f;
    [Tooltip("되풀이한다. 끄면 한 번 보이고 가만히 · 걷기로 돌아간다")] public bool loop = true;
    [Tooltip("한 번 보인 뒤 마지막 칸에 머문다(쓰러짐)")] public bool stay;
}

public class SpriteFigure : MonoBehaviour              // 캐릭터 프리팹의 SpriteRenderer 곁
{
    readonly Dictionary<string, Sprite[]> _frames = new Dictionary<string, Sprite[]>();
    SpriteSheetSpec _spec;
    SpriteRenderer _renderer;
    SpriteAction _now;
    float _turns;
    Vector3 _last;

    public void Set(SpriteSheetSpec spec)
    {
        (_spec, _renderer, _last) = (spec, GetComponent<SpriteRenderer>(), transform.position);
        _frames.Clear();
        foreach (var a in spec.actions)
            _frames[a.name] = Enumerable.Range(a.start, a.count).Select(i => Sprite.Create(spec.sheet, new Rect(i * spec.cellWidth, spec.sheet.height - (a.row + 1) * spec.cellHeight, spec.cellWidth, spec.cellHeight),
                new Vector2(0.5f, (float)spec.foot / spec.cellHeight), spec.pixelsPerUnit, 0, SpriteMeshType.FullRect)).ToArray();
        Play(spec.actions[0].name);
    }

    public void Play(string action)                    // 규칙의 이벤트에서: 때림 → "attack", 맞음 → "hit", 쓰러짐 → "dead"
    {
        var next = _spec.actions.Find(a => a.name == action);
        if (next == null || next == _now && next.loop) return;   // 같은 행동을 다시 불러도 처음 칸으로 돌아가지 않는다
        (_now, _turns) = (next, 0f);
    }

    void LateUpdate()
    {
        if (_now == null || Time.deltaTime <= 0f) return;
        var step = transform.position - _last;
        _last = transform.position;
        float speed = step.magnitude / Time.deltaTime, across = Vector3.Dot(step, Camera.main.transform.right);
        if (_now.loop || !_now.stay && _turns >= _now.count) Play(speed > 0.05f && _frames.ContainsKey("walk") ? "walk" : _spec.actions[0].name);
        if (Mathf.Abs(across) > 1e-4f) _renderer.flipX = across < 0f;       // 오른쪽을 본 그림 하나로. 위아래로만 갈 때는 보던 쪽 그대로
        _turns += _now.fps * (_now.name == "walk" ? Mathf.Pow(speed / 3f, 0.35f) : 1f) * Time.deltaTime;   // 3 = 그 fps로 걷는 기준 속도
        _renderer.sprite = _frames[_now.name][_now.loop ? (int)_turns % _now.count : Mathf.Min((int)_turns, _now.count - 1)];
    }
}
```

- 만들기: `ViewList`의 `OnCreate`에서 `Set(원본의 시트)`. 멈춤 · 배속은 게임 시간을 따른다.
- 때리는 순간처럼 한 칸에 맞춰야 하는 것은 화면이 정하지 않는다. 판정은 규칙의 시간이고, 그림의 fps를 그 시간에 맞춘다.
- 걷기의 빠르기는 이동 속도에 정비례시키지 않는다(빠를수록 발이 정신없이 구른다 — `Modules/Field-3D.md` 3절).
- 3D 필드 위에 세우면(`PixelSprite.shader`) 고르는 것은 같고 넣는 곳만 다르다: `MaterialPropertyBlock`의 `_Frame`(그 칸의 UV — 시작 xy · 크기 zw)과 `_Flip`.
- 화면 UI(초상 · 편성)에서 움직이게 하려면 같은 칸을 `style.backgroundImage = new StyleBackground(칸)`으로 바꾼다. 도트 그림은 정수 배율로만 키운다.

## 8. 주의할 점

- 턴제에서 적이 죽는 연출 전에 사라짐 → 적 목록을 `waitForPresentation: false`로 그렸거나 연출을 대기열 밖(`StartCoroutine` · `Play`)에서 틀었다. 실시간이면 사라지는 것이 맞다(7-4).
- "연출이 30초 안에 끝나지 않아" → `done()`을 부르지 않았다(오브젝트가 먼저 없어졌거나 예외). 원래 긴 연출이면 `Present(step, timeout: 60f)`.
- 월드의 카드 · 적을 눌러도 아무 일 없음 → 화면을 덮는 감싸개에 `picking-mode="Ignore"`가 빠져 `OverScreen`이 참이거나, 프리팹에 충돌체(2D `Collider2D` · 3D `Collider`) · `DataTag`가 없거나, `Busy`라 `GameScreens.Do`가 무시했다.
- 데이터 연결이 아무것도 안 보임 → `key`가 없거나 `path` 중간이 비었다. 이벤트에 Static 속성을 골랐는지도 본다. 글자가 `{value}` 그대로면 `format`에 `value`가 아닌 이름을 적었다.
- 씬이 연출 뒤에 바뀜 · Undo하니 씬이 바뀜 · 테스트 씬에서 씬이 안 바뀜 → 정상이다(5절).

## 9. 화면 UI · 2D · 3D — 기법이 닿는 대상

2D와 3D를 섞는 프로젝트(3D 장면 위 2D 일러 · 2D 배경 위 3D 모델)도 아래 표로 고른다. 화면 UI는 카메라와 상관없이 맨 위 패널에 그려지므로 어느 장면에서도 같다.

| 대상 | GBible의 기법 · 틀 | 섞어 쓸 때 |
|---|---|---|
| 화면 UI(UI Toolkit) | UI 키트 전부(`Templates/UI/` — 패널 · 선 · 그라데이션 · 블러 · 빛 번짐 · 글 · 버튼 · 메뉴 · 슬라이더 · 베기) · 대화 화면 틀(`Templates/Dialogue/`) · 화면 움직임(`ScreenMotion`) · 겹침 층(`GameScreens.Overlay`) · 떠오르는 숫자(`WorldPopup`) | 월드 자리에 붙는 칸만 카메라를 쓴다 — `RuntimePanelUtils.CameraTransformWorldToPanel`은 정사영 · 원근 카메라 모두 맞다(`Modules/UI-Hud.md` 2절) |
| 월드 오브젝트(2D · 3D 모두) | 다시 그리기(`GameView.Redraw` · `ViewList` · `Find` · 데이터 연결) · 연출 대기열(`Present` · `Play`) · 월드 상태 · 씬 흐름 · 월드 누르기(`WorldPointer.Pick` — 2D · 3D 충돌체 중 가까운 것) · 레벨 읽기(7-6) | 2D 스프라이트와 3D 모델이 같은 데이터 id 규칙(`DataTag`)을 쓴다 |
| 2D 스프라이트 | 대화 무대(`StoryStage` — 원근 카메라 앞에 스프라이트를 깊이로 늘어놓는다) · 무대 초점 흐림 셰이더(`GBibleStageBlur`) · 임시 그림 · 모델 · 효과(`Modules/Testing-Assets.md` 7-3) · 스파인(`Modules/Testing-Assets.md` 8절) | 대화 무대는 자기 카메라로 씬 위를 덮으므로 씬이 3D여도 그대로 쓴다 |
| 3D 지형 · 3D 모델 | 3D 필드 키트(`Templates/Field3D/` — 타일 지도에서 세우는 로우폴리 지형 · 붓 자국 · 물 · 전장의 안개 · 원형 투과, 기법은 `Modules/Field-3D.md`). 3D 모델 셰이더(툰 등)의 틀은 없다 | 3D 배경 위에 2D 스프라이트를 세우는 필드는 같은 키트(스프라이트 눕히기 · 2D 요소의 그림자). 그 밖의 3D 모델은 위의 월드 오브젝트 · 화면 UI 기법을 그대로 쓴다 |
| 카메라 화면 전체 | 무대 화면 보정 자리(`StageLook.NewGrade` — 프로젝트가 건다) | URP 포스트 처리(볼륨 · 블룸)는 월드 카메라에만 닿고 화면 UI에는 닿지 않는다 — 화면 UI의 빛은 `KitGlow`(UI 안에 HDR 버퍼와 블룸을 따로 갖는다) |
| 데이터(그림 없음) | 선택 요소 틀(`Templates/Elements/` — 능력 · 패시브 · 상태) · 명세서 · 결정 기록 양식 | — |

- 렌더 파이프라인은 URP다(`Modules/Setup.md` 2절). 셰이더는 URP 셰이더 라이브러리(`Packages/com.unity.render-pipelines.universal/ShaderLibrary/…`)로 쓴다.
