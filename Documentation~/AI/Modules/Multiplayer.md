# 멀티플레이

멀티는 세 가지다. **테스트용**(직접 접속 — 인터넷의 두 컴퓨터, 혼자면 시험 모드) · **매칭큐**(턴제 경쟁 — 서버가 판정, 로비·줄·매치·점수) · **사설 호스트**(친구 방 — 방장이 판정, Steam 로비·릴레이). 셋 다 같은 구조(4블록)이고 전송만 갈아 끼우므로 게임 코드(`Game.Do`·`Data`·`SubscribeAfterAction`)는 싱글과 같다.

**읽을 것** — 단계 1을 시작하기 전에:

- **멀티 있음**: 1~4절(2-3 · 2-4는 서버 검사를 쓸 때)과 5절에서 고른 방식 하나. 1절을 처음부터 지킨다(나중에 고치면 데이터 구조부터 바뀐다).
- **멀티를 열어 두기로 함**: 1절. 처음부터 지킨다.
- **싱글로 정함**: 읽지 않아도 된다. 나중에 멀티를 붙이면 플레이어마다 데이터 · 숨길 것 · 남는 값의 자리(1절 9 · 10 · 12)부터 고쳐야 한다.

나머지는 그 일을 할 때 읽는다(되감기 · 리플레이 · 고스트 6절 · 끊김과 서버 빌드 7절 · 서버와 화면 코드 8절 · 방식별 예 9절 · 시험 10절).

## 1. 처음부터 지킬 것

1. [필수] **4블록.** 화면(클라이언트)은 행동만 보내고, 판정하는 쪽(매칭큐 = 서버, 친구 방 = 방장)이 실행해 바뀐 곳과 이벤트를 돌려준다(2절). 기능 로직(Rules)은 판정하는 쪽에서만 돈다.
2. [필수] **판정은 행동 안에서만**(`Modules/Core.md` 1절 '데이터 바꾸기'). 화면·연출 코드가 클라이언트에서 값을 바꾸면 서버와 어긋난다.
3. [필수] **입력은 행동으로만.** 화면 버튼은 `GameScreens.Do(() => new 행동 { … })`(화면 코드는 `OnClick`). 연출·선택 대기 중(`GameView.Busy`)이면 막고, 실패(싱글 `GameFailure` · 멀티 서버 거절)를 같은 알림으로 띄운다.
4. **`Do` 직후 결과를 읽지 않는다.** 결과는 나중에 온다 — 바뀐 곳 알림(binding-path · `GameView.Redraw` · `Data.Changed`)과 이벤트로 그린다. 버튼을 미리 흐리게 하는 `Game.CanDo`는 화면에 둬도 되지만 최종 판정은 행동 안.
5. [필수] **연출은 `SubscribeAfterAction`으로 받는다.** 클라이언트에서 받은 이벤트는 이쪽에만 온다(`Subscribe`로 받는 연출은 클라이언트에서 불리지 않는다). [필수] 받는 함수에서 값을 바꾸지 않는다.
6. [필수] **행동·이벤트로 주고받는 것.**
   - 대상(덱 카드·적)은 객체 그대로 넣는다. 보낼 때 id만 실리고 서버가 자기 데이터의 객체로 바꾼다. 그래서 대상 클래스는 `public string id;`가 있고 플레이어 데이터 안에 있다.
   - [필수] 필드는 생성 코드가 쓸 수 있는 것만: `[Serializable]` 클래스. 중첩 컬렉션 · `KeyValuePair` · `HashSet` · readonly 필드 · 자동 속성 · `object` 칸 없음. 보내지 않을 값은 `[NonSerialized]`. 어기면 행동은 보내기 전에 실패하고 이벤트는 빠진다.
   - 그 밖의 모양 규칙(에셋·델리게이트·데이터 밖 객체 · `#if UNITY_EDITOR` 필드 · 구조체 이벤트 금지)은 `Modules/Core-Rules.md` 1절 '데이터 모양'.
7. [필수] **규칙은 한 곳에서 계산되게**(`Modules/Core-Rules.md` 1절): 난수는 `Game.Random`만, `GBibleRuntime`(정적 입구) 대신 받은 세션, static 게임 상태 없음 — 매칭큐 서버 한 대가 방마다 세션을 만든다.
8. [필수] **게임 규칙 등록은 `Bootstrap.RegisterRules` 한 곳.** 행동 처리기 · 고유 기능 감시 · 규칙이 받는 이벤트 · 틱 규칙은 `Client/Bootstrap.cs`의 `RegisterRules`(`GBibleRuntime.SessionCreated`)에서 Rules의 등록 함수를 부른다. 화면 세션·방장·시험 모드의 서버와 봇·매칭 방·서버 빌드까지 **모든 세션**에 온다(새 판 행동·`ServerStarted`·`RoomStarting`보다 먼저). `Started`는 화면 세션에만 오므로 연출 받기 같은 화면 연결만 둔다. [필수] 같은 세션에 두 번 등록하면 두 번 발동한다 — `ServerStarted`·`RoomStarting`에서 등록 함수를 다시 부르지 않는다.
9. [필수] **플레이어마다 칸.** 사람마다 따로인 데이터(핸드·편성·지갑)는 DB › 플레이어 데이터의 '플레이어마다'(`perPlayer`). 실제 키는 `hand:1`·`hand:2`, 코드·DB Block은 `hand` 그대로 쓴다(행동을 한 플레이어의 몫). 판에 하나인 것(차례·보드)은 보통 키. 판(Session) 구역만 된다. 몫은 들어온 뒤에 채운다(`RoomReady`·판 시작 행동). 서버 쪽 코드는 몫을 적거나 그 사람으로 돈다(3-1). 누가 했는지는 행동의 `actorId`로 본다.
10. [필수] **숨길 것은 Owner 키.** 남에게 숨길 것은 '그 사람에게만 보임'(`ownerOnly` — Owner), 그 사람에게도 숨길 것(덱 순서·뽑을 카드)은 '서버만(그 사람에게도 숨김)'(`serverOnly` — Server). 한 키 안의 일부(안개 속 유닛·덮인 카드)는 투영 `server.Project` + `HideStatuses`. 숨길 이벤트(카드를 뽑음)는 `IOwnedEvent`(주인만), 서버 규칙끼리의 이벤트는 `[GameEvent(ServerOnly = true)]`. 남에게 개수만 보일 것(상대 핸드 장수)은 기본으로 판에 하나인 공개 칸(`players[번호].handCount`)을 그 행동 안에서 함께 고친다(투영으로 하면 고른 것을 보고). 행동의 `Visibility`는 통합 모니터 표시일 뿐 숨김이 아니다.
11. **서버 규칙(`Validate`)은 서버가 준비될 때.** 서버 객체가 있어야 하는 것(`Validate` · 투영 · 공개 범위 · 녹화)만 건다: 친구 방·시험 모드 `GameNet.ServerStarted`, 매칭큐 `GameNet.RoomStarting`, 첫 턴 `GameNet.RoomReady`. 몸통은 Rules의 등록 함수(`ServerRules.Attach(server)`)에 두고 `Bootstrap`의 `Hook`이 `GameNet` 이벤트에 잇기만 한다(규칙 테스트가 Client를 보지 않으므로). **차례·주인 검사는 기본으로 행동 안**(규칙 함수의 `Game.Fail` — Undo·테스트에 함께 든다). `Validate`는 행동을 돌리기 전에 막아야 할 때(남의 유닛을 움직이려 함 · 돌리기 비싼 행동)만, 같은 검사를 두 곳에 쓰지 않고 그 규칙 함수를 불러 재사용한다(2-3).
12. [필수] **데이터는 서버 것**(사설 서버 · 매칭큐 모두): 기기(클라이언트)에는 설정(`GameSettings` — 음량 · 언어 · 키)만, 도전과제는 Steam 계정, 그 밖의 모든 것(판 · 사람마다 남는 값 · 서버 전체의 진행)은 서버다. 사람마다 남는 값(재화 · 해금 · 로스터 · 컬렉션)은 '플레이어마다' + '방이 끝나도 서버에 남김'(서버의 계정 저장소). [필수] 멀티 게임의 진행을 클라이언트 프로필에 두지 않는다(클라이언트는 이 기기의 프로필을 불러오지도 쓰지도 않는다). 예외는 친구 방 협동의 계정 값 각자 PC 보관 하나다(4절 — 기획이 고른 때만). [필수] 클라이언트가 보낸 값을 믿지 않는다 — 바꾸는 것은 서버의 규칙(행동)이다. [필수] 경쟁 매치의 재화·인벤토리·구매 내역은 서버 저장소에만, 난수 시드는 서버만 가진다. 매칭큐의 매치 밖 상점·덱 편성은 계정 방, 도전과제는 서버가 사람마다 판정 → 그 사람 화면이 Steam에(4절).
13. **실시간 움직임은 `NetTransformSync`.** 내 캐릭터·탄환처럼 매 순간 움직이는 것은 규칙 데이터가 아니라 위치만 맞춘다(`entityId`를 모든 프로그램에서 같게, `owner` = 플레이어 번호). 규칙 값(체력·점수)만 플레이어 데이터. 맞힘·피해는 방장의 규칙이 판정한다 — 클라이언트는 판정 보고 행동을 보내고, 방장의 규칙(그 행동 안)이 값(사거리 · 쿨다운 · 대상이 살아 있나)을 판 데이터로 검사한다. 방장이 모는 적은 `owner = 0`(9-2).
14. [필수] **연출 신호(`SendStream`)는 규칙 값에 쓰지 않는다**(늦거나 빠질 수 있다 — 판정·값은 행동으로).
15. [필수] **시스템이 실행하는 프로젝트 행동에는 `[SystemAction]`**(`TurnTimeout` 등 — 클라이언트가 보내면 서버가 거절한다. 라이브러리의 예약·주기·선택 효과·개발자 편집 행동도 그렇다).
16. [필수] **규칙(행동)은 파일·네트워크를 읽지 않는다.** 받은 글(고스트 등)은 행동 필드로 넘긴다(Undo·저장·다시 돌리기가 맞게).
17. **끊긴 채 돌아오지 않는 플레이어**: 다시 접속은 저절로지만 기권은 아니다. 차례가 있는 게임은 턴 타이머를 둔다 — 턴을 여는 행동에서 `Game.ScheduleAfter(턴 시간(밸런싱 값), new TurnTimeout { … })`, 턴을 넘기면 `Game.CancelSchedule(id)`. 시간 초과가 이어지면 기권 → 결과(매칭큐 `EndMatch`). 몇 번인지는 기획 질문.
18. **친구 방이냐 매칭큐냐는 기획 질문이다**(명세서 0절). 친구 방은 방장 프로그램이 서버라 방장이 모든 데이터를 본다(Owner 키도 방장 메모리에). 숨길 정보가 있는 대전을 친구끼리 하려면 매칭큐 서버에서 같은 종류 글자로 줄을 선다(5-2). 친구 방 협동에서 참가자에게 남는 진행(해금·금화)도 '플레이어마다' + '방이 끝나도 서버에 남김' 칸으로 남긴다 — 다만 그 값은 **그 방장 컴퓨터**에 남아, 다른 친구의 방에 들어가면 처음 값이다(4절). 어느 방에서나 이어지는 진행이 필요하면 셋 중 하나다(기획 질문): 계정 값 각자 PC 보관(`GameNet.ClientAccounts` — 치트를 막지 못함, 협동용 · 4절) · `GameNet.CreateAccountStore`로 함께 쓰는 서버 저장소 · 매칭큐 서버. 판 데이터(보통 키·몫)를 바꾸는 참가자의 행동은 방장의 판·프로필(메타 구역)을 바꾼다.
19. **되감기 기믹**은 6절. 멀티에는 플레이어의 일반 무르기가 없다.
20. **시험**: 단계 1에서 시험 모드로 한 번 돌려 화면이 결과를 기다리는지 본다(10절).

## 2. 구조와 동작

```
싱글:  [기능 로직] ─ [로컬 중개(GameSession)] ─ [UI]
멀티:  [기능 로직] ─ [서버 중개(NetServer)] ~~전송~~ [클라이언트 중개(NetClient)] ─ [UI]
```

| 코드 | 블록(도는 곳) |
|---|---|
| 입력 처리 · 화면 그리기 · 이벤트를 받는 화면 코드 · 미리보기 | UI(모든 프로그램) — 값을 바꾸지 않는다 |
| 행동 `Run` · Block · 결과 · `[BindTo]` · 트리거 감시 · 로그 · 도전과제 판정 · 시간 규칙 | 기능 로직(서버·방장) |
| 판 저장 · Undo | 판정하는 쪽 |

### 2-1. 클라이언트(`SessionRole.Client`)

- `Game.Do(행동)` → 서버로 보낸다(대상은 id만, `ActionReferences.Detach`). 기록 상태는 `ActionStatus.Sent`. 결과는 묶음(행동 하나 또는 틱 하나의 바뀐 곳·이벤트)으로 온다.
- 생성 코드로 쓸 수 없는 필드가 있는 행동은 보내기 전에 `InvalidOperationException`("행동 'X'을(를) 서버로 보낼 수 없습니다: 필드 경로 …")으로 실패하고 기록에 Error(형식마다 한 번).
- 서버가 거절하면 `NetClient.ActionFailed`(예외가 아니다) → Unity에서는 `GameScreens.ShowFailure` 알림.
- 받은 바뀐 곳은 **행동 밖 변경**으로 적용 → `Data.Changed`·`DataChanged`·binding-path가 싱글과 같이 알림을 받는다.
- 받은 이벤트는 `SubscribeAfterAction` 쪽에만 온다(`EventBus.PublishRemote` — `Subscribe`·`SubscribeAll`에는 오지 않는다).
- 하지 않는 것: Undo(경고만) · 조건 판정(트리거·도전과제) · 시간 규칙(상태 효과·패시브 주기·예약) · 판 저장(저절로 꺼진다). 시계는 받은 묶음의 서버 시각으로 맞춘다.
- `Game.Preview`는 이쪽 데이터로 돈다(난수 시드가 달라 확률은 어긋날 수 있다). `Preview`·`CanDo`도 `actorId`를 이 화면 번호로 채운다(안의 `hand`가 내 몫).
- 이벤트 안의 객체 필드는 이쪽 데이터의 같은 객체를 가리킨다. 숨긴 키의 객체면 `null`.
- **내 번호**: `session.LocalPlayer`(싱글 0). 클라이언트는 서버가 준 번호, 방장은 자기 번호. `Do`가 비어 있는 `actorId`를 채운다.

### 2-2. 서버·방장(`SessionRole.Server`)

- 받은 행동의 `actorId`를 **보낸 사람 번호로 덮고** `utc`·`tick`을 지운다(속일 수 없다). 그래서 규칙은 `actorId`를 믿고 쓴다.
- 묶음은 마지막으로 보낸 뒤의 바뀐 곳·이벤트를 키의 공개 범위대로 사람마다 골라 보낸다. 미리보기·실패한 행동의 이벤트는 보내지 않는다. 행동 안의 행동·`Game.Use`까지 한 묶음이다(중간 모습은 나가지 않는다). 실시간은 틱마다 묶는다.
- 늦게 들어왔거나 새로 보이게 된 키는 그 사람에게만 처음 모습(통째)을 보낸다.
- 보낼 수 없는 이벤트는 빼고 기록에 Error("이벤트 'X'을(를) 클라이언트에 보낼 수 없어 뺐습니다: …"). 행동은 성공한다.

### 2-3. 서버 검사 — `Validate`

- `NetServer.Validate(플레이어, 행동)`이 거절 글을 돌려주면 실행하지 않는다. 검사 코드가 예외를 내면 "행동 검사 중 오류: …"로 거절한다.
- `Validate`는 보낸 사람으로 돈다(`ActingAs` — 안의 `hand`가 그 사람 몫).
- **참조 필드는 이미 서버 데이터의 진짜 객체다**(`ActionReferences.Resolve`) — 대상을 다시 찾지 않고 `action.unit.owner`를 그대로 읽는다. 그 사이 사라진 대상은 "대상이 이미 없습니다."(`momoi.fail.targetGone`)로 거절된다.
- 안에서 던진 `Game.Fail(키, …)`은 키·인자가 클라이언트로 가서(`NetActionFailure.Key`·`Args`) 그 언어로 번역된다. 글자를 돌려주면 그 글자 그대로 — 다국어 게임이면 거절도 `throw Game.Fail("fail.키", "기본 문장")`.
- **방 주인** `NetServer.Owner` = 방장, 방장이 없으면(시험 모드·화면 없는 서버) 들어와 있는 가장 작은 번호. 방장만 하는 행동(던전 시작·강퇴)은 `player != server.Owner`로 막는다.

```csharp
GameNet.ServerStarted += server => server.Validate = (player, action) =>
    action is MoveUnit move && move.unit.owner != player.Id ? "내 유닛이 아닙니다."     // move.unit은 서버의 진짜 객체. 다국어면 throw Game.Fail
    : action is StartDungeon && player != server.Owner ? "방장만 시작할 수 있습니다."   // 차례 검사는 행동 안에 둔다(1절 11)
    : null;
```

### 2-4. 받은 것 검사 · 양 제한 · 형식 번호표

- 받은 데이터의 객체 겹침은 256단계까지, 글자·목록 길이는 남은 바이트로 검사한다. 깨진 메시지는 버리고 Error(서버 "…의 메시지를 처리하지 못했습니다" · 클라이언트 "서버 메시지를 처리하지 못했습니다").
- 서버는 연결마다 1초에 `NetServerOptions.MaxMessagesPerSecond`(기본 300, 0 = 무제한)개, 매칭큐 로비는 60개까지. 넘친 행동은 거절 결과 "요청이 너무 많아 이 행동을 처리하지 않았습니다…", 네 배를 넘기면 끊는다("메시지를 너무 많이 보냈습니다"). 형식 번호표는 `NetProtocol.MaxTypeTable`(65536)개까지.
- 받은 이름은 제어 문자를 빼고 앞뒤 공백을 지워 32자로 자른다(`NetProtocol.CleanName`).
- WebSocket: 메시지 하나 32MB까지, 보낼 대기열이 8192개를 넘으면 닫고 `Disconnected`.
- **형식 번호표**: 접속할 때 서로 `Mirror.TypeTable()`을 보내 번호를 이름으로 잇는다(에디터와 빌드의 번호가 달라도 된다). 상대에게만 있는 형식이 오면 "서로 다른 버전의 게임입니다". 게임 버전(`NetServerOptions.GameVersion`·`Application.version`)이 다르면 입장부터 거절한다.

## 3. 플레이어마다 데이터 · 공개 범위

### 3-1. 플레이어마다 데이터

- DB 칸: '플레이어마다'(`perPlayer`) + '그 사람에게만 보임'(`ownerOnly`) · '서버만(그 사람에게도 숨김)'(`serverOnly`, ownerOnly보다 먼저) · '방이 끝나도 서버에 남김'(`onAccount`). 정의·몫 만들기는 DB와 서버가 한다.
- `hand`의 해석: 행동 안 = 그 행동의 `actorId` 몫 · 행동 밖 = 이 화면(`LocalPlayer`) 몫 · `Validate` 안 = 보낸 사람 몫 · 패시브 효과의 결과 = 그 가진 쪽 플레이어 몫(남의 유물이 발동해도 금화는 그 주인에게).
- 다른 플레이어로 잠시: `using (session.ActingAs(2)) { … }`(`IDisposable`, 행동 안의 `actorId`보다 먼저, `ActingAs(0)`은 바꾸지 않음). 특정 몫 키 `PlayerDataStore.KeyFor("hand", 2)`(= `"hand:2"`), 모든 몫 `session.Data.KeysOfAllPlayers("hand")`(번호순).
- **몫은 들어올 때 생긴다**: 혼자 하기는 0번 하나, 서버는 들어오는 사람마다. 혼자 하기 세션이 방장이 되면 0번 몫을 방장 번호로 옮기고, 방을 닫으면 0번으로 돌아온다(남의 몫은 지운다). 화면 없는 서버는 첫 사람이 들어올 때 0번 몫을 지운다.
- 그래서 몫 채우기(카드 나누기·처음 편성)는 들어온 뒤에: 매칭큐 `RoomReady`, 친구 방은 방장이 누르는 판 시작 행동이나 `server.PlayerJoined`(행동 밖이라 `server.Session.Do(행동)`).
- **서버 쪽 코드(시스템 행동·`RoomReady`·`PlayerJoined`)는 지금 플레이어가 0번이다** — 몫을 적거나(`KeyFor`·`KeysOfAllPlayers`) `ActingAs(번호)` 안에서 돈다. 들어오기 전에 `hand`를 쓰면 "플레이어마다 키 'hand'의 플레이어 0 몫이 아직 없습니다". 사람마다 가중치 표 뽑기(뺄 목록이 플레이어마다 키)도 `ActingAs` 안에서.
- 행동 밖 규칙(조건 충족 트리거·도전과제·상태 효과 주기·예약)은 이 화면 몫을 본다. 서버에서 사람마다 조건이 필요하면 이벤트 트리거 + 가진 쪽 필드, 또는 행동 안의 규칙.
- 패시브 효과의 가진 목록이 플레이어마다 키(`army › relics`)면 모든 몫을 훑고, 보정은 같은 몫 안의 대상에게만 보탠다.
- **화면**: binding-path · `GameView.Redraw` 키 · `ViewList` · `ElementList`에 `hand`를 그대로 적는다(이 화면 몫이 바뀌면 그린다). 내 번호는 매치마다 바뀌므로 `OnOpen`에서 붙잡지 않는다(`Game.Session.LocalPlayer`를 쓸 때마다 읽는다).

### 3-2. 공개 범위(`DataVisibility`) · 투영 · 이벤트

| 정하지 않았을 때 | 공개 범위 |
|---|---|
| 세션 구역 키 | `Public`(모두) |
| 메타 구역 키(프로필) | `Server` — 서버 전체의 저장. 클라이언트에 보이려면 `Public`으로 |
| `$schedule`(예약) · `$rewind`(되감기 지점) | `Server` |

- 정하기: `session.Data.SetVisibility("hand:2", DataVisibility.Owner, owner: 2)`. **키 단위**다.
- **투영**(한 키 안의 일부만 숨길 때): 서버 규칙 자리에서 `server.Project<Board>("board", (player, all) => 그 사람에게 보일 모습)`. 바깥 행동이 끝나기 직전(그 행동 안 — Undo도 같이)마다 사람마다 모습(`board@2`)을 만들어 **원래 이름 `board`로** 보낸다. 클라이언트 코드는 싱글처럼 `board`를 읽는다.
  - `view`는 새 객체를 돌려준다(원래 값을 고치지 않는다). 보이는 것을 정하는 판정(시야·안개)은 규칙 함수 하나에 두고 `view`와 규칙이 함께 부른다.
  - 숨긴 유닛의 상태 효과·보정: `server.HideStatuses((player, holderId) => 그 사람이 holderId를 보나)`.
  - 서버의 `Find`·패시브 효과는 투영 사본을 보지 않는다. 녹화는 원래 키를 받는다. 방장은 다 본다.
  - 몫 키마다 투영(남에게 개수만): `server.PlayerJoined += p => server.Project<Hand>(PlayerDataStore.KeyFor("hand", p.Id), (viewer, hand) => viewer == p.Id ? hand : new Hand { count = hand.cards.Count });` — 그때 '그 사람에게만 보임'은 끈다.
- **이벤트**: 기본은 모두에게. 주인만 = `IOwnedEvent`(`int Owner => player;`, 0이면 모두). 서버만 = `[GameEvent("…", ServerOnly = true)]`.
- **선택 대기**(`Game.Ask`): 누구에게 묻고 누가 답할 수 있나는 `Modules/Statuses-Choices.md` 6-1. 생략하면 그 행동을 한 플레이어(`session.Actions.CurrentActor`)에게 묻는다.

## 4. 데이터 귀속 · 계정 값 · 도전과제

무엇이 어디 것인지는 1절 12.

- **클라이언트는 프로필을 쓰지 않는다**: `GameNet.Join`(화면 세션을 클라이언트로 다시 만든다) 때 이 기기의 `profile.json`을 불러오지 않고, 나오거나 끌 때도 쓰지 않는다(혼자 하기 프로필은 그대로 남는다). 접속 중 `Game.Data().Profile`은 처음 값이다.
- **서버의 프로필(메타 구역)** = 서버 전체의 저장(함께 쓰는 월드 진행). 방장은 방장 슬롯, 화면 없는 서버는 서버 컴퓨터의 것. 판 저장은 방장·화면 없는 서버가 Bootstrap 설정대로, 매칭큐는 매치 저장(5-2).
- **계정 값**('플레이어마다' + '방이 끝나도 서버에 남김', 구역은 판 `Session`): 계정 저장소만 맡는다 — 판 저장·불러오기·새 판·되감기·스냅샷 되돌리기에 들지 않는다.
  - 매칭큐: 방이 열릴 때 그 사람 계정(`NetAccount.values[ID]` = 그 몫의 저장 트리 JSON)에서 읽고(없으면 처음 값), 매치가 끝나면(`EndMatch` — 결과에 없는 사람도) 쓴다. 매치 도중·취소된 매치는 쓰지 않는다. 읽지 못한 계정(저장소 오류·깨진 값)은 그 매치가 끝나도 계정 값을 쓰지 않는다(점수·전적은 반영). 들일 때 요소 번호는 버리고 새 객체로.
  - 사설 서버(친구 방의 방장(Steam 로비 포함) · 화면 없는 서버 · 시험 모드): `NetServer.Store`(`GameNet.Host`·`StartDedicated`·시험 모드가 모두 넣는다 — 기본은 그 서버 컴퓨터의 `<persistentDataPath>/MomoiProject/server` 파일, 바꾸려면 `GameNet.CreateAccountStore`). 들어올 때 읽고, 나갈 때 · `NetServerOptions.AccountSaveSeconds`(기본 10초)마다 · 방을 닫을 때 쓴다. 방장 자신의 계정은 `local:이름`(`NetServer.LocalAccount`). 친구 방이면 참가자의 값은 그 방장 컴퓨터에만 남는다(1절 18).
  - 계정 값 각자 PC 보관(친구 방 협동 — 기획이 고른 때만): Bootstrap의 Hook에서 `GameNet.ClientAccounts = true`. 참가자는 들어갈 때 이 PC 계정 저장소의 `local:이름` 값을 가져가고(`NetClient.Accounts`), 서버(방장 · 화면 없는 서버 · 시험 모드 — `NetServerOptions.ClientAccounts`)는 그 값을 그 사람 몫에 넣되 서버 저장소에 쓰지 않는다. 참가자는 받은 자기 값을 이 PC에 쓴다(바뀌었으면 2초마다 · 끊길 때 · 나갈 때 — `NetClient.ExportAccounts`). 방장 자신은 지금처럼 방장 PC의 저장소. 나갔다 다시 오면 가져온 값을 다시 읽는다(없는 동안 서버가 그 사람 값을 바꾼 것은 남지 않는다). 서버가 가져온 값을 읽지 못하면 그 PC에 맡기지 않는다(`NetClient.AccountsHere` 거짓 — 처음 값으로 파일을 덮지 않는다). 키가 '서버만'이면 참가자가 받지 못하므로 쓰지 않는다. 클라이언트가 보낸 값을 믿으므로 치트를 막지 못한다 — 자체 서버 · 경쟁으로 가면 끄고 저장소를 서버 DB로.
  - 혼자 하기에서도 계정 값을 쓰려면 1인 방으로 연다: `GameNet.Host(new NullServerTransport(), 이름, GameNet.ServerOptions(1))`(포트를 열지 않는다). 같은 이름이면 친구 방의 참가자 · 방장일 때와 같은 계정이다.
  - 처음 값은 형식의 초기값(클래스는 필드 초기값, 단순 값은 DB '기본값'). **첫 접속 지급**(시작 카드·재화)은 서버 규칙으로: `RoomReady`에서 받은 적 없는 사람에게 주는 행동 + 받음 표시 칸(`starterGiven`)을 계정 값 안에.
- **계정 방**(매칭큐의 매치 밖 상점 · 구매 · 덱 편성 · 컬렉션): 로비 화면이 `GameNet.Client.OpenAccountRoom()` → 그 사람만의 1인 방(`room.Mode == NetHub.AccountMode`, 매치처럼 `Joined`). 행동·`Validate`·계정 값 읽기를 그대로 쓰고 **행동마다 계정에 바로 쓴다**. 나올 때 `GameNet.Client.LeaveRoom()`(끊겨도 닫는다 — 이어 열지 않는다). `RoomStarting`·`RoomReady`에서 이 종류면 매치를 시작하지 않고 상점 규칙을 건다. 상점 갱신(하루마다)도 서버 규칙이 계정 값과 `Game.Now`·`Game.Day`로. 줄 서기는 로비에서만.
- **도전과제**: 멀티 서버의 도전과제는 사람마다다(`NetServer`가 만들어질 때 `session.Achievements.UsePerPlayer()`). 이벤트 트리거 도전과제는 **그 행동을 한 사람**이 단다(한 사람이 달아도 다른 사람을 위해 감시를 이어 간다). 조건 충족 도전과제는 행동 밖이라 지금 플레이어(방장)만 본다 — 사람마다는 이벤트 트리거로. 알림 `AchievementUnlocked`(`Player` = 단 사람)가 그 사람에게만 가고, 그 화면이 Steam에 기록한다(`Modules/Steam.md`). 누가 달았는지는 `session.Achievements.UnlockedBy`.

## 5. 세 가지 멀티

### 5-1. 테스트용 · 시험 모드 · 직접 접속

- **시험 모드**: 서버를 이 프로그램 안에 띄우고 이 화면은 그 클라이언트가 된다(메모리 전송, 일부러 지연). `GameNet.StartTestMode(latency: 0.1)`.
- **직접 접속**: `GameNet.HostDirect(7777, "방장")` · `JoinDirect("100.64.1.2:7777", "철수")` · 화면 없는 서버 `StartDedicated(7777)`. WebSocket 포트 하나(기본 7777, 관리자 권한 없이 방화벽 허용만)다. 인터넷 너머로는 가상 랜 도구(Tailscale · ZeroTier · Radmin VPN — 권장) · 공유기 포트 포워딩(CGNAT면 안 된다) · 서버 임대.

### 5-2. 매칭큐(`NetHub`)

```
접속 → 입장 확인(INetAuthenticator) → 로비(점수·전적) → 줄(INetMatchmaker) → 성사 → 전원 수락 → 방(NetRoom) → RoomReady → … → EndMatch → 점수(Elo)·전적 저장(INetPlayerStore) → 로비
```

- 방 = 서버 중개 하나 + 세션 하나(`room.Server`·`room.Session`·`room.Accounts`). 한 계정은 한 줄·한 매치에만.
- 전원이 수락해야 방을 만든다. 거절·시간 넘김(`AcceptSeconds`)한 사람은 로비로, 수락한 사람은 기다린 시간 그대로 다시 줄. 방을 열지 못하면 수락한 사람들을 로비로(다시 줄 세우지 않는다).
- 묶인 차례대로 번호 1, 2 …(`NetServer.Reserve`). `RoomStarting`에서 서버 규칙, 정원이 다 들어오면 `RoomReady`(첫 턴). `ReadySeconds` 안에 다 안 오면 없던 것(점수 변화 없음).
- 승패는 규칙이 정하고 `GameNet.Hub.EndMatch(room, NetMatchResult[])`(행동 안이 아니라 행동 뒤 — 결정 이벤트를 `SubscribeAfterAction`으로 받아서). 다음 틱에 점수·전적을 저장하고 로비로. 같은 방에 두 번 불러도 한 번만 반영. 점수는 Elo(K=32, 여럿이면 둘씩, 같은 등수 = 무승부).
- 준비가 끝난 방은 모두 나가도 닫히지 않는다(다시 접속하면 같은 자리). 1인 연습 방은 `room.Server.PlayerLeft`에서 `EndMatch`(빈 결과면 점수 그대로, 계정 값은 쓴다).
- 매치 중 끊겼다 다시 접속하면 로비를 거치지 않고 같은 자리로. 로비로 돌아오면 결과가 안 온 행동은 기다리지 않는다(`PendingActions` = 0).
- 진행 중 매치 저장(`NetHubOptions.SaveMatchEachAction`): 행동이 있던 방만 `MatchSaveSeconds`(기본 2초, 0 = 행동마다)마다, 준비될 때·서버를 닫을 때는 바로. 다시 켜면 `ResumeOpenMatches` — 이미 시작한 매치는 `RoomReady`를 다시 쏘지 않는다.
- `StartMatchServer`의 방 세션은 Undo 이력과 사람용 변경 문장을 만들지 않는다(`Data.RecordHistory`·`DescribeChanges` 끔). 되감기 기믹은 된다.
- 매칭 바꾸기: `GameNet.CreateMatchmaker = players => new MyMatchmaker(players)`(비우면 `LocalMatchmaker { PlayersPerMatch }` — 종류마다 정원이 다른 매칭. `StartMatchServer`·`-momoi-matchserver`·통합 모니터가 모두 쓴다).
- **친구 대전(숨김 필요)**: 매칭큐 서버에서 `GameNet.Client.Queue("friend:" + 코드)`(같은 종류끼리만 묶인다). `EndMatch`는 결과가 있으면 종류와 상관없이 점수를 바꾸므로 친구 대전(`room.Mode`)은 빈 결과로 닫는다.
- **계정 키**: 입장 확인이 정한다. `FakeAuthenticator`는 기기 번호가 오면 `name:이름@기기`, 없으면 `name:이름`. 직접 접속은 기기 + 이름(`GameNet.DeviceId` — 이 기기에 한 번 만든 무작위 글자, 다른 컴퓨터의 같은 이름이 한 자리로 잇지 않는다). Steam 방은 `steam:<SteamID>`.
- **화면 흐름**: 로비 ↔ 방은 접속 상태라 씬 흐름(판 데이터의 씬 필드)으로 바꾸지 않는다. 로비 화면은 `GameNet` 로비 알림(`LobbyChanged`·`MatchFound`·`MatchCancelled`·`MatchEnded` — 다시 접속해도 이어진다, `Hook`에서 `+=`)으로 열고 닫는다. 방 안의 화면은 판 데이터로 그린다. 다음 방에 들어가면 지난 판 데이터는 저절로 비워진다(`ClearOnJoin`).
- **시작 경로를 하나로**: 시험 모드에는 `RoomReady`·계정 값이 없다. 시작을 "정원이 다 들어오면" 함수 하나(`ServerRules.BeginMatch(server)`)로 두고, 매칭큐는 `RoomReady`에서, 시험 모드·친구 방은 `server.PlayerJoined`에서 인원이 차면 같은 함수를 부른다.

### 5-3. 사설 호스트(Steam)

- 화면은 `GameNet.CreateRoom(4)` · `InviteToRoom()` · `JoinRoom(대상)` · `LeaveRoom()`만 부른다. Steam이 준비되면 Steam 로비로, 아니면 직접 접속(주소 복사)으로 간다(`GameNet.Rooms`). 화면 코드는 같다.
- `SteamLobby.Create(4)` → Steam 로비(친구만), 이 프로그램이 방장(`GameNet.Host` + `SteamServerTransport`). 친구는 초대·`+connect_lobby`로 들어와 `SteamClientTransport`(Steam Datagram Relay, NAT 통과)로 방장에게 접속.
- **방장이 나가면 판이 끝난다**(모두 끊기고 `GameNet.Closed` — 메뉴로 돌아간다). 방장 이어받기는 하지 않는다.
- 방장은 SteamID로 알아본다(계정 `steam:<SteamID>` — 이름이 바뀌어도 같은 자리). 게임이 `ServerStarted`에서 건 `server.Admit`(던전 중 막기 등)을 먼저 돌린다.
- `NetTransformSync`: 주인이 보내고 나머지는 보간, 방장이 중계. 받는 쪽은 보낸 사람이 주인인 물체만 움직인다(보낸 사람 번호는 서버가 붙인다). 방장·서버가 보낸 것(0)은 모두 받는다. 주인 0(적·움직이는 함정)은 방장 화면이 움직이고, 시험 모드에서는 이 화면이 움직인다.
- 연출 신호: `NetServer.SendStream(채널, 바이트, 길이, to:, from:)` · `NetClient.SendStream(채널, 바이트, 시작, 개수)` → `StreamReceived`. 채널 1은 `NetTransformSync.Channel`. 클라이언트가 보낸 것은 `NetServerOptions.RelayStreams`(기본 켬)면 다른 사람에게도 간다.

## 6. 되돌리기 · 되감기 · 리플레이 · 고스트

- 되돌리기를 쓰는 곳: ① 규칙의 기믹(되감기) ② 개발자 시험(서버의 개발 명령 '세션 › Undo', 통합 모니터의 Undo — 매칭큐 방은 이력이 없다) ③ 판 밖 리플레이. 서버의 Undo·되감기는 바뀐 곳으로 모두에게 간다.
- **되감기**: 턴 시작 행동 안에서 `Game.MarkRewind("3턴")` — 세션 구역을 지점으로 남긴다(`$rewind`, 판 저장에 든다, 클라이언트에 안 보냄, 기본 10개 `session.Rewind.Keep`). 기믹 행동 안에서 `Game.Rewind(2)`(세션 구역 전체, 그 뒤 생긴 키는 기본값) · `Game.RewindKey("hand:2", 1)` · `Game.RewindEntity(unit, 2)`(그 객체에 남이 한 일은 돌아가고, 그 객체가 남에게 한 일은 남는다).
  - 빠졌던 요소(쓰러진 유닛)는 원래 인스턴스로 돌아오고 남은 요소는 자기 인스턴스를 지킨다. 되감기도 그 행동의 변경이라 Undo·저장·동기화·리플레이에 남는다. **난수는 되감지 않는다.** 지점보다 멀리 가면 `momoi.fail.rewindTooFar`.
- **리플레이**: 받은 메시지(형식 번호표·묶음)를 시각과 함께 쌓는다(계산을 다시 하지 않아 어느 기기에서도 같다).
  - 혼자·방장·화면 없는 서버는 모두 보는 눈(주인만 키 포함, 서버만 제외), 시험 모드는 이 화면의 눈, 클라이언트는 내가 본 것만(들어갈 때부터 — 다시 접속해도 한 녹화). 매칭큐 방은 `RoomStarting`에서 `room.Server.AddRecorder()`.
  - `GameNet.RecordReplays = true` → 끝나면 `GameNet.LastReplay`. `SaveReplay()`(`<persistentDataPath>/MomoiProject/Replays/<시각>.gbreplay`). `PlayReplay(리플레이 또는 경로)` → `GameNet.Replay`(`Playing`·`Speed`·`Seek(초)`·`Step()`), `StopReplay()`. 트는 동안 세션은 '보는 쪽' — 화면 코드와 `SubscribeAfterAction`은 돌고 행동은 안 한다.
- **비동기 대전(고스트)**: 남이 남긴 보드·덱과 겨루는 것은 서버 중개가 아니라 `Ghosts.Store`(`IGhostStore`).
  - 올리기(행동 밖 — 판 끝 화면): `Ghosts.Store.Upload(new GhostRecord { kind = "board", rank = 라운드, data = 보드 JSON }, ok => …)`.
  - 받기(라운드 시작 전, 화면 쪽): `Ghosts.Store.Pick("board", 최소, 최대, ghost => GameScreens.Do(() => new SetOpponent { ghost = ghost?.data ?? 기본 }), exceptOwner: 내 id)`. 없으면 `null`(DB의 기본 상대로).
  - 기본 `FileGhostStore`(`<persistentDataPath>/MomoiProject/ghosts/<kind>.json`, 갈래마다 최근 200개)라 혼자 시험만 된다. 여럿이 나누려면 출시 때 서버 쪽 `IGhostStore`를 `Ghosts.Store`에(게임 코드는 그대로). 조작한 고스트를 막는 것은 서버 일.

## 7. 끊김 · 서버 빌드 · 전송 · 바꿔 끼우는 곳

**끊김·다시 접속**
- 클라이언트는 2초마다 핑. 서버는 `NetServerOptions.TimeoutSeconds`(15초), 클라이언트는 `NetClient.TimeoutSeconds`(15초) 동안 아무것도 안 오면 끊긴 것으로 본다.
- `NetClient.ServerClosed`가 참이면 서버가 거절·끊음(다시 접속해도 소용없다). 방장이 방을 닫으면 "방이 닫혔습니다"를 보내 다시 접속하지 않는다(`ByeOnClose`).
- `GameNet.AutoReconnect`(기본 켬): 네트워크 문제로 끊겼고 한 번은 들어갔었으면 1·2·4·8·15·15초 뒤(`ReconnectDelays`) 다시 접속. 같은 계정이면 같은 자리(번호·데이터)로 잇고 바뀐 것은 처음 모습으로 다시 받는다. 다 실패하면 `GameNet.Closed`.
- 같은 계정의 옛 연결이 3초 안에 무언가 보냈으면 새 연결은 끊기만 한다("같은 계정이 아직 연결되어 있습니다 — 잠시 뒤 다시 접속합니다."). 3초 이상 조용하면(`TakeoverSilence`) 새 연결이 이어받는다(`PlayerLeft` 뒤 `PlayerJoined`). 방장 자신의 계정으로 들어오면 거절.
- 화면은 `GameNet.Reconnecting(몇 번째)`에서 '다시 접속하는 중'을 보이고 `Reconnected`에서 거둔다. `Joined`는 처음 한 번만 온다(다시 들어온 뒤에도 화면은 바뀐 곳 알림으로 저절로 맞는다).
- 다시 접속하려면 전송을 만드는 함수로 들어간다(`GameNet.Join(() => 전송, 이름)`). 전송 하나만 넘긴 `Join(전송, 이름)`은 다시 접속하지 않는다.
- 끊김을 바로 알아야 하면 `server.PlayerLeft`(다시 들어오면 `PlayerJoined`) — 행동 밖이라 값은 `server.Session.Do(행동)`으로.

**서버 빌드**: 서버는 게임과 같은 Unity 프로젝트의 Dedicated Server 빌드다(따로 만드는 .NET 서버 없음). Build Profiles에서 Dedicated Server(Linux·Windows). 켜기 `게임.x86_64 -batchmode -nographics -momoi-matchserver 7777 -momoi-players 2`(매칭큐 — 서버 한 대가 방 여럿) 또는 `-momoi-server 7777`(방 하나). 초당 30프레임. 클라이언트와 같은 게임 버전으로 빌드한다. `NetServer`·`NetHub`는 엔진 없는 코어라 테스트에서도 같은 코드가 돈다.

**명령줄**: `-momoi-server [포트]` · `-momoi-matchserver [포트] -momoi-players 인원` · `-momoi-host [포트] -momoi-name 이름` · `-momoi-join 주소 -momoi-name 이름`.

| 전송 | 쓰는 곳 |
|---|---|
| `MemoryNetwork`(`Latency` · `Jitter` · `Loss`(Stream만) · `Manual`) | 시험 모드 · 테스트 |
| `WebSocketServerTransport` · `WebSocketClientTransport` | 테스트용 · 매칭큐 · 사설 호스트 시험 |
| `SteamServerTransport` · `SteamClientTransport` | 사설 호스트(선택 기능 Steam) |

**바꿔 끼우는 곳**(실제 서비스와 닿는 자리만 인터페이스 — 계정이 준비되면 그 자리만 바꾼다)

| 자리 | 지금 | 실제 |
|---|---|---|
| 입장 표 `GameNet.TokenSource` | 없음(기기 + 이름) | Steam 인증 티켓(`SteamTickets.Request`) — Steam 모듈이 넣는다 |
| 방 창구 `GameNet.Rooms`(`INetRoomProvider`) | `DirectRoomProvider` | `SteamRoomProvider` — Steam 모듈이 바꾼다 |
| 인증 `INetAuthenticator` | `FakeAuthenticator`(이름을 믿음) | `SteamWebAuthenticator(퍼블리셔 키, App ID)` — `StartMatchServer(auth: …)` |
| 매칭 `INetMatchmaker` | `LocalMatchmaker`(실력 폭 `BaseWindow` + 초당 `WidenPerSecond`, `MaxWaitSeconds` 넘으면 아무나) | AWS GameLift FlexMatch(아직) — `StartMatchServer(matchmaker: …)` |
| 저장 `INetPlayerStore` | `FilePlayerStore`(accounts/·matches/ JSON) | PostgreSQL·Redis(아직) — `StartMatchServer(store: …)` |
| 고스트 `Ghosts.Store` | `FileGhostStore` | 리더보드 첨부·자체 서버(아직) |

결제(부분 유료화) 자리는 아직 없다.

## 8. 코드

```csharp
// Client/Bootstrap.cs — GameNet 이벤트는 static이고 플레이마다 비워진다 → Hook(AfterAssembliesLoaded)에서 +=
//   (Started 안에서 걸면 화면 세션이 다시 만들어질 때마다 받는 쪽이 쌓인다)
GameNet.ServerStarted += server => ServerRules.Attach(server);               // 친구 방 · 시험 모드: Validate · 투영
GameNet.RoomStarting += room => ServerRules.Attach(room.Server);             // 매칭큐
GameNet.RoomReady += room => room.Session.Do(new StartFirstTurn());
GameNet.MatchFound += found => GameScreens.Open(GameIds.Screen.MatchFound);  // 로비 알림
GameNet.MatchEnded += end => GameScreens.Open(GameIds.Screen.Lobby);
GameNet.Reconnecting += n => ShowSpinner();

GameNet.StartMatchServer(7777, playersPerMatch: 2);          // 매칭큐 서버(가짜 인증 · 로컬 매칭 · 파일 저장)
GameNet.FindMatch("100.64.1.2:7777", "철수");                // 로비 → GameNet.Client.Queue() → Client.AnswerMatch(true)
GameNet.Leave();                                             // 혼자 하기로
```

**개발 명령의 자리**: `Started`에서 등록한 명령(배속·봇 조종)은 이 화면(클라이언트)에서 돈다 — 서버로 넘기지 않는다. 데이터를 바꾸는 명령은 `RegisterRules`에서 등록하거나 DB › 개발 명령으로 — 클라이언트가 누르면 서버에서 **누른 사람으로**(`ActingAs`) 돈다.

**코어**(엔진 없음):

```csharp
var server = new NetServer(session, new WebSocketServerTransport(7777), new NetServerOptions { DriveClock = true, MaxPlayers = 4 });
server.Start();                         // 매 틱 server.Update(dt)
var client = new NetClient(new GameSession(), new WebSocketClientTransport("127.0.0.1:7777"), "철수");
client.Connect();                       // 매 프레임 client.Update(dt)
var hub = new NetHub(new WebSocketServerTransport(7777), room => NewSession(), new FakeAuthenticator(),
                     new LocalMatchmaker { PlayersPerMatch = 2 }, new FilePlayerStore(folder));
hub.Start(); hub.ResumeOpenMatches();   // 매 틱 hub.Update(dt)
```

| 멤버 | 하는 일 |
|---|---|
| `NetServer.Start` · `Update(dt)` · `Receive` · `Flush` | 열기 · 받기+시간+보내기 · 받기만 · 보내기만 |
| `NetServer.AddLocalPlayer` · `Reserve` · `FindPlayer` · `FindAccount` · `Kick` · `Players` · `Owner` | 방장 · 자리 예약 · 찾기 · 강퇴 · 방 주인 |
| `NetServer.Admit` · `Validate` · `PlayerJoined` · `PlayerLeft` · `StreamReceived` · `SendStream` | 입장 확인 · 행동 검사 · 알림 · 실시간 바이트 |
| `NetServer.Project` · `Project<T>` · `HideStatuses` · `AddRecorder` · `RemoveRecorder` · `StartLocalRecording` | 투영 · 녹화 |
| `NetServerOptions` | `MaxPlayers` · `GameVersion` · `DriveClock` · `TimeSyncInterval` · `AllowDeveloperCommands` · `RelayStreams` · `TimeoutSeconds` · `ByeOnClose` · `MaxMessagesPerSecond` · `AccountSaveSeconds` · `ClientAccounts` |
| `NetClient.Connect` · `Update` · `Disconnect` · `State` · `PlayerId` · `Players` · `RoundTrip` · `PendingActions` | 접속 · 상태 |
| `NetClient.Joined` · `Closed` · `ActionFailed` · `PlayersChanged` · `RunDeveloperCommand` · `Token` · `Device` · `ServerClosed` · `Reached` · `ClearOnJoin` · `Drop()` · `StartRecording` | 알림 · 서버 개발 명령 · 끊김 · 녹화 |
| `NetClient.Queue(종류)` · `CancelQueue` · `AnswerMatch` · `Account` · `Match` · `OpenAccountRoom` · `LeaveRoom` | 매칭큐 · 계정 방 |
| `NetHub.RoomStarting` · `RoomReady` · `RoomEnded` · `EndMatch` · `ResumeOpenMatches` · `Rooms` · `Log` · `Options` · `AccountMode` | 매칭큐 서버 |
| `NetHubOptions` | `AcceptSeconds` · `GameVersion` · `AllowDeveloperCommands` · `SaveMatchEachAction` · `MatchSaveSeconds` · `ReadySeconds` · `TimeoutSeconds` |
| `session.Data.SetVisibility` · `VisibilityOf` · `IsVisibleTo` | 공개 범위 |
| `session.Data.KeysOfAllPlayers` · `PlayerDataStore.KeyFor` · `session.ActingAs` · `PlayerOfKey` · `IsPerPlayer` · `Resolve` · `DefinePerPlayer` · `AddPlayer` · `RemovePlayer` · `MovePlayer` · `AccountKeys` | 플레이어마다 데이터(게임 코드는 보통 앞의 셋만, 규칙 테스트는 `DefinePerPlayer`·`AddPlayer`도) |
| `session.Role` · `IsClient` · `LocalPlayer` · `session.Actions.CurrentActor` | 역할 · 내 번호 · 지금 바깥 행동의 `actorId`(밖·시스템 행동이면 0) |
| `NetServer.Store` · `SaveAccounts()` · `LocalAccount(이름)` · `GameNet.CreateAccountStore` · `GameNet.ClientAccounts` · `NetClient.Accounts` · `AccountsHere` · `ExportAccounts()` | 사설 서버 계정 저장 · 계정 값 각자 PC 보관 |
| `session.Achievements.UsePerPlayer()` · `PerPlayer` · `UnlockedBy` · `AchievementUnlocked.Player` | 멀티 도전과제 |
| `Game.MarkRewind` · `Rewind` · `RewindKey` · `RewindEntity` · `RewindMarks` | 되감기 |
| `NetReplay` · `NetReplayPlayer` · `Ghosts.Store` · `GhostRecord` · `FileGhostStore` | 리플레이 · 고스트 |
| `IOwnedEvent` · `[GameEvent(ServerOnly = true)]` · `[SystemAction]` | 주인만 이벤트 · 서버만 이벤트 · 클라이언트가 못 보내는 행동 |
| `GameNet.DeviceId` · `CreateMatchmaker` · `ExtraClients` · `Client` · `Hub` | 기기 번호 · 매칭 바꾸기 · 봇 · 창구 |

## 9. 상황별

### 9-1. 턴제 대전(매칭큐) — 차례 검사 · 핸드 숨기기 · 결과

```csharp
// DB › 플레이어 데이터 'hand'(Hand): 플레이어마다 · 그 사람에게만 보임 → hand:1 · hand:2
public static void Attach(NetServer server) =>          // Rules/ServerRules.cs
    server.Validate = (player, action) =>
        action is PlayCard play && !server.Session.Data.Get<Hand>(PlayerDataStore.KeyFor("hand", player.Id)).cards.Contains(play.card)
            ? "내 핸드의 카드가 아닙니다." : null;      // 차례 검사는 PlayCard 안의 Game.Fail(기본)
// StartMatch(시스템 행동)는 몫을 적어 나눈다:
//   foreach (var key in Game.Session.Data.KeysOfAllPlayers("hand")) Game.Get<Hand>(key).cards.AddRange(…);
// PlayCard 안의 Game.Get<Hand>("hand")는 낸 사람(actorId)의 핸드.
room.Session.Events.SubscribeAfterAction<MatchDecided>(e => GameNet.Hub.EndMatch(room, e.results));
```

화면은 싱글과 같다: 내 핸드 = `Game.Get<Hand>("hand")`, 카드 내기 = `GameScreens.Do(() => new PlayCard { card = c })`. 덱 순서는 '서버만'.

### 9-2. 친구 협동(사설 호스트) — 내 캐릭터는 각자, 판정은 방장

```csharp
GameNet.CreateRoom(4); GameNet.InviteToRoom();
var sync = hero.AddComponent<NetTransformSync>();       // 모든 프로그램에서 같은 이름
sync.entityId = "hero:" + playerId; sync.owner = playerId;
GameScreens.Do(() => new ReportHit { target = enemy, skill = "fireball" });   // 판정 보고 → 방장의 규칙이 그 행동 안에서 확인

var enemySync = enemyObject.AddComponent<NetTransformSync>();
enemySync.entityId = "enemy:" + enemy.id; enemySync.owner = 0;               // 방장 화면이 움직인다(시험 모드는 이 화면)
GameScreens.Do(() => new EnemyAttack { enemy = enemy, skill = "slam" });      // 방장 화면의 AI(enemySync.IsMine일 때만 생각)
                                                                              //   Validate에서 player != server.Owner면 거절
GameScreens.Do(() => new ReportHurt { enemy = enemy, skill = "slam" });       // 맞음 판정은 맞은 쪽 화면이(actorId = 맞은 사람)
```

- 컴포넌트 칸: `entityId`(비우면 오브젝트 이름) · `owner`(0 = 방장·서버가 모는 것) · `sendRate`(기본 20) · `delay`(늦게 그리기, 기본 0.1초) · `syncRotation`.
- 데이터를 바꾸지 않는 연출(공격 예고 깜빡임·이모트)만 `SendStream`.

### 9-3. 게임 밖에 영향을 주는 결과

결제·플랫폼 전송처럼 게임 밖에 영향을 주는 코딩한 결과(`Reward`)는 `public override RewardEffect Effect => RewardEffect.Irreversible;`로 둔다(지금은 표시용). 플레이어 데이터 안에서만 일어나면 `Reversible`. 멀티에서는 결과가 판정하는 쪽에서만 돌므로 따로 막을 것은 없다.

## 10. 시험

- **혼자(시험 모드)**: AI는 플레이 요청 첫 단계를 `net test 0.1`로 하고(`Modules/Testing-Assets.md` 2-2) 이어서 명령·누르기·찍기로 화면이 결과를 기다리는지 본다. 개발자는 `TestScene`의 `multiplayer` = 시험 모드(`TestNetMode.TestMode`), `latency` 0.1 이상(기본 0.08). 통합 모니터는 서버 쪽 값을 보인다 — `보는 쪽 바꾸기`로 이 화면 · 화면 없는 클라이언트 · 방마다의 값과 기록을 골라 본다.
- 클라이언트일 때 Undo · 새 판 · 테스트 상황은 판을 가진 쪽(서버)에서 한다(시험 모드는 이 프로그램 안의 서버, 남의 서버면 개발 명령).
- **2인 경기를 혼자 끝까지**: 시험 모드에 봇(`TestScene`의 `extraClients` · 플레이 요청 `net test 0.1 1`). 봇은 스스로 두지 않으므로 봇 차례는 개발 명령으로: `Bootstrap.Started`에서 `session.Debug.Register("멀티", "봇 턴 끝", () => GameNet.ExtraClients[0].Session.Do(new EndTurn()))`. 봇의 `Do`는 봇 번호로 서버에 가서 `Validate`·차례 검사를 그대로 거친다.
- **두 컴퓨터**: 통합 모니터 › 명령 › 멀티의 `방 만들기` · `방 참가`(직접 접속), 빌드는 실행 인자 `-momoi-host` · `-momoi-join`. 지금의 '멀티'에서 명단·핑·지연을 보고, 명령에서 끊김 시험(끊어서 다시 접속 보기) · 나가기 · 리플레이(녹화·저장·틀기).
- **매칭큐**: `GameNet.StartMatchServer` + 통합 모니터의 `매칭 찾기`로 로컬에서 끝까지(줄 → 수락 → 방 → `EndMatch` → 로비).
- **규칙 테스트**: `session.Data.DefinePerPlayer(…)` + `AddPlayer(1)`·`AddPlayer(2)`, 행동은 `actorId = 2`, 행동 밖은 `using (session.ActingAs(2))`. 서버·클라이언트를 함께 띄우려면 `MemoryNetwork { Manual = true }` + `NetServer` + `NetClient`(`Modules/Testing-Assets.md` 4절, 본보기 `Packages/com.momoi.gbible/Tests/Editor/PerPlayerDataTests.cs`·`NetTests.cs`).

## 11. 주의할 점

- 싱글에서는 맞고 멀티에서만 틀리는 것 — `Do` 직후에 결과 읽기(1절 4) · `Started`에 둔 규칙(시험 모드 서버·매칭 방에서 빠진다, 1절 8) · 서버 쪽 코드에서 `hand`만 적기(0번 몫을 찾는다, 3-1) — 은 시험 모드로 미리 잡는다(10절).
- `GameNet` 이벤트를 `Started` 안에서 `+=`하면 받는 쪽이 쌓인다 → `Hook`에서(8절).
