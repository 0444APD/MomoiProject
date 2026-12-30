# 인벤토리 시스템(선택 모듈)

같은 원본의 아이템을 ID와 개수로 겹쳐 담는 가방이다(물약 ×12, 재료 ×30). 슬롯 하나 = 인스턴스 ID 하나 + 개수.
모듈은 `Optional/Inventory`(어셈블리 `GBible.Inventory`, 네임스페이스 `GBible.InventorySystem`)다. 아이템을 사고 · 줍고 · 쓰고 · 납품하는 게임을 만들 때 읽는다. 아이템을 집어 옮기는 화면의 조작은 이 모듈을 켜지 않아도 5절을 쓴다.

말: **슬롯**(`InventorySlot` — 아이템 ID와 개수) · **인벤토리**(`Inventory` — 슬롯 목록 + 슬롯 수 제한) · **인스턴스**(DB › 인스턴스의 원본 객체 하나 — 포션 · 철검) · **겹치기 최대 수**(`maxStack` — 한 슬롯의 최대 개수. 아이템마다 달라 넣을 때마다 넘긴다).

## 1. 핵심 규칙

- [필수] 인벤토리는 행동(`GameAction`) 안에서 꺼내 바로 고친다. 행동 밖의 `Modify`는 Undo 단위가 없고 멀티에서 서버로 가지 않는다 — 개발 도구 · 테스트 준비에서만 쓴다.
- [필수] 슬롯 수(`capacity`)는 **밸런싱 값**으로 두고, 판 시작 행동(또는 인벤토리를 늘리는 행동) 안에서 넣는다.
- [필수] 슬롯 수 · 겹치기 · 장비 슬롯의 종류가 명세서에 없으면 만들기 전에 묻는다. 옮기는 법은 5절이 기본이라 묻지 않는다.
- 안 될 때 조용히 `return`하지 않고 던진다(`Game.Fail`). 조용히 끝내면 행동이 "성공"으로 남아 Undo 한 칸을 차지하고 아무 글도 뜨지 않는다. 던지면 그때까지 바꾼 것이 모두 취소되므로 검사 순서를 맞출 필요가 없다.
- 골드는 직접 빼지 않고 `Game.Pay`로 치른다(`Modules/Progress-Balance.md`).

**이 기능이 맞는 때**: 같은 원본의 아이템이 모두 같아 ID와 개수로 겹칠 수 있을 때. 아이템이 하나하나 다르면(무작위 접사 · 내구도 · 강화 수치 · 품질) 켜지 않는다. 대신 판 데이터에 객체 목록(`List<GearItem>` — `{ id, item: "ironSword", affixes, durability }`, id는 `Game.NewId`)을 두고 슬롯 수 · 겹치기 · 장비 칸은 규칙 함수로 만든다. 둘이 섞이면 재료만 이 기능, 장비는 객체 목록으로 나눈다. 장비 효과는 DB › 패시브 효과의 가진 동안 스탯 보정이다(`Modules/Custom-Features.md` 2-6).

## 2. 켜기와 준비

1. **켜기**(선택 기능 ID `inventory`): AI는 `ProjectSettings/MomoiProject/Features.json`의 `enabled`에 `inventory`를 더한다(명세서에 켠 것만). 개발자가 켜 달라고 하면 `Editor.request`의 `선택 기능 켜기`로도 된다. 켜진 것을 확인하는 법은 `Modules/Setup.md` 9절. asmdef 참조가 선택 기능 중 **이것만 Rules · Tests에도** 들어간다. `Inventory` 형식을 쓰는 코드는 그 컴파일이 끝난 뒤에 쓴다.
2. 아이템 클래스를 코드로 쓴다(아래).
3. DB › **인스턴스**에 아이템마다 항목: ID(예 `potion`) · **instanceType** = 아이템 클래스 · **value** = 값. AI는 DB 반영 스크립트로 만든다(`Modules/Data.md`).
4. 인벤토리를 둘 곳을 정한다.
   - **판 · 프로필 클래스의 필드**(`RunState`에 `public Inventory bag = new Inventory();`): 키를 따로 만들지 않는다. 판에만 있으면 `RunState`, 판이 끝나도 남는 창고는 `Profile`.
   - **플레이어 데이터 키 하나**: DB › 플레이어 데이터에 ID(예 `player.inventory`) · **zone**(이번 판 `Session`, 계정에 남으면 `Meta`) · **valueType** = `GBible.InventorySystem.Inventory`. 반영 스크립트가 돌고 다시 컴파일하면 `GameIds.PlayerData.PlayerInventory`(`PlayerDataKey<Inventory>`)가 생긴다.
5. 플레이 중 통합 모니터 › 지금의 모든 값에서 슬롯의 **item** 칸은 인스턴스 목록 드롭다운이다(`[DataRef(typeof(InstanceData))]`).

**아이템 클래스는 평범한 `[Serializable]` 클래스다.** `GameData`로 만들지 않는다(그건 DB 종류다 — 아이템 원본은 `InstanceData`가 감싸는 객체). 종류는 상속으로 나누지 않고 한 클래스에 필드를 둔다. `id`는 인스턴스를 개체로 찾을 일(`Game.Find`)이 있으면 둔다. 등급 · 종류는 키워드. 기능 필드 `[SerializeReference] public Usable usable;`이 붙어 있으면 게임이 켜질 때 그 인스턴스가 `Game.Use(인스턴스 ID, …)`로 쓸 수 있는 것으로 등록된다(비면 쓸 수 없는 아이템).

```csharp
using System;
using GBible;
using UnityEngine;

[KeywordGroup("아이템 종류")]
public static class ItemKind
{
    public const string Consumable = "consumable";
    public const string Material = "material";
    public const string Equipment = "equipment";
}

[Serializable]
public class Item
{
    public string id;
    public Sprite icon;
    [Keyword(typeof(ItemKind))] public string kind = "";
    public int maxStack = 99;
    public int price;
    [SerializeReference] public Usable usable;            // 사용 기능(없으면 null)
    [ShowIf(nameof(usable))] public int cooldown;          // 사용 기능이 있을 때만 보이는 칸
}
```

인스턴스 편집에서 빈 기능 필드는 **+ 기능**으로 붙인다. 사용 기능의 칸은 `when`(트리거: 기본 "사용", AND로 사용 조건)과 `then`(결과: 대상에게 효과 · 플레이어 데이터에 주기 · 코딩한 결과)이다(`Modules/Stats-Abilities.md`).

## 3. API

```csharp
// GBible.InventorySystem
[Serializable] public sealed class InventorySlot { public string item; public int count; }   // item = 인스턴스 ID
[Serializable] public sealed class Inventory { public int capacity; public List<InventorySlot> slots; /* + 메서드 */ }
```

`capacity`는 슬롯 수, **0이면 제한 없음**(처음 값). `slots`는 앞에서부터 채운다.

| 메서드 | 뜻 |
|---|---|
| `CountOf(itemId)` · `Has(itemId, count = 1)` | 모든 슬롯의 개수 합 · 그만큼 있나 |
| `Add(itemId, count, maxStack)` → 남은 개수 | 같은 아이템의 덜 찬 슬롯부터 채우고 남으면 새 슬롯. 슬롯이 모자라 못 넣은 개수를 돌려준다(다 들어가면 0) |
| `RoomFor(itemId, maxStack)` | 값을 바꾸지 않고 넣을 수 있는 개수. 제한 없으면 `int.MaxValue` |
| `Remove(itemId, count = 1)` → 실제로 뺀 개수 | 뒤쪽 슬롯부터 줄이고 빈 슬롯은 없앤다. 모자라면 있는 만큼만 |
| `TryRemove(itemId, count = 1)` → 성공 여부 | 다 있을 때만 빼고 모자라면 아무것도 바꾸지 않는다(값을 치를 때) |

```csharp
var inventory = Game.Get<Inventory>("player.inventory");          // 행동 안. 또는 생성 코드 Game.Data().PlayerInventory
int left = inventory.Add("potion", 150, 99);                       // 99 + 51 두 슬롯, left = 0
if (inventory.RoomFor("ironSword", 1) < 1) { /* 가득 참 */ }
inventory.capacity = (int)Game.Balance(GameIds.Balance.BagSlots);  // 판 시작 행동의 Run 안. bagSlots = DB › 밸런싱 값

// 행동 밖 — 개발 도구 · 테스트 준비에서만
GBibleRuntime.Session.Data.Modify<Inventory>("player.inventory", inv => inv.Add("potion", 1, 99));

// 아이템 정보: 슬롯에는 ID만 있다
var item = GBibleRuntime.Session.Instances?.Invoke(slot.item) as Item;   // 원본: 고치지 않는다
var copy = GBibleRuntime.Session.CopyInstance(slot.item) as Item;         // 깊은 사본
```

## 4. 상황별

### 4-1. 상점에서 사기(행동 하나 = Undo 한 번)

```csharp
using System;
using GBible;
using GBible.Data;               // DataRef · InstanceData
using GBible.InventorySystem;

[Serializable]
public sealed class BuyItem : GameAction
{
    [DataRef(typeof(InstanceData))] public string item;   // 인스턴스 ID(DB 원본은 객체가 아니라 글자 ID로)
    public int count = 1;

    protected override void Run()
    {
        var info = Game.Session.Instances?.Invoke(item) as Item
                   ?? throw new InvalidOperationException($"[상점] 없는 아이템 '{item}'입니다.");   // 화면이 막았어야 하는 일(프로그래머 실수)
        var inventory = Game.Get<Inventory>("player.inventory");
        if (inventory.RoomFor(item, info.maxStack) < count)
            throw Game.Fail("fail.bagFull", "인벤토리에 자리가 없습니다.");                          // 플레이어에게 보일 실패
        Game.Pay("player.gold", null, info.price * count, what: "gold.name");                       // 모자라면 "골드이(가) 모자랍니다(30 / 50)."
        inventory.Add(item, count, info.maxStack);
    }

    public override string Describe() => $"{item} ×{count} 사기";
}

// 화면 코드(GameScreen.OnOpen): 누르면 행동을 보내고, 플레이어용 실패의 글은 알림으로 뜬다
OnClick("buy", () => new BuyItem { item = "potion", count = 3 });
```

- `Game.Pay(키, 경로, 양, what: 이름)`: 단순 값 플레이어 데이터(`player.gold`)면 경로는 `null`. `what`에는 텍스트 키(`gold.name` = "골드"). 비용을 고치는 행동 직전 이벤트("상점 가격 −20%")가 이 자리에 붙는다.

### 4-2. 전리품 — 차면 남은 것을 바닥에

```csharp
// PickUpLoot : GameAction의 Run — Add가 돌려준 남은 개수를 이벤트로 알린다
var left = Game.Get<Inventory>("player.inventory").Add(item, count, maxStack);
if (left > 0) Game.Events.Publish(new ItemDropped { item = item, count = left });   // [Serializable, GameEvent("아이템 떨어짐")]
```

### 4-3. 포션 사용 — 사용 기능 + 쓴 아이템 하나 빼기

포션 인스턴스의 `usable` 결과에 "대상에게 효과(회복)"와 아래 코딩한 결과 "쓴 아이템 하나 빼기"를 넣는다. 사용은 `Game.Use(인스턴스 ID, 사용자, 대상)` 행동 하나라 Undo 한 번에 효과와 개수가 함께 돌아간다. 결과의 컨텍스트 `Owner`(`TriggerContext` — 결과가 실행되는 순간의 정보: `Owner` · `User` · `Picked` · `Game`)가 쓴 인스턴스 ID다.

```csharp
[Serializable, BlockInfo("쓴 아이템 하나 빼기", Category = "인벤토리", Description = "사용 기능의 결과에 넣는다. 쓴 인스턴스를 인벤토리에서 하나 뺀다.")]
public sealed class ConsumeUsedItem : Reward
{
    [PlayerDataRef] public string inventory = "player.inventory";

    public override RewardEffect Effect => RewardEffect.Reversible;

    public override void Grant(GameSession session)
    {
        var itemId = Context?.Owner;
        if (string.IsNullOrEmpty(itemId)) return;
        var bag = session.Game.Get<Inventory>(inventory);
        if (!bag.TryRemove(itemId, 1)) throw session.Game.Fail("fail.noItem", "{item}이(가) 없습니다.", ("item", itemId));   // 사용 전체가 취소된다
    }

    public override string Describe(INameResolver names) => "쓴 아이템 1개 빼기";
}

// 씬 코드 — 쓰기
public static void UsePotion(string heroId)
{
    GameScreens.Do(() => new UseAbility { ability = "potion", user = heroId, targets = { heroId } });   // 안 되는 까닭은 알림으로 뜬다
}
```

- 결과를 통째로 코드로 쓰려면 `[BindTo("potion")] static void Drink(TriggerContext c)`를 인스턴스 ID에 붙인다(그 인스턴스의 결과 칸 대신 이 함수가 결과가 된다). 안에서 위와 같이 `TryRemove`로 빼고 거짓이면 던진다. 회복 대상은 `c.User`.
- 사용과 개수 줄이기를 한 단위로 하는 다른 길: 행동 하나 안에서 `TryRemove` 후 `Game.Use`(행동 안의 `Game.Use`는 그 행동의 일부로 실행된다).

### 4-4. 퀘스트 납품 — 모두 있을 때만

```csharp
protected override void Run()   // DeliverQuestItems : GameAction — item = "goblinEar", count = 5, rewardGold = 300
{
    if (!Game.Get<Inventory>("player.inventory").TryRemove(item, count))
        throw Game.Fail("fail.questItems", "{item:이} {count}개 있어야 합니다.", ("item", item), ("count", count));
    Game.Set("player.gold", Game.Get<int>("player.gold") + rewardGold);
}
```

- 값 `{item}`에 인스턴스 ID를 넣으면 틀이 지금 언어의 이름(`<ID>.name`)으로 바꾼다(`Modules/Text.md` 3-2).
- 재료가 여럿이면 하나씩 `TryRemove`하고 모자란 곳에서 던진다. 앞에서 뺀 재료는 행동 실패로 함께 돌아간다.

### 4-5. 인벤토리 화면(읽기만)

화면 코드의 목록(`Modules/UI-Screens.md` 7절)으로 그린다. 슬롯에는 `id`가 없어 목록 칸은 **자리 번호**로 이어진다.

```csharp
[BindTo(GameIds.Screen.Bag)]                       // DB › 화면 'bag' + UI/Screens/Bag.uxml(목록 칸 UXML 'BagSlot')
public class BagScreen : GameScreen
{
    protected override void OnOpen() =>
        List("slots", Item("BagSlot"), () => Game.Get<Inventory>("player.inventory").slots, (cell, slot) =>
        {
            var item = Game.Session.Instances?.Invoke(slot.item) as Item;     // 원본 — 읽기만
            cell.Q<Label>("name").text = Texts.NameOf(slot.item);
            cell.Q<Label>("count").text = slot.count.ToString();
            if (item?.icon != null) cell.Q("icon").style.backgroundImage = new StyleBackground(item.icon);
        }, "player.inventory");                     // 이 키가 바뀌면 다시 그린다
}
```

칸에 버튼을 둘 때(판 데이터 `potions`가 `Inventory`인 HUD): 칸은 자리 번호로 이어지므로 누를 때 지금 값을 읽게 **그릴 때마다** `userData`에 적는다. 남은 슬롯(`capacity − slots.Count`)은 빈 칸으로 채운다.

```csharp
var potions = List<InventorySlot>("potions", Item("PotionSlot"), () => Game.Data().Run.potions.slots, (element, slot) =>
{
    element.Q<Label>("name").text = Texts.Get("hud.potion", ("potion", slot.item), ("count", slot.count));
    element.userData = slot.item;
}, GameIds.PlayerData.Run.Id);
potions.OnCreate = (element, _) => OnClick(element.Q<Button>("drink"), () => new DrinkPotion { potion = (string)element.userData });
```

### 4-6. 여러 인벤토리(장비창 · 창고)

인벤토리는 값 형식이라 플레이어 데이터를 여러 개 만들면 된다(`player.inventory` · `player.storage`). 또는 프로젝트 클래스 안에 필드로 둔다.

```csharp
[Serializable]
public class PlayerBags
{
    public Inventory bag = new Inventory { capacity = 20 };
    public Inventory storage = new Inventory { capacity = 100 };
}
```

이 클래스를 플레이어 데이터의 값 형식으로 고르면 처음 값부터 슬롯 수가 정해진다(개발자가 바꿀 수이면 1절대로).

## 5. 조작 — 기본으로 쓰는 방식

아이템을 옮기는 화면(가방 · 장비 · 창고 · 상자 · 상점)은 이 절대로 만든다. 옮기는 법을 따로 묻지 않고, 명세서나 개발자가 다르게 정한 것만 바꾼다. 게임에 없는 것(살피는 상자 · 부착물 · 단축키 …)은 그 줄만 뺀다.

**끌어다 놓기가 아니라 집어 들기다.** 한 번 누르면 든 것이 마우스를 따라다니고, 다시 누르면 놓는다. 단추를 누르고 있지 않아도 되므로 든 채로 나누고 · 바꾸고 · 다른 창을 연다.

### 5-1. 바탕

- 칸은 **자리가 고정된 목록**이다(빈 칸이 가운데 있을 수 있다). 3절의 `Inventory`는 앞에서부터 채우는 목록이라 이 조작에 맞지 않는다 — 프로젝트의 칸 클래스(`{ item, count, 그 칸만의 정보, IsEmpty }`) 목록을 칸 수만큼 채워 둔다.
- **든 것도 규칙 데이터다**(캐릭터의 `cursor` 칸 하나). 저장 · Undo · 멀티에서 아이템이 사라지거나 둘이 되지 않는다.
- 누르기는 모두 행동 하나로 보낸다: `ClickSlot { container, index, click }` — 컨테이너(가방 · 장비 · 창고 · 상자 · 상점) × 누른 법(왼쪽 · 오른쪽 · 빠른 이동). 화면은 무엇이 일어날지 정하지 않는다.
- 안 되는 일은 조용히 넘기지 않고 이유를 알린다(`Game.Fail` — 가방이 가득 참 · 맞지 않는 칸).

### 5-2. 누르기

| 누른 법 | 든 것이 없을 때 | 든 것이 있을 때 |
|---|---|---|
| 왼쪽 | 한 묶음을 통째로 든다 | 빈 칸 = 모두 놓는다 · 같은 아이템 = 최대 수까지 합치고 남은 것은 손에 · 같은 아이템인데 가득 참 = 그대로 · 다른 아이템 = 맞바꾼다 |
| 오른쪽 | 절반(올림)을 든다. 하나뿐이거나 겹치지 않는 것이면 왼쪽과 같다 | 빈 칸 · 같은 아이템 = 하나만 놓는다 · 다른 아이템 = 맞바꾼다 |
| Ctrl · Shift + 누르기(빠른 이동) | 열려 있는 맞은편 컨테이너로 보낸다 — 덜 찬 같은 묶음부터 채우고, 그다음 앞의 빈 칸. 못 들어간 것은 남는다. 맞은편이 없으면 장비는 입고 나머지는 그대로 | 같다(든 것은 그대로) |
| 왼쪽을 길게(소비 아이템) | 그 자리에서 쓴다. 칸에 누르는 게이지가 차고, 다 차기 전에 떼거나 칸을 벗어나면 드는 것이 된다 | — |

- 길게 누르는 시간은 DB › 밸런싱 값.
- 맥에서는 Ctrl + 누르기가 오른쪽 단추로 올 수 있다. Ctrl이 눌려 있으면 어느 단추든 빠른 이동으로 받는다.

### 5-3. 들고 있는 동안

- 든 것은 매 프레임 마우스를 따라가고 맨 위에 그린다. 누름을 받지 않는다(`picking-mode="Ignore"`).
- 툴팁은 뜨지 않는다. 대신 화면 아래에 지금 할 수 있는 일(놓기 · 버리기 · 팔기)을 한 줄로 보인다.
- 칸 묶음의 **바깥**을 누르면 바닥에 떨어뜨린다. 칸과 칸 사이 · 제목을 눌렀을 때는 아무 일도 없다 — 묶음 둘레에 보이지 않는 여유를 두어 빗나간 누름에 버려지지 않게 한다.
- 화면을 닫으면 든 것은 가방으로 돌아간다. 자리가 없으면 발밑에 떨어진다.

### 5-4. 컨테이너마다

- **장비**: 칸마다 받는 종류가 하나다. 맞지 않으면 맞바꾸지 않고 이유를 알린다. 빈 칸에는 종류의 이름을 흐리게 적는다. 빠른 이동은 가방으로 벗는다. 벗는 데 시간이 드는 게임이면 짧게 기다리는 게이지를 보이고, 다른 것을 누르거나 맞으면 끊긴다.
- **장비의 부착물**: 든 부착물을 장비 위에 놓으면 붙는다. 부착물이 있는 장비를 오른쪽으로 누르면 마지막에 붙인 것이 떨어져 손에 들린다.
- **칸을 늘리는 가방(배낭)**: 입으면 기본 칸 아래에 칸이 더 생긴다. 벗을 때 그 칸의 것은 앞의 빈 칸으로 옮기고, 다 들어가지 않으면 벗을 수 없다.
- **상자(전리품)**: 살피기 전의 칸은 가려져 있고 건드릴 수 없다. 열어 둔 동안 앞에서부터 저절로 하나씩 살피고, 가려진 칸을 누르면 그것부터 살핀다. 살피는 게이지는 그 칸 위에 뜬다. 멀티면 살핀 것은 사람마다 따로다.
- **창고**: 가방과 똑같이 누른다.
- **상점**: 상점의 칸은 들거나 맞바꾸지 못한다. 왼쪽 = 하나 사기 · 빠른 이동 = 한 묶음 사기. 내 칸을 빠른 이동 = 팔기, 든 것을 상점 쪽 아무 데나 놓기 = 팔기(오른쪽 단추면 하나만). 든 것이 있거나 가방이 가득 차면 살 수 없다. 값은 칸 아래에 늘 보이고 모자라면 색으로 알린다. 파는 값은 툴팁과 아래의 한 줄에 보인다.

### 5-5. 단축키 칸

- 단축키에는 칸이 아니라 **아이템의 종류**를 건다. 가방에서 자리를 옮겨도, 다 쓰고 새로 주워도 그대로다. 쓰면 가방의 첫 번째 것이 쓰인다.
- 걸기: 가방의 아이템에 마우스를 올리고 Ctrl + 숫자, 또는 든 채로 단축키 칸을 누른다(든 것은 그대로 손에 있다). 이미 걸린 것은 덮어쓴다. 비우기: 단축키 칸을 오른쪽으로 누른다.
- 쓰기: 숫자 키(길게 눌러야 하는 아이템이면 누르고 있는다). 숫자를 누른 채 휠을 굴리면 같은 쓰임의 아이템이 펼쳐지고, 떼면 고른 것이 걸린다.

### 5-6. 칸과 화면

- **칸 하나**(`KitSlot`(`Modules/UI-Kit-Basics.md` 8절) 또는 `KitFrame`): 그림 · 개수(둘 이상일 때만, 오른쪽 아래) · 남은 양 게이지(양이 있는 것은 개수 대신, 아래) · 단축키 숫자(왼쪽 위) · 가림 · 살피는 게이지 · 누르는 게이지.
- **자리**: 내 것(장비 + 가방)은 언제나 같은 쪽 벽에 한 묶음으로 붙고, 맞은편(상자 · 창고 · 상점)은 언제나 반대쪽이다. 무엇을 열어도 내 것의 자리는 움직이지 않는다.
- **툴팁**(`KitTip`, `follow: true`): 이름 · 설명 · 그 종류의 값(남은 양 · 내구도 · 늘어나는 칸 · 부착물 · 스탯) · 지금 할 수 있는 일(떼기 · 사는 값 · 파는 값). 가려진 칸은 "아직 살피지 않음".
- 칸은 처음에 만들어 두고 매번 값만 바꾼다. 칸의 인덱스가 규칙 목록의 인덱스다.

```csharp
void Wire(VisualElement cell, Container kind, int index)
{
    cell.RegisterCallback<PointerDownEvent>(e =>
    {
        if (e.button > 1) return;
        var click = e.ctrlKey || e.commandKey || e.shiftKey ? Click.Quick : e.button == 1 ? Click.Right : Click.Left;
        GameScreens.Do(() => new ClickSlot { container = kind, index = index, click = click });
        e.StopPropagation();   // 묶음의 바깥(버리기)까지 가지 않게
    });
    KitTip.On(cell, tip => { if (Hero.cursor.IsEmpty) Describe(tip, SlotsOf(kind)[index]); }, follow: true);
}
```

## 6. 주의할 점

- **maxStack 불일치**: `Add` · `RoomFor`는 넘긴 `maxStack`만 본다. 아이템 클래스의 값(`Item.maxStack`)을 일관되게 넘긴다.
- **잘못된 값**: 빈 ID나 0 이하 개수로 `Add`하면 아무것도 바꾸지 않고 넘긴 개수를 그대로 돌려준다(0 이하면 0). 0 이하로 `Remove`하면 0.
- **결과 블록 '플레이어 데이터에 주기'로 슬롯 더하기**: 겹치기 규칙(`Add`)을 거치지 않는다. 겹쳐 넣으려면 `Add`를 부르는 코딩한 결과를 만든다(4-3의 방식).
- **인스턴스 ID 바꾸기**: 슬롯은 ID 글자를 담는다. DB에서 ID를 바꾸면 에셋 안의 `[DataRef]` 참조는 따라가지만, 저장된 판 · 프로필(`run.json` · `profile.json`)의 슬롯 값은 **출시됨** 상태에서 바꾼 경우에만 불러올 때 새 ID로 바뀐다. 개발 중에 바꿨으면 통합 모니터 › 명령의 **새 판**으로 판을 지우고 시험한다(`Modules/DB-Editor.md`).
- 기능을 끄면 `Inventory` 형식을 쓰는 플레이어 데이터는 값 형식을 찾지 못해 검증 오류가 난다.
- **한계**: 슬롯은 앞에서부터 채우고 빈 슬롯은 없애는 목록이라 **고정 슬롯**(3번 슬롯에 두기) · **슬롯 옮기기**(드래그로 자리 바꾸기) · **슬롯마다의 정보**(품질 · 내구도 · 강화 수치)가 없다. 집어서 옮기는 화면(5절)이나 칸마다 다른 정보가 필요하면 프로젝트 클래스에 목록 필드로 직접 둔다(`[Serializable] class BagSlot { public string item; public int count; public int quality; }`의 `List<BagSlot>`. 여러 칸을 차지하는 아이템이면 자리 `Placement` — `Modules/Grid-Placement.md`).
