# 스탯 · 행동 직전 이벤트 · 비용 · 액티브 효과

캐릭터의 숫자(**스탯**)와 그 보정(**Modifier**), 일이 일어나기 **직전에** 내용을 고치거나 막는 단계(**행동 직전 이벤트**), 값을 내는 일(**비용**), "쓰는 순간" 발동하는 기능(**액티브 효과**·**사용 기능**)을 다룬다. 모두 행동 안에서 돌아 Undo·저장·멀티플레이가 그대로 따라온다.
효과 문장을 만들 수 있는지 판정할 때(1절), 스킬·아이템·버프·비용·"받는 피해 −5" 같은 효과를 만들 때, 선택 요소 템플릿을 들일 때(3절) 읽는다. 상태 효과의 칸과 동작은 `Modules/Statuses-Choices.md`, 패시브 효과는 `Modules/Custom-Features.md`.

| 용어 | 뜻 |
|---|---|
| 스탯 (Attribute) | `id`가 있는 객체의 숫자 필드(`public double attack;`). 필드 값이 기본값이다. 선언·등록은 없다. "Stat"은 로그(`StatData`·`session.Stats`)라서 섞지 않는다 |
| Modifier | 스탯 하나에 붙는 보정 한 줄: 대상 id · 필드 이름 · 칸 · 값 · 출처 |
| 칸 (`ModifierKind`) | `Flat`(+30) · `Percent`(0.2 = +20%) · `Multiply`(독립 곱, 0.5 = ×1.5) |
| 출처 (source) | Modifier를 붙인 쪽 ID(액티브 효과·장비·유물 …). 같은 출처를 한꺼번에 뗀다 |
| 행동 직전 이벤트 (코드 `Intent`) | 곧 일어날 일의 내용을 담은 클래스(`DamageIntent { targetId, amount, cancelled }`) |
| 행동 직전 이벤트 받기 (코드 `Intercept`) | 규칙 함수가 `Game.Intercept(…)`로 통과시키는 순간, 받는 쪽이 내용을 고치거나 막는 단계 |
| 규칙 함수 | 행동·Block·`[BindTo]`가 함께 부르는 프로젝트의 static 함수(`Rules.Damage`). 계산 순서와 행동 직전 이벤트 자리가 여기 있다 |
| 효과 배율 (Power) | 액티브 효과를 쓸 때·패시브 효과가 발동할 때 한 번 정하는 배율(기본 1). 기본 효과 Block이 곱한다 |
| 컨텍스트 (`TriggerContext`) | 발동한 순간의 정보: `User`(사용자·가진 쪽) · `Picked`(고른 대상) · `Owner`(항목 ID) · `Event` · `IsUse` · `IsIntercept` · `IsCheck`(미리 보기) · `Power` · `Session` · `Game` |

---

## 1. 효과의 문법 — 만들 수 있는 효과의 천장

기획서의 효과 문장은 네 부품으로 쪼갠다: **언제 + 누구에게 + 무엇을 + 안전장치**. 이것이 GBible이 표현하는 효과의 천장이다.

| 부품 | 종류 | GBible에서 |
|---|---|---|
| 언제 | 즉시 | 결과 Block · `[BindTo]` |
| | 발동("~하면") | 트리거: 이벤트 받기 · 조건 충족 · 사용 · 행동 직전 이벤트 받기 |
| | 지연("2턴 뒤") | 상태 효과의 끝날 때 결과 · 예약 `Game.ScheduleAfter`·`ScheduleOn` |
| | 지속("3턴 동안") | 상태 효과 · Modifier |
| | 가진 동안("유물을 가진 동안 +2") | 패시브 효과 `modifiers`(가진 동안 스탯 보정) |
| 누구에게 | 대상 고르기 | 대상 Block(기본 제공 7-6 · 자리로 고르기 · 프로젝트 `TargetSelector`) |
| | 화면이 판정한 대상(충돌·투사체·미니게임) | **판정 보고 행동**: 화면이 판정하고 결과(누가 누구를 맞혔나·성공 여부)를 행동 하나로 보낸다 |
| 무엇을 | 데이터 바꾸기 | 플레이어 데이터에 주기 · 효과 Block · 스탯 보정 |
| | 만들기·없애기·바꾸기(소환·제거·변신) | 효과 Block · `[BindTo]`(새 id는 `Game.NewId`, 여럿이면 `Game.NewIds`) |
| | "대신"·"막는다"·"−5" | 행동 직전 이벤트 받기 + 행동 직전 이벤트 고치기(값 틀, 5-3) |
| | 수치 배율("이 카드의 수치 2배") | 행동 직전 이벤트 `효과 배율` → `multiplier`(5-6) |
| | 선택 요구("카드 1장을 고른다") | `Game.Ask` · 결과 `선택 요구`(`Modules/Statuses-Choices.md`) |
| | 비용 | `Game.Pay` · 결과 `비용 내기`(6절) |
| | 되감기("이번 턴 처음으로", "한 전투에 3번 되감기") | `session.HistoryMark` · `session.UndoTo(지점)`(`Modules/Actions-Time.md`) |
| 안전장치 | 연쇄 제한 | 사슬 16단계에서 끊는다(`TriggerSystem.MaxDepth`) |

**판정 순서**:

1. 문장을 네 부품으로 쪼갠다. 모든 부품이 위 표의 칸에 들면 **문법 안**이다(만들 방법은 `Modules/Core.md`의 '무엇을 쓸지 고르는 순서').
2. 남는 것이 "양이 규칙으로 정해짐"(적 수만큼, 잃은 체력 2당 1%)뿐이면 `[BindTo]`이고 문법 안이다. 어느 부품에도 들지 않는 것은 효과가 아니라 화면 코드나 다른 시스템의 일이다.
3. 문법 안으로 보는 것: 판정 보고 행동(물리 충돌·투사체 반사·벽에 부딪힘·미니게임), 같은 세션 안의 되감기(`UndoTo`), 현실 시각(`Game.Now`), 큰 수(`BigNumber`).
4. **문법 밖**은 셋뿐이다 — 만들기 전에 표시하고 묻는다(`Modules/Gimmicks.md 4절`).
   - 저장을 넘는 되감기("어제 저장한 판으로") — 판 저장에 Undo 이력은 들어가지 않는다.
   - 난수를 다시 굴리는 되감기 — 되감으면 난수 상태도 돌아가 같은 행동은 같은 결과가 나온다.
   - 규칙이 화면의 결과 없이 물리 결과를 알아야 하는 것.

실시간 물리·이동은 화면 코드의 일이고 규칙은 판정 결과만 받는다. 위치·속도는 판 데이터에 넣지 않고, 한 번 정해지는 위치(폭발 지점)만 행동 필드로 넘긴다(실시간 묶음 `Strike { hits }` → `Modules/Actions-Time.md`).

| 기획 문장 | 언제 | 누구에게 | 무엇을 |
|---|---|---|---|
| "주인공이 받는 피해 −5" | 발동(피해 직전) | 그 피해 | 행동 직전 이벤트 |
| "도발: 적의 공격이 나에게 온다" | 발동(공격 직전) | 그 공격 | 행동 직전 이벤트(대상을 `{user}`로) |
| "화살이 닿은 적에게 10 피해"(실시간) | 즉시(판정을 받은 행동) | 화면이 판정한 적 | 데이터 바꾸기(판정 보고 행동) |

---

## 2. 핵심 규칙

- [필수] Modifier 붙이기·떼기(`Game.AddModifier`·`Game.RemoveModifiers`·효과 `스탯 보정`)와 `Game.Pay`·`Game.TryPay`는 행동 안에서 부른다(`TryPay`도 값을 바꾼다).
- 최종값은 `Game.Attribute`로 읽는다. 장비·버프 보정을 기본값 필드에 직접 더하지 않는다.
- 보정을 붙이는 곳은 셋이다: 가진 동안(장비·유물) = DB › 패시브 효과 `modifiers` · N턴 버프 = 상태 효과의 스탯 보정 · 그 둘로 안 되는 것만 코드가 `Game.AddModifier`.
- 장르 핵심 규칙 함수(피해·회복·죽음·사용·비용·뽑기 …)마다 행동 직전 이벤트 자리를 미리 둔다 — 나중의 기믹은 규칙 함수를 고치지 않고 DB 항목으로 더한다.
- GBible이 하는 일 다섯(사용·비용 지불·상태 효과 걸기·확률·효과 배율)은 행동 직전 이벤트 자리가 이미 있다. 그 일은 그 함수로만 한다(`Game.Use`·`Game.Pay`·`Game.ApplyStatus`·`Game.Chance`) — 직접 굴리거나 빼면 행동 직전 이벤트가 붙지 않는다.
- 행동 직전 이벤트를 받는 쪽은 행동 직전 이벤트만 고친다. 체력·골드 같은 게임 값은 행동 직전 이벤트에 실어 보내고 규칙 함수가 바꾼다.
- 줄이거나 막는 효과는 행동 직전 이벤트, 일어난 뒤의 반응(되받아치기·반사)은 이벤트 받기다.
- 개발자가 DB에서 읽고 고칠 효과(유물·버프·카드 효과)는 DB 항목(패시브 효과·상태 효과·액티브 효과)으로 만든다. 코드 직접 등록(5-5)은 어느 항목에도 속하지 않는 늘 켜진 규칙에만 쓴다.
- [필수] 직접 등록한 규칙의 켜짐·꺼짐을 행동 안에서 등록을 바꿔 정하지 않는다. 늘 등록해 둔 채 플레이어 데이터 조건(`AND 조건 충족`)으로 정한다.
- [필수] id는 형식이 달라도 겹치지 않게 한다(먼저 찾은 것이 쓰인다). 소환 개체 등은 `Game.NewId("unit")`로 만든다.

---

## 3. 선택 요소 — 템플릿 들이기

상태 효과·패시브 효과·액티브 효과의 **DB 종류(데이터 칸 클래스)는 GBible에 없고 프로젝트가 가진다**(상태 효과가 없는 게임도 있다). 엔진(걸기·중첩·가진 것 세기·`Game.Use`·행동 직전 이벤트·기본 Block …)은 GBible에 있다.

| 요소 | 템플릿 → 들일 곳 | 규격(엔진이 보는 것) | DB 탭 · ID 접두어 | 언제 들이나 |
|---|---|---|---|---|
| 액티브 효과 | `AbilityData.cs.txt` → `AbilityData.cs` | `IUsableData.ToUsable()` → `AbilityDefinition` | 액티브 효과 · `ability` | 쓰는 순간 발동하는 스킬·아이템 사용·버프 발동이 있다 |
| 패시브 효과 | `PassiveData.cs.txt` → `PassiveData.cs` | `IPassiveData.ToDefinition()` | 패시브 효과 · `passive` | 가지고 있으면 발동·보정(유물·특성·장비 효과·조커·콤보) |
| 상태 효과 | `StatusData.cs.txt` → `StatusData.cs` | `IStatusData.ToDefinition()` | 상태 효과 · `status` | 중첩·지속이 있는 버프·디버프, 쿨다운, 잠깐 켜지는 행동 직전 이벤트(이번 턴 비용 0) |

- 템플릿은 `Packages/com.momoi.gbible/Documentation~/AI/Templates/Elements/`에 있다. 들일 곳은 `Assets/MomoiProject/Code/Rules/Elements/<이름>.cs`, 네임스페이스는 그대로 `MomoiProject`.
- 패시브 효과를 들이면 기본 가진 목록(`ownerKey` · `ownerPath` — 틀은 `run` › `relics`)을 이 프로젝트의 것으로 고친다.
- 시스템 목록(단계 0)이 쓰기로 한 요소만 단계 1에서 들인다. 들이지 않은 요소는 탭도, 그 요소의 기본 Block·행동 직전 이벤트·이벤트도 고르는 목록에 보이지 않는다(`[Element]`).
  - 상태 효과가 없으면: 효과 `상태 효과 걸기`·`풀기`·`줄이기`, 조건 `상태 효과 검사`, 대상 `상태 효과로 거르기`, 행동 직전 이벤트 `상태 효과 걸기`, 이벤트 `상태 효과 걸림`·`끝남`이 없다.
  - 패시브 효과가 없으면: 결과 `빌려 쓰기`가 없다.
  - 액티브 효과 템플릿이 없어도 인스턴스의 사용 기능 `Usable`(7-7)과 `Game.Use`는 된다.
- 칸이 더 필요하면(마나 비용·날아가는 시간·전투용/런용) 들인 클래스에 더한다. 프로젝트 변경이라 묻지 않고 보고만 한다.
- 더한 칸은 규격 함수(`ToUsable`·`ToDefinition`)에 넣지 않는다. 엔진이 모르므로 프로젝트 규칙·화면이 `Game.Entry<AbilityData>(id)`로 DB 항목에서 읽는다.
- 다른 칸에서 이 요소의 항목을 가리킬 때는 규격으로: `[DataRef(typeof(IUsableData))]`·`[DataRef(typeof(IStatusData))]`.
- 게임이 켜질 때 규격을 붙인 DB 항목을 모두 세션에 등록한다(액티브 효과는 `session.Abilities`). 코드 상수는 `GameIds.Ability.…`·`GameIds.Passive.…`·`GameIds.Status.…`.
- `AbilityData`의 칸은 7-1. 상태 효과의 칸은 `Modules/Statuses-Choices.md`, 패시브 효과의 칸은 `Modules/Custom-Features.md`.

---

## 4. 스탯과 Modifier

### 4-1. 최종값 — 같은 칸은 합, 칸끼리는 곱

```
최종값 = (기본값 + 플랫 합) × (1 + 퍼센트 합) × (1 + 독립 곱₁) × (1 + 독립 곱₂) …
```

- 같은 칸은 더한다. 퍼센트 +20%와 +30%는 +50%다(×1.2×1.3이 아니다).
- 칸끼리는 곱한다. 독립 곱은 하나하나 따로 곱한다.
- 패시브 효과의 `modifiers`(가진 동안 스탯 보정)도 같은 칸에 들어가 함께 더해진다.
- 예: 기본 100, 플랫 +20, 퍼센트 +20%·+30%, 독립 곱 +50% → (100 + 20) × 1.5 × 1.5 = 270. 기본값 필드 `hero.attack`은 여전히 100.

### 4-2. Modifier가 사는 곳

| 구분 | 플레이어 데이터 키 | 구역 | 새 판이면 |
|---|---|---|---|
| 이번 판(기본) | `$modifiers` | 세션 | 비워진다 |
| 영구(`permanent`) | `$modifiers.meta` | 메타(프로필) | 남는다 |

- 처음 붙일 때 키가 저절로 정의된다.
- 대상이 데이터에서 사라지면 그 대상의 **이번 판** Modifier는 그 행동이 끝나기 직전에 그 행동 안에서 지워진다(Undo하면 돌아온다). 영구 Modifier는 지우지 않는다.
- 영구 Modifier는 대상 id로 붙으므로 판마다 같은 id(`"hero"`)인 대상에만 쓴다.
- **패시브 효과의 가진 동안 스탯 보정은 저장하지 않는다.** `Game.Attribute`·`Game.Modifiers`를 읽을 때마다 가진 목록을 보고 계산한다.
  - 가진 목록에서 빠지면 저절로 빠진다. 붙이고 떼는 코드가 없다.
  - `$modifiers`에 없고, `Game.RemoveModifiers`·`session.Attributes.Remove`로 떼지지 않는다. 빼려면 가진 목록에서 ID를 뺀다.
  - `Game.Modifiers` 목록에는 같은 모양으로 들어 있다(`source` = 패시브 효과 ID, `id` = `"passive:ID"`).

### 4-3. 에디터 — 효과 `스탯 보정` · `스탯 보정 떼기`

자리: `대상에게 효과` → `+ 효과 추가` → 분류 **스탯**. `대상에게 효과`를 고를 수 있는 칸 전부(액티브 효과·사용 기능·상태 효과·패시브 효과·도전과제·개발 명령·프로젝트 기능)에서 쓴다. 최종 대상마다 한 줄씩 붙는다.

| 효과 | 칸 | 값 |
|---|---|---|
| `스탯 보정`(`AttributeModifierEffect`) | `attribute` | 대상 클래스의 숫자 필드 이름 그대로(`attack`) |
| | `kind` | `플랫(+값)` / `퍼센트(0.2 = +20%)` / `독립 곱(0.5 = ×1.5)` |
| | `value` | 숫자(음수면 깎는다). 퍼센트·독립 곱은 비율. 효과 배율이 곱해진다 |
| | `permanent` | 켜면 프로필에 남김, 끄면 이번 판만 |
| `스탯 보정 떼기`(`RemoveModifiersEffect`) | `source` | 비우면 이 효과를 가진 항목 ID. 다른 항목이 붙인 것을 떼려면 그 ID |

- 출처는 이 효과를 가진 항목의 ID(컨텍스트의 `Owner`: 액티브 효과 ID, 사용 기능이 붙은 인스턴스 ID, 유물 ID …).
- 칸이 글자라 필드 이름 오타는 DB 검증이 잡지 못한다. 실행 때 "[MomoiProject] Unit에 숫자 필드 'atack'가 없어 Modifier를 붙일 수 없습니다." 예외로 그 행동이 취소된다.
- 모니터 **데이터** 탭에서 `$modifiers`(영구는 `$modifiers.meta`)를 펼치면 한 줄씩 보인다. 패시브 효과 보정은 거기 없다.

### 4-4. 코드

```csharp
var attack = Game.Attribute(hero, nameof(Unit.attack));                                  // 최종값(double)
string id  = Game.AddModifier(hero, nameof(Unit.attack), ModifierKind.Flat, 30, "bond");   // 행동 안에서
Game.AddModifier("hero", nameof(Unit.attack), ModifierKind.Flat, 5, "smith", permanent: true);
int removed = Game.RemoveModifiers("bond", hero);    // hero에서 bond가 붙인 것만. 대상을 빼면 모든 대상에서
IReadOnlyList<Modifier> list = Game.Modifiers(hero, nameof(Unit.attack));                 // 툴팁용 내역
```

| 멤버 | 뜻 |
|---|---|
| `double Attribute(entity, attribute)` | 최종값. `entity`는 객체 또는 id 글자. 패시브 효과 보정까지 계산한다. 값을 바꾸지 않아 행동 밖(화면)에서 읽어도 된다 |
| `string AddModifier(entity, attribute, kind, value, source, permanent = false)` | 붙이고 Modifier id(`$mod1` …)를 돌려준다. `source`가 `null`이면 빈 글자 |
| `int RemoveModifiers(string source, object entity = null)` | 그 출처의 Modifier를 뗀다(이번 판·영구 둘 다). 뗀 개수 |
| `IReadOnlyList<Modifier> Modifiers(object entity, string attribute = null)` | 대상의 Modifier(패시브 효과 보정 포함) |
| `session.Attributes.Remove(modifierId)` | Modifier 하나를 id로 뗀다. 뗐으면 `true` |
| `AttributeSystem.Apply(baseValue, modifiers)` | 저장소를 건드리지 않고 공식만 계산("이 보정을 빼고 하나를 더하면") |
| `AttributeSystem.SessionKey` · `MetaKey` | `"$modifiers"` · `"$modifiers.meta"` |

- `Modifier` 필드: `id` · `target`(대상 id) · `attribute` · `kind` · `value` · `source`. `ModifierList`는 저장 껍데기라 직접 다루지 않는다.
- `Attribute`: 필드가 없거나 대상을 찾지 못하면 예외 없이 기본값 0으로 계산한다(필드 이름은 `nameof`로 쓴다). 숫자가 아닌 필드의 기본값은 화면 칸과 같은 규칙으로 읽는다(`BigNumber`는 double, 숫자로 읽히지 않는 글자는 0, 목록은 개수).
- `AddModifier`: `id`가 없는 객체면 "…에 string id 필드가 없어…" 예외, 숫자 필드가 없으면 `InvalidOperationException`, 이름이 비면 `ArgumentException`. id 글자로 줬는데 지금 데이터에 대상이 없으면 필드 검사 없이 그 id에 붙인다(판 밖 영구 강화용 — 이번 판 것은 행동 끝에 지워지므로 영구일 때만 뜻이 있다).
- 값은 붙이는 순간에 정해진다(늘 지금 값을 따라야 하면 패시브 효과의 `modifierWhen`·레벨). 같은 출처끼리 따로 떼야 하면 붙일 때마다 다른 출처(`Game.NewId`)를 준다.
- 행동이 바꿀 결과("이 장비로 갈아 끼우면")는 그 행동을 미리 해 본다: `Game.Preview(new Equip { … }, g => g.Attribute(hero, nameof(Unit.attack)))`.

---

## 5. 행동 직전 이벤트

### 5-1. 흐름과 순서

```
규칙 함수(Rules.Damage)
  1. 행동 직전 이벤트를 만든다       new DamageIntent { targetId = "hero", amount = 10 }
  2. Game.Intercept(…)              받는 항목들이 차례로 고친다(−5, ×0.5, 막기 …)
  3. 고쳐진 값으로 일을 한다          target.hp -= hit.amount
  4. 이벤트를 쏜다                   DamageDealt — 로그·도전과제·화면이 받는다
```

- **순서**: 행동 직전 이벤트 잎의 `order`가 작은 것부터, 같으면 등록 순서. 같은 순서 칸 안에서 같은 목록을 보는 `perElement`(놓인 것마다) 패시브 효과끼리는 목록 순서(칸 왼쪽부터)로 돈다.
- 막히면(`cancelled = true`) 그 뒤 받는 항목은 건너뛰고, 규칙 함수는 일을 하지 않는다.
- 받는 항목이 없으면 `Game.Intercept`는 바로 돌아온다.
- **사슬 한도**: 행동 직전 이벤트 결과가 다시 행동 직전 이벤트를 부르는 사슬은 이벤트 사슬과 같은 깊이로 세어 16단계에서 끊는다. 끊기면 고치지 않은 채 돌려주고 Journal에 경고("행동 직전 이벤트 사슬이 16단계를 넘어 끊었습니다(피해). …")를 남긴다(예외 없음).
- 결과가 돌 때마다 Journal에 "결과: 행동 직전 이벤트 amount -5"가 남는다.

### 5-2. 행동 직전 이벤트 클래스와 규칙 함수

```csharp
[Serializable, Intent("피해")]
public class DamageIntent
{
    public string sourceId;
    public string targetId;
    public int amount;
    public bool cancelled;      // 있어야 막을 수 있다
}

[Serializable, Intent("죽음")]
public class DeathIntent { public string unitId, killerId; public int surviveHp = 1; public bool cancelled; }

public static class Rules
{
    public static void Damage(GameApi game, Unit source, Unit target, int amount)
    {
        if (target == null || target.hp <= 0 || amount <= 0) return;
        var hit = game.Intercept(new DamageIntent { sourceId = source?.id, targetId = target.id, amount = amount });
        if (hit.cancelled || hit.amount <= 0) return;                // 막혔다
        if (hit.targetId != target.id) target = game.Find<Unit>(hit.targetId) ?? target;   // 대신 맞기·도발이 바꾼 대상
        target.hp -= hit.amount;                                      // 고쳐진 값으로
        game.Events.Publish(new DamageDealt { sourceId = source?.id, targetId = target.id, amount = hit.amount });
        if (target.hp <= 0) Kill(game, source, target);
    }

    static void Kill(GameApi game, Unit killer, Unit unit)
    {
        var death = game.Intercept(new DeathIntent { unitId = unit.id, killerId = killer?.id });
        if (death.cancelled) { unit.hp = Math.Max(1, death.surviveHp); return; }   // 불사·부활
        unit.hp = 0;
        game.Events.Publish(new UnitKilled { killerId = killer?.id, victimId = unit.id });
    }
}
```

- `[Intent("표시 이름")]`: DB의 행동 직전 이벤트 목록에 이 이름으로 나오고, 컴파일 때 필드 읽기 코드가 생긴다. 없으면 목록이 비어 있다.
- 반드시 `class`다(`Game.Intercept`가 같은 객체를 고쳐 돌려준다). 필드에는 객체 대신 id를 둔다.
- 막을 수 있게 하려면 정확히 `public bool cancelled;`.
- 필드는 기믹이 고칠 만한 것 전부를 둔다: 주체·대상 id, 대상의 팀, 양, 종류, 횟수, `cancelled`. 나중에 필드를 더해도 기존 받는 쪽은 그대로 돈다.
- 장르 규칙의 행동 직전 이벤트는 프로젝트가 정한다. 자리는 규칙 어셈블리, 보통 `Assets/MomoiProject/Code/Rules/Events/Intents.cs`에 모은다.
- `T Intercept<T>(T intent) where T : class`(= `session.Triggers.Intercept`): 형식이 정확히 같아야 걸린다(상속한 형식은 따로다).
- 돌려받은 값으로 일을 한다. 원래 인자(`amount`·`target`)를 다시 쓰면 행동 직전 이벤트가 무시된다.

### 5-3. 받는 쪽 — 에디터

**트리거 잎 `행동 직전 이벤트 받기`**(`+ 블럭` → 그룹 **트리거**). 문장은 `{intentType} 행동 직전 이벤트 받기`.

| 칸 | 값 |
|---|---|
| `intentType` | `[Intent]`가 붙은 형식(프로젝트 것 + 기본 제공 `사용`·`비용 지불`·`상태 효과 걸기`·`확률`·`효과 배율`) |
| `filter` | 행동 직전 이벤트 조건(이벤트 조건과 같은 값 조건 식, 뿌리 = 고른 행동 직전 이벤트). 비우면 지날 때마다 |
| `order` | 정수. 작을수록 먼저, 같으면 등록 순서 |

- **순간의 규칙**: 이 잎은 그 행동 직전 이벤트가 `Game.Intercept`를 지나는 순간에만 참이다. `AND 조건 충족`(`플레이어 데이터 검사` 등)을 붙이면 "그 상태일 때만 고친다"가 된다. 이벤트 받기와 `AND`로 묶으면 같은 순간에 오지 않아 발동하지 않는다.
- 상태 효과·패시브 효과의 `holderField`(가진 쪽 필드)는 "행동 직전 이벤트의 이 필드가 가진 쪽 id일 때만"이다(`targetId` = 내가 맞을 때만, `userId` = 내가 쓸 때만).

**결과 `행동 직전 이벤트 고치기`**(`ModifyIntentOutcome`).

| 칸 | 값 |
|---|---|
| `path` | 같은 Trigger의 잎이 고른 행동 직전 이벤트의 필드. 마지막 마디는 딕셔너리 키도 된다(`byElement[fire]`, 없던 키면 만든다). 괄호 안의 점(`x[forest.chest3]`)은 나누지 않는다 |
| `op` | `값으로 바꾸기`(`Set`) / `더하기`(`Add`, 기본) / `곱하기`(`Multiply`) / `막기`(`Cancel`) |
| `value` | `Set`은 그 필드 형식의 값, `Add`·`Multiply`는 숫자. 값 틀을 쓸 수 있다. `Cancel`은 비운다 |

**값 틀** — 발동한 순간의 값으로 바뀐 뒤 쓰인다.

| 틀 | 바뀌는 값 |
|---|---|
| `{user}` | 사용자 id. 상태 효과·패시브 효과에서는 가진 쪽 id(`perElement`면 그 조각). 가진 쪽에 `id`가 없으면(`run › relics`의 `run`) 빈 글자 — 대상을 찾지 못하므로 쓰지 않는다 |
| `{user:경로}` | 사용자의 그 필드 값(저장된 값 그대로, 보정 없음). 사용자가 없으면 빈 글자 |
| `{event:경로}` | 받은 이벤트(행동 직전 이벤트면 그것)의 그 필드 |
| `{data:키.경로}` | 플레이어 데이터 `키` 안의 필드. 키에 점이 있어도 된다(정의된 가장 긴 앞부분이 키). 없는 키면 빈 글자 |
| `{count:키.경로}` | 그 목록·딕셔너리의 요소 수(`null` 칸은 세지 않는다). 목록이 아니면 0 |
| `{owner}` | 이 결과를 가진 항목 ID(상태 효과·패시브 효과·유물) |
| `{stacks}` | 가진 쪽에 걸린 **이 상태 효과**의 중첩. 상태 효과의 결과에서만, 그 밖에서는 0 |
| `{level}` | 이 결과를 가진 **패시브 효과**의 레벨(가진 쪽 기준, `perElement`면 그 조각의 `levelField`, 빌려 쓰는 중이면 원본 조각). 패시브 효과가 아니면 0 |
| `{level:2/4/7}` | 레벨 번째 값. 1레벨이면 첫 값, 넘치면 마지막 값, 레벨 0이면 0. 소수도 된다 |
| `{balance:ID}` | 밸런싱 값의 값(곡선은 보지 않는다) — 수치를 개발자가 한곳에서 고친다 |

- 틀 앞의 `-`는 틀과 함께 숫자 하나로 읽힌다(`-{stacks}`가 중첩 3이면 −3, 틀 값이 음수면 부호가 바뀐다). 틀이 펼친 글자 안·틀 밖의 `--`는 그대로다.
- 정수 필드는 반올림해 넣는다(더하기·곱하기 뒤, 값으로 바꾸기도). 0.5는 0에서 먼 쪽(2.5 → 3, −2.5 → −3). 그 형식에 담기지 않으면(`int`에 30억) 자르지 않고 그 행동이 실패한다.
- 틀은 곱한 값·한도를 만들지 못한다. 레벨·중첩으로 계산이 더 필요하면 결과를 `[BindTo]`로 쓴다.
- 같은 틀을 효과 `필드 바꾸기`·결과 `이벤트 쏘기`의 값, 조건 `사용자 필드 검사`의 값에도 쓴다. 대상 `조건으로 거르기`는 틀을 펴지 않는다. 코드에서는 `ModifyIntentOutcome.Expand(글, 컨텍스트)`.
- 아무것도 고치지 않고 Journal 경고(출처 `Intercept`)로 알리는 경우: 행동 직전 이벤트로 발동한 것이 아님 · `cancelled` 필드 없음 · 그 필드 없음 · 틀이 형식에 맞지 않는 글자로 펼쳐짐 · 쓸 필드·키 없음 · 부모가 구조체(클래스로 바꾼다) · 경로 중간이 빔.
- 검증 오류: 필드를 고르지 않음 / 더하기·곱하기에 숫자(또는 `{stacks}`·`{level}`·`{level:…}`·`{balance:ID}`)가 아님 / 행동 직전 이벤트 형식을 찾지 못함(이름이 바뀌었는지 본다).

### 5-4. 어느 칸에서 쓸 수 있나

| Block | 쓸 수 있는 칸 |
|---|---|
| 행동 직전 이벤트 받기 | `[TriggerSlot]`에 `TriggerKinds.Intercept`가 있는 칸: DB › 상태 효과의 '걸려 있는 동안 트리거', DB › 패시브 효과의 '발동'·'발동 더', 잠금을 연 프로젝트 기능. **로그·도전과제·액티브 효과·사용 기능에는 없다** |
| 행동 직전 이벤트 고치기 | `[OutcomeSlot]`에 `OutcomeKinds.Intent`가 있는 칸. 행동 직전 이벤트 잎과 같은 항목에서 |
| 비용 내기 | `[OutcomeSlot]`에 `OutcomeKinds.PlayerData`가 있는 칸 |

- 고르는 기준: 걸려 있는 동안만 → 상태 효과, 가지고 있는 동안 → 패시브 효과, 그 밖의 늘 켜진 규칙 → 프로젝트 기능의 잠금 또는 직접 등록(5-5).
- 프로젝트 기능에 열기:

```csharp
[FieldLabel("발동"), SerializeReference, TriggerSlot(TriggerKinds.Event | TriggerKinds.Condition | TriggerKinds.Intercept)]
public Trigger trigger;
[FieldLabel("효과"), SerializeReference, OutcomeSlot(OutcomeKinds.PlayerData | OutcomeKinds.Coded | OutcomeKinds.Targeted | OutcomeKinds.Intent)]
public List<Outcome> outcomes = new List<Outcome>();
```

### 5-5. 받는 쪽 — 코드

```csharp
var when  = new InterceptTrigger { intentType = typeof(DamageIntent).FullName,
                                   filter = new FieldFilter { path = "targetId", op = FieldOp.Equal, value = "hero" }, order = 1 };
var minus = new ModifyIntentOutcome { path = "amount", op = IntentOp.Add, value = "-5" };
var block = new ModifyIntentOutcome { op = IntentOp.Cancel };
var taunt = new ModifyIntentOutcome { path = "targetId", op = IntentOp.Set, value = "{user}" };
```

| 멤버 | 뜻 |
|---|---|
| `InterceptTrigger` `intentType` · `filter`(`ValueFilter`, `null`이면 언제나) · `order` | `Kind` = `TriggerKinds.Intercept` |
| `ModifyIntentOutcome` `path` · `op`(`IntentOp`) · `value`(글자, 숫자도 `"-5"`) | `Kind` = `OutcomeKinds.Intent` |
| `static string ModifyIntentOutcome.Expand(text, context)` | 틀을 그 순간의 값으로 편 글자 |
| `static string ModifyIntentOutcome.PickByLevel(values, level)` | `"2/4/7"`에서 레벨 번째 값 |
| `Intents.DisplayNameOf(type)` · `Intents.IsCancelled(intent)` | `[Intent]` 표시 이름 · `cancelled`가 참인지 |
| `[IntentTypeRef]` | 글자 필드에 붙이면 에디터가 행동 직전 이벤트 형식 목록을 띄운다 |
| `TriggerSystem.MaxDepth` | 사슬 한도 16 |

**`[BindTo]`로** — 조건 분기·계산이 있으면 결과를 함수로 쓴다. 첫 매개변수가 받을 행동 직전 이벤트다(다른 형식으로 발동하면 실행하지 않고 경고). `c.IsIntercept` = `true`, `c.Event` = 그 행동 직전 이벤트, `c.Owner` = 연결된 항목 ID. 트리거(행동 직전 이벤트 잎)는 DB 항목 그대로다.

```csharp
[BindTo(GameIds.Passive.Undying)]
static void Undying(DeathIntent i, TriggerContext c)
{
    var battle = c.Session.Data.Get<Battle>("battle");
    if (battle.undyingUsed) return;          // 전투마다 한 번
    battle.undyingUsed = true;
    i.cancelled = true;                      // 체력은 규칙 함수가 surviveHp로 남긴다
}
```

**직접 등록** — Rules의 등록 함수(`static void Register(GameSession session)`)에 두고 `Bootstrap.RegisterRules`에서 한 번 부른다(`Modules/Core.md` 9절). 규칙 테스트도 세션을 만든 뒤 같은 함수를 부른다. 컨텍스트: `IsIntercept = true`, `Event` = 행동 직전 이벤트, `Owner` = 등록한 owner. 결과는 `RunOutcomes`로 실행한다(Journal에 남는다).

```csharp
session.Triggers.Register("rule.halfDamage",
    new InterceptTrigger { intentType = typeof(DamageIntent).FullName, order = 10 },
    repeat: true,
    fire: moment => session.Triggers.RunOutcomes(new Outcome[] { new ModifyIntentOutcome { path = "amount", op = IntentOp.Multiply, value = "0.5" } }, moment, "Rules"));
// 켜짐 조건이 있으면 트리거를 AllTrigger { triggers = { new InterceptTrigger { … },
//     new ConditionTrigger { condition = new PlayerDataCondition { key = "battle", filter = new FieldFilter { path = "echo", op = FieldOp.AtLeast, value = "1" } } } } }
```

### 5-6. GBible 기본 제공 행동 직전 이벤트 다섯

이 다섯은 규칙 함수 없이 DB에서 행동 직전 이벤트 잎의 칸에 고르기만 한다. 기본에 없는 것이 필요할 때만 프로젝트 행동 직전 이벤트를 둔다.

| DB 이름 | 코드 형식 | 거치는 곳 |
|---|---|---|
| `사용` | `UseIntent` | `Game.Use`·`Game.TryUse`가 사용 조건을 통과한 뒤, 결과를 내기 직전 |
| `비용 지불` | `CostIntent` | `Game.Pay`·`Game.TryPay`·결과 `비용 내기`가 내기 직전(6-1) |
| `상태 효과 걸기` | `StatusIntent` | `Game.ApplyStatus`·효과 `상태 효과 걸기`가 걸기 직전 |
| `확률` | `ChanceIntent` | `Game.Chance`·조건 `확률`이 굴리기 직전 |
| `효과 배율` | `PowerIntent` | 액티브 효과를 쓸 때(`사용`을 지난 뒤 한 번) · 패시브 효과가 결과를 낼 때마다(가진 쪽마다·주기마다·빌려 쓸 때) |

**`사용`(`UseIntent`)**: `ability`·`userId`(거르기용 — `ability`를 바꿔도 다른 액티브 효과가 되지 않는다) · `times`(결과를 몇 번 내나, 기본 1. 더하기 1 = 두 번 발동, 0이면 내지 않는다) · `cancelled`(막기 = 봉인·침묵. 실패를 던지지 않고 조용히 끝난다).

- `times`가 2면 결과 목록 전체를 두 번 낸다. 대상 Block도 매번 다시 고른다(`무작위 n개`는 횟수마다 새로 뽑는다). 결과 안의 `비용 내기`도 횟수만큼 낸다(한 번만 낼 비용은 `Game.Use`를 부르는 행동이 먼저 낸다).
- `액티브 효과 사용` 이벤트는 한 번, `Times`에 낸 횟수가 실린다. 막히면 결과도 이벤트도 없다(화면이 "봉인됨"을 보이려면 받는 쪽이 따로 이벤트를 쏘거나 상태 효과를 본다).
- 다른 액티브 효과로 바꾸려면 스킬을 쓰는 규칙 함수에 프로젝트 행동 직전 이벤트(`[Intent("스킬 시전")] CastIntent { casterId, ability, times = 1, cancelled }`)를 두고 `for (i < cast.times) game.Use(cast.ability, caster, targets)`.

**`비용 지불`(`CostIntent`)**: `key`·`path`(낼 곳 — 바꾸면 다른 곳에서 낸다, "골드 대신 체력으로") · `amount`(곱하기 0.5 = 반값, 0 이하면 내지 않는다) · `multiplier`(곱할 배율, 기본 1 — 큰 수 비용의 할인·두 배) · `big`(큰 수 양을 직접 바꿀 때만) · `floor`(낸 뒤 남은 값의 하한, 기본 0 — 음수면 빚) · `forId`(무엇을 위한 비용 — 사는 카드·쓰는 주문 ID)·`userId`(내는 쪽 id) — 거르기용, 부르는 쪽이 주지 않으면 빈 글자 · `cancelled`(막기 = 공짜).

**`상태 효과 걸기`(`StatusIntent`)**: `targetId` · `statusId` · `stacks` · `length` · `sourceId` · `byId` · `kind` · `maxStacks` · `pulse` · `cancelled`(막기 = 면역). 필드마다 처음 값과 고쳤을 때의 동작은 `Modules/Statuses-Choices.md` 2-2.

**`확률`(`ChanceIntent`)**: `probability`(0~1, 곱하기 2 = 모든 확률 2배, 1 이상이면 반드시 성공) · `stream`(비우면 `chance`) · `sourceId`·`userId`(거르기용) · `cancelled`(반드시 실패).

- 확률을 바꿔도 난수는 한 번만 굴린다. 같은 시드면 뒤의 결과가 밀리지 않는다.
- 조건 `확률`은 이벤트 받기·행동 직전 이벤트 받기·사용의 순간에만 굴린다. `Game.CanUse` 같은 미리 보기에서는 굴리지 않고 참이다. `조건 충족`만으로 두거나 행동 밖이면 굴리지 않고 거짓이다. 그래서 `확률`은 그 셋과 `AND`로 쓴다.

**`효과 배율`(`PowerIntent`)**: `ownerId`(액티브 효과·패시브 효과 ID)·`userId`(사용자·가진 쪽 id, 놓인 것마다면 그 조각, 빌려 쓰는 중이면 원본 조각) — 거르기용 · `multiplier`(기본 1, 곱하기 2 = 수치 2배).

- 고친 배율은 컨텍스트의 `Power`로 그 사용·발동의 결과 전체에 걸린다. 액티브 효과는 `times`와 상관없이 한 번 정한다.
- 기본 효과 Block이 곱한다: `상태 효과 걸기`의 중첩(반올림, 최소 1) · `필드 바꾸기`의 **더하기** 값(곱하기·값으로 바꾸기는 그대로) · `스탯 보정`의 값. `플레이어 데이터에 주기`·`비용 내기`는 곱하지 않는다.
- 프로젝트 Block은 직접 곱한다: 효과·대상 Block은 `Use.Context.Power`, 결과(`Outcome`·`Reward`)는 `context.Power`, `[BindTo]`는 `c.Power`.
- 패시브 효과의 가진 동안 보정·상태 효과의 결과에는 배율이 없다(늘 1).
- 효과 배율을 받아 고치는 패시브 효과 자신의 결과는 배율을 거치지 않는다(끝없이 돌지 않게).
- 여럿이 함께 걸리면 곱이 쌓인다(2 × 2 = 4배).

---

## 6. 비용

### 6-1. `Game.Pay`의 순서

`Game.Pay(key, path, amount, what, forId, user)`:

1. 기본 제공 행동 직전 이벤트 `CostIntent { key, path, amount, floor = 0, forId, userId }`를 통과시킨다. "비용 0"·"빚 허용"·"행성 카드는 공짜"가 여기서 고친다.
2. 막혔거나(`cancelled`) 양이 0 이하가 되었으면 아무것도 내지 않는다.
3. 낸 뒤 남을 값(지금 값 − 양)이 하한(`floor`)보다 작으면 플레이어용 실패(`GameFailure`, 키 `FailureKeys.NotEnough`) → 행동 실패, 그 행동에서 바꾼 것이 모두 취소된다(먼저 낸 다른 비용도). 아주 작은 차이는 같다고 본다(0.1씩 찬 0.9999999999999999로도 1을 낸다, 남는 값은 하한 그대로).
4. 아니면 그만큼 뺀다. 행동 직전 이벤트가 `key`·`path`를 바꿨으면 바뀐 곳에서 낸다.

- 실패 글의 `{what}`은 `what`(텍스트 키면 번역된 글, 글자면 그대로, 비우면 "플레이어 데이터 이름 › 필드"). 기본 문장 "에너지이(가) 모자랍니다(1 / 2).", 조사는 텍스트 표의 틀 `{what:이}`로 맞춘다(`Modules/Progress-Balance.md`).
- 빚: 행동 직전 이벤트가 `floor`를 음수로 바꾸면 그만큼 0 아래로 내려간다. 하한과 같으면 된다(골드 5, 가격 25, 하한 −20 → −20).

### 6-2. 미리 보기와 "되면 낸다"

| 멤버 | 뜻 |
|---|---|
| `void Pay(string key, string path, double amount, string what = null, string forId = null, object user = null)` | 6-1의 순서. `forId`·`user`(객체 또는 id)는 `CostIntent`의 `forId`·`userId`가 된다 |
| `bool TryPay(string key, string path, double amount, string forId = null, object user = null)` | 같은 순서로 돌되 3에서 실패를 던지지 않고 **아무것도 내지 않은 채 `false`**. 냈거나 공짜면 `true`. 행동이 취소되지 않으므로 틱 묶음 안의 "MP가 되면 쏜다"(연계·자동 시전)에 쓴다 |
| `bool CanPay(string key, string path, double amount)` | 지금 값 ≥ 양. 행동 직전 이벤트를 거치지 않는다(비용 0·빚을 모른다). 규칙 판정에 쓰지 않는다 |
| `BigNumber amount` 판(셋 다) | 큰 수 비용(6-3) |
| `PayOutcome` | 결과 '비용 내기'(6-4) |

```csharp
Game.Pay("battle", "energy", 2, what: "energy.name");                                    // 행동 안에서. 모자라면 실패
Game.Pay("run", "gold", price, what: "gold.name", forId: card.id, user: hero);            // 행동 직전 이벤트가 forId·userId로 거른다
if (Game.TryPay("run", "wands[w1].mp", 8, forId: spell.spell, user: wand)) Cast(spell);   // 모자라면 거짓 — 행동은 계속
```

- `TryPay`가 `false`여도 비용 지불 행동 직전 이벤트의 결과가 바꾼 다른 값(행동 직전 이벤트 밖의 값)은 남는다. 받는 쪽은 행동 직전 이벤트만 고치는 것이 안전하다.
- 화면에서 비용 0·빚까지 맞게 보려면 그 행동을 `Game.CanDo(행동, out 이유)`로 해 본다(행동 직전 이벤트까지 돌려 보고 이유를 준다).

### 6-3. 낼 곳(경로)·큰 수·오류

- `path`를 비우면 값 전체(숫자 플레이어 데이터). 경로로 낼 곳은 **숫자 하나**(기본 숫자 형식 또는 `BigNumber`).
  - 딕셔너리의 키 하나: `stock[gold]`(`Dictionary<string, int>`). 없는 키는 0이라 "모자랍니다"로 실패한다(프로그래머 실수 아님). 대소문자까지 같아야 한다.
  - 목록에서 id로 고른 요소의 필드: `units[hero].mana`.
  - 쓸 수 없음: 요소마다 펼치는 `[]`(`units[].mana` — `Pay`·`TryPay`는 프로그래머 실수, 결과 `비용 내기`는 검증 오류) · 부모가 구조체인 숫자(사본이라 빼도 실제 값이 바뀌지 않는다 — `[Serializable]` 클래스로. 플레이어 데이터 값 자체가 구조체인 바로 아래 필드는 된다).
- `CostIntent.path`에는 그 글자 그대로 실린다. "골드 비용 0"의 조건은 `path 일치 stock[gold]`.
- 없는 플레이어 데이터·없는 필드·숫자가 아닌 필드는 "모자랍니다"가 아니라 `InvalidOperationException`이다(`TryPay`도 예외, 거짓이 아니다). 글은 "[MomoiProject] 비용: …"으로 시작한다.
- **큰 수**(방치형): 낼 곳이 `BigNumber` 필드이거나 양이 `BigNumber`면 큰 수로 계산한다(1e308을 넘어도 된다). `amount`는 double이라 1e308을 넘으면 무한대이므로, 할인·두 배는 `amount` 대신 `CostIntent.multiplier`(할인 0.8 · 두 배 2)를 고친다. 실패 글의 값도 큰 수 표기(`1.23K`·`1.5e400`).

### 6-4. 결과 `비용 내기`

`+ 결과 추가` → `비용 내기`. `Game.Pay`와 같다(행동 직전 이벤트를 거치고 모자라면 그 행동 전체가 실패한다). 결과 종류는 `OutcomeKinds.PlayerData`.

| 칸 | 값 |
|---|---|
| `key` | 낼 값이 든 플레이어 데이터 |
| `path` | 숫자 필드(`energy`, `wallet.gold`). 딕셔너리 키(`stock[gold]`)는 필드 고르기 창에서 고르지 못하므로 코드(`PayOutcome.path`)에 적는다 |
| `amount` | 0 이상. 얻는 것은 `플레이어 데이터에 주기`(음수는 검증 오류) |
| `what` | 실패 글의 `{what}`(텍스트 키 `energy.name` 또는 글) |

- `forId`는 이 결과를 가진 항목 ID(액티브 효과·카드 원본), `userId`는 사용자 id다. 그래서 "행성 카드는 공짜"를 `forId`로 거른다.
- 요약: `비용 battle › energy 2`.

---

## 7. 액티브 효과와 사용 기능

"쓰는 순간" 발동하는 기능. 트리거 = `사용`(+ 원하면 `AND`로 사용 조건), 결과 = 대상에게 효과 · 플레이어 데이터에 주기 · 비용 내기 · 선택 요구 · 가중치 표 · 코딩한 결과. 게임 코드는 `Game.Use(ID, 사용자, 대상들)` 한 줄이고 그 전체가 행동 하나다. **사용 기능**(`Usable`)은 같은 것을 인스턴스(아이템)에 필드로 붙인 형태다.

### 7-1. DB › 액티브 효과(템플릿 `AbilityData`)

항목 추가와 트리거·결과 조립은 DB에서 잠겨 있다. **AI가 DB 반영 스크립트로 만든다**(`Modules/Core.md`): `EditorDatabase.Staging.Add(typeof(AbilityData), "fireball")`로 항목을 만들고 칸을 채운다. 개발자는 `MomoiProject → DB` → 사이드바 **DB** 그룹의 **액티브 효과** 탭에서 읽고 문장 안의 값만 바꾼다.

| 칸 | 내용 |
|---|---|
| `trigger` | 기본 `사용`. 사용 조건은 조건 충족 Block을 `사용`과 `AND`로(기본 `사용자 필드 검사`·`상태 효과 검사` 또는 프로젝트 조건). 잠금 `Use \| Condition` |
| `outcomes` | 잠금 `Targeted \| PlayerData \| Coded` |
| `failText` | 사용 조건이 거짓일 때 보일 글. 텍스트 키(`fail.needMana`)나 글(`{ability}`·`{condition}` 틀). 비우면 기본 글(7-2) |
| `icon` | 스킬 버튼의 `Sprite`. 규칙은 쓰지 않고 화면이 `Game.Entry<AbilityData>(id)?.icon`으로 읽는다 |

- 검증 경고: "트리거에 '사용'이 없습니다 …" / "결과가 없습니다(써도 아무 일도 일어나지 않습니다)."
- 결과를 코드로: `[BindTo(GameIds.Ability.Fireball)]`(연결되면 결과 칸이 잠긴다). 고른 대상은 `c.Picked`, 배율은 `c.Power`.
- 모니터 **행동** 탭에 "액티브 효과 사용: fireball (hero)"로 남고 거기서 Undo한다. **타임라인**에서 펼치면 바뀐 값과 이벤트가 보인다.

### 7-2. `Game.Use`

```csharp
Game.Use("fireball", caster, target);
Game.Use("potion", hero);                          // 대상 없이
Game.Use("fireball", "hero", "orc1", "orc2");      // id 글자도 된다
Game.Use("dash", hero, new Cell(2, 3));            // 격자 칸 대상
```

| 인자 | 뜻 |
|---|---|
| `ability` | 액티브 효과 ID 또는 사용 기능이 붙은 인스턴스 ID |
| `user` | 사용자 객체(`id` 필드 필요) 또는 id 글자 |
| `targets` (`params object[]`) | 고른 대상(객체 또는 id 글자). `Cell`도 된다 — 고른 대상의 개체들 **뒤에** 들어가고, 기본 효과 Block(`Effect<T>`)은 개체만 받으므로 칸은 프로젝트 결과 Block·`[BindTo]`에서 `c.Picked.OfType<Cell>()`로 읽는다. 이벤트에는 `"x,y"`로 남는다 |

- 돌려주는 값은 `ActionRecord`. 내부에서 `UseAbility` 행동 하나를 `Game.Do`한다. 다른 행동 안에서 부르면 그 행동의 일부로 그 자리에서 실행된다(Undo 단위 = 바깥 행동).
- 실패하면 예외를 던지고 아무것도 바뀌지 않는다.
  - 없는 ID: `InvalidOperationException` "[MomoiProject] 액티브 효과 '…'이(가) 없습니다."(프로그래머 실수)
  - 사용 조건 거짓: `GameFailure`. `failText`가 있으면 그 글이 키이자 기본 문장(텍스트 표에 키가 있으면 번역). 비면 키 `FailureKeys.CannotUse`(`momoi.fail.cannotUse`), 기본 문장 "{ability}: 사용 조건을 만족하지 않습니다({condition})." — `{condition}`은 DB의 한국어 요약이라 번역되지 않는다.
- 행동 직전 이벤트 `사용`이 막으면 실패가 아니다. 예외 없이 아무 일도 하지 않는다.
- 사용자·대상은 id로 플레이어 데이터 전체에서 찾는다(형식을 보지 않는다).

**실행 흐름**: ① 행동 시작 → ② 사용자·대상 id를 객체로 찾는다 → ③ 트리거 검사(`IsUse = true`, `User`, `Picked`, `Owner` = 액티브 효과 ID, 조건 `확률`은 여기서 한 번 굴린다). 거짓이면 실패(`TryUse`면 조용히 끝) → ④ `UseIntent { ability, userId, times = 1 }`. 막혔거나 `times` ≤ 0이면 조용히 끝(결과·이벤트 없음) → ⑤ `PowerIntent { ownerId, userId, multiplier = 1 }`를 한 번 → `Power` → ⑥ 결과를 차례로 `times`번(대상에게 효과는 대상 Block을 위에서부터 — 앞 결과가 다음 입력, 비면 고른 대상 → 최종 대상마다 효과 Block) → ⑦ 이벤트 `AbilityUsed`("액티브 효과 사용": `Ability` · `User` · `Targets`(효과를 받은 최종 대상 id, 모든 횟수를 합쳐 중복 없이) · `TargetCount` · `Times`) → ⑧ 행동 끝, 조건 다시 평가.

사용 연출은 `GBibleRuntime.Game.Events.SubscribeAfterAction<AbilityUsed>(e => { foreach (var id in e.Targets) PlayHitEffect(id); })`로 받는다(`Subscribe`가 아니다 — `Modules/Triggers-Outcomes.md` 3-3).

### 7-3. `Game.CanUse` · `Game.TryUse` · `UseAbility`

```csharp
if (!Game.CanUse("potion", hero, out var why)) potionButton.tooltip = why;
bool ok = Game.CanUse("fireball", caster, new object[] { target }, out var reason);
foreach (var joker in run.jokers.ToList()) Game.TryUse(joker.ability, joker);   // 행동 안에서: 되는 것만 발동
var used = Game.TryUse(skill.ability, hero, out var why);   // 못 썼으면 why = 까닭(지금 언어의 글), 썼으면 null
Game.Do(new UseAbility { ability = "fireball", user = "hero", targets = { "orc1" } });   // = Game.Use
```

**`CanUse`** — 트리거(사용 조건)만 검사하고 아무것도 바꾸지 않는다.
- 조건 `확률`을 굴리지 않고 참으로 본다(`Context.IsCheck` = 참). 직접 만든 난수 조건도 이때 굴리지 말고 참을 돌려준다.
- 행동 직전 이벤트 `사용`(봉인·침묵)·`효과 배율`, 결과 안의 비용·예외를 보지 않는다. 버튼에 보여야 하면 그 상태를 사용 조건으로도 두거나, 화면이 `Game.CanDo`로 그 행동을 해 본다.
- 이유: 없는 ID면 "'…'은(는) 쓸 수 있는 액티브 효과·아이템이 아닙니다.", 조건이 거짓이면 `Use`의 실패 글을 지금 언어로.

**`TryUse`** — 조건이 맞으면 `Use`와 똑같이 쓰고 `true`, 안 맞으면 아무것도 하지 않고 `false`(실패를 던지지 않아 바깥 행동이 이어진다).
- `UseIntent`가 막았거나 `times`를 0으로 만들어도 `false`. 없는 ID는 그대로 예외.
- `out string reason`을 받는 겹(`TryUse(ID, 사용자, out reason)` · `TryUse(ID, 사용자, 대상들, out reason)`)은 못 쓴 까닭을 지금 언어의 글로 준다(썼으면 `null`): 조건이 안 맞으면 `Use`의 실패 글, '사용'이 막았으면 막은 쪽이 `UseIntent.reason`에 적은 글(텍스트 키 또는 글, `{ability}` 틀 — 결과 '행동 직전 이벤트 고치기'로 `reason` 값으로 바꾸기), 적지 않았으면 기본 글(`FailureKeys.UseBlocked`).
- 조건을 한 번만 검사하고 `확률`도 한 번만 굴린다. `CanUse` 뒤 `Use`(두 번 검사)로 쓰지 않는다.
- 행동 하나 안에서 부른다(점수 계산·턴 끝 행동). 밖에서 부르면 부를 때마다 행동 하나, Undo 한 단위가 된다(쓰지 못한 것도).
- 확률이 든 액티브 효과는 `TryUse`로 쓴다. `Use`는 빗나가면 실패로 행동이 취소되고 난수도 돌아가, 같은 상태에서 다시 써도 또 빗나간다.

**`UseAbility`**(행동 데이터): `ability` · `user`(id) · `targets`(`List<string>`) · `quiet`(참이면 조건이 안 맞을 때 조용히 끝 — `TryUse`가 켠다). id만 담은 데이터라 서버 전송·리플레이가 된다. 효과 Block의 난수는 `Game.Random`이라 같은 시드·같은 행동이면 같은 결과, Undo하면 난수도 돌아간다.

### 7-4. 프로젝트 Block — 효과 · 대상 · 사용 조건

```csharp
[Serializable, BlockInfo("스킬 피해", Category = "전투", Sentence = "{baseDamage} + 공격력 × {ratio}")]
public class SkillDamageEffect : Effect<Unit>
{
    public double baseDamage = 30;
    public double ratio = 0.8;
    protected override void Apply(Unit target)
    {
        var power = Use?.Context?.Power ?? 1;                                   // 효과 배율
        Rules.SkillDamage(Game, User<Unit>(), target, baseDamage * power, ratio * power, 0);   // 값은 규칙 함수가 바꾼다
    }
}

[Serializable, BlockInfo("사용자 체력 있음", Category = "사용")]
public class UserAlive : SimpleCondition
{
    protected override bool Check() => Context?.User is Unit u && u.hp > 0;
}
```

- 효과는 `Effect<T>`(`Apply`), 대상은 `TargetSelector<T>`(`IEnumerable<T> Select(IEnumerable<T> targets, T user)`), 사용 조건은 `SimpleCondition`(`Check`). 물려받는 멤버 `Apply` · `User<TUser>()` · `Use` · `Game` · `Select`는 `Modules/Triggers-Outcomes.md`.
- 액티브 효과에서 실행 중이면 `Use.Ability`가 그 정의(`AbilityDefinition`), 다른 기능의 결과면 `null`.
- 피해·회복처럼 장르의 핵심 동사인 효과는 `Apply`에서 값을 직접 바꾸지 않고 규칙 함수를 부른다(그래야 반사·면역 같은 기믹이 붙는다).
- 조건은 `Context.User`·`Context.Picked`·`Context.Owner`를 본다. `Use`·`TryUse`·`CanUse` 모두 이 조건으로 판정한다. 굴리고 싶은 확률은 `Game.Chance(확률, 흐름)`(행동 직전 이벤트 `확률`을 거친다).

### 7-5. 기본 효과 Block

`필드 바꾸기`(`Modules/Triggers-Outcomes.md`)와 아래 다섯.

| 효과 | 코드 형식 | 하는 일 |
|---|---|---|
| 스탯 보정 | `AttributeModifierEffect` | Modifier를 붙인다(4-3). 출처 = 이 액티브 효과 ID(인스턴스면 인스턴스 ID). 값 × 효과 배율 |
| 스탯 보정 떼기 | `RemoveModifiersEffect` | 그 출처의 Modifier를 모두 뗀다 |
| 상태 효과 걸기 · 풀기 · 줄이기 | `ApplyStatusEffect` · `RemoveStatusEffect` · `ShortenStatusEffect` | 상태 효과 템플릿을 들인 프로젝트에서만. 칸과 동작은 `Modules/Statuses-Choices.md` 3-2 |

### 7-6. 기본 대상 Block

위에서부터 차례로 돌고, 앞 Block이 낸 대상이 다음 입력이다(비면 고른 대상에서 출발). 자리로 고르기(옆·같은 줄·맞은편)는 `Modules/Grid-Placement.md`. 프로젝트만의 대상("주인공")은 `TargetSelector<T>`를 상속한다.

| 화면 이름 | 코드 형식 | 칸 | 하는 일 |
|---|---|---|---|
| 사용자 자신 | `SelfTarget` | — | 앞 대상을 버리고 사용자(상태 효과·패시브 효과면 가진 쪽) 하나. 사용자가 없으면 아무도 |
| 플레이어 데이터 목록 | `DataListTarget` | `key` · `path` | **앞 대상을 버리고** 그 목록의 요소 모두. 요소가 id 글자면 그 개체를 찾는다. 경로 끝이 id 글자 하나면 그 개체 하나. 보통 맨 앞에 |
| 이벤트의 개체 | `EventFieldTarget` | `field` | 받은 이벤트(행동 직전 이벤트 포함)의 그 필드가 가리키는 개체(글자 → id로 찾음, 객체 → 그대로, 목록 → 요소마다). 이벤트를 받아 발동한 결과에서만 뜻이 있다 |
| 조건으로 거르기 | `FilterTarget` | `path` · `op`(`FieldOp`) · `value` | 필드 검사가 참인 것만(`hp 초과 0`, `element 일치 fire`, `tags 포함 boss`) |
| 상태 효과로 거르기 | `StatusFilterTarget` | `status` · `kind` · `op`(`>=` `<=` `>` `<` `==`) · `stacks` | 중첩 비교가 참인 것만(걸려 있지 않으면 0). "독에 걸린 적" = `poison >= 1`, "디버프 없는 아군" = `kind` 디버프 `<= 0` |
| 무작위 n개 | `RandomTarget` | `count`(기본 1) · `stream`(기본 `target`) | 서로 다른 n개(같은 개체는 한 번만 센다). 결정론 난수. 모자라면 있는 만큼 |
| 정렬해서 n개 | `SortTarget` | `path` · `descending` · `count`(0 = 모두, 기본 1) | 숫자로 정렬해 앞에서 n개(기본 작은 것부터, 같으면 원래 순서). 필드 이름 하나이고 대상에 id가 있으면 스탯(`Game.Attribute`)으로, 경로(`stats.speed`)면 그 값으로 |

- 요약은 화살표로 보인다: `battle › units → team enemy 일치 → hp 0 초과 → hp 작은 것부터 1개: 피해`.
- 난수 흐름은 쓰는 곳마다 이름을 다르게 준다(한 곳에 뽑기를 더해도 다른 곳 결과가 바뀌지 않는다).

### 7-7. 코드로 정의하기 — `AbilityDefinition` · `Usable`

```csharp
var fireball = new AbilityDefinition
{
    Id = "fireball", DisplayName = "파이어볼",
    When = new AllTrigger { triggers = { new UseTrigger(), new ConditionTrigger { condition = new UserAlive() } } },
};
fireball.Outcomes.Add(new TargetedOutcome { targets = { new SelfTarget() }, effects = { new Heal { amount = 15 } } });
session.Abilities.Define(fireball);
```

- `AbilityDefinition`: `Id`(필수) · `DisplayName`(없으면 ID) · `When`(`null`이면 언제나 쓸 수 있다) · `FailText` · `Outcomes` · `Targets`/`Effects`(짧은 형태 — 결과 앞에 "대상에게 효과" 하나).
- `session.Abilities.Define`은 정의를 **복사**해 둔다. 등록한 뒤 원본을 고쳐도 반영되지 않는다(다시 `Define`). 그 ID에 `[BindTo]`가 있으면 결과가 그 코드로 바뀐다. `Get(id)` · `All`.
- 게임에서는 런타임이 시작할 때 DB의 액티브 효과 전부와 사용 기능이 붙은 인스턴스 전부를 등록한다.
- `icon`·프로젝트가 더한 칸은 `AbilityDefinition`·`Use.Ability`에 없다. `Game.Entry<AbilityData>(id)`로 읽는다.

**`Usable`** — 클래스에 붙이는 사용 기능.

```csharp
[Serializable]
public class Item { public string id; public string name; [SerializeReference] public Usable usable; }   // null = 쓸 수 없는 아이템
```

1. 필드 형식은 **정확히 `Usable`**(상속한 형식·`object` 필드는 찾지 않는다). 인스턴스 값의 맨 위 필드만 본다(부모 클래스 필드 포함).
2. `[SerializeReference]`를 붙인다(기능 필드가 되어 `+ 기능`으로 붙인다).
3. `null`이면 기능 없음. 게임 코드는 `if (item.usable is { } use) …`.
4. 칸: `when`(기본 `new UseTrigger()`, 잠금 `사용 · 조건 충족`) · `then`(잠금 `대상에게 효과 · 플레이어 데이터에 주기 · 코딩한 결과`) · `failText`.
5. 등록 ID = **인스턴스 ID**(DB › 인스턴스 항목의 ID). `Item.id` 필드 값과 상관없다. 가방에는 인스턴스 ID를 담는다.
6. 기능 필드 붙이기도 구조라 잠겨 있다. AI가 반영 스크립트에서 인스턴스 값에 `usable = new Usable { … }`을 넣는다. 결과를 코드로 쓰려면 `[BindTo(인스턴스 ID)]`. 코드 정의는 `usable.ToDefinition(id, displayName)`.
7. 여러 아이템이 같은 효과를 나누면 아이템이 액티브 효과 ID를 가리키게 한다: `[DataRef(typeof(IUsableData))] public string ability;` → `Game.Use(item.ability, user, targets)`.

---

## 8. 상황별

예제의 `battle`·`party`·`run`은 플레이어 데이터, 주인공 id는 판마다 `"hero"`라고 본다. 상태 효과로 만드는 것(쿨다운 · 이번 턴 비용 0 · 사용 막기 · 면역)은 `Modules/Statuses-Choices.md` 7절.

- **장비 착용**: Modifier 코드를 쓰지 않는다. DB › 패시브 효과의 `modifiers` + 가진 목록 = 장비 칸(`battle › units[].gear`, 착용 = 목록에 넣는 행동). 같은 반지 둘은 레벨 2라 `perLevel`을 켜면 하나를 벗을 때 그 몫만 빠진다(같은 출처의 `AddModifier`로 붙이면 둘 다 빠진다). 아이템마다 굴린 수치는 `Modules/Gimmicks.md 2-9`.
- **피해 계산 순서**는 장르마다 달라 프로젝트 규칙 함수에 둔다: `Game.Attribute`(최종 스탯)로 계산 → `GameNumbers.RoundToInt` → `Rules.Damage`(행동 직전 이벤트 → 체력 → 이벤트 → 죽음). 카드·적 공격·개발 명령이 모두 `Rules.Damage`를 거친다. 피해 증폭은 기본 0인 스탯(`damageAmp`)에 **플랫**(0.1 = 10%)으로 쌓는다.
- **받는 피해 −5(가시 갑옷)**: 패시브 효과 `thornArmor`(가진 목록 `party › relics`), 발동 `행동 직전 이벤트 받기`(피해, 조건 `targetId 일치 hero`), 결과 `행동 직전 이벤트 고치기` `amount` `더하기` `-5`. 가진 쪽(`party`)에 id가 없어 주인공은 조건으로 고른다(동료마다 가진 특성은 `holderField` `targetId`).
- **순서가 결과를 바꾼다**: 피해 20에 −5와 ×0.5 — −5가 먼저면 8, ×0.5가 먼저면 5. 결과가 달라지는 조합에는 서로 다른 `order`를 준다.
- **되받아치기·반사**: 상태 효과·패시브 효과의 `이벤트 받기`(피해, `holderField` `targetId`) → 대상 `이벤트의 개체`(`sourceId`) → 피해. 때린 쪽이 없는 피해(`sourceId` 빈 독)는 아무도 고르지 않는다. 서로 가시를 가진 둘이 주고받으면 사슬 한도에서 끊기므로 반사 피해는 출처 없이 주거나 피해 이벤트를 쏘지 않는 효과로 준다.
- **죽음 막기(불사)**: 5-5의 `[BindTo]`. 코드 없이는 트리거 `행동 직전 이벤트 받기(죽음)` AND `플레이어 데이터 검사(battle: undyingUsed 거짓)`, 결과 `막기` + `플레이어 데이터에 주기` `battle › undyingUsed` 참(전투 시작 행동이 되돌린다). "체력 절반으로 부활"은 `surviveHp`에 실어 보낸다.
- **두 번 발동(광란)**: 패시브 효과 `frenzy`, 발동 `행동 직전 이벤트 받기(사용; ability 일치 strike)`, 결과 `times` `더하기` `{level}`(레벨 2면 결과 세 번, `Times` 3). 충전식(메아리)이면 `AND 플레이어 데이터 검사(battle: echo 1 이상)` + 결과 `times` `곱하기` 2 + `battle › echo` −1, 순서는 크게(100) — 앞에서 침묵이 막으면 충전이 남는다.
- **도발 · 대신 맞기**: 도발은 공격 대상을 정하는 규칙 함수에 `[Intent("공격")] AttackIntent { attackerId, attackerTeam, targetId, cancelled }`를 두고, 상태 효과 `taunt`(트리거 `행동 직전 이벤트 받기(공격; attackerTeam 일치 enemy)`, `holderField` 비움)의 결과가 `targetId` `값으로 바꾸기` `{user}`. 도발이 둘이면 마지막에 고친 쪽이 남는다(하나만 남기려면 걸 때 다른 도발을 푼다). 대신 맞기(수호)는 피해 행동 직전 이벤트에 `targetTeam`을 싣고(트리거 `피해; targetTeam 일치 ally`) 같은 결과를 **순서 `-10`**으로 둔다 — 뒤의 받는 쪽(가시 갑옷·보호막)이 바뀐 대상을 기준으로 본다. 규칙 함수는 고쳐진 `targetId`로 대상을 다시 찾는다(5-2). 거르기가 계산이면 `[BindTo]`에서 `i.targetId = GameApi.IdOf(c.User);`.
- **수치 2배(Lumin · Critical)**: 상태 효과 `lumin`의 트리거 `행동 직전 이벤트 받기(효과 배율)`, 결과 `multiplier` `곱하기` `2`(5-6). `holderField` `userId`면 걸린 유닛이 쓰거나 발동할 때만, 비우면 누가 쓰든. "맨 오른쪽이면 2배"(Critical)는 놓인 것마다 패시브 효과에 `AND 자리 검사`(사용자, 목록 맨 끝).
- **버프 +20%(코드 없음)**: 액티브 효과 `rage` = `사용자 자신` → `스탯 보정`(`attack`, 퍼센트, `0.2`), `calm` = `스탯 보정 떼기`(source `rage`). 출처가 항목 ID라 두 번 쓰면 +40%, 떼기는 둘 다 — 겹치지 않게 하려면 사용 조건을 둔다. "3턴 동안"·"최대 3중첩"은 상태 효과의 스탯 보정 + `상태 효과 걸기`.
- **마나 조건 + 소모**: 사용 조건 `사용자 필드 검사`(`mana` 이상 3), 소모는 `비용 내기`·`Game.Pay`·`TryPay` 또는 프로젝트 효과 Block으로 낸다 — `필드 바꾸기` 더하기는 효과 배율이 곱해져 2배 소모가 된다.
- **포션(사용 기능 + `[BindTo]`)**: `[BindTo("potion")] static void Potion(TriggerContext c)`에서 가방 개수를 확인해 없으면 `throw c.Game.Fail("fail.noPotion", "포션이 없습니다.")`, 있으면 줄이고 회복한다(한 행동). `CanUse`는 이 검사를 모르므로 미리 흐리게 하려면 사용 조건 Block(가방에 있음)을 트리거에 둔다. 코드 없이: 사용 조건 + 결과 `플레이어 데이터에 주기 · party › bag`(`potion` → `-1`).

---

## 9. 주의할 점

- 행동 직전 이벤트가 걸리지 않음 — 규칙 함수를 거치지 않고 값(`hp`)을 직접 바꾸는 곳은 건너뛴다(형식이 다르거나 `[Intent]`가 없는 경우는 5-2).
- 대상·사용자에 `id`가 없음 — 최종 대상이 되면 예외로 사용 전체가 취소된다.
- 도전과제의 결과에서 고른 대상을 기대 — `Picked`는 `Game.Use`로 쓸 때만 있다.
- 그 밖의 증상은 본문에 있다: 값이 0이거나 그대로(4-2 · 4-4) · 고치기가 아무 일도 안 함(5-2, 5-3의 Journal 경고) · `+ 블럭`에 `행동 직전 이벤트 받기`가 없음(5-4) · 효과 배율이 안 곱해짐(5-6) · 버튼은 켜져 있는데 누르면 실패(6-2 · 7-3) · 대상이 아무도 없음(7-6).
