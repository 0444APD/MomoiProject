# 로그 · 도전과제 · 밸런싱 값 · 가중치 표 · 플레이어용 실패

진행을 세고(로그), 한 번 이루면 끝나는 목표를 달고(도전과제), 개발자가 에디터에서 고치는 숫자(밸런싱 값·곡선)와 확률 뽑기(가중치 표)를 두고, 플레이어에게 보일 실패를 언어별로 던지는 법이다.
트리거·결과의 공통 규칙은 `Modules/Triggers-Outcomes.md`.

## 1. 핵심 규칙

- [필수] **가격은 행동 안에서 계산한다.** 화면이 가격을 행동에 넣어 보내면(`price` 필드) 멀티에서 상대가 값을 속일 수 있다. 화면은 같은 `Game.Balance`로 표시만 한다.
- [필수] **도전과제 보상은 달성시킨 행동이 건드리지 않는 값**(메타 구역의 재화·칭호 등)에 준다. 보상은 Undo 이력 밖이라, 같은 필드를 그 행동이 바꿨다면 Undo가 보상을 덮는다("Undo …가 행동 밖에서 바뀐 값을 덮었습니다" 경고).
- 로그를 올리는 이벤트는 행동 안에서 쏜다(`Modules/Triggers-Outcomes.md` 2절의 [필수]). 행동 밖에서 오른 로그는 Undo되지 않는다.
- 확률은 %(0~100)로 두고 코드가 100으로 나눈다.
- 로그·도전과제·밸런싱 값·가중치 표 항목은 로직 쪽 종류라 DB에서 **추가·삭제가 잠겨 있다.** AI가 DB 반영 스크립트(`[DbSeed]`, `Modules/Core.md`)로 만들고 개발자는 값을 고친다.
- 비용은 직접 빼지 않고 `Game.Pay`로 낸다(행동 직전 이벤트 `비용 지불`을 거쳐 할인·"이 카드만 공짜"가 붙는다). 플레이어가 보는 비용에는 늘 이름(`what`)을 준다(6절).
- 라이브러리와 같은 반올림은 `GameNumbers.Round`·`GameNumbers.RoundToInt`(0.5는 0에서 먼 쪽). `Math.Round`의 기본(짝수 쪽, 2.5 → 2)과 다르다.

## 2. 로그

로그 = 이벤트를 받을 때마다 규칙대로 쌓는 숫자(처치 수, 받은 피해 총합, 최대 콤보, 최단 클리어 시간). 반영 규칙 = 트리거(이벤트 받기만) → 결과(로그에 기록, 고정). 코드 이름은 `StatData`·`StatDefinition`·`session.Stats`다. 캐릭터의 공격력 같은 스탯은 로그가 아니라 **스탯(Attribute)**이다(`Modules/Stats-Abilities.md`).

### 2-1. DB 칸 (사이드바 **요소** › **로그**, 항목이 없으면 탭이 숨는다)

| 칸 | 값 |
|---|---|
| `scope`(범위) | `이번 판`(세션 구역, 새 판이면 처음 값) / `누적`(기본, 메타 구역, 프로필에 저장) |
| `aggregate`(집계 방식) | `합계`(기본) / `최고치` / `최저치` / `마지막 값` |
| `triggers`(반영 규칙) | `List<TriggerRule>`. 줄 = `when`(이벤트 받기, AND·OR·NOT 가능, `filter`로 거르기) + `then`(로그에 기록 고정: **반영할 값** `field` — 이벤트의 숫자 필드·속성, 점으로 내려간다, 비우면 **횟수 1** · **배수** `multiplier` — 2배로 세기, `-1`로 빼기) |

| 집계 | 받은 값 v | 기록이 없을 때 | 예 |
|---|---|---|---|
| 합계 `Sum` | 지금 + v | 0 | 처치 수, 획득 골드 |
| 최고치 `Max` | 더 큰 값 | 비어 있음(`NaN`) | 최대 콤보 |
| 최저치 `Min` | 더 작은 값 | 비어 있음(`NaN`) | 최단 클리어 시간 |
| 마지막 값 `Last` | v로 덮어씀 | 0 | 마지막 난이도 |

- 비어 있는 로그로 하는 `비교`는 언제나 거짓이다.
- 같은 이벤트를 받는 규칙이 둘이면 둘 다 반영된다. OR로 이벤트 둘을 받으며 반영할 값을 쓰면 **두 이벤트 모두에** 그 숫자 필드가 있어야 한다(다르면 규칙을 두 줄로).
- 검증: "규칙 n: 트리거가 없습니다." · 반영할 값을 읽을 이벤트가 없음·숫자가 아님(오류) · (경고) "횟수 반영은 합계형 로그에서만 의미가 있습니다." · (경고) 배수 0.
- 모니터 › 로그 탭: **직접 수정**(값만 덮어씀 — 다른 기능 무반응) · **이벤트로 더하기/기록**(반영 규칙을 거꾸로 따라가 실제 이벤트를 쏜다 — 다른 로그·도전과제도 반응). 둘 다 Undo된다. 명령 "이번 판 수치 초기화".

### 2-2. 코드

```csharp
var kills = new StatDefinition { Id = "kills", DisplayName = "처치 수", Scope = StatScope.Total, Aggregate = StatAggregate.Sum };
kills.Triggers.Add(new TriggerRule { when = new EventTrigger { eventType = typeof(UnitKilled).FullName }, then = { new RecordOutcome() } });
session.Stats.Define(kills);   // 게임에서는 런타임이 DB의 모든 로그(StatData.ToDefinition())를 정의한다
```

- `StatDefinition`: `Id`(필수) · `DisplayName` · `Scope`(`Run`/`Total`) · `Aggregate`(`Sum`/`Max`/`Min`/`Last`) · `Initial`(`double?`, 코드로만) · `Triggers` · `Rules`(짧은 형태 `StatRule { eventType, field, multiplier, filter }`).
- `RecordOutcome`: `stat`(비우면 이 결과를 가진 항목 — 로그가 아닌 곳에서는 꼭 정한다) · `field`(비우면 1) · `multiplier`(기본 1). 이벤트 없이 발동했는데 `field`가 있으면, 또는 `stat`이 로그가 아니면 기록하지 않고 경고만.

| `session.Stats` | 뜻 |
|---|---|
| `Get(id)` | 지금 값(`double`, 비어 있으면 `NaN`). 정의되지 않은 ID면 예외("정의되지 않은 수치 '…'입니다") |
| `Report(id, value)` | 집계 방식대로 반영(규칙 없이). 플레이어 데이터를 바꾸므로 행동 안에서 |
| `Set(id, value)` | 그대로 덮어쓴다(행동 안에서) |
| `ResetRun()` | 이번 판 로그를 처음 값으로(새 판 `NewRun`은 세션 구역 전체를 되돌리므로 따로 안 불러도 된다) |
| `Define` · `IsDefined` · `Find` · `Definitions` | 정의(같은 ID면 바꾼다) · 확인 · 찾기 · 전체 |

- 저장 키 `stat:(ID)`(`PlayerDataKeys.Stat(id)`). 값이 바뀌면 그 키를 보는 `비교`가 다시 평가된다.
- `Report` 직접 기록은 그 순간을 받을 다른 기능(도전과제의 이벤트 받기·연출)이 없을 때만 쓴다. 보통은 이벤트를 쏘고 규칙으로 센다.

## 3. 도전과제

도전과제 = 트리거가 **처음 참이 되는 순간** 달성되고 결과를 실행하는 한 번짜리 기능. 달성 상태는 프로필(메타 구역)에 저장되고, 달성과 결과는 Undo로 취소되지 않는다. 반복하는 일은 로그나 `repeat: true` 기능으로 만든다.

### 3-1. DB 칸 (사이드바 **개발** › **도전과제**, 항목이 없으면 숨는다)

`EditorDatabase.Staging.Add(typeof(AchievementData), "firstBlood")`로 만든다. ID는 lowerCamelCase와 점(`hunt.hunter100`), 코드에서는 `GameIds.Achievement.…`. 개발자는 문장 안의 값(`kills >= 100`의 100)만 바꾼다.

| 칸 | 내용 |
|---|---|
| `icon` | 스프라이트(UI용) |
| `trigger` | 이벤트 받기 · 조건 충족(`비교` · `플레이어 데이터 검사` · `도전과제 달성` · 프로젝트 조건), AND·OR·NOT. 없으면 "트리거가 없습니다(언제 달성되는지)." 오류로 빌드가 막힌다 |
| `outcomes` | 모든 결과 종류. `[BindTo]`를 걸면 잠긴다 |

- 멀티: 도전과제는 Steam 계정 것이다. 서버에서는 그 행동을 한 사람에게 단다(이벤트 트리거로 만든다 — 조건 충족은 방장만 본다). `Modules/Multiplayer.md`.
- 모니터 › 도전과제 탭: `달성`/`진행 중`(진행도 `37 / 100`) · **트리거로 달성**(게임과 같은 길로 이벤트를 쏜다 — Undo하면 로그는 돌아가고 달성은 남는다) · **강제 달성**(로그·이벤트 없이 달성만, 결과는 실행 — 연쇄 반응은 안 보인다) · **초기화**(달성 표시만 지움).

### 3-2. 코드

```csharp
var def = new AchievementDefinition { Id = "hunter100", DisplayName = "사냥꾼",
    When = new ConditionTrigger { condition = new StatCompareCondition { stat = "kills", op = CompareOp.AtLeast, value = 100 } } };
def.Outcomes.Add(new PlayerDataReward { key = "party", path = "gold", amount = 500 });
session.Achievements.Define(def);
```

- `AchievementDefinition`: `Id`(필수, 비면 예외) · `DisplayName`(DB 항목은 ID) · `When`(`null`이면 달성될 수 없고 경고) · `Outcomes` · `Condition`(조건 하나 짧은 형태) · `Rewards`(코딩한 결과만, `Outcomes` 뒤).
- 게임의 도전과제는 DB 항목으로 둔다(런타임이 `AchievementData.ToDefinition()`으로 모두 정의). `Define`을 직접 부르는 것은 규칙 테스트·DB 밖 도전과제용이다.

| `session.Achievements` | 뜻 |
|---|---|
| `Define(def)` | 정의·감시 시작(이미 달성했으면 감시 안 함, 같은 ID면 바꾼다) |
| `IsUnlocked(id)` · `TryGetProgress(id, out cur, out target)` | 달성 여부 · 진행도(AND는 가장 덜 된 것, OR는 가장 많이 된 것) |
| `Unlock(id, reason = null)` | 직접 달성(정의 안 된 ID면 예외, 이미 달성이면 무시. 행동 안이면 성공한 뒤, 미리보기 안이면 안 함) |
| `ResetProgress(id)` | 달성 표시를 지우고 다시 감시(개발용) |
| `EvaluateAll()` · `Flush()` | 모든 조건을 지금 값으로(불러온 뒤 소급 달성) · 바뀐 값의 조건만(행동 끝·프레임 끝에 자동) |
| `IsDefined` · `Find` · `Definitions` · `event Unlocked` | 확인 · 찾기 · 전체 · 달성 뒤 C# 이벤트 |

- 달성 표시 키: `session.Data.GetBool(PlayerDataKeys.Achievement("hunter100"))`. 조건 `도전과제 달성`이 이 키를 본다(연쇄 달성 — 마지막 하나가 달성되는 같은 Flush에서).

### 3-3. 달성 순간

- **행동 안에서 발동하면 바깥 행동이 성공한 뒤** 발동한 차례대로 달성한다(이벤트 받기 도전과제가 보통 이렇다).
- **행동이 실패하면 달성하지 않고** 트리거는 그대로 감시한다(일부만 되돌린 이벤트 예약으로 발동한 것도 같다). 버리는 것은 그 실패한 행동에서 발동한 달성뿐이다.
- **미리보기·`CanDo`는 달성하지 않고 트리거도 쓰지 않는다.**
- 조건 충족으로 발동하면(행동이 끝난 뒤의 평가) 그 자리에서 달성한다.

달성할 때: ① 감시를 그만둔다 → ② Journal "달성: (이름) (이유)"("(이벤트) 받음" / "조건 충족") → ③ **Undo 이력 밖에서**(`session.Data.Permanent()`) 달성 표시 `achievement:(ID)` 참 · 결과 실행(컨텍스트는 발동한 순간 — 미룬 달성도 `Event`가 그 이벤트) · `AchievementUnlocked` 쏘기 → ④ `Unlocked` C# 이벤트. 미룬 달성의 결과가 던져도 행동은 실패로 바뀌지 않는다(Journal 오류 후 다음 달성으로).

- 스냅샷 방식(실시간 게임)으로 되감으면 그 구간의 달성 표시와 결과를 달성할 때의 순간으로 다시 적용한다.
- 메타 구역이라 새 판에도 남는다. 프로필을 불러오면(`session.ImportMeta`) 감시를 불러온 달성 상태에 맞추고, 다시 감시한 것은 다음 Flush에서 소급 달성될 수 있다.
- 출시 뒤 DB에서 ID를 바꾸면 이름 바꾸기 기록으로 예전 달성 표시가 이어진다.

### 3-4. 예

- 10연속 처치: A) 이벤트에 `combo`를 실어 `filter` `combo 이상 10` / B) 로그 `bestCombo`(최고치, 반영할 값 `combo`) + `비교(bestCombo >= 10)` — B는 진행도가 보이고, 기록이 있는 프로필에 새로 더해도 시작할 때 소급 달성된다.
- 연출·알림: `AchievementUnlocked`를 `SubscribeAfterAction`으로 받는다. 아이콘 `Game.Entry<AchievementData>(e.Id)?.icon`, 번역 이름 텍스트 `<ID>.name`.
- 진행도 UI: `IsUnlocked(def.Id) ? "달성" : TryGetProgress(def.Id, out var now, out var goal) ? $"{now} / {goal}" : "미달성"`.

## 4. 밸런싱 값과 곡선

밸런싱 값 = DB › 밸런싱 값의 항목 하나(값 · 곡선(선택) · 메모). 코드 형식 `BalanceData`(DB) · `BalanceSystem`(실행 중), 상수 `GameIds.Balance.X`. **곡선**을 붙이면 단계(층·레벨·웨이브)에 따라 값이 변한다.

### 4-1. 읽기 규칙

- `Game.Balance(ID)`는 값(`value`)이다 — **곡선은 보지 않는다.** `Game.Balance(ID, 단계)`는 곡선이 있으면 그 단계의 값, 없으면(`없음`) 값.
- **바뀌지 않는 설정이다.** 플레이어 데이터가 아니라 Undo·판 저장·멀티 동기화에 들어가지 않는다. 행동 밖(화면 코드)에서 읽어도 된다.
- 게임이 켜질 때(`GBibleRuntime.Start`) DB의 밸런싱 값이 모두 등록된다. 세션을 직접 만들면(서버·테스트) 직접 등록한다(4-4).
- 없는 ID면 `InvalidOperationException`("[MomoiProject] 없는 밸런싱 값 'enmyHp'입니다(DB › 밸런싱 값).")으로 그 행동이 취소된다. ID는 상수로 쓴다.
- **플레이 중 고치기**: 에디터에서 플레이하는 동안 DB의 값·곡선을 고치면 저장 전이라도 0.5초 안에 실행 중인 세션에 반영된다(가중치 표도, 멀티 시험 모드의 서버 세션도, 화면 전체 다시 그리기 `GameView.RedrawAll`). 반영은 **다음에 읽을 때부터**다 — 이미 읽어 플레이어 데이터에 넣은 값(만들어 둔 적의 체력)은 안 바뀐다. 저장(Ctrl+S)하지 않으면 플레이를 끈 뒤 사라진다.
- 돌려주는 값은 `double`이다. 정수가 필요하면 곡선의 반올림을 고르거나 `GameNumbers.RoundToInt`.

### 4-2. 곡선

| 방식 `CurveKind` | 값 | 예(기준 100, 시작 단계 1) |
|---|---|---|
| 없음(고정) `None`(기본) | 기준 그대로(반올림·자르기 안 함) | 늘 100 |
| 일정하게(+단계마다) `Linear` | 기준 + `step` × (단계 − 시작) | +15 → 3단계 130 |
| 비율로(×단계마다) `Exponential` | 기준 × `rate`^(단계 − 시작) | ×1.1 → 3단계 121 |
| 거듭제곱(단계^지수) `Power` | 기준 × (단계 ÷ 시작)^`power` | 1.5 → 4단계 800 |
| 표(점 사이를 잇기) `Table` | 점 사이를 직선으로. 첫 점 앞은 첫 값, 마지막 점 뒤는 마지막 값. **기준 값은 쓰지 않는다** | (1, 10)·(5, 50) → 3단계 30, 9단계 50 |

- **시작 단계**(`startX`, 기본 1)에서 일정하게·비율로·거듭제곱의 값이 기준 값이다. 0층부터 세면 0으로(거듭제곱은 0보다 커야 한다). 거듭제곱은 단계가 0 이하면 0이다.
- 표의 점은 단계 순으로 다시 늘어놓는다. 같은 단계의 점이 둘이면 뒤의 점만 쓴다.
- 계산 뒤 **반올림 → 자르기** 순서다. 반올림 `CurveRounding`: `None`(기본) · `Round`(0.5는 0에서 먼 쪽) · `Floor` · `Ceiling`. 라이브러리가 정수로 맞추는 곳(정수 필드·중첩·이벤트 횟수·후보 수 더하기 …)은 모두 이 반올림이다.
- **자르기**: `useMin`·`min`, `useMax`·`max`를 따로 켠다(최댓값만 = "3배에서 멈춘다", 최솟값만 = "1 아래로는 안 내려간다"). **켜지 않으면 적어도 자르지 않는다.**

### 4-3. DB › 밸런싱 값 탭 (사이드바 **DB** 그룹)

- 전용 화면: 줄마다 표시 이름(없으면 ID)과 값. 이름을 누르면 곡선 칸이 펼쳐지고, 줄 맨 오른쪽 ✎에서 표시 이름·입력 칸 주석·메모·곡선 쓰기를 고친다(ID는 보이기만). 폴더(묶음)는 머리글.
- **+ 새로 만들기·삭제가 없다.** 항목은 AI가 반영 스크립트로 만든다(값 + 표시 이름 `label` · 입력 칸 주석 `hint` · 메모 `note` · 묶음 `EditorAssignFolder` — `Modules/Naming.md`). 개발자는 값·곡선·✎의 글을 고친다.

| 칸 | 값 |
|---|---|
| `label` · `hint` · `note` | 표시 이름(비우면 ID) · 입력 칸 안에 흐리게 보일 글 · 기획 메모(게임에서 안 씀) |
| `value` | 값. 곡선이 있으면 시작 단계의 값 |
| `curve` › `kind` · `startX` | 방식 · 시작 단계(일정하게·비율로·거듭제곱일 때) |
| `curve` › `step` · `rate` · `power` · `points` | 더할 값 · 비율(기본 1.1 = +10%) · 지수(기본 1.5) · 점(`x` 단계, `y` 값) — 방식에 맞는 칸만 보인다 |
| `curve` › `rounding` · `useMin`·`min` · `useMax`·`max` | 방식이 `없음`이 아닐 때 |

- 검증 오류(빌드를 막음): "곡선: 거듭제곱은 시작 단계가 0보다 커야 합니다." · "곡선: 비율은 0보다 커야 합니다(1.1 = 단계마다 +10%)." · "곡선: 표에 점이 없습니다." · "곡선: 최솟값이 최댓값보다 큽니다."(둘 다 켰을 때)
- 검증 경고: "곡선: N단계에서 0 이하가 됩니다. 가격으로 쓰면 BalanceCount·BalanceSum이 그 단계부터 세지 않습니다…최솟값으로 자르기를 켜세요." 시작부터 100단계(표는 점마다)를 계산해 0보다 크던 값이 0 이하로 가면 알린다(처음부터 0 이하인 곡선이나 `min` > 0으로 자른 곡선은 보지 않는다).

### 4-4. 코드

```csharp
var energy = (int)Game.Balance(GameIds.Balance.StartEnergy);                        // 값
var scale  = Game.Balance(GameIds.Balance.EnemyHpScale, run.floor);                 // 그 층의 곡선 값
var ten    = Game.BalanceSum(GameIds.Balance.CursorPrice, run.cursors, 10);         // 지금부터 10개를 살 때의 합
var max    = Game.BalanceCount(GameIds.Balance.CursorPrice, run.cursors, run.gold); // 가진 골드로 살 수 있는 개수
```

| 멤버 | 뜻 |
|---|---|
| `double Balance(id)` · `Balance(id, x)` | 값 · 단계 `x`의 값 |
| `double BalanceSum(id, from, count)` | 단계 `from`부터 1씩 `count`개 값의 합(단계마다 반올림·자르기 뒤) |
| `int BalanceCount(id, from, budget)` | `budget`으로 몇 개 살 수 있나(넘기 직전까지, 최대 10000개) |
| `session.Balance` | `Define(id, value, curve = null)`(같은 ID면 바꿈) · `Has` · `Ids` · `Get` · `Sum` · `MaxCount(…, limit = 10000)` |
| `Curve` | 필드는 4-3과 같은 이름. `Evaluate(baseValue, x)` · `Preview(baseValue, count = 5)`("1 → 100 · 2 → 283 …") · `Validate(context, label[, baseValue])`(프로젝트 DB 종류에 곡선 칸을 둘 때 `ValidateData`에서) |

- `BalanceSum`·`BalanceCount`는 **값이 0 이하(또는 숫자가 아님)인 단계에서 멈춘다**(값을 매길 수 없는 가격 — 합이 음수가 되지 않는다). 내려가면 안 되는 가격은 `최솟값으로 자르기`.
- 직접 등록(서버·테스트): `foreach (var b in GameDatabase.Load().All<BalanceData>()) b.Define(session.Balance);` 또는 `session.Balance.Define("enemyHp", 40, new Curve { kind = CurveKind.Linear, step = 8 });`(1층 40, 3층 56).

### 4-5. CSV로 한꺼번에

DB › 밸런싱 값 탭 → 맨 위 폴더 줄 **CSV** → **CSV로 내보내기…**(UTF-8) → 시트에서 고침 → **CSV 가져오기…** → 결과 창 확인 → Ctrl+S(싫으면 되돌리기). 칸 = `id,label,hint,value,curve.kind,curve.startX,curve.step,curve.rate,curve.power,curve.rounding,curve.useMin,curve.min,curve.useMax,curve.max,note`(점은 `curve.points[0].x` …). `curve.kind`는 코드 이름·DB 이름 모두 된다. **CSV에 없는 ID를 적어도 새 항목은 생기지 않는다**("없는 id N개는 건너뜀 — 새 항목은 AI가 만든다."). 가중치 표도 같다(줄은 `entries[0].…`, 줄의 조건 Block은 안 나온다). 칸 규칙은 `Modules/Actions-Time.md`.

### 4-6. 예

- **층별 적 체력**: 몬스터마다 체력이 다르므로 층마다의 **배율**을 둔다. `enemyHpScale` = `value` 1, `비율로`, `startX` 1, `rate` 1.1, `useMax` · `max` 3. 적을 만드는 규칙 함수가 `GameNumbers.RoundToInt(data.maxHp * game.Balance(GameIds.Balance.EnemyHpScale, floor))`. 고블린(20): 1층 20 · 2층 22 · 3층 24 · 10층 47 · 13층 이상 60. 모든 적이 같으면 체력 자체를 곡선(`enemyHp` 40, `일정하게` `step` 8)으로.
- **10개 사기**: `cursorPrice` = 15, `비율로`, `startX` 0(단계 = 가진 개수), `rate` 1.15, `올림` → 15·18·20·23·27…. `BalanceSum(cursorPrice, 0, 10)` = 308, `BalanceCount(cursorPrice, 0, 100)` = 4.

## 5. 가중치 표

가중치 표 = DB › 가중치 표의 항목 하나: 항목 줄(항목 · 무게 · 개수 · 조건) + 꽝 + 뺄 목록. 코드 형식 `WeightTableData`(DB, 줄 `WeightTableEntry`) · `WeightTableDefinition`(실행 중, 줄 `WeightEntry`), 상수 `GameIds.WeightTable.X`.

### 5-1. 뽑기 규칙

1. **후보(풀)를 뽑는 순간에 모은다**: 무게가 0보다 크고(숫자가 아닌 무게도 제외) 조건이 비었거나 **지금** 참인 줄. `무게를 밸런싱 값에서` 줄은 그 밸런싱 값의 **지금 단계** 값이 무게다. 목록 줄은 그 순간의 요소마다 후보 하나(글자는 그대로, id 있는 객체는 id, 딕셔너리는 키를 이름순, 같은 ID는 한 번). 뺄 목록의 ID는 뺀다(바깥 표의 뺄 목록은 안쪽 표에도). `unique`면 이번에 나온 항목도 뺀다.
2. **몫**: 고정 % 줄이 없으면 몫 = 무게, 합 = 후보 무게 합 + 꽝 무게(합이 1일 필요 없다). 고정 % 줄이 있으면 그 줄은 적힌 %, 무게 줄은 (100 − 고정 % 합)을 무게 비율로, 합 = 100. 무게 줄이 없거나 고정 % 합이 100 이상이면 고정 % 줄끼리 비율대로. 목록 줄이 고정 %면 요소들이 나눈다. 조건으로 빠진 고정 % 줄의 몫은 무게 줄이 나눠 가진다.
3. 0~합의 난수로 하나. 꽝이면 끝(아무것도 안 넣는다).
4. 고른 줄의 **개수**(최소~최대)만큼: 다른 가중치 표(안쪽 표)면 그 표에서 1~4를 다시, 아니면 그 ID를 넣는다.

- 횟수 n이면 n번 한다. 꽝이면 적고, 개수 2 이상인 줄이면 많을 수 있다.
- ∞ 무게의 줄은 늘 나온다(여럿이면 그끼리 같은 몫). 1e300보다 큰 무게는 1e300으로 본다.
- **난수는 표마다 따로인 결정론 흐름**(`Game.Random("table:" + 표 ID)`). 같은 시드·같은 행동이면 같은 결과, **Undo하고 다시 해도 같은 드롭**이다(정상 — Undo로 다시 뽑기를 막는다). 다른 표를 더하거나 뽑아도 이 표의 결과는 안 바뀐다.
- **서로 다른 것만**: 한 번의 `Roll` 안에서 나온 항목은 다시 후보가 아니다. 안쪽 표는 안에 남은 것이 있는 동안 후보로 남는다(다 나오면 빠진다). 그래서 서로 다른 항목이 충분하면 요청한 개수가 나오고, 모자라면 있는 만큼. 개수 2 이상인 줄은 같은 ID가 그만큼 들어간다.
- 표끼리 8단계 넘게 서로를 부르면 예외("가중치 표 'a'가 8단계 넘게 서로를 부릅니다…")로 행동이 취소된다. DB 검증은 자기 자신을 넣은 표만 잡는다.
- **풀은 저장하지 않는다.** 업데이트로 항목·조건을 더하면 진행 중인 저장에도 바로 적용된다.

| 풀이 바뀌는 이유 | 만드는 것 | 예 |
|---|---|---|
| 진행·도전과제(판이 끝나도 남음) | 항목 줄의 조건(기본) | 연쇄 번개 줄 = 도전과제 `firstWin` 달성 / `profile.unlocked`에 있음 |
| 판에서 만들어진 것 | 목록 줄 | "핸드에서 무작위 1장" = `run › battle.hand` |
| 이미 가진 것·본 것 | 뺄 목록 | 유물 풀의 뺄 목록 `run › relics`. "한 판에 한 번만 나오는 이벤트" = 뺄 목록 `run › seenEvents` + 시작 행동이 그 ID를 넣는다 |
| 규칙이 계산한 후보·무게 | 코드 `Game.Roll(풀, …)` | 남은 체력이 많은 적일수록 잘 걸리는 저주 |

### 5-2. DB › 가중치 표 탭

개발자는 무게·%·개수·꽝·참조를 고치고 항목 줄을 더하고 뺀다(데이터 줄). 표 추가·삭제와 줄의 `condition`(Block)은 AI가 한다.

| 칸 | 값 |
|---|---|
| `entries` › `source` | `항목 하나`(기본) / `플레이어 데이터 목록` |
| `entries` › `item` | DB의 아무 종류 항목(인스턴스·유물·가중치 표 …). 가중치 표면 안쪽 표 |
| `entries` › `listKey` · `listPath` | 목록 줄: 요소가 ID 글자거나 id 있는 객체인 목록(`run › relics`), 키가 ID인 딕셔너리 |
| `entries` › `mode` | `무게(나머지를 나눔)`(기본) / `고정 %` |
| `entries` › `weight` · `percent` | 무게 0 이상(기본 1, 0이면 후보 아님) · %(기본 10) |
| `entries` › `weightBalance` · `weightStepKey`·`weightStepPath` | 고르면 무게(고정 %면 %) = 그 밸런싱 값의 단계 값(`weight`는 안 씀). 단계 = 그 플레이어 데이터의 숫자(비우면 기준값, `pity[limited]` 같은 키 경로 가능, 부모에 `id`가 있으면 보정 포함 스탯으로) |
| `entries` › `minCount` · `maxCount` | 기본 1 · 1 |
| `entries` › `condition` | 조건 Block(맞을 때만 후보, 비우면 늘). 거짓인 줄은 분모에서도 빠진다 |
| `emptyMode` · `emptyWeight` · `emptyPercent` | 꽝(무게나 고정 %) |
| `exclude` | 뺄 목록(플레이어 데이터 · 필드) |

- 검증 오류: 항목이 없음 · 항목을 고르지 않은 줄 · 목록 줄·뺄 목록의 데이터 없음 · 자기 자신을 항목으로 · 무게(%)가 음수 · "개수는 0 ≤ 최소 ≤ 최대" · 꽝 음수 · "무게·%가 모두 0이라 아무것도 나오지 않습니다." · 고정 % 합이 100 초과 · 줄 조건 Block의 검증. 경고: 무게 줄 없이 고정 % 합이 100이 아님(비율대로 맞춘다).
- 밸런싱 값 무게가 0 이하인 단계에서는 그 줄이 후보가 아니다. 밸런싱 값 줄이 있으면 "모두 0" 검사를 하지 않는다.
- 상세 위 요약 '확률'은 줄마다 최종 %(안쪽 표는 › 붙여 곱해서)를 보인다 — 조건은 맞다고, 밸런싱 값은 기준값으로 본 값이다.

```csharp
// Assets/MomoiProject/Code/Editor/Seeds/TableSeeds.cs — DB 항목은 WeightTableData, 줄은 WeightTableEntry(GBible.Data). 코드 정의용 WeightEntry와 다르다
[DbSeed("1")]
static void Drops()
{
    if (EditorDatabase.Instance.FindById("eliteDrop") != null) return;      // 개발자가 맞춘 값을 덮지 않는다
    var table = (WeightTableData)EditorDatabase.Staging.Add(typeof(WeightTableData), "eliteDrop");
    table.EditorAssignFolder("드롭");
    table.entries.Add(new WeightTableEntry { item = "relicPool", weight = 6 });                       // 안쪽 표
    table.entries.Add(new WeightTableEntry { item = "healPotion", weight = 3, minCount = 1, maxCount = 2 });
    // 고정 % — new WeightTableEntry { item = "dragonScale", mode = WeightMode.Percent, percent = 2 }
    // 목록 줄 — new WeightTableEntry { source = WeightEntrySource.List, listKey = "run", listPath = "relics" }
    // 천장   — new WeightTableEntry { item = "ssr", weightBalance = "ssrRate", weightStepKey = "profile", weightStepPath = "pity" }
    table.emptyWeight = 1;
    table.exclude.Add(new PlayerDataListRef { key = "run", path = "relics" });
}
```

- 항목이 없는 표는 검증 오류이므로 줄을 함께 넣는다. `item`은 DB에 있는 ID여야 한다(안쪽 표·인스턴스도 같은 스크립트로 만든다). 줄의 `condition`에는 조건 Block 객체를 넣는다.

### 5-3. 결과 `가중치 표에서 주기` · `가중치 표에서 고르기`

결과 종류 `PlayerData`라 `플레이어 데이터에 주기`를 고를 수 있는 칸에 나온다.

- **주기**(`RollTableOutcome`): `table` · `count`(1 이상) · `unique` · `key` · `path`(비우면 값 전체). 검증: 표·넣을 데이터를 고르세요, 횟수 1 이상.
- **고르기**(`ChooseFromTableOutcome`): 뽑은 것을 후보로 **보이고** 고른 것을 넣는다("유물 셋 중 하나"). `prompt` · `table` · `count`(후보 수, 기본 3) · `countBonus`(후보 수에 더할 숫자 — `PlayerDataNumberRef { key, path }`) · `unique`(기본 켬) · `min`·`max`(기본 1·1, 최소 0이면 건너뛰기) · `key`·`path`(비우면 넣지 않음) · `then`(고른 뒤 결과, `Picked` = 고른 ID 글자들). 넣을 곳도 고른 뒤 결과도 없으면 검증 오류.

**원본 ID 넣기**(둘 다, 코드에서는 `GrantIds.Into(session, key, path, ids)`) — 꽝이면 아무것도 안 넣는다.

| 넣을 곳 | 넣는 방법 |
|---|---|
| 글자 목록 | ID를 요소로(`run › relics`에 `anchor`) |
| 인스턴스 형식의 목록 | 그 인스턴스의 사본 |
| 딕셔너리(ID → 숫자) | 그 키 +나온 만큼(없던 키는 0에서). ID → 레벨 패시브 효과면 레벨업 |
| 숫자 하나 | 나온 개수만큼 + |
| 값 하나(글자·enum·클래스) | 그 ID로(클래스면 사본). 여럿이면 마지막 것(고른 직업 → `run › job`) |

- 목록의 요소 형식이 표의 항목과 맞아야 한다. 덱(`List<DeckCard>`)처럼 넣을 때 만들어야 하는 목록에는 원본 사본이 안 들어간다(경고 "인스턴스 'strike'의 형식(Card)이 DeckCard과(와) 다릅니다"). 고르기면 `key`를 비우고 `then`에 `Context.Picked`의 ID로 만들어 넣는 프로젝트 `Reward` 하나를 둔다. 코드면 `Game.Roll` 뒤 `Rules.NewCard`.
- 뽑기는 요구하는 순간(그 행동 안)에 끝나고 후보는 선택 대기(`$choices`, 멀티 `$choices:번호`)에 남는다 — 끄고 켜거나 답하기를 Undo해도 후보가 안 바뀐다. 후보 이름은 텍스트 `<ID>.name`. 후보가 하나도 없으면 기다리지 않고 고른 뒤 결과만 돈다.
- **후보 수** = `count` + `countBonus`가 가리키는 숫자(반올림, 합이 1 미만이면 1, 못 읽으면 0을 더함). 요구하는 순간의 값이라 그 행동이 앞서 바꾼 값까지 든다. 그 필드의 부모에 `id`가 있으면(`run › hero.options`) **스탯 최종값(보정 포함)**으로 읽는다 — "선택지 +1" 유물을 패시브 효과의 가진 동안 스탯 보정으로 만들면 잃을 때 저절로 빠진다. 부모에 `id`가 없으면(`run › rewardBonus`) 필드 값 그대로.
- **다시 뽑기** `Game.RerollChoice(선택 id)`: 다른 행동 안에서 부르면 같은 표·같은 후보 수(처음 요구 때 값)·같은 `unique`로 새로 뽑고 `ChoiceRequested`를 다시 쏜다. 표로 만든 선택이 아니거나(`Game.Ask`·`선택 요구`) 이미 답했거나 모두 꽝이면 `false`(후보 그대로). 비용·남은 횟수는 부르는 행동이 정하고, `false`면 `throw`로 행동을 실패시켜 낸 비용을 돌린다. 앞 후보를 빼지 않는다(빼려면 뺄 목록 `run › seenRewards`에 넣고 보상을 고르면 비운다). Undo하면 후보도 난수도 돌아간다.

```csharp
[Serializable, BlockInfo("보상 다시 뽑기")]
public class RerollReward : GameAction
{
    public string choice;
    protected override void Run()
    {
        Game.Pay(GameIds.PlayerData.Run.Id, "rerolls", 1, what: "reroll.name");
        Game.Pay(GameIds.PlayerData.Run.Id, "gold", 5, what: "gold.name");
        if (!Game.RerollChoice(choice)) throw Game.Fail("fail.cannotReroll", "다시 뽑을 수 없는 선택입니다.");
    }
}
// Bootstrap.Started에서 한 번: 기본 고르기 창의 '다시 뽑기' 버튼(null이면 숨김). 표로 만든 선택만 돌려준다
GameScreens.Reroll = choice => Game.Data().Run.rerolls > 0 && !string.IsNullOrEmpty(choice.table) ? new RerollReward { choice = choice.id } : null;
```

- 고르기 창을 직접 만들었으면 버튼은 `GameScreens.Do(() => new RerollReward { choice = Game.Choice.id }, whileChoosing: true)`. 보통의 `OnClick`·`GameScreens.Do`는 선택을 기다리는 동안 행동을 보내지 않는다(`Modules/Statuses-Choices.md`).

### 5-4. 코드

```csharp
string drop = Game.Roll(GameIds.WeightTable.ChestDrop);                          // 하나(꽝이면 null)
List<string> cards = Game.Roll(GameIds.WeightTable.CardReward, 3, unique: true); // 3번, 서로 다른 것
var pick = Game.Roll(battle.enemies.Select(e => (e.id, (double)e.hp)), 1, stream: "curseTarget");  // 코드에서 만든 풀
```

| 멤버 | 뜻 |
|---|---|
| `string Roll(tableId)` | **첫** ID만(꽝이면 `null`). 개수 2 이상 줄이 나와도 하나만 — 그때 표마다 한 번 경고. 개수가 있는 표는 목록 형태로 받는다 |
| `List<string> Roll(tableId, count, unique = false)` | `count`번 뽑은 ID 목록(꽝은 빠진다) |
| `Roll(IEnumerable<(string item, double weight)> pool, count = 1, unique = false, stream = "pool")` · `Roll(IEnumerable<string> pool, …)` | 표 없는 풀(무게 · 모두 1). 항목이 표 ID면 그 표에서 다시. 난수 흐름 `"pool:" + stream` — **쓰는 곳마다 다른 이름**(같으면 한쪽에 뽑기를 더할 때 다른 쪽 결과가 바뀐다) |
| `session.Tables` | `Define(WeightTableDefinition)` · `Has` · `Find` · `Roll(id, count = 1, unique = false)` · `Chances(id)` |
| `Chances(id)` | `(item, chance)` 목록: 지금 상태로 본 한 번 뽑기의 확률(꽝 포함 분모, 같은 항목 여러 줄은 합침, 안쪽 표는 한 줄). 꽝 = 1 − 합. `unique`·개수는 반영 안 함. 없는 표면 빈 목록 |

- 없는 표면 `InvalidOperationException`("[MomoiProject] 없는 가중치 표 'eliteDorp'입니다(DB › 가중치 표).").
- `WeightTableDefinition`: `Id` · `EmptyWeight` · `EmptyPercent`(참이면 꽝이 고정 %) · `Entries`(`WeightEntry`) · `Exclude`(`PlayerDataListRef { key, path }`). `WeightEntry`: `item` · `weight` · `percent`(참이면 고정 %, `weight`가 %) · `minCount`·`maxCount` · `condition` · `listKey`·`listPath` · `weightBalance` · `weightStepKey`·`weightStepPath`.
- 직접 등록: `foreach (var t in GameDatabase.Load().All<WeightTableData>()) session.Tables.Define(t.ToDefinition());`
- `ChooseFromTableOutcome` 안: `Game.Roll(table, count + 더할 숫자, unique)` → `Choices.Ask` → 이어 할 행동 `ChoiceEffectsRun`(`ids = true`) → `Choices.MarkTable(선택 id, 표, 후보 수, unique)`.
- 확률 표시는 판 데이터가 바뀔 때 다시 만든다(`GameView.Redraw(() => …, GameIds.PlayerData.Run.Id)`). 이름은 `Texts.NameOf(ID)`(`<ID>.name`, 표 자신의 이름도 같은 키). 안쪽 표 안의 확률은 곱해서 보인다.

### 5-5. 모니터에서

밸런싱 값·가중치 표는 플레이어 데이터가 아니라 데이터 탭에 없다. 뽑은 결과는 그 행동이 바꾼 값으로 보인다.

### 5-6. 예

- **엘리트 드롭**: `relicPool`(`anchor` 1, `burningBlood` 1). `eliteDrop`: `relicPool` 6 · `healPotion` 3(개수 1~2) · 꽝 1 → 유물 60%(각 30%) · 물약 30% · 꽝 10%. 이긴 행동 안에서 `foreach (var id in Game.Roll(GameIds.WeightTable.EliteDrop, 1))`(물약 개수 때문에 목록으로)로 물약이면 인벤토리에, 아니면 `run.relics`에. 유물만 코드 없이 주려면 결과 `가중치 표에서 주기`(`relicPool` → `run › relics`).
- **조건 줄**: `eliteDrop`에 `dragonScale` 2, 조건 `플레이어 데이터 검사` `run` `floor 이상 3` → 3층부터 유물 50% · 물약 25% · 비늘 ≈17% · 꽝 ≈8%(무게 줄이라 다른 줄 확률이 준다 — 그대로 두려면 그 줄들을 고정 %로).
- **천장**: 밸런싱 값 `pityFiveWeight` = `표` (0, 0.6)·(73, 0.6)·(88, 60)·(89, 100000). `banner`: `fiveStar`(`weightBalance` `pityFiveWeight`, 단계 `profile › pity`) · `fourStar` 5.1 · `threeStar` 94.3 → 0~73번은 0.6%, 88은 ≈38%, 89(90번째)는 ≈99.9%. 행동: `Game.Pay(…, "stock[gem]", 160, what: "gem.name")` → `Game.Roll(Banner)` → 5성이면 `pity = 0` 아니면 `pity++`(**`pity`는 `Roll` 뒤에 고친다** — 무게는 뽑는 순간에 읽는다). 완전 확정은 다른 줄도 89에서 0이 되는 밸런싱 값으로, 또는 `pity >= 89`면 `FiveStar` 표에서 바로. 배너마다 따로 세려면 `pity[limited]`.

## 6. 플레이어용 실패

- `throw Game.Fail(키, 기본 문장, (이름, 값)…)`. 행동 안에서 던지면 그 행동이 실패하고 바꾼 것이 모두 취소된다. 예외는 `Game.Do`를 부른 쪽(화면 코드)으로 온다. 키는 `fail.*`.
- `Game.Fail`은 예외를 **만들기만** 한다 — `throw`를 붙인다.
- **메시지는 읽을 때마다 지금 언어로 만든다**: 텍스트 표에 키가 있으면 그 틀, 없으면 기본 문장(같은 `{값}` 틀 문법), 둘 다 없으면 `[키]`. 언어를 바꾼 뒤 `Message`를 다시 읽으면 새 언어다(텍스트 키로 준 `{what}`·`{ability}`의 이름도).
- `GameFailure`는 `InvalidOperationException`을 상속한다. 나눠 잡을 때는 `GameFailure`를 먼저(반대면 컴파일 오류).

```csharp
throw Game.Fail("fail.frozen", "얼어 있어 {turns}턴 동안 움직일 수 없습니다.", ("turns", frozen.remaining));   // 기본 문장과 함께
throw Game.Fail("fail.tooFar", ("range", 3));                                                              // 표에 키가 있어야 한다
```

| 멤버 | 뜻 |
|---|---|
| `Game.Fail(key, params (string name, object value)[] args)` · `Game.Fail(key, fallback, params …)` | 기본 문장 없이 · 함께. DB ID를 값으로 넘기면 틀의 `{item}` 자리에 그 이름(`<ID>.name`) |
| `GameFailure` | `Key` · `Args` · `Fallback` · `Message`/`Text()`(지금 언어) · `new GameFailure(key, args = null, fallback = null)` |

라이브러리의 플레이어용 실패(`FailureKeys`, `const string`) — 키를 텍스트 표에 넣으면 번역된다.

| `FailureKeys` | 텍스트 키 | 값 | 기본 문장 | 던지는 곳 |
|---|---|---|---|---|
| `NotEnough` | `momoi.fail.notEnough` | `{what}` `{have}` `{need}` | "{what}이(가) 모자랍니다({have} / {need})." | `Game.Pay` · 결과 `비용 내기` |
| `ChooseExactly` | `momoi.fail.chooseExactly` | `{count}` `{picked}` | "{count}개를 골라야 합니다(고른 것 {picked}개)." | `Game.Answer` |
| `ChooseBetween` | `momoi.fail.chooseBetween` | `{min}` `{max}` `{picked}` | "{min}~{max}개를 골라야 합니다(고른 것 {picked}개)." | `Game.Answer` |
| `NotACandidate` | `momoi.fail.notACandidate` | `{item}` | "{item}은(는) 고를 수 있는 후보가 아닙니다." | `Game.Answer` |
| `ChosenTwice` | `momoi.fail.chosenTwice` | — | "같은 것을 두 번 골랐습니다." | `Game.Answer` |
| `ChoiceGone` | `momoi.fail.choiceGone` | — | "이미 답했거나 취소된 선택입니다." | `Game.Answer` |
| `NotYourChoice` | `momoi.fail.notYourChoice` | — | "다른 플레이어에게 온 선택입니다." | `Game.Answer`(멀티) |
| `RewindTooFar` | `momoi.fail.rewindTooFar` | `{steps}` `{marks}` | "{steps}지점 앞으로 되감을 수 없습니다(남은 지점 {marks}개)." | `Game.Rewind`·`RewindKey`·`RewindEntity` |
| `CannotUse` | `momoi.fail.cannotUse` | `{ability}` `{condition}` | "{ability}: 사용 조건을 만족하지 않습니다({condition})." | `Game.Use`(쓸 수 없을 때 글이 비었을 때) |

- `NotEnough`의 `{what}`: `Game.Pay(…, what: "energy.name")`·`비용 내기`의 `보일 이름`에 텍스트 키를 주면 번역된 이름, 글자면 그 글자. **비우면 "판 › battle.energy"처럼 DB 이름과 코드 경로가 플레이어에게 보인다** — 늘 이름을 준다. `{have}`·`{need}`는 이미 글자로 바꾼 숫자(소수 둘째 자리까지).
- `CannotUse`의 `{condition}`은 사용 조건의 DB 문장(한국어)이라 번역되지 않는다. 플레이어에게 보일 글은 액티브 효과·아이템마다 **쓸 수 없을 때 글**(`failText`·`Usable.failText` — 텍스트 키 `fail.fullHp` 또는 틀 글)로 정한다(그러면 `Game.Use`의 실패도 `Game.CanUse`의 이유도 그 글). 모두 같은 글이면 `{condition}`을 뺀 틀을 `momoi.fail.cannotUse`로 원문 표에.
- **프로그래머 실수**(없는 ID·잘못된 필드)는 `InvalidOperationException`("[MomoiProject] …")이다. `Game.Pay`에 없는 필드·숫자가 아닌 필드를 주면 "모자랍니다"가 아니라 "[MomoiProject] 비용: 'run'에 필드 'battle.enrgy'가 없습니다(…)." — 경로를 고친다.
- **텍스트 표**(`Modules/Text.md`): 키를 원문 표·다른 언어 표에 더한다. 원문 표에 없으면 기본 문장이 쓰이므로 다른 언어 표에만 넣어도 된다. 조사는 `{what:이}`(예: 원문 `momoi.fail.notEnough` = `{what:이} 모자랍니다({have}/{need}).`, 영어 `Not enough {what} ({have}/{need}).`).
- **화면 쪽**: `OnClick("이름", () => 행동)`(화면 버튼)과 `GameScreens.Do(() => 행동)`(월드를 눌렀을 때)은 `GameFailure`를 잡아 그 글을 알림으로 띄운다(DB › 화면 설정 '실패를 알림으로'를 끄면 경고 로그). 프로그래머 실수는 잡지 않고 던진다(콘솔에만). 연출·선택 대기 중(`GameView.Busy`)이면 보내지 않고 거짓. 다른 곳(말풍선)에 보이려면 `try { Game.Do(…) } catch (GameFailure f) { … }` — 언어 변경을 따라가려면 글자 대신 `GameFailure`를 들고 다시 그릴 때 `f.Message`. 버튼을 미리 흐리게 하려면 `Game.CanDo`(`Modules/Actions-Time.md`). 화면이 모든 `InvalidOperationException`의 `Message`를 보여 주지 않게 한다.
- 실패한 행동은 타임라인에 오류 "행동 실패, 변경 취소: … — (그때 언어의 글)"로 남는다.
- 테스트: NUnit `Assert.Throws<T>`는 정확히 그 형식만 받는다. 플레이어용 실패(`Game.Fail`·`Game.Pay`·`Game.Answer`·`Game.Use`)는 `Assert.Throws<GameFailure>`(상속까지는 `Assert.Catch<InvalidOperationException>`).

## 7. 주의할 점

- **값이 ∞·끝자리가 틀림**: DB 숫자 칸·밸런싱 값은 `double`이다(약 1e308에서 ∞, 15~16자리 넘는 정수는 부정확). 그런 값은 기준·비율만 밸런싱 값에 두고 `BigNumber`로 계산한다(`Modules/Grid-Placement.md`). 비용은 `Game.Pay`가 큰 수 그대로 낸다(할인은 `CostIntent.multiplier`).
- **뺄 목록이 안 먹음**: 요소가 항목 ID와 다르다(덱 카드 id `card3` ≠ 원본 `strike` → `run › deck[].card`).
- **드롭이 Undo·이어하기 뒤 달라짐**: 행동 밖(화면 코드)에서 `Game.Roll`을 불렀다.
