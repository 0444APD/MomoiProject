# 저장·설정

프로필·판의 저장과 불러오기, 판 저장 시점, 출시 뒤 저장 호환(저장 변환), 세이브 슬롯, 기기 설정(`GameSettings`), 키 바꾸기(`GameInput`).
이어 하기·새 판·슬롯을 만들 때, DB › Bootstrap의 판 저장 칸을 정할 때, 데이터 구조를 바꿀 때(특히 출시 뒤) 읽는다.
플레이어의 저장을 잃는 실수가 나는 곳이다. 1·7·8·9절은 줄이지 말고 그대로 지킨다.

## 1. 핵심 규칙

- 저장은 DB › 시작 파일 › Bootstrap의 판 저장 칸대로 저절로 된다. 저장 코드를 쓰지 않는다. AI는 칸 값을 반영 스크립트로 넣는다(`Modules/Setup.md` 5절).
- 판이 끝나면 버릴 값은 `Session` 구역(`run`), 남을 값은 `Meta` 구역(`profile`). 남길 값은 판 끝 행동이 프로필로 옮긴다.
- 판은 저절로 불러오지 않는다. 게임이 `GBibleRuntime.LoadRun`을 부르거나 Bootstrap '시작할 때 이어 하기'를 켠다.
- `SaveRun`·`NewRun`·`ExportRun`은 행동 밖(버튼·`Saving` 등)에서만 부른다.
- 새 판은 `GBibleRuntime.NewRun`·`StartNewRun`이다. `session.NewRun()`은 파일을 지우지 않아 이어 하기에 예전 판이 남는다(테스트·서버용).
- [필수] 출시 전에 메뉴 `MomoiProject › 개발 › 출시됨 (저장 호환 유지)`를 켠다. 꺼진 채로 출시하면 구조를 바꾼 다음 버전에서 플레이어의 저장이 초기화된다. 개발자가 누른다 — AI는 출시 준비를 맡으면 알릴 것에 넣는다.
- [필수] 출시 후 데이터 구조를 호환되지 않게 바꾸면 저장 변환을 더한다(8절). 개발 중에는 필요 없다.
- [필수] 한 번 출시한 변환(표의 줄이든 코드든)은 고치거나 지우지 않는다(그 버전의 저장을 가진 플레이어가 있다).
- [필수] 게임 규칙에 영향을 주는 값(난이도처럼 결과를 바꾸는 것)은 설정이 아니라 플레이어 데이터에 두고 행동으로 바꾼다. 설정은 기기 값(음량·언어·화면·키)만이다.

## 2. 구역과 파일

- **프로필** = 메타 구역 전체(누적 로그·도전과제 달성 포함), `profile.json`. 켤 때 저절로 불러오고 끌 때 저절로 저장한다. 난수 상태는 없다.
- **판** = 세션 구역 전체(이번 판 로그 포함) + 마스터 시드 + 난수 스트림 상태 + 틱·게임 시간, `run.json`.
- Undo 이력은 저장하지 않는다. 불러온 시점부터 새로 쌓인다.

```
<persistentDataPath>/MomoiProject/        (Windows: %USERPROFILE%\AppData\LocalLow\<회사>\<제품>)
  settings.json                                   설정(기기마다 하나, 10절)
  profile.json · run.json · slot.json             기본 슬롯("")
  slots/<이름>/profile.json · run.json · slot.json   그 밖의 슬롯(9절)
```

- **안전한 쓰기**: 모든 저장 파일(설정 포함)은 `이름.tmp`에 끝까지 쓰고 한 번에 바꿔 넣는다. 바로 전 파일은 `이름.bak` 하나로 남는다.
- 더 생길 수 있는 파일: `이름.broken-<시각>.json`(읽지 못한 원본, 4절) · `이름.reset-<시각>.json`(개발 중 구조가 맞지 않아 치운 파일, 7절).

## 3. 판 저장 시점 — DB › 시작 파일 › Bootstrap

| 판 저장 | 저장하는 때(+ 끌 때) | 맞는 게임 |
|---|---|---|
| 끌 때 저장(기본) | 끌 때만 | 이어 하기는 있지만 자주 쓸 필요는 없는 게임 |
| 행동마다 저장(턴제) | 바깥 행동이 끝날 때·Undo 뒤 | 턴제·카드 |
| 저장하지 않음(이어 하기 없음) | 판을 저장하지 않는다(끌 때도) | 아케이드·퍼즐(최고 점수만 메타 구역) |
| N초마다 저장(실시간·방치형) | **저장 간격(초)**(기본 30, 1 이상, 실제 시간)이 지났고 그사이 행동·Undo가 있었을 때 | 실시간·방치형 |
| 이벤트를 받을 때 저장(하루 끝·체크포인트) | **판 저장 이벤트**를 쏜 행동이 끝날 때 | 생활 시뮬(하루 넘김)·체크포인트·방 클리어 |

| 함께 정하는 칸 | 하는 일 |
|---|---|
| 판 끝 이벤트 | 그 이벤트를 쏜 행동이 끝난 프레임 끝에 판 저장을 지우고 프로필을 바로 저장한다 |
| 프로필도 행동마다 저장(기본 끔) | 메타 구역 값(누적 로그·도전과제 진행 포함)을 바꾼 바깥 행동이 끝난 프레임 끝(Undo 뒤 포함)에 프로필을 저장한다. 판 저장 방식과 상관없고 'N초마다'여도 간격을 기다리지 않는다 |
| 시작할 때 이어 하기 + 새 판 행동 | `Started` 뒤 `LoadRun`, 저장된 판이 없으면 새 판 행동(매개변수 없는 생성자가 있는 행동 클래스). 타이틀 없이 바로 판으로 들어가는 게임 |

- 위 시점은 "저장할 것 있음"만 표시하고 프레임 끝(`LateUpdate`, 행동 밖)에 저장한다. 안쪽 행동은 따로 세지 않고, 실패해 취소된 행동은 저장하지 않는다.
- 시스템 행동(`[SystemAction]` — 상태 효과 주기·만료·예약·패시브 주기·자동 전투 틱)은 '행동마다'와 '프로필도 행동마다'에서 세지 않는다(다음 플레이어 행동·끌 때 함께 저장). 'N초마다'는 센다. 프로젝트의 틱 행동에 `[SystemAction]`을 붙이면 틱마다 판을 쓰지 않는다(그 행동은 멀티 서버가 클라이언트에게서 받지 않는다).
- 판을 저장할 때는 늘 `Saving` → 프로필 → 판 차례다. 그사이 프로필이 바뀌었으면(`Saving` 안에서도) 프로필도 쓴다(판만 앞서 저장되면 이어 할 때 쓴 메타 재화·새 id 번호가 되살아난다).
- 판은 살아 있을 때만 저장한다(이번 실행에서 `LoadRun`·`NewRun`했거나 성공한 행동이 판 데이터를 바꿨을 때). 타이틀에서 판을 읽지 않고 끄거나 슬롯을 바꿔도 저장된 판을 빈 판으로 덮지 않는다.
- **판 끝 이벤트 뒤**에는 끌 때도 끝난 판을 저장하지 않는다. 다른 플레이어 행동(시스템 행동 제외)이 판 데이터를 바꾸거나(= 새 판) `LoadRun`·`NewRun`하면 풀린다. 판을 끝낸 행동이 Undo되거나 실패하면(스냅샷 되감기도) 판은 끝나지 않은 것이다.
- 판 끝 이벤트가 '(없음)'이면 판 저장을 지우지 않는다. 그때는 판 데이터의 "진행 중" 값(`RunState.IsActive => floor > 0`)으로 끝난 판을 열지 않게 한다. '시작할 때 이어 하기'는 `IsActive`를 보지 않으므로 그 길을 쓰면 판 끝 이벤트를 꼭 정한다.
- **끌 때**(에디터 플레이 멈춤 포함): `Stopping` → `AutoSaveRun`이 참이고 판이 살아 있으면 `SaveRun`, 아니면 프로필만 → `Stopped`. 강제 종료면 `Stopping`이 오지 않는다 — 꼭 남을 값은 그때그때 행동으로 남긴다.
- `GBibleRuntime.AutoSaveRun`은 끌 때 판을 저장할지만 정한다. 넣지 않으면 칸을 따르고('저장하지 않음'이면 거짓), 넣으면 코드가 이긴다. 끄기 전의 저장·판 끝 이벤트는 이 값과 상관없다. 조건에 따라 바꿀 때만 `AfterAssembliesLoaded`에서 쓴다.
- 멀티 클라이언트는 판을 저장하지 않는다(`Modules/Multiplayer.md`).

**'프로필도 행동마다 저장'**은 프로필을 바꾸는 행동이 얼마나 잦은가로 정한다.

- 켠다: 판 밖에서 프로필을 바꾸는 게임(수집형·로비 뽑기·거점). 프로필에 난수 상태가 없어, 끌 때만 저장하면 강제 종료 뒤 판 밖 뽑기를 다른 시드로 다시 뽑을 수 있다.
- 끈다: 프로필을 매초 바꾸는 행동이 있는 게임(프로필에 쌓는 1초 정산, 매 틱 오르는 누적 로그) — 판 저장 'N초마다'가 바뀐 프로필도 함께 저장한다. 끈 게임에 판 밖 뽑기가 있으면 결과를 보인 뒤 행동 밖에서 `GBibleRuntime.SaveProfile(session)`.
- 그 밖: 방치형은 마지막 시각을 `Stopping`에서도 남긴다(`Modules/Actions-Time.md` 오프라인 보상). 하루 끝에만 저장하려면(생활 시뮬) '이벤트를 받을 때' + `AutoSaveRun = false`. 판이 없는 RPG는 대부분의 값이 메타 구역이고, 씬에 놓인 것(연 상자·쓰러뜨린 보스)은 `Game.SetWorld(id, 값, permanent: true)`.

## 4. 저장·불러오기 API

```csharp
bool canContinue = GBibleRuntime.HasSavedRun;     // 빈 run.json은 없는 것, .bak만 있으면 있는 것
GBibleRuntime.SaveProfile(session);               // profile.json
GBibleRuntime.SaveRun(session);                   // Saving → profile.json → run.json(프로필을 따로 부르지 않는다)
bool loaded = GBibleRuntime.LoadRun(session);     // 성공하면 true, 뒤에 RunLoaded
GBibleRuntime.NewRun(session, seed);              // 새 판(seed는 생략 가능, RandomStreams.SeedOf("ABCD1234"))
GBibleRuntime.StartNewRun(session);               // NewRun + Bootstrap '새 판 행동'. 모니터 '새 판'이 이것
GBibleRuntime.DeleteRun();                        // run.json만(.bak·.tmp도)
```

`GBibleRuntime.NewRun`은 ① 판 값을 처음 값으로 되돌리고 Undo 기록을 비운다(프로필은 그대로, 시드를 주면 모든 스트림을 그 시드의 처음 상태로 — 같은 시드 = 같은 판) ② `run.json`을 지운다(화면 세션일 때만) ③ 판 끝 상태를 풀고, 남은 프로필 저장이 있으면 먼저 한다(판을 끝낸 행동 바로 뒤에 불러도 보상이 저장된다). 행동 안에서 부르면 `InvalidOperationException`. 새 판의 첫 내용은 그 뒤 행동으로 만든다.

**실패와 깨진 파일** — 예외를 던지지 않고 기록에 남긴다.

- 파일이 비었거나 읽지 못하면(쓰는 도중 꺼짐·디스크 가득·JSON 깨짐·게임보다 새 버전) 원본을 `이름.broken-<시각>.json`으로 복사하고 `.bak`으로 이어 간다(Warning "판 불러오기 실패: … — 바로 전 저장(.bak)으로 이어 갑니다"). 켤 때의 프로필도 같다.
- `.bak`도 안 되면 Error를 남기고 `LoadRun`은 `false` — 그러면 새 판으로 넘어가게 짠다.
- `DeleteRun`·`NewRun`·`DeleteSlot`·모니터 '프로필 삭제'는 `.bak`·`.tmp`도 지운다.

**글자로**(서버·테스트·도구): `session.ExportMeta()`·`ImportMeta(json)`(메타 구역, 빈 글자는 무시) · `ExportRun()`·`ImportRun(json)`(세션 구역·시드·스트림·틱·시간. 형식이 틀리거나 게임보다 새 버전이면 `FormatException` — 판은 그대로). 아직 정의되지 않은 키의 값은 보관했다가 `Define`하는 순간 넣는다. 판을 불러오면 다음 난수 결과까지 저장한 순간과 같다.

**파일(`LoadRun`) 밖에서 판을 불러올 때**(프로젝트가 판 JSON을 따로 두는 화면) — 행동 밖에서 이 차례로 부른다. `ImportRun`만 부르면 저장 주기·`RunLoaded`가 돌지 않는다.

```csharp
if (Dialogues.IsPlaying) Dialogues.Stop();   // 0. (다이얼로그) 먼저 닫는다 — 불러온 뒤 닫으면 불러온 진행이 지워진다
session.ImportRun(json);                     // 1.
GBibleRuntime.NotifyRunLoaded(session);      // 2. 판이 살아 있다고 보고 저장 주기를 다시 센다 + RunLoaded
GBibleRuntime.SaveRun(session);              // 3. 지금 슬롯의 run.json도 이 판으로
Dialogues.ResumeSaved();                     // 4. (다이얼로그) 저장된 대사부터 이어 간다
```

대사가 열린 채로 저장해도 된다(재생기의 진행 저장 `DialoguePlayer.saveProgress`, 기본 켬). 껐으면 대사 중 저장 버튼을 `Dialogues.IsPlaying`으로 막는다(`Modules/Dialogue.md`).

## 5. 저장 알림 — `Saving` · `RunLoaded` · `Stopping`

모두 `Action<GameSession>`이다. `Client/Bootstrap.cs`나 그 화면 스크립트에서 단다(정적 알림이라 `-=` 뒤 `+=`, 또는 `OnEnable`/`OnDisable`).

| 알림 | 오는 때 | 쓰는 곳 |
|---|---|---|
| `Saving` | 판을 저장하기 직전(모든 저장 시점·모니터 명령·직접 `SaveRun`) | 화면 쪽에만 있는 상태(위치 등)를 판 데이터에 담는다. 행동 밖이므로 `Game.Do`로 |
| `RunLoaded` | `LoadRun` 성공 뒤(시작할 때 이어 하기·테스트 상황 불러오기·`NotifyRunLoaded` 포함) | 화면 쪽 상태를 다시 놓는다. Undo 지점(`HistoryMark`)을 다시 받는다 |
| `Stopping` | 끄기 직전, 슬롯을 바꾸거나 지우기 직전. 저장보다 먼저 | 마지막 정산을 `Game.Do`로. 이어서 저장된다(지금 슬롯을 지울 때는 저장하지 않는다) |

- `Saving` 안의 행동은 이번 저장에 들어가고 "저장할 것 있음"으로 세지 않는다. 값이 그대로면 `Game.Do`를 건너뛴다(빈 행동이 쌓이지 않게).
- 화면 쪽 상태를 판 데이터에 늘 넣어 두지 않는다. 저장 직전에 한 번 담고, 불러온 뒤 한 번 놓는다.
- 받는 함수가 예외를 던져도 나머지와 저장·불러오기는 계속한다.

## 6. 저장 파일의 규칙

- 필드는 **이름**, enum은 값 **이름**으로 쓴다(순서를 바꿔도 안전, 플래그는 `"A, B"`). 다형성은 `"$type"`, 컬렉션 요소 번호는 `"$id"`(불러온 뒤에도 `items[#12]`가 같은 요소), 한 값 안에서 같은 객체는 `"$n"`/`{"$ref": n}`.
- 2^53을 넘는 정수(`long`·`ulong`)·`decimal`·NaN·무한대·날짜(`o`)·`TimeSpan`(`c`)·Guid는 글자로 쓴다.
- DB 항목(`GameData`) 참조는 ID로 쓰고 불러올 때 DB에서 찾는다. 그 밖의 에셋 참조는 저장하지 않고 "저장할 수 없는 참조입니다" 경고를 남긴다. Undo·되감기는 메모리 안이라 이 문제는 이어 하기에서만 드러난다.
- 불러올 때 **한 곳이 깨져도 나머지는 읽는다**: 없는 필드 → 클래스 초기값, 지금 클래스에 없는 필드 → 무시 + 경고, 형식이 다른 값 → 기본값 + 경고, 없어진 enum 이름 → 값이면 기본값·딕셔너리 키면 그 항목을 버림, 지운 클래스의 `$type` → 선언 형식(추상·인터페이스면 `null`).
- 다 읽은 뒤 한 번에 넣는다. 저장 파일에 없는 그 구역의 키는 처음 값으로 되돌린다.

## 7. 개발 중 · 출시됨

메뉴 `MomoiProject › 개발 › 출시됨 (저장 호환 유지)`(체크 메뉴, 기본 체크 없음 = 개발 중, 바꿀 때 확인 창 "출시 상태"). 상태는 `GameDatabase.IsReleased`에 남아 빌드에 따라간다.

| 상태 | 켤 때 저장 파일의 구조가 지금과 다르면 | DB ID 바꾸기 |
|---|---|---|
| 개발 중 | 키·필드가 없어졌거나, 이름·형식이 바뀌었거나, 저장된 enum 값 이름이 없어졌으면 **변환하지 않고 맞지 않는 그 파일만 초기화**: 지우지 않고 `이름.reset-<시각>.json`으로 옆에 옮긴다. **더하기만** 했으면 그대로 이어 간다 | 이력을 남기지 않는다(다음 플레이에서 그 저장이 초기화된다) |
| 출시됨 | 초기화하지 않는다. 저장 버전 + 변환으로 이어받는다(8절) | "예전 ID → 새 ID" 이력이 남아 런타임이 켤 때 이어받는다 |

- 저장 파일에는 저장 당시의 구조(DB의 플레이어 데이터·로그·도전과제 키, 필드 경로와 형식, enum 값 이름)가 남는다. 구조 정보가 없는 예전 파일은 호환으로 본다. 판단은 `GameSession.IsSaveCompatible(json, session.SaveSchema, out reason)`.
- 파일마다 그 파일에 남은 구조 전체를 견준다 — 같은 때 저장된 `profile.json`도 함께 옮겨질 수 있다.
- 경고: "개발 중 데이터 구조가 바뀌어 run.json을(를) 초기화했습니다: '<경로>'가 없어졌거나 이름이 바뀌었습니다. 원래 파일은 …/run.reset-<시각>.json. …"
- 개발 중 저장을 지키며 시험하려면 필드를 더하기만 하거나 그때만 `[FormerlySerializedAs]`를 단다.
- 개발 중에 카드·유물 같은 DB 항목 ID를 바꾸면 저장 안의 그 ID는 값(글자)이라 초기화되지도 바뀌지도 않는다. 예전 ID가 남은 판은 모니터 **새 판**, 프로필은 **프로필 삭제**로 지우고 시험한다.
- 출시 뒤 ID를 바꾸면 이력의 예전 ID를 다른 항목이 다시 쓸 수 없다(`Modules/DB-Editor.md` 6절).

## 8. 출시 후 구조 바꾸기 — 저장 변환

| 바꾼 것 | 개발 중 | 출시됨에서 이어받는 법 |
|---|---|---|
| 필드·키를 더함 | 그대로 | 그대로(없던 필드는 클래스 초기값) |
| 필드 이름 | 초기화 | `[FormerlySerializedAs("예전이름")]`(`UnityEngine.Serialization`) |
| 필드를 다른 자리로 | 초기화 | DB › 저장 변환: 필드 옮김 |
| 필드 형식·값의 뜻(단위 등) | 초기화 | 코드 `Migrations.Add` |
| 필드를 지움 | 초기화 | 할 일 없음(무시하고 경고) |
| DB의 플레이어 데이터·로그·도전과제 ID | 초기화 | 저절로(이력) |
| 코드로 정의한 플레이어 데이터 키 | 초기화 | 저장 변환: 키 이름 바꿈, 또는 불러오기 전에 `session.Data.AddAlias("예전", "새")` |
| 쓰지 않게 된 키 | 초기화 | 저장 변환: 키 삭제 |
| 저장 값 안의 DB 항목 ID(카드·유물 …) | 그대로(7절) | 저절로 — `[DataRef]` 필드와 필드 규칙으로 DB 종류에 연결한 필드만(아래) |

**DB › 개발 › 저장 변환**(`SaveMigrationData`, ID 앞부분 `migration`) — 항목 하나 = 변환 한 단계. AI가 반영 스크립트로 만든다. 코드는 값을 계산해 고칠 때만 쓴다.

| 칸 | 뜻 |
|---|---|
| `version` | 이 버전으로 올릴 때(버전 − 1 → 버전). 2부터(처음 출시가 1). 업데이트마다 다음 번호, 한 업데이트의 여러 변환은 같은 번호여도 된다 |
| `kind` | 필드 옮김 / 키 이름 바꿈 / 키 삭제(코드 `MoveField`·`RenameKey`·`RemoveKey`와 같다) |
| `key` | 저장 파일 안의 플레이어 데이터 키(예전 이름) |
| `fromPath` · `toPath` | 필드 옮김일 때. 리스트의 모든 요소는 `items[].power`, 키의 값 자체가 리스트면 `[].power` |
| `newKey` | 키 이름 바꿈일 때 |

- 등록 차례: 표가 버전 순서(같은 버전은 ID 글자 순서 — `migration10`이 `migration2`보다 앞, DB 목록 차례와 다를 수 있다)로 `options.Migrations`에 들어가고, 그다음 `Configuring` 코드가 더한다. 같은 버전 안의 순서가 중요하면(키 이름을 바꾼 뒤 그 키의 필드 옮김) 버전을 나눈다.
- 저장 버전(`session.SaveVersion`)은 등록된 변환의 가장 높은 버전을 저절로 따른다(없으면 1). `options.SaveVersion`은 최솟값이라 올리지 않는다.
- DB 검증 오류: 빈 키·경로 · 2보다 작은 버전 · 키와 같은 새 키 · 경로 모양(요소 번호 `[0]`·마지막 칸의 `[]`·같은 두 경로·리스트 요소 안의 칸을 밖이나 다른 리스트로 — `SaveMigrations.CheckMove`). 옮길 수 없는 모양은 `Migrations.Add`로.
- 모양이 맞아도 저장 파일에서 예전 경로를 하나도 찾지 못하면(오타·키의 값이 리스트) 기록에 "저장 변환 '…'을 적용하지 못했습니다"가 남고 값은 오지 않는다.
- 불러올 때 저장 파일 버전부터 게임 버전까지 차례로 돌고 기록에 "저장 데이터 변환 v1 → v2: …"가 남는다. 프로필 파일과 판 파일에 각각 돈다(그 파일에 없는 키는 건너뛰게 쓴다). **게임보다 새 버전의 저장 파일은 거부한다**(`FormatException`).

**코드 변환** — 프로필은 세션을 만들자마자 불러오므로 반드시 `Configuring`(`Client/Bootstrap.cs`의 `Configure`)에서 등록한다. 늘어나면 따로 둔 함수(`SaveVersions.Configure(options)`)를 `Configure`에서 부른다. 직접 만든 세션은 `new GameSession(options)` 전 `options.Migrations`, 또는 `Import…` 전 `session.Migrations`.

```csharp
options.Migrations.Add(4, "체력 ×10", state =>   // v3 → v4. 트리: 클래스 Dictionary<string, object> · 리스트 List<object> · 숫자 double
{
    if (state.TryGetValue(GameIds.PlayerData.Run.Id, out var r) && r is Dictionary<string, object> run
        && run.TryGetValue("hero", out var h) && h is Dictionary<string, object> hero
        && hero.TryGetValue("hp", out var hp) && hp is double value)
        hero["hp"] = value * 10;
});
```

`Migrations`: `Add(toVersion, label, Action<Dictionary<string, object>>)` · `RenameKey(toVersion, oldKey, newKey)` · `RemoveKey(toVersion, key)` · `MoveField(toVersion, key, fromPath, toPath)` · `Steps`(등록된 `(toVersion, label)`). `toVersion`은 2부터.

**저장 값 안의 DB 항목 ID가 저절로 바뀌는 조건** — 출시 후 카드 ID `strike`를 `slash`로 바꾸면, 불러올 때(버전 변환 뒤) **`[DataRef(종류)]`가 붙은 `string` 필드와 `string` 리스트·배열**의 예전 ID를 새 ID로 바꾼다(깊이·리스트·딕셔너리 값 안도). `InventorySlot.item`에는 이미 붙어 있다. 붙지 않은 필드와 딕셔너리의 **키**로 쓴 ID는 바뀌지 않는다 — `[DataRef]`를 달거나 `Migrations.Add`로 고친다.

## 9. 세이브 슬롯

- 슬롯 = `profile.json`·`run.json`·`slot.json` 묶음. 이름 `""`이 기본 슬롯(`MomoiProject/` 바로 아래), 그 밖은 `slots/<이름>/`.
- 이름은 글자(한글 포함)·숫자·`-`·`_`만, `CON`·`NUL`·`COM1` 같은 장치 이름은 안 된다(`ArgumentException`). 대소문자를 가리지 않는다(폴더는 소문자).
- 마지막으로 쓴 슬롯을 기억해(원시 값 `momoi.slot`) 다음 실행은 그 슬롯으로 시작한다.
- `slot.json`(저장 시각·플레이 시간(실제 시간)·요약 한 줄)은 프로필이나 판을 저장할 때마다 함께 쓴다.
- 저장·불러오기 API(`SavePath`·`HasSavedRun`·`SaveRun`·`LoadRun`·`NewRun` …)는 모두 지금 슬롯의 파일이다.

| 하는 일 | 동작 |
|---|---|
| `UseSlot(이름)` | 같은 슬롯이면 아무 일도 없다. 다르면 ① 지금 세션을 끝낸다(`Stopping` → 판이 살아 있고 `AutoSaveRun`이면 `SaveRun`, 아니면 프로필만 → `Stopped`. 행동이 없었고 그 슬롯에 저장도 없던 세션은 저장하지 않는다) ② 그 슬롯을 기억 ③ 세션을 새로 만든다(그 슬롯의 프로필, `SessionCreated`·`Started`가 다시 온다). **판은 불러오지 않는다** |
| `DeleteSlot(이름)` | 세 파일을 `.bak`·`.tmp`와 함께 지운다. 지금 슬롯이면 **저장하지 않고** 끝내고 지운 뒤 새로 시작한다(빈 프로필). 폴더는 남지만 `Slots()`에 나오지 않는다 |
| `CopySlot(원본, 대상)` | 원본으로 대상을 덮는다(원본에 없는 파일은 대상에서도 지운다). 원본이 지금 슬롯이면 먼저 저장. **대상이 지금 슬롯이면 `InvalidOperationException`**(실행 중인 세션이 다시 덮기 때문) |

- `UseSlot`은 타이틀처럼 게임 화면이 없을 때 부른다. 직접 받은 이벤트(`session.Events.Subscribe…`·`session.Ticked`)는 예전 세션 것이다. 연결은 새 세션마다 다시 오는 `Bootstrap`의 `RegisterRules`·`Started`에서 한다. `GameView.Redraw`·`ViewList`·'데이터 연결'·씬 흐름은 저절로 다시 붙는다.
- 자동 저장 칸: 체크포인트에서 `CopySlot(GBibleRuntime.Slot, "auto")`. `auto`로 이어 할 때는 `UseSlot("auto")`로 바꾸고 거기서는 복사하지 않는다.

**프로필 하나 + 판 N칸** — Bootstrap '세이브 슬롯이 프로필을 함께 씀'(`slotsShareProfile`)을 켜면 프로필은 기본 슬롯 자리(`MomoiProject/profile.json`) 하나를 모든 슬롯이 함께 쓰고, 슬롯마다는 `run.json`·`slot.json`만 따로다(앨범·해금·본 엔딩이 칸을 넘어 함께인 게임).

- 그때 `DeleteSlot`·`CopySlot`은 프로필을 건드리지 않고 `SlotInfo.HasProfile`은 거짓이다.
- 테스트 씬의 슬롯은 프로필도 따로 쓴다(`UseSlot(슬롯, ownProfile: true)` — 시험이 플레이어의 프로필을 건드리지 않게).
- 반영 스크립트: 읽기 `GameDatabase.SlotsShareProfile`, 넣기 `EditorSetSlotsShareProfile(bool)`(지금 값이 기본값(끔)일 때만).
- **저장 세 겹**(칸을 넘어 함께 · 칸마다 남음 · 한 판 — 수집형의 도감 · 박스 · 던전 한 번): 메타 구역은 모두 함께다. 칸마다 남을 것(박스·재화·스태미나)은 판 데이터(`run`)를 "세이브 칸 전체"로 두고, 던전 한 번은 `run.battle` 같은 칸으로(끝나면 그 칸만 비운다). 판 끝 이벤트를 두지 않고 `NewRun`은 새 게임에서만 부른다.

| `GBibleRuntime` | 뜻 |
|---|---|
| `Slot` · `SharesProfile` · `PlayTime` | 지금 슬롯(기본 `""`) · 함께 쓰는 프로필인가 · 누적 플레이 시간(초) |
| `UseSlot(slot, remember = true, ownProfile = false)` | `null`이면 기본 슬롯. `remember`: 다음 실행도 이 슬롯 |
| `SlotInfoOf(slot)` · `Slots()` | 요약 · 저장이 있는 슬롯(기본 제외, 이름순, 슬롯 이름이 아닌 폴더는 건너뜀) |
| `DeleteSlot` · `CopySlot(from, to)` · `SlotFolder(slot)` | 위 표 · 폴더 경로 |
| `Func<GameSession, string> SlotSummary` | 저장할 때 `slot.json`에 남길 한 줄. 매 플레이 시작 전에 비워지므로 `AfterAssembliesLoaded`에서 넣는다 |

`SlotInfo`: `Name` · `HasProfile` · `HasRun` · `IsEmpty` · `SavedAt`(지역 시각, `slot.json`이 없으면 `default(DateTime)`) · `PlayTime` · `Summary`.

슬롯 화면: `GameScreens.Open(GameScreens.Slots, new SlotsRequest { count = 3, picked = slot => … })`(이름을 정하려면 `names`). `picked`가 불릴 때는 `UseSlot`이 끝난 새 세션이다(12절 예).

## 10. 설정 — DB › 설정 · `GameSettings`

DB 사이드바 **요소** › **설정**(`SettingData`, ID 앞부분 `setting`, 상수 `GameIds.Setting.X`). 항목 하나 = 설정 화면의 칸 하나, 목록 순서 = 화면 순서(`GameSettings.All`). AI가 반영 스크립트로 만들고, 상수를 쓰는 코드는 그다음 박자에 쓴다(`Modules/Core.md` 박자).

| 칸 | 값 |
|---|---|
| `category` | 분류(화면의 묶음, 기본 "게임"). 텍스트 키를 적으면 번역된 글 |
| `spec.kind` | `켜기/끄기`(기본) / `숫자(슬라이더)` / `선택지` / `글` |
| `spec` 기본값 | `defaultToggle` · `defaultNumber`+`min`+`max`(기본 1)+`step`(0 = 연속) · `defaultChoice`+`choices`(`value`·`label`) · `defaultText` |
| `target` | 적용 대상(아래), 기본 `없음(게임 코드)` |

- 칸 이름은 텍스트 `<ID>.name`(`GameSettings.Label`) — AI가 `TextSheetTools.FillCodexNames`로 키를 채우고 원문 표에서 고친다. 선택지 `label`은 텍스트 키 또는 글.
- 값 고치기: 숫자는 최솟값~최댓값으로 자르고, 단위 > 0이면 최솟값부터 단위의 배수로(가운데는 0에서 먼 쪽 — 최솟값 0·단위 0.5면 0.7 → 0.5, 0.75 → 1). 선택지는 선택지의 값이 아니면 기본값(언어·해상도는 선택지를 비우면 아무 글자나). 켜기/끄기는 `"true"`/`"false"`·0이 아닌 숫자도 읽는다.
- 선택지 기본값을 비우면 첫 선택지(언어는 기기 언어 → 같은 언어 계열 → 첫 선택지). 선택지도 없으면 언어는 지금 언어, 해상도는 지금 해상도.

| 적용 대상 | 맞는 종류 | 적용(언제) |
|---|---|---|
| 없음(게임 코드) | 아무거나 | 게임 코드가 `Changed`를 받아 적용 |
| 언어 | 선택지(비우면 `GameLanguage.Available`) | `GameLanguage.Set(값, remember: false)` |
| 전체·브금·목소리·효과음·UI 음량 | 숫자(0~1) | `GameAudio.SetVolume(채널, 값, save: false)` |
| 전체 화면 | 켜기/끄기 | `Screen.fullScreen`(빌드에서만) |
| 해상도 | 선택지(비우면 `Screen.resolutions`, 값 `"1920x1080"`) | `Screen.SetResolution(가로, 세로, 지금 화면 모드)`(빌드에서만) |
| 수직 동기화 | 켜기/끄기 | `QualitySettings.vSyncCount` = 1 / 0 |
| 최대 프레임(0 = 제한 없음) | 숫자·선택지 | `Application.targetFrameRate`(0 이하면 −1) |

- 켤 때(`GBibleRuntime.Start` 맨 처음, 세션보다 먼저) 모든 적용 대상을 적용한다. 전체 화면·해상도는 **저장된 값이 있을 때만**(`IsSaved` — 창 모드 빌드가 켤 때마다 데스크톱 크기가 되지 않게).
- 음량 설정을 둔 채널은 켤 때 설정 값으로 맞춰진다. **음량은 설정으로만 바꾼다**(다른 곳의 `GameAudio.SetVolume`은 다음 실행 때 돌아간다). 음량 슬라이더는 설정 화면 하나에만.
- 언어: 저장된 언어 설정이 있으면 켤 때 그것이 이긴다. 없으면 선택지를 비웠을 때는 `GameLanguage`가 고른 언어(저장 → 기기 → 원문), 선택지만 적었을 때는 기기 언어(없으면 같은 계열 → 첫 선택지).
- 검증 오류(빌드를 막는다): 최솟값 ≥ 최댓값 · 단위 < 0 · 선택지 없음(언어·해상도 제외) · 기본값이 선택지에 없음 · 선택지 값 겹침 · 적용 대상과 종류가 맞지 않음. 경고: 음량 범위가 0~1 밖 · 음량 기본값 0.

| `GameSettings` | 뜻 |
|---|---|
| `Toggle` · `Number` · `Choice` · `Text` · `Get`(id) | 지금 값(저장된 값을 종류에 맞게, 없으면 기본값) |
| `Set(id, value, save = true)` | ① 종류에 맞게 고침 ② 같으면 끝 ③ 파일에 저장 ④ 적용 대상이면 적용 ⑤ `Changed(id)`. `save: false`면 ③만 미룬다 |
| `Flush()` | 미룬 값을 파일에(슬라이더를 놓을 때·포커스를 잃을 때·창을 닫을 때) |
| `Reset(id)` · `ResetAll(category = null)` | 기본값으로. 바꾼 키는 지우지 않는다 → `GameInput.ResetBindings()` |
| `IsSaved(id)` · `HasSavedLanguage` | 플레이어가 바꾼 적이 있나 · 언어 설정이 저장돼 있나(Steam 언어가 본다) |
| `All` · `Find` · `Label` · `ChoicesOf`(id) | 목록 · 하나 · 칸 이름 · 선택지(값·보일 글) |
| `event Action<string> Changed` | 매 플레이 시작 전에 비워진다. `Started`에서 `-=` 뒤 `+=` |
| `Raw(key)` · `SetRaw(key, value)` | 원시 값(파일에는 `$` 붙은 키). 라이브러리가 `momoi.slot`·`momoi.input`을 쓰므로 프로젝트는 `mygame.*`처럼 |

- 없는 ID면 `InvalidOperationException`("[MomoiProject] 없는 설정 '…'입니다(DB › 설정)."). ID는 상수로 쓴다.
- 설정은 행동이 아니라 화면 코드에서 바로 `Set`한다. 파일이 없으면 조용히 기본값, 깨졌으면 `.bak`으로 시작하고 경고. 모니터 데이터 탭에는 없다(`settings.json`을 본다).
- **설정 화면**은 기본 화면 `GameScreens.Open(GameScreens.Settings)`. 바꾸려면 같은 ID(`momoi.settings`)의 DB › 화면 항목을 만든다. 직접 그릴 때: 슬라이더는 끄는 동안 `Set(id, 값, save: false)`, 놓을 때(`PointerCaptureOutEvent`)·포커스를 잃을 때 `Flush()` · `Changed`를 받아 그 칸만 `SetValueWithoutNotify` · 언어가 바뀌면 칸 이름·선택지 글을 다시 만든다.

## 11. 입력(키 바꾸기) — 선택 기능 `input`

1. Input System 패키지(`com.unity.inputsystem`)를 `Packages/manifest.json`에 들인다. [필수] 내려받기라 먼저 묻는다.
2. `ProjectSettings/MomoiProject/Features.json`의 `enabled`에 `input`(명세서 6절에 켠 것만). 다시 컴파일할 때 심볼 `GBIBLE_INPUT`·asmdef 참조 `GBible.Input`이 맞춰진다(`Modules/Setup.md` 9절).
3. 그 컴파일 뒤에 `GameInput`을 쓴다. `InputAction`·`InputActionAsset`을 직접 쓰는 asmdef(보통 `MomoiProject.Client`)에는 `Unity.InputSystem` 참조를 손으로 더한다.

- DB 탭은 생기지 않는다. 패키지가 없으면 `#if GBIBLE_INPUT` 안의 코드도 깨진다.
- 켤 때 한 번 `GameInput.Use(InputSystem.actions)`(Project-wide Actions, 보통 `Assets/InputSystem_Actions.inputactions`) — `Bootstrap`의 `Started` 또는 `AfterSceneLoad` 부트 함수(`if (GameInput.Actions == null && InputSystem.actions != null)`). 저장된 바꾼 키(원시 값 `momoi.input`)를 덮어 씌우고 켠다.
- 동작(`Player/EndTurn` …)은 AI가 `.inputactions`(JSON)에 더한다. `InputSystem.actions == null`이면 개발자에게 알린다.
- 입력은 Input System 그대로 읽고(`WasPressedThisFrame()`), 규칙은 행동으로 바꾼다. 키를 바꾸는 중에는 `GameInput.IsRebinding`으로 다른 입력을 막는다.
- `Rebind(동작, 번호, 결과, allowDuplicates = false)`: 동작을 잠시 끄고 다음 키를 기다린다. **Esc는 취소**(그 Esc는 창 닫기·일시정지로 가지 않는다). **같은 묶음(액션 맵)의 다른 바인딩**(같은 동작의 다른 키 포함)과 겹치면 되돌리고 `Conflict`에 겹친 동작을 담는다. 겹치지 않으면 저장하고 `Changed`. 결과는 `Done`·`Cancelled`·`Conflict`.
- composite(WASD) 자체는 못 바꾼다(`InvalidOperationException`) — 안의 칸(번호 + 1 …)을 하나씩. 한 번에 하나만 기다린다(또 부르면 앞의 것은 `Cancelled`).
- 그 밖: `Find("Player/Jump")`(없으면 `InvalidOperationException`) · `BindingText(action, index = -1)` · `CancelRebind()` · `ResetBindings(action = null)` · `event Action Changed`.
- 키 바꾸기 화면은 기본 화면이 없어 프로젝트 화면으로 만든다(`OnOpen`에서 `Changed += Build`, `OnClose`에서 `-=`·`CancelRebind()`, `isComposite` 줄은 건너뛰고 칸마다 줄).

## 12. 상황별

**타이틀의 이어 하기·새 게임** — '시작할 때 이어 하기'는 끄고 '새 판 행동'만 고른다. 판을 여는 일은 씬 스크립트(`MonoBehaviour.Start`)에 두지 않는다(씬을 옮길 때마다 다시 돈다).

```csharp
protected override void OnOpen()   // DB › 화면 title에 [BindTo]한 GameScreen
{
    OnClick("continue", () => { if (!GBibleRuntime.LoadRun(Game.Session) || !Game.Data().Run.IsActive) GBibleRuntime.StartNewRun(Game.Session); });
    OnClick("new", () => GBibleRuntime.StartNewRun(Game.Session));
}
protected override void Draw() => Q<Button>("continue").SetEnabled(GBibleRuntime.HasSavedRun);
```

**판 끝 행동** — 남길 값을 프로필로 옮기고(`profile.bestFloor = Math.Max(profile.bestFloor, run.floor)`), 판 끝 이벤트를 쏜 다음(`new RunEnded { floor = run.floor, … }` — 결과 화면이 쓸 값은 0으로 돌리기 전에 이벤트에 담는다) `run.floor = 0`으로 `IsActive`를 내린다(끝난 판이 저장돼도 이어 하기가 열지 않는다).

**체크포인트 저장** — 판 저장 '이벤트를 받을 때', 판 저장 이벤트 `CheckpointReached`. 충돌 판정(화면) → 행동 하나(그 안에서 이벤트를 쏜다). 위치는 `Saving`에서 바뀌었을 때만 `session.Do(new RecordPosition { … })`로 담고, `RunLoaded`에서 `transform.position`으로 놓는다.

**출시 후 필드 옮기기**(v1 `Inventory.coins` → v2 `Inventory.wallet.gold`) — 저장 변환 한 줄: 버전 2 · 필드 옮김 · 키 `player.inventory` · `coins` → `wallet.gold`. 클래스만 바꾸고 코드는 없다.

**타이틀의 슬롯 3개**

```csharp
[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
static void Hook() => GBibleRuntime.SlotSummary = s => { var run = s.Game.Data().Run; return run.IsActive ? $"{run.floor}층 · 골드 {run.gold}" : "진행 중인 판 없음"; };

OnClick("start", () => GameScreens.Open(GameScreens.Slots, new SlotsRequest
{
    count = 3,
    picked = slot => { var s = GBibleRuntime.Session; if (!GBibleRuntime.LoadRun(s) || !s.Game.Data().Run.IsActive) GameScreens.Do(() => new StartRun()); },
}));
```

**게임 코드가 쓰는 설정**(`battleSpeed`: 숫자 1~3, 단위 0.5, 적용 대상 없음) — `Started`에서 `Apply(GameIds.Setting.BattleSpeed)` 한 번, `GameSettings.Changed -= Apply; += Apply;`. `Apply`는 그 ID일 때 `GameView.PresentationSpeed = (float)GameSettings.Number(id)`. 연출 속도·화면 흔들림은 화면의 일이라 행동이 아니다.

## 13. 출시 전 확인(저장 쪽)

- `출시됨 (저장 호환 유지)` 체크(1절) · `Logs/MomoiProject/DbStatus.txt` "검증 통과"에 '적용 전' 없음 · `Logs/Editor.log`에 "저장할 수 없는 참조입니다" 경고 없음(저장 값 안의 DB 항목 ID 필드에는 `[DataRef(종류)]`).
- 저장 → 끄기 → 불러오기로 값·난수 결과가 이어지는지 모니터 저장 명령으로 확인한다.
- Steam Cloud 동기화 설정은 `Modules/Steam.md`(`settings.json`은 제외).

## 14. 주의할 점

- 개발 중 플레이했더니 저장이 사라짐 → 구조를 바꿨다(의도된 동작, 7절). 파일은 `.reset-<시각>.json`으로 옆에 있다.
- 불러온 판이 한 단계 앞 · `*.broken-*.json`이 생김 → 파일이 깨져 `.bak`으로 이어 갔다.
- 불러온 값 일부가 기본값 → 그 자리만 못 읽었다. 필드 이름을 바꿨으면 `[FormerlySerializedAs]`, 출시 후면 저장 변환.
- 변환이 돌지 않음 → `Configuring`보다 늦게 등록했거나, 표의 버전이 저장 파일 버전보다 크지 않거나, 키가 저장 파일의 예전 이름과 다르다.
- "이 게임보다 새 버전입니다" → 변환을 지우지 않았는지 본다.
- '이벤트를 받을 때 저장'인데 안 됨 → 행동이 실패했거나, 칸이 비었거나, 이벤트 클래스 이름이 바뀌었다(경고 "판 저장 이벤트 '…'를 찾을 수 없습니다" — 칸을 다시 고른다).
- 슬롯을 바꾼 뒤 판이 처음 상태이거나 연출 일부가 죽음 → `UseSlot`은 판을 불러오지 않고 세션을 새로 만든다(9절).
