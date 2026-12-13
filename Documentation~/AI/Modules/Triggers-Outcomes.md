# 이벤트 · 트리거 · 결과

게임에서 방금 일어난 일(이벤트)을 받아 "언제"(트리거)와 "무엇을"(결과)을 잇는 공통 구조다. 로그·도전과제·액티브 효과·아이템 사용(사용 기능)·상태 효과·패시브 효과·개발 명령·프로젝트 기능이 모두 같은 두 칸을 쓴다.
이벤트를 정의·쏘기·받기, 트리거·조건 Block, 결과, `[BindTo]`를 만들 때 읽는다. 로그·도전과제 자체와 가중치 표는 `Modules/Progress-Balance.md`.

## 1. 공통 구조 — 트리거 + 결과

```
이벤트를 쏜다 ──┐
값이 바뀐다 ────┼─▶ [트리거 칸] 언제? ── 참 ─▶ [결과 칸] 무엇을? (위에서부터 차례로)
Game.Use ───────┤    잎: 이벤트 받기 · 조건 충족 · 사용 · 행동 직전 이벤트 받기        ▲
Game.Intercept ─┘    논리: && AND · || OR · ! NOT · 괄호                [BindTo(id)] 코드가 대신할 수 있다
```

- 트리거 칸 = `Trigger`(나무, 4절). 결과 칸 = `List<Outcome>`(7절). 규칙 한 줄 = `TriggerRule { when, then }`(로그의 반영 규칙, 패시브 효과의 `rules`).
- 기능마다 다른 것은 **고를 수 있는 범위(잠금)**뿐이다. 잠금은 필드의 `[TriggerSlot]`·`[OutcomeSlot]`이 정한다(6-5).

### 1-1. 기능별 잠금

| 기능 (칸) | 트리거 잎 | 결과 | `[BindTo]`가 대신하는 칸 |
|---|---|---|---|
| 로그 (`StatData.triggers` 줄) | 이벤트 받기 | 로그에 기록 하나로 고정 | 모든 반영 규칙(기록은 코드가 `Report`) |
| 도전과제 (`AchievementData.trigger`·`outcomes`) | 이벤트 받기 · 조건 충족 | 전부 | `outcomes` |
| 액티브 효과 (`AbilityData.trigger`, 기본 `사용`) | 사용 · 조건 충족 | 대상에게 효과 · 플레이어 데이터에 주기 · 코딩한 결과 | 결과 |
| 사용 기능 = 아이템 사용 (`Usable.when`, 기본 `사용`) | 사용 · 조건 충족 | 대상에게 효과 · 플레이어 데이터에 주기 · 코딩한 결과 | `then`(ID = 인스턴스 ID) |
| 상태 효과 (`StatusData.trigger`, 걸려 있는 동안) | 이벤트 받기 · 조건 충족 · 행동 직전 이벤트 | `outcomes` 전부. `onApply`·`onExpire`는 대상에게 효과 · 플레이어 데이터에 주기 · 코딩한 결과 · 이벤트 쏘기 | `outcomes`만 |
| 패시브 효과 (`PassiveData.trigger`, 발동. `rules` 줄도 같다) | 이벤트 받기 · 조건 충족 · 행동 직전 이벤트(사용은 발동 안 함). `modifierWhen`은 조건 충족만 | 전부(행동 직전 이벤트 고치기 포함) | `outcomes`만(`rules` 줄은 아님) |
| 개발 명령 (DB › 개발 › 개발 명령) | 없음(모니터 › 명령 탭 버튼) | 전부 | 결과 |
| 프로젝트 기능(퀘스트 등) | 필드의 `[TriggerSlot]` | 필드의 `[OutcomeSlot]` | 등록 코드가 `BoundOutcomes`를 볼 때만 |

- 상태 효과는 걸린 대상마다, 패시브 효과는 가진 쪽마다 결과가 돈다('놓인 것마다'면 목록의 요소마다, 목록 순서로 — 6-1).
- `AbilityData`·`StatusData`·`PassiveData`는 템플릿에서 들인 프로젝트 클래스(`Assets/MomoiProject/Code/Rules/Elements/`)라 위 잠금을 그 클래스에서 바꿀 수 있다.
- 빌려 쓰기는 패시브 효과 템플릿을, 상태 효과 Block은 상태 효과 템플릿을 들였을 때만 나온다.

### 1-2. 누가 무엇으로 만드나

- 트리거·결과 칸의 Block 더하기·빼기는 구조라 DB에서 잠겨 있다. AI가 DB 반영 스크립트(`Modules/Core.md`)로 형식(`EventTrigger`·`PlayerDataReward`·`TargetedOutcome` …)을 넣고, 개발자는 문장 안의 값(숫자·고르는 값·참조)만 바꾼다.
- 만드는 순서: ① DB Block 조합 → ② 재사용 Block 추가(조건·결과·효과·대상) → ③ 그 항목 전용 `[BindTo]`(8절) → ④ 중간층(규칙 함수·행동 직전 이벤트) 확장.
- 매번 일어나는 게임 규칙("모든 처치에 경험치")은 그 행동 코드에 바로 쓴다. 트리거·결과는 데이터로 고르고 바꿀 단위(도전과제·퀘스트·아이템·액티브 효과)에 쓴다.
- **핵심 동사의 값**(규칙 함수가 행동 직전 이벤트를 거쳐 바꾸는 값 — 피해·회복·호감도·획득 …)은 '플레이어 데이터에 주기'·'필드 바꾸기'로 바로 고치지 않는다(기믹 — 두 배·막기·반응 — 이 붙지 않는다). 그 규칙 함수를 부르는 코딩한 결과(7-8)나 `[BindTo]`를 만든다.

## 2. 핵심 규칙

- [필수] 플레이어 데이터를 바꾸는 받는 쪽(로그·트리거 결과)이 있는 이벤트는 **행동 안에서** 쏜다. 행동 밖에서 쏘면 그 변화는 Undo되지 않는다(도전과제 결과처럼 행동 밖에서 쏘는 정해진 흐름은 그대로다).
- 연출·UI는 `SubscribeAfterAction`, 규칙은 `Subscribe`로 받는다(3-3). 멀티 게임에서는 [필수](4블록 규칙, `Modules/Multiplayer.md`).
- [필수] 조건 Block은 읽기만 한다(`Check()`·`Evaluate`에서 값을 바꾸지 않는다). 행동 밖에서도 평가되고 평가 횟수·순서는 보장되지 않는다.
- [필수] 한 ID에 `[BindTo]` 코드를 둘 이상 붙이지 않는다(모두 돌고 순서가 정해지지 않는다). 한 함수로 합친다.

## 3. 이벤트

### 3-1. 정의

```csharp
[GameEvent("유닛 처치")]                  // 인자 = 표시 이름(생략하면 클래스 이름). class·struct 모두. 기반 클래스 없음
public class UnitKilled : IDescribable   // IDescribable은 선택
{
    public string killerId, victimId;     // 객체 대신 id
    public int exp, combo;
    public List<string> tags = new List<string>();
    public bool IsBoss => tags.Contains("boss");                       // 읽기 속성도 조건·반영할 값에 쓴다
    public string Describe() => $"{killerId}이(가) {victimId} 처치";   // Journal 문장. 없으면 "표시 이름 (필드=값, …)"
}
```

- 두는 곳 `Assets/MomoiProject/Code/Rules/Events/Events.cs`. 이름은 과거형(`TurnEnded`). 다른 기능이 반응할 만한 일(처치·획득·턴 끝·판 끝)은 모두 이벤트로 쏜다.
- 에디터·조건이 읽는 것은 public 필드와 읽을 수 있는 public 속성(인덱서 제외)이다. 조건·기록에 쓸 값은 이벤트 필드로 둔다. 객체 대신 **id**를 넣는다(이벤트 필드에는 행동처럼 id 변환이 없다).
- 모니터의 이벤트 호출·**트리거로 달성**이 쏘려면 매개변수 없는 생성자가 있어야 한다(구조체는 늘 된다).
- 멀티: `[GameEvent("…", ServerOnly = true)]`는 클라이언트에 보내지 않는다. 숨길 이벤트는 `IOwnedEvent`(`int Owner` — 그 플레이어에게만, 0이면 모두).

### 3-2. 쏘기

- `session.Events.Publish<T>(evt)` — 그 자리에서 받는 쪽을 모두 부른 뒤 돌아온다(대기열 없음 — 다음 줄에서 로그는 이미 올라 있다). `null`이면 `ArgumentNullException`. 버스는 Block·행동 안 `Game.Events`, 씬 코드 `GBibleRuntime.Game.Events`.
- `PublishObject(object)` — 형식을 실행 중에만 알 때. 받는 쪽은 실제 형식으로 고른다.
- `session.SimulateEvents(이벤트들, 이유)` — 행동 하나 안에서 차례로 쏜다(Undo 가능, 모니터 이벤트 호출과 같은 길).

### 3-3. 받기 — `SubscribeAfterAction`(연출) · `Subscribe`(규칙)

| | `SubscribeAfterAction<T>(Action<T>)` | `Subscribe<T>(Action<T>)` |
|---|---|---|
| 받는 때 | 행동 안 이벤트: 바깥 행동이 **성공한 뒤** 쏜 순서대로. 행동 밖: 바로 | 쏜 자리에서 바로(행동 안일 수 있다) |
| 실패한 행동의 이벤트 | 오지 않는다 | 이미 받았다(값은 취소, 연출은 나감) |
| 받는 함수가 던지면 | 기록만, 다른 받는 쪽은 계속 | 행동 안: **그 행동 전체가 실패·취소**. 행동 밖: 기록만 |
| 쓰는 곳 | 화면 연출·UI | 규칙(값을 바꾸는 쪽) |

```csharp
IDisposable _onKill;
void OnEnable()  => _onKill = GBibleRuntime.Game.Events.SubscribeAfterAction<UnitKilled>(e => PlayHitEffect(e.victimId));
void OnDisable() => _onKill?.Dispose();   // 씬 오브젝트는 꼭 Dispose(세션은 씬보다 오래 산다)
```

- `T`와 **정확히 같은 형식**만 받는다(상속한 `BossKilled`는 `<UnitKilled>`로 오지 않는다 — 이벤트 받기 트리거도 같다). 종류는 상속 대신 필드(`tags`·`kind`)로 나눈다.
- 행동 안 이벤트를 받는 쪽(`Subscribe`, 트리거·로그·상태 효과·패시브 효과의 결과)이 던지면 그 행동이 모두 되돌아가고 예외(`GameFailure` 포함)가 `Do`를 부른 쪽으로 간다. 이벤트 예약(`Game.ScheduleOn`)만은 그 예약이 바꾼 것만 되돌린다(`Modules/Statuses-Choices.md`). 그 밖의 예외는 Journal "구독자 오류 (클래스.함수): …"(출처 `Events`).
- `Dispose()`는 그 순간부터다: 먼저 받은 쪽이 Dispose하면(화면 닫음) 뒤의 그 받는 쪽은 지금 것도 모아 둔 것도 받지 않는다.
- 한 행동의 이벤트 여럿은 한꺼번에 온다. 시간 간격을 두려면 큐에 넣고 `Update`에서 하나씩 꺼낸다. 대기열·`Actions.Executed`·안쪽 행동 거르기를 직접 쓰지 않는다.
- 그 밖: `SubscribeAll(Action<object>)`(모든 이벤트 — 디버그·중계·리플레이, 트리거 감시도 이것) · `event Published`(`SubscribeAfterAction`과 같은 차례로 이벤트마다 한 번 — 멀티 서버가 보낼 이벤트를 모은다) · `SubscriberCount(Type)` · `EventBus.DisplayNameOf(Type)` · `EventBus.Describe(object)`.

### 3-4. 기본 제공 이벤트

| 형식 | 표시 이름 | 필드 | 쏘는 때 |
|---|---|---|---|
| `AchievementUnlocked` | 도전과제 달성 | `Id`, `DisplayName` | 달성 순간(보상 실행 뒤) |
| `AbilityUsed` | 액티브 효과 사용 | `Ability`, `User`, `Targets`(id), `Times`, `TargetCount` | `Game.Use`가 끝날 때 |
| `StatusApplied` | 상태 효과 걸림 | `holder`, `status`, `stacks`, `source`, `by` | 처음·다시 걸 때(다시 걸기 '무시'면 안 쏜다) |
| `StatusEnded` | 상태 효과 끝남 | `holder`, `status`, `expired` | 끝날 때(보정 떼기 → 끝날 때 결과 → 이 이벤트). 가진 쪽이 사라져 정리될 때는 안 쏜다 |
| `ChoiceRequested` | 선택 요구 | `choice`, `prompt`, `player` | 선택 대기를 요구한 순간 |
| `StoryNodeEntered` | 스토리 지도의 노드에 들어섬 | `player`, `map`, `node`, `kind`, `target` | 선택 기능 '다이얼로그'를 켰을 때 — 지도가 노드에 들어선 순간 |
| `StoryEnded` | 이야기가 엔딩에 닿음 | `player`, `map`, `ending` | 선택 기능 '다이얼로그'를 켰을 때 |

상태 효과 아이콘 줄은 이벤트가 아니라 데이터(`Game.Statuses`)를 보고 그린다. `StatusApplied`·`StatusEnded`는 걸림·끝남 연출에만 쓴다.

### 3-5. 에디터에서

- **DB › 이벤트** 탭은 `[GameEvent]` 클래스를 폴더별로 보인다(읽기 전용). 플러그인·패키지 폴더의 이벤트는 빠진다 — 보이지 않으면 `ProjectSettings/MomoiProject/ProjectCode.json`에 폴더·네임스페이스를 더한다(AI).
- **모니터 › 이벤트**("이벤트 호출")로 값을 채워 횟수만큼 쏜다. 행동 하나("[테스트] … — 모니터 이벤트 호출")로 기록되고 Undo된다(도전과제 달성·보상은 남는다). 버튼으로 두려면 개발 명령의 결과에 **이벤트 쏘기**(7-6).
- **모니터 › 타임라인**에서 이벤트 줄을 펼치면 원인이 된 변화(로그 증가 → 달성 → 보상)가 이어진다.

## 4. 트리거

### 4-1. 잎과 논리

| | 표시 이름 | 코드 형식(필드) | 참인 때 |
|---|---|---|---|
| 잎 | 이벤트 받기 | `EventTrigger`(`eventType` = 형식 전체 이름, `filter`) | 그 이벤트를 받은 순간 + 값 조건 참 |
| 잎 | 조건 충족 | `ConditionTrigger`(`condition`) | 그 순간 조건 Block이 참 |
| 잎 | 사용 | `UseTrigger` | `Game.Use`로 쓰는 순간 |
| 잎 | 행동 직전 이벤트 받기 | `InterceptTrigger`(`filter`, `order` 작을수록 먼저) | 그 행동 직전 이벤트가 `Game.Intercept`를 지나는 순간 + 조건 참 |
| 논리 | `&& AND` | `AllTrigger`(`triggers`) | **같은 순간에** 모두 참 |
| 논리 | `\|\| OR` | `AnyTrigger`(`triggers`) | 하나가 참(먼저 참이 되는 쪽에서 발동) |
| 논리 | `! NOT` | `NotTrigger`(`trigger`) | 안의 것이 거짓 |

**순간의 규칙** — 순간 = 이벤트를 받은 순간 · 값이 바뀐 순간 · 쓰는 순간 · 행동 직전 이벤트가 지나는 순간.

- 이벤트 받기는 그 이벤트를 받은 순간에만 참이다. 조건 충족은 검사하는 순간의 값으로 본다.
- `보스 처치 받기 AND 골드 100 이상` = 골드가 100 이상인 상태에서 보스 처치를 받은 순간. 나중에 골드가 100이 되어도 그 순간엔 이벤트가 없어 발동하지 않는다.
- 서로 다른 이벤트 받기 둘의 AND는 영원히 발동하지 않는다. 둘 다 일어난 뒤를 원하면 각각 로그로 세고 `비교` 둘을 AND. `NOT` 안의 이벤트 받기·사용은 뜻이 흐려진다. 둘 다 검증이 경고한다.
- 조건만으로 된 트리거는 참이 되는 순간 발동한다. 등록할 때 이미 참인 것은 값이 바뀌거나 `Watcher.EvaluateAll()`을 부를 때 발동한다(`Modules/Custom-Features.md` 6-4). 반복하는 것(로그·상태 효과·패시브 효과, `repeat: true`)은 거짓이 되었다가 다시 참이 될 때 또 발동한다(참인 동안 계속 발동하지 않는다).
- 반복이 아닌 것(도전과제)이 행동 안에서 발동하면 그 행동이 성공해야 굳는다. 실패·미리보기(`Preview`·`CanDo`)면 감시가 남는다.
- 행동 직전 이벤트 받기 AND 조건 충족 = "그 상태일 때만 고친다"(결과 `행동 직전 이벤트 고치기`). 행동 직전 이벤트(`[Intent]` 클래스 — 프로젝트 것과 기본 `사용`·`비용 지불`·`상태 효과 걸기`·`확률`·`효과 배율`)의 코드는 `Modules/Stats-Abilities.md`.
- AND가 OR보다 먼저 묶인다(`A OR B AND C` = `A OR (B AND C)`). AND는 앞에서부터 보다가 거짓이면 멈춘다.
- DB 상세 위 요약에 "트리거 …"(로그는 "반영 …")가 자연어로, **Alt**를 누르면 코드 형태(`on 유닛 처치 where combo >= 10 && …`)로 보인다. 검증 오류는 빌드를 막는다.

### 4-2. 기본 조건 Block

| 표시 이름 | 코드 형식 | 문장 | 뜻 |
|---|---|---|---|
| 비교 | `StatCompareCondition`(`stat`·`op`·`value`) | `{stat} {op} {value}` | 로그 값 비교 |
| 플레이어 데이터 검사 | `PlayerDataCondition`(`key`·`filter`) | 데이터 + 값 조건 | 숫자·글자 하나인 값(골드)은 필드를 비워 값 전체 |
| 도전과제 달성 | `AchievementUnlockedCondition` | `{achievement} 달성` | 다른 도전과제 달성 여부 |
| 상태 효과 검사 | `StatusCondition` | `{who}의 {status} {op} {stacks}` | 사용자(가진 쪽)·이벤트의 개체에 걸린 중첩(없으면 0). `status`를 비우고 `kind`면 그 종류가 몇 가지. 쿨다운 = `사용자의 쿨다운 <= 0` |
| 확률 | `ChanceCondition`(`percent`·`stream`) | `{percent}% 확률` | 4-3 |
| 자리 검사 | `PlaceCondition` | `{spot}` | 4-4 |
| 사용자 필드 검사 | `UserFieldCondition`(`path`·`op`·`value`) | `사용자의 {path} {op} {value}` | 4-4 |
| (프로젝트 조건) | `SimpleCondition` 상속 | `[BlockInfo]` 문장 | 5절 |

### 4-3. 확률 — 굴리는 때

`percent`(확률(%)) 기본 25, 0 초과 100 이하. `stream`(난수 흐름) 비우면 `chance` — 다른 뽑기와 섞이지 않게 하려면 이름을 따로.

| 순간 | 결과 |
|---|---|
| 행동 안에서 이벤트·행동 직전 이벤트를 받는 순간 · 쓰는 순간(`Game.Use`·`TryUse`) | 굴린다 |
| 미리 보기(`Game.CanUse`, 버튼 흐리게) | 굴리지 않고 **참** |
| 값이 바뀌어 다시 보는 순간(이벤트 없는 조건 충족) | **거짓** — `확률`만으로 된 트리거는 발동하지 않는다 |
| 행동 밖 | 굴리지 않고 **거짓** |

- 이벤트 받기·행동 직전 이벤트 받기·사용과 AND로 묶고 **식의 맨 뒤에** 둔다(앞 조건이 맞을 때만 굴린다). 가진 쪽마다 검사하는 상태 효과·패시브 효과는 가진 쪽마다 따로 굴린다.
- 행동 직전 이벤트 `확률`을 거친다(`Game.Chance`와 같은 길, `sourceId` = 이 트리거를 가진 항목 ID, `userId` = 사용자). 난수는 한 번만 굴리고 Undo 뒤 다시 해도 같다.
- 사용 조건에 두면 `Game.Use`는 굴려서 거짓이면 실패를 던진다(행동 취소). 되는 것만 쓰려면 `Game.TryUse`(거짓을 돌려주고 한 번만 굴린다). 그래서 `CanUse`가 참이어도 `Use`가 실패할 수 있다.
- 코드: `Game.Chance(0.25, "loot", source: c.Owner, user: c.User)`(행동 안).

### 4-4. 자리 검사 · 사용자 필드 검사

**자리 검사** — 목록 하나(`List<T>`)를 칸으로 보고 누가 어느 자리에 있는지 본다.

- 칸: `who`(`사용자(가진 쪽)` 기본 / `이벤트의 개체` + `eventField`) · `list`(`run › jokers`) · `columns`(한 줄은 0, 격자는 열 수) · `spot` · `index` · `not`(아닐 때 참).
- 칸 번호 = 목록 위치(0부터), 빈 칸 = `null`, 격자는 번호 ÷ 열 수, "위" = 앞 줄, 마지막 줄은 덜 차도 된다. 누구는 같은 객체 또는 같은 id인 칸으로 찾는다.
- `spot`: 맨 위·맨 아래 줄 · 맨 왼쪽·맨 오른쪽 열 · 가장자리 · 안쪽 · 목록 맨 처음·맨 끝 · 같은 줄 맨 앞 · 양옆이 빈 칸 · 같은 줄에 혼자 · n번째 칸 · 같은 열 맨 앞 · 같은 열에 혼자(열 우선 보드의 레인).
- **목록에서 찾지 못하면 거짓이다**(`not`을 켜도). 옆 칸 개체를 **고르는** 것은 대상 Block `자리로 고르기`.

**사용자 필드 검사** — **지금 순간의 사용자**(`Context.User`: 쓰는 쪽 / 가진 쪽 / '놓인 것마다'면 그 조각)의 필드를 비교한다. 사용자가 없는 곳(도전과제·로그)에서는 거짓.

- `path`(`counter`, `stats.kills`) · `op`(`FieldOp`, 기본 `AtLeast`) · `value`(값 틀 가능, 7-5).
- 저장된 값을 본다(스탯 보정은 안 더한다 — 보정까지는 프로젝트 조건에서 `Game.Attribute`).
- 사용 조건("마나 3 이상")·패시브 효과의 `rules`(쌓았다가 쓰는 카운터)·`modifierWhen`에 둔다.

### 4-5. 값 조건과 필드 경로

코드: `FieldFilter`(`path`·`op`·`value`) · `ElementFilter`(`path`·`mode`·`count`·`filter`) · `AllFilter`/`AnyFilter`(`filters`) · `NotFilter`(`filter`).

| 경로 | 뜻 |
|---|---|
| `level` · `weapon.power` | 필드 · 중첩 클래스의 필드 |
| `tags` | 컬렉션 자체(포함·개수·비어 있음) |
| `items[].level` | 각 요소의 필드(딕셔너리를 `[]`로 펼치면 **값들**) |
| `materials[book]` | 딕셔너리의 키 하나 |
| `units[hero].hp` | 목록에서 `id`가 `hero`인 첫 요소(글자 목록이면 그 글자와 같은 요소) |
| `buildings[template=lens]` | 필드 `template`이 `lens`인 요소 **모두**(거르기) |
| (빈 경로) | 뿌리 값 자체 |

- `[키]`는 키 형식(숫자·enum·bool)으로 바꿔 찾는다(`flags[true]`). `[ ]` 안의 점은 나누지 않는다(`flags[forest.chest3]`). 글자 목록의 `relics[anchor]` + `비어 있지 않음` = "가지고 있나".
- **없는 키는 0이 아니라 비어 있음이다**(읽는 곳): 비교는 거짓, `비어 있음`은 참. "없거나 0" = `비어 있음` OR `이하 0`. 쓰는 곳(`Game.Pay`·`플레이어 데이터에 주기`)은 없는 키를 0에서 시작한다.
- `[필드=값]`(거르기)은 **읽는 곳에만**(조건·binding-path·가중치 표의 뺄 목록·단계 필드·대상 Block·패시브 효과의 보정 받을 대상 — "렌즈 건물마다 +10%"). 값은 '같음' 규칙(`3` = `3.0`, `true`·`참`, enum 이름).
- **쓰는 곳**은 마지막 마디의 `[키]`가 딕셔너리일 때만(없던 키면 생긴다). 목록 요소는 필드까지 적는다(`units[hero].hp`).
- DB의 필드 고르기 창은 `[]`까지만 만든다. `[키]`는 코드·binding-path에 글자로 적는다. `[키]`를 컬렉션이 아닌 필드에 쓰면 검증 오류.

| 경로 끝 형식 | 비교(화면 / `FieldOp`) |
|---|---|
| 숫자 | 이상 `AtLeast` · 이하 `AtMost` · 초과 `Greater` · 미만 `Less` · 일치 `Equal` · 아님 `NotEqual` |
| 글자 | 일치 · 아님 · 비어 있음 `IsEmpty` · 비어 있지 않음 `IsNotEmpty` |
| 참/거짓 · enum | 참 `IsTrue` · 거짓 `IsFalse` / 일치 · 아님 |
| 컬렉션 | 포함 `Contains` · 미포함 `NotContains` · 개수 이상·이하·일치 `CountAtLeast`·`CountAtMost`·`CountEqual` · 비어 있음 · 비어 있지 않음 |
| 그 밖의 클래스 | 비어 있음 · 비어 있지 않음 |

- `[]` 경로가 여러 값을 내면: 이상·이하·초과·미만·일치·포함·참·거짓은 **하나라도**, 아님·미포함은 **모두**, 개수·비어 있음은 전체 기준. "N개 이상이 만족"은 `ElementFilter`(`mode` `any`·`all`(항목이 없으면 참)·`none`·`count >=`/`<=`/`==`).
- 숫자 비교는 아주 작은 차이(1e-9, 1000을 넘으면 그 크기의 1e-12배)를 같다고 본다(`FieldOps.Near`). float 필드는 적힌 소수 그대로 비교한다.
- `FieldFilter.value`는 언제나 글자다(`"10"`).

```csharp
var boss10 = new EventTrigger { eventType = typeof(UnitKilled).FullName,
    filter = new AllFilter { filters = { new FieldFilter { path = "tags", op = FieldOp.Contains, value = "boss" },
                                         new FieldFilter { path = "combo", op = FieldOp.AtLeast, value = "10" } } } };
var twoLegendaries = new ConditionTrigger { condition = new PlayerDataCondition { key = "party",
    filter = new ElementFilter { path = "gear", mode = ElementMode.CountAtLeast, count = 2,
        filter = new FieldFilter { path = "grade", op = FieldOp.Equal, value = "legendary" } } } };
```

## 5. 코드로 쓰는 조건 Block — 계약

### 5-1. `SimpleCondition` — 기본형

```csharp
[Serializable, BlockInfo("아군 하수인 수", Category = "전투",
    Description = "살아 있는 아군 하수인 수를 봅니다.", Sentence = "아군 하수인 {count}명 이상")]
public class AllyCountAtLeast : SimpleCondition
{
    [FieldLabel("기준 수")] public int count = 3;   // 항목마다 바꾸는 칸 → 문장에 드러낸다
    protected override bool Check() => Game.All<Unit>().Count(u => u.team == "ally" && u.hp > 0) >= count;
}
```

| 계약 | 필수 | 내용 |
|---|---|---|
| `[Serializable]` | 예 | Block은 DB 에셋에 저장된다 |
| `[BlockInfo("표시 이름")]` | 예 | `+ 블럭` 목록의 이름 |
| `Description` | 예 | 목록·툴팁 설명(개발자가 목록에서 읽는다) |
| `Sentence` | 바꿀 칸이 있으면 예 | 한 줄 문장. `{필드이름}`이 누르면 바뀌는 칸 |
| `Category` | — | 목록 분류(트리거 칸에서는 "조건 충족 · 분류") |
| public 필드 + `[FieldLabel]` | — | 에디터 칸(항목마다 다름) |
| `protected override bool Check()` | 예 | 판정. 값을 바꾸지 않는다 |

- `Game` = 지금 세션의 `GameApi`. `Context` = 지금 순간(5-3, 트리거 밖이면 `null`).
- 무엇을 보는지 선언하지 않는다. 평가할 때 **실제로 읽은 플레이어 데이터**를 시스템이 기록해 그 값이 바뀌면 다시 평가한다(5-4).
- 값이 바뀌어 다시 평가되는 순간에는 `Context.Event`가 `null`이다. 이벤트를 보는 조건(`Context?.Event is UnitKilled e && …`)은 이벤트 받기와 AND로 묶는다. 사용 조건은 `Context?.User`를 본다.

### 5-2. `Condition` — 전부 직접 쓰는 형태

읽은 값으로 감시할 수 없을 때(시간만 흘러도 바뀌는 조건)만 쓴다.

```csharp
[Serializable, BlockInfo("플레이 시간", Category = "시간", Description = "플레이 시간이 기준 이상인지 봅니다.", Sentence = "{seconds}초 이상 플레이")]
public class PlayedSeconds : Condition
{
    public double seconds = 600;
    public override bool Evaluate(GameSession session) => session.Clock.Time >= seconds;
    public override void CollectDependencies(ICollection<string> keys) { }   // 보는 플레이어 데이터 없음
    public override double PollInterval => 1;                                // 그래서 1초마다
    public override string Describe(INameResolver names) => $"플레이 {seconds}초 이상";
}
```

| 멤버 | 필수 | 뜻 |
|---|---|---|
| `bool Evaluate(GameSession)` | 예 | 판정(읽기만) |
| `void CollectDependencies(ICollection<string> keys)` | 예 | 보는 키를 직접 넣는다(로그 `PlayerDataKeys.Stat(id)`, 도전과제 `PlayerDataKeys.Achievement(id)`) |
| `double PollInterval` | 조건부 | 시간 기반이면 0보다 크게(초) |
| `string Describe(INameResolver)` | 예 | 코드 형태 문장(Alt) |
| `Natural` · `Explain` · `TryGetProgress` · `Validate(IValidationContext)` | 아니오 | 자연어 문장 · 마우스 설명 · 진행도(37 / 100) · 검증(`context.Error`는 빌드를 막고 `Warning`은 표시만) |

- **넣은 키가 하나 이상이거나 `PollInterval` > 0, 둘 중 하나는 꼭 있어야 한다.** 둘 다 없으면 영원히 다시 평가되지 않고, DB 검증이 "조건이 아무 값도 관찰하지 않아 발동할 수 없습니다(블록 계약 위반)." 오류를 띄운다.
- 플레이어 데이터 밖(MonoBehaviour 필드·static·`UnityEngine.Time`)은 감시되지 않는다. 감시할 값은 플레이어 데이터에 두거나 `PollInterval`을 쓴다.

### 5-3. `TriggerContext` — 순간 정보(조건·결과·`[BindTo]`가 읽는다)

| 멤버 | 뜻 |
|---|---|
| `Session` · `Game` | 세션 · `Session.Game` |
| `Owner` | 이 트리거·결과를 가진 항목 ID |
| `Event` | 받은 이벤트(행동 직전 이벤트 순간이면 그것). 조건 충족으로 발동하면 `null` |
| `IsIntercept` · `IsUse` | 행동 직전 이벤트 순간(`Event`를 고치면 일에 반영) · 사용하는 순간 |
| `IsCheck` | 미리 보기(`Game.CanUse`). 난수를 쓰는 프로젝트 조건은 이때 굴리지 않는다 |
| `IsBorrowed` | 다른 조각의 패시브 효과를 빌려 쓰는 순간(이때 `User`는 원본 조각) |
| `User` | 사용자. 상태 효과·패시브 효과는 검사 중인 가진 쪽('놓인 것마다'면 그 조각) |
| `Picked` | 고른 대상들(없으면 빈 리스트). 가진 쪽마다 검사하면 그 가진 쪽 하나 |
| `Power` | 효과 배율(기본 1, 7-4) |

### 5-4. 자동 다시 평가 — `ConditionWatcher`

조건 충족 잎은 `session.Triggers.Watcher`가 감시한다.

1. 등록할 때 한 번 평가하며 읽은 키를 모은다(+ `CollectDependencies` 키). 그 키의 값이 바뀐 조건만 "다시 볼 것"으로 표시한다(매 프레임 전부 훑지 않는다).
2. **Flush** 때 표시된 조건을 평가한다. Flush = 행동(`Game.Do`·`Game.Use`)이 끝날 때 · Undo 뒤 · 판을 불러온 뒤 · 런타임의 매 프레임 끝. 평가할 때마다 읽은 키를 다시 모은다. 던진 조건도 그때까지 읽은 키로 감시한다(Journal "조건 평가 오류 (…)").
3. 조건 충족 → 결과 → 값 변화 → 다른 조건 충족은 더 바뀌지 않을 때까지 반복한다. 16회를 넘으면 "조건 연쇄 평가가 16회를 넘었습니다. 순환 참조를 확인하세요." 경고 후 멈춘다.
4. 새 키가 정의되면(처음 쓸 때 생기는 `$statuses`·`$world`·`$modifiers`·`$schedule` … 와 나중에 정의한 플레이어 데이터) 다음 Flush에서 다시 평가한다. 그래서 `Game.HasStatus`·`Game.WorldFlag`를 읽는 조건도 처음 거는·여는 행동 뒤에 평가된다.
5. 행동 밖 Flush에서 발동한 결과가 던지면 Journal "조건 충족 처리 오류 (…): …"를 남기고 계속한다(`Game.Do`는 던지지 않는다). 행동 안 Flush면 그 행동이 실패한다.

Unity 밖(서버·테스트)에는 프레임 끝 Flush가 없다. `Data.Set`으로 값을 직접 바꾼 뒤에는 `session.Triggers.Flush()`(= `session.Achievements.Flush()`)를 부른다. 행동으로 바꾸면 자동이다.

## 6. 실행 규칙 — `session.Triggers`

### 6-1. 같은 순간에 여러 트리거가 걸렸을 때

- 조건 충족 잎이 **없는** 트리거(로그 기록 등)를 먼저, **있는** 트리거(도전과제 등)를 나중에 검사한다. 그래서 `유닛 처치 받기 AND 처치 수 >= 10`은 같은 처치로 막 오른 처치 수를 본다(10번째 처치 순간에 발동).
- 두 묶음 안에서는 **등록 순서**다(DB 항목 등록 순서, 코드면 `Register` 순서). 패시브 효과의 `rules` 줄은 본 발동 다음에 위 줄부터 등록된다.
- **예외 — '놓인 것마다'(`perElement`) 패시브 효과는 목록 순서다.** 같은 목록(`ownerKey`·`ownerPath`)을 보는 것끼리는 **자리 순서대로 섞여** 발동한다(조커 칸이면 왼쪽부터 — `Modules/Custom-Features.md` 2-3). 묶음은 첫 패시브 효과의 차례에 한꺼번에 돌고, 앞 칸이 목록에서 뺀 요소는 발동하지 않는다. 행동 직전 이벤트는 `order`가 먼저, 같은 `order` 안에서 목록 순서.

### 6-2. 사슬 한도

결과가 이벤트를 쏘고 그 이벤트가 다시 트리거를 발동하는 사슬은 깊이 16(`TriggerSystem.MaxDepth`)에서 끊긴다(행동 직전 이벤트 사슬도 같이 센다). Journal 경고 "트리거 사슬이 16단계를 넘어 끊었습니다(…). 결과가 자기 트리거의 이벤트를 다시 쏘는지 확인하세요." 예외는 던지지 않는다.

### 6-3. 진행도

`Trigger.TryGetProgress(session, out current, out target)`: `AND`는 가장 덜 된 조건, `OR`는 가장 많이 된 조건. 이벤트·사용 잎은 없다. `비교`는 `>=`·`>`이고 기준값이 0보다 클 때만 낸다.

### 6-4. `TriggerSystem` API

| 멤버 | 뜻 |
|---|---|
| `Register(owner, when, repeat, fire, holders = null, orderedHolders = null, orderGroup = null, item = null)` | 감시 시작. 발동하면 `fire(TriggerContext)`(결과 실행은 `RunOutcomes`로). `repeat`가 아니면 한 번 뒤 그만둔다. `holders`면 객체마다 `User`로 두고 따로 검사해 참인 것마다 `fire`. `orderedHolders`(가진 쪽·자리) + `orderGroup`은 '놓인 것마다' 순서. `item` = 컨텍스트 `Owner`로 보일 ID(`passive:<ID>` → `<ID>`) |
| `Unregister(owner)` · `IsRegistered(owner)` · `Touch(owner)` | 그만두기 · 감시 중인지 · 다음 Flush에서 다시 평가(이미 참이면 그때 발동) |
| `RunOutcomes(outcomes, context, source)` | 결과를 차례로 실행(`source` = Journal 출처) |
| `CanUse(owner, when, user, picked, out context, checkOnly = false)` | 사용 순간으로 검사. `checkOnly`면 미리 보기(확률 안 굴림 — `Game.CanUse`) |
| `Test(trigger, context)` · `Intercept<T>(intent)` | 그 순간으로 검사 · 행동 직전 이벤트 통과(= `Game.Intercept`) |
| `Current` · `Watcher` · `Flush()` · `MaxDepth` | 지금 순간(밖에서는 `null`) · 감시기 · 다시 평가 · 16 |

```csharp
// 골드가 500 이상이 될 때마다 상점 알림. fire 안에서 값을 바꾸려면 RunOutcomes를 거친다
session.Triggers.Register("shopHint",
    new ConditionTrigger { condition = new PlayerDataCondition { key = "party", filter = new FieldFilter { path = "gold", op = FieldOp.AtLeast, value = "500" } } },
    repeat: true, fire: moment => ShopHintUI.Show());
```

### 6-5. 칸 표시 `[TriggerSlot]` · `[OutcomeSlot]`

```csharp
[SerializeReference, TriggerSlot(TriggerKinds.Event | TriggerKinds.Condition)] public Trigger trigger;
[SerializeReference, OutcomeSlot(OutcomeKinds.All)] public List<Outcome> outcomes = new List<Outcome>();
[TriggerSlot(TriggerKinds.Event), OutcomeSlot(OutcomeKinds.Record, Fixed = true)] public List<TriggerRule> rules = new List<TriggerRule>();
```

- `TriggerKinds`: `Event` · `Condition` · `Use` · `Intercept` · `All`(`|`로). `OutcomeKinds`: `Record` · `PlayerData` · `Coded` · `Targeted` · `Event` · `Intent` · `All`.
- `Fixed = true`: 그 종류 하나로 고정(비면 자동으로 하나, 추가·삭제 없음). `BindTo = false`(기본 참): `[BindTo]`가 있어도 이 칸을 잠그지 않는다(8-4).
- `List<TriggerRule>`에 붙이면 줄마다의 `when`·`then`에 적용된다. 표시가 없는 칸은 전부 허락한다.
- `Trigger`·`Outcome`을 담는 필드에는 `[SerializeReference]`가 필요하다(`TriggerRule`의 `when`·`then`은 이미 붙어 있다).
- 검증(DB 저장·빌드): 잠금 밖 종류("이 칸에서는 '…' 트리거를 쓸 수 없습니다"), 고정 칸 개수, 값을 관찰하지 않는 조건, 플레이어 데이터 경로.

## 7. 결과

### 7-1. 종류

| 종류(화면 이름) | 코드 형식 | `OutcomeKinds` | 어디 |
|---|---|---|---|
| 로그에 기록 | `RecordOutcome`(`stat`·`field`·`multiplier`) | `Record` | `Modules/Progress-Balance.md` 2절 |
| 플레이어 데이터에 주기 | `PlayerDataReward` | `PlayerData` | 7-2 |
| 비용 내기 | `PayOutcome` | `PlayerData` | 7-7 |
| 가중치 표에서 주기 · 고르기 | `RollTableOutcome` · `ChooseFromTableOutcome` | `PlayerData` | `Modules/Progress-Balance.md` 5절 |
| 대상에게 효과 | `TargetedOutcome` | `Targeted` | 7-4 |
| 선택 요구 | `ChoiceOutcome` | `Targeted` | 7-7 |
| 빌려 쓰기 | `BorrowOutcome` | `Targeted` | 7-7 |
| 이벤트 쏘기 | `PublishEventOutcome` | `Event` | 7-6 |
| 행동 직전 이벤트 고치기 | `ModifyIntentOutcome` | `Intent` | 7-7 |
| 코딩한 결과 | `Reward` 상속 | `Coded` | 7-8 |

- 위에서부터 차례로 실행된다. 로그에 기록을 뺀 결과는 Journal에 "결과: (요약)"을 남긴다.
- 결과 안에서 꺼낸 플레이어 데이터 객체를 그냥 고쳐도 기록된다(Undo·저장·전파). 행동 안에서 발동했으면 그 행동의 Undo 단위다. 단 **도전과제의 결과는 Undo 이력에 넣지 않는다**.
- 결과 안에서 `Game.Do`를 부르면 행동 안이면 그 행동의 일부, 행동 밖(프레임 끝의 도전과제 달성)이면 새 행동이 된다.

### 7-2. 플레이어 데이터에 주기 — `PlayerDataReward`

| 필드 형식 | 실행 |
|---|---|
| 숫자 | 지금 값 + `amount`(정수면 반올림). `value`에 숫자를 적으면 **그 값으로 정한다**("천장 89로" — DB 줄에는 증감 칸만 보이므로 AI가 반영 스크립트에서 넣는다) |
| 글자 · 참거짓 · enum | `value`로 정한다 |
| 클래스 | 인스턴스(`value` = 인스턴스 ID)의 **깊은 사본**으로(원본은 안 바뀐다) |
| 리스트 · 배열 · 컬렉션 | `items`를 끝에 넣는다(숫자 요소도 증감이 아니라 넣는다. 배열은 새 배열, `HashSet`은 없던 것만) |
| 딕셔너리 | `keys`·`items` 쌍. 숫자 값은 더한다(없던 키는 0에서), 그 밖은 덮어쓴다 |

```csharp
new PlayerDataReward { key = "party", path = "gold", amount = 100 };
new PlayerDataReward { key = "party", path = "gear", items = { "sword" } };                     // 인스턴스 사본 넣기
new PlayerDataReward { key = "party", path = "materials[iron]", amount = 3 };                  // 키 하나(없던 키면 0에서)
new PlayerDataReward { key = "battle", path = "units[hero].hp", amount = 5 };                  // 목록에서 id로 고른 요소
```

- DB에서 고를 수 있는 필드는 값 자체 + 클래스 안 세 단계까지다. 리스트 **안쪽**(`gear[].power`)은 안 된다 → 대상 Block + 효과 Block(숫자 하나면 `필드 바꾸기`). 에셋 참조·컬렉션의 컬렉션·구조체 값은 줄 수 없다.
- 실행 중 문제(없는 데이터·인스턴스, 읽을 수 없는 값, `int`에 30억, 부모가 구조체)는 그 줄을 건너뛰고 Journal 경고(출처 `Reward`). 구조체는 클래스로 바꾼다.

### 7-3. 로그에 기록

로그가 아닌 기능(도전과제·프로젝트 기능)에서는 `stat`(로그)을 꼭 고른다. 비우면 "이 결과를 가진 항목"의 로그에 쓰려다 경고만 남는다. 칸은 `Modules/Progress-Balance.md` 2절.

### 7-4. 대상에게 효과 — `TargetedOutcome`

- `targets`(대상 Block)는 위에서부터 이어진다(앞 결과가 다음 입력). 비면 고른 대상(`Picked`). `effects`(효과 Block)는 최종 대상마다 모두 실행된다.
- 기본 대상 Block: `사용자 자신`(`SelfTarget`) · `플레이어 데이터 목록`(`DataListTarget`) · `이벤트의 개체`(`EventFieldTarget`, 이벤트의 id 필드) · `조건으로 거르기`(`FilterTarget`) · `상태 효과로 거르기`(`StatusFilterTarget`) · `무작위 n개`(`RandomTarget`) · `정렬해서 n개`(`SortTarget`) · `자리로 고르기`(`PlaceTarget`). 칸은 `Modules/Stats-Abilities.md`·`Modules/Grid-Placement.md`.
- 기본 효과 Block: `스탯 보정`·`스탯 보정 떼기`(`Modules/Stats-Abilities.md`) · `상태 효과 걸기`·`풀기`·`줄이기`(`Modules/Statuses-Choices.md`) · `필드 바꾸기`(7-5). 피해·회복은 프로젝트가 만든다(7-8).
- **사용이 아닌 트리거**(도전과제·로그·퀘스트)에는 사용자도 고른 대상도 없다. 대상이 비거나 `사용자 자신`뿐이면 아무 일도 없다 → `플레이어 데이터 목록`·`이벤트의 개체`·프로젝트 Block으로 직접 찾는다.
- 액티브 효과·사용 기능의 최종 대상에는 `public string id;`가 있어야 한다(없으면 `AbilityUsed`를 쏠 때 예외로 사용 전체가 취소).
- **효과 배율**(`Power`): 액티브 효과를 쓸 때·패시브 효과가 발동할 때 행동 직전 이벤트 `효과 배율`(`PowerIntent`)을 거친 값. 기본 효과 셋만 곱한다 — `스탯 보정`(값) · `상태 효과 걸기`(중첩, 반올림, 최소 1) · `필드 바꾸기`(`더하기`의 값만). 그 밖의 결과는 배율 1. 프로젝트 Block은 `Use.Context.Power`·`context.Power`를 직접 곱한다.

### 7-5. 효과 `필드 바꾸기` · 값 틀

대상의 **숫자 필드에 저장된 값**을 바꾼다(쌓이는 값·카운터). 보정이 아니다 — 떼면 돌아가야 하는 장비·버프는 `스탯 보정`.

- 코드 `ChangeFieldEffect { field, change(FieldChange.Add·Multiply·Set), value(글자, 기본 "1"), clampZero }`. `field`는 `mult` · `stats.kills` · 마지막 마디 딕셔너리 키(`stock[iron]`). `clampZero`면 0 아래로 내리지 않는다.
- 정수 필드는 반올림한다. 형식에 담기지 않으면(`int`에 30억) 자르지 않고 **그 행동이 실패한다**.
- 필드가 없거나·숫자가 아니거나·부모가 구조체인 대상, 틀이 숫자로 안 읽히는 대상은 건너뛰고 Journal 경고(출처 `Effect`, "필드 바꾸기: (형식)에서 숫자 필드 '…'를 찾지 못했습니다."). 값이 안 바뀌면 이 경고부터 본다.

**값 틀** — `필드 바꾸기`·`행동 직전 이벤트 고치기`·`이벤트 쏘기`·`사용자 필드 검사`의 값. 발동한 순간의 값으로 바뀐다.

| 틀 | 값 |
|---|---|
| `{user}` · `{user:경로}` | 사용자 id · 사용자의 필드(저장된 값, 보정 없음) |
| `{event:경로}` | 받은 이벤트(행동 직전 이벤트 포함)의 필드(없으면 빈 글) |
| `{data:키.경로}` · `{count:키.경로}` | 플레이어 데이터 값 · 목록 개수(null 칸은 안 셈, 없으면 0) |
| `{owner}` | 이 결과를 가진 항목 ID |
| `{level}` · `{level:2/4/7}` | 이 결과를 가진 **패시브 효과**의 레벨(아니면 0) · 레벨 번째 값(넘치면 마지막, 레벨 0이면 0) |
| `{stacks}` | **상태 효과** 결과에서 그 중첩(아니면 0) |
| `{balance:ID}` | 밸런싱 값 |

- 틀 앞의 `-`는 뺀다(`-{stacks}`). 틀 값이 음수면 부호가 바뀐다. 패시브 효과·상태 효과의 트리거 안 조건에서도 `{owner}`·`{level}`·`{stacks}`는 그 항목 기준이다.
- 예: "턴 끝마다 −1(0에서 멈춤)" = `counter` 더하기 `-1` + `clampZero` / "받은 피해만큼 쌓기" = `stored` 더하기 `{event:amount}`.

### 7-6. 이벤트 쏘기 — `PublishEventOutcome`

고른 이벤트를 적은 값으로 쏜다(개발 명령의 시험 버튼 "한 턴 30 피해", 패시브·상태 효과의 "발동했다" 알림).

```csharp
var turnDamage = new PublishEventOutcome { eventType = typeof(TurnEnded).FullName, count = 1,
    values = { new EventFieldValue { path = "turn", value = "1" }, new EventFieldValue { path = "damage", value = "30" } } };
```

- `values`는 숫자·글자·참거짓·enum 필드만, `a.b`·딕셔너리 키 경로, 값 틀(`pieceId = {user}`) 가능. 적지 않은 필드는 기본값. `count` 1 이상.
- 검증이 없는 이벤트·필드·형식에 맞지 않는 값("'damage'에 'abc'를 넣을 수 없습니다(Int32).")을 잡는다. 실행 중 한 줄을 못 넣으면 그 필드만 기본값으로 쏜다(경고, 출처 `Events`).

### 7-7. 행동 직전 이벤트 고치기 · 비용 내기 · 선택 요구 · 빌려 쓰기

- **행동 직전 이벤트 고치기**: 잡은 행동 직전 이벤트의 `path`를 `op`(`IntentOp`: `값으로 바꾸기`·`더하기`·`곱하기`·`막기`)로 `value`만큼. 값 틀 가능(도발 `targetId` = `{user}`, 중첩만큼 감소 `amount` 더하기 `-{stacks}`). 다른 트리거의 결과면 경고만 남는다.
- **비용 내기**: `key` · `path` · `amount` · `what`(보일 이름 — 실패 글의 `{what}`, 텍스트 키·글). 행동 직전 이벤트 `비용 지불`(`forId` = 이 결과를 가진 항목 ID, `userId` = 사용자)을 거치고, 모자라면 그 행동이 모두 취소된다. 두 결과의 칸·예제는 `Modules/Stats-Abilities.md`, 실패 글은 `Modules/Progress-Balance.md` 6절.
- **선택 요구**: `prompt` · `candidates`(대상 Block) · `min`·`max` · `effects`(고른 것에) · `then`. 요구한 행동은 답을 기다리지 않고 끝나고 답하기가 따로 행동이 된다(`Modules/Statuses-Choices.md`).
- **빌려 쓰기**: 다른 **조각**(패시브 효과의 가진 목록 요소)의 패시브 효과를 지금 순간으로 한 번 더 낸다 — 복사·흉내("오른쪽 조커 복사")를 코드 없이. `targets`(빌릴 조각, 보통 `자리로 고르기` 오른쪽, 비우면 검증 오류). 규칙은 `Modules/Custom-Features.md` 2-7, 코드(`Game.BorrowPassive`)는 4절.

### 7-8. 코딩한 결과 · 효과 Block · 대상 Block

```csharp
[Serializable, BlockInfo("호감도 바꾸기", Category = "관계",
    Description = "공략 대상의 호감도를 바꿉니다(행동 직전 이벤트 '호감도'를 거칩니다).", Sentence = "{heroine} 호감도 {amount}")]
public class ChangeAffectionReward : Reward
{
    [FieldLabel("공략 대상"), DataRef(typeof(Heroine))] public string heroine = "";
    [FieldLabel("양")] public int amount = 5;
    public override RewardEffect Effect => RewardEffect.Reversible;
    public override void Grant(GameSession session) => Rules.ChangeAffection(session.Game, heroine, amount);   // 규칙 함수를 거친다
    public override string Describe(INameResolver names) => $"{heroine} 호감도 {amount}";
}
```

| `Reward` 계약 | 필수 | 내용 |
|---|---|---|
| `[Serializable]` · `[BlockInfo(이름, Category, Description, Sentence)]` | 예 | 빠지면 저장되지 않거나 클래스 이름으로 보이고 계약 검사에 걸린다 |
| `Grant(GameSession)` · `Describe(INameResolver)` | 예 | 할 일(꺼낸 객체를 그냥 고친다) · 코드 형태 문장 |
| `Effect` | 예 | `Reversible`(플레이어 데이터 안) / `Irreversible`(결제·플랫폼 전송). 표시용 |
| `Natural` · `Validate(IValidationContext)` | 아니오 | 자연어 요약 · 검증 |
| `Context`(protected) | — | 발동한 순간. `Context?.Event is UnitKilled e`로 이벤트 값을 읽는다 |

- `Effect<T>`(효과 Block): `protected override void Apply(T target)` — 대상이 `T`가 아니면 조용히 건너뛴다. `Game` · `User<TUser>()` · `Use`(`Ability`·`User`·`Picked`·`Context`) · `Describe()`.
- `TargetSelector<T>`(대상 Block): `protected override IEnumerable<T> Select(IEnumerable<T> targets, T user)` — **고르기만 하고 값은 바꾸지 않는다.** 사용이 아닌 트리거에서는 `Game`이나 `Use.Context.Event`로 찾는다.
- 계약(`[Serializable]`·`[BlockInfo]`·`Description`·`Sentence`)은 조건 Block(5-1)과 같다.

## 8. `[BindTo]` — 항목 하나의 결과를 코드로

`[BindTo(id)]`를 static 함수(또는 `Reward` 클래스)에 붙이면 그 ID의 DB 항목 결과가 그 코드로 바뀐다. 트리거는 그대로 DB에서 고르고 결과만 코드가 맡는다. 같은 어트리뷰트로 화면 코드(`[BindTo(GameIds.Screen.X)] class X : GameScreen`)도 DB › 화면에 잇는다(결과가 아니다, `Modules/UI-Screens.md`).

### 8-1. 함수의 모양

```csharp
public static class AchievementRewards
{
    [BindTo(GameIds.Achievement.FirstBlood)]
    static void FirstBlood(UnitKilled e, TriggerContext c)
    {
        if (c.Game.Find<Unit>(e.killerId) is Unit killer)
            killer.exp += (int)c.Game.Balance(GameIds.Balance.FirstBloodExp);   // 숫자는 밸런싱 값·항목 칸에서
    }
}
```

- static · 반환 `void` · 제네릭 아님 · 접근 수준 상관없음 · 클래스는 어디든.
- 매개변수는 넷 중 하나: `()`(세션에 닿을 수 없다 — 외부 SDK 호출 등) · `(이벤트 e)` · `(TriggerContext c)` · `(이벤트 e, TriggerContext c)`. `TriggerContext`는 **마지막**에만.
- **첫 매개변수 형식 = 받을 이벤트.** 받은 이벤트(행동 직전 이벤트로 발동하면 그것)가 그 형식(또는 상속)일 때만 부른다. 다르면 부르지 않고 Journal 경고(출처 `Outcomes`): "[BindTo] 클래스.함수은(는) UnitKilled 이벤트를 받는데 'id'의 트리거는 (받은 것)입니다. 실행하지 않았습니다."
- 그래서 사용 기능·액티브 효과·개발 명령·조건만으로 된 도전과제에는 이벤트 매개변수를 두지 않는다(`(TriggerContext c)`).
- 항목마다 다른 숫자는 그 항목의 칸(`c.Game.Entry<T>(c.Owner)`, 인스턴스 원본 `c.Session.Instances(c.Owner)` — 읽기만)이나 밸런싱 값(`Game.Balance`)에서 읽는다.
- 게임이 켜질 때 대리자로 한 번 만들어 둔다(실행 중 리플렉션 없음).

### 8-2. ID · 여러 항목 · 클래스

- 인자는 DB 항목 ID. 사용 기능은 **인스턴스 ID**(DB › 인스턴스 항목 ID — `Item.id` 같은 필드가 아니다). 그 인스턴스에 사용 기능 필드가 붙어 있어야(`null`이 아니어야) 등록된다.
- `GameIds`(`GBible.Ids`, DB 저장 때 생성)의 `const string`을 쓴다: `GameIds.Achievement` · `Stat` · `Ability` · `Instance` · `DebugCommand` · `Status` · `Passive` · `Screen`(항목이 있는 종류만). 글자를 직접 쓰면 오타·이름 바꾸기가 연결을 조용히 끊는다.
- **새 항목과 함께 만들 때**: DB 반영 스크립트를 먼저 넣고 → Unity가 다시 컴파일해 `GameIds.cs`에 상수가 생긴 것을 본 뒤 → `[BindTo(GameIds.…)]`를 쓴다(상수가 없으면 컴파일 오류).
- `[BindTo]`를 여러 개 붙이면 한 함수가 각 항목의 결과가 된다. `c.Owner`로 가른다(ID 글자를 잘라 숫자를 만들지 않는다). 단계마다 보상만 다르면 DB 조립이 먼저다.
- 클래스에 붙이면: `Outcome`(보통 `Reward`) 상속 · abstract 아님 · 매개변수 없는 생성자. 결과 칸이 잠기므로 **필드 초기값**이 쓰인다. 다른 항목의 코딩한 결과 목록에도 나오므로 `[Serializable]`·`[BlockInfo]`를 붙인다.

### 8-3. 에디터의 모습 · 연결 실패

- 연결된 항목은 결과 칸 자리에 "코드로 쓴 결과가 이 항목에 연결되어 있습니다([BindTo])…"와 코드 이름(받는 이벤트) · **`cs 열기`**가 보인다. 트리거 칸은 그대로 고친다. 연결 전 결과는 숨겨질 뿐이고 `[BindTo]`를 빼면 다시 쓰인다.
- `cs 열기`는 파일 이름에 클래스 이름이 들어 있어야 찾는다(`AchievementRewards` → `AchievementRewards.cs`).
- 게임이 켜질 때(`GBibleRuntime.Start`) 모두 모으고, 틀린 것은 연결하지 않고 콘솔 경고 `[MomoiProject] [BindTo] …`: static 아님 · 반환·제네릭 · 매개변수 모양 · 클래스 조건 · 한 ID에 N곳(모두 실행, 순서 없음) · 그 ID의 DB 항목 없음.
- `GBibleRuntime` 없이 세션을 만들면(서버·테스트) 처음 항목을 `Define`할 때 모은다. 문제는 `BoundOutcomes.Problems`를 직접 출력한다.

### 8-4. 연결이 적용되는 칸과 실행

| 기능 | 연결되면 | 실행 |
|---|---|---|
| 도전과제 | 결과 대신 코드 | 달성 순간, Undo 이력 밖(행동 안 발동이면 그 행동이 성공한 뒤, 실패·미리보기면 안 함) |
| 로그 | **모든** 반영 규칙의 기록 대신 코드. 자동 기록이 멈추므로 코드가 `c.Session.Stats.Report(c.Owner, 값)` | 규칙 발동마다(행동 안이면 그 Undo 단위) |
| 액티브 효과 · 사용 기능 | 결과 대신 코드 | `Game.Use` 행동 안(Undo 한 번에 통째로) |
| 개발 명령 | 결과 대신 코드 | 버튼 → 행동 하나("[개발] 버튼 이름", Undo된다) |
| 상태 효과 · 패시브 효과 | `outcomes`만. `onApply`·`onExpire`·`rules` 줄은 DB 그대로 | 발동 때 가진 쪽마다(`c.User` = 가진 쪽) |
| 프로젝트 기능 | 등록 코드가 `BoundOutcomes`를 볼 때만(`Modules/Custom-Features.md` 6절) | — |

- **대신하지 않는 칸은 `[OutcomeSlot(…, BindTo = false)]`**: 에디터가 잠그지 않는다. 결과 안의 결과 목록('고른 뒤 결과' …)은 위로 가장 가까운 결과 칸을 따른다(위에 없으면 안 잠긴다).
- `BindTo = false`는 잠금만 정한다. 실행할 칸은 정의·등록 코드가 정한다: 대신할 칸에만 `BoundOutcomes.Has(id) ? BoundOutcomes.Create(id) : outcomes`. 템플릿의 상태 효과·패시브 효과는 `ToDefinition`에서 이미 그렇게 한다(액티브 효과는 엔진이). 그 클래스에 결과 칸을 더할 때 이 둘을 맞춘다.
- 걸릴 때·끝날 때 결과도 코드로 쓰려면 그 칸에 코딩한 결과 Block을 둔다.
- `BoundOutcomes`: `Has(id)`(결과로 연결된 코드가 있나 — 화면 코드는 안 셈) · `For(id)`(`BoundCode`: `Type`·`Method`·`EventType`·`Name`·`IsOutcome`) · `Create(id)` · `ClassFor(id, baseType)`(화면 코드 등) · `Ids` · `Problems` · `Reset()`.

## 9. 상황별

- **사용 조건**: 트리거 `사용 AND 조건`(`new AllTrigger { triggers = { new UseTrigger(), new ConditionTrigger { condition = … } } }`). 거짓이면 `Game.Use`가 실패(아무것도 안 바뀜)하고 `Game.CanUse`는 `false`와 이유. 사용 조건은 트리거에 두고 `[BindTo]`는 결과만 바꾼다.
- **처치한 유닛에게 경험치(코드 없이)**: 트리거 `유닛 처치 받기` → `대상에게 효과`: `이벤트의 개체`(`killerId`) → `필드 바꾸기`(`exp` 더하기 `50`). 이벤트의 `exp`를 더하는 계산이 있을 때만 프로젝트 Block.
- **개발 명령 "적 모두 처치"**: 결과 칸은 비우고 `[BindTo(GameIds.DebugCommand.KillAll)] static void KillAll(TriggerContext c)`에서 피해 규칙 함수(`Rules.Damage`)를 거친다(처치 이벤트·로그가 게임과 같게).

## 10. 주의할 점

- 이벤트 클래스·네임스페이스 이름을 바꾸면 트리거·로그가 이벤트를 못 찾는다(데이터에 `네임스페이스.클래스`가 저장된다). 검증 "이벤트 받기: 이벤트 '…'을 찾을 수 없습니다(이름이 바뀌었는지 확인)"가 뜬 칸에서 다시 고른다.
- 이벤트·플레이어 데이터 필드 이름을 바꾸면 경로 글자는 따라가지 않는다. 검증 "'…'에 '…' 필드가 없습니다."가 뜬 칸을 다시 고른다.
