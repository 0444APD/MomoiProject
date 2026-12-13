# 행동·Undo·난수·시간

플레이어 입력 하나를 **행동**으로 만들어 실행하고(`Game.Do`), 되돌리고(Undo·스냅샷), 결정론 난수·게임 시계·현실 시각·고정 틱·미리보기를 쓰는 법이다. 실시간 예산(8절), **장르별 추천값 표(9절)**, DB 목록의 CSV(10절)도 여기 있다. 플레이어 데이터·`Game.Find`는 `Modules/Data.md`.

## 1. 핵심 규칙

공통 규칙(행동 안에서만 바꾸기 · 행동 안에서 기다리지 않기 · static 상태 금지 · 규칙 난수와 연출 난수 · 게임 시계와 현실 시각 · 숫자는 에디터에 · 규칙 등록 자리)은 `Modules/Core.md` 1절에 있다. 여기는 이 문서에만 해당하는 것이다.

- [필수] 되돌리기를 얼마나 허락할지는 기획이 정한다(명세서에 없으면 묻는다).
- [필수] 실시간 물리·이동은 화면 코드가 한다. 규칙에 필요한 결과(맞았다·쓰러졌다·주웠다)만 행동으로 보낸다 = 판정 보고 행동(8절). 피해 양·배율은 규칙이 정하고 화면은 판정(누구를 맞혔나·등 뒤였나)만 보낸다 — 멀티에서 화면이 값을 속일 수 없고, 행동 직전 이벤트·유물·상태 효과가 피해 규칙 함수에 그대로 붙는다.
- [필수] `session.Ticked`는 행동 밖이다. 값을 바꾸려면 받는 쪽에서 `session.Do(행동)`을 부른다(6절).
- Undo 방식·보관 수·스냅샷·고정 틱·판 저장·시드는 DB › 시작 파일 › **Bootstrap**의 칸이다. AI가 DB 반영 스크립트의 `EditorSet…` 함수로 9절 추천값을 넣는다(`Modules/Setup.md`). 같은 값을 코드(`Configuring`)로 정하지 않는다 — 조건에 따라 바꿀 때만(3-4).

## 2. 행동

### 2-1. 만들기

```csharp
[Serializable, BlockInfo("이동")]                 // [Serializable]: 저장·전송·리플레이 / BlockInfo: 모니터·타임라인 이름
public class MoveUnit : GameAction               // GameAction 하나만 상속. 등록 없이 바로 실행된다
{
    public Unit unit;                            // 참조 필드(대상) — 2-2
    public int x, y;                             // 그냥 값
    protected override void Run()                // 매개변수 없음 — 필드와 Game으로
    {
        if (unit.acted) throw Game.Fail("fail.acted", "이미 행동했습니다.");
        unit.x = x; unit.y = y; unit.acted = true;   // 지금 데이터 안의 객체를 그냥 고친다
    }
}
// Game.Do(new MoveUnit { unit = hero, x = 3, y = 4 });
```

- 행동은 메서드 호출이 아니라 **데이터**다(기록·리플레이·서버 전송). 물려받은 `Game`은 `Run`이 실행되는 동안에만 있고 끝나면 `null`.
- 자리: 규칙 어셈블리 `Assets/MomoiProject/Code/Rules/Actions/<주제>Actions.cs`. 이름은 동사구(`PlayCard`·`EndTurn`), 표시 이름은 `[BlockInfo]`의 한글.
- `Do`할 때마다 `new`로 만든다(같은 객체를 다시 `Do`하면 처음 `utc`가 남아 `Game.Now`가 옛 시각이다 — 실패한 것 포함).
- `Describe()`: 모니터 행동 탭 문장. 기본은 "`[BlockInfo]` 이름 (참조 필드의 id들)". 글자 필드를 보이려면 덮어쓴다. 참조 필드를 다시 찾기 **전**에도 불리므로 참조 필드에서는 id만 읽는다.

| 공통 멤버 | 뜻 |
|---|---|
| `actorId` (`int`) | 행동한 플레이어 번호. 0이면 바깥 행동의 `Do`가 `session.LocalPlayer`(싱글 0)로 채운다. 멀티 서버는 보낸 사람 번호로 덮는다 |
| `tick` (`long`) | 실행할 때 `session.Clock.Tick` |
| `utc` (`long`) | 현실 시각(UTC 밀리초). 바깥 행동이 시작할 때 한 번 적고 안쪽 행동은 같은 값. 이미 값이 있으면(멀티로 받음·다시 돌림) 그대로. 규칙은 `Game.Now`로 읽는다 |
| `Visibility` | `Public`·`Private`·`Developer`. 지금은 모니터 표시만 — 멀티 전송을 거르지 않는다(숨길 데이터는 `Modules/Multiplayer.md`) |

### 2-2. 대상은 객체로: 참조 필드

필드 형식이 "`string id`가 있는 클래스"(또는 그 `List<>`·배열)면 참조 필드다. 개수 제한 없음, 안 고르면 `null`.

1. 기록·전송에는 **id만** 남는다.
2. **실행 직전**(행동 안, `Run` 바로 앞)에 그 id로 지금 데이터에서 다시 찾아 넣는다. 리스트·배열·`HashSet`은 칸마다(넣어 준 목록은 고치지 않고 새 목록에 담는다). `null`은 건너뛴다.

그래서 `Run` 안의 참조 필드는 늘 지금 데이터 안의 실제 객체다. Undo·판 불러오기 뒤 버튼이 쥔 옛 객체도 같은 id의 지금 객체로 바뀌고, 멀티는 id만 건너가 받는 쪽이 자기 객체를 넣는다.

| 필드 형식 | 다루는 법 |
|---|---|
| `string id`가 있는 클래스, 그 `List<>`·배열 | 참조. id로 기록, 실행 직전에 다시 찾는다 |
| 숫자·글자·`bool`·enum · `id`가 없는 클래스 | 값 그대로 기록·전송(대상 클래스에 `public string id;`가 없으면 값으로 다뤄져 Undo·불러오기 뒤 옛 객체를 고친다) |
| DB 원본(카드 원본·인스턴스) | `[DataRef(typeof(DB 종류))] public string` — 원본은 찾기 대상이 아니다 |
| Unity 객체·델리게이트·데이터 밖 객체 | 넣지 않는다 |

- 그 id가 지금 데이터에 없다(쓰러져 빠짐·Undo로 사라짐) → **플레이어용 실패** `momoi.fail.targetGone` "대상이 이미 없습니다."(알림으로 뜨고 콘솔 오류가 아니다 — DB 원본 객체를 넣은 코드 실수도 이렇게만 보인다). **리스트·배열은 칸 하나만 없어도 행동 전체가 실패한다** — 여럿을 묶는 판정 보고 행동은 대상을 id 글자로 두고 없는 것을 건너뛴다(8절).
- id가 빈 객체(방금 `new`)를 넣었다 → "… id가 비어 있는 Unit입니다. 데이터 안의 객체를 넣으세요(새 객체는 행동 안에서 만든다)."(`InvalidOperationException`).
- id는 데이터 전체에서 하나여야 한다(`Modules/Data.md` 1절) — `Game.Use`의 사용자·대상, 상태 효과의 가진 쪽, Modifier 대상, 선택 후보는 **형식 없이** 찾으므로(`Game.Find(id)`) 겹치면 먼저 찾은 것(키 이름순)이 쓰인다. 예: 프로필의 동료 `lea`와 전투 사본 `lea` → `Game.Use(skill, "lea")`가 프로필의 동료를 잡는다.

### 2-3. `Do` 안에서 일어나는 일

`Game.Do(행동)` = `session.Do(행동)` → `ActionRecord`(`Status`: `Done`·`Undone`·`Failed` · `Action` · `JournalId` · `TransactionId` · `Error`).

1. 처리 방법을 찾는다(등록한 처리기 → 클래스의 `Run`). 2. `tick`·`utc`를 적고 기록에 한 줄. 3. **행동 시작**: 그때까지의 행동 밖 변경을 먼저 Sync해 떼어 두고 Transaction을 연다. 모든 난수 흐름 상태를 보관한다. 4. 참조 필드를 다시 찾는다. 5. `Run`(안에서 `Find`·`All`이 중간에 Sync해도 같은 Transaction). 6. **행동 끝**: `Committing`(아직 행동 안, 2-6) → 모든 데이터 Sync, Transaction 닫기 → ChangeSet을 차례로 `Synced`(한 행동 = 한 묶음) → 행동 단위 방식이면 Undo 이력에. 7. 값 조건(도전과제·트리거)을 다시 평가한다.

- 값이 하나도 안 바뀐 행동(빗나간 공격)도 Undo 한 단위다(난수 소비를 되돌려야 한다). 검사에서 걸려 조용히 `return`하면 빈 행동이 이력에 남는다 → 던진다. 검사는 앞에 둔다(중간 실패도 전체가 돌아간다).
- **행동 안의 행동**: 행동 안의 `Game.Do`·`Game.Use`는 **바깥 행동의 일부로 그 자리에서** 돈다(새 Undo 단위 없음, 안쪽 참조 필드도 다시 찾음, 안쪽 실패 = 바깥 전체 취소). 예: 카드 내기 = 에너지 지불 + 핸드 이동 + `Game.Use(카드)` + 다 쓰러졌으면 `Game.Do(new WinBattle())`.

### 2-4. 실패 — 예외가 나면 전부 취소

| 무엇 | 던지는 것 | 부른 쪽에서 |
|---|---|---|
| 플레이어에게 보일 실패(모자람·조건 안 맞음) | `throw Game.Fail("fail.키", "기본 문장 {값}", ("값", x))` → `GameFailure`(텍스트 표에 키가 있으면 번역) | 화면 버튼 `OnClick`·`GameScreens.Do`가 잡아 알림 |
| 프로그래머 실수(없는 ID·잘못된 상태) | `throw new InvalidOperationException("…")` | 잡지 않는다(콘솔 오류) |

- 비용은 직접 검사하지 않는다 — `Game.Pay`가 모자라면 `GameFailure`. `GameFailure`는 `InvalidOperationException`을 물려받는다 — 플레이어용만 잡으려면 `catch (GameFailure)`.
- 행동 안 예외(참조 못 찾음, 행동 안에서 쏜 이벤트의 `Subscribe`·트리거 결과가 던짐 포함): 바꾼 데이터·난수를 모두 되돌리고, 상태 `Failed`, Undo 이력에 안 넣고, `Do`를 부른 쪽으로 **다시 던진다**. 실패 이유는 모니터 행동 탭 실패 줄에 마우스를 올려 본다.

**행동 안의 저장점** — 한 부분만 실패 처리할 때:

```csharp
var point = Game.Session.Data.Mark();                                    // 지금까지를 굳히고 저장점
try { GiveBonus(); } catch (InvalidOperationException) { Game.Session.Data.RollbackTo(point); }   // 덤만 되돌리고 계속
```

- 저장점 **뒤의 변경만** 되돌리고(그 행동의 Undo 기록에서도 빠진다) 행동은 계속된다. 난수는 되돌리지 않는다.
- 행동 밖에서 `Mark()`는 `null`, `RollbackTo(null 또는 다른 행동의 저장점)`은 아무것도 안 한다. `Mark()`는 그 순간 전체 Sync — 반복문 안에서 자주 부르지 않는다. 패시브 효과·상태 효과·예약·다이얼로그가 결과 하나를 실패 처리할 때 이것을 쓴다.

### 2-5. 처리기를 따로 등록: `Actions.Register`

`session.Actions.Register<AttackUnit>(action => …)` — 세션을 직접 만드는 테스트·서버에서 처리를 갈아 끼울 때만(프로젝트 규칙은 `Run`). 처리기에도 다시 찾은 행동이 넘어오고, 행동의 `Game`은 비어 있다 → `session.Game`. 한 형식에 하나("이미 등록되어 있습니다"), 있으면 `Run` 대신 돈다. 둘 다 없으면 "행동 'X'의 처리기가 없습니다. …".

### 2-6. 행동이 끝나기 직전: `session.Actions.Committing`

바깥 행동의 `Run`이 끝나고 Transaction을 닫기 바로 전 — **아직 그 행동 안**(여기서 바꾼 것은 함께 Undo, 던지면 전체 취소). 미리보기에서도 온다. 바깥 행동마다 한 번, 행동 밖 변경·Undo에는 안 온다.

```csharp
session.Actions.Committing += () => Rules.RefreshFog(session.Game);   // Bootstrap.RegisterRules에서. 어느 행동이 끝나도 시야 재계산
```

여러 행동이 바꾸는 **파생 데이터**(시야·합계·순위)를 한 곳에서 맞춘다. 실시간이면 초당 수십 번 돌므로 '다시 계산' 표시를 켜고 여기서 보고 끄게 한다. 라이브러리도 여기서 사라진 개체의 상태 효과·이번 판 Modifier를 정리한다.

### 2-7. 나중에 도는 코드(코루틴·타이머·트윈 콜백)

규칙의 지연·지속 효과(독, "3턴 뒤 폭발")는 코루틴이 아니라 상태 효과·예약(`Game.ScheduleAfter`·`ScheduleOn`)으로 한다(저장·Undo·다시 찾기까지 맡는다). 그 밖의 나중 코드는 **행동 바깥에서 돈다**(`Run` 안에서 만든 람다도): 고친 값은 Undo되지 않고, 행동의 `Game`은 `null`이고, 시작한 행동을 Undo해도 안 멈추며, 대상이 그 사이 사라졌을 수 있다. 바꿀 일이 있으면 `GBibleRuntime.Game`으로 대상을 `Find`해 확인한 뒤 `Do`한다(`if (g.Find<Unit>(u.id) != null) g.Do(new Blast { unit = u, damage = 10 });`). 남은 횟수 같은 진행 상태는 플레이어 데이터에 둔다.

## 3. Undo

### 3-1. 되돌리는 것과 아닌 것

`session.Undo()`(없으면 `false`) · `UndoCount`. 행동 실행 중에는 예외. 모니터 **Undo** 버튼·명령 '세션 › Undo'도 같다(방식 `None`이면 꺼짐).

- 행동 단위: 마지막 행동의 Transaction을 거꾸로 적용한다. 빠졌던·갈아 끼운 객체는 **원래 인스턴스**로 돌아온다. 되돌린 내용도 기록되고 `Synced`로 나간다. 상태 `Undone`.
- **난수도 되돌아간다** — 다시 하면 같은 결과(되돌려 좋은 결과 뽑기 방지).
- **도전과제 달성과 보상은 되돌리지 않는다**(다시 해도 두 번 나오지 않는다).
- **시간 규칙이 낸 행동은 앞 행동과 함께 되돌린다.** 마지막 행동이 상태 효과 주기·만료, 예약 실행, 패시브 효과 주기면 Undo 한 번이 그 앞 행동까지 되돌리고 게임 시계도 그 행동이 시작한 때로 돌린다(안 그러면 다음 프레임에 다시 실행된다). 정상 동작이다.

### 3-2. 지점까지: `HistoryMark` · `UndoTo`

```csharp
long turnStart = Game.Session.HistoryMark;     // 턴 시작 행동이 끝난 뒤(SubscribeAfterAction)
int undone = Game.Session.UndoTo(turnStart);   // 그 뒤를 뒤에서부터 하나씩 Undo(). 되돌린 횟수
```

- `HistoryMark` = 행동 단위면 마지막 Transaction 번호(비면 0), 스냅샷이면 스냅샷 수, `None`이면 0. `UndoTo`는 행동 안에서 예외.
- 지점이 `HistoryLimit` 밖이거나 Undo 끊는 이벤트가 비웠으면 남은 만큼만 — 돌려받은 횟수로 확인. 시간 규칙 묶음도 지점 앞으로는 안 간다.
- **지점은 이 세션 안에서만.** 판 저장에 Undo 이력이 없다 → `GBibleRuntime.RunLoaded`에서 다시 받는다.
- 되감기 횟수는 되돌린 **뒤에** 행동으로 세고, 지점을 '횟수를 쓴 뒤'로 옮긴다(안 옮기면 다음 되감기가 횟수를 되살린다). 앞 지점으로 간 뒤에는 뒤 지점을 다시 받는다.
- 스냅샷 방식의 지점은 오래된 것이 밀리면 어긋난다 — 주로 행동 단위에서. 전투 처음으로 가려면 끊는 이벤트를 비우고 `HistoryLimit`을 한 전투 행동 수보다 크게.
- 멀티는 플레이어 Undo가 없다 — 되감기 기믹은 `Game.MarkRewind`·`Rewind`(`Modules/Multiplayer.md`).

### 3-3. 되돌리지 않을 변경: `Permanent()`

```csharp
using (Game.Session.Data.Permanent()) Game.Session.Data.Set("codex.bossSeen", true);
```

- 블록 안 변경은 Undo되지 않는다. 다만 **일어나지 않은 일**(행동 실패·미리보기·저장점 뒤 취소)이면 함께 취소된다.
- 행동 안에서 열면 그 행동은 계속 진행 중이다. 행동 밖에서 열면 안에서 시작한 행동은 성공해도 Undo 이력에 안 남는다.
- 같은 행동이 블록 밖에서도 바꾼 곳은 Undo 때 돌아간다(예전 방식 데이터는 키 전체가) — 되돌리지 않을 값은 블록 안에서만. 스냅샷 되감기는 이 구분 없이 찍은 값으로 간다.
- 해금·첫 획득은 도전과제 결과로 주는 것이 기본이다(`Modules/Progress-Balance.md`).

### 3-4. 방식과 Bootstrap 칸

DB › 시작 파일 › Bootstrap. AI가 단계 1에서 명세서 1절(시간 · 되돌리기)과 9절대로 넣는다.

| Bootstrap 칸 | `SessionOptions` | 기본 | 뜻 |
|---|---|---|---|
| Undo 방식 | `History` | `HistoryMode.Actions` | `Actions` = 행동 하나(턴제·퍼즐·카드) · `Snapshots` = 스냅샷 한 칸(실시간 액션) · `None` = 안 씀(기록 비용 없음) |
| Undo 보관 수 | `HistoryLimit` | 새 DB `200`, 세션 직접 생성 `0` | 0 = 무제한(메모리가 는다). 넘으면 가장 오래된 것부터 못 되돌린다 |
| 스냅샷 간격(초) · 보관 수 | `SnapshotInterval` · `SnapshotLimit` | `1.0` · `30` | 게임 시간. 간격 × 개수 = 되감을 시간 |
| Undo 끊는 이벤트(선택) | — | 비움 | 그 이벤트를 쏜 행동이 끝나면 Undo 기록을 비운다(실패하면 안 비움) |
| 시드 · 개발 빌드에서 시드 고정 | `Seed` | — | 4-3 |
| 고정 틱 › 초당 틱 수 | `TickRate` | 0 | 6절 |
| 고급 › 기록 보관 줄 수 · Modify 누락 검사 | `JournalCapacity` · `DetectUntrackedChanges` | — | 누락 검사는 개발 빌드만 |

- 조건에 따라 바꿀 때만(데모는 Undo 끔) `Bootstrap.cs`의 `Configure`(`GBibleRuntime.Configuring`). 코드가 이기고 타임라인에 "코드(Configuring)가 DB › Bootstrap의 세션 옵션을 바꿨습니다: …". 테스트·서버는 `new GameSession(new SessionOptions { … })`.
- **턴 안에서만 되돌리기**: 끊는 이벤트 = 턴 끝(`TurnEnded`). 안 비우면 적의 공격(`EndTurn` 안)을 맞은 뒤 턴 끝을 되돌려 피할 수 있다. 유닛 행동 끝 이벤트면 유닛 하나만, 아군 턴 끝이면 아군 턴 전체.
- 이벤트가 아닌 때 비우기: 행동 밖에서 `GBibleRuntime.Session.ClearUndo()`(이력·스냅샷 모두).

### 3-5. 스냅샷 방식

- 매 프레임 끝에 `SnapshotInterval`(게임 시간)이 지났으면 찍는다(행동 중이 아닐 때, 일시정지 중엔 안 찍힘). 중요한 순간(보스 방 입구)은 행동 밖에서 `session.CaptureSnapshot()`.
- `Undo()` 한 번 = 한 칸(찍은 뒤 아무 일도 없었으면 한 칸 더). 세션·메타 값, 난수, **게임 시계(시간·틱)**가 함께 돌아간다. 구간의 행동은 "Undo됨", 도전과제·보상은 다시 적용되어 남는다.
- 화면 쪽 위치는 안 돈다 — 되감기가 기믹이 아니면 '쓰지 않음'이 낫다. 저장 트리 모양으로 메모리에만 둔다. 컬렉션 요소는 원래 인스턴스를 지킨다.

### 3-6. 행동 밖 변경과 Undo 경고

- 씬 코드·코루틴·이벤트 받는 코드에서 `hero.hp = 1;` → 다음 Sync에 "행동 밖 변경"으로 기록, Undo 안 됨, 멀티 전송도 Sync마다 따로.
- 행동 밖 변경이 **마지막 행동이 바꾼 곳과 겹치는데**(같은 경로 또는 품는 관계 — `units[#3]`과 `units[#3].hp`) 그 행동을 Undo하면 덮어쓴다. 경고 "Undo '행동'가 행동 밖에서 바뀐 값을 덮었습니다: … 되돌릴 수 있어야 하는 변경은 행동 안에서 하세요." 클래스 데이터는 `DescribeChanges`가 켜져 있을 때(기본)만, 단순 값 키도 행동이 남긴 값과 Undo 직전 값이 다르면 같은 경고.
- 행동이 바꾼 리스트의 **구조**(더하기·빼기·순서)가 그 뒤 행동 밖에서 바뀌면 그 행동은 Undo하지 않는다(`false`, "… 리스트 구조가 바뀌었습니다(…). … 리스트에 더하기·빼기·순서 바꾸기는 행동 안에서 하세요.").
- Undo가 도중에 실패하면 던지지 않고 "… 끝까지 되돌리지 못해 일부만 되돌렸습니다: …"를 남기고 지금 모습으로 다시 맞춘다.

## 4. 난수

### 4-1. 흐름과 수 뽑기

`Game.Random(name)` = `session.Random.Get(name)`: 처음 부를 때 그 이름의 `RandomStream`을 만든다(빈 이름 `ArgumentException`). 시드 = 마스터 시드 + 이름. 정수 연산(xoshiro256**)이라 기기와 상관없이 같은 시드·순서면 같은 수다.

**흐름은 쓰임 하나에 하나**(`damage`·`loot`·`map`·`ai`): 전투에서 한 번 더 뽑아도 드롭이 그대로, AI가 생각을 더 해도 공격 결과가 그대로. 층마다 맵은 `map.1`·`map.2`.

| `RandomStream` | 뜻 |
|---|---|
| `Range(min, max)` | `min` 이상 `max` 미만, 편향 없음. `max <= min`이면 `ArgumentException` |
| `NextDouble()` · `NextUInt()` · `NextULong()` | [0,1) 실수 · 32·64비트 |
| `Chance(p)` | `NextDouble() < p`. **행동 직전 이벤트를 안 거친다** — 맵 생성 같은 내부 무작위만. 기획의 확률은 `Game.Chance` |
| `GetState()`·`SetState`·`Reseed` | 도구·테스트용 |

`session.Random`: `Get` · `MasterSeed` · `Reseed(seed)`(모든 흐름 처음으로) · `static SeedOf(text)` · `ExportStates`·`ImportStates`(시스템용). 가중치 표 `Game.Roll`은 표마다 흐름(`table:<표 ID>`)을 저절로 쓴다 — 드롭·보상 표는 DB › 가중치 표로(`Modules/Progress-Balance.md`).

### 4-2. 고칠 수 있는 확률: `Game.Chance`

```csharp
if (Game.Chance(0.25, "loot", source: GameIds.Passive.EightBall)) { … }   // 흐름 비우면 "chance"
bool lucky = Game.Chance(0.1, user: hero);
```

1. 굴리기 전에 행동 직전 이벤트 **'확률'**(`ChanceIntent { probability, stream, sourceId, userId, cancelled }`). 2. 받는 쪽이 `probability`를 바꾸면 그 확률로("모든 확률 2배"), 막으면 거짓(던지지 않음). 3. 난수는 **늘 한 번** 굴린다(뒤 결과가 밀리지 않게). 1 이상 늘 성공, 0 이하 늘 실패.

행동 안에서 부른다. DB에서는 조건 **'확률'**(`percent` · `stream`)을 `&& AND`로(`Modules/Triggers-Outcomes.md`, 고치는 법 `Modules/Stats-Abilities.md`).

### 4-3. 시드

- 기본은 지금 시각(플레이마다 다름). 버그 재현은 Bootstrap **개발 빌드에서 시드 고정** + **시드**(에디터는 개발 빌드, 출시 빌드는 늘 지금 시각). 모니터 머리에 "시드 … · 틱 … · …초". 출시까지 고정이면 `Configure`에서 `options.Seed = …`.
- **시드로 새 판**(행동 밖에서): `GBibleRuntime.NewRun(session, RandomStreams.SeedOf("ABCD1234"))`(run.json도 지운다) · 세션만 `session.NewRun(seed)` · 시드 없이 `NewRun(session)`이면 난수가 이어 흐른다. 시드를 주면 판 값을 처음으로 + `Random.Reseed`. `SeedOf`는 앞뒤 빈칸을 떼고 대문자로 맞춘다.
- 같은 시드여도 새 판 행동(`StartRun`)이 난수를 뽑는 **차례가 같아야** 같은 판이다. 덱·맵은 `NewRun` 바로 뒤 새 판 행동에서. Bootstrap '새 판 행동'이 있으면 `GBibleRuntime.StartNewRun(session, 시드)` 한 줄.
- 보일 시드 글자는 판 데이터(`run.seedText`)에 적는다(글자를 새로 만드는 것은 규칙 난수가 아니므로 `UnityEngine.Random`). 일일 도전 = `"DAILY-" + session.Game.Day()`(같은 순간에 바뀌게 `TimeZone`). 판 저장에 마스터 시드·흐름 상태가 들어간다. `NewRun`은 행동 안 금지(`Modules/Save-Settings.md`).

### 4-4. Undo·저장과 함께

| 사건 | 난수 | 게임 시계 | 현실 시각 |
|---|---|---|---|
| 행동 실행 | 직전에 **모든 흐름** 보관 | `tick` | `utc`(있으면 그대로) |
| 행동 실패 | 보관한 상태로 | — | — |
| Undo(행동 단위) | 그 행동 직전으로(뒤에 처음 만든 흐름은 처음 상태) | 안 돌림(시간 규칙 묶음만 3-1) | 안 돌림(데이터에 적은 시각은 돌아감) |
| Undo(스냅샷) | 스냅샷 때로 | 스냅샷의 `Tick`·`Time` | 안 돌림 |
| 판 저장·불러오기 | 마스터 시드·흐름 상태 저장·되살림 | `Tick`·`Time` 저장·복원 | 저장 안 함 |
| 프로필 저장 | 안 함 | 안 함 | 안 함 |
| `NewRun(seed)` | 시드 주면 처음으로, 아니면 이어서 | 그대로 | — |

## 5. 시간

### 5-1. 게임 시계: `session.Clock`

- `Clock.Tick`(프레임 끝을 지난 횟수, 고정 틱이면 틱 수) · `Clock.Time`(게임 시간 초). `GBibleRuntime`이 매 `LateUpdate`에 `session.EndFrame(Time.deltaTime)` → 배속·일시정지가 그대로 반영된다. 세션을 직접 만들면 `EndFrame`을 직접 부른다. 고정 틱이면 틱마다 +1, + 1/틱 초.
- 시계가 흐를 때마다(행동 밖): 상태 효과 주기·만료 → 패시브 효과 주기 → 시간 예약 → `session.Ticked`.
- 일시정지(`deltaTime` 0)에는 `EndFrame`을 안 부른다: 시계·스냅샷은 멈추고 Sync·조건 평가는 계속.
- 쿨다운 시각: `caster.fireballReadyAt = now + 쿨다운`, 남은 표시 `readyAt - Clock.Time`(되감으면 함께 돈다). 실제 게임의 쿨다운·"N초 동안" 버프는 상태 효과(게임 시간 지속, 숨김) + 조건 '상태 효과 검사'(`Modules/Statuses-Choices.md`). "쿨다운 −1초"는 `Game.ShortenStatus(hero, 쿨다운, 1)`.

### 5-2. `GameTime` — 일시정지·배속·프레임 넘기기

Unity 쪽 조절(`Time.timeScale`).

| 멤버 | 뜻 |
|---|---|
| `Pause(이유)`·`Resume(이유)`·`TogglePause(이유)` | 이유별로 겹친다. 하나라도 남으면 멈춤(생략하면 `"게임"`). `GameTime.Pause("메뉴"); Pause("대화"); Resume("메뉴");` → 아직 멈춤 |
| `ResumeAll()` · `IsPaused` · `PausedBy` | 모두 풀기(개발 도구) · 상태 · 이유들 |
| `SetSpeed(s)` · `Speed` | `MinSpeed`(0.05)~`MaxSpeed`(16). 일시정지 중엔 재개 때 적용. 1보다 느리면 `fixedDeltaTime`도 줄인다 |
| `StepFrame(n = 1)` · `IsStepping` | 일시정지 중에만 n프레임(개발용) |
| `Changed` | 상태가 바뀔 때. 플레이마다 받기 목록이 초기화되므로 다시 등록 |

- 모니터 일시정지는 "개발 도구" 이유라 게임 코드와 각자 풀어야 한다(툴팁에 이유). 모니터 머리·명령 **시간**: 일시정지 · 1프레임 · 0.25×~4×.
- `Time.timeScale` 조절이라 `deltaTime`을 쓰는 것(물리·애니메이터·파티클·`WaitForSeconds`·트윈 기본)과 게임 시계·스냅샷이 함께 멈춘다. 메뉴·일시정지 화면만 안 멈추는 쪽(`unscaledDeltaTime`·애니메이터 Unscaled Time·`WaitForSecondsRealtime`)으로 만든다.

### 5-3. 현실 시각: `Game.Now` · `Game.Day` · `Game.Week`

```csharp
TimeSpan away = Game.Now - run.lastSettled;   // UTC
long resetDay = Game.Day(4);                  // 새벽 4시에 바뀌는 날짜 번호(1970-01-01 = 0)
long week = Game.Week(4);                     // 월요일 4시. Week(0, DayOfWeek.Sunday) = 일요일 자정
```

- **행동 하나 = 한 순간**: 바깥 행동 시작 때 찍어 `utc`에 적고, 안에서는 늘 그 값(의도). 이미 `utc`가 있는 행동은 그 값 — 어디서 다시 돌려도 같다. 미리보기도 찍고 지운다. 행동 밖에서는 부를 때 시각(화면의 "남은 시간").
- 데이터에는 `DateTime`(또는 `long` 밀리초) 필드로. 처음 값은 `default`(0001년) — 처음이면 시각만 적고 계산하지 않는다.
- 번호에는 뜻이 없다 — 마지막 번호를 데이터에 두고 다른지만 본다. 차 = 지난 날 수(연속 출석 `today - lastDay == 1`).
- **기간 한정**: DB에 날짜 칸이 없다. UTC 글자 칸(`2026-11-01T00:00:00Z`)을 `DateTime.Parse(…, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)`로 읽고, 형식 검사는 그 DB 종류의 `ValidateData`에서 `context.Error(…)`.

Bootstrap에 칸이 없다 — `Configure` 또는 `new SessionOptions { … }`:

| 옵션 | 기본 | 뜻 |
|---|---|---|
| `RealClock` (`Func<DateTime>`) | 이 컴퓨터의 `DateTime.UtcNow` | UTC를 돌려준다. 서버·Steam 시각, 시험은 고정 시각 |
| `TimeZone` (`TimeZoneInfo`) | 싱글은 이 컴퓨터, 멀티는 UTC(처음에 경고 한 번) | `Day`·`Week`를 셀 시간대 |

- 모두 같은 순간에 초기화돼야 하면(서버 이벤트·랭킹·멀티) 정한다. 고정 차이로: `TimeZoneInfo.CreateCustomTimeZone("KST", TimeSpan.FromHours(9), "KST", "KST")`(이름은 플랫폼마다 다르다).
- 개발 빌드·에디터는 `TestClock.Offset`을 얹는다(개발 명령 **시간 › 현실 시각 +1시간 / +1일 / 지금으로**, 출시 빌드엔 없음). 규칙은 `TestClock`을 직접 읽지 않는다. 규칙 테스트는 `RealClock = () => clock`(`Modules/Testing-Assets.md`).
- 기기 시계는 바꿀 수 있다 — 서버·Steam 시각을 `RealClock`으로, 없으면 상한을 두고 뒤로 간 시간은 0.
- 일일·주간 초기화 확인은 행동으로 만들어, 켤 때(`Started` — 프로필은 이미 불러와 있다)와 일일 임무를 쓰는 행동 안에서 먼저 부른다(켜 둔 채 초기화 시각을 넘겨도 다음 행동에서 바뀐다). 일일 임무 = 날짜 번호 + 가중치 표에서 N개 뽑기(`Game.Roll(표, n, unique: true)`) + 프로필의 오늘 목록.

### 5-4. 게임 시계냐 현실 시각이냐

| | 게임 시계 `session.Clock` | 현실 시각 `Game.Now` |
|---|---|---|
| 흐르는 때 | 켜져 있고 안 멈췄을 때, 배속을 따른다 | 늘(꺼 둔 동안·일시정지 중에도) |
| 행동에 · 스냅샷 · 판 저장 | `tick` · 함께 돈다 · 저장 후 이어서 | `utc` · 안 돈다 · 저장 안 함(적은 시각만) |
| 맞는 곳 | 쿨다운·버프 지속·예약·상태 효과·웨이브 | 오프라인 보상·스태미나·일일·주간 초기화·기간 한정 |

오프라인 시간을 게임 시계로 재면 늘 0, 게임 안 쿨다운을 `Game.Now`·`unscaledTime`·`realtimeSinceStartup`으로 재면 일시정지 중에도 준다.

## 6. 고정 틱

Bootstrap › **고정 틱(실시간)** › **초당 틱 수**(`TickRate`, 기본 0 = 끔, 음수는 0, 고치면 바로 저장). 켜는 게임은 보통 Undo를 스냅샷(또는 안 씀), 판 저장을 'N초마다'로 함께 고른다(9절).

`EndFrame` 안에서: 프레임 시간을 쌓고, 한 틱 이상인 동안(한 프레임 최대 `TickLimit`) — 시계 한 틱 → 시간 조건 확인 → 상태 효과 주기·만료("상태 효과 만료") → 패시브 효과 `pulse` → 예약 실행("예약 실행") → `Ticked(1/틱 초)`. 남은 시간은 버린다(느린 프레임에서 따라잡느라 멈추지 않게 — 잠깐 느려짐, 의도). `TickAlpha` = 남은 시간 ÷ 한 틱.

- **프레임 속도와 상관없다**: 60fps·20fps의 1초가 같은 틱을 같은 시각에 돈다(재현·멀티). 끄면 프레임마다 한 번(`Ticked`도 그 프레임 시간으로). 일시정지엔 틱 없음.
- **배속 한도**: `TickLimit` = `MaxTicksPerFrame`(8) × 올림(`HostSpeed`), 최대 `MaxTicksPerFrameAtSpeed`(128). Unity에서는 `GameTime`이 이 프로그램의 세션들에 `HostSpeed`를 맞춘다. 세션을 직접 돌리는 서버·테스트가 배속을 쓰면 `HostSpeed`를 직접(안 그러면 한도 8에 걸려 규칙 시간만 느려진다).
- 행동 실행 중인 틱(드묾)은 시계·시간 조건만. **멀티 클라이언트**(`SessionRole.Client`)는 틱을 안 돌린다(시계는 서버 묶음으로) — 틱 규칙은 서버(방장)에서.

| 멤버 | 뜻 |
|---|---|
| `event Action<double> GameSession.Ticked` | 틱마다(끄면 프레임마다), 인자 = 그 틱의 게임 시간. 행동 밖 |
| `double TickAlpha` · `double HostSpeed` · `int TickLimit` | 0~1(끄면 0) · 호스트 배속(기본 1, 한도만 늘린다) · 위 한도 |
| `EndFrame(double)` | 호스트가 매 프레임. `TickLimit`틱까지 |
| `Advance(double seconds)` | 테스트·도구: 한 틱씩 끝까지(한도 없음). `EndFrame(1.0)`은 30틱 게임에서 8틱뿐. 고정 틱이 꺼져 있으면 `EndFrame(초)` 한 번 |

`Ticked`는 세션 이벤트라 새 세션마다 다시 건다. [필수] 틱 규칙은 Rules의 등록 함수(`ArenaRules.Register(session)`)에 두고, `Client/Bootstrap.cs`의 `RegisterRules`(`GBibleRuntime.SessionCreated` — 새 세션마다: 슬롯을 바꿔도 · 멀티 서버 세션에도 불린다) 한 곳에서 그 함수를 부른다. 규칙 파일에 `[RuntimeInitializeOnLoadMethod]`·`SessionCreated +=`·`Started +=`를 따로 두지 않는다(서버·테스트가 등록 함수를 부를 길이 없어진다).

```csharp
// Rules/Arena.cs — 순수 C#
[Serializable, BlockInfo("웨이브 소환")]
public class SpawnWave : GameAction
{
    protected override void Run()
    {
        var arena = Game.Data().Arena;           // 세션 구역 "arena": wave · nextWaveAt(게임 시계 시각) · foes
        arena.wave++;
        foreach (var id in Game.NewIds("foe", (int)Game.Balance(GameIds.Balance.WaveSize, arena.wave)))
            arena.foes.Add(new ArenaFoe { id = id });
        arena.nextWaveAt = Game.Session.Clock.Time + Game.Balance(GameIds.Balance.WaveInterval);
    }
}
public static class ArenaRules
{
    public static void Register(GameSession session) => session.Ticked += _ =>
    {
        if (session.Clock.Time < session.Game.Data().Arena.nextWaveAt) return;   // 틱마다 읽기만
        session.Do(new SpawnWave());                                           // 바꿀 때만 행동
    };
}
// Client/Bootstrap.cs: static void RegisterRules(GameSession session) { ArenaRules.Register(session); }
```

- **틱 규칙은 가볍게**: 틱마다 행동하면(30틱이면 초당 30개) Undo 이력이 차고 느려진다. 때가 정해진 일은 시각을 적어 그때만, 1초마다 할 일은 등록 함수의 지역 변수로 센다(세션마다 따로여야 하므로 static이 아니다). 시간 예약(`Game.ScheduleAfter(간격, new SpawnWave())`)도 결과가 같다. 테스트는 `Register` 후 `session.Advance(10.5)`.
- **보간**: 화면 `Tick`에서 `session.Clock.Time + session.TickAlpha / session.Options.TickRate`, 다른 값은 직전·지금을 적어 `Mathf.Lerp(직전, 지금, (float)session.TickAlpha)`(읽기만이라 행동 밖이어도 된다).
- **판정이 매 틱 필요한 자동 전투**(오토배틀러): 그 틱의 일 전부를 **전투 틱 행동 하나**(`[SystemAction]` `CombatStep`)로 `Ticked`에서 전투 중일 때만 돌린다. 고정 틱은 판정에 충분한 만큼(초당 10). `[SystemAction]`이라 '행동마다 저장'이 틱마다 쓰지 않는다. Undo는 '쓰지 않음' 또는 준비 단계만. 위치는 칸 데이터(`Grid`), 화면은 보간만. 전투를 한 행동 안에서 끝까지 계산하는 방식은 쓰지 않는다(그 안에선 게임 시계가 안 흘러 상태 효과 초 지속·`pulse`가 안 돈다).
- **화면이 판정하는 실시간 액션**은 매 틱 규칙 행동을 돌리지 않고 판정 보고 행동만 보낸다(8절).

## 7. 미리보기: `Game.Preview` · `CanDo` · `IsPreviewing`

행동을 실제로 해 보고 결과만 읽은 뒤 난수까지 되돌린다. "예상 피해 12"·낼 수 없는 카드 흐리게 — 화면에서 따로 계산하지 않는다.

```csharp
int hpAfter = Game.Preview(new PlayCard { card = card, target = enemy }, g => g.Find<Enemy>(enemy.id)?.hp ?? 0);
if (!Game.CanDo(new PlayCard { card = card, target = enemy }, out var why)) tooltip.text = why;
```

- `Preview<T>(action, Func<GameApi, T> read)`: `Do`와 같은 길(다시 찾기·`Committing`·끝 정리)로 실행 → `read` → **모두 되돌림**(`Permanent()` 안 포함, 난수 포함). 실패면 그 예외. `CanDo(action, out reason)`: 실패면 거짓 + 예외 메시지(`GameFailure`면 지금 언어). 세션 쪽 `session.Actions.Preview<T>(action, Func<T>)`·`IsPreviewing`.
- 남지 않는 것: 기록·행동 로그·Undo 이력, `SubscribeAfterAction`(연출 안 뜸), 도전과제, `Changed`·`DataChanged`·`Synced`(그래서 ViewList `bind` 안에서 불러도 된다). 난수가 돌아가므로 실제로 하면 같은 값.
- **바로 받는 쪽**(`Events.Subscribe`)은 불린다(규칙이 실제처럼 돌아야 결과가 맞다) → 연출은 `SubscribeAfterAction`, 게임 밖으로 내보내는 일(분석·파일·SDK)은 `IsPreviewing`으로 건너뛴다.
- **행동 밖에서만**: 행동·`[BindTo]`·Block 안이면 "[MomoiProject] 행동 안에서는 미리보기를 할 수 없습니다(…)."(`CanDo`는 거짓). `read`는 숫자를 꺼내 돌려준다(객체는 되돌린 뒤의 것).
- 비용: 행동 전체를 돈다. 대상이 바뀔 때·`Draw` 뒤에만, `Tick`마다 금지. 카드가 많거나 무거우면 마우스를 올릴 때만. 행동 객체는 매번 새로.
- **명중률·치명타율은 Preview로 보이지 않는다**(이번 난수가 새어 나간다) — `Rules.HitChance` 같은 함수를 화면이 읽는다.
- 멀티 클라이언트는 이쪽 데이터로 돌아 확률 값이 어긋날 수 있다.

## 8. 실시간 예산 — 판정 보고 행동 · 틱 묶음 · 저장 · 오브젝트 풀

행동 하나에는 다시 찾기·Sync·기록·Undo·이벤트·('행동마다'면) 파일 쓰기가 따라온다. 실시간 액션은 1초에 맞음이 수십 번, 투사체가 수백 개다.

| 무엇 | 예산 안에서 |
|---|---|
| 충돌·투사체·히트박스·미니게임 | 화면이 판정하고 결과만 행동으로 = **판정 보고 행동** |
| 한 틱에 맞음 여러 번 | 틱마다 묶어 행동 하나(`Strike { hits }`). 충돌마다 `Game.Do`면 적 40마리 = 행동 40개 |
| 묶음 안의 대상 | **id 글자**(`Hit { foeId }`)로, 행동 안에서 찾아 **없는 것은 건너뛴다**. 객체 참조 필드면 하나만 사라져도 전체가 `momoi.fail.targetGone` |
| 위치·속도 | 화면 쪽. 한 번 정해지는 위치(폭탄 터질 자리)만 행동 필드로 |
| 상태 효과·DB 기믹이 걸리는 적·투사체 | 판 데이터의 **가벼운 목록**(id·원본 ID·hp·기믹이 읽는 칸, 위치는 화면 쪽). 상태 효과·대상 Block은 플레이어 데이터 안 객체에만 걸린다 |
| 걸리는 것 없는 수백 개(탄막·보석·이펙트) | 데이터에 안 넣는다 — 화면 **오브젝트 풀**, 규칙에는 수와 결과(`Collect { count }`)만 |
| 다시 그리기 | 틱마다 바뀌는 키(`arena`)와 HUD 키(`run`)를 나눈다(같은 키면 HUD가 초당 30번) |
| 판 저장 | **'N초마다 저장'**(저장 간격 기본 30초, 실제 시간, 바뀌었을 때만 + 끌 때)(`Modules/Save-Settings.md`) |
| 연출 · Undo | `GameView.Play`(`Present`는 차례로 돌며 `Busy`로 입력을 막는다, `Modules/View-Scenes.md`) · 스냅샷 또는 안 씀 |

적·투사체를 풀에 둘지 판 데이터에 둘지는 걸 수 있는 기믹을 줄이므로 AI가 혼자 정하지 않는다 — 잃는 기믹을 적어 기획 질문으로. 몇 마리까지 되는지는 정해진 숫자가 없다 — 가장 무거운 장면에서 행동 한 번의 시간을 잰다.

```csharp
[Serializable] public class Hit { public string foeId; public bool backstab; }
[Serializable, BlockInfo("휘두르기 판정")]
public class Strike : GameAction
{
    public List<Hit> hits = new List<Hit>();
    protected override void Run()
    {
        var arena = Game.Data().Arena;
        var power = (int)Game.Balance(GameIds.Balance.HeroAttack);              // 양은 규칙이
        foreach (var hit in hits)
        {
            var foe = arena.foes.Find(f => f.id == hit.foeId);
            if (foe == null) continue;                                          // 같은 틱에 먼저 쓰러짐
            ArenaRules.Damage(Game, arena, foe, hit.backstab ? power * 2 : power);   // hp 깎고 FoeHit·FoeKilled
        }
    }
}
// Client/StrikeReporter.cs(화면 쪽 static): Report(foeId, backstab)로 모으고 Flush(session)에서 한 번에 session.Do(new Strike { hits = 복사본 })
// Bootstrap: static void Started(GameSession s) => s.Ticked += _ => StrikeReporter.Flush(s);   // 화면 세션에만
```

- 멀티 클라이언트엔 `Ticked`가 없다 → 멀티 게임은 화면 컴포넌트 `Update`에서 고정 틱 길이(`1.0 / Options.TickRate`, 0이면 프레임마다)마다 `Flush`(혼자·방장도 같은 코드).
- 맞은 숫자 연출은 `FoeHit`·`FoeKilled`를 `SubscribeAfterAction` → `GameView.Play`.
- 이어 하기에 화면 위치가 필요하면 `GBibleRuntime.Saving`(행동 밖이라 `Game.Do`)에서 담고 `RunLoaded`에서 다시 놓는다. 매 프레임 담지 않는다.

## 9. 장르별 추천값

단계 1에서 이 절로 Bootstrap 값을 정한다. 처음은 행동 단위·고정 틱 0이고, AI가 장르 줄대로 `EditorSet…` 함수로 넣는다. 게임 코드는 장르와 상관없이 같다.

- 표는 권장 출발점이다(다르게 고르면 이유를 보고한다). 명세서 0절 장르·한 판 길이로 가장 가까운 줄을 고른다(한 판이 1시간 이상이면 판 저장은 행동마다).
- 개발자에게 안 보이는 구현 값(고정 틱 수 · 판 저장 간격 · 스냅샷 간격 · Run In Background)은 묻지 않고 9-2 값으로 정해 진행하며 추천 승인 목록에 한 줄씩 올린다(`Start/Flow.md`).
- [필수] 멀티(명세서 0절 '있음')면 이 표보다 멀티 규칙이 앞선다: 플레이어가 누르는 Undo가 없고(되감기 기믹은 `Game.MarkRewind`·`Rewind`), 클라이언트는 판을 저장하지 않는다(`Modules/Multiplayer.md`).

### 9-1. 장르 표

난수 흐름 이름은 예시다. "더 쓰는 부품"은 장르마다 먼저 꺼내 쓸 기능이다(어느 장르에서든 쓸 수 있다). RPG·어드벤처는 9-3.

| 장르 | Undo 방식 | 판 저장 | 주로 쓰는 구역 | 난수 흐름 예 | 더 쓰는 부품 |
|---|---|---|---|---|---|
| 덱빌딩 로그라이크 | 행동 단위 | 행동마다 | 판 = `run`, 해금·기록 = `profile` | `deck`·`loot`·`cardTarget`·`map.층` | 상태 효과(턴 지속)·선택 대기(카드 고르기)·가중치 표(보상) |
| 턴제 전술 | 행동 단위 | 행동마다 | 전장 = `Session`, 캠페인 진행 = `Meta` | `damage`·`ai`·`spawn` | 격자(`Grid`)·상태 효과(턴 지속)·패시브 효과(특성)·연출 대기열·되감기(`UndoTo`) |
| 실시간 액션 | 스냅샷 또는 쓰지 않음 | N초마다 또는 이벤트를 받을 때(방 클리어) | 이번 판 = `Session`(위치·속도는 넣지 않는다) | `loot`·`spawn` | 고정 틱 + `Ticked`·판정 보고 행동·상태 효과(주기·시간 지속)·패시브 효과(축복)·`GameView.Play` |
| 대량 실시간(서바이버라이크) | 쓰지 않음 | 끌 때 또는 N초마다 | `Session`에 규칙 값(레벨·무기·처치 수)과 상태 효과·기믹이 걸리는 적의 가벼운 목록 — 순수 탄막·보석은 화면 쪽 오브젝트 풀(8절) | `levelUp`·`loot` | 판정 보고 행동(틱마다 묶음)·선택 대기(레벨업 셋 중 하나, 고르는 동안 시간 멈춤)·코드 풀 `Game.Roll(풀…)`·패시브 효과 |
| 거점 + 판(익스트랙션 · 로그라이트 마을) | 판의 시간 방식대로(실시간이면 쓰지 않음, 턴제면 행동 단위) | 판의 시간 방식대로(실시간 N초마다 · 턴제 행동마다) + **프로필도 행동마다 저장 켬** · 판 끝 이벤트 = 탈출 · 실패 | 창고 · 마을 · 해금 = `Meta`, 들고 들어간 것 · 이번 판 = `Session` — 판 시작 · 탈출 · 실패 행동이 그 사이로 같은 객체를 옮긴다(9-3) | `loot`·`affix`·`spawn` | 아이템 객체 목록(하나하나 다르면 인벤토리 선택 기능 대신 — `Modules/Core.md`)·장비 · 접사 = 패시브 효과(`Modules/Gimmicks.md`)·씬 흐름 |
| 오토배틀러 · 자동 전투 | 쓰지 않음 | 이벤트를 받을 때(준비 시작 · 전투 끝) | 보드 · 상점 · 체력 = `Session`, 전투 마당(전투 유닛 = 보드의 사본, 위치 = 칸 데이터) = 판 데이터의 전투 칸, 해금 = `Meta` | `shop`·`battle` | 고정 틱 10 + 전투 틱 행동 하나(`[SystemAction]`, 6절)·`Placement`(보드)·`Grid`(전투 마당)·상태 효과(초 지속)·패시브 효과(시너지)·`GameView.Play` |
| 수집형(메타 성장) | 쓰지 않음(개발 빌드만 행동 단위도) | 전투가 판이면 행동마다, 로비는 프로필도 행동마다 저장 | 캐릭터·재화 = `Meta`, 진행 중 전투 = `Session`. 세이브 칸마다 남는 것과 칸을 넘어 함께인 것이 섞이면 저장 세 겹(9-3) | `table:<뽑기 표>`(표마다 자동) | 현실 시각(`Game.Now`·`Day` — 스태미나·일일 초기화)·가중치 표(천장 = 줄 무게를 밸런싱 값에서)·밸런싱 값 곡선·패시브 효과 |
| 방치형 | 쓰지 않음 | N초마다(프로필도 행동마다는 끔 — 9-2) | 환생 한 주기 = `Session`(건물·화폐), 영구 배율·누적 = `Meta` | `golden` | 현실 시각(오프라인 정산 — 11-1)·`BigNumber`·밸런싱 값 곡선 + `BalanceSum`·`BalanceCount`·`GameView.Play`(클릭 숫자) |
| 생활 시뮬(농장) | 쓰지 않음 | 이벤트를 받을 때(하루 끝) | 세이브 전체 = `Session`(작물·날짜·인벤토리), 슬롯 | `weather`·`forage` | 게임 안 달력·격자(밭)·다이얼로그·인벤토리·월드 상태·씬 흐름(9-3) |
| 비주얼 노벨 | 행동 단위(멈춘 곳마다 진행이 행동으로 적혀 되감기가 대사 · 선택 단위로 된다) | 이벤트를 받을 때 = `StoryNodeEntered`(지도 노드마다. 장면 안의 진행은 멈춘 곳마다 판 데이터에 적혀 다음 저장에 들어간다) | 이야기 진행 · 값 = `Session`(`dialogue.story`), 호감도 · 가진 패시브 효과 = `Session`, CG · 엔딩 해금 = `Meta` | `story`(선택의 확률 결과) | 다이얼로그 + 플레이어 데이터(호감도·플래그) + 패시브 효과·상태 효과(`Modules/Dialogue.md`). 날짜 · 칸이 판을 이끌면 메인 룰 '일정형'(`Modules/Gimmicks.md`). 세이브 칸이 여럿이고 CG·엔딩 해금이 칸을 넘어 함께면 Bootstrap '세이브 슬롯이 프로필을 함께 씀'(`Modules/Save-Settings.md` — 어느 쪽인지 기획 질문) |
| 온라인 대전(매칭큐) | 쓰지 않음(매칭 방은 Undo 이력을 두지 않는다 — 되감기 기믹만) | 서버가 매치를 저장(`NetHubOptions.SaveMatchEachAction`), 클라이언트는 저장 안 함 | 판 = `Session`(서버), 사람마다 = '플레이어마다'(핸드 '그 사람에게만 보임' · 덱 순서 '서버만'), 재화·컬렉션 = 계정 값('방이 끝나도 서버에 남김' — 프로필이 아니다) | `deck`·`shuffle`(시드는 서버만) | 계정 값(매치 밖의 상점·덱 편성은 계정 방)·숨김(플레이어마다 · 투영)·턴 타이머(`Game.ScheduleAfter` + `[SystemAction]`)·`EndMatch`(결과·Elo) — `Modules/Multiplayer.md` |

### 9-2. 구현 값

| 값 | 기본 | 장르별 |
|---|---|---|
| 고정 틱(`TickRate`) | 턴제 0 · 실시간 30 | 실시간 액션 30(20이어도 1초 = 20틱으로 같다) · 대량 실시간 30 · 오토배틀러 10 · **방치형 0**(꺼 둔 시간 정산이 핵심 — `Game.Now`로 잰다, '실시간 = 30'보다 앞선다) · 섞이면 실시간 쪽 |
| Undo 방식 · 보관 수 | 행동 단위 · 200 | 실시간 액션 스냅샷 0.5초 × 20 = 최근 10초(되감기가 기믹 아니면 안 씀) · 섞임: 턴제 쪽만 쓰면 행동 단위, 아니면 안 씀 · 되돌리기 '마음대로' = 행동 단위 200, '이번 턴만' = 끊는 이벤트 턴 끝, '없음' = 안 씀 |
| 판 저장 | 턴제 '행동마다' | 실시간 'N초마다'(기본 30초) 또는 '이벤트를 받을 때'(체크포인트 `CheckpointReached`·방 클리어) · 방치형 N초마다 30초 · 오토배틀러 이벤트(준비 시작·전투 끝) · 생활 시뮬 하루 넘김 · 비주얼 노벨·서바이버 '끌 때'. 타이틀이 없으면 '시작할 때 이어 하기' |
| 프로필도 행동마다 저장 | 끔 | **켬**: 수집형(뽑기 — 껐다 켜서 다시 못 뽑게) · 거점 + 판 · 로비 게임(프로필을 바꾼 행동에서만 쓴다). **끔**: 매초 행동이 프로필을 바꾸는 방치형(정산이 판 데이터만 바꾸면 켜도 된다). 끄면 끌 때·판 끝 이벤트·판 저장 때 함께 저장 |
| Run In Background | Unity 기본 | 실시간·방치형·멀티는 켬 — Player Settings라 같은 반영 스크립트에서 `PlayerSettings.runInBackground = true;`. 끄면 창이 뒤에 있을 때 멈춘다(방치형은 다음 정산에서 꺼 둔 시간으로 센다) |
| 시드 | 개발 빌드에서 고정 켬 | 출시는 늘 지금 시각(4-3) |

### 9-3. 장르마다 더 볼 것

숫자와 이름은 예시다.

- **덱빌딩 로그라이크**: 흐름을 `deck`(`Rules.Shuffle`)·`loot`·`cardTarget`으로 나누면 무작위 대상 카드가 늘어도 섞기·전리품이 그대로다. 판 끝 이벤트 `RunEnded`, 남길 것만 판 끝 행동(`EndRun`)이 프로필로 옮긴다.
- **턴제 전술**: 진영 차례에서 "유닛 턴 끝 N회" 지속은 유닛마다 `UnitTurnEnded { unit }`을 쏘아야 센다.
- **실시간 액션**: 쿨다운은 상태 효과(5-1)를 `Game.HasStatus`로 보고 `Game.ApplyStatus`로 건다. 독·화상은 상태 효과 + **주기(초)**, "2초 뒤 그 자리 폭발"은 `Game.ScheduleAfter(2, new Explode { x, y, radius })`.
- **대량 실시간(서바이버)**: 레벨업 셋 중 하나는 `Game.Ask`(후보 `Game.Roll(풀, 3, unique: true, stream: "levelUp")`) + 화면 설정 '고르는 동안 게임 시간 멈춤', 다시 뽑기는 `Game.CancelChoice` 뒤 새 `Game.Ask`(표 선택이면 `Game.RerollChoice`)(`Modules/Statuses-Choices.md`). 패시브 효과는 `run.passives`, 레벨 = `Game.Owned`.
- **거점 + 판**: 판 시작 행동이 들고 들어갈 것을 프로필 → 판, 탈출 행동이 판 → 프로필로 옮기고, 실패 행동이 잃을 것을 판 목록에서 지운다 — 같은 객체를 id 그대로 한 행동 안에서 옮긴다(`Modules/Data.md` 2-7). 탈출·실패가 끝나면 판 저장을 지우고 프로필을 바로 저장한다. 무작위 접사 아이템은 객체 목록 + 패시브 효과. 들고 들어가는 것 · 가져오는 것 · 잃는 것(모두·일부·보험) · 판 중간에 끄면(이어 하기 / 실패)은 기획 질문이다.
- **오토배틀러**: 준비 = 플레이어 행동, 전투 = 고정 틱 10 + `CombatStep`(6절). **전투 유닛 = 보드의 사본**(전투 시작 행동이 `Game.NewId` + 보드 유닛 id + 원본 ID + 전투 값으로 새로 만든다 — 보드 유닛을 그대로 넣으면 피해가 보드에 남는다). 끝나면 전투 칸을 비운다. 보드 → 마당은 `Modules/Grid-Placement.md`. 비동기 대전(고스트)은 실시간 멀티가 아니다.
- **수집형**: 판 밖 뽑기는 결과를 바로 저장한다(프로필도 행동마다). 스태미나는 `stamina`·`staminaAt`(현실 시각) + 쓰기 전 정산(`Game.Now`로 지난 만큼 더하고 시각을 옮긴다), 일일 초기화는 `Game.Day(4)`(5-3). **천장**은 최고 등급 줄 '무게를 밸런싱 값에서'(단계 = `profile.pity`) — 10연차는 한 장씩 뽑으며 횟수를 올린다. 공개 확률 `session.Tables.Chances(표)`(`Modules/Progress-Balance.md`). **저장 세 겹**: 세이브 칸마다 남는 것(박스·재화)과 칸을 넘어 함께인 것(도감·해금)이 섞이면 '세이브 슬롯이 프로필을 함께 씀' + 칸마다 남는 것 = 판(`run` = 세이브 칸 전체, 스태미나 시각 포함) + 던전 한 번 = `run.battle`(끝나면 그 칸만 비움). 이때 판 끝 이벤트는 없고 `NewRun`은 새 게임에서만 부른다(`Modules/Save-Settings.md`). 경쟁(매칭큐)이면 재화·컬렉션은 계정 값.
- **방치형**: 마지막 정산 현실 시각은 **판 데이터**에 둔다(정산해 더하는 건물·화폐와 같은 파일, 환생 때 함께 처음으로). 정산은 11-1. 곡선·`BalanceSum`·`BalanceCount`·`BigNumber`는 `Modules/Progress-Balance.md`. 환생: 한 주기 = 판, 천상칩·누적 생산 = 프로필, 판 끝 이벤트 + `GBibleRuntime.NewRun`.
- **생활 시뮬**: 달력(`run.day`·`run.minute`)은 판 데이터, "시간 흐름" 행동이 올리고 "하루 넘김" 행동이 `DayStarted { day, season, weather }`를 쏜다(작물·날씨·일정이 받는다). 밭 `Dictionary<string, Crop>`(키 `Grid.Key(x, y)`), 스프링클러 `Grid.Area(칸, 1, GridMetric.Chebyshev)`. 낚시 같은 미니게임은 화면, 결과만 판정 보고.
- **RPG·어드벤처**: 월드 상태(`Game.SetWorld("forest.chest3", "opened", permanent: true)`), 씬 흐름(`run.scene`), `Game.Ask`, 세이브 슬롯(`UseSlot`·`SlotInfoOf`) — `Modules/View-Scenes.md` · `Modules/Save-Settings.md`.

부가 기능(명세서 6절에서 표시하면 붙인다 — 기믹이 아니다): 대화 → 다이얼로그 · 겹치는 가방 → 인벤토리(`Inventory`) · 게임 안 달력 → 판 데이터 날짜·시각 + 하루 넘김 이벤트 · 현실 시간 → `Game.Now`·`Day` · 시드 입력·일일 도전 → `NewRun(session, RandomStreams.SeedOf(글자))` · 칸 맵 → `Grid`·`Cell` · 아주 큰 수 → `BigNumber` · 되감기 → `HistoryMark`·`UndoTo` · 판 밖 일(로비·뽑기·일일 임무) → 프로필 + 프로필도 행동마다 저장 · 세이브 슬롯 → `UseSlot`·`SlotInfoOf` · 키 바꾸기 → 입력(`GameInput`) · Steam(기본 켬). 선택 기능(다이얼로그·인벤토리·입력·Steam)을 켜는 법은 `Modules/Setup.md`.

## 10. CSV — DB 목록을 시트에서 한꺼번에 고치기

`MomoiProject → DB`에서 탭을 고르고(밸런싱 값·가중치 표·인스턴스·액티브 효과·로그·상태 효과·설정·프로젝트 DB 종류 — 키워드·클래스·이벤트처럼 전용 화면 탭엔 없다) 목록 맨 위 폴더 줄의 **CSV** 버튼 → **CSV로 내보내기…** · **CSV 가져오기…**(인스턴스 탭은 클래스마다 **Card 내보내기…**·**Card 가져오기…**). 가져온 것은 **적용 전**(작업본) — Ctrl+S로 적용, 사이드바 **되돌리기**로 버림. 가져온 뒤 검증이 다시 돈다.

- 결과 창 예: "3개 고침, 1개 새로 만듦(적용 전 — Ctrl+S로 적용)." · "모르는 칸(건너뜀): hp" · "goblin.maxHp: 정수가 아닙니다('스무')". 문제 줄은 20줄까지. "고침" = 값이 실제로 바뀐 항목 수.
- **잠긴 종류(인스턴스 포함)는 없는 ID를 건너뛴다**("없는 id n개는 건너뜀 — 새 항목은 AI가 만든다."). 구조 편집을 열었으면 새 인스턴스로 만든다. 개발자 종류는 새 항목으로 만든다. CSV에 없는 항목은 지우지 않는다. 팀이 같이 고치면 마지막 가져오기가 남는다 — 가져오기 전에 DB 변경을 먼저 저장해 둔다.
- `id` 칸이 없으면 "첫 줄에 'id' 칸이 없습니다.", 줄이 둘보다 적으면 "읽을 줄이 없습니다(…)."

칸 규칙:

- 한 줄 = 항목 하나(첫 칸 `id`, ID 순서). 칸 = **단순 필드**(정수·숫자·참거짓·글자·enum), 묶음 안쪽은 점(`curve.step`). **빠지는 칸**: Block(`[SerializeReference]`, 목록 안 것도), 에셋 참조, 숨은 칸(ID·폴더).
- 목록·배열은 번호마다(`entries[0].weight` · `tags[0]` · `curve.points[0].x`). 가장 긴 목록까지 생기고 모두 비면 안 나온다. 칸 순서 = 처음 나온 순서, 목록은 줄 번호 순서로 모인다.
- 파일은 UTF-8(BOM), 소수점 `.`, enum은 코드 이름. **가져올 때 UTF-8만** — 아니면 아무것도 안 바꾸고 "CSV를 UTF-8로 저장해 주세요(Excel: CSV UTF-8)". 따옴표 칸은 칸 맨 앞 `"`로만 시작한다.
- **목록 가져오기**: 길이 = 값이 있는 가장 큰 번호 + 1. 칸이 머리 줄에 있는데 그 줄에서 모두 비면 목록을 **비운다**(칸이 없으면 그대로). 가운데 빈칸은 안 읽는다 — 빼려면 당겨 적고 마지막을 비운다. 새 번호는 클래스 기본값에서(복사 안 함 — 가중치 표 줄이면 무게 1·개수 1~1·조건 빈칸), 단순 값 목록의 새 번호는 빈 값. 맨 뒤 빈 글자는 `""`.

| 칸 형식 | 읽는 값 |
|---|---|
| 정수 | `3.0`·`1,000` 받음. 형식에 안 들어가는 크기(`int`의 `3000000000`)는 오류 — 필드를 `long`·`double`로(AI) |
| 숫자 | 소수점 `.`, 천 단위 쉼표(`1,000.5`) 뺌, 점 없고 쉼표 뒤가 세 자리가 아니면 소수점(`0,5`). `1.000,5`·`0,500`은 "쉼표가 천 단위인지 소수점인지 알 수 없습니다" |
| 참거짓 | `true`/`false`·`1`/`0`·`o`/`x`·`y`/`n`·`yes`/`no`·`참`/`거짓`. 빈칸은 거짓(목록 아닌 칸) |
| enum | 코드 이름(대소문자 무시) 또는 DB에 보이는 이름 |
| 글자 | 그대로(앞뒤 공백 포함). 키워드 칸도 글자 — 그룹에 없는 값은 검증 오류 |

모르는 칸은 건너뛰고, 못 읽은 칸은 그 칸만 건너뛴다(목록 아닌 숫자 칸을 비우면 "숫자가 아닙니다('')" — 0을 적는다). 도구용 API `DataCsv`(`GBible.EditorTools`): `Export(Type kind, Type valueClass = null)` · `Import(kind, valueClass, text)` · `ExportToFile` · `ImportFromFile` · `InstanceClasses()`.

## 11. 상황별

### 11-1. 방치형 오프라인 정산

밸런싱 값 `offlineMaxHours` `8`(꺼 둔 시간 상한) · `onlineGapSeconds` `5`(켜 둔 것으로 볼 간격) · Bootstrap: 시작할 때 이어 하기, 새 판 행동 `StartRun`, N초마다 저장.

```csharp
[Serializable] public class RunState { public double cookies; public double perSecond = 1; public DateTime lastSettled; }   // run(판 데이터)

[Serializable, BlockInfo("새 판")] public class StartRun : GameAction { protected override void Run() => Game.Data().Run.lastSettled = Game.Now; }
[Serializable, BlockInfo("정산")] public class Settle : GameAction { protected override void Run() => IdleRules.Settle(Game); }

public static class IdleRules
{
    public static void Settle(GameApi game)
    {
        var run = game.Data().Run; var now = game.Now;
        if (run.lastSettled == default) { run.lastSettled = now; return; }                  // 처음이면 시각만
        var elapsed = Math.Max(0, (now - run.lastSettled).TotalSeconds);                   // 시계를 뒤로 돌렸으면 0
        var online = Math.Min(elapsed, game.Balance(GameIds.Balance.OnlineGapSeconds));
        var offline = Math.Min(elapsed - online, game.Balance(GameIds.Balance.OfflineMaxHours) * 3600);
        run.cookies += (online + offline) * run.perSecond;
        run.lastSettled = now;
    }
    public static void Register(GameSession session)     // Bootstrap.RegisterRules에서
    {
        var wait = 0.0;                                   // 세션마다 따로(static 금지)
        session.Ticked += dt => { wait += dt; if (wait < 1) return; wait = 0; session.Do(new Settle()); };
    }
}
// Bootstrap Hook: GBibleRuntime.RunLoaded += s => s.Do(new Settle());  GBibleRuntime.Stopping += s => s.Do(new Settle());
```

- **켤 때 자리는 `RunLoaded`와 새 판 행동**이다. `Started`는 프로필만 불러온 뒤라 판이 아직 처음 값이다(시각만 적히고 곧 불러온 판이 덮는다).
- 켜 둔 동안은 1초마다라 간격이 `onlineGapSeconds`를 안 넘는다. 넘는 몫(꺼 둠·일시정지·백그라운드 멈춤)은 꺼 둔 시간. 꺼 둔 몫 배율도 밸런싱 값으로 `offline`에 곱한다.
- 강제 종료로 `Stopping`이 안 와도 저장된 판(쿠키·시각 함께)부터 세므로 두 번 더하지 않는다.
- 시험: 개발 명령 **시간 › 현실 시각 +1시간 / +1일**(상한 확인) / **지금으로**(뒤로 간 시간 0). 테스트 상황은 저장 순간 시각으로 맞춰 오프라인 보상이 끼지 않는다.

## 12. 주의할 점

| 증상 | 원인과 해결 |
|---|---|
| Undo해도 값이 안 돌아옴 | 행동 밖에서 고쳤다 · `Permanent()` 안 · `HistoryLimit` 넘음 · 방식 `None` |
| 미리보기와 실제 값이 다름 | 사이에 데이터가 바뀌었거나, 규칙이 세션 밖 값(`UnityEngine.Random`·`Time.time`)을 썼다 |
| 테스트 `Assert.Throws<InvalidOperationException>(Preview…)` 실패 | 플레이어용 실패는 `GameFailure`다 |
