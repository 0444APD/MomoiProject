# 데이터 — 플레이어 데이터 · Game API · 인스턴스 · 키워드

게임 중에 바뀌는 값(플레이어 데이터), 그 값을 찾고 쓰는 창구(`Game`), DB에 채워 두는 원본(인스턴스), 정해진 목록에서 고르는 글자 값(키워드)을 다룬다.
행동·Undo·난수·시간과 장르별 추천값 표(9절)는 `Modules/Actions-Time.md`, 저장 파일·버전 변환은 `Modules/Save-Settings.md`.

## 1. 핵심 규칙

공통 규칙(행동 안에서만 바꾸기 · `[Serializable]` · 컬렉션 형식 · 에셋 참조 · 원본 고치지 않기 · 난수 · 시각)은 `Modules/Core.md` 1절에 있다. 여기는 데이터에만 해당하는 것이다.

- 게임 중에 바뀌고, 되돌리거나·저장하거나·기록하거나·조건으로 검사할 값은 플레이어 데이터에 둔다. 넣지 않는 것: 매 프레임 바뀌는 위치·속도·애니메이션 상태(매 프레임 기록이 쌓인다 — MonoBehaviour 쪽에 둔다), 화면 상태, 계산으로 얻는 값(합산 공격력), 게임 중에 안 바뀌는 정의 데이터(DB 항목).
- 자리: 시작 설정이 만든 두 키 — `run`(`RunState`, 세션 구역 = 이번 판)·`profile`(`Profile`, 메타 구역 = 판이 끝나도 남음). 값은 `Assets/MomoiProject/Code/Rules/PlayerData.cs`의 이 클래스에 필드로 더한다. 새 키가 필요하면 DB 반영 스크립트로 만든다(2-2).
- [필수] 데이터를 바꾸는 `Game` 멤버(`Set`·`Use`·`Pay`·`ApplyStatus`·`NewId` …)도 행동 안에서 쓴다. 화면 코드는 읽기(`Find`·`All`·`CanUse`·`Preview`)와 `Game.Do`만 쓴다. 행동 밖에서 고친 값은 기록되지만 Undo되지 않는다(2-6).
- [필수] 찾을 객체는 `public string id;`를 두고, id는 **플레이어 데이터 전체에서 하나**다(형식이 달라도). 새 객체·사본의 id는 `Game.NewId`(3-4).
- [필수] 규칙이 `Dictionary`를 훑는 순서에 기대지 않는다. 내용이 같아도 Undo·불러오기·받는 쪽(멀티)에서 순서가 달라질 수 있다. 차례가 필요하면 `List`에 두거나 키를 정렬해 훑는다.
- [필수] 키워드 ID(상수의 **값**)는 한 번 쓰면 바꾸지 않는다(저장·DB에 남는다). 코드 이름만 바꾸려면 상수 **이름**을 바꾼다.
- [필수] DB 항목·인스턴스에 저장되는 enum은 숫자로 저장된다. 값을 끝에만 더한다(순서 바꾸기·중간 끼우기 금지).
- 오래 들고 있을 것은 객체가 아니라 id로 들고 `Find`로 다시 찾는다(Undo는 원래 인스턴스로 돌리지만 불러오기·멀티 받는 쪽은 다른 인스턴스다). 행동 필드에 넣는 것은 옛 객체여도 된다(실행 직전에 같은 id의 지금 객체로 바뀐다).

## 2. 플레이어 데이터

### 2-1. 말과 구역

| 말 | 뜻 |
|---|---|
| 플레이어 데이터 | ID(키) 하나에 값 하나. 값은 **단순 값**(숫자·글자) 또는 **데이터 값**(클래스 객체). 모두 세션의 `PlayerDataStore`(`session.Data`)에 산다 |
| 세션 (`GameSession`) | 게임 한 판의 실행 전체(데이터·이벤트·난수·기록·행동). 싱글은 `GBibleRuntime.Session` 하나를 시스템이 만든다 |
| 구역 (`DataZone`) | `Session`(판 — 판 저장 `run.json`, 새 판에 처음 값으로) · `Meta`(프로필 — `profile.json`, 판이 바뀌어도 남음). 두 가지뿐. 쓰는 법·Undo 규칙은 같다 |
| Mirror | 시스템이 데이터 값마다 들고 있는 사본. 마지막으로 비교한 순간의 모습 |
| Sync | 실제 값과 Mirror를 비교해 바뀐 곳만 기록하고 Mirror를 맞추는 동작 |
| ChangeSet | Sync 한 번의 변경 묶음. 앞으로 기록(새 값 — 멀티에서 다른 쪽에 보냄)과 뒤로 기록(옛 값 — Undo) |
| 비교 코드 | 컴파일할 때 `GBible.CodeGen`이 `[Serializable]` 클래스·구조체 안에 넣는 메서드(`__gb_*`). Sync는 이것으로 비교한다(실행 중 리플렉션 없음) |
| 예전 방식 | 비교 코드로 못 다루는 데이터의 느린 비교(리플렉션으로 값 전체 복제·비교). 기록 규칙이 다르다(2-8) |

장르별 구역 추천은 `Modules/Actions-Time.md` 9절의 표에 있다.

### 2-2. 키 만들기

DB › 플레이어 데이터(`PlayerDataEntry`, 사이드바 **요소** 그룹) 항목이다. 게임이 시작할 때 저절로 등록되고 코드에서는 생성된 상수로 쓴다. 이 탭의 **+ 새로 만들기**는 개발자에게 잠겨 있다 — AI가 DB 반영 스크립트로 만든다.

```csharp
// Assets/MomoiProject/Code/Editor/Seeds/DataSeeds.cs — [DbSeed] 함수 안
if (EditorDatabase.Instance.FindById("battle.board") == null)
{
    var entry = (PlayerDataEntry)EditorDatabase.Staging.Add(typeof(PlayerDataEntry), "battle.board");
    entry.zone = DataZone.Session;
    entry.valueType = typeof(Board).FullName;      // 값 형식(형식 전체 이름)
}
```

- **ID**: lowerCamelCase, 분류는 점(`player.gold`, `battle.board`). 대소문자만 다른 ID는 같은 ID로 본다.
- **칸**: 구역(`zone`) = `Session` 또는 `Meta` · 값 형식(`valueType`) = 기본 형식(double·int·long·float·bool·string·DateTime·TimeSpan), 내 코드 범위의 enum, 내 코드 범위의 공개 `[Serializable]` 클래스 중 추상이 아니고 담을 수 없는 필드가 없는 것 · 기본값(`defaultValue`) = 단순 값만(글자로 적는다 — 클래스는 필드 초기화·생성자로 시작한다).
- **멀티 칸**(명세서 0절 '있음'): '플레이어마다'(`perPlayer` — 판 구역만, 실제 키 `ID:번호`, 코드·Block은 ID 그대로 쓰면 행동한 플레이어 몫) · '그 사람에게만 보임'(`ownerOnly`) · '방이 끝나도 서버에 남김'(`onAccount` — 그 사람의 서버 계정에 둔다. 판 저장·새 판에는 들지 않는다). 자세히는 `Modules/Multiplayer.md`.
- **`GameIds` 상수가 생기는 때**: 새 항목이 적용되고 Unity가 다시 컴파일한 **뒤에** `GameIds.PlayerData.X`·`Game.Data().X`를 쓸 수 있다. 같은 응답 안의 코드는 그 전까지 ID 글자로 읽는다.
- **DB 검증**: 값 형식을 못 찾음 · 담을 수 없는 필드 · 기본값을 못 읽음 → 오류. 비교 코드로 못 다루면 "비교 코드로 다룰 수 없어 예전 방식(리플렉션, 더 느림)으로 비교합니다" 경고.
- 플레이 중에는 **MomoiProject › 모니터 › 데이터** 탭에서 판 데이터(세션 구역)·프로필 데이터(메타 구역)를 보고 고친다.

### 2-3. 읽고 쓰기

```csharp
using GBible;
using GBible.Ids;

// 행동의 Run 안(바꾸는 것은 행동 안에서)
Game.Data().PlayerGold += 100;                                                  // 단순 값: 읽고 쓰기
Game.Data().PlayerInventory.items.Add(new Item { id = Game.NewId("item") });   // 데이터 값: 실제 객체를 꺼내 안쪽을 고친다

// 화면 코드: 읽기만
int gold = GBibleRuntime.Game.Data().PlayerGold;
```

| 쓰는 것 | 하는 일 |
|---|---|
| `GameIds.PlayerData.X` | `PlayerDataKey<값 형식>` 상수. 이름 = ID의 파스칼 표기(`player.gold` → `PlayerGold`). `string`으로 자동 변환되어 문자열 키 자리에도 넣는다. 생성 위치에서 값 형식을 참조할 수 없으면 `const string`(ID)으로만 생긴다 |
| `Game.Data().X` | `GameIds.cs`와 함께 생기는 확장 메서드(`GBible.Ids`). 단순 값은 get/set 속성, 데이터 값은 읽기 전용(실제 객체). `run` → `Game.Data().Run` |
| `data.Get(key)` · `Get<T>("id")` · `Get("id")` · `GetNumber` · `GetBool` · `GetString` | 읽기. 데이터 값은 **저장소의 실제 객체**(복사본 아님). 단순 숫자는 안에서 `double`이고 선언한 형식으로 바꿔 준다 — 정수로 읽을 때 0에서 먼 쪽으로 반올림(2.5 → 3, −2.5 → −3, `GameNumbers.Round`와 같다). 정의 안 된 키 → "정의되지 않은 플레이어 데이터" 예외 |
| `data.Set(key, 값)` | 통째로 바꾸기. 단순 값은 형식이 안 맞으면(숫자 키에 글자) `ArgumentException`. 데이터 값은 넘긴 객체를 넣지 않고 **내용을 복사해 지금 객체에 덮는다** — 쥐고 있던 참조는 유효하고, `Set` 뒤 넘긴 객체를 고쳐도 데이터는 그대로. 넘긴 값에 지금 데이터의 리스트 요소가 들어 있으면 그 인스턴스를 요소 번호로 이어 다시 쓴다 |
| `data.Modify(key, v => …)` | 람다 안에서 무엇을 하든(여러 필드·추가·삭제·정렬) 끝날 때 그 키를 Sync. 람다에서 예외면 그 키를 바꾸기 전으로 되돌리고 다시 던진다. `T`는 클래스. 단순 값 키면 "단순 값입니다. Set으로 바꾸세요" 예외 |
| 꺼낸 객체를 그냥 고침 | 비교 코드로 다루는 데이터는 된다 — 다음 Sync에 기록. 행동 안 = 그 행동의 변경(Undo됨), 밖 = 행동 밖 변경(Undo 안 됨) |
| `Game.Get<T>(id)` · `Game.Set(id, 값)` | 단순 값을 ID로(`session.Data`와 같다). `Set`은 행동 안에서 |
| `data.Define(key, zone, 기본값, label)` · `Define(PlayerDataKey<T>, zone, 값)` · `DefineOfType(key, zone, Type, null)` | 코드로 등록 — 규칙 테스트·서버·시제품·코드만 아는 내부 값(프로젝트가 쓰는 키는 DB 항목으로). 기본값의 형식이 키의 형식이 되고 실제 객체를 돌려준다. 정의할 때 기본값의 사본을 떠 두고 `NewRun()`이 세션 구역을 그 사본으로 되돌린다. `label`은 모니터 이름(생략하면 ID). 같은 키를 다시 정의하면 기본값만 바뀌고, 다른 구역·형식이면 예외. 저장 파일을 먼저 불러온 뒤에 정의해도 된다(보관했다가 정의하는 순간 적용, 날짜 글자 → `DateTime`). 담을 수 없는 필드면 어느 필드인지 적은 예외. Unity에서 시작과 함께 코드로 등록하면 `Client/Bootstrap.cs`의 `RegisterRules`(`GBibleRuntime.SessionCreated`, 모든 세션) 안에서 |

그 밖의 저장소 멤버:

| 멤버 | 하는 일 |
|---|---|
| `IsDefined` · `IsData` · `TypeOf` · `ZoneOf` · `LabelOf` · `Keys` | 정의됐나 · 데이터 값 키인가 · 형식 · 구역 · 표시 이름 · 모든 키 |
| `KeysOfAllPlayers(key)` · `PlayerDataStore.KeyFor(key, 번호)` · `IsPerPlayer(key)` | 플레이어마다 데이터의 모든 몫 · 그 플레이어 몫의 키 · 플레이어마다인가 |
| `Changed` (`Action<string>`) | 키의 값이 바뀌면(Undo 포함). 한 행동에도 여러 번 올 수 있다(중간 Sync·실패한 행동의 되돌림) — 화면 갱신은 이것을 직접 받지 않고 `GameView.Redraw(그리기, 키…)`(그 프레임 끝에 한 번, `Modules/View-Scenes.md`) |
| `DataChanged` | 데이터 값이 바뀌면 키와 바뀐 경로 목록(`DataChange`, 예: `items[#12].level 3 → 4`) |
| `Synced` (`Action<ChangeSet>`) | Sync의 ChangeSet. 행동 안의 변경은 행동이 끝날 때 차례대로 한꺼번에(멀티 전송용) |
| `Identity.IdOf(객체)` | 컬렉션 요소에 시스템이 붙인 내부 번호(기록의 `items[#12]`). 요소를 빼도 뒤 요소를 잘못 가리키지 않고 저장 파일에도 남는다. 구조체·숫자·글자 요소는 순번 |
| `Permanent()` | 이 안의 변경은 Undo 이력에 넣지 않는다(`Modules/Actions-Time.md` 3-3) |
| `Mark()` / `RollbackTo(point)` | 행동 안의 저장점 / 그 뒤 변경만 되돌림. `Mark()`는 Sync를 한 번 하므로 자주 부르지 않는다(`Modules/Actions-Time.md` 2-4) |
| `ResetKey(key)` / `ResetZone(zone)` | 처음 값(정의 때 사본)으로. 행동 안이면 그 행동의 변경. 새 판이 `ResetZone(Session)`을 쓴다. 처음 값 자체는 데이터 안으로 들어가지 않는다 |
| `DescribeChanges` (기본 `true`) | 사람이 읽는 기록을 만들지. 끄면 Sync가 가벼워지지만 기록·`DataChanged` 목록이 비고, 행동 밖 변경을 덮는 Undo 경고도 안 나온다 |
| `CheckUntrackedChanges()` | 예전 방식 데이터의 누락 검사를 손으로 돌린다(2-8) |

`[PlayerData]`는 선택 표시다(비교 코드 생성에서는 `[Serializable]`과 같은 뜻). DB 값 형식 목록과 Unity 직렬화는 `[Serializable]`을 보므로 늘 `[Serializable]`과 함께 쓴다.

### 2-4. 어떤 필드가 기록되는가

비교 코드는 **Unity가 직렬화하는 필드와 같은 규칙**으로 필드를 고른다. 기록 = Undo·Sync·저장·멀티.

- 된다: `public` 필드 · `[SerializeField]` private 필드 · `[SerializeReference]` 필드 · `[field: SerializeField]` 자동 속성(숨은 필드).
- 안 된다: 어트리뷰트 없는 private·protected 필드 · `[NonSerialized]` · `readonly` · `static` · `const` · 속성(property).
- 함수(델리게이트) 필드는 데이터가 아니다. `[NonSerialized]`가 없으면 `Define`이 오류.

- 부모 클래스에 `[Serializable]`이 없으면 비교 코드가 그 부모의 필드를 다루지 않는다(기록·Undo·멀티에서 빠짐 — 컴파일할 때 콘솔 경고). 그 위의 `[Serializable]` 조상의 필드는 다룬다. 행동·이벤트면 보낼 때 그 필드를 밝힌 오류가 난다.
- 추상 클래스·인터페이스 형식 칸에 실제로 든 객체가 `[Serializable]`이 아니면 참조만 비교한다(안쪽 변경을 못 따라감 — "비교 코드가 없어 안쪽 변경을 따라가지 못합니다" 경고가 형식마다 한 번, 플레이할 때마다 다시).
- 필드 이름을 바꾸면 `[FormerlySerializedAs("예전이름")]`을 단다(안 달면 불러온 값이 기본값. `Modules/Save-Settings.md`).

### 2-5. 담을 수 있는 형식

**표 A — 비교 코드로 다룬다(빠른 길)**

| 종류 | 예 |
|---|---|
| 숫자 | `int` `long` `float` `double` `byte` `sbyte` `short` `ushort` `uint` `ulong` `decimal` |
| 그 밖의 단순 값 | `bool` `char` `string` enum `DateTime` `TimeSpan` `DateTimeOffset` `Guid` |
| 비어 있을 수 있는 값 | `int?` `float?` `MyEnum?` 같은 `Nullable<T>`(필드·리스트 요소) |
| 구조체 | `[Serializable]` 구조체(필드 규칙은 클래스와 같다). 안쪽에 객체·컬렉션 필드가 없고 안쪽 구조체 필드도 이 표의 것인 것만 — 아니면 표 B. 예: `GBible.Cell` |
| Unity 구조체 | `Vector2` `Vector3` `Vector4` `Vector2Int` `Vector3Int` `Quaternion` `Color` `Color32` `Rect` `RectInt` `Bounds` |
| 클래스 | `[Serializable]` 클래스. 다른 클래스를 품어도 된다(256단계까지 — 더 깊으면 복제·저장이 멈추거나 경고). `null`도 된다. 같은 객체를 두 곳에서 가리키거나 서로 가리켜도 된다(2-6) |
| 리스트·배열 | `List<T>`, 1차원 배열 `T[]`(요소는 위의 값·구조체·클래스) |
| 딕셔너리 | `Dictionary<K, V>`. 키 `K` = `string`·정수 형식·`char`·`bool`·enum. 값 `V` = 위의 값·구조체·클래스 |
| 다형성 | 추상 클래스·인터페이스·부모 형식의 필드·리스트 요소에 자식 객체. 실제 객체가 `[Serializable]`이면 안쪽까지 기록되고, 저장 파일에 실제 형식 이름이 남아 같은 자식 클래스로 돌아온다(컬렉션 자체는 인터페이스 형식으로 선언하지 않는다 — 표 C) |
| 에셋 참조 | `Sprite`·`GameData` 같은 `UnityEngine.Object`. 참조가 바뀌었는지만 비교. 저장 파일에는 `GameData`(DB 항목)만 ID로 담기고 나머지는 "저장할 수 없는 참조입니다" 경고(넣지 않는다) |

**뿌리 값**(키의 값 자체)은 `[Serializable]` 클래스여야 빠른 길이다. 값 형식이 `List<Unit>`·배열·딕셔너리 그 자체면 예전 방식 — 클래스로 감싼다(`class Board { public List<Unit> units; }`).

**표 B — 예전 방식(동작하지만 느림 — 실행 중 리플렉션)**. 하나라도 들어 있으면 **그 키 전체**가 예전 방식이다. [필수] 걸린 데이터는 `[Serializable]`을 붙이고 형식을 표 A의 것으로 바꿔 빠른 길로 옮긴다.

- `[Serializable]`이 없는 클래스
- `HashSet<T>` `SortedSet<T>` `Queue<T>` `Stack<T>` `LinkedList<T>` 같은 그 밖의 컬렉션
- 중첩 컬렉션(`List<List<int>>`, 값이 리스트인 딕셔너리 등) — 컴파일 때 "중첩 컬렉션·이 형식은 비교 코드로 다루지 않습니다" 경고
- 컬렉션 클래스를 상속한 클래스(`class Deck : List<Card>`) — 컴파일 경고, 행동·이벤트에 담으면 보낼 때 오류. 상속 대신 `List<Card> cards` 필드를 둔다
- `float`·`double`·`Guid`·`DateTime`·`DateTimeOffset`·`TimeSpan` 키 딕셔너리(저장·불러오기는 된다)
- 안쪽에 객체·컬렉션 필드(클래스·List·배열·Dictionary)가 있는 `[Serializable]` 구조체 — 값으로 복사되어 안쪽 변경을 못 따라간다. 컴파일 경고 "구조체 안의 객체·컬렉션 필드(…)는 안쪽 변경을 따라가지 못합니다…". 클래스로 바꾼다
- 쓰고 읽는 방법이 없는 구조체(`KeyValuePair<K, V>` · `(int, int)` 같은 튜플 · `[Serializable]` 없는 구조체)를 담은 칸. `[Serializable]` 구조체의 필드·요소로 들어 있어도 같다
- 뿌리 값이 컬렉션 그 자체

예전 방식 데이터를 정의하면 기록(모니터 타임라인·콘솔)에 "'이름'은(는) 예전 방식(리플렉션)으로 비교합니다: 이유" 경고가 한 번 남는다.

**표 C — 담을 수 없다**(`Define`, DB 플레이어 데이터면 게임 시작 등록이 오류)

- 함수(델리게이트)·포인터 필드
- `object` 형식 필드
- 다차원 배열(`int[,]`)
- 인터페이스·추상 컬렉션 형식의 칸(`IList<T>`·`IDictionary<K, V>`·`IReadOnlyList<T>` …): "인터페이스·추상 컬렉션 형식은 담을 수 없습니다 — List<T>·Dictionary<K, V>로 선언하세요"
- 키가 숫자·글자·참거짓·enum·`Guid`·날짜·시간이 아닌 딕셔너리(클래스 키 등)

### 2-6. Sync가 일어나는 때와 그 뜻

| 때 | 무엇을 Sync하나 | 기록의 성격 |
|---|---|---|
| 행동 시작 | 모든 데이터 | 그 전까지의 변경을 **행동 밖 변경**으로 먼저 떼어 둔다 |
| 행동 처리 끝 / 행동 끝 | 모든 데이터 | 행동의 변경(Undo 한 단위) |
| 행동 중단(예외) | 모든 데이터 | 진행분을 기록한 뒤 전부 되돌린다 |
| `Modify` 끝(데이터 값 `Set` 포함) | 그 키 | 행동 안이면 행동의 변경, 밖이면 행동 밖 변경. 밖이면 `Modify` 직전에도 그 키를 Sync해 그 전의 직접 수정과 섞지 않는다 |
| `Game.Find<T>` · `Game.All<T>` | 찾는 키들 | 행동 안이면 행동의 변경, 밖이면 행동 밖 변경 |
| `Permanent()` 들어갈 때·나올 때 | 모든 데이터 | 들어가기 전 = 행동의 변경, 안 = Undo 이력 밖 |
| `Undo` · 스냅샷 되감기(`Restore`) | 앞: 모든 데이터 / 뒤: 되돌린 키 | 앞 = 행동 밖 변경, 뒤 = 되돌린 내용(기록·전파되지만 이력에 안 남음) |
| 매 프레임 끝 | 모든 데이터 | 행동 밖 변경. 일시정지 중에도 한다. 행동 실행 중이면 건너뛴다 |

매 프레임 끝 Sync는 `GBibleRuntime`이 만든 호스트(`LateUpdate`)가 한다. `GBibleRuntime` 없이 세션을 직접 만들면(테스트·서버) `session.EndFrame(deltaTime)`을 직접 부른다. `session.Data.Sync()`를 게임 코드가 부를 일은 거의 없다.

코드에 주는 뜻:

- 행동 밖에서 고친 값은 다음 Sync에 **한 번** 기록된다. 그 사이 여러 번 바꿔도 마지막 모습만 남는다(30 → 25 → 20이면 기록은 `30 → 20`). Undo되지 않는다.
- 행동 하나는 한 묶음이다. 행동 안에서 `Game.All`이 중간에 Sync해도 Undo 단위는 하나, `Synced`는 행동이 끝날 때 모은 순서대로. 행동 중간 모습은 네트워크로 나가지 않는다.
- 조건 검사는 Sync 뒤에 한다. 도전과제·트리거 조건은 Sync가 찾은 바뀐 키를 보는 것만 다시 평가한다(폴링 없음). 행동 밖 변경도 그 프레임 끝에 반영된다.
- 저장소에 넣지 않은 객체는 기록되지 않는다. `new Unit()`의 필드를 고쳐도 데이터 안에 넣기 전엔 기록이 없고, 리스트에서 빠진 객체를 고치면 무시된다. 새 객체가 이미 있던 객체를 가리키는 것은 된다(`u.hp -= 5; log.Add(new Hit { target = u });` → `hp` 변경과 새 `Hit` 모두 기록).
- **같은 객체를 한 키 안의 두 곳에 넣어도 된다.** `slots[0] = items[3]`처럼 여러 곳에서 가리키거나 서로 가리켜도(`parent`·`child`) 복제·비교·Undo(제자리 복원)·저장·불러오기·받는 쪽(`MirrorReceiver`)이 같은 인스턴스를 지킨다. 그 객체의 변경은 한 번만(먼저 만난 자리의 경로로) 기록된다. 저장 파일에는 `"$n"`·`"$ref"`.
- **이 약속은 키 하나 안에서만이다.** 두 키가 **동시에** 같은 객체를 가리키면 Undo가 두 번 적용되고, 키마다 따로 저장되어 불러오면 둘로 갈라진다. 다른 키의 객체는 id로 가리키고 `Game.Find`로 찾는다. 한 키에서 빼고 다른 키에 넣는 옮기기는 된다(2-7).
- **컬렉션(List·배열·Dictionary) 인스턴스는 한 곳에서만 가리킨다.** 두 곳이면 변경이 두 번 기록되어 Undo·멀티에서 데이터가 깨진다(콘솔 경고 "X.f: 다른 곳과 같은 컬렉션 인스턴스를 가리킵니다. …"). 나눠 줄 때는 `new List<T>(원본)`.
- 크고 자주 바뀌는 부분(틱마다 바뀌는 적 목록)은 별도 키로 나눈다 — 한 키 안의 무엇이 바뀌어도 그 키를 보는 화면 전체가 다시 그려진다.

### 2-7. 키 사이 옮기기

객체를 다른 키로 보낼 때(판 `run`의 가방 → 프로필 `profile`의 창고, 그 반대)는 **같은 객체를 한 행동 안에서** 한쪽 목록에서 빼고 다른 쪽에 넣는다(`run.bag.Remove(item); profile.stash.Add(item);`). id는 그대로.

- 어느 순간에도 한 키만 그 객체를 가리키므로 2-6에 걸리지 않는다. Undo하면 제자리로 돌아오고 옮긴 뒤 고친 값도 Undo된다. 저장은 새 키 쪽에만 남는다. 빼기를 잊으면 두 키가 같은 객체를 가리킨다.
- **사본은 옮기기가 아니다.** 깊은 사본(`session.CopyInstance` · `InstanceData.Copy`)은 같은 원본으로 여러 개를 만들 때나 판 객체를 하나 더 만드는 기믹(복제)에만 쓰고 새 id를 준다. 옮길 때 사본 + 원본 지우기를 쓰지 않는다(id가 바뀌어 그 객체를 id로 가리키던 것이 끊긴다).

### 2-8. 예전 방식 데이터의 규칙

비교 코드가 없는 데이터는 "꺼낸 객체를 그냥 고친다"가 늘 통하지 않는다.

- `Modify`·`Set`으로 바꾸면 기록된다.
- 행동 안에서는 그 행동 중에 `Get`·`Game.Find`·`Game.All`로 꺼낸 키의 변경이 기록된다. 행동 안의 저장점(`Mark`)·`Permanent` 경계에서 Sync해도 그 행동의 변경으로 남는다.
- 리스트·배열은 요소 번호로 짝지어 더하기·빼기·순서 바꾸기를 기록한다. 빈 칸이 섞인 같은 길이 배열에서 요소를 다른 칸으로 옮긴 것(`[A, null]` → `[null, A]`)도 기록되어 Undo된다.
- 그 밖의 직접 수정(행동 밖에서 들고 있던 객체를 고침 등)은 개발 빌드에서 다음 Sync 때 "'이름'이(가) Modify를 거치지 않고 바뀌었습니다" 경고와 함께 받아들이고, Undo와 원인 기록에서 빠진다. 이 검사(`SessionOptions.DetectUntrackedChanges`)는 값 전체를 비교하므로 `GBibleRuntime`은 개발 빌드에서만 켠다.
- 수정마다 값 전체를 복제·비교하므로 요소가 많으면 느리다. 요소가 2만 개를 넘으면 "값이 큽니다" 경고 한 번.
- `Permanent` 블록 밖에서도 바꾼 키는 Undo 때 키 전체가 행동 전 모습으로 돌아간다.

## 3. Game API

`Game`(`GameApi`)은 세션 하나에 붙은 창구다(세션마다 하나, `session.Game`). 결과는 **MomoiProject › 모니터**의 데이터·행동·타임라인 탭에서 본다.

### 3-1. 얻는 곳

| 위치 | 쓰는 법 |
|---|---|
| 행동(`GameAction`)·조건(`SimpleCondition`)·효과·대상 Block 안 | 물려받은 `Game` 속성. 그 코드가 실행되는 동안만 있다 |
| `[BindTo]` 함수 | 컨텍스트의 `c.Game`(`TriggerContext`) |
| 화면 코드(`GameScreen`) | 물려받은 `Game`(= `GBibleRuntime.Game`) |
| 씬 코드(MonoBehaviour) | `GBibleRuntime.Game`(보통 `GameApi Game => GBibleRuntime.Game;`). 세션은 게임이 켜질 때(씬을 불러오기 전) 만들어지고 그 전에는 `null` |
| 테스트·서버·시뮬레이션 | `session.Game` |

`Game.Session`으로 세션 전체(`Undo()`·`Clock`·`Data`·`Events`)에 닿는다.

### 3-2. 찾기: `All` · `Find`

```csharp
List<Unit> everyone = Game.All<Unit>();          // 모든 플레이어 데이터에서
List<Unit> mine = Game.All<Unit>("p1.board");    // 키 하나에서
Unit hero = Game.Find<Unit>("hero");             // id로 하나. 없으면 null
object target = Game.Find(typeof(Unit), "orc1"); // 형식을 실행 중에 정할 때(행동 참조 필드를 다시 찾는 길이 이것)
object any = Game.Find("hero");                  // 형식 없이 — 모든 데이터의 사본 나무를 훑어 느리다. 형식을 알면 Find<T>
```

- `All<T>`: 클래스 필드·리스트·배열·딕셔너리 값 안쪽까지 `T`를 **모두** 모아 **새 리스트**로 준다. `T`는 클래스(인터페이스·추상 가능)이고 자식 객체도 모인다. 리스트에 더하거나 빼도 데이터는 그대로이고, 안의 객체는 실제 객체라 필드를 고치면 데이터가 바뀐다. 순서는 늘 같다: 키 이름순 → 그 안에 든 순서(필드 순서 → 리스트 순서). 단순 값 키는 보지 않고, 형식상 `T`가 들 수 없는 키는 건너뛴다(판단은 기억해 둔다).
- `Find<T>`: `T` 중 `id` 필드(또는 `Id` 속성, `string`)가 같은 첫 객체. 빈 id → `null`. `T`에 `string id`가 없으면 "id 필드가 없어 Find로 찾을 수 없습니다. 'public string id;'를 더하세요." 예외. 같은 id가 여럿이면 `All`과 같은 순서에서 처음 만난 것.
- 찾는 법: 키마다 그 키를 Sync한 뒤(그래서 방금 고친 id도 찾힌다) Mirror 나무를 깊이 우선(필드 → 요소 순서)으로 따라간다. 비용은 데이터 크기에 비례한다(예전 방식 데이터만 리플렉션).
- 비용 줄이기: 한 행동에서 같은 객체는 한 번 찾아 변수로 들고, 대상은 행동 필드에 객체로 넣는다(실행 직전 한 번만 찾는다). **칸·후보마다 `All`·`Find`를 부르지 않는다** — 한 번 모아 사전(칸 → 유닛, 칸 → 지형, id → 객체)을 만들고 칸마다는 사전에서 찾는다. 프레임마다 많아야 한 번.

### 3-3. 실행·사용

| 멤버 | 하는 일 |
|---|---|
| `Game.Do(행동)` | `session.Do`와 같다. `ActionRecord`. 행동 하나가 Undo 한 단위(`Modules/Actions-Time.md` 2절) |
| `Game.Use(능력, 사용자, params 대상)` | DB › 액티브 효과, 또는 사용 기능(`Usable`)이 붙은 인스턴스를 ID로 쓴다. 사용자·대상은 객체 또는 id(객체면 `id`를 읽는다). 내부적으로 행동 하나(`UseAbility`)라 Undo 한 번에 통째로 돌아가고, 행동 안에서 부르면 그 행동의 일부로 그 자리에서 돈다. 조건이 안 맞으면 `GameFailure`(행동 안이면 그 행동 전체 취소). 결과 직전에 행동 직전 이벤트 '사용'(`UseIntent { ability, userId, times = 1, cancelled }` — `times`만큼 결과, 0이면 안 냄, 막으면 실패 없이 끝)과 '효과 배율'(`PowerIntent { ownerId, userId, multiplier = 1 }`)을 거친다(`Modules/Stats-Abilities.md`) |
| `Game.TryUse(…)` | 쓸 수 있으면 쓰고 `true`, 조건이 안 맞거나 '사용'이 막았거나 `times` 0이면 아무것도 안 하고 `false`(`out reason` 겹은 그 까닭 글도). 던지지 않는다. 조건·확률 조건을 **한 번만** 검사한다. 조커·참·보드 유닛을 차례로 돌며 "되는 것만 발동"할 때 |
| `Game.CanUse(능력, 사용자, …)` · `CanUse(…, out string why)` · `CanUse(능력, 사용자, object[] 대상, out why)` | 사용 조건(트리거)만 검사하고 아무것도 안 바꾼다. 미리 보기라 확률 조건은 굴리지 않고 참. 없는 ID면 `false`·"쓸 수 있는 액티브 효과·아이템이 아닙니다", 조건이 거짓이면 그 항목의 쓸 수 없을 때 글(`failText`·`Usable.failText`) 또는 `FailureKeys.CannotUse`의 글("{ability}: 사용 조건을 만족하지 않습니다({condition}).") — 지금 언어. 버튼 흐리게·툴팁 |

- 차례로 돌며 `Game.Use`·`Game.Pay`를 부르면 하나가 실패할 때 바깥 행동 전체가 취소된다 — 되는 것만 발동·모자라면 건너뛰기는 `Game.TryUse`·`Game.TryPay`. `CanUse`로 묻고 `Use`하면 검사가 두 번이고 확률 조건이면 답이 다를 수 있다.

### 3-4. 새 id: `NewId` · `NewIds`

```csharp
string id = Game.NewId("unit");                 // "unit1", "unit2", …
List<string> wave = Game.NewIds("slime", 30);   // "slime1" … "slime30"(번호를 한 번만 읽고 쓴다)
string child = Game.NewId("u1");                // "u1_1", "u1_2", …(숫자로 끝나는 접두어는 '_')
```

- 번호는 메타 구역의 `$id.접두어` 키에 있다. 행동 안에서 만들면 Undo로 번호도 돌아가(다시 소환하면 같은 `wolf1`) 저장·멀티에서도 같다. 메타 구역이라 새 판에도 이어서 는다.
- 접두어가 숫자로 끝나면 `_`를 넣는다(`"u1"` → `u1_1`, 번호 키 `$id.u1_` — `"u1"`과 `"u1_"`은 같은 번호를 이어 쓴다).
- 한 번에 많이 만들 때는 `NewIds`. `count`가 0 이하면 빈 목록.

### 3-5. 이벤트

`Game.Events`(= `session.Events`, `EventBus`). 쏘기 `Publish(new EnemyKilled { … })`(행동 안). 받는 길은 둘: 화면 연출·UI는 `SubscribeAfterAction`(행동이 성공한 뒤, 데이터를 바꾸지 않는다 — 받은 `IDisposable`을 `Dispose`해 끊는다), 규칙은 `Subscribe`(행동 안에서 바로 — 거기서 바꾼 값은 그 행동의 변경, 던지면 행동 전체 취소). 반응하는 기능(유물·도전과제·로그)은 보통 코드로 받지 않고 DB 트리거로 만든다(`Modules/Triggers-Outcomes.md`).

### 3-6. id 도우미 · 규칙 함수

- `GameApi.IdOf(객체)`: `id` 필드(또는 `Id` 속성) 값. 없으면 예외. 형식을 알면 `hero.id`를 바로 쓴다.
- `GameApi.HasId(type)`: 그 형식에 `string id`가 있나(찾거나 가리킬 수 있나). 행동의 필드가 참조 필드인지도 이것으로 정해진다.
- 프로젝트의 계산·조회는 규칙 함수(`public static partial class Rules`, `Assets/MomoiProject/Code/Rules/Rules/<주제>Rules.cs`, 첫 인자 `GameApi game`)에 모아 행동·Block·`[BindTo]`가 같은 함수를 부른다(`Modules/Core.md`). `GameApi`는 `sealed`이지만 확장 메서드(`this GameApi game`)로 써도 같다.
- 거리·이웃·이동 범위·길·시야는 라이브러리의 `Grid`·`Cell`(`Modules/Grid-Placement.md`). 이름이 `Grid`인 클래스를 직접 만들지 않는다(`using GBible;`의 `Grid`와 겹친다).

### 3-7. 다른 문서가 다루는 `Game` 멤버

| 멤버 | 문서 |
|---|---|
| `Random` · `Chance` · `Now` · `Day` · `Week` · `Preview` · `CanDo` · `IsPreviewing` | `Modules/Actions-Time.md` |
| `Attribute` · `AddModifier` · `RemoveModifiers` · `Modifiers` · `Intercept` · `Pay(key, path, 양, what, forId, user)` · `CanPay`(행동 직전 이벤트 전 값 — 화면 미리 확인에만) · `TryPay` · `Use` 계열 | `Modules/Stats-Abilities.md` |
| `ApplyStatus`(막히면 `null`) · `RemoveStatus` · `StatusStacks` · `HasStatus` · `Statuses` · `StatusCount` · `RemoveStatuses` · `ShortenStatus` · `Owned` · `BorrowPassive` · `ScheduleAfter` · `ScheduleOn<T>` · `CancelSchedule(s)` · `Ask`(행동 안) · `Answer`(행동 밖) · `Choice(s)` · `IsWaiting` · `CancelChoice` · `RerollChoice` · `Entry<T>(id)` · `Entries<T>()`(DB 항목 원본, 읽기만 — 없거나 형식이 다르면 `null`, `GameIds` 상수가 생기기 전에는 ID 글자로) | `Modules/Statuses-Choices.md` |
| `Balance` · `BalanceSum` · `BalanceCount` · `Roll` · `Fail` | `Modules/Progress-Balance.md` |
| `World` · `WorldFlag` · `SetWorld` · `ClearWorld` | `Modules/View-Scenes.md` |
| `MarkRewind` · `Rewind` · `RewindKey` · `RewindEntity` · `RewindMarks` | `Modules/Multiplayer.md` |

## 4. 인스턴스

코드로 정의한 클래스(아이템·몬스터·카드)의 **원본 하나**(철검·고블린·화염구 카드)를 DB › 인스턴스(`InstanceData`, 사이드바 **DB** 그룹)에 값으로 채워 둔 것. 클래스·로직·원본은 AI가 만들고 개발자는 DB에서 값을 바꾼다. 에셋은 껍데기이고 실제 값은 `value` 필드의 클래스 객체다.

### 4-1. 원본과 판 객체

- 원본 클래스: 규칙 어셈블리(`Assets/MomoiProject/Code/Rules`)의 `[Serializable]` 클래스. 한 개념 = 한 클래스. 종류마다 상속으로 나누지 않고 기능 필드로 붙였다 뗐다 한다(4-4).
- **판 객체 = 고유 `id` + 원본 ID 필드(`[DataRef(typeof(원본 클래스))]`) + 판에서 바뀌는 값(레벨·강화·쌓이는 수).** 이름·설명·그림·등급·가격 같은 고정 값은 원본에서 읽는다(`(원본 클래스)Game.Session.Instances(id)`) — 판에 복사하면 개발자가 고친 값이 진행 중인 판에 안 먹는다. 조각(카드·유물·조커)은 기본으로 이 모양이다. 같은 원본을 두 번 얻으면 판 객체가 둘이고 값이 따로 오른다.
- 원본을 통째로 깊은 사본으로 판에 넣는 것(`CopyInstance`)은 **원본이 곧 판 객체의 시작 모양일 때만** — 예: 적 유닛(체력·공격력이 판에서 바뀌고 스탯이 그 객체의 필드여야 함). [필수] 이때 원본 클래스에 에셋 참조를 두지 않는다. 사본은 원본의 `id` 값까지 복사하므로 사본마다 `Game.NewId`로 새 id를 준다. 원본 ID가 필요하면 `[DataRef(typeof(Foe))] public string monster` 같은 칸에 채운다.
- 원본을 고치면 이후 모든 사본이 바뀌고, 에디터 플레이 중에는 DB 에셋 값까지 바뀔 수 있다.
- 턴 수·중첩·만료가 있는 버프는 인스턴스 사본으로 리스트를 만들지 않고 DB › 상태 효과로 만든다(`Game.ApplyStatus(hero, GameIds.Status.Rage)`, `Modules/Statuses-Choices.md`).

### 4-2. 만들기 — DB 반영 스크립트

항목 추가·삭제·ID 바꾸기와 기능 필드 붙이기(**+ 기능**)는 개발자에게 잠겨 있다 — AI가 반영 스크립트로 한다.

```csharp
// Assets/MomoiProject/Code/Editor/Seeds/ContentSeeds.cs
static void Instance(string id, object value)
{
    if (EditorDatabase.Instance.FindById(id) != null) return;
    var data = (InstanceData)EditorDatabase.Staging.Add(typeof(InstanceData), id);
    data.instanceType = value.GetType().FullName;      // 형식(클래스 전체 이름)
    data.value = value;                                 // 원본 값. 기능 필드도 여기서 채운다(usable = new Usable { … })
}

[DbSeed("1")]
static void Items() => Instance("ironSword", new GearItem { price = 120, weapon = new WeaponPart { attack = 8 } });
```

- 새 항목은 저절로 적용되고 `GameIds.Instance.IronSword`(ID `ironSword`)가 생긴다(Unity가 다시 컴파일한 뒤).
- 형식 목록에 나오는 클래스: 내 코드 범위(`ProjectSettings/MomoiProject/ProjectCode.json`) 안의 공개 `[Serializable]` 클래스 중 추상이 아니고 담을 수 없는 필드가 없는 것. 필드 규칙(무엇이 저장·기록되나)은 2-4와 같다.
- 개발자는 항목 상세의 **값** 칸(탐색기)에서 필드를 바꾼다. **형식**을 다른 클래스로 바꾸면 그 클래스의 새 객체가 된다(같은 형식을 다시 고르면 값을 둔다).
- DB 검증 오류: "형식이 선택되지 않았습니다." · 형식을 찾을 수 없음 · "값이 비어 있습니다. 형식을 다시 고르면 새로 만들어집니다." · 값의 형식이 고른 형식과 다름.

### 4-3. 칸 숨기기: `[Hide]` · `[ShowIf]`

| 어트리뷰트 | 보이는 때 |
|---|---|
| `[Hide]` | 늘 숨김(인스턴스 편집 화면 = DB 상세의 값 탐색기). 값은 그대로 저장·복사되고 기본값(필드 초기화)이 사본에 들어간다 |
| `[ShowIf(nameof(f))]` | 조건 필드 `f`가 bool이면 참일 때, string이면 비어 있지 않을 때, 그 밖(객체·기능 필드)이면 `null`이 아닐 때 |
| `[ShowIf(nameof(f), 값, …)]` | `f`의 값과 적은 값을 **글자로 바꿔 비교**해 하나라도 같으면(enum은 이름 `"Weapon"`, 숫자 `"3"`, 참거짓 `"True"`/`"False"`) |

- 조건 필드는 같은 객체 안(부모 포함)에서 이름으로 찾고, 못 찾으면 늘 보인다 → `nameof`로 쓴다.
- `[ShowIf]`는 DB의 모든 칸(목록 줄 · 상세 맨 위 칸 · 묶음 필드 · 블록 안쪽 칸 · 조건식 블럭 · 값 탐색기)에 적용된다. 조건 필드가 숨으면 딸린 필드도 숨는다. 모니터는 모든 필드를 보인다.
- 코드가 원본(AI가 붙인다). 사이드바 **요소 › 클래스**(또는 인스턴스 탭 머리의 **필드 연결**)의 클래스 상세는 보이기만 한다.

### 4-4. 기능 필드 · `Usable`

```csharp
[Serializable]
public class Item
{
    public string id;
    [SerializeReference] public Equip equip;            // null = 장착 기능 없음
    [SerializeReference] public Consumable consumable;  // null = 소모 기능 없음
    [SerializeReference] public Usable usable;          // 코어 기능: 붙어 있으면 Game.Use(인스턴스 ID, 사용자, 대상들)
}
// if (item.equip is { } e) WearInSlot(e.slot, e.attack);
// if (item.consumable is { } c) hero.hp += c.heal;
```

| 규칙 | 내용 |
|---|---|
| 형식 | 클래스 하나(리스트·배열·구조체·글자 아님). 조건·보상·효과·대상 같은 Block 형식이 아님 |
| 표시 | `[SerializeReference]`가 있어야 기능 필드로 인정된다 |
| `null` | 기능이 없다. 붙이는 것은 구조라 AI가 반영 스크립트에서 값을 넣는다. **+ 기능** 버튼은 구조 편집(`MomoiProject › 개발 › 구조 편집 열기`)에서만 보인다 |
| 넣을 수 있는 형식 | 선언한 형식(만들 수 있으면)과 그 자식 중 추상이 아니고 인자 없는 생성자가 있는 것. 자식으로 변형을 둔다(`Equip` → `TwoHandedEquip`) |

`Usable`: AI가 `usable = new Usable { … }`로 붙이고 트리거(사용 + 조건)·결과 Block을 채운다. 게임이 켜질 때 사용 기능이 붙은 인스턴스를 **인스턴스 ID**로 액티브 효과처럼 등록하므로 `Game.Use("potion", hero)`로 쓴다. 개수 줄이기 같은 뒤처리는 게임 코드가 한다(`Modules/Stats-Abilities.md`).

### 4-5. 원본 읽기 · 사본

| 멤버 | 하는 일 |
|---|---|
| `Game.Session.Instances(id)` | 원본 객체(`Func<string, object>`, 없으면 `null`). `GBibleRuntime`이 게임 시작 때 채운다. 원본 읽기는 규칙 함수 하나에 모아 행동·Block이 같은 길로 읽게 한다 |
| `Game.InstancesOf<T>()` | 그 클래스(하위 포함) 원본 모두의 `(id, value)` 짝, DB 목록 차례, 읽기만. 상점 진열·보상 후보 풀(→ `Game.Roll(풀, …)`). 인스턴스 원본을 훑는 길은 이것 하나 — `Game.Entries<InstanceData>()`를 걸러 쓰지 않는다 |
| `session.InstanceIds` | ID 목록만(`Func<IEnumerable<string>>`) |
| `session.CopyInstance(id)` | 원본의 **깊은 사본**(`object` — 형변환, 없는 ID면 `null`). 안의 리스트·클래스·기능 필드까지 새 객체(원본·다른 사본과 공유 없음). 에셋 참조(스프라이트·DB 항목)는 같은 참조를 잇는다. 비교 코드가 있으면 생성 코드로, 없으면 리플렉션으로 복사 |
| `session.DefineInstance(id, 원본)` | 규칙 테스트(세션 직접 생성)에서 원본을 넣는다. `Instances`·`InstanceIds`를 함께 채우고, `Usable`이 붙었으면 `Game.Use`용으로 등록(런타임과 같다). 정의한 차례 = `InstancesOf` 차례. `session.Instances = …`를 직접 넣으면 `InstancesOf`가 비고 사용 기능도 없다 |
| `InstanceData.CreateInstance<T>()` · `CreateInstance()` · `InstanceData.Copy(객체)` | 에셋을 직접 들었을 때의 깊은 사본 · 아무 객체의 깊은 사본(같은 규칙). `GBible.Data`. 멤버 `instanceType`(형식 전체 이름) · `value`(원본) · `InstanceType`(`Type`). 보통은 ID로 `session.CopyInstance` |

### 4-6. 보상으로 사본 넣기: `GrantKind.Instance`

DB 결과 칸 **플레이어 데이터에 주기**(`PlayerDataReward`)는 필드 형식으로 주는 법이 정해진다(`PlayerDataGrants.KindOf`).

| 대상 필드 | 주는 법 |
|---|---|
| 클래스 필드(또는 값 전체) | `Instance`: 고른 인스턴스의 사본으로 바꾼다 |
| 클래스 리스트·배열 | `List`: 요소마다 인스턴스의 사본을 넣는다 |
| 값이 클래스인 딕셔너리 | `Dictionary`: 키 + 인스턴스 사본(있던 키는 덮는다) |
| 원본 ID 글자 목록(`List<string>`) | 글자(인스턴스 ID)가 그대로 들어간다 |

사본을 통째로 넣으므로 4-1의 사본 경우에만 쓴다. 판 객체가 원본 ID + 바뀌는 값이면 그 객체를 만드는 프로젝트 결과 Block이나 행동으로 넣는다. 없는 인스턴스 ID는 넣지 않고 경고만. 코드로는 `new PlayerDataReward { key = "player.inventory", path = "items", items = { "ironSword", "potion" } }.Grant(session);`.

### 4-7. 원본을 가리키는 칸: `[DataRef]`

| 어트리뷰트 | 목록에 뜨는 것 | 다른 것을 고르면 |
|---|---|---|
| `[DataRef(typeof(Card))]`(인스턴스 값의 클래스) | 값이 `Card`(또는 하위)인 인스턴스만 | 검증 오류 "'goblin'은(는) Card 인스턴스가 아닙니다" |
| `[DataRef(typeof(InstanceData))]` | 모든 인스턴스 | — |
| `[DataRef(typeof(DB 종류))]` | 그 DB 종류의 항목(예: `WeightTableData`) | 없는 ID는 검증 오류 |

- 에디터가 목록을 띄우고, 검증이 없는 ID를 찾고, ID를 바꾸면 이 칸도 따라 바뀌고, 출시 뒤 저장 안의 ID도 이어받는다.
- 행동에서 원본을 가리킬 때도 `[DataRef]` 글자다. 원본 객체를 참조 필드에 넣으면 플레이어 데이터에 없으므로 "대상이 이미 없습니다"(`momoi.fail.targetGone`)로 실패한다 — 플레이어용 실패라 알림으로만 떠 코드 실수로 안 보인다.

### 4-8. 예: 장비 원본 + 판 객체 + 드롭

```csharp
[Serializable]
public class GearItem                                   // 원본(DB › 인스턴스). 보일 이름은 텍스트 키 '<id>.name'
{
    public Sprite icon;                                 // 원본에만 둔다
    [Keyword(typeof(Rarity))] public string rarity = Rarity.Common;
    public int price;
    [SerializeReference] public WeaponPart weapon;      // 무기 기능
    [SerializeReference] public Usable usable;          // 사용 기능
}

[Serializable]
public class OwnedGear                                  // 판에 든 장비 하나
{
    public string id;                                   // 고유 id
    [DataRef(typeof(GearItem))] public string gear;     // 원본 ID
    public int enhanceLevel;                            // 판에서 오르는 값
}

[Serializable, BlockInfo("전리품 얻기")]
public class DropLoot : GameAction
{
    [DataRef(typeof(WeightTableData))] public string table;   // DB › 가중치 표
    protected override void Run()
    {
        var gear = Game.Roll(table);                    // 원본 ID 하나(꽝이면 null)
        if (gear == null) return;
        Game.All<Bag>()[0].items.Add(new OwnedGear { id = Game.NewId("gear"), gear = gear });   // Bag: List<OwnedGear> items
    }
}
// 고정 값: var def = (GearItem)Game.Session.Instances(owned.gear); def.weapon?.attack · def.icon
// 사본을 쓰는 적: var foe = (Foe)Game.Session.CopyInstance(monster); foe.id = Game.NewId(monster);
```

## 5. 키워드

등급·부위·속성·태그처럼 정해진 목록에서 고르는 글자 값. **코드가 원본**이고(AI가 그룹 만들기·더하기·이름 바꾸기·지우기·필드 연결을 모두 코드로 한다), DB › **요소 › 키워드** 탭은 읽기만 한다(그룹 폴더의 **cs 열기**와 '연결된 필드' 칩만).

```csharp
// Assets/MomoiProject/Code/Rules/Keywords/MonsterTag.cs
[KeywordGroup("몬스터 태그")]
public static class MonsterTag
{
    public const string Boss = "boss";
    public const string Elite = "elite";

    [KeywordGroup("속성")]
    public static class Element                     // 하위 그룹 — 코드에서 MonsterTag.Element.Fire
    {
        public const string Fire = "fire";
        public const string Ice = "ice";
    }
}

[Serializable]
public class Monster
{
    public string id;
    [Keyword(typeof(Rarity))] public string rarity = Rarity.Common;                  // 하나 고름
    [Keyword(typeof(MonsterTag))] public List<string> tags = new List<string>();     // 여러 개
    [Keyword(typeof(MonsterTag.Element))] public string[] weakTo = new string[0];    // 배열도 여러 개
}
// if (monster.tags.Contains(MonsterTag.Boss)) …   switch의 case에도 상수를 쓴다
```

- **그룹** = `[KeywordGroup("표시 이름")]`을 붙인 `static class`(표시 이름을 생략하면 클래스 이름). **키워드** = 그 클래스에 **직접 선언한** `public const string`(값 = 저장되는 ID, 상수 이름 = 코드 이름). 빈 글자 상수는 키워드가 아니다. 그룹 ID = 형식 전체 이름(안쪽 클래스는 `+` 대신 `.`).
- **자리**: 그룹 코드는 그 키워드를 쓰는 클래스와 같은 어셈블리 — `Assets/MomoiProject/Code/Rules/Keywords/그룹이름.cs`. asmdef가 없는 폴더(Assembly-CSharp)면 규칙 어셈블리가 참조하지 못해 컴파일 오류.
- **ID**: lowerCamelCase이고 **모든 그룹을 통틀어 하나**다. 겹쳐도 경고가 없고 `Keywords.Find`·키워드 탭은 그룹 ID 순으로 앞선 그룹의 것 하나만 준다 — 더하기 전에 키워드 탭에서 ID를 찾아본다.
- **하위 그룹**: 안쪽 static class에도 `[KeywordGroup]`. 정리용이다. 필드를 상위 그룹에 연결하면 상위에 **직접 선언한** 것(`boss`·`elite`)만 고를 수 있고 하위 키워드는 목록에 없으며 넣으면 검증 오류. 하위 키워드를 고르게 하려면 필드를 하위 그룹에 연결한다.
- **연결**: 필드 쪽 `[Keyword(typeof(그룹))]`가 정한다(키워드 코드에는 어느 필드와 엮이는지 적지 않는다). 글자 필드에만 — `string` = 하나, `List<string>`·`string[]` = 여러 개. 같은 그룹을 여러 필드가 함께 쓴다. 용도가 정해진 어트리뷰트(`[DataRef]`)가 붙은 필드에는 연결 칸이 없다. 이벤트 필드에도 연결해 트리거 조건에서 목록으로 고른다.
- **검증**: 그룹에 없는 값 → "…은(는) 키워드 그룹 …에 없는 키워드입니다. 목록에서 다시 고르거나, 필요한 키워드면 코드에 더하세요(AI에게)." 그룹을 지우면 그 `[Keyword(typeof(그룹))]`·상수 사용처를 함께 고친다(쓰는 곳 = 탭의 '연결된 필드').
- **보일 이름**: 텍스트 키 `<키워드 ID>.name`, 코드는 `Texts.NameOf(id)`(없으면 ID 그대로). 키워드는 DB 항목이 아니라서 DB 이름 키 채우기(`TextSheetTools.FillCodexNames`)가 넣어 주지 않는다 — AI가 원문 표에 키를 더한다. 화면 UXML은 텍스트 틀을 붙인 `binding-path="키:경로@텍스트 키"`(틀에 `{value}`)로 ID가 이름으로 바뀐다(`Modules/Text.md`). `KeywordInfo.Name`(코드 이름)은 도구·로그용이다.
- **키워드냐 enum이냐**: 여러 개 고르는 태그·이벤트 조건으로 거르는 값·목록이 늘거나 순서가 바뀔 값 = 키워드(어디서나 글자 ID가 저장되어 순서를 바꿔도 안 깨진다). 규칙 코드가 값마다 다르게 도는 닫힌 목록은 enum도 된다(끝에만 더한다 — 1절. 판·프로필 저장 파일은 enum을 이름으로 쓴다). enum 필드에는 키워드를 연결할 수 없다.

실행 중 조회 `Keywords`(목록은 처음 쓸 때 한 번 모은다 — 리플렉션은 그때만):

| 멤버 | 뜻 |
|---|---|
| `Keywords.Groups` · `All` | 모든 그룹(그룹 ID 순) · 모든 키워드 |
| `Keywords.Find(id)` | ID로 키워드 하나(`KeywordInfo`: `Id`·`Name`·`Group`, 없으면 `null`) |
| `Keywords.GroupOf(Type)` · `GroupById(id)` | 그룹 클래스·그룹 ID → `KeywordGroupInfo`(`Type`·`Id`·`Name`·`Label`·`DisplayName`·`Parent`·`Children`·`Keywords`) |
| `Keywords.GroupOf(FieldInfo)` | 필드에 연결된 그룹(없으면 `null`). 부를 때마다 어트리뷰트를 읽으므로 매 프레임 부르지 않는다 |
| `Keywords.Reset()` | 다시 모으기(에디터 도구용) |

## 6. 상황별

- **구매**: 가격은 원본에서 읽고(`var def = (ItemDef)Game.Session.Instances(item);`) `Game.Pay(GameIds.PlayerData.PlayerGold, null, def.price)`로 낸 뒤(모자라면 플레이어용 실패 → 행동 전체 취소) 판 객체를 더한다(4-8). 화면은 `OnClick("buy", () => new BuyItem { item = GameIds.Instance.IronSword })` — 실패 글은 `OnClick`이 알림으로 띄운다.
- **규칙 테스트**: `new GameSession(new SessionOptions { Seed = 7 })`에 `session.Data.Define("battle.board", DataZone.Session, new Board { … }, "전장")`으로 키를 정의하고 `session.Game.Do`·`session.Undo()`로 확인한다. 직접 만든 세션은 프레임 끝(`session.EndFrame(0.016)`)을 직접 부른다(`Modules/Testing-Assets.md`).
- **씬 코드**: 화면은 매 프레임 `Update`에서 `All`로 모으지 않고 `ViewList`·`GameView.Redraw`(값이 바뀐 프레임에만)를 쓴다(`Modules/View-Scenes.md`). 두 플레이어 보드처럼 같은 형식이 여러 키에 있으면 `Game.All<Unit>("p1.board")`로 한쪽만 본다.

## 7. 주의할 점

| 증상 | 원인과 해결 |
|---|---|
| 불러온 뒤 스프라이트가 비고, 저장할 때 "저장할 수 없는 참조입니다" | 에셋 참조를 판·프로필 데이터에 넣었다(스프라이트가 있는 원본을 사본으로 넣은 것 포함). 스냅샷 되감기는 메모리 안이라 참조가 남아 Undo로는 드러나지 않는다. 에셋은 원본에, 판에는 원본 ID |
| `Find<T>`가 늘 `null` | 아직 데이터 안에 넣지 않았거나 id 필드·속성이 `string`이 아니다 |
