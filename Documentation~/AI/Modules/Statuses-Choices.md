# 상태 효과 · 예약 · 선택 대기

**상태 효과**는 대상에게 걸려 있는 동안 효과가 나는 버프·디버프다(독·분노·보호막·"3턴 뒤 폭발"·쿨다운). DB › 상태 효과에서 중첩·지속·스탯 보정·트리거·결과·주기를 정하고, 효과 `상태 효과 걸기` 또는 `Game.ApplyStatus`로 건다.
**예약**은 행동 하나를 나중에(게임 시간 N초 뒤, 또는 이벤트를 N번 받은 순간) 실행한다(코드). **선택 대기**는 행동 안에서 플레이어에게 고르기를 요구하고(`Game.Ask`·결과 `선택 요구`), 답이 오면 이어서 할 행동을 실행한다.
셋 다 플레이어 데이터에 있어 Undo·판 저장·멀티플레이가 따라온다. "가지고 있으면 발동"(유물·특성)은 `Modules/Custom-Features.md`(패시브 효과)다.

## 1. 핵심 규칙

- [필수] 상태 효과 걸기·풀기·줄이기(`Game.ApplyStatus`·`RemoveStatus`·`ShortenStatus`·`RemoveStatuses`), 예약 걸기·취소, `Game.Ask`·`CancelChoice`·`RerollChoice`는 행동 안에서 부른다. 답하기 `Game.Answer`만 행동 밖(플레이어 입력)에서 부른다.
- [필수] 걸린 것(`ActiveStatus`)의 필드를 직접 고치지 않는다(읽기는 화면 코드에서도 된다).
- [필수] 판 값을 바꾸는 상태 효과는 이벤트 받기·행동 직전 이벤트로 발동시킨다. 조건 충족만의 트리거는 행동이 끝난 뒤에 돌아 Undo되지 않는다(2-5).
- [필수] 상태 효과 걸기·선택 요구는 행동 안에서 도는 결과에 둔다(사용 기능·액티브 효과, 이벤트 받기·행동 직전 이벤트로 발동한 유물·상태 효과). 도전과제의 결과는 Undo 이력 밖이라 두지 않는다.
- [필수] 템플릿 `StatusData`의 `ToDefinition()`은 그대로 둔다. 엔진 칸 옮기기와 `[BindTo]` 연결(`BoundOutcomes`)이 여기 있다.
- **고르는 법**: DB에서 조립하는 지연·지속 효과 → 상태 효과. 코드에서 행동 하나를 나중에 → 예약(상태 효과는 통합 모니터에 보이고 풀 수 있고 중첩·갱신 규칙이 있다. 예약은 "그때 실행"만 한다). 플레이어가 고르는 효과 → 선택 대기.
- "가지고 있으면 늘 켜진 규칙"(유물·특성·패시브 스킬·장비 효과)은 영구 상태 효과로 걸어 두지 않는다 — DB › 패시브 효과다(`Modules/Custom-Features.md` 1절).
- 화상·빙결 같은 상태는 키워드 목록에 글자로 두지 않고 상태 효과(`GameIds.Status`)로 만든다.
- **상태 효과 하나 = 트리거·결과 한 쌍.** 두 순간에 반응하면(턴 끝에 피해 + 맞을 때 반감) 둘로 나눠 함께 건다.
- **"턴마다 1씩 준다"는 지속이 아니다.** 지속 `영구` + 트리거 + 결과 `상태 효과 풀기` 1이다. 지속(이벤트 횟수)의 남은 횟수는 중첩과 따로 센다.

**선택 요소** — `StatusData`(DB 종류)는 프로젝트가 템플릿 `StatusData.cs.txt`에서 들인다. 들이는 법 · 칸 더하기 · 들이지 않았을 때 보이지 않는 것은 `Modules/Stats-Abilities.md` 3절.

용어: **가진 쪽** = 상태 효과가 걸린 대상(`id`가 있는 플레이어 데이터 객체). **가진 쪽 필드** = 이벤트·행동 직전 이벤트의 필드로, 그 값이 가진 쪽 id일 때만 발동하거나 센다(`targetId` → "내가 맞을 때만"). **셀 이벤트** = 이벤트 횟수 지속을 하나씩 줄이는 이벤트. **출처**(`source`) = 건 항목 ID(처음 값), **건 개체**(`by`) = 건 개체 id(마지막에 건 쪽, 처치 기여용).

## 2. 상태 효과 — 동작 규칙

### 2-1. 걸기 · 다시 걸기 · 풀기 · 줄이기

- 걸기 직전에 행동 직전 이벤트 `상태 효과 걸기`(`StatusIntent`)를 `Game.Intercept`에 통과시킨다(2-2). 아래는 고쳐진 값으로 돈다. 막히면 아무것도 걸리지 않는다.
- **처음 걸면** 걸린 것 한 줄(id `$status1` …)이 생긴다. 중첩 = 건 중첩과 최대 중첩 중 작은 값. 지속 = 처음 길이. 스탯 보정이 붙고 **걸릴 때 결과**(`onApply`)가 한 번 돈다.
- **다시 걸면** 새 줄 없이 `reapply`를 따른다. 걸릴 때 결과는 다시 돌지 않는다. 최대 중첩은 이번 행동 직전 이벤트 값으로 바뀐다. `by`는 이번에 건 쪽으로 바뀐다(비었거나 `무시`면 그대로).

| 다시 걸 때 (`StatusReapply`) | 중첩 | 남은 지속 |
|---|---|---|
| 중첩 더하기 (`AddStacks`, 코드 정의 기본) | 더한다(최대에서 멈춤) | 그대로 |
| 지속 갱신 (`Refresh`) | 그대로 | 처음 길이로 |
| 중첩 더하고 지속 갱신 (`AddStacksAndRefresh`, DB 기본) | 더한다 | 처음 길이로 |
| 무시 (`Ignore`) | 그대로 | 그대로 |

- **걸 때 길이**: 효과의 `length`·`Game.ApplyStatus(…, length: 5)`는 이번에만 정의의 길이 대신 쓴다(처음 걸 때와 지속을 갱신하는 규칙일 때). 효과 0, 코드 `null`이면 정의의 길이. 영구에는 쓰지 않는다. "짧은 기절 1턴, 긴 기절 3턴"을 상태 효과 하나로 만든다.
- **풀기**: 중첩을 주면 그만큼 줄이고 남는 중첩이 없으면 푼다. 0(기본)이면 통째로.
- **풀어서 없애면 끝날 때 결과(`onExpire`)는 돌지 않는다.** 지속이 다 돼서 끝날 때만 돈다("해체하면 터지지 않는다"). 풀어서 터뜨리려면 푸는 쪽에 같은 결과를 둔다.
- **줄이기**: 남은 지속을 줄인다. 이벤트 횟수면 횟수(양은 반올림 — 0.4는 0), 게임 시간이면 초. 다 되면 **지속이 다 된 것과 같이** 그 자리에서 끝난다(끝날 때 결과가 돈다). 영구·안 걸림이면 아무 일도 없다(`false`).
- 걸 때마다 `StatusApplied`, 풀어서 없애면 `StatusEnded`(`expired` 거짓)(2-7).
- 대상은 `id`가 있는 플레이어 데이터 객체 또는 그 id 글자다. 덱 카드 한 장에도 걸린다. id가 없는 대상(패시브 효과의 가진 쪽 `run`)은 읽으면 0·빈 목록, 걸면 예외다.

### 2-2. 걸기 직전 — 행동 직전 이벤트 `상태 효과 걸기`

"화상 → 푸른 화상"·"독 ×2"·"면역"을 코드 없이 패시브 효과·상태 효과의 행동 직전 이벤트 받기 + `행동 직전 이벤트 고치기`로 만든다(받는 법 · 값 틀은 `Modules/Stats-Abilities.md` 5-3). 행동 직전 이벤트 `상태 효과 걸기`(`StatusIntent`)의 필드:

| 필드 | 처음 값 | 고치면 |
|---|---|---|
| `targetId` | 걸릴 대상 id | 그 대상에게. 데이터에 없으면 걸지 않고 경고 |
| `statusId` | 거는 상태 효과 ID | 그것이 대신 걸린다. 없는 ID면 예외로 행동 취소 |
| `stacks` | 걸 중첩(효과면 효과 배율을 곱한 값) | 그 중첩으로. 0 이하면 걸지 않는다 |
| `length` | 걸 때 길이, 안 줬으면 그 상태 효과의 길이 | 그 길이로 |
| `sourceId` · `byId` | 출처 · 건 개체(효과면 사용자, 없으면 빈 글자) | 걸린 것과 `StatusApplied`의 `source`·`by` |
| `kind` | 그 상태 효과의 종류 | 읽기용("디버프만" 거르기) |
| `maxStacks` · `pulse` | 최대 중첩(0 = 제한 없음) · 주기(초) | 이번에 건 것의 값. 주기 0이면 멈춘다 |
| `cancelled` | 거짓 | 참(`막기`)이면 걸지 않는다 |

- 막혔거나 중첩 0 이하면 걸린 것·걸릴 때 결과·`StatusApplied`가 모두 없고 `Game.ApplyStatus`는 `null`이다.
- `length`가 처음부터 채워져 와서 `곱하기`가 바로 된다. 3 × 1.2 = 3.6, 이벤트 횟수면 반올림해 4번.
- **`statusId`를 바꾸면 길이·최대 중첩·주기도 바뀐 상태 효과의 값을 따른다**(화상 2턴 → 푸른 화상 5턴). 단 걸 때 길이를 줬거나 다른 받는 쪽이 `length`를 고쳤으면 그 값 그대로다. `maxStacks`·`pulse`도 고친 쪽이 없을 때만 따라간다.
- **최대 중첩·주기는 걸린 것마다 기억한다**(`ActiveStatus.maxStacks`·`pulse`). 다시 걸 때마다 그때 값으로 바뀐다: 고치던 쪽이 빠지면 정의 값으로, 주기 0이면 멈춤, 없다가 생기면 그때부터. 돌던 주기의 다음 시각은 그대로.
- 다시 걸 때도 거친다. 바뀐 상태 효과가 이미 걸려 있으면 그쪽의 `reapply`다.
- `kind`는 처음 상태 효과의 종류 그대로다. 앞의 받는 쪽이 `statusId`를 바꿔도 바뀌지 않는다(바뀐 것까지 막으려면 `statusId` 조건으로).
- 받는 쪽이 여럿이면 행동 직전 이벤트 잎의 `order`가 작은 것부터다. "화상 → 푸른 화상"과 "푸른 화상 면역"을 함께 두면 바꾸는 쪽의 `order`를 작게.

### 2-3. 종류 — 버프 · 디버프

- DB 칸 `kind`: `없음`(기본) · `버프` · `디버프`. 걸기·지속·결과는 종류를 보지 않는다. 묶어 다룰 때만 쓴다.
- **세기**: `Game.StatusCount(대상, 종류)`, 조건 `상태 효과 검사`(`status` 비우고 `kind`). **가짓수**다(독 3중첩 + 약화 1중첩 = 2).
- **정화**: `Game.RemoveStatuses(대상, 종류)`, 효과 `상태 효과 풀기`(`status` 비우고 `kind`). 하나씩 통째로 푼다. 끝날 때 결과는 없고 푼 것마다 `StatusEnded`(`expired` 거짓). 돌려주는 값은 푼 가짓수.
- **거르기**: 행동 직전 이벤트의 `kind`. "디버프 면역" = `kind 일치 디버프` + `막기`. "디버프 지속 +20%" = 같은 조건 + `length` 곱하기 1.2.
- DB Block에서 상태 효과도 종류도 비우면 검증 오류다. `없음`은 어느 묶음에도 들지 않는다. 정화에 풀리면 안 되는 쿨다운·시한폭탄은 `없음`으로 둔다.

### 2-4. 지속 — 끝나는 규칙

| 방식 (`StatusDuration`) | 길이 | 끝나는 때 |
|---|---|---|
| 영구(풀 때까지) (`Permanent`, 기본) | 쓰지 않는다 | 풀 때만(끝날 때 결과 없음) |
| 이벤트 횟수 (`Events`) | 횟수(반올림, 1 이상) | 셀 이벤트를 그만큼 받은 순간, 그 이벤트를 쏜 행동 안에서 |
| 게임 시간(초) (`Seconds`) | 초 | 게임 시계가 끝 시각을 지난 프레임 끝, 행동 "상태 효과 만료" |

- **결과가 먼저다.** 같은 이벤트가 트리거와 횟수 줄이기를 둘 다 하면 결과가 돌고 횟수가 준다. "턴 끝마다 피해 1, 3턴" = 피해 세 번 뒤 끝.
- **그 이벤트를 받는 도중에 새로 건 것은 그 이벤트를 세지 않는다.** 턴 끝을 받아 도는 결과(상태 효과·패시브 효과·예약·코드)가 셀 이벤트 턴 끝인 것을 새로 걸면 다음 턴 끝부터 센다("턴 끝에 건 약화 2턴" = 다음 턴 끝과 그다음 턴 끝). 같은 행동이라도 이벤트를 쏘기 **전에** 건 것은 센다. 이미 걸린 것을 그 순간 다시 걸어 갱신만 했으면 센다.
- **지속이 다 돼서 끝나는 순서**(이벤트 횟수·게임 시간·줄이기 같음): 걸린 것을 지우고 보정을 뗀다 → 끝날 때 결과 → `StatusEnded`(`expired` 참). 끝날 때 결과 안에서는 이미 풀려 있다(`StatusStacks` 0, 보정 없음).
- **같은 순간에 끝나는 둘**: 앞의 끝날 때 결과가 뒤를 풀면 뒤는 풀린 것으로 한 번 끝난다(끝날 때 결과 없이 `expired` 거짓). 다시 걸어 갱신했으면 끝나지 않고 그만큼 남는다.
- **끝날 때 결과가 실패해도 시간 지속은 끝난다.** 만료 행동이 실패하면 상태 효과마다 저장점으로 감싼 행동("상태 효과 만료(실패 감싸기)")으로 다시 끝낸다. 실패한 결과(또는 `StatusEnded`의 반응)는 그것이 바꾼 것만 되돌리고 경고 "상태 효과 '…'(가진 쪽 id)의 끝날 때 결과가 실패해 그것이 바꾼 것만 되돌렸습니다 — (이유)"를 남긴다. 매 프레임 되풀이하지 않는다. 이벤트 횟수·줄이기로 끝날 때는 그 행동 안이라 실패하면 행동이 통째로 취소된다.
- **지속의 가진 쪽 필드**(`duration.holderField`): 셀 이벤트의 그 필드가 가진 쪽 id일 때만 센다. 비우면 받을 때마다. 유닛에 건 "2턴 기절"을 그 유닛의 턴으로 세려면 `UnitTurnEnded { unitId }`를 쏘고 필드를 `unitId`로 둔다. `TurnEnded { player }`로 거르면 하나도 세지 않는다(유닛 id ≠ 플레이어 번호).
- 셀 이벤트는 형식이 정확히 같아야 한다(상속한 형식은 따로).

### 2-5. 걸려 있는 동안

**스탯 보정** — 줄마다 `중첩 × 중첩당 값`인 Modifier를 가진 쪽에 붙인다(공식은 `Modules/Stats-Abilities.md`). 출처는 걸린 것의 id(`$status1`)라 대상마다 따로 붙고 떨어진다. 중첩이 바뀌면 다시 계산하고 풀리면 뗀다. `Game.RemoveModifiers("rage")`로는 떨어지지 않는다.

**트리거와 결과 — 가진 쪽마다 검사**

- 트리거는 상태 효과마다 한 번 등록된다. 순간마다(이벤트 받기·행동 직전 이벤트 가로채기·조건 값 바뀜) 가진 쪽 필드가 맞는 가진 쪽마다 `User`·`Picked`를 그 가진 쪽으로 두고 트리거 전체(조건 잎·이벤트 조건 포함)를 따로 검사한다. 참인 가진 쪽의 결과만 돈다.
- 그래서 가진 쪽에 따른 조건 Block은 `Context.User`를 읽는다("가진 쪽 체력 절반 이하" = `턴 끝 받기` AND 조건 Block).
- 컨텍스트: `User` = 가진 쪽, `Owner` = 상태 효과 ID, `Event` = 받은 이벤트(행동 직전 이벤트 포함), `IsIntercept`. 중첩 = `Game.StatusStacks(c.User, c.Owner)`.
- 가진 쪽 필드를 비우면 걸린 대상 모두를 검사한다. 결과 `대상에게 효과`의 대상을 비우거나 `사용자 자신`이면 가진 쪽이다.
- 트리거가 행동 직전 이벤트면 **걸려 있는 동안만 켜지는 행동 직전 이벤트**다. 한 대상의 결과가 막으면(`cancelled`) 남은 대상은 건너뛴다.
- 트리거가 **조건 충족만**이면 값이 바뀐 행동이 끝난 뒤의 평가에서 가진 쪽 하나라도 참이 되면 발동하고 그때 참인 가진 쪽만 돈다(행동 밖). 다시 발동하려면 모든 가진 쪽이 먼저 거짓이 되어야 한다. 가진 쪽마다 따로면 이벤트 받기 AND 조건으로.

**주기(`pulse`)** — 0보다 크면 걸려 있는 동안 게임 시간 그 초마다 `outcomes`를 낸다. 트리거가 없어도 된다(있으면 같은 결과 칸).

- 첫 결과는 건 뒤 한 주기 뒤다. 다시 걸어도 주기 시각은 그대로다.
- 프레임 끝(고정 틱이면 틱마다)에 행동 하나("상태 효과 주기", 개발자)로 낸다. 같은 프레임 것은 묶인다. 같은 프레임에 끝나는 시간 지속은 주기 다음에 끝난다.
- 밀렸으면 밀린 만큼 낸다(최대 8번). 그 이상은 버리고 다음 시각을 지금 + 주기로.
- 결과가 실패하면 그 프레임의 주기 행동은 취소되고 상태 효과마다 감싼 행동("상태 효과 주기(실패 감싸기)")으로 다시 낸다. 실패한 회차는 그 결과만 되돌리고 경고 "상태 효과 '…'(가진 쪽 id)의 주기 결과가 실패해 그것이 바꾼 것만 되돌렸습니다 — (이유)"를 남긴 뒤 남은 밀린 회차를 버리고 다음 시각으로. 다른 걸린 것은 그대로 돈다.
- 시간 지속이면 끝 시각 뒤의 주기는 없다("3초 동안 0.5초마다" = 6번). 결과가 그 상태 효과를 풀거나 가진 쪽을 빼면 거기서 멈춘다.
- 게임 시계를 따른다(일시정지·배속·스냅샷 되감기·고르는 동안 시간 멈춤). `Event`는 비어 있다. `[BindTo]`면 `(TriggerContext c)`.

**가진 쪽이 사라지면** — 가진 쪽을 데이터에서 뺀 행동(쓰러진 적을 빼는 피해)이 끝나기 직전, 그 행동 안에서 그 대상의 걸린 것을 모두 지운다. 끝날 때 결과도 `StatusEnded`도 없다. 그 대상의 이번 판 Modifier도 지운다(영구 Modifier는 남긴다). Undo하면 함께 돌아온다.

**패시브 효과를 끔(침묵)** — `silencesPassives`를 켠 상태 효과가 걸린 동안, 그 가진 쪽이 가진 패시브 효과는 발동·주기·가진 동안 보정이 없고 `Game.Owned`도 0이다(잉크·봉인).

- 패시브 효과의 가진 쪽 기준이다. 조각(조커·유닛)에 걸면 그 조각의 것이(빌려 쓰기 원본도 안 됨), 목록을 품은 개체(`hero.perks`의 `hero`)에 걸면 그 개체의 것이 꺼진다. `run › relics`의 가진 쪽은 `run`이라 주인공에 걸어도 유물은 안 꺼진다.
- 상태 효과 자신의 결과·액티브 효과는 끄지 않는다(액티브 효과까지는 7절 얼음).
- 풀리면 바로 다시 켜진다. 이런 상태 효과가 DB에 없으면 검사를 건너뛴다.

### 2-6. 걸린 것이 사는 곳 · 내부 id

- 걸린 것은 `$statuses`("상태 효과"), 그 보정은 `$modifiers`(출처 `$status1`). 둘 다 세션 구역이다. 처음 걸 때 키가 저절로 정의된다.
- **새 판이면 비워진다.** 시스템은 전투가 끝나는 것을 모른다. 가진 쪽이 판에 남으면(주인공·덱의 유닛) 전투 뒤에도 남는다. 전투마다 끝나야 하면 전투를 끝내는 행동에서 푼다.
- 라이브러리가 만드는 id는 `$`로 시작한다(`$mod1` · `$status1` · `$schedule1` · `$choice1`). DB ID와 겹치지 않고, 번호가 플레이어 데이터(메타)에 있어 Undo·저장·멀티에서도 같다.

### 2-7. 걸림 · 끝남 이벤트

| 이벤트(표시 이름) | 필드 | 쏘는 때 |
|---|---|---|
| `StatusApplied`("상태 효과 걸림") | `holder` · `status` · `stacks`(걸린 뒤) · `source` · `by`(이번에 건 쪽) | 처음 걸 때(보정·걸릴 때 결과 다음), 다시 걸 때. `무시`라 바뀐 것이 없을 때·막혔을 때는 안 쏜다. `holder`·`status`는 고쳐진 값 |
| `StatusEnded`("상태 효과 끝남") | `holder` · `status` · `expired` | 지속이 다 됨(`expired` 참, 끝날 때 결과 다음) · 풀어서 없앰(거짓, 정화면 푼 것마다) |

- 중첩만 줄인 풀기, 가진 쪽이 사라져 정리될 때는 쏘지 않는다.
- 행동 안에서 쏘여 로그·도전과제·트리거가 받는다("독에 걸릴 때마다 1 회복" = `상태 효과 걸림` 받기 + `status 일치 poison`).
- 화면은 연출만 이 이벤트로 한다. 아이콘 줄은 `$statuses`에서 다시 그린다(Undo·불러오기에는 이벤트가 없다).

## 3. 상태 효과 — 에디터에서

### 3-1. DB › 상태 효과

항목 · Block 조립은 AI가 DB 반영 스크립트(`[DbSeed]`)로 한다. `GameIds.Status.X`는 반영 뒤 Unity가 다시 컴파일해야 생긴다. 개발자는 통합 모니터 › DB에서 숫자·글 칸을 고친다.

| 칸 | 툴팁 | 값 |
|---|---|---|
| `kind` | 종류 | `없음`(기본) / `버프` / `디버프` |
| `silencesPassives` | 걸린 쪽의 패시브 효과를 끔 | 기본 끔 |
| `maxStacks` | 최대 중첩 | 기본 1. 0 = 제한 없음 |
| `reapply` | 다시 걸 때 | 기본 `중첩 더하고 지속 갱신` |
| `duration` › `kind` · `length` | 지속 › 방식 · 길이 | 기본 `영구(풀 때까지)` · 3 |
| `duration` › `tickEvent` · `holderField` | 셀 이벤트 · 가진 쪽 필드 | 이벤트 횟수일 때만 보인다 |
| `modifiers` | 스탯 보정 | 줄마다 `attribute`(숫자 필드 이름) · `kind`(플랫 · 퍼센트 · 독립 곱 — `Modules/Stats-Abilities.md` 4-1) · `valuePerStack` |
| `trigger` · `holderField` | 걸려 있는 동안 트리거 · 가진 쪽 필드 | 이벤트 받기 · 조건 충족 · 행동 직전 이벤트 |
| `pulse` | 주기(초) | 기본 0(없음) |
| `outcomes` | 결과 | 참인 가진 쪽마다, 주기마다. 결과 종류 전부 |
| `onApply` · `onExpire` | 걸릴 때 결과 · 끝날 때 결과 | 대상에게 효과(`선택 요구` 포함) · 플레이어 데이터 · 코딩한 결과 · 이벤트 쏘기. `User` = 가진 쪽, `Event` 없음 |
| `icon` · `hidden` | 아이콘 · 화면에 숨김 | 화면 코드만 읽는다. `icon`은 템플릿에만 있고 엔진 정의에는 없다. 아이콘 줄은 프로젝트 화면이 그린다 |

- 스탯 이름은 글자라 검증이 오타를 못 잡는다. 대상에 그 숫자 필드가 없으면 걸 때 예외로 행동이 취소된다.
- 검증 경고: "지속이 영구라 끝날 때 결과가 돌지 않습니다(…)." / "걸려 있는 동안 트리거도 주기도 없어 결과가 돌지 않습니다." / "주기가 있는데 결과가 없습니다." / "트리거가 있는데 결과가 없습니다." 보정만 하는 상태 효과·쿨다운은 트리거·주기·결과를 셋 다 비운다.
- **`[BindTo]`와 세 결과 칸**: 상태 효과 ID에 `[BindTo]`를 붙이면 코드는 `outcomes`만 대신한다. `onApply`·`onExpire`는 DB에 적은 것이 그대로 돈다. 그 둘을 코드로 쓰려면 칸에 코딩한 결과 Block(`Reward`)을 둔다.

### 3-2. 효과 · 조건 · 대상 Block

효과는 `+ 결과 추가` → `대상에게 효과` → `+ 효과 추가` → 분류 **상태 효과**. 최종 대상마다 실행한다.

| Block | 칸 | 요점 |
|---|---|---|
| 효과 `상태 효과 걸기` | `status` · `stacks`(기본 1) · `length`(0 = 정의의 길이) | 출처 = 이 효과를 가진 항목 ID(`Owner`), 건 개체 = 사용자. 중첩 = `stacks` × 효과 배율(`Power`, 반올림, 최소 1). 상태 효과의 결과에서는 배율 1 |
| 효과 `상태 효과 풀기` | `status` · `kind`(`status`가 비었을 때 그 종류 전부) · `stacks`(0 = 모두) | 끝날 때 결과 없음 |
| 효과 `상태 효과 줄이기` | `status` · `amount`(기본 1) | 다 되면 끝날 때 결과 → `StatusEnded` |
| 조건 `상태 효과 검사` | `who`(`사용자·가진 쪽` / `이벤트의 개체`) · `eventField` · `status` · `kind` · `op`(`>=` 기본 · `<=` · `>` · `<` · `==`) · `stacks`(기본 1, 종류면 가짓수) | 안 걸렸으면 0. "있을 때" `>= 1`, "없을 때" `<= 0`. 사용 조건이면 `Game.CanUse`도 안다 |
| 대상 `상태 효과로 거르기` | `status` · `kind` · `op` · `stacks` | 대상 Block(`Modules/Stats-Abilities.md` 7-6). 앞에 대상 Block이 없으면 고른 대상(패시브 효과·상태 효과면 가진 쪽) |

- `사용자·가진 쪽` = 컨텍스트의 `User`(액티브 효과면 쓰는 쪽, 상태 효과·패시브 효과의 트리거면 가진 쪽). 도전과제·가중치 표 줄처럼 사용자가 없는 곳에서는 늘 0.
- `이벤트의 개체`: "맞은 쪽이 젖어 있으면" = 이벤트 받기 `피해` AND `이벤트의 targetId의 wet >= 1`. 이벤트가 없는 순간에는 0이라 이벤트 받기와 `AND`로 묶는다.
- 쓸 수 있는 칸: 걸기·풀기·줄이기는 `대상에게 효과`(또는 `선택 요구`의 고른 것에 효과)를 고를 수 있는 칸 전부. 검사는 조건 충족을 고를 수 있는 Trigger 칸과 가중치 표 줄의 `condition`. 거르기는 대상 Block을 둘 수 있는 곳 전부(`선택 요구`의 후보·`빌려 쓰기` 포함). 행동 직전 이벤트 `상태 효과 걸기` 받기는 `Modules/Stats-Abilities.md` 5-4.

### 3-3. 통합 모니터에서

- 지금: 객체의 상세 창에 걸린 것과 걸기 · 풀기(`Statuses()` — `Modules/Hub-Board.md`). 모든 값의 `상태 효과`에도 모두 있다(가진 쪽 id · 남은 횟수 또는 끝 게임 시각). 보정은 `보정`의 '어디서'가 `$status1`인 줄.
- 기록: "결과: …"(출처 `Status`), "결과: 행동 직전 이벤트 statusId = blueBurn"·"결과: 행동 직전 이벤트 막기"(출처 `Passive`·`Status`), 경고 "상태 효과 걸기: 행동 직전 이벤트가 바꾼 대상 '…'를 찾지 못해 걸지 않았습니다.", 행동 "상태 효과 만료"·"상태 효과 주기"와 "…(실패 감싸기)", 이벤트 `상태 효과 걸림`·`끝남`.
- 이벤트를 직접 쏘면 받는 규칙만 반응한다(걸린 것은 안 바뀐다).

## 4. 상태 효과 — 코드로

### 4-1. 걸기 · 풀기 · 줄이기

```csharp
Game.ApplyStatus(enemy, GameIds.Status.Poison, stacks: 3);         // 객체 또는 id 글자
Game.ApplyStatus(enemy, GameIds.Status.Stun, length: 1);            // 이번만 1턴
Game.ApplyStatus(enemy, GameIds.Status.Poison, 2, by: hero);        // 건 개체(처치 기여)
Game.RemoveStatus(enemy, GameIds.Status.Poison, stacks: 1);         // 1중첩만. 생략하면 통째로
Game.ShortenStatus(hero, GameIds.Status.FireballCd, 1);             // 쿨다운 −1
int cleansed = Game.RemoveStatuses(hero, StatusKind.Debuff);        // 정화. 푼 가짓수
if (Game.ApplyStatus(hero, GameIds.Status.Poison) == null) { /* 막혔다(면역) */ }
```

| 멤버 | 뜻 |
|---|---|
| `ActiveStatus ApplyStatus(object target, string statusId, int stacks = 1, string source = null, double? length = null, object by = null)` | 걸린 것(새것 또는 있던 것). 막혔거나 바꾼 대상을 못 찾으면 `null`. `stacks` < 1이면 1 |
| `bool RemoveStatus(object target, string statusId, int stacks = 0)` | 안 걸렸으면 `false` |
| `bool ShortenStatus(object target, string statusId, double amount)` | 영구·안 걸림·`amount` ≤ 0이면 `false` |
| `int RemoveStatuses(object target, StatusKind kind)` | 그 종류(`Buff`·`Debuff`)를 모두 통째로 |

- `source`는 다시 걸어도 처음 값, `by`는 마지막에 건 쪽. "독으로 쓰러뜨린 쪽"은 `by`로 본다.
- 예외(행동 취소): "[MomoiProject] 없는 상태 효과 'poisn'입니다." / "[MomoiProject] 상태 효과를 걸 대상의 id가 없습니다." / "[MomoiProject] 행동 직전 이벤트가 바꾼 상태 효과 'bluBurn'가 없습니다."

### 4-2. 읽기

| 멤버 | 뜻 |
|---|---|
| `int StatusStacks(target, statusId)` · `bool HasStatus(target, statusId)` | 중첩(없으면 0) · 걸려 있나 |
| `int StatusCount(target, StatusKind kind)` | 그 종류의 가짓수 |
| `IReadOnlyList<ActiveStatus> Statuses(target)` | 걸린 것 전부(새 목록) |

| `ActiveStatus` 필드 | 뜻 |
|---|---|
| `id` · `status` · `target` · `stacks` | `$status1`(보정 출처) · 상태 효과 ID · 가진 쪽 id · 중첩 |
| `remaining` | 이벤트: 남은 횟수 / 시간: 끝 게임 시각(남은 초 = `remaining − session.Clock.Time`) / 영구: 0 |
| `source` · `by` | 출처 · 마지막에 건 개체 id |
| `nextPulse` · `pulse` · `maxStacks` | 다음 주기 시각(없으면 0) · 바뀐 주기(0 = 정의) · 최대 중첩 |

- 아이콘·숨김은 DB 항목에서 ID로 찾는다: `GameDatabase.Load().All<StatusData>().ToDictionary(s => s.Id)`(한 번만). DB 없이 정의만 있으면 `session.Statuses.Find(id).Hidden`.
- **행동 못 함(기절·빙결·수면)** — 엔진에 그 칸은 없고 상태 효과 ID로 거르지도 않는다(새 기절류를 더할 때 코드를 고치지 않게). 템플릿 사본에 칸을 더하고 메인 룰이 읽는다:

```csharp
// Rules/Elements/StatusData.cs(템플릿 사본)
[FieldLabel("행동 못 함"), Tooltip("켜면 걸린 쪽은 자기 차례에 행동하지 못합니다(기절·빙결·수면)")] public bool stopsActing;

// Rules/Rules.cs — 메인 룰이 차례마다 부른다
public static bool CanAct(GameApi game, object unit)
{
    foreach (var s in game.Statuses(unit))
        if (game.Entry<StatusData>(s.status)?.stopsActing == true) return false;
    return true;
}
```

규칙 테스트는 세션을 직접 만들므로 `session.Entries`에 그 `StatusData` 항목을 넣어야 `Game.Entry`가 찾는다.

### 4-3. 결과를 코드로 — `[BindTo(상태 효과 ID)]`

```csharp
[BindTo(GameIds.Status.Poison)]                       // 트리거가 이벤트 받기 → 첫 매개변수가 그 이벤트
static void Poison(TurnEnded e, TriggerContext c)
{
    var holder = (Fighter)c.User;
    Rules.Damage(c.Game, null, holder, c.Game.StatusStacks(holder, c.Owner));
}

[BindTo(GameIds.Status.Shield)]                       // 트리거가 행동 직전 이벤트 → 첫 매개변수가 그것
static void Shield(DamageIntent i, TriggerContext c) => i.amount /= 2;
```

- `outcomes`만 대신한다. 참인 가진 쪽마다 한 번 불린다. 조건 충족만의 트리거와 주기는 `(TriggerContext c)`만 받는다.
- 가진 쪽 조건은 트리거의 조건 Block(`SimpleCondition`의 `Check()`에서 `Context?.User`)으로 두면 DB에서 보인다. 코드 안에서 `return`으로 걸러도 된다.

### 4-4. 정의 — `StatusDefinition` · `session.Statuses`

게임에서는 런타임(`GBibleRuntime`)이 등록한다. 서버·테스트처럼 세션을 직접 만들면 같은 줄을 부른다(DB 없이 `new StatusDefinition { … }`로 만들어 `Define`해도 된다).

```csharp
foreach (var status in GameDatabase.Load().Entries.OfType<IStatusData>()) session.Statuses.Define(status.ToDefinition());
```

| `StatusDefinition` | DB 칸 |
|---|---|
| `Id` · `DisplayName` | 항목 ID |
| `MaxStacks`(코드 기본 0) · `Reapply`(코드 기본 `AddStacks`) | `maxStacks` · `reapply` |
| `Duration` · `Length` · `TickEvent`(형식의 전체 이름) · `TickHolderField` | `duration` › `kind` · `length` · `tickEvent` · `holderField` |
| `Modifiers`(`StatusModifier`: `attribute` · `kind` · `valuePerStack`) | `modifiers` |
| `When` · `HolderField` · `Pulse` | `trigger` · `holderField` · `pulse` |
| `Outcomes` · `OnApply` · `OnExpire` | `outcomes` · `onApply` · `onExpire` |
| `Hidden` · `Kind`(코드 기본 `None`) · `Silences` | `hidden` · `kind` · `silencesPassives` |

- 코드 정의의 기본값은 DB와 다르다(DB는 최대 중첩 1, `중첩 더하고 지속 갱신`). 코드로 만들 때는 두 값을 적는다.
- `ToDefinition()`은 그 ID에 `[BindTo]`가 있으면 `Outcomes`를 그 코드로 바꾼다(`BoundOutcomes.Has(Id) ? BoundOutcomes.Create(Id) : outcomes`).
- `session.Statuses`(`StatusSystem`): `Define`(같은 ID면 바꾼다, 트리거도 이때 등록) · `Find` · `Definitions` · `Apply`·`Remove`·`Shorten`·`Stacks`·`Of`·`CountOfKind`·`RemoveKind`(= `Game`의 같은 함수) · `Silences(target)` · `Key`(`"$statuses"`).

### 4-5. Block 형식 · 행동 직전 이벤트 · 이벤트

- Block 형식: `ApplyStatusEffect`(`status` · `stacks` · `length`) · `RemoveStatusEffect`(`status` · `kind` · `stacks`) · `ShortenStatusEffect`(`status` · `amount`) · `StatusCondition`(`who` = `StatusSubject.User`·`EventField` · `eventField` · `status` · `kind` · `op` = `CompareOp` · `stacks`) · `StatusFilterTarget`(`status` · `kind` · `op` · `stacks`).
- DB 없이 행동 직전 이벤트 받기를 만들 때: `InterceptTrigger { intentType = typeof(StatusIntent).FullName, filter = new FieldFilter { … } }` + `ModifyIntentOutcome { path = "statusId", op = IntentOp.Set, value = "blueBurn" }`.
- 계산이 드는 행동 직전 이벤트: `[BindTo(GameIds.Passive.Cruelty)] static void Cruelty(StatusIntent i, TriggerContext c) { if (i.kind == StatusKind.Debuff) i.stacks += 1; }`
- 라이브러리 행동: `StatusExpireRun`("상태 효과 만료") · `StatusPulseRun`("상태 효과 주기") · `ScheduledRun`("예약 실행"). 도우미: `ActionReferences.Detach(action)`(대상 필드를 id만 든 객체로) · `ActionReferences.CanResolve(action, game)`(대상이 지금 다 있나).

## 5. 예약

### 5-1. 동작 규칙

- `Game.ScheduleAfter(초, 행동)`: 게임 시간으로 그만큼 지난 뒤의 **프레임 끝**(고정 틱이면 그 틱)에 행동 하나("예약 실행", 개발자)로 실행한다. 같은 프레임 여럿은 시각 순서.
- `Game.ScheduleOn<이벤트>(횟수, 행동)`: 그 이벤트를 그만큼 받은 **순간에, 그 이벤트를 쏜 행동 안에서** 실행한다. 그 행동과 함께 Undo된다. 이벤트 형식은 정확히 같아야 한다.
- **넘긴 행동은 맡긴다.** 대상 필드(id가 있는 객체)는 id만 저장하고 실행 직전에 지금 객체로 다시 찾는다. 넘긴 객체는 다시 쓰지 않는다. 행동 클래스는 `[Serializable]`.
- **대상이 그때 없으면** 실행하지 않고 지운다("대상이 없어 예약을 실행하지 않았습니다: (행동)"). 정상 동작이다.
- **실패하면** 다시 시도하지 않고 지운다. 시간 예약: 경고 "예약 실행이 실패해 지웁니다: (행동) — (이유)". 이벤트 예약: 그 예약이 바꾼 것만 되돌리고 경고 "예약 실행이 실패해 그 예약이 바꾼 것만 되돌렸습니다: (행동) — (이유)". 이벤트를 쏜 행동은 계속되고 다른 변경은 남는다. 되돌린 변경은 Undo 기록에서도 빠지고, 그 예약이 쏜 이벤트는 연출에 가지 않고 멀티에서 보내지 않는다(`EventBus.Retracted`).
- **저장**: `$schedule`(세션, "예약"), `permanent: true`면 `$schedule.meta`(메타, "영구 예약"). 멀티에서 두 키는 서버만 안다. 화면에 보여야 하면 상태 효과 등 플레이어 데이터로.
- **예약은 판 동안 남는다.** 횟수가 차지 않으면 다음 전투로 넘어간다. 전투마다 끝나야 하면 전투를 끝내는 행동에서 `Game.CancelSchedules(출처)`.
- **시각은 게임 시계**(`session.Clock.Time`)다. 게임을 켤 때 0, 판을 불러오면 그 판의 시각이라 판을 넘는 시각은 없다. 그래서 **영구 예약은 이벤트 예약만** 된다. `ScheduleAfter`에 `permanent: true`면 `InvalidOperationException`("[MomoiProject] 영구 예약은 이벤트 예약(ScheduleOn)만 쓸 수 있습니다(…).")으로 행동이 취소된다.
- 시간 예약은 일시정지·배속을 따르고 스냅샷 되감기로 돌아간다.

### 5-2. API

```csharp
[Serializable, BlockInfo("지연 피해")]
public class DelayedHit : GameAction
{
    public Fighter target;      // 맡길 때 id만 남고 실행 직전에 다시 찾는다
    public int amount;
    protected override void Run() => Rules.Damage(Game, null, target, amount);
}

[BindTo(GameIds.Instance.CursedArrow)]    // "2턴 뒤 그 적에게 15"
static void CursedArrow(TriggerContext c)
{
    foreach (var enemy in c.Picked.OfType<Fighter>())
        c.Game.ScheduleOn<TurnEnded>(2, new DelayedHit { target = enemy, amount = 15 }, source: c.Owner);
}
```

| 멤버 | 뜻 |
|---|---|
| `string ScheduleAfter(double seconds, GameAction action, string source = null, bool permanent = false)` | `seconds`초 뒤(음수면 0). 예약 id(`$schedule1` …) |
| `string ScheduleOn<TEvent>(int count, GameAction action, string source = null, bool permanent = false)` | `count`번(1 미만이면 1) 받은 순간 |
| `bool CancelSchedule(string id)` · `int CancelSchedules(string source)` | 하나 · 그 출처 모두(지운 개수) |

- `source`는 한꺼번에 지울 글자(보통 건 항목 ID). `action`이 `null`이면 `ArgumentNullException`.
- `session.Schedules`(`ScheduleSystem`): `After` · `On(Type eventType, …)`(형식을 실행 중에 정할 때) · `Cancel` · `CancelBySource` · `All`(세션·메타) · `SessionKey`(`"$schedule"`) · `MetaKey`(`"$schedule.meta"`).
- `ScheduledAction`: `id` · `source` · `at`(시간 예약의 실행 시각, 아니면 -1) · `eventType` · `remaining` · `action`. "2턴 뒤 폭발" 표시는 `All`에서 `source`로 찾아 `remaining`을 읽는다(혼자 하기만).

## 6. 선택 대기

### 6-1. 동작 규칙

```
행동(카드 내기)
  └ Game.Ask(안내 글, 후보, 이어서 할 행동) — $choices(또는 $choices:번호)에 넣고 ChoiceRequested. 다음 줄은 바로 실행
  행동이 끝난다                                                   ─ Undo 한 단위
화면이 Game.Choice를 그린다. 기다리는 동안(Game.IsWaiting) 다른 입력을 막는다
플레이어가 고른다 → Game.Answer(선택 id, 고른 것들)
  └ 행동 ChoiceAnswer: 개수·후보 검사 → [Chosen] 필드에 고른 것 → 이어서 할 행동 실행   ─ Undo 한 단위
```

- **행동은 멈추지 않는다.** `Ask` 다음 줄은 고르기 전에 실행된다.
- 이어서 할 행동은 예약처럼 맡긴다(대상 필드는 id만, 실행할 때 다시 찾는다). 다른 필드(수치·원본 ID)는 요구할 때 채워 둔다.
- **답이 틀리면 아무것도 바뀌지 않는다.** 개수가 최소~최대 밖·후보가 아님·같은 것 두 번·이어서 할 행동의 실패 — 답하기가 실패하고 선택은 그대로 기다린다.
- **후보가 없으면 기다리지 않고** 바로 이어서 할 행동을 실행한다(고른 것 없음).
- **개수**: 최소는 후보 수까지로 줄어든다. 최대는 후보 수를 넘지 않고, 0 이하면 후보 수다. 최소 0이면 고르지 않고 답할 수 있다(건너뛰기).
- 후보는 id로 구별한다(같은 id는 하나만). 여러 선택은 먼저 요구한 것부터다.
- 이어서 할 행동 안에서 `Game.Ask`를 또 부르면 이어 고르기다.
- **Undo**: 답하기를 Undo하면 다시 기다린다. 요구한 행동까지 Undo하면 선택도 사라진다. 기다리는 중의 Undo 버튼은 막지 않아도 된다.
- **다른 입력을 막는 것은 화면의 일이다.** 시스템은 다른 행동을 막지 않는다. 화면 설정의 '고르기 화면'은 선택이 생기면 저절로 뜨고, `OnClick(…, () => 행동)`·`GameScreens.Do`는 기다리는 동안 행동을 보내지 않는다. `Game.Do`를 직접 부르는 입력(월드 클릭)은 먼저 `if (Game.IsWaiting) return;`.
- **멀티 — 답할 플레이어**(`player`, 번호 글자): 정해진 선택은 그 사람의 키 `$choices:번호`에만 두고 보낸다. 다른 사람이 답하면 서버가 "다른 플레이어에게 온 선택입니다."로 막는다. `player`를 생략하면 멀티에서는 **그 행동을 한 플레이어**에게 묻는다(DB 결과 `선택 요구`·`가중치 표에서 고르기`도). 누구나 답하게 하려면 `player: ""`(키 `$choices`). 혼자 하기는 생략해도 `$choices`.
- `Game.Choice`·`Game.IsWaiting`(그래서 `GameView.Busy`도)은 **이 프로그램이 답할 선택만** 본다(멀티면 모두에게 온 것과 내 번호에게 온 것). 남이 고르는 동안 내 입력은 막히지 않는다. `Game.Choices`는 이 세션에 보이는 전부다.

### 6-2. `Game.Ask` · `[Chosen]`

```csharp
// 카드 '정리': 2장 뽑고 핸드에서 1장 버린다
[BindTo(GameIds.Instance.Survey)]
static void Survey(TriggerContext c)
{
    var game = c.Game;
    game.Do(new DrawCards { count = 2 });
    game.Ask("choice.discard", game.Data().Run.battle.hand, new DiscardChosen(), min: 1, max: 1, source: c.Owner,
        label: o => Rules.CardData(game, Rules.CardOf(game, (string)o).card)?.title);   // 덱 카드 id에는 이름 키가 없다
    // 여기 아래는 고르기 전에 실행된다
}

[Serializable, BlockInfo("고른 카드 버리기")]
public class DiscardChosen : GameAction
{
    [Chosen] public List<DeckCard> cards = new List<DeckCard>();   // id 글자 후보도 객체로 찾아 넣는다
    protected override void Run()
    {
        var battle = Game.Data().Run.battle ?? throw new InvalidOperationException("전투 중이 아닙니다.");
        foreach (var card in cards) { battle.hand.Remove(card.id); battle.discard.Add(card.id); }
    }
}
```

| 멤버 | 뜻 |
|---|---|
| `string Ask(string prompt, IEnumerable<object> candidates, GameAction then, int min = 1, int max = 1, string source = null, string player = null, Func<object, string> label = null)` | 후보 = `id`가 있는 객체 또는 id 글자. `label`이 없거나 `null`이면 텍스트 `<id>.name`(없으면 id) |
| `string Ask(string prompt, IEnumerable<ChoiceCandidate> options, GameAction then, int min = 1, int max = 1, string source = null, string player = null)` | 글 선택지(`new ChoiceCandidate("attack", "공격")`) |

- 돌려주는 값은 선택 id(`$choice1` …). 후보가 없어 바로 이어 갔으면 `null`.
- `prompt`는 텍스트 키 또는 글이다. 플레이어에게 보이므로 키로 쓴다. 키가 없으면 적은 글 그대로, 비우면 "고르기".
- `source`는 요구한 항목 ID(기록·다시 뽑기 구별용).
- 예외: "[MomoiProject] 이어서 할 행동 'X'에 고른 것을 받을 [Chosen] 필드가 없습니다." / "[MomoiProject] Unit에 string id 필드가 없어 개체로 찾거나 가리킬 수 없습니다."(후보 형식에 `id` 없음).

| `[Chosen]` 필드 형식 | 들어오는 것 |
|---|---|
| `string` | 고른 id 하나(안 골랐으면 `null`) |
| `id`가 있는 클래스(추상 부모 `Unit`도) | 고른 객체 하나. 답하는 순간 id로 지금 데이터에서 찾는다 |
| 위의 `List<…>` · 배열 | 여럿(고른 순서) |

- 한 행동에 하나만 둔다(처음 것만 쓴다). 다른 형식이면 예외 "…[Chosen] 필드는 string, id가 있는 클래스, 그 리스트·배열이어야 합니다.".
- 객체 칸은 답하는 순간 다시 찾아, 그 사이 사라졌으면 "대상이 이미 없습니다."(`momoi.fail.targetGone`)로 답하기가 실패한다. 사라질 수 있는 후보는 `string` 칸으로 받고 이어서 할 행동에서 `Game.Find`로 확인한다.
- 글 선택지·DB 원본 ID 후보는 `string` 칸으로 받는다. 카드 보상 3개 중 1개 = `pool.Select(id => new ChoiceCandidate(id))`, `min: 0` + `[Chosen] public string card;`(건너뛰면 `null`).

### 6-3. 답하기 · 읽기 · 다시 뽑기

| 멤버 | 뜻 |
|---|---|
| `PendingChoice Choice` · `bool IsWaiting` | 이 프로그램이 답할 맨 앞 선택(없으면 `null`) · 있나 |
| `IReadOnlyList<PendingChoice> Choices` | 보이는 선택 전부(요구한 순서) |
| `ActionRecord Answer(string choiceId, IEnumerable<object> picked)` · `Answer(choiceId, params object[] picked)` | 답한다(행동 밖). 객체 또는 id 글자. 행동 `ChoiceAnswer` 하나 |
| `bool CancelChoice(string choiceId)` | 답 없이 지운다(이어서 할 행동은 안 돈다) |
| `bool RerollChoice(string choiceId)` | 표로 만든 선택의 후보를 새로 뽑는다 |

답하기가 실패하면 `GameFailure`(`InvalidOperationException` 상속, 플레이어용 — 텍스트 키가 있으면 번역된 글)가 `Answer`를 부른 쪽으로 온다. 화면은 메시지를 보이고 다시 고르게 한다.

| 경우 | 기본 문장 | `FailureKeys` |
|---|---|---|
| 개수(최소 = 최대) | "{count}개를 골라야 합니다(고른 것 {picked}개)." | `ChooseExactly` |
| 개수(범위) | "{min}~{max}개를 골라야 합니다(고른 것 {picked}개)." | `ChooseBetween` |
| 후보가 아님 | "{item}은(는) 고를 수 있는 후보가 아닙니다." | `NotACandidate` |
| 두 번 고름 | "같은 것을 두 번 골랐습니다." | `ChosenTwice` |
| 이미 답했거나 취소됨 | "이미 답했거나 취소된 선택입니다." | `ChoiceGone` |
| 다른 플레이어의 선택(멀티 서버) | "다른 플레이어에게 온 선택입니다." | `NotYourChoice` |

**다시 뽑기**

- `Game.RerollChoice`는 결과 `가중치 표에서 고르기`로 만든 선택(`table`이 있다)만 된다(`Modules/Progress-Balance.md` — 비용을 내는 행동 `RerollReward`도 거기). 같은 선택 id·안내 글·이어서 할 행동 그대로 후보만 바뀌고 `ChoiceRequested`를 같은 id로 다시 쏜다. 후보 수는 처음 요구할 때의 값이고(그 사이 `countBonus`가 바뀌어도 그대로), 최소·최대는 처음 값(`wantMin`·`wantMax`)을 새 후보 수에 맞춘다. 그 표의 난수 흐름을 이어 쓴다.
- 비용·남은 횟수는 보지 않는다 — 부르는 행동이 `Game.Pay`로 낸다. `false`(표로 만든 선택이 아님 · 이미 답함 · 모두 꽝 — 후보는 그대로)면 `throw Game.Fail(…)`로 행동을 실패시켜 낸 비용을 되돌린다.
- **코드 풀로 `Game.Ask`한 선택**(레벨업 셋 중 하나)은 그 행동이 `Game.CancelChoice` 뒤 처음과 같은 규칙 함수로 다시 `Game.Ask`한다(새 선택 id, 새 `ChoiceRequested`). 그래서 처음 묻는 일을 규칙 함수 하나에 둔다. Undo하면 원래 선택이 다시 기다린다.
- 코드로 표에서 뽑아 `Ask`한 선택은 `session.Choices.MarkTable(id, table, count, unique, wantMin = -1, wantMax = -1)`을 부르면 `RerollChoice`가 된다.

```csharp
// RerollReward: Game.Pay(…"rerolls", 1…) 뒤 RerollChoice(choice)가 false면 throw Game.Fail(…)
// RerollLevelUp(코드 풀): RerollChoice 대신 CancelChoice(choice) 실패면 Fail, 성공하면 LevelUpRules.Offer(Game)
// 고르기 화면의 '다시 뽑기' 버튼: 다시 뽑을 수 있을 때만 보이고, 선택을 기다리는 동안에도 보낸다
GameAction Reroll(PendingChoice choice) =>
    Game.Data().Run.rerolls <= 0 ? null
    : !string.IsNullOrEmpty(choice.table) ? new RerollReward { choice = choice.id }      // 표로 만든 선택
    : choice.source == "levelUp" ? new RerollLevelUp { choice = choice.id }             // 코드 풀(Ask의 source)
    : null;
OnClick("reroll", () => GameScreens.Do(() => Reroll(Game.Choice), whileChoosing: true));
```

직접 만든 창의 다시 뽑기 버튼은 `GameScreens.Do(() => 행동, whileChoosing: true)`로 보낸다(보통의 `OnClick`·`GameScreens.Do`는 기다리는 동안 보내지 않는다 — 6-1).

### 6-4. 형식

- `PendingChoice`: `id` · `prompt` · `player`(비우면 누구나) · `source` · `options`(`List<ChoiceCandidate>`) · `min`·`max`(맞춘 값) · `then` · `table`·`count`·`unique`(표로 만든 선택) · `wantMin`·`wantMax`(처음 값).
- `ChoiceCandidate { id, label, detail }`: `label`을 비우면 **보여 줄 때** 그때 언어로 `<id>.name`(없으면 id)을 읽는다(언어를 바꾼 뒤·불러온 뒤·서버에서도 보는 쪽 언어). `detail`을 비우면 `<id>.desc`(있을 때만). 후보마다 다른 설명(레벨업 "단검 Lv3: 투사체 +1")은 키로: `new ChoiceCandidate("dagger", null, "dagger.lv3.desc")` — 글 선택지 형태로만 된다. 화면 글은 `option.DisplayText()`·`option.DetailText()`.
- `ChoiceRequested`(`[GameEvent("선택 요구")]`: `choice` · `prompt` · `player`): 요구한 순간(요구한 행동이 실패하면 안 옴)과 다시 뽑기 때 온다. 답하기 Undo·판 불러오기로 다시 기다릴 때는 안 온다. **그래서 창을 여닫거나 그리는 신호로 쓰지 않는다.** 창은 데이터(`Game.IsWaiting`·`Game.Choice`)로 연다. 이 이벤트는 연출·소리·다른 규칙만 받는다.
- `ChoiceAnswer`(`choice` · `picked`): 공개 행동 "선택: card3"("선택: 고르지 않음"). 멀티에서는 서버로 간다.
- `session.Choices`(`ChoiceSystem`): `Ask` · `Current` · `All` · `Cancel` · `Reroll` · `MarkTable` · `Key`(`"$choices"`) · `KeyFor(player)`(`"$choices:번호"`) · `IsChoiceKey(key)`.

### 6-5. 결과 `선택 요구`(DB) · `ChoiceOutcome`

`+ 결과 추가` → 그룹 **결과** → `선택 요구`. `대상에게 효과`를 고를 수 있는 칸이면 나온다(`OutcomeKinds.Targeted`). 코드 형식은 `ChoiceOutcome`(같은 필드). 이어서 할 행동은 라이브러리의 `ChoiceEffectsRun`("고른 것에 효과", 개발자)이다.

| 칸 | 툴팁 | 값 |
|---|---|---|
| `prompt` | 안내 글 | 플레이어에게 보일 글 |
| `candidates` | 후보 | 대상 Block 목록. 고른 대상에서 출발해 위에서부터 거른다. 비우면 고른 대상 그대로 |
| `min` · `max` | 최소 · 최대 개수 | 기본 1 · 1 |
| `effects` | 고른 것에 효과 | 고른 것마다 모든 효과(대상 형식이 다르면 건너뛴다) |
| `then` | 고른 뒤 결과 | 효과 다음에 한 번. 안에 `선택 요구`를 또 넣으면 이어 고르기 |

- 후보는 `id`가 있는 객체만이다. DB 원본 ID에서 고르기는 결과 `가중치 표에서 고르기`(`Modules/Progress-Balance.md`)다.
- 사용자·`Owner`는 요구한 순간 그대로 이어진다(id로 다시 찾으므로 id 없는 사용자는 안 이어진다). 고른 뒤 결과의 `Picked`는 고른 것들. 받은 이벤트는 안 이어진다.
- 효과·결과는 요구한 순간의 **사본**이 선택과 함께 저장된다. 그 사이 DB를 고쳐도 기다리는 선택은 그대로다.
- 후보가 없으면 효과 없이 고른 뒤 결과만 돈다.
- 유물·상태 효과처럼 사용이 아닌 곳은 고른 대상이 없으니 후보 칸에 대상 Block(`모든 적` 등)을 둔다.
- 요약 `{후보}에서 {개수} 고르기: {효과}`. 검증 경고 "선택 요구: 고른 뒤 할 일(효과·결과)이 없습니다."

### 6-6. 화면 쪽 · 통합 모니터

- **고르기 화면**은 프로젝트가 만들어 DB › 화면 설정 '고르기 화면'에 넣는다. `Game.IsWaiting`을 보고 저절로 열리고 닫힌다(Undo · 불러오기 뒤에도). 층은 `팝업`, '뒤로(Esc)로 닫기'는 끈다(켜 두면 Esc로 닫혀도 선택이 남아 다음 프레임에 다시 열린다). 실시간 게임이면 '열린 동안 게임 시간 멈춤'을 켠다(연출도 함께 멈추므로 턴제는 끈다).
- **그리는 법**: `Watch` = `ChoiceSystem.Key`와 `ChoiceSystem.KeyFor(내 번호)`, `Draw`는 `Game.Choice`에서 — 안내 글 `prompt`(텍스트 키면 번역), 후보마다 이름 `DisplayText()`와 설명 `DetailText()`(후보의 `detail` → 없으면 텍스트 `<id>.desc`).
- **답하는 법**: 하나만 고르면(`max` 1) 누르는 즉시, 여럿이면 `min`~`max`개를 고른 뒤 확인, `min`이 0이면 건너뛰기(빈 목록으로 답한다). `try { Game.Answer(choice.id, 고른 것들); } catch (GameFailure f) { GameScreens.ShowFailure(f.Message); }`. 고르는 중 표시는 화면 상태(플레이어 데이터에 두지 않는다)이고, 선택 id나 후보가 바뀌면 지운다.
- 기다리는 동안 핸드를 흐리게: HUD의 `Watch`에 `ChoiceSystem.Key`를 더하고 `Draw`에서 `Q("hand").SetEnabled(!Game.IsWaiting)`.
- 판 안의 개체(덱 카드 `card3`)는 이름 키가 없어 id가 보인다. 코드 `Game.Ask`면 `label`, DB `선택 요구`면 고르기 화면이 그 개체의 이름을 찾아 그린다.
- 통합 모니터 › 명령의 맨 위에 기다리는 선택이 나온다. 후보를 골라 답한다(= `Game.Answer`). 게임 화면 없이도 시험한다. 기록에 "선택: card3"으로 남고 Undo된다.
- 예약은 통합 모니터 › 지금 › 모든 값의 `예약` · `영구 예약`에 보인다.

## 7. 상황별

카드 던전 형식이다(`Fighter { id, hp, maxHp, block }`, `TurnEnded`·`TurnStarted`, `DamageIntent { sourceId, targetId, amount, cancelled }`. `EndTurn`은 턴 끝 → 적 공격 → 뽑기 → 턴 시작 순, `WinBattle`도 턴 끝을 쏜다).

| 기획 | DB 조립 | 짚을 것 |
|---|---|---|
| 독: 턴 끝마다 중첩만큼, 3턴 | `maxStacks` 0, `중첩 더하고 지속 갱신`, 이벤트 횟수 3·`턴 끝`, 트리거 `턴 끝 받기`(가진 쪽 필드 비움), 결과 `[BindTo]`(4-3) 또는 `StackDamage`(아래) | 마지막 턴 끝에도 피해(결과가 먼저) |
| 보호막: 내가 받는 피해 반감, 3턴 | `maxStacks` 1, `지속 갱신`, 이벤트 횟수 3·**`턴 시작`**, 트리거 행동 직전 이벤트 `피해`, `holderField` `targetId`, 고치기 `amount` 곱하기 0.5 | 턴 끝으로 세면 세 번째 적 공격 전에 끝난다. 정수는 곱한 뒤 반올림 |
| 이번 턴 비용 0 | `maxStacks` 1, `지속 갱신`, 이벤트 횟수 1·`턴 끝`, 트리거 행동 직전 이벤트 `비용 지불` + 조건 `key 일치 run` AND `path 일치 battle.energy`, 결과 `막기` | 카드를 내는 행동이 `Game.Pay`로 내야 한다. 내는 쪽이 여럿이면 `Game.Pay(…, user: hero)` + `holderField` `userId`. 미리보기는 `Game.CanDo`(`Game.CanPay`는 행동 직전 이벤트 전 값) |
| 핸드에서 1장 골라 이번 턴 비용 0 | 상태 효과 `free`(이벤트 횟수 1·`턴 끝`) + 카드 결과 `선택 요구`(후보 `핸드`, 효과 `상태 효과 걸기` `free`) | 코드는 대상 Block `HandCards`와 `PlayCard`의 `var cost = Game.HasStatus(card, GameIds.Status.Free) ? 0 : data.cost;` |
| 쿨다운 3턴 · 쿨다운 −1 | `fireballCd`: `maxStacks` 1, `지속 갱신`, 이벤트 횟수 3·`턴 끝`, `hidden`, 종류 `없음`. 액티브 효과 `trigger` = `사용` AND `상태 효과 검사`(`fireballCd` `<=` 0), 결과에 자기에게 걸기. 재충전 = `상태 효과 줄이기` 1 | 사용자마다 따로. `Game.CanUse`가 알고 `why` = `failText`. 남은 턴 = `cd.remaining`. 필드·턴마다 줄이는 코드가 필요 없다 |
| 스킬이 많은 쿨다운 | 공용 `skillCd` + 액티브 효과 클래스에 칸 `cooldown`(프로젝트 변경, 보고). `Game.ApplyStatus(skill, GameIds.Status.SkillCd, length: Game.Entry<AbilityData>(skill.ability).cooldown)` | 걸린 것은 대상마다 하나라 **스킬 객체**(`hero.skills[]`, 고유 `id`)에 건다. 사용자도 스킬 객체(`Game.Use(skill.ability, skill, …)`) |
| 화상 → 푸른 화상 · 독 ×2 · 디버프 지속 +20% · 화상 최대 중첩 +2·틱 +50% | 패시브 효과(`run › relics`): `상태 효과 걸기` 받기 + 조건(`statusId 일치 burn` / `kind 일치 디버프`), 고치기 `statusId` 값으로 바꾸기 `blueBurn` / `stacks` 곱하기 2 / `length` 곱하기 1.2 / `maxStacks` 더하기 2 + `pulse` 곱하기 0.6667 | 바꾼 것의 길이는 푸른 화상 것. 적에게만이면 `AND targetId 아님 hero`. 독 3중첩·3번 → 6중첩·3.6 → 4번. 영구는 길이가 없다 |
| 면역 | 유물: 받기 + `statusId 일치 poison` AND `targetId 일치 hero`, `막기`. 상태 효과 '가호'(버프): 같은 받기 + `kind 일치 디버프`, `holderField` `targetId`, `막기` | 막혀도 같은 `대상에게 효과`의 다른 효과는 들어간다. 유물의 가진 쪽 `run`은 id가 없어 조건으로 고정. 이미 걸린 디버프는 `onApply`에서 푼다 |
| 잉크 · 버섯 | 둘 다 디버프, `maxStacks` 0, `중첩 더하기`, **영구**. 잉크: `silencesPassives` + `턴 끝 받기` → `상태 효과 풀기`(`ink` 1). 버섯: `턴 끝 받기` → `중첩만큼 피해` → `상태 효과 풀기`(`shroom` 1) | 효과는 위에서부터라 마지막 턴에도 1 피해. 액티브 효과까지 막는 "얼음"은 둘로: `snow`(행동 직전 이벤트 `사용` 받기 + `holderField` `userId` + `막기`) + 숨긴 `snowTick`(턴 끝에 둘 다 1씩 풀기). 또는 사용 조건 `상태 효과 검사`(`snow` `<=` 0)면 하나로 |

```csharp
// 상태 효과의 결과에서만 뜻이 있는 효과 Block(Owner = 상태 효과 ID)
[Serializable, BlockInfo("중첩만큼 피해", Category = "상태 효과")]
public class StackDamage : Effect<Fighter>
{
    public int perStack = 1;
    protected override void Apply(Fighter target) =>
        Rules.Damage(Game, null, target, perStack * Game.StatusStacks(target, Use.Context.Owner));
    public override string Describe() => $"중첩 × {perStack} 피해";
}
```

**상태 아이콘 줄**(HUD): `Watch`에 `StatusSystem.Key`를 더하고, `Draw`에서 `Game.Statuses(hero)`를 돌며 ID로 찾은 `StatusData`가 `hidden`이면 건너뛰고 `icon`과 중첩(1보다 클 때)을 그린다. 반짝임은 `OnOpen`에서 `Own(GBibleRuntime.Session.Events.SubscribeAfterAction<StatusApplied>(…))`. 이름·설명은 `<ID>.name`·`<ID>.desc`.

## 8. 주의할 점

본문에 적은 동작이 그대로 증상이 된다. 증상 → 볼 곳:

- 지속이 하나 어긋난다(마지막 턴에도 피해 · 건 턴은 세지 않음 · 세 번째 적 공격 전에 끝남) → 2-4, 7절 보호막.
- 끝날 때 결과가 안 돈다(풀었다 · 영구 · 가진 쪽이 먼저 사라졌다) · `StatusEnded`가 안 온다 → 2-1 · 2-5 · 2-7.
- 결과가 Undo되지 않는다 · 다시 참이 돼도 안 돈다 → 조건 충족만의 트리거다(2-5). 이벤트 받기 AND 조건으로.
- 안 걸린다(`null`) · 다른 것이 걸린다 · 길이가 다르다 → 행동 직전 이벤트 `상태 효과 걸기`를 받는 쪽이 고쳤다(2-2). 기록에서 찾는다(3-3).
- 전투가 끝났는데 상태 효과·예약이 남는다 → 판 동안 남는다(2-6 · 5-1).
- `Game.RemoveModifiers("rage")`로 보정이 안 떨어진다 → 출처가 `$status1`이다(2-5). `RemoveStatus`로 푼다.
- `Ask` 다음 줄이 먼저 실행된다 · 답하기 Undo 뒤 직접 만든 창이 안 열린다 → 6-1 · 6-4.
- 다시 뽑기가 `false`다 · 버튼이 안 먹는다 → 6-3.
