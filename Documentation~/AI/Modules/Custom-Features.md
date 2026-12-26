# 프로젝트 고유 기능 — 패시브 효과 · 고유 DB 종류

기획에 "가지고 있으면 발동"하거나 "언제 → 무엇을"을 항목마다 조립하는 기능이 나오면 읽는다.
먼저 기본 종류로 되는지 본다(1절). 유물·특성·장비 효과·조커·보드 유닛은 기본 종류 **패시브 효과**(DB › 패시브 효과)로 코드 없이 만든다(2~5절).
패시브 효과에 없는 규칙(한 번만·하루 한도·단계·선행)이 있는 기능(퀘스트·일일 미션·튜토리얼 단계)만 프로젝트 DB 종류로 만든다(6~7절).

## 1. 고르는 순서 — 먼저 기본 종류로 되는지 본다

위에서부터 차례로 본다. 앞에서 되면 뒤로 가지 않는다.

1. **걸고 풀고 끝나는 것**(버프 3턴 · 독 · 쿨다운) → 상태 효과(`Modules/Statuses-Choices.md`).
2. **가지고 있으면 발동**(유물·특성·패시브 스킬·장비 효과·축복·조커·보드 유닛) → DB › 패시브 효과(2~5절). 가진 동안 스탯(`modifiers`) · 조건부 보정(`modifierWhen`) · 놓인 순서대로(`perElement`) · 따라 하기(결과 `빌려 쓰기`) · 순간마다 다른 결과(`rules`) · N초마다(`pulse`)까지 코드 없이 된다. 새 DB 종류를 만들지 않는다.
3. **한 번 달성**(도전과제) · **숫자 기록**(로그) · **날마다 임무 N개 뽑아 진행**(인스턴스 + 가중치 표 + 프로필) → 기본 기능(`Modules/Progress-Balance.md`, `Modules/Actions-Time.md`).
4. 위로 안 되는 진행·저장·반복 규칙(한 번만 + 완료 저장, 현실 날짜로 하루 N번, 단계를 차례로, 선행 항목) → 프로젝트 DB 종류(6~7절).

- "가지고 있으면 발동"을 영구 상태 효과로 걸어 두는 우회는 하지 않는다.
- "가진 동안 스탯"은 얻을 때 보정을 붙이고 잃을 때 떼는 코드로 만들지 않는다. 패시브 효과의 `modifiers`(가진 동안 스탯 보정)에 둔다. 잃는 길(팔기·파괴·Undo) 하나만 놓쳐도 보정이 남는다.
- 판·웨이브마다 N번까지는 패시브 효과로 된다(횟수 필드 + `사용자 필드 검사` + 초기화 줄, 5절 Loyalty Card). 하루 N번(현실 날짜)부터 고유 기능이다.

**패시브 효과로 안 되는 것 — 경계**

조각마다 다른 값(쌓은 배수·카운터)은 정의가 아니라 조각 객체의 필드(`Joker.mult`)에 둔다 — `필드 바꾸기`로 쌓고 `사용자 필드 검사`로 거른다.

| 하고 싶은 것 | 어디서 |
|---|---|
| 한 번만 발동하고 완료 저장 · 하루 N번 · 단계 · 선행 | 고유 기능(6~7절) |
| 새 조각을 만든다(덱에 새 카드, 소환 유닛) | 결과를 `[BindTo]` 코드로(`run.deck.Add(new Card { id = Game.NewId("card"), card = … })`). `플레이어 데이터에 주기`의 인스턴스 넣기는 원본의 사본이라 고유 `id`를 새로 짓지 않는다 |
| 반응이 다 끝난 뒤 한 번에 정산(발동 대기열) | 메인 룰(행동 코드)이나 프로젝트 Block |
| 계산·분기가 든 결과(최대 체력에서 멈춤) | 결과를 `[BindTo]`로, 또는 프로젝트 효과·결과 Block |
| 주기를 멈추기·앞당기기·처음부터 다시 세기 | 조각의 필드 + 틱 행동·이벤트(`rules` 한 줄이 받아 필드를 바꾼다) |
| 항목에 칸(가격·등급·마나 비용)을 더한다 | 프로젝트 `PassiveData`(템플릿 사본)에 더한다 — 프로젝트 변경이라 묻지 않고 보고. 엔진은 `ToDefinition()`이 넘기는 칸만 보므로 규칙이 `Game.Entry<PassiveData>(id)`로 직접 읽는다. 조각마다 다른 고정 값(카드 가격)은 DB › 인스턴스 원본 + `matchVia`. 이름·설명은 텍스트 `<ID>.name`·`<ID>.desc` |

**선택 요소** — `PassiveData`(DB 종류)는 프로젝트가 템플릿 `PassiveData.cs.txt`에서 들인다. 들이는 법은 `Modules/Stats-Abilities.md` 3절. 이 문서의 칸 설명은 템플릿 그대로일 때다.

## 2. 패시브 효과 — 동작 규칙

### 2-1. 가진 목록 · 가진 쪽 · 레벨

- 정의는 게임이 켜질 때 모두 등록된다. 순간마다(이벤트 받기·행동 직전 이벤트 가로채기·조건 값 바뀜) **가진 목록에 그 ID가 있는 쪽(가진 쪽)마다** 따로 검사하고 참인 가진 쪽마다 결과를 낸다.
- 보통은 가진 쪽마다 한 번이다. 같은 유물이 둘이어도 가진 쪽이 하나면 한 번 돌고, 개수는 레벨로 읽는다. `perElement`를 켜면 요소마다 한 번이다(2-3).
- **가진 목록** = 플레이어 데이터 하나(`ownerKey`) + 그 안의 필드(`ownerPath`). 모양이 레벨을 정한다.

| 가진 목록의 모양 | 예 | 몇 개(레벨) |
|---|---|---|
| ID 목록(`List<string>`) | `run › relics` | 그 ID가 든 횟수 |
| 객체 목록(`List<Joker>`) | `run › jokers` | 일치하는 요소 수. `levelField`를 고르면 그 숫자의 합(0 이하인 요소는 0) |
| ID → 레벨 딕셔너리(`Dictionary<string, int>`) | `run › perks` | 그 키의 숫자(없거나 0 이하면 0 = 꺼짐) |
| 글자 필드 하나 | `run › hero.weaponPassive` | 같으면 1 |

- **`matchField`(일치 필드)**: 객체 목록에서 요소의 어느 필드에 패시브 효과 ID가 있는지. `{ id: "j1", joker: "plusMult" }`이면 `joker`. 그 필드가 **글자 목록**이면 그 안에 ID가 있을 때 가진 것이다(유닛 `traits = ["teeth", "wild"]` — 조각 하나가 패시브 효과 여럿). 비우면 요소 자신(ID 글자)이나 요소의 `id`가 패시브 효과 ID여야 한다.
- 같은 조커 둘을 놓으려면 조각마다 `id`가 달라야 한다. 조각 목록은 **고유 `id` + 원본 ID 필드**로 두고 `matchField`를 쓴다. ID 목록으로 두면 조각마다 레벨·쌓은 값·보정을 따로 둘 수 없다.
- **`matchVia`(원본에서 읽기)**: 일치 필드가 원본(DB › 인스턴스) ID를 담을 때, 그 원본의 이 필드(글자·글자 목록)에 패시브 효과 ID가 있으면 가진 것이다. 판 데이터 조각은 `{ id, card: "foxee" }`만 두고 패시브 효과 목록·가격·등급은 원본 `Card`에 둔다. 원본은 `GameSession.Instances`로 찾는다(게임에서는 런타임이 채우고, 세션을 직접 만들면 `session.DefineInstance`).
  - **ID 글자 목록에는 안 쓰인다.** 요소가 글자면 그 글자 = 패시브 효과 ID일 때만 가진 것이다. 원본 ID 목록에 패시브 효과를 원본에 적으려면 요소를 객체로 둔다: `List<OwnedItem>`(`{ id, item }`) + `matchField` `item` + `matchVia` `passives`.
- **`levelField`(레벨 필드)**: 요소의 이 숫자 필드가 레벨이다. 비우면 요소 하나 = 1. ID 목록·딕셔너리에는 쓰지 않는다.
- **레벨 0 이하는 꺼진 것이다.** 발동·보정이 없고 `Game.Owned` 0, 빌려 쓰기로도 못 빌린다. 잠깐 꺼지는 조각을 레벨 0으로 둔다. 원작 레벨이 ★0부터면 레벨 필드 = ★ + 1(꺼지면 0).
- **가진 쪽** = 그 목록을 품은 객체. `run › relics`면 `run`, `run › hero.perks`면 `hero`, 앞마디에 `[]`를 쓴 `run › party[].traits`면 동료마다.

### 2-2. 발동과 결과

- [필수] 판 값을 바꾸는 패시브 효과는 이벤트 받기·행동 직전 이벤트로 발동시킨다. 그렇게 발동한 결과는 그 행동 안에서 돈다. 조건 충족만의 발동은 값이 바뀐 행동이 끝난 뒤의 평가에서 돈다(행동 밖). 주기는 따로 행동 하나로 돈다.
- **컨텍스트**: `User` = 가진 쪽(놓인 것마다면 그 요소), `Picked` = 가진 쪽 하나, `Owner` = 패시브 효과 ID, `Event`, `IsIntercept`, `Power` = 효과 배율. 결과 `대상에게 효과`의 대상을 비우거나 `사용자 자신`이면 가진 쪽이다. 가진 쪽이 `run`처럼 싸우는 개체가 아니면 대상 Block(`주인공` 등)으로 고른다.
- **효과 배율**: 발동마다(가진 쪽마다) 행동 직전 이벤트 `효과 배율`(`PowerIntent { ownerId, userId, multiplier = 1 }`)을 거쳐 `Power`에 둔다(곱하는 Block은 `Modules/Stats-Abilities.md` 5-6). `효과 배율`을 받는 패시브 효과 자신의 결과는 배율을 거치지 않는다(끝없이 돌지 않게). `[BindTo]` 코드가 수치를 직접 바꾸면 `c.Power`를 직접 곱한다.
- **가진 쪽 필드**(`holderField`): 그 필드가 가진 쪽 id일 때만 발동한다. 가진 쪽에 `id`가 있어야 한다. **`run`처럼 id가 없는 가진 쪽이면 이 칸을 채운 패시브 효과는 발동하지 않는다.** 행동 직전 이벤트 조건(`targetId 일치 hero`)으로 거르거나 가진 목록을 id가 있는 객체 안에 둔다.
- **침묵**: 가진 쪽에 `silencesPassives` 상태 효과가 걸리면 그 가진 쪽의 패시브 효과는 발동·보정이 없고 `Game.Owned`도 0이다. 침묵한 조각은 빌려 쓰기로도 못 빌린다. 액티브 효과까지 막으려면 행동 직전 이벤트 `사용` 막기를 함께 건다.
- **스위치 패시브 효과**: 발동·결과·보정·주기가 다 없어도 된다. 가졌는지만 `Game.Owned(id) > 0`으로 메인 룰이 읽는다(Four Fingers). 검증 오류가 아니다.
- **얻기·잃기** = 가진 목록에 ID를 넣고 빼기(결과 `플레이어 데이터에 주기`·`가중치 표에서 주기`·`가중치 표에서 고르기`, 코드 `run.relics.Add(id)`). 객체 목록이면 조각을 넣는다(`run.jokers.Add(new Joker { id = Game.NewId("joker"), joker = id })`). 딕셔너리면 가중치 표에서 같은 ID를 다시 고를 때 +1(레벨업). 등록을 바꿀 일이 없고 Undo·저장·멀티가 따라온다.
- 상태 효과와 달리 지속·중첩·만료가 없다.

### 2-3. `perElement`(놓인 것마다)

놓인 순서가 결과를 바꾸는 조각(조커·참·보드 유닛)에 켠다.

- 가진 쪽 = 목록의 요소 하나하나. `User`·`Picked`·`사용자 자신`이 그 조각이다.
- **같은 목록(플레이어 데이터와 필드가 같음)을 보는 `perElement` 패시브 효과끼리는 목록 순서대로 섞여서 발동한다.** DB 순서가 아니다. "+4"가 왼쪽·"×2"가 오른쪽이면 (1 + 4) × 2 = 10, 바꾸면 1 × 2 + 4 = 6. 순서가 목록 순서와 다른 게임(열 우선)은 목록을 그 순서로 담는다.
- 행동 직전 이벤트면 `order`가 먼저고, 같은 `order` 안에서 목록 순서다.
- 같은 조각이 둘이면 각자 발동한다.
- 경로가 여러 목록이면(`wands[].slots`) 첫 목록 전부 → 둘째 차례다.
- 발동 도중 앞 칸의 결과가 뺀 요소는 돌지 않는다. 도중에 새로 놓인 요소는 이번 순간에 돌지 않는다.
- `perElement`를 끈 패시브 효과는 섞이지 않고 가진 쪽마다 한 번, 등록 순서로 돈다.
- 조건 충족만의 발동은 섞지 않는다. 순서가 중요하면 이벤트 받기·행동 직전 이벤트로.
- 가진 쪽 필드는 그 요소의 `id`와 비교한다.

### 2-4. `rules`(발동 더(다른 순간))

- 같은 패시브 효과가 순간마다 다른 결과를 낼 때 줄마다 트리거 + 결과를 더한다. 본 발동(`trigger` → `outcomes`)이 첫 줄이다.
- 줄마다 따로 검사해 참인 줄의 결과를 낸다. 가진 쪽·가진 쪽 필드(패시브 효과에 하나)·목록 순서는 본 발동과 같다.
- 같은 순간에 맞는 줄이 여럿이면 위 줄부터. 이벤트를 받는 순간에는 조건 충족 잎이 없는 줄이 먼저다("처치마다 `counter` +1"과 "처치 AND `counter` ≥ 3이면 보상·0"을 같은 이벤트에 걸어도 +1이 먼저).
- 쌓기(`필드 바꾸기`) · 거르기(`사용자 필드 검사`) · 쓰기(값 틀 `{user:경로}`) · 되돌리기(`필드 바꾸기` 값으로 바꾸기 0)를 줄로 나눠 코드 없이 만든다.
- `[BindTo]`는 본 발동의 결과만 바꾼다. `rules`의 결과는 DB 그대로 돈다.

### 2-5. `pulse`(주기)

- `pulse` 또는 `pulseByLevel`(1레벨부터, 넘치면 마지막 값, 있으면 먼저)이 0보다 크면 가진 동안 게임 시간 그 초마다 **가진 쪽마다** `outcomes`를 낸다. 트리거가 없어도 된다. 놓인 것마다면 조각마다 자기 레벨의 주기다.
- **경계는 시계 기준이다.** 게임 시각 0부터 N초 단위(2·4·6초 …)에 낸다. 얻은 때부터 세지 않아 첫 결과까지가 N초보다 짧을 수 있다. 멈추기·앞당기기·다시 세기는 없다(상태 효과의 주기는 건 때부터 센다).
- 프레임 끝(고정 틱이면 틱마다)에 행동 하나("패시브 효과 주기" `PassivePulseRun`, 개발자)로 낸다. 여러 번 넘었으면 넘은 만큼(가진 쪽마다 최대 8번).
- 앞 가진 쪽의 결과가 가진 쪽을 빼거나 껐으면(침묵·레벨 0) 그 주기를 내지 않는다. 밀린 회차 도중 사라진 조각도 남은 회차를 내지 않는다.
- 결과가 실패하면 그 회차가 바꾼 것만 되돌리고(행동 "패시브 효과 주기(실패 감싸기)", 경고 "패시브 효과 '…'(가진 쪽 id)의 주기 결과가 실패해 그것이 바꾼 것만 되돌렸습니다 — (이유)") 그 가진 쪽의 남은 밀린 회차는 버린다. 다른 가진 쪽은 그대로 내고, 실패한 것은 다음 경계에서 다시 낸다.
- 게임 시계가 옮겨지면(판 불러오기, Undo로 시간 규칙 행동을 되돌림, 스냅샷 되감기) 그 시각까지의 주기는 낸 것으로 본다. 앞으로 크게 옮겨도 한꺼번에 내지 않는다.
- 주기에는 `Event`가 없고(`null`) 가진 쪽 필드도 보지 않는다.

### 2-6. `modifiers`(가진 동안 스탯 보정)

- 줄마다 `attribute` · `kind`(플랫·퍼센트·독립 곱) · `value` · `perLevel` · `byLevel` · `target` · `receiverWhen`.
- 그 레벨의 값: `byLevel`이 있으면 레벨 번째 값(1레벨부터, 넘치면 마지막 값, `value`·`perLevel`은 안 봄). 없으면 `value`, `perLevel`을 켜면 값 × 레벨.
- **저장하지 않는다.** `Game.Attribute`·`Game.Modifiers`로 읽을 때마다 가진 목록을 보고 계산한다. 잃으면 저절로 빠지고 Undo와 따로 놀지 않는다. 그래서 `Game.RemoveModifiers` · `session.Attributes.Remove`로 떼지지 않고 `$modifiers`에도 없다. 빼려면 가진 목록에서 ID를 뺀다. 침묵·레벨 0인 가진 쪽은 보태지 않는다.
- 계산은 저장된 Modifier와 같다(같은 칸끼리 더하고 칸끼리 곱한다). `Game.Modifiers(대상, 스탯)`에 `source` = 패시브 효과 ID, `id` = `"passive:ID"`로 보인다.
- **받는 쪽**: 비우면 가진 쪽(놓인 것마다면 그 요소). `modifierTarget`에 객체 경로(`hero`)를 적으면 그 객체, `party[]`면 그 모두. 줄의 `target`은 그 줄만. 받는 쪽은 `id`가 있어야 한다 — **가진 목록이 `run › relics`면 `run`에 id가 없으니 `modifierTarget`에 `hero`를 적는다.** 경로에 거르기를 쓰면 그 원본의 조각만(`buildings[template=lens]`).
- **`receiverWhen`**(줄마다): 받는 대상 하나하나를 사용자로 조건을 본다. 참인 대상만 받는다("불 속성 동료만 공격 +2"). `modifierWhen`은 가진 쪽을, `receiverWhen`은 받는 쪽을 본다.
- **`modifierWhen`**(보정 조건): 조건 충족 잎의 Trigger(`AND`·`OR`·`NOT`). 읽을 때마다 가진 쪽마다 검사해 참인 가진 쪽의 보정만 붙는다(Fury `자리 검사`, `사용자 필드 검사` `kills` 이상 40). 조건이 같은 스탯을 다시 읽어 되돌아오면 그동안은 거짓/없는 것으로 본다(고리 끊기).
- 가진 목록이 **플레이어마다 데이터**(`army`)면 모든 플레이어 몫을 훑고 받는 쪽은 같은 몫 안에서만 찾는다.
- 보정 줄을 더하고 빼는 것(값)은 개발자, 줄 안의 `receiverWhen` Block을 붙이고 바꾸는 것은 AI다.
- **`stacking`(여럿일 때)**: 가진 쪽 여럿이 한 받는 쪽에 보탤 때. 예 `byLevel` 3·6·10, 레벨 2와 3 사본 둘:

| `stacking` | 값 | 예 |
|---|---|---|
| `레벨을 더해 한 번`(`SumLevels`, 기본) | 레벨 합의 값 | 레벨 5 → 10(넘치면 마지막 값) |
| `가진 쪽마다 값을 더함`(`SumValues`) | 가진 쪽마다 값을 더한다 | 6 + 10 = 16 |
| `가장 높은 레벨 하나만`(`Highest`) | 가장 높은 레벨의 값 | 10([고유]) |

### 2-7. 빌려 쓰기

결과 `빌려 쓰기`(`BorrowOutcome`)는 다른 조각의 패시브 효과를 지금 순간으로 한 번 더 낸다(Blueprint·Brainstorm).

- 칸은 `targets`(빌릴 조각, 대상 Block — `자리로 고르기` 오른쪽·목록 맨 처음, `Modules/Grid-Placement.md`). '놓인 것마다' 패시브 효과의 결과에 둔다(아니면 사용자 `run`이 목록에 없어 빌릴 것이 없다).
- 고른 조각의 패시브 효과는 `matchField`·`matchVia`로 찾는다(여럿이면 모두). 빌려 쓰는 조각 자신, 꺼진 조각(빈 칸·침묵·레벨 0 이하), 글자 목록·딕셔너리로 가진 것은 못 빌린다. 직접 발동하지 않는 조각은 빌려도 발동하지 않는다.
- 빌린 패시브 효과의 발동(본 발동과 `rules` 줄마다)을 **원본 조각을 가진 쪽으로** 지금 순간에 검사한다. 그래서 빌리는 쪽의 발동과 원본의 발동이 모두 그 순간에 참이어야 한다(조건 충족만으로 발동한 결과에서는 이벤트 받기 패시브 효과를 못 빌린다). 여러 순간을 따라 하려면 빌리는 쪽의 발동을 `OR`로 묶는다.
- **가진 쪽 필드는 빌리는 쪽 기준이다.** 빌린 패시브 효과의 `holderField`는 빌리는 조각의 `id`와 비교한다. 빌린 결과 안에서 또 빌리면 처음 빌린 조각(그 차례의 조각)과 비교한다.
- 결과의 `User` = **원본 조각**(`{level}`·원본 필드를 읽고, 자리 Block도 원본의 자리로 센다), `Owner` = 빌린 패시브 효과 ID, `c.IsBorrowed`가 참이다.
- 효과 `필드 바꾸기`는 빌려 쓰는 중에 **원본 자신의 필드는 바꾸지 않는다**(쌓이는 값은 원본이 직접 발동할 때만). 다른 대상의 필드는 바꾼다. `[BindTo]` 코드가 원본의 쌓이는 값을 바꾸면 `if (c.IsBorrowed) …`로 직접 거른다.
- 서로 빌리는 고리는 끊는다(빌려 쓰는 중인 같은 패시브 효과·같은 원본은 다시 안 빌린다).
- 빌리는 것은 결과뿐이다. 원본의 `modifiers`는 빌리지 않는다.

## 3. 패시브 효과 — 에디터에서

항목 · Block 조립은 AI가 DB 반영 스크립트로 한다(`EditorDatabase.Staging.Add(typeof(PassiveData), "thornArmor")`, 접두어 `passive`). 적용되면 `GameIds.Passive.ThornArmor`가 생긴다(다시 컴파일 뒤). 개발자는 통합 모니터 › DB에서 값을 바꾼다.

| 칸 | 툴팁 | 값 |
|---|---|---|
| `ownerKey` · `ownerPath` | 가진 목록(플레이어 데이터) · 필드 | 기본 `run` · `relics`. 비우면 값 전체. 앞마디 `[]`면 가진 쪽 여럿 |
| `matchField` · `matchVia` | 일치 필드 · 원본에서 읽기 | 요소의 필드 이름(`joker`, `traits`) · 원본 클래스의 필드(`passives`). 요소의 ID가 곧 패시브 효과 ID면 비운다 |
| `perElement` · `levelField` | 놓인 것마다 · 레벨 필드 | 끔(기본) · 요소의 숫자 필드(`level`) |
| `trigger` · `holderField` | 발동 · 가진 쪽 필드 | 이벤트 받기 · 조건 충족 · 행동 직전 이벤트. 보정·주기만 쓰면 비운다 |
| `outcomes` | 결과 | 결과 종류 전부(행동 직전 이벤트 고치기·빌려 쓰기 포함). 주기도 이 칸 |
| `rules` | 발동 더(다른 순간) | 줄마다 트리거·결과 |
| `pulse` · `pulseByLevel` | 주기(초) · 레벨별 주기 | 기본 0 · `2`, `1`처럼 레벨마다 |
| `modifiers` | 가진 동안 스탯 보정 | 줄마다 `attribute` · `kind` · `value` · `perLevel` · `byLevel` · `target` · `receiverWhen` |
| `modifierTarget` · `modifierWhen` | 보정 받을 대상 · 보정 조건 | 객체 경로(`hero`, `party[]`) · 조건 충족만 |
| `stacking` | 여럿일 때 | 기본 `레벨을 더해 한 번` |
| `icon` | 아이콘 | 규칙은 안 본다. 화면 코드가 그린다 |

- 결과를 코드로 쓰려면 그 ID에 `[BindTo]`(코드가 `outcomes`를 대신한다). 템플릿 `ToDefinition()`이 연결을 확인하므로 `BoundOutcomes` 확인을 따로 쓰지 않는다.
- 검증 오류: "가진 목록의 플레이어 데이터를 고르세요." / "발동 더 N번째 줄에 트리거가 없습니다." / "주기(초)는 0 이상이어야 합니다(…)." / "가진 동안 스탯 보정 N번째 줄의 스탯(숫자 필드 이름)이 비어 있습니다." / "빌려 쓰기: 빌릴 조각을 고르는 대상 Block을 넣으세요(…)." 경고: "결과가 없습니다." / "발동(트리거)도 주기도 없어 결과가 돌지 않습니다. 가진 동안 스탯 보정만 쓰려면 결과를 비우세요." / "레벨별 주기(초)가 모두 0이라 …".
- 통합 모니터: 결과는 "결과: …"(출처 `Passive`), 주기는 행동 "패시브 효과 주기". 지금의 모든 값에서 가진 목록에 ID를 넣고 빼며 시험한다. 보정은 `Game.Attribute`·`Game.Modifiers`로 확인한다.

## 4. 패시브 효과 — 코드로

```csharp
int relics = Game.Owned(GameIds.Passive.Anchor);                 // 모든 가진 쪽의 합
int level  = Game.Owned(GameIds.Passive.Bloodlust, run);         // 그 가진 쪽만(객체 또는 id)
int jokerLv = Game.Owned(GameIds.Passive.PlusMult, joker);       // perElement: 그 조각의 레벨
bool four  = Game.Owned(GameIds.Passive.FourFingers) > 0;       // 스위치
```

| 멤버 | 뜻 |
|---|---|
| `int Owned(string passiveId, object holder = null)` | 레벨(2-1 표). 침묵·레벨 0 이하·없는 ID는 0. 값을 안 바꾸므로 화면 코드에서도 읽는다 |
| `bool BorrowPassive(string passiveId, object lender)` | 빌려 쓰기를 코드로(2-7과 같은 규칙). 결과·`[BindTo]` 안처럼 지금 순간이 있을 때만(밖이면 `false`) |

| `PassiveDefinition` | DB 칸 |
|---|---|
| `Id` · `DisplayName` · `OwnerKey` · `OwnerPath` · `MatchField` · `MatchVia` · `PerElement` · `LevelField` | 같은 이름의 칸 |
| `When` · `HolderField` · `Outcomes` | `trigger` · `holderField` · `outcomes` |
| `Rules`(`List<PassiveRule { When, Outcomes }>`) | `rules` |
| `Pulse` · `PulseByLevel`(`PulseAt(레벨)`) | `pulse` · `pulseByLevel` |
| `Modifiers`(`PassiveModifier`, `At(레벨)`) · `ModifierTarget` · `ModifierWhen` · `Stacking`(`PassiveStacking.SumLevels`·`SumValues`·`Highest`) | `modifiers` · `modifierTarget` · `modifierWhen` · `stacking` |

- `session.Passives`(`PassiveSystem`): `Define`(같은 ID면 바꾼다, 발동도 등록) · `Find` · `Definitions` · `Owned(id, holder)` · `ModifiersFor(대상, 대상 id, 스탯)` · `Borrow(id, 원본, 순간)` · `MatchingFor(조각)`. 세션을 직접 만들면: `foreach (var passive in GameDatabase.Load().All<PassiveData>()) session.Passives.Define(passive.ToDefinition());`
- `ToDefinition()`은 `[BindTo]`가 있으면 `Outcomes`만 그 코드로 바꾼다(`Rules`는 그대로).
- 레벨은 값 틀 `{level}`·`{level:2/4/7}`, 조각 필드는 `{user:경로}`로 코드 없이 읽는다. 코드로는 `Game.Owned(c.Owner, c.User)`·`((Joker)c.User).mult`. 값 틀 `{stacks}`는 상태 효과의 중첩이라 패시브 효과에서는 0이다.
- 아이콘은 DB 항목에만 있다(`All<PassiveData>()`에서 ID로 찾는다).

## 5. 패시브 효과 — 상황별

카드 던전 형식(`run` = `RunState`, `hero`(id `hero`), `relics`, 행동 직전 이벤트 `피해`(`DamageIntent`))이다.

| 기획 | 조립 | 짚을 것 |
|---|---|---|
| 닻: 전투 첫 턴에 방어도 8 | `run › relics`, 트리거 `턴 시작` + 조건 `turn 일치 1`, 결과 대상 `주인공` → `방어도` 8 | 가진 쪽 `run`이라 대상을 비우면 주인공이 아니다. `run › hero.relics`로 두면 비워도 된다 |
| 가시 갑옷: 주인공이 받는 피해 −5 | `run › relics`, 행동 직전 이벤트 `피해` 받기 + 조건 `targetId 일치 hero`, 고치기 `amount` 더하기 -5 | "주인공이 맞을 때만"은 가진 쪽 필드가 아니라 조건으로(`run`은 id 없음). 레벨만큼이면 가진 목록을 딕셔너리(`run › perks`)로 두고 `-{level}`·`-{level:2/4/7}` |
| 동료 특성 '중갑' −2 | `run › party[].traits`, `피해` 받기, `holderField` `targetId`, `amount` 더하기 -2 | 동료마다 따로 검사, 맞은 쪽만 발동 |
| 처치마다 체력 + 레벨 | `run › perks`(딕셔너리), `적 처치` 받기, 결과 `[BindTo]`(아래) | 레벨업은 `가중치 표에서 고르기`(`key` `run`, `path` `perks`) — 고른 키 +1 |
| 조커 +4 배수 · ×2 배수 | `run › jokers`, `matchField` `joker`, `perElement` 켬, 행동 직전 이벤트 `점수` 받기, `mult` 더하기 4 / 곱하기 2 | 칸 순서로 섞인다(2-3). `order`는 같게. 단계마다 이벤트를 쏘고 판 데이터의 배수를 바꾸는 길(`Modules/Grid-Placement.md` '조커 칸')도 된다 — 한 게임의 조커는 모두 한 길로 만든다 |
| 힘의 부적 +2/3/4/6 | `run › relics`(딕셔너리), 트리거 비움, `modifiers` `attack` 플랫 `byLevel` 2·3·4·6, `modifierTarget` `hero` | 레벨 7이면 6(넘치면 마지막). 같은 양이면 `value` 2 + `perLevel` |
| Blueprint · Brainstorm | 조커 형식, 트리거 = 따라 할 조커와 같은 순간, 결과 `빌려 쓰기` → `자리로 고르기`(`origin` 사용자, `list` `run › jokers`, `direction` `오른쪽` / `목록 맨 처음`) | `plusMult·blueprint·timesMult` = 20. 맨 왼쪽 Brainstorm은 자기라 안 빌린다 |
| Green Joker | 조커 형식. 본 발동 `점수` → `mult` 더하기 `{user:mult}`. `rules` `손 냄` → 사용자 `필드 바꾸기` `mult` +1, `버림` → -1(`clampZero`) | Blueprint가 빌리면 점수 때 원본 배수를 한 번 더, 쌓기는 원본만 |
| Loyalty Card | 본 발동 `손 냄` → `counter` +1. `rules` `점수` AND `사용자 필드 검사`(`counter` 이상 6) → `mult` 곱하기 4 + `counter` 값으로 바꾸기 0 | 판·웨이브마다 N번도 같은 모양(`uses` 미만 10 + 시작 때 0으로) |
| Fury | `run › board`, `matchField` `traits`, `perElement`, `modifiers` `attack` 플랫 3, `modifierWhen` `자리 검사`(열 우선 보드면 `같은 열에 혼자`, 레인을 줄로 담았으면 `같은 줄에 혼자`) | 옮기면 다음에 읽을 때 붙고 빠진다 |
| 같은 아티팩트 둘 | `run › bag`, `matchField` `artifact`, `perElement`(원본이 DB › 인스턴스면 `matchVia`도 — `Modules/Gimmicks.md` 1절), `levelField` `level`, `byLevel` 3·6·10, `modifierTarget` `hero`, `stacking` `가진 쪽마다 값을 더함` | 2-6 표 |
| 동전 주머니: 5초마다 골드 +1(레벨 2면 3초) | `run › relics`(딕셔너리), 트리거 비움, `pulseByLevel` 5·3, 결과 `플레이어 데이터에 주기 · run › gold` 1 | 게임 시각 5·10·15초 …에 낸다 |
| 원본에서 읽기(Foxee) | 인스턴스 `foxee`(`Card.passives` = `wild`, `teeth`). 패시브 효과 `run › board`, `matchField` `card`, `matchVia` `passives`, `perElement` | 놓을 때 `new Unit { id = Game.NewId("unit"), card = "foxee" }`만. 원본을 고치면 놓인 조각도 따른다 |

```csharp
[BindTo(GameIds.Passive.Bloodlust)]
static void Bloodlust(EnemyKilled e, TriggerContext c)
{
    var level = c.Game.Owned(c.Owner, c.User);        // 이 가진 쪽의 레벨
    var hero = c.Game.Data().Run.hero;
    hero.hp = Math.Min(hero.maxHp, hero.hp + level);
}
```

## 6. 고유 DB 종류 만들기

### 6-1. 에디터에서

- `[Database]`의 이름으로 탭이 생긴다(예: **진행** 그룹 **퀘스트**).
- 항목 추가·삭제·ID 바꾸기와 Block 조립은 AI가 DB 반영 스크립트로 한다(`EditorDatabase.Staging.Add(typeof(QuestData), "quest.slimes")`). 개발자는 통합 모니터 › DB에서 값을 바꾼다.
- DB ID는 모든 종류에서 하나뿐이다(퀘스트 ID가 도전과제 ID와 겹칠 수 없다).
- Trigger·결과 칸은 기본 기능과 같은 편집기·검증으로 그려진다. 목록에는 잠금에 있는 종류만 나온다.

### 6-2. 클래스와 칸

```csharp
[Database("퀘스트", Group = "진행", Order = 30, IdPrefix = "quest")]
public class QuestData : GameData
{
    [FieldLabel("선행 퀘스트"), DataRef(typeof(QuestData))] public string requires = "";
    [FieldLabel("트리거"), SerializeReference, TriggerSlot(TriggerKinds.Event | TriggerKinds.Condition)]
    public Trigger trigger;
    [FieldLabel("결과"), SerializeReference, OutcomeSlot(OutcomeKinds.PlayerData | OutcomeKinds.Coded | OutcomeKinds.Targeted)]
    public List<Outcome> outcomes = new List<Outcome>();

    public override void ValidateData(IValidationContext context)
    {
        if (trigger == null) context.Error("트리거가 없습니다(언제 완료되는지).");
        else trigger.Validate(context);
        foreach (var outcome in outcomes)
            if (outcome == null) context.Error("비어 있는 결과 칸이 있습니다.");
            else outcome.Validate(context);
    }
}
```

- `[Database]`: 첫 값 = 부르는 이름, 그 밖 `Group` · `Order` · `IdPrefix` · `Single` · `Hidden`(`Modules/DB-Editor.md` 7절).
- `GameData`가 `Id`와 `ValidateData`를 준다. 표시 이름 필드는 두지 않는다(ID가 이름, 글은 텍스트 표).
- `Trigger` 칸에는 `[SerializeReference]`가 꼭 있어야 한다(추상 형식). `[TriggerSlot]`은 등록해서 감시하는 기능이면 `Event`·`Condition`만 허락한다(`Use`는 `Game.Use`의 사용 조건에서만 참이라 감시로는 발동하지 않는다).
- `[TriggerSlot]`·`[OutcomeSlot]`의 종류·`Fixed`, 규칙 여러 줄(`List<TriggerRule>`)은 `Modules/Triggers-Outcomes.md` 6-5. `Record`를 허락하면 로그 칸이 비었을 때 아무것도 기록하지 않고 경고만 남으니 `ValidateData`로 검사한다.
- **항목은 원본이다** — 읽기만 하고, 게임 중에 바뀌는 값은 플레이어 데이터에 둔다. 규칙에서는 `Game.Entry<QuestData>(id)`(없거나 형식이 다르면 null), 모두는 `Game.Entries<QuestData>()`(하나만 두는 설정 종류는 `.FirstOrDefault()`)로 읽는다. 런타임이 게임을 켤 때 채운다.
- 여러 항목이 공유하거나 개발자가 따로 관리할 기능은 인스턴스 필드가 아니라 DB 종류(`GameData`)로 만든다.

### 6-3. 등록 함수는 Rules에, 연결은 Bootstrap에

- 등록 함수(`QuestRules.Register(session, quests)`)는 Rules에 두고(서버도 세션을 만든 뒤 같은 함수를 부른다), 연결 한 줄만 Client의 `Bootstrap.RegisterRules`에 둔다.
- `Bootstrap.RegisterRules`는 `GBibleRuntime.SessionCreated`에 연결되어 **모든 세션**(화면 · 멀티 서버 · 시험 모드 · 매칭 방)이 DB로 만들어진 직후(정의가 끝난 뒤, 새 판 행동보다 먼저) 불린다. `Started`(화면 세션만)에 두면 멀티 서버에서 감시가 빠진다.
- 기능마다 `[RuntimeInitializeOnLoadMethod]`·`SessionCreated +=`를 따로 두지 않는다(연결이 흩어지고 테스트가 같은 등록을 못 부른다).
- Unity 안의 멀티 서버·방 세션은 `Bootstrap.RegisterRules`가 이미 부르므로 또 부르지 않는다.

### 6-4. 감시 — `session.Triggers.Register(owner, when, repeat, fire)`

- 서명·선택 인자(`holders`·`orderedHolders`·`orderGroup`)·`Unregister`·`Touch`는 `Modules/Triggers-Outcomes.md` 6-4(`repeat`와 검사하는 때는 그 문서 4-1·5-4). `owner` = 항목 ID(컨텍스트 `Owner`), `when`이 `null`이면 아무것도 안 한다.
- **등록할 때 이미 참인 조건은 발동하지 않는다.** 소급하려면 등록 뒤 `session.Triggers.Watcher.EvaluateAll()`.
- `fire` 안의 `Game.Do`·`Game.Use`는 이벤트를 쏜 행동의 일부로 실행된다. 조건 충족으로 발동했으면(행동이 끝난 뒤) 새 행동이 된다.

### 6-5. 결과 실행 · `[BindTo]` 확인 · 완료 저장

- 결과는 `session.Triggers.RunOutcomes(결과들, moment, "Quests")`로 실행한다. `outcome.Run(…)`을 직접 부르지 않는다(컨텍스트가 Block에 보이고 Journal "결과: …"가 남는다).
- **`[BindTo]`는 직접 확인한다**: `IEnumerable<Outcome> outcomes = BoundOutcomes.Has(id) ? BoundOutcomes.Create(id) : quest.outcomes;`. 스스로 확인하는 것은 기본 기능과 템플릿 선택 요소(`ToDefinition`·`ToUsable`)뿐이다. 빠뜨리면 에디터에는 잠겨 보이는데 숨은 예전 결과가 돈다.
- **완료는 기능이 플레이어 데이터에 저장한다**(메타 구역이면 프로필). 시작할 때 이미 완료한 것은 등록하지 않는다. 저장하지 않으면 `repeat: false`는 세션 안에서만 한 번이라 다음 실행에서 또 발동한다.
- `using (session.Data.Permanent()) { … }` 안의 변경은 Undo 이력에 들어가지 않는다("완료와 보상은 Undo로 취소되지 않는다", 도전과제 방식). `repeat: false` 감시는 발동하면 끝나므로 완료를 Undo로 되돌리게 두면 다시 완료할 길이 없다.
- 멀티에서는 완료 · 횟수를 메타 구역이 아니라 '플레이어마다' + '방이 끝나도 서버에 남김' 값에 둔다(메타 구역은 서버 전체가 함께 쓴다 — `Modules/Multiplayer.md` 4절). 감시는 `repeat: true`로 걸고 사람마다 이미 완료했는지 본다(`repeat: false`면 한 사람이 완료할 때 끝난다).
- 행동이 실패하거나 미리보기면 `Permanent()` 안의 변경도 취소되고 반복 아닌 감시도 되살아난다.

## 7. 예제 — 퀘스트 · 반복 미션 · 단계 퀘스트

### 7-1. 퀘스트(6-2의 `QuestData`)

```csharp
[Serializable] public class QuestLog { public List<string> done = new List<string>(); }   // 플레이어 데이터 "quest.log", 메타
[GameEvent("퀘스트 완료")] public class QuestCompleted { public string questId; }

public static class QuestRules
{
    const string LogKey = "quest.log";

    public static void Register(GameSession session, IEnumerable<QuestData> quests)
    {
        if (quests == null || !session.Data.IsDefined(LogKey)) return;
        var all = quests.ToList();
        foreach (var quest in all) Watch(session, quest, all);
        session.Triggers.Watcher.EvaluateAll();           // 이미 조건을 넘은 퀘스트도 완료
    }

    static void Watch(GameSession session, QuestData quest, List<QuestData> all)   // 미완료 + 선행을 마친 것만
    {
        var log = session.Data.Get<QuestLog>(LogKey);
        if (log.done.Contains(quest.Id) || session.Triggers.IsRegistered(quest.Id)) return;
        if (!string.IsNullOrEmpty(quest.requires) && !log.done.Contains(quest.requires)) return;

        var id = quest.Id;
        IEnumerable<Outcome> outcomes = BoundOutcomes.Has(id) ? BoundOutcomes.Create(id) : quest.outcomes;
        session.Triggers.Register(id, quest.trigger, repeat: false, fire: moment =>
        {
            if (session.Actions.IsPreviewing || session.Data.Get<QuestLog>(LogKey).done.Contains(id)) return;
            session.Journal.Append(JournalKind.System, "Quests", $"퀘스트 완료: {id}");
            using (session.Data.Permanent())
            {
                session.Data.Modify<QuestLog>(LogKey, l => l.done.Add(id));
                session.Triggers.RunOutcomes(outcomes, moment, "Quests");
                session.Events.Publish(new QuestCompleted { questId = id });
            }
            foreach (var next in all.Where(q => q.requires == id)) Watch(session, next, all);   // 다음 퀘스트 열기
        });
    }
}
// Client/Bootstrap.cs의 RegisterRules: QuestRules.Register(session, GameDatabase.Load()?.All<QuestData>());
```

- UI 진행도: `quest.trigger.TryGetProgress(session, out var now, out var goal)`(조건 잎이 있을 때).

### 7-2. 반복 미션 — 판마다 · 하루마다 한도

- `repeat: true`면 발동마다 결과가 돈다. 한도는 **횟수를 담는 플레이어 데이터가 언제 비워지느냐**다. 세션 구역이면 새 판에 비워져 "판마다 N번". 하루 N번은 메타 구역 + 날짜가 바뀌면 직접 비운다.
- 날짜는 `Game.Day(초기화 시각)`로 본다. 행동 안에서는 그 행동이 시작한 시각 하나라 Undo·다시 돌리기·멀티에서 같은 날이다. 시간대는 `SessionOptions.TimeZone`(비우면 이 컴퓨터). 주마다는 `Game.Week(…)`.

```csharp
// DailyLog { long day = -1; Dictionary<string, int> counts } — 플레이어 데이터 "daily.log", 메타
session.Triggers.Register(id, mission.trigger, repeat: true, fire: moment =>
{
    var log = session.Data.Get<DailyLog>("daily.log");
    var today = session.Game.Day(4);                                   // 새벽 4시에 하루가 바뀐다
    if (log.day != today) { log.day = today; log.counts.Clear(); }
    log.counts.TryGetValue(id, out var n);
    if (n >= mission.maxPerDay) return;                                // 오늘의 한도
    log.counts[id] = n + 1;
    session.Triggers.RunOutcomes(outcomes, moment, "Daily");
});
```

- 화면의 "오늘 남은 횟수"도 같은 비교다(`log.day != Game.Day(4)`면 오늘 0번. 행동 밖의 `Game.Day`는 지금 시각).
- 이 모양은 이벤트 받기 트리거에만 쓴다(이벤트를 쏜 행동 안에서 돌아 횟수·보상이 그 행동의 Undo 단위가 된다). 조건 충족 트리거는 행동 밖에서 발동하므로 `fire`에서 `Game.Do(행동)`으로 바꾼다.

### 7-3. 단계 퀘스트 · Unity 없이

- 단계: `List<TriggerRule> steps` + 플레이어 데이터 `chain.log`(`Dictionary<string, int> step`, 메타). 지금 단계의 `when`만 `repeat: false`로 등록하고, 발동하면(미리보기·이미 넘긴 단계면 건너뜀) `Permanent()` 안에서 단계 +1과 `RunOutcomes(rule.then, …)` 뒤 다음 단계를 등록한다. 단계 줄을 더하고 조립하는 것은 구조라 AI가 반영 스크립트로 한다.
- 서버·테스트: `new GameSession()` → `session.Data.Define("quest.log", DataZone.Meta, new QuestLog())` → 같은 등록 함수. Trigger·결과를 코드로 만들어 직접 `Register`해도 된다(`new EventTrigger { eventType = typeof(QuestCompleted).FullName }`).
- 규칙이 `Game.Entry`로 항목을 읽으면 테스트가 넣는다: `ScriptableObject.CreateInstance<QuestData>()` → **`EditorAssignId("quest.first")`로 ID를 붙인 뒤** 칸을 채우고 `session.Entries = id => …` · `session.EntriesOfType = type => …`. 끝(finally)에서 `Object.DestroyImmediate`. 인스턴스 원본은 `session.DefineInstance(id, 원본)`.

## 8. 주의할 점

- `modifiers`의 스탯 칸(`attribute`)은 글자라 오타를 검증이 못 잡는다. 오타면 보정이 조용히 안 붙는다.
- 고유 기능의 `fire` 안에서 하는 바깥 일(화면·소리·외부 전송)은 행동이 실패하거나 미리보기여도 취소되지 않는다. 미리보기(`session.Actions.IsPreviewing`)면 건너뛰고, 바깥 일은 성공한 바깥 행동 뒤(`session.Actions.Executed`, `Nested` 거짓)나 `SubscribeAfterAction`으로 한다.

