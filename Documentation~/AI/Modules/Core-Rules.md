# Core-Rules — 규칙 코드

데이터 클래스 · 행동 · 규칙 함수 · Block · `[BindTo]` · DB 종류의 코드를 다룰 때 읽는다(먼저 `Modules/Core.md`). 새로 만들면 세션에 한 번 끝까지, 있는 것을 고치기만 하면 1절과 고치는 것의 절을 읽는다. 켤 때와 한 번의 입력이 흐르는 차례는 `Modules/Core-Map.md` 5절, API의 자세한 칸과 함정은 그 기능의 모듈 문서.

## 1. 지킬 것

**데이터 모양**
- [필수] 데이터 클래스는 그 클래스·부모·안쪽 클래스·리스트 요소 클래스까지 모두 `[Serializable]`. 이벤트는 `[GameEvent]`, 행동 직전 이벤트는 `[Intent]`.
- [필수] 컬렉션은 `List<T>`·`T[]`·`Dictionary<K, V>`(키는 글자·`char`·정수·`bool`·enum)만. `HashSet`·`Queue`·`Stack`·`LinkedList`·중첩 컬렉션(`List<List<int>>`)·`float` 키는 쓰지 않는다. 플레이어 데이터 하나의 값은 클래스다(값 자체가 `List<T>`면 클래스로 감싼다). `List<T>`·`Dictionary`를 상속하지 않는다(`class Deck : List<Card>` 대신 `List<Card> cards` 필드).
- [필수] 컬렉션 인스턴스는 한 곳에서만 가리킨다(나눠 줄 때는 `new List<T>(원본)`). 다른 플레이어 데이터 키의 객체는 id로 가리킨다 — 두 키가 같은 객체를 동시에 가리키게 두지 않는다(옮기기는 된다 — `Modules/Data.md` 2-7).
- [필수] DB 종류(`GameData`) · ScriptableObject · MonoBehaviour 클래스는 파일 하나에 하나만 두고 파일 이름을 클래스 이름과 같게 한다. 다르면 Unity가 만든 항목을 다시 읽지 못해 DB에서 사라지고 새 항목이 거듭 생긴다.
- [필수] 플레이어 데이터에 에셋(스프라이트·프리팹·ScriptableObject) 참조를 넣지 않고 DB ID를 넣는다.
- [필수] 행동 필드에 Unity 객체·델리게이트·데이터 밖 객체를 넣지 않는다. 대상은 데이터 안의 id 있는 객체, DB 원본은 원본 ID 글자다.
- [필수] 주고받는 클래스(데이터·행동·이벤트)에 `#if UNITY_EDITOR` 필드를 두지 않는다(에디터와 빌드의 필드 차례가 달라 읽기가 어긋난다). 이벤트는 클래스로 만든다(구조체 이벤트도 쏠 수는 있지만 멀티에서 클라이언트에 보낼 수 없다).
- [필수] 텍스트 인자는 `Texts.Get("키", ("gold", 10))` 꼴, 이벤트는 `new X { … }`로 만든다. 익명 객체(`new { gold = 10 }`)·`Activator.CreateInstance`·`PublishObject`는 리플렉션이다(도구·콘솔 명령에서만).

**규칙 코드(Rules 어셈블리)**
- [필수] 씬·실행 API(MonoBehaviour·GameObject·씬·`Time`·`Input`·`Physics`·`UnityEngine.Random`)를 쓰지 않는다. 데이터에 쓰는 Unity 형식(`GameData`·`Sprite` 칸·`[SerializeField]`)은 된다. 서버·테스트에서도 같은 코드가 돈다.
- [필수] 규칙 난수는 행동 안에서 `Game.Random("흐름 이름")`만 쓴다(확률은 `Game.Chance`). 행동 밖에서 `Game.Random`·`Game.Roll`을 부르지 않는다. 연출 난수는 거꾸로 `UnityEngine.Random`이다(`Game.Random`을 쓰면 Undo가 연출 소비까지 되감아 규칙 결과가 달라진다).
- [필수] 현실 시각은 `Game.Now`·`Game.Day(초기화 시각)`·`Game.Week()`, 게임 시간은 `session.Clock`. `DateTime.Now`·`Time.time`은 규칙에 쓰지 않는다. 쿨다운 시각도 `session.Clock.Time` 기준으로 적는다(되감을 때 함께 돌아간다).

## 2. 행동과 규칙 함수

### 2-1. `Game`을 얻는 곳

| 위치 | 쓰는 것 |
|---|---|
| 행동·효과·대상·조건 Block 안 | 물려받은 `Game` 속성(그 세션의 것, `Run`이 도는 동안만 들어 있다) |
| `[BindTo]`·`Reward` · 등록 함수 | 컨텍스트 `c.Game` · `Grant(session)`의 `session.Game` · 받은 `session` |
| 화면 코드·씬 코드 | `GameScreen`의 `Game` · MonoBehaviour는 `GBibleRuntime.Game` |
| 테스트·서버·시뮬레이션 | `session.Game` |

꺼내기: `Game.Data().Run`(생성 접근자 — 이름은 플레이어 데이터 ID의 파스칼 표기) · `Game.Find<T>(id)` · `Game.All<T>()`·`All<T>(키)` · 단순 값은 `Game.Get<T>(키)`·`Set(키, 값)`. 클래스 값은 꺼내서 안쪽 필드를 고친다.

### 2-2. 행동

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

- 행동 하나 = 플레이어 입력 하나 = Undo 한 단위 = 네트워크 한 묶음. 등록 없이 `Game.Do`로 돈다(처리기를 밖에 따로 두는 법은 `Modules/Actions-Time.md` 2-5).
- **대상 필드**: `public string id;`가 있고 플레이어 데이터 안에 있는 클래스(와 그 목록)는 객체로 넣는다. 실행 직전에 id로 지금 객체를 다시 찾아 넣고, 없으면 플레이어용 실패로 끝난다(`Modules/Actions-Time.md` 2-2).
- 그 밖의 필드: 숫자·글자·bool·enum·원본 ID 글자(`[DataRef]`)·id 없는 작은 클래스(값으로 복사). 행동 필드에는 입력(고른 대상·선택지)만 싣는다. 가격·피해 같은 값은 규칙이 원본·밸런싱 값에서 읽는다(필드는 보내는 쪽이 정하므로 멀티에서 믿을 수 없다).
- 행동 안에서 새 개체를 만들면 id는 `Game.NewId("접두어")`(여럿이면 `Game.NewIds`). id는 플레이어 데이터 전체에서 하나다(형식이 달라도 겹치지 않게 — 접두어로).
- 한 행동 안에서 같은 객체를 `Game.Find`로 여러 번 찾지 않는다(찾을 때마다 데이터 전체를 훑는다) — 한 번 찾아 변수로. 틱마다 많이 찾으면 목록을 한 번 꺼내 id → 객체 사전을 만들거나 `All<T>(키)`로 좁힌다. 화면도 `Game.All`을 프레임에 한 번만 부른다.
- **실패 = 전체 취소.** 안 되는 순간 던진다 — 바꾼 값·난수가 모두 되돌아가고 Undo 이력에 들어가지 않는다(검사를 미리 다 할 필요가 없다). 조용히 `return`하지 않는다(값이 안 바뀐 행동도 Undo 이력에 한 칸 남는다).
- **행동 안의 행동**: 안에서 `Game.Do`·`Game.Use`를 부르면 바깥 행동의 일부로 그 자리에서 돌고, 안쪽이 던지면 바깥 전체가 취소된다. 한 입력에 따라오는 단계(공격 → 반격)는 바깥 행동 안에서 `Game.Do`, 나중에 일어나는 것은 상태 효과·예약, 플레이어가 따로 누르는 것은 행동 두 번. 공통 단계는 혼자서도 입력이 될 수 있으면 행동(카드 뽑기 — 개발 명령으로 혼자 돈다), 아니면 함수(피해 계산).
- `Describe()`(기록 글, 안 쓰면 "표시 이름 (대상 id들)") · `Visibility`(`Public`·`Private`·`Developer`).

### 2-3. 규칙 함수와 행동 직전 이벤트 자리

- 규칙 함수는 보통 `public static partial class Rules`의 static 함수다(첫 인자 `GameApi game` — 주제마다 `XxxRules`로 나눠도 되고 `GameApi` 확장 메서드도 된다). 행동·Block·`[BindTo]`·적의 공격이 같은 함수를 불러 계산이 한 곳에만 있다.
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

### 2-4. 숫자·비용·실패

- 숫자: `Game.Balance(GameIds.Balance.X)`, 층·레벨마다 변하면 곡선 + `Game.Balance(id, 단계)`. 무게 있는 뽑기는 DB › 가중치 표 + `Game.Roll`.
- 스탯은 숫자 필드 + 보정(읽기 `Game.Attribute`). 보정을 필드에 직접 더하지 않는다(벗을 때 되돌릴 수 없다). 장비·유물처럼 가진 동안 붙는 것 = 패시브 효과 '가진 동안 스탯 보정'(읽을 때 계산 — 잃으면 저절로 빠진다), 버프·디버프 = 상태 효과의 스탯 보정. `Game.AddModifier`·`RemoveModifiers`는 그 밖에 코드가 잠깐 거는 보정에만 쓰고 장비에 쓰지 않는다.
- 비용: 직접 빼지 않고 `Game.Pay(키, 경로, 양, what: "energy.name", forId: 무엇을 위한, user: 내는 쪽)` — 비용 행동 직전 이벤트를 거치고 모자라면 플레이어용 실패(`momoi.fail.notEnough`). 틱 묶음 행동 안의 "되면 낸다"는 `Game.TryPay`(모자라면 바꾸지 않고 거짓). 화면의 미리 확인은 `Game.CanPay`·`Game.CanDo`(`CanPay`는 행동 직전 이벤트 전 값이라 규칙 판정에 쓰지 않는다).
- 실패:
  - 플레이어에게 보일 것(모자람·조건 안 맞음·지금 못 함) → `throw Game.Fail("fail.키", "기본 문장 {값}", ("값", x))`.
  - 프로그래머 실수(없는 ID·잘못된 상태) → `throw new InvalidOperationException("…")`. 플레이어에게 보이지 않는다.
  - 화면은 실패를 따로 잡지 않는다(`OnClick`·`GameScreens.Do`가 알림으로 보인다). '쓸 수 없을 때 글' · 번역 · 테스트는 `Modules/Progress-Balance.md` 6절.

### 2-5. 기록되는 방식(Mirror)

- 필드·리스트·딕셔너리를 감싸기 없이 그냥 고친다. 시스템이 사본(Mirror)과 비교해 바뀐 곳만 기록하고, 그것이 Undo·저장·멀티 전송이 된다. 행동 밖의 변경도 기록은 되지만 Undo·전송이 없다.
- `Game.Set(키, new 값)`은 넘긴 값의 내용을 지금 객체에 복사해 덮는다 — 이어서 고칠 것은 다시 꺼낸 값(`Game.Data().Run`)에.
- 콘솔·기록의 "예전 방식(리플렉션)"·"읽기 코드가 없어 리플렉션으로 읽습니다"·"저장할 수 없는 참조입니다" 경고는 놓치지 않는다. 대개 `[Serializable]`이 없는 형식이다.
- 넣을 수 있는 형식 · 구조체와 Dictionary의 주의 · 같은 객체를 두 곳에서 가리키기 · 키 사이 옮기기는 `Modules/Data.md` 2-4~2-7.

### 2-6. 판정 보고 행동 · 메인 룰

- **판정 보고 행동**: 물리·충돌·투사체·미니게임처럼 화면이 정하는 판정은 화면(Client)이 하고 결과(누가 누구를 맞혔나·잡았나·성공)를 행동 하나로 보낸다. 실시간이면 틱마다 묶는다. 묶음 안의 대상을 적는 법, 수백 개를 데이터에 둘지, 저장·연출의 예산은 `Modules/Actions-Time.md` 8절.
- **메인 룰**(조각이 자리에 놓이고 정해진 순서로 발동하는 게임의 뼈대)은 기본으로 `Modules/Gimmicks.md` 1절의 모양으로 만든다: 조각 = 판 데이터의 객체 목록(고유 `id` + 원본 ID 필드), 자리 = 목록 + 줄 길이(`Placement`), 순서 = 메인 룰 행동이 단계마다 이벤트를 쏘거나 자리 순서로 돌며 `Game.TryUse`. 메인 룰 코드는 단계·순서·공식만 갖고 조각 하나하나의 효과는 DB(패시브 효과·액티브 효과)에 둔다.

### 2-7. 코드로 만드는 Block의 뼈대

| 종류 | 상속 · 쓰는 것 |
|---|---|
| 효과 | `Effect<T>` · `protected override void Apply(T target)` — 사용자 `User<T>()`, 수치에 `Use.Context.Power`를 곱한다 |
| 대상 | `TargetSelector<T>` · `protected override IEnumerable<T> Select(IEnumerable<T> targets, T user)` — 고르기만 하고 값은 바꾸지 않는다 |
| 조건 | `SimpleCondition` · `protected override bool Check()` — 값을 바꾸지 않는다. 트리거 순간은 `Context` |
| 결과(코드) | `Reward` · `Grant(GameSession)` + `Effect`(`RewardEffect.Reversible`) + `Describe(INameResolver)` — 셋 다 추상이라 하나라도 빠지면 CS0534 |
| 항목 하나의 결과 | `[BindTo(id)]` static void 함수 · 매개변수 `()`·`(이벤트 e)`·`(TriggerContext c)`·`(이벤트 e, TriggerContext c)` |

- Block 클래스에는 `[Serializable, BlockInfo("표시 이름", Category = …, Description = …)]`과 한 줄 문장(조건 · 결과는 `Describe(INameResolver)`, 효과 · 대상은 `Describe()` — 칸의 값을 넣는다). 필드에는 `[FieldLabel("한글")]`.
- 네임스페이스: `[DataRef]`·`[Database]`·`GameData`·`InstanceData`·`GameDatabase`와 DB 종류(`BalanceData`·`ScreenData`·`PrefabData` …)는 `GBible.Data`, 나머지 어트리뷰트(`[BindTo]`·`[BlockInfo]`·`[FieldLabel]`·`[KeywordGroup]`·`[Hide]` …)와 `Game`·`GameView`·`GameScreens`는 `GBible`. `using GBible.Data;`를 빼면 CS0246. 생성 상수는 `using GBible.Ids;`.

## 3. 이벤트·시간·선택으로 잇기

- 다른 기능이 반응할 만한 일(처치·획득·턴 끝·판 끝)은 그 일이 일어나는 모든 자리에서 이벤트로 쏜다. 반응하는 쪽(도전과제·로그·유물·상태 효과)은 이벤트를 받는 트리거로 만든다(DB 조립 우선) — 쏘는 쪽이 받는 쪽을 직접 부르지 않는다. 같은 순간에 이르는 길이 둘이면(턴 끝 버튼·마지막 적 처치) 두 길 모두에서 쏘되 두 번 쏘지 않는다.
- 이벤트 필드에는 받는 쪽이 거를 수 있게 주체·대상 id와 양을 넣는다(객체 대신 id). 상속으로 종류를 나누지 않는다(필드로 나누고 값 조건으로 거른다).
- 결과가 다시 이벤트·행동 직전 이벤트를 쏘아 끝없이 도는 고리를 만들지 않는다(16단계에서 끊기고 경고 "… 사슬이 16단계를 넘어 끊었습니다").
- 받는 법이 둘이다: `Subscribe`는 규칙용(쏜 자리, 행동 안에서 — 바꾼 것은 그 행동의 일부, 멀티 클라이언트에서는 불리지 않는다), `SubscribeAfterAction`은 연출·화면용(바깥 행동이 성공한 뒤 쏜 순서대로, 멀티 클라이언트에도 온다).
- **턴제**: 턴은 행동(`EndTurn`)과 이벤트(`TurnEnded`)로 흐른다. "N턴 동안·N턴 뒤"는 상태 효과(이벤트 횟수 지속·끝날 때 결과), 상태 없이 "나중에 이 행동"만이면 `Game.ScheduleOn<이벤트>(횟수, 행동)`.
- **실시간**: Bootstrap 칸의 고정 틱을 켠다. 시간 지속은 상태 효과(게임 시간, 주기(초)로 N초마다 결과), 가진 동안 N초마다는 패시브 효과 '주기(초)'(멈추기·앞당기기·리셋이 있는 카운터는 조각 필드 + 틱 행동), 나중 일은 `Game.ScheduleAfter(초, 행동)`. 틱마다의 가벼운 규칙은 `session.Ticked`에서 `Game.Do`로(등록은 4절). 이동·물리는 화면 쪽이고 규칙에 필요한 결과만 판정 보고 행동으로.
- 예약: 이벤트 예약(`ScheduleOn`)은 그 이벤트를 쏜 행동 안에서 돌아 함께 Undo된다. 시간 예약(`ScheduleAfter`)은 프레임 끝에 행동 하나("예약 실행")로 따로 돈다. 실행할 때 대상이 없으면 실행하지 않고 지운다. 걸린 상태 효과·예약은 플레이어 데이터라 Undo·저장·멀티가 따라온다 — 코루틴·타이머의 `Game.Do`는 저장되지 않고 Undo해도 멈추지 않으니 쓰지 않는다.
- 조각의 자리(한 줄·격자·보드)는 `Placement`(목록 + 줄 길이). 목록 순서 = 발동 순서이므로 순서가 열 우선인 보드(와일드프로스트)는 목록을 열 우선으로 담는다. 칸 단위로 움직이는 맵은 `Grid`.
- **플레이어 선택**: 행동 도중 플레이어가 골라야 하면 기다리지 않고 `Game.Ask(안내, 후보, new 이어서할행동())`. 고른 뒤 할 일은 모두 이어서 할 행동(`[Chosen]` 필드)에 쓴다(`Ask` 다음 줄은 고르기 전에 돈다). 안내 글은 텍스트 키. 화면은 `Game.Choice`를 보여 주고 `Game.Answer`로 답한다(기다리는 동안 `GameView.Busy`).
- 뽑기의 후보(풀)는 저장하지 않고 뽑을 때 만든다: 진행·해금은 가중치 표 줄의 조건, 판에서 생긴 것은 목록 줄, 가진 것은 뺄 목록, 규칙이 계산한 후보는 `Game.Roll(풀, …, stream: "쓰는 곳 이름")`. 같은 stream 이름을 두 곳에서 쓰지 않는다(한쪽을 고치면 다른 쪽 결과가 바뀐다). 다시 뽑기는 행동 하나(비용·남은 횟수를 내고 `Game.RerollChoice` 또는 `CancelChoice` 뒤 다시 `Ask`).
- 난수 흐름 이름은 쓰임 하나에 하나(`"deck"`·`"loot"`·`"ai"`).

## 4. 규칙 등록 — Bootstrap

코드로 거는 규칙(고유 기능 감시 `session.Triggers.Register` · 규칙이 받는 이벤트 · 틱 규칙 `session.Ticked` · 데이터를 바꾸는 코드 개발 명령)은 Rules의 등록 함수(`XxxRules.Register(GameSession session)`)에 두고, 시작 설정이 만든 `Client/Bootstrap.cs`의 `RegisterRules`에서 한 번 부른다. 규칙 테스트는 세션을 만든 뒤 같은 함수를 부른다. 기능마다 `[RuntimeInitializeOnLoadMethod]`를 따로 두지 않는다.

```csharp
[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]   // 세션은 첫 씬 전에 만들어진다 — Awake는 늦다
static void Hook()
{
    GBibleRuntime.Configuring += Configure;      // 세션을 만들기 직전: 화면에서 고를 수 없는 것만(값을 계산하는 저장 변환 options.Migrations 등)
    GBibleRuntime.SessionCreated += RegisterRules;
    GBibleRuntime.Started += Started;
}
static void RegisterRules(GameSession session) { /* 모든 세션: XxxRules.Register(session) … 받은 session만 쓴다 */ }
static void Started(GameSession session) { /* 화면 세션만: SubscribeAfterAction → GameView.Present · GameSettings.Changed · GameInput.Use */ }
```

- `RegisterRules`(`SessionCreated`)는 **모든 세션**(화면 세션·멀티 서버·시험 모드의 서버와 봇·매칭 방·서버 빌드)이 DB로 만들어진 직후 온다(새 판 행동보다 먼저). [필수] 규칙 등록을 `Started`(화면 세션에만 온다)에 두지 않고, `GameNet.ServerStarted`·`RoomStarting`에서 다시 부르지 않는다(두 번 발동). 안에서는 받은 `session`을 쓴다 — 그때 `GBibleRuntime.Session`은 아직 그 세션이 아니다. DB에 있는 플레이어 데이터는 이미 정의되어 있어 `Define`하지 않는다.
- `Started`는 화면 세션에만, 준비가 끝난 뒤(판 불러오기보다 먼저) 온다. 세이브 슬롯을 바꾸면(`UseSlot`) 세션이 새로 만들어져 둘 다 다시 온다 — 세션이 아닌 정적 알림(`GameSettings.Changed`)에는 `-=` 뒤 `+=`.
- 코드(`Configuring`)가 Bootstrap 칸의 값을 바꾸면 코드가 이기고 기록에 남는다. 저장 변환은 반드시 `Configuring`에서 등록한다.
- 프로젝트 고유 기능의 등록 함수는 `[BindTo]` 연결을 스스로 확인한다(`BoundOutcomes.Has(id) ? BoundOutcomes.Create(id) : 항목.outcomes`)·결과는 `session.Triggers.RunOutcomes`로 돌린다 — 자세히 `Modules/Custom-Features.md` 6절.

## 5. 데이터 구역·저장·멀티

- 판(한 번의 플레이)에만 있는 것은 **Session** 구역(기본 `run` = RunState), 판이 끝나도 남는 것은 **Meta** 구역(기본 `profile` = Profile). 새 플레이어 데이터는 DB › 플레이어 데이터에 반영 스크립트로 만들고 구역을 고른다.
- 저장은 Bootstrap 칸의 판 저장 설정대로 저절로 된다 — 저장 코드를 쓰지 않는다. 새 판은 **행동 밖**에서 `GBibleRuntime.NewRun(session, 시드)`(판 값을 처음으로 + 판 저장 파일 지움 — 행동 안에서 부르면 예외) 다음 새 판 행동, 또는 `StartNewRun`(새 판 행동만 돌리면 지난 판의 값·Undo 기록·`run.json`이 남는다). 판을 여는 일은 게임에서 한 번만 돈다(Bootstrap '시작할 때 이어 하기' + '새 판 행동', 또는 타이틀 화면). 이어 하기 뒤에는 판이 이미 끝난 판인지 판 데이터 값으로 본다(자세히 `Modules/Save-Settings.md`).
- 세이브 슬롯이 여럿이면 `GBibleRuntime.UseSlot`. 기본은 슬롯 하나 = 프로필 + 판 묶음이라 칸마다 프로필이 따로다. 판이 끝나도 남는 것(앨범·해금·본 엔딩)이 칸을 넘어 함께인 게임은 Bootstrap '세이브 슬롯이 프로필을 함께 씀'(프로필 하나 + 판 N칸). 어느 쪽인지는 만들기 전에 묻는다.
- [필수] 출시 뒤 저장 구조를 바꾸면 DB › 저장 변환에 줄을 더한다(필드 이름을 바꾸기 전에 확인). DB 항목 ID가 든 글자 필드에 `[DataRef]`를 붙여 두면 ID를 바꿔도 따라간다.
- 기기마다 하나인 것(음량·언어·화면·키)은 DB › 설정(`GameSettings`). [필수] 판 규칙에 영향을 주는 값은 설정에 두지 않는다.
- **멀티**: `Modules/Multiplayer.md`를 그대로 따른다(나중에 고치면 데이터 구조부터 바뀐다). 요지: 판정은 행동 안에서만 · 플레이어마다 칸(숨길 것은 Owner 키) · 서버 규칙(`Validate`) · 연출은 `SubscribeAfterAction` · 실시간 움직임은 `NetTransformSync` · 시험 모드로 지연을 넣어 확인. [필수] **데이터 귀속**: 기기(클라이언트)에는 설정만, 도전과제는 Steam 계정, 그 밖의 모든 것은 서버다 — 멀티 게임의 진행을 클라이언트 프로필에 두지 않는다(위의 판·프로필 구분은 혼자 하기와 서버 세션 안의 것이다).

## 6. 개발자가 읽고 바꿀 수 있는 모양

개발자는 코드를 읽지 않는다. 통합 모니터에서 읽고, 밸런싱 값을 바꾸고, 테스트한다. 값만 바꿀 수 있고 구조(블록 · 항목 추가 · 삭제)는 AI에게 말로 요청한다(`Modules/DB-Editor.md` 4절).

- 화면 쪽 튜닝 숫자(이동 속도·사거리·끌기를 일으키는 거리)도 원본 인스턴스의 칸이나 밸런싱 값에 두고 프리팹 컴포넌트 필드에 두지 않는다(프리팹은 AI가 다시 만들어 값이 덮인다).
- **고르는 값은 키워드·enum, 가리키는 것은 참조.** 여러 개 고르는 태그·이벤트 조건으로 거르는 값·늘거나 순서가 바뀔 목록은 키워드(`[KeywordGroup]` + `[Keyword(typeof(그룹))]` — 목록은 코드가 원본이고, 이름을 바꿀 때는 상수 이름만 바꾸고 저장되는 값은 그대로). 규칙 코드가 값마다 다르게 도는 닫힌 목록은 enum(DB에 저장되면 값은 끝에만 더한다).
- "보상으로 줄 아이템"·"소환할 적"·"걸 상태 효과"는 `[DataRef(typeof(…))]` 칸(드롭다운 · 없는 ID 검증 · 지울 때 사용처 표시 · ID를 바꾸면 따라 바뀜). 형식마다 무엇을 적나는 `Modules/Data.md` 4-7.
- **효과는 DB에서 문장으로 읽히게.** 가능하면 Block으로 조립한다. 모든 Block에 `[BlockInfo]` 표시 이름·`Category`·`Description`(꼭 적는다 — 무엇을 하는지), 칸이 있으면 값을 넣은 한 줄 문장 `Describe`(`$"{amount} 피해"` — 통합 모니터에 이 문장이 보인다). 행동·이벤트·행동 직전 이벤트에도 한글 표시 이름.
- **칸 정리**: 개발자가 볼 필요 없는 칸 `[Hide]`, 다른 칸에 따라 의미가 생기는 칸 `[ShowIf(nameof(필드), 값)]`, 있을 수도 없을 수도 있는 기능 `[SerializeReference]` 기능 필드(붙이고 떼기는 반영 스크립트로), 뜻이 모자란 칸 `[FieldLabel("한글")]`. 게임 중에 바뀌는 값은 원본이 아니라 판 데이터 클래스에.
- **검사를 검증에 넣는다**: DB 종류는 `ValidateData(IValidationContext)`(안쪽 트리거·결과의 `Validate`도 이어 부른다), Block은 `Validate`. `context.Error`는 빌드를 막고 `context.Warning`은 표시만. 문장은 개발자가 읽고 고칠 수 있게. 비면 안 되는 칸은 필드 규칙의 '필수', 그림 칸은 스프라이트 틀(`Modules/DB-Editor.md`).
- **개발자 몫의 자리를 만든다**:
  - 레벨 데이터: DB에 두면 프로젝트 DB 종류 `[Database("층", Group = "레벨")]` — 항목은 레벨 디자인 요청을 받아 AI가 만들어 채우고, 개발자는 값을 고친다. 맵 모양만 보이는 게임(실시간 액션)은 보통 Unity 씬·타일맵에 두고 스폰 지점·이벤트 칸은 컴포넌트로 만들어 규칙 데이터로 읽힌다. **규칙이 지형을 읽는 칸 게임**(택틱스·퍼즐·로그라이크)은 지형을 이 레벨 DB 종류의 칸(글자 줄 `rows` 등)에 둔다 — 규칙(서버·규칙 테스트 포함)은 씬을 읽지 않는다. 타일맵으로 그리게 하려면 AI가 '타일맵 → 그 DB 항목' 굽기 도구를 만든다. **대화 중심 게임**의 레벨 배치는 이벤트 표(프로젝트 DB 종류 — 언제·어디서·조건·열 다이얼로그)와 다이얼로그 그래프다.
  - 리소스: 그림 · 소리가 쓰일 곳마다 원본에 칸을 두고, 비어 있어도 도는 코드를 쓴다. 개발자가 준 파일을 정리해 그 칸에 잇는 것까지 AI가 한다(`Modules/Testing-Assets.md` 7절). 보고에 "필요한 리소스(쓰는 곳 · 종류 · 크기 · 느낌)"를 적는다.
- 플레이어에게 보일 이름은 텍스트 `<ID>.name`이다 — 반영 스크립트에서 `TextSheetTools.FillCodexNames(TextSheetTools.EnsureSettings())`로 키를 만들고 원문은 명세서·개발자 답으로 채운다. 넘길 때는 시험하는 법과 검증 오류 찾는 법(통합 모니터 위 줄의 "DB 오류 n")을 알린다.

## 7. 자주 틀리는 것

- 같은 ID에 `[BindTo]`를 둘 → 모두 돌고 순서가 정해지지 않는다(검증 경고).
- 인스턴스(원본) 칸에 조건·트리거 Block을 두려 함 → 인스턴스에는 사용 기능(`Usable`)만. 발동이 필요하면 패시브 효과·상태 효과·프로젝트 DB 종류.
- 놓인 순서가 결과를 바꾸는 조각을 보통 패시브 효과로 → 등록 순서로 발동한다. '놓인 것마다'(`perElement`)를 켠다.
