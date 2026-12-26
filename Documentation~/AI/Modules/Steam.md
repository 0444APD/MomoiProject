# Steam

선택 기능 **Steam**(ID `steam`)은 Steamworks.NET 위의 얇은 층이다. 설정은 **DB › Steam** 항목 하나에 두고, 게임이 켜지면 오브젝트 `[MomoiProject Steam]`(DontDestroyOnLoad)이 저절로 Steam에 붙는다(초기화 · 매 프레임 `SteamAPI.RunCallbacks` · 끌 때 남은 통계를 올리고 `SteamAPI.Shutdown`).
게임 코드는 Steamworks를 직접 부르지 않고 `GameSteam`만 쓴다. 저장 동기화(Steam Cloud)는 코드 없이 Steamworks 설정만으로 한다(6-4).

## 1. 핵심 규칙

- [필수] 게임 규칙은 Steam을 모른다. 도전과제·통계는 GBible의 도전과제·로그로 만들고, Steam은 그것을 따라 올라간다(3-3 · 3-4). 리치 프레즌스도 규칙 코드가 아니라 화면 쪽 코드에서 부른다.
- `GameSteam`을 쓰는 코드는 기능을 켠 뒤 다시 컴파일이 끝나고 쓴다.

## 2. 준비

1. **패키지**(내려받기라 넣기 전에 묻는다): `Packages/manifest.json`의 `dependencies`에 넣는다. 버전 태그를 고정한다.
   ```json
   "com.rlabrecque.steamworks.net": "https://github.com/rlabrecque/Steamworks.NET.git?path=/com.rlabrecque.steamworks.net#2025.164.1"
   ```
   Unity가 열 때 받는다. 프로젝트 폴더의 `steam_appid.txt`가 없으면 패키지의 에디터 코드와 GBible이 만든다(DB › Steam의 App ID, 없으면 480).
2. **켜기**(명세서에 켠 것만): AI는 `ProjectSettings/MomoiProject/Features.json`의 `enabled`에 `steam`을 더한다. (`Modules/Setup.md` 9절)
   - 다시 컴파일할 때 스크립팅 심볼 `GBIBLE_STEAM`과 asmdef 참조(Client·Editor에 `GBible.Steam`)가 저절로 맞춰진다.
   - 어셈블리 `GBible.Steam`은 심볼 `GBIBLE_STEAMWORKS`도 있어야 컴파일된다. 이 심볼은 패키지가 있으면 저절로 생긴다. Steamworks.NET이 없으면 이 기능의 코드는 컴파일되지 않는다.
3. **DB › Steam**은 하나만 두는 설정이다. 기능이 컴파일되면 에디터가 기본값(App ID 480)으로 저절로 만든다. 여럿이면 첫 항목만 쓴다. 항목이 없으면 게임 시작 때 경고 하나를 남기고 Steam을 켜지 않는다.
4. 에디터·개발 빌드는 Steam 클라이언트를 켜 둔 채 실행한다. 게임이 그 계정으로 App ID에 붙는다.

빌드 대상이 PC(Windows·macOS·Linux)가 아니면 Steamworks.NET이 꺼지고(`DISABLESTEAMWORKS`) `GameSteam`은 아무것도 하지 않는다.

## 3. 동작

### 3-1. 켜고 끄기

- 화면 세션이 시작될 때(`GBibleRuntime.Started`) 한 번 켠다. 시험 모드 서버·매칭 방처럼 따로 만든 세션에는 오지 않는다. 슬롯을 바꿔 세션이 다시 시작돼도 Steam은 다시 켜지 않고, 도전과제·통계만 새 세션에 다시 잇는다.
- 화면 없는 실행(Dedicated Server 빌드 · `-batchmode` — `GBibleRuntime.IsHeadless`)에서는 켜지 않는다.
- **Steam으로 다시 시작**(기본 켬): **출시 빌드**를 Steam 밖에서 켜면 `SteamAPI.RestartAppIfNecessary`로 Steam이 게임을 다시 켜고 지금 실행은 끝난다. App ID가 480이면 하지 않는다(Spacewar가 켜진다). 에디터·개발 빌드는 바로 붙는다.
  - 에디터: 프로젝트 폴더의 `steam_appid.txt`.
  - 개발 빌드: 빌드에 든 DB › Steam의 App ID를 환경 변수 `SteamAppId`·`SteamGameId`로 넣고 붙는다. `steam_appid.txt`를 빌드 폴더에 복사하지 않는다(현재 작업 폴더에서 찾으므로 바로 가기·macOS `.app`에서 못 찾고, 출시 빌드로 새어 나간다). Steam이 켠 실행(환경 변수가 이미 있음)은 그대로 둔다.
- 붙지 못하면(클라이언트 꺼짐 · App ID 다름 · `steam_api` 네이티브 파일 없음 · `DllNotFoundException`) 원인을 적은 경고 하나를 남기고 Steam 없이 돈다. 게임 시작은 끊기지 않는다. 이때 `GameSteam.IsReady`가 거짓이고 모든 호출이 아무것도 하지 않는다. 게임 코드는 분기하지 않아도 된다.

### 3-2. 오버레이 · 언어

- **오버레이가 열리면 일시정지**(기본 켬): Shift+Tab으로 열리면 `GameTime.Pause("Steam 오버레이")`, 닫히면 재개. 다른 이유의 일시정지와 겹치면 각자 풀어야 재개된다.
- **처음 실행 언어는 Steam 언어**(기본 켬): 플레이어가 언어를 고른 적이 없으면(`GameLanguage.HasSavedChoice`·`GameSettings.HasSavedLanguage` 모두 거짓) Steam 클라이언트의 언어로 시작한다(`koreana` → `ko`, `schinese` → `zh-Hans` …). 지원하지 않으면 가장 가까운 언어로. 기억하지 않는다(Steam 언어를 바꾸면 다음 실행에 따라간다).

### 3-3. 도전과제

- 달성하는 순간 같은 API Name의 Steam 도전과제를 달성하고 바로 올린다(`StoreStats`). 켤 때 이미 달성한 것도 Steam에 없으면 올린다.
- API Name = 도전과제 ID. 다르면 '도전과제 이름' 표에 적는다.
- Steamworks에 그 이름이 없으면 경고 한 번("Steam 도전과제 'X'을(를) 달성하지 못했습니다…"). GBible 쪽 달성은 그대로다.
- 미리보기에서는 달성되지 않으므로 Steam에도 올라가지 않는다.
- 멀티: 서버가 사람마다 판정하고(`Modules/Multiplayer.md` 4절), 알림 `AchievementUnlocked`(`Player` = 단 사람)를 받은 그 사람 화면이 올린다(혼자 하기 · 방장 · 클라이언트 모두, 이 화면의 플레이어가 단 것만). 클라이언트는 켤 때 맞추기를 하지 않는다(서버 것).

### 3-4. 로그 → Steam 통계

- 로그 값이 바뀌면 모아 두었다가 **2초마다** `SetStat` + `StoreStats`로 올린다. 켤 때 한 번 전부 올린다.
- '정수' 칸이 켜져 있으면 반올림한 `int`, 아니면 `float`. Steamworks의 통계 형식(INT/FLOAT)과 맞춘다(틀리면 경고 한 번).
- `int` 범위(±2,147,483,647)를 넘으면 끝값으로 자르고 경고 한 번(큰 값은 FLOAT 통계로). NaN은 올리지 않는다.
- Steam은 되돌리지 않는다. Undo로 로그 값이 줄면 줄어든 값이 올라간다("증가만" 통계는 Steam이 거절한다).
- 미리보기는 데이터 변경 알림을 보내지 않으므로 올라가지 않는다.

## 4. DB › Steam

| 칸 | 기본 | 뜻 |
|---|---|---|
| `appId` App ID | 480 | 고치면 `steam_appid.txt`도 같이 고친다. 개발 빌드는 빌드에 든 이 값으로 붙는다. |
| `restartThroughSteam` | 켬 | Steam 밖에서 켜면 Steam으로 다시 시작. 출시 빌드만, 480이면 하지 않음. |
| `pauseOnOverlay` | 켬 | 오버레이가 열리면 일시정지. |
| `languageFromSteam` | 켬 | 처음 실행 언어는 Steam 언어. |
| `achievements` | 켬 | 도전과제를 Steam에 올리기. |
| `achievementNames` | 비어 있음 | 줄마다 도전과제 · Steam 이름(API Name). ID와 다를 때만. |
| `stats` | 비어 있음 | 줄마다 로그 · Steam 통계 이름 · 정수(INT). |

- 검증 오류: App ID 0, 같은 도전과제를 두 번 적음, 도전과제를 고르지 않은 줄, 로그를 고르지 않은 줄, Steam 통계 이름이 빈 줄, 같은 Steam 통계에 로그 둘.
- 검증 경고: App ID 480인데 '다시 시작'이 켜짐(출시 전에 실제 App ID로 — 빌드는 막지 않는다).
- 통합 모니터 › 명령(개발 빌드): **Steam › Steam 통계·도전과제 모두 지우기**. 이 계정의 이 앱 Steam 쪽만 지운다. GBible 쪽은 통합 모니터의 `도전과제 처음으로`로.

## 5. 코드 — `GameSteam`

| 멤버 | 뜻 |
|---|---|
| `bool IsReady` | Steam에 붙었다. 거짓이면 아래 호출은 아무것도 하지 않는다(빈 값). |
| `event Action Ready` | 초기화가 성공했을 때. |
| `bool SetPresence(string key, string value)` | 리치 프레즌스 한 칸. 실패·Steam 없음이면 `false`. |
| `void ClearPresence()` | 리치 프레즌스를 모두 지운다. |
| `string PlayerName` | Steam 이름(없으면 `""`). |
| `ulong SteamId` | 64비트 Steam 사용자 ID(없으면 0). |
| `string Language` | Steam 클라이언트 언어(BCP-47, 없으면 `null`). |
| `void StoreNow()` | 모아 둔 통계·도전과제를 다음 프레임에 바로 올린다(보통은 저절로). |

- **친구 방(멀티)**: `SteamLobby.Create(인원)` · `Invite()` · `Join(로비)` · `Leave()` — Steam 로비 + Steam Datagram Relay로 방장에게 접속한다. Steam이 준비되면 `GameNet.Rooms`가 Steam 로비로 바뀌므로 화면은 `GameNet.CreateRoom`·`InviteToRoom`만 부른다(`Modules/Multiplayer.md` 5-3).
- **인증 티켓(매칭큐)**: 접속할 때마다 Steam 웹 API용 인증 티켓을 받아 입장 표로 보낸다(`SteamTickets.Request` → `GameNet.TokenSource`). 매칭큐 서버가 `SteamWebAuthenticator(퍼블리셔 키, App ID)`로 확인한다. 퍼블리셔 키는 자기 앱(Steam Direct)이 있어야 나온다. 480으로는 로비·릴레이까지만 시험한다.
- **아직 없는 것**: 리더보드. `GameSteam`에 해당 멤버가 없다.

## 6. 상황별

### 6-1. 처음 붙여 보기(App ID 480)

- Steam 클라이언트를 켜고 플레이 → 콘솔에 "[MomoiProject] Steam에 붙었습니다: <Steam 이름> · App ID 480. …"이 찍히고 친구 목록에 "Spacewar 플레이 중"이 보이면 붙은 것이다. 오버레이는 에디터에서 뜨지 않으므로 빌드에서 확인한다.
- 480에는 이 게임의 도전과제가 없어 "달성하지 못했습니다" 경고가 한 번 나온다(정상).

### 6-2. 도전과제 · 통계 잇기

- Steamworks의 API Name을 도전과제 ID와 같게 만들면 표에 적을 것이 없다. 이미 다른 이름이면 (`firstWin` · `ACH_WIN_ONE_GAME`)을 `achievementNames`에 적는다.
- 달성 시험: 통합 모니터의 `도전과제 달성` → Steam 오버레이 알림. 다시 시험하려면 통합 모니터 › 명령의 "모두 지우기" + GBible 도전과제 초기화.
- 통계: 로그 `kills`(합계)를 `TOTAL_KILLS`(INT)에 — 표에 (`kills` · `TOTAL_KILLS` · 정수 켬). 2초 안에 올라간다. Steamworks 도전과제를 "통계가 100 이상이면 달성"으로 두면 진행도 막대가 보인다.

### 6-3. 리치 프레즌스

```csharp
// 화면 쪽(씬이 바뀔 때·전투 시작 등)
GameSteam.SetPresence("floor", run.floor.ToString());
GameSteam.SetPresence("steam_display", "#Status_Battle");   // Steamworks 현지화 파일의 토큰
```

Steamworks › 리치 프레즌스 현지화 파일(언어마다):

```
"lang" { "Language" "korean" "Tokens" { "#Status_Battle" "{#floor}층 · 전투 중" } }
```

`{#floor}`처럼 다른 키 값을 끼워 넣는다. 토큰을 올리지 않으면 친구 목록에 보이지 않는다.

### 6-4. Steam Cloud — 코드 없이 저장 동기화

GBible의 저장은 `Application.persistentDataPath/MomoiProject/` 아래 파일이다. Steamworks › 앱 관리 › Steam Cloud에서:

1. 사용자당 바이트 할당량·파일 수를 정한다(예: 10MB, 50개).
2. **Auto-Cloud** 루트 경로를 더한다.

| 칸 | 값 |
|---|---|
| 루트 | `WinAppDataLocalLow` |
| 하위 폴더 | `<회사 이름>/<제품 이름>/MomoiProject`(Player Settings의 Company Name·Product Name) |
| 패턴 | `*.json` |
| 하위 폴더까지 | 예(`slots/<이름>/…`도) |
| 제외 | `settings.json`(설정은 기기마다 하나) · 친구 방이 있으면 `server/matches` · `ghosts`(그 컴퓨터의 매치 기록) |

3. macOS·Linux도 내면 루트 재정의를 더한다(macOS `MacAppSupport` + `<회사>/<제품>/MomoiProject`, Linux `LinuxXdgDataHome` …). Unity의 `persistentDataPath`가 가리키는 자리와 맞춘다.

게임이 켜지기 전에 Steam이 내려 주고 끈 뒤에 올리므로 게임 코드는 그대로다. 두 컴퓨터에서 같은 슬롯을 따로 진행하면 Steam이 충돌 창을 띄운다. 멀티의 진행은 서버가 가진다. 친구 방은 방장의 컴퓨터가 서버라 참가자의 값(`server/accounts`)도 방장의 Steam Cloud로 올라가고, 방장이 컴퓨터를 바꿔도 이어진다.

## 7. 주의할 점

| 증상 | 원인과 해결 |
|---|---|
| "Steam에 붙지 못해 Steam 없이 시작합니다" | Steam 클라이언트가 꺼졌거나 App ID(에디터 `steam_appid.txt`, 개발 빌드 DB › Steam)가 계정이 가진 앱이 아니다. 480은 누구나 쓴다. |
| "Steam을 켜지 못해 …: Steam 라이브러리(steam_api)를…" | 네이티브 파일(`steam_api64.dll`·`libsteam_api.so`·`steam_api.bundle`)이 빌드에 없거나 플랫폼·CPU·버전이 맞지 않는다. 패키지 버전과 Plugins 플랫폼 설정을 본다. |
| "DB › Steam 항목이 없어 Steam을 켜지 않습니다" | 기능이 아직 컴파일되지 않았거나 항목을 지웠다. 다시 컴파일하면 기본값으로 생긴다. 빌드 전에 항목을 확인한다. |
| 도전과제 "달성하지 못했습니다" | Steamworks에 그 API Name이 없거나 아직 게시(Publish)하지 않았다. |
| 통계 "올리지 못했습니다" | 통계 이름이 없거나 형식(INT/FLOAT)이 '정수' 칸과 다르다. |
| exe를 바로 켰더니 꺼졌다가 Steam으로 다시 켜짐 | 출시 빌드의 '다시 시작'이 정상으로 도는 것. 필요 없으면 `restartThroughSteam`을 끈다. |
| 오버레이를 닫았는데 게임이 안 움직임 | 다른 이유의 일시정지가 남아 있다. `GameTime.IsPaused`·통합 모니터로 이유를 본다. |
| 컴퓨터를 바꿨더니 설정(해상도)이 초기화 | 의도한 것(Auto-Cloud 제외에 `settings.json`). 따라다니게 하려면 제외에서 뺀다. |
| Steam 통계가 Undo로 줄어든 값이 됨 | Steam은 되돌리지 않는다. 줄면 안 되는 통계는 로그를 '최고치'로 두거나 Steamworks에서 증가만 허용한다. |
