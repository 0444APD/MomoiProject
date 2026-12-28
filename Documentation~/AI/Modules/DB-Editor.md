# DB — 반영 스크립트 · 플레이 중의 값과 기록 · 필드 규칙 · 스프라이트 틀

게임 데이터(DB)를 만들고 고치고 검사하는 규칙, 플레이 중인 세션을 보고 고치는 규칙, 필드 규칙과 스프라이트 틀을 다룬다.
항목은 AI가 **DB 반영 스크립트**로 만들고 상태는 파일(`Logs/MomoiProject/DbStatus.txt` · `Logs/Editor.log`)로 읽는다. 개발자는 통합 모니터의 'DB' 칸에서 읽고 값을 바꾼다(`Modules/Hub-Board.md` 6절). DB를 다루는 창은 따로 없다.
DB 항목을 만들거나 고칠 때, DB 종류를 새로 만들 때, 검증 오류를 고칠 때 읽는다. 항목을 만들고 고치는 일이면 1 · 5절(ID를 바꾸거나 지우면 6절도), 종류를 만들면 7절, 검증 오류면 13절이다.

## 1. 핵심 규칙

- [필수] `Staging.Work(항목)`이 돌려준 작업본을 고친다. 넘긴 원본 에셋을 직접 고치지 않는다(작업본을 거치지 않으면 저절로 적용·섞임 검사·`GameIds` 맞추기를 지나지 않고, 디스크에 남는다는 보장도 없다).
- [필수] 이미 있는 항목은 건너뛴다(밸런싱 값은 비어 있는 칸만 채운다). 구조(Block · 참조 칸의 종류)를 고칠 때(`Work`)도 숫자 칸은 덮지 않는다 — 개발자가 맞춘 값이다.
- 개발자가 말한 값을 넣는 일은 `Work/Balance.md` 1절.

## 2. 무엇이 어디에 있나

| 종류 | 원본 | 개발자가 보는 곳 |
|---|---|---|
| 액티브 효과(`AbilityData`) · 상태 효과(`StatusData`) · 패시브 효과(`PassiveData`) — 선택 요소, 템플릿에서 들인다(`Modules/Stats-Abilities.md`) | DB 항목 | 통합 모니터 › DB |
| 밸런싱 값(`BalanceData`) · 가중치 표(`WeightTableData`) · 화면(`ScreenData`) · 인스턴스(`InstanceData`) · 프리팹(`PrefabData`) · 설정(`SettingData`) · 로그(`StatData`) · 도전과제(`AchievementData`) · 화면 설정(`ScreenSettingsData`, 하나) · Steam(하나) · 프로젝트가 만든 종류(7절) | DB 항목 | 통합 모니터 › DB |
| 플레이어 데이터(`PlayerDataEntry`) · 개발 명령(`DebugCommandData`) · 저장 변환(`SaveMigrationData`) · 필드 규칙(`FieldRuleData`) · 스프라이트 틀(`SpriteFrameData`) | DB 항목 | 채워진 값이 아니라 모양을 정하는 것이라 'DB' 칸에 나오지 않는다. AI에게 묻고 시킨다(개발 명령은 '명령' 칸의 버튼으로 나온다) |
| 키워드(`[KeywordGroup]`) · 클래스 · 이벤트(`[GameEvent]`) | 코드 | 위와 같다 |
| 세션 옵션(Bootstrap) | `GameDatabase` 에셋의 칸 | 위와 같다. AI가 `EditorSet…`으로 바로 넣는다(`Modules/Setup.md` 5절) |
| 선택 기능 켜기 | `Features.json` | 위와 같다(`Modules/Setup.md` 9절) |

- 다이얼로그의 지도 · 장면 · 연출 묶음은 DB 항목이 아니라 에셋이다(씬 모니터에서 고친다).
- 개발자가 '나오지 않는 것'을 물으면 파일을 읽어 정리해 답한다: 키워드와 쓰는 곳, 클래스의 칸, Bootstrap의 지금 값.
- 항목의 `folder`는 AI가 정리하는 자리표다. 게임 동작과 디스크 위치에 영향이 없고 창에 나오지 않는다. 창의 묶음과 갈래는 `Modules/Hub-Board.md` 6절로 정한다.
- 숫자를 시트로 한꺼번에 고치는 법(표 파일 내보내기 · 가져오기)은 `Modules/Actions-Time.md` 10절.

## 3. 바뀐 것이 에셋에 들어가는 길

| 누가 | 언제 들어가나 |
|---|---|
| 개발자가 통합 모니터에서 고친 값 | 고치는 순간 그 항목의 에셋에 |
| AI의 반영 스크립트 | 스크립트가 끝나면 저절로(5절) |
| 표 파일 가져오기(`표 가져오기`) | 읽은 뒤 저절로 |

`EditorDatabase.Staging`이 준 작업본(메모리의 사본)은 적용되기 전까지 에셋에 없다. 이 상태가 **'적용 전'**이다. 저절로 적용되지 못한 것만 남는다: ID가 겹치는 등으로 막힌 것, 저절로 적용하기를 끈 것(5절).

- 남은 것은 `DbStatus.txt`의 '적용 전 변경'에 나온다. AI가 까닭을 고친 뒤 `Editor.request`의 `DB 변경 저장`으로 적용하거나 `DB 변경 되돌리기`로 버린다(`Modules/Testing-Assets.md` 2-7). 개발자가 검토하겠다고 한 것은 답을 듣고 적용한다.
- '적용 전' 항목은 런타임(`GameDatabase`) · `GameIds` · 빌드에 없다. 남은 채 플레이를 시작하거나 Unity를 끄면 저장할지 묻는 창이 뜬다. Unity를 닫으면 사라진다.
- 적용할 때 **적용한 뒤의 모습을 먼저 본다.** 두 항목이 같은 ID(대소문자만 달라도)가 되거나 출시 뒤 예전 ID를 다른 항목이 다시 쓰게 되면 **아무것도 적용하지 않는다**(콘솔 오류에 항목마다 까닭).
- 문제가 없으면 차례로: 지운 항목을 휴지통으로 → 작업본 내용(ID 포함)을 에셋에 → 에셋 파일 이름 → 출시 이력 · 이름 텍스트(`<ID>.name`) · 씬 흐름의 플레이어 데이터 키 → 새 항목 에셋(`Assets/MomoiProject/Data/<종류 폴더>/<ID>.asset`, 종류 폴더는 영어 `Ability` · `PlayerData` …) → `GameDatabase` · `GameIds.cs` 갱신(`GameIds.cs`는 적용된 항목만으로 만든다). 하나가 실패하면 그것만 남기고 알린다.
- **작업본을 거치지 않고 바로 쓰는 것**: 스프라이트 굽기 · 맞춤 · 틀의 크기 표, 프리팹, 선택 기능 켜고 끄기, Bootstrap 칸, 씬 모니터의 지도 · 장면 편집.
- 적용한 것은 Ctrl+Z로 되돌리지 않는다.

## 4. 구조는 AI, 값은 개발자

통합 모니터에서는 값만 바꿀 수 있다. 구조는 개발자가 말로 요청하고 AI가 만든다.

| 구조 — AI | 값 — 개발자(통합 모니터) |
|---|---|
| 블록(트리거 · 조건 · 결과 · 효과 · 대상) 더하기 · 빼기 · 바꾸기 · 순서, 조건식 조립(AND/OR · 괄호 · NOT) | 숫자 · 글자 · 고르는 값(enum · 키워드) · 다른 항목을 가리키는 칸 |
| 규칙 줄(`TriggerRule` · 블록이 든 요소) 더하기 · 빼기 | 값으로 든 목록의 줄 더하기 · 빼기 |
| 인스턴스의 기능 필드 붙이기 · 떼기 | 붙어 있는 기능의 값 |
| 모든 종류의 항목 추가 · 삭제 · ID 바꾸기, 키워드 · 클래스 · 이벤트 | — |
| 필수 · 스프라이트 틀 연결(11절) · 새 그림과 소리 잇기(`Modules/Testing-Assets.md` 7절) | 스프라이트 틀의 맞춤(12절) |

- [필수] **항목을 만들고 지우는 것은 종류를 가리지 않고 AI가 한다.** 스테이지 · 웨이브 · 맵 같은 레벨도 개발자가 레벨 디자인을 요청하면 AI가 반영 스크립트로 만들어 값을 채운다. 예외로 여는 종류를 만들지 않고, 프로젝트의 DB 종류에 `[CreateAssetMenu]`를 붙이지 않는다(Project 창으로 만드는 길이 열린다 — 규칙 테스트 `EditorTaskTests`가 막는다). DB 항목이 아닌 스토리 지도 · 장면 그래프는 개발자가 씬 모니터에서 만든다. 개발자가 요청해 만든 전용 편집 창(`Maintain/Requests.md` 2-1절)의 항목은 그 창에서 개발자가 만들고 지운다.

## 5. DB 반영 스크립트 — AI가 항목을 만드는 절차

**함수** — `Assets/MomoiProject/Code/Editor`(에디터 어셈블리)의 **매개변수 없는 static 함수**에 `[DbSeed("버전")]`(네임스페이스 `GBible.EditorTools`). 모양이 틀리면 경고 "[DbSeed] '…'는 매개변수 없는 static 함수여야 합니다." 파일은 보통 `Editor/Seeds/<주제>Seeds.cs`.

- 내용을 바꾸면 버전 글자를 바꾼다(`"1"` → `"2"`). 기록(`ProjectSettings/MomoiProject/DbSeeds.json`)과 버전이 다른 함수만 돈다.

**함수 안에서 쓰는 것**(`EditorDatabase.Staging`)

| 호출 | 하는 일 |
|---|---|
| `Add(typeof(종류), "id")` | 새 항목(메모리)을 돌려준다. 그 객체의 칸을 채운다. ID가 규칙에 어긋나거나 **어느 종류에서든** 이미 쓰는 ID면 `ArgumentException` — 그래서 먼저 `EditorDatabase.Instance.FindById(id) == null`을 본다('적용 전' 항목도 찾는다) |
| `Work(항목)` | **작업본(사본)을 돌려준다.** 돌려받은 객체를 고친다(1절) |
| `Remove(항목)` | 지우기. 가리키는 항목이 남아 있으면 적용되지 않는다(6절). 그 ID의 `GameIds` 상수를 쓰는 코드도 같이 지운다 |
| `Rename(항목, 새 ID)` | ID 바꾸기(DB 안의 가리키는 칸이 함께 바뀐다, 6절). 코드의 상수 이름도 바꾼다 |

- **하나만 두는 설정 종류**(`[Database(Single = true)]` — 화면 설정·Steam)는 켜져 있는데 항목이 없으면 에디터가 기본값으로 하나 만든다. 그래서 ID로 찾아 `Add`하지 않는다(ID가 다른 둘째가 생긴다): `var one = EditorDatabase.Instance.OfType<ScreenSettingsData>().FirstOrDefault();` → 있으면 `Work(one)`, 없을 때만 `Add`.

```csharp
// Assets/MomoiProject/Code/Editor/Seeds/AchievementSeeds.cs
using GBible; using GBible.Data; using GBible.EditorTools;

static class AchievementSeeds
{
    [DbSeed("1")]
    static void FirstWin()
    {
        if (EditorDatabase.Instance.FindById("firstWin") != null) return;   // 이미 있으면 건너뛴다
        var a = (AchievementData)EditorDatabase.Staging.Add(typeof(AchievementData), "firstWin");
        a.trigger = new EventTrigger { eventType = typeof(BattleWon).FullName };
    }
}
```

**언제 돌고 무엇이 생기나**(차례)

1. 스크립트 파일을 쓰고 Unity가 컴파일한다. Unity가 파일 변경을 읽어야 시작된다 — AI는 `Logs/MomoiProject/RunTests.request`로 새로 읽기를 부른다(`Modules/Testing-Assets.md`). **컴파일 오류가 하나라도 있으면 새 함수가 읽히지 않아 돌지 않는다.**
2. 에디터가 한가해지면(컴파일·가져오기·플레이 중이 아닐 때) 돌 차례인 함수를 이름순으로 돌린다. 시작 설정 전(DB 에셋이 없을 때)에는 돌지 않는다. 에디터를 열 때도 같은 검사를 한다.
3. **반영 스크립트가 바꾼 것은 모두 저절로 적용된다** — 새 항목 · 고치기 · 지우기 · ID 바꾸기, 그리고 반영 스크립트 안에서 부른 도구(`ScreenSetup.Ensure`·`FontSetup` …)의 고치기까지. 에셋이 생기거나 바뀌고 `GameDatabase`가 맞춰지며 콘솔에 "[MomoiProject] DB 반영 스크립트가 바꾼 것 n개를 적용했습니다: …". ID가 겹치는 등으로 적용하지 못한 것은 '적용 전'으로 남는다.
4. 적용된 것으로 `GameIds.cs`가 다시 쓰이고 Unity가 한 번 더 컴파일한다. 그 상수를 쓰는 코드는 이 뒤에 쓴다(5-2).
5. **예외 — 남아 있던 것과 겹칠 때**: 지난번에 적용되지 못하고 남은 항목을 반영 스크립트가 또 고치면 무엇이 누구 것인지 가를 수 없다. 그 번의 고치기 · 지우기는 '적용 전'으로 남고(새 항목은 적용) 콘솔에 경고가 뜬다. AI가 내용을 확인하고 `DB 변경 저장`으로 적용한다.

**기록** — 남은 '적용 전'이 없으면 바로 "이 버전은 돌았다". 남았으면 적용할 때 기록하고, 버리면 다음 컴파일 뒤 다시 돈다. 함수가 예외를 던지면 오류 "[MomoiProject] DB 반영 스크립트 '…'(버전 n)가 실패했습니다: …"를 남기고 기록하지 않는다(다음 컴파일 뒤 다시 돈다). 던지기 전에 `Add`한 항목은 적용되므로 '이미 있으면 건너뛰기'로 이어 가게 쓴다.

**설정과 다시 돌리기** — 개발자가 AI의 변경을 검토한 뒤 들이고 싶어 하면 `ProjectSettings/MomoiProject/DbSeedOptions.json`에 `{ "autoApplyNew": false }`를 적는다. 반영 스크립트가 바꾼 것이 모두 '적용 전'으로 남는다. 모두 다시 돌리기는 `Modules/Testing-Assets.md` 2-7.

**확인과 보고** — `DbStatus.txt` 첫 줄 "상태: 검증 통과"와 '적용 전' 남은 것, `Logs/Editor.log`의 반영 스크립트 결과·`[MomoiProject]` 경고. 보고에는 적용된 것과, 개발자의 답이 있어야 적용할 것(검토를 원한다고 했을 때)을 적는다.

### 5-1. 넣는 것마다

- 함수 하나 = 주제 하나(종류 하나 · 콘텐츠 묶음 하나)가 기본이다.
- **밸런싱 값**: 표시 이름 · 메모 · 입력 칸 주석 · 묶음을 함께 만든다(`Modules/Naming.md` 5절).
- **값이 많은 것**(밸런싱 값 · 카드 · 몬스터 수치 · 가중치 표 줄): 표 파일로도 넣는다(`Modules/Actions-Time.md` 10절). Block 칸은 표에 없다.
- **Bootstrap 칸**(Undo 방식 · 판 저장 · 새 판 행동 · 고정 틱 · 씬 흐름 …): 항목이 아니라 DB 에셋의 값이다 — `Modules/Setup.md` 5절.
- **플레이어 데이터**: `run` · `profile`은 시작 설정이 만들었다. 필드는 그 클래스에 더하고, 새 키만 `PlayerDataEntry`로 만든다.
- **화면**: `ScreenSetup.Ensure()`를 먼저 부르고, 화면 항목의 `layout`을 `AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/MomoiProject/UI/Screens/….uxml")`로 넣는다.
- **플레이어에게 보일 이름**(텍스트 `<ID>.name`): `TextSheetTools.FillCodexNames(TextSheetTools.EnsureSettings())`로 키를 만들고 원문은 명세서 · 개발자의 답으로 채운다.
- 사람이 누르는 메뉴(`[MenuItem]`)로 항목을 만들지 않는다(전용 편집 창은 예외 — `Maintain/Requests.md` 2-1절).

### 5-2. 한 응답 안의 박자

선택 기능의 형식과 새 항목의 `GameIds` 상수(와 `Game.Data()`의 새 키 접근자)는 Unity가 다시 컴파일한 뒤에야 생긴다. 상수를 쓰는 코드를 반영 스크립트와 함께 넣으면 컴파일이 깨져 반영 스크립트도 돌지 않는다. 그래서 Unity가 열려 있으면 이 차례로 넣는다.

| 박자 | 넣는 것 · 하는 것 |
|---|---|
| 0 기능 켜기 | 켤 선택 기능이 있을 때만: `ProjectSettings/MomoiProject/Features.json`의 `enabled`에 ID를 더하고, 같은 박자에 그 기능의 형식을 쓰지 않는 스크립트를 하나 이상 넣거나 고친다(`Features.json`만 고치면 도메인을 다시 읽지 않아 켜지지 않는다) → 새로 읽기 → `ProjectSettings/ProjectSettings.asset`의 `scriptingDefineSymbols`에 `GBIBLE_<기능>`, `Client/MomoiProject.Client.asmdef`의 `references`에 `GBible.<기능>`이 생긴 것을 본 뒤 가로. 그 기능의 형식(`Inventory` · `Dialogues` …)을 쓰는 코드는 이 박자에 넣지 않는다 |
| 가 형식 · 반영 스크립트 | 상수 없이 컴파일되는 것: 데이터 클래스 · 원본 클래스 · 이벤트 · 행동 직전 이벤트 · UXML · 반영 스크립트(프로젝트 형식은 `typeof(X)`, ID는 그 스크립트 안의 글자) |
| 나 새로 읽기 | `Logs/MomoiProject/RunTests.request`를 만들고 `GameIds.cs`에 쓸 상수가 모두 생길 때까지 다시 읽는다 |
| 다 상수를 쓰는 코드 | 규칙 함수 · 행동 · Block · `[BindTo]` · 화면 코드. 반영 스크립트가 여기서 만든 행동 · Block을 형식으로 쓰면(Bootstrap '새 판 행동' · 개발 명령의 결과 Block) 그 반영 스크립트도 여기서 넣고 **나를 한 번 더** 돈 뒤 그 항목의 상수를 쓰는 코드를 넣는다 |
| 라 테스트 | 규칙 테스트 — `RunTests.request` → `Logs/MomoiProject/TestResults.txt` |

- 반영 스크립트 파일은 박자에 맞게 나눈다: 가에서 넣는 것(밸런싱 값 · 플레이어 데이터 키 · 화면 · 상태 효과)과 다에서 넣는 것(개발 명령 · 새 판 행동)을 다른 파일(예: `<주제>Seeds.cs` · `<주제>CommandSeeds.cs`)로 둔다. 섞으면 가에서 컴파일되지 않는다.
- 요청 파일이 지워지지 않고 남으면 Unity가 닫혔거나 플레이 중이거나 멈춘 것이다. 지워졌는데 상수가 없으면 잠시 뒤 다시 읽고(반영 스크립트는 컴파일 뒤 에디터가 한가해질 때 돈다), 그래도 없으면 `Logs/Editor.log`에서 반영 스크립트 오류를 본다.
- Unity가 닫혀 있으면 첫 박자(0 또는 가)만 넣고 응답을 끝내 개발자에게 Unity를 열어 달라고 한다. 상수 대신 ID 글자를 코드에 쓰지 않는다.

## 6. 항목 ID — 규칙 · 바꾸기 · 지우기

- **ID 규칙**(`IdRules`): 영문 소문자로 시작, 영문·숫자만, 단어 사이는 대문자(lowerCamelCase), 분류는 점(.). 64자 이하. 예: `playerGold`, `player.inventory`, `ability.fireball`.
- **ID는 모든 종류를 통틀어 하나다**(퀘스트 `fireball`과 액티브 효과 `fireball`은 함께 있을 수 없다). 대소문자만 다른 ID도 같은 ID다. 같은 종류 안에서 점·대문자 자리만 달라 생성 이름이 같아지는 ID도 안 된다(`bossDragon`·`boss.dragon` → 둘 다 `BossDragon`). 같은 대상에 딸린 다른 종류 항목은 `potion.fx`처럼 갈래를 붙인다(`Modules/Naming.md`). 인스턴스 ID에 `instance.` 접두어를 붙이지 않는다.
- 항목은 **ID로만 식별**한다(표시 이름 필드가 없다). 플레이어에게 보일 이름은 텍스트 `<ID>.name`.
- **ID 바꾸기**(반영 스크립트 `Rename`): 가리키는 참조 칸(`[DataRef]`·플레이어 데이터 키 칸 …)의 작업본이 함께 바뀐다. 적용할 때 에셋 파일 이름·`GameIds`·이름 텍스트(모든 언어 표)·씬 흐름의 키가 함께 바뀐다. 서로 바꾸기(a ↔ b)·비운 ID 다시 쓰기도 맞다.
- 값 틀 글자 안의 ID(`{balance:…}`·`{data:…}`)는 ID 바꾸기가 따라가지 않는다 — 직접 고친다(13절).
- 같은 ID 항목이 둘이면(Project 창에서 복제) 참조는 옮기지 않는다(남은 항목을 그대로 가리킨다). 바꾼 쪽을 가리켜야 할 칸은 다시 고른다.
- **출시 뒤**(`출시됨 (저장 호환 유지)`)면 적용할 때 이름 바꾸기 이력이 남아 예전 이름의 저장 값을 이어받는다. 그래서 이력의 예전 ID와 이번에 바꾸는 중인 항목의 예전 ID는 **다른 항목이 쓸 수 없다**. 같은 항목이 예전 이름으로 돌아가는 것은 된다(`Modules/Save-Settings.md` 7절).
- **지우기**: 다른 DB 항목이 가리키고 있으면 **아무것도 적용되지 않고** '적용 전'으로 남으며, 까닭에 어느 항목의 어느 칸인지 나온다. 함께 지우는 항목이 가리키는 것은 괜찮다. 가리키는 곳은 `EditorDatabase.Instance.FindUsages(항목)`으로 미리 본다(값 틀 글자와 씬 컴포넌트의 키는 이 함수가 찾지 못한다). 적용하면 에셋이 휴지통으로 간다. 프리팹 항목은 DB에서 지우지 않는다(Project 창에서 프리팹을 지우면 항목이 정리된다).
- ID가 없는 에셋(파일을 복제한 것 등)은 저절로 ID가 붙는다(파일 이름을 쓸 수 있으면 그것, 아니면 접두어 + 번호).
- **"…처럼 만들어"**(항목 베끼기): 블록과 목록까지 옮기고 ID를 다시 붙인다.

```csharp
[DbSeed("1")]
static void IceArrow()
{
    if (EditorDatabase.Instance.FindById("iceArrow") != null) return;
    var from = EditorDatabase.Instance.FindById(GameIds.Ability.FireArrow);
    var made = (AbilityData)EditorDatabase.Staging.Add(from.GetType(), "iceArrow");
    EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(from), made);   // 블록과 목록까지 옮긴다
    made.EditorAssignId("iceArrow");                                            // ID까지 옮겨지므로 다시 붙인다
    // 여기서 다른 칸만 고친다
}
```

## 7. DB 종류 만들기(코드)

- **`GameData` 상속** — 이것만으로 DB 종류가 되고 통합 모니터의 DB 칸에 갈래로 나온다. 추상 클래스·제네릭 정의·테스트 어셈블리의 종류는 나오지 않는다. 숨기려면 `[HideInDatabase]`.
- **`[Database(표시 이름, Group, Order, IdPrefix, Hidden, Single)]`** — 부르는 이름 · 나란히 놓을 때의 묶음(비우면 "데이터")과 차례 · 새 ID 앞부분(없으면 클래스 이름에서: `MonsterData` → `monster`) · DB 칸에 나오지 않게 · 하나만 두는 설정.
- **`[DataRef(typeof(X))]`** — string(또는 `List<string>`) 필드가 X 항목의 ID다. 통합 모니터에서 목록으로 고르고, 검증이 없는 ID를 찾고, ID를 바꾸면 따라 바뀐다.
- **`ValidateData(IValidationContext)`** — 항목 고유 검증. `context.Error(...)`는 빌드를 막고 `context.Warning(...)`은 표시만. 여러 항목을 견주어야 하는 밸런싱 기준은 `[BalanceCheck("기준 이름")]`(`Work/Balance.md` 3절).
- 통합 모니터에서 칸의 이름은 `[FieldLabel("부르는 말")]` → 프로젝트의 낱말(`Words`) → 변수 이름의 차례로 정해진다.
- `[ShowIf(nameof(형제 칸), 값…)]`은 형제 칸 값에 따라 칸을 숨긴다(값 여럿 = 그중 하나일 때). 묶음 필드 안 · 목록 줄 · 블록 안에서도 같고, 숨은 칸이 비어 있어도 경고가 나지 않는다. `[Hide]`는 늘 숨김.

```csharp
using GBible; using GBible.Data;

[Database("몬스터", Group = "전투", Order = 10, IdPrefix = "monster")]
public sealed class MonsterData : GameData
{
    public int hp = 100;
    [DataRef(typeof(InstanceData))] public string dropItem = "";

    public override void ValidateData(IValidationContext context)
    {
        if (hp <= 0) context.Error("hp는 1 이상이어야 합니다.");
        if (string.IsNullOrEmpty(dropItem)) context.Warning("드롭 아이템이 없습니다.");
    }
}
```

## 8. 코드에 이은 항목

- `[BindTo]`로 연결된 항목은 결과를 코드가 정한다. 그 항목의 `outcomes`에 적은 것은 쓰이지 않으므로 비워 둔다.
- 한 항목에 `[BindTo]`가 둘 이상이면 검증 경고가 난다(순서가 정해지지 않는다).

## 9. 종류별 요점

기능 자체는 각 모듈 문서가 다룬다. 여기는 DB 쪽 요점만.

| 종류 | 요점 |
|---|---|
| 키워드 | 원본은 코드 `[KeywordGroup("표시 이름")] static class` + `const string`(새 그룹은 `Assets/MomoiProject/Code/Rules/Keywords/그룹이름.cs`). 필드 연결은 `[Keyword(typeof(그룹))]`. 키워드 ID는 모든 그룹을 통틀어 겹치지 않게. 그룹 클래스를 지우거나 이름을 바꾸면 쓰는 필드가 컴파일 오류 — 함께 고친다(`Modules/Data.md`) |
| 로그 | `StatData`. `scope`(이번 판/누적) · `aggregate`(합계 · 최고치 · 최저치 · 마지막 값) · `triggers`(트리거는 "이벤트 받기"만, 결과는 "로그에 기록" 하나 고정) (`Modules/Progress-Balance.md`) |
| 플레이어 데이터 | `zone`(`Session`/`Meta`) · `valueType` · `defaultValue`(단순 값만, 클래스 · 컬렉션은 클래스 초기값). `run` · `profile`은 시작 설정이 만든다 |
| 인스턴스 | `instanceType`과 그 형식의 `value`를 함께 넣는다. 기능 필드(비어 있을 수 있는 `[SerializeReference]`)도 반영 스크립트로 붙인다 |
| 프리팹 | `prefab` 칸. 프리팹이 없어져도 다른 항목이 가리키면 지우지 않고 두고 경고 "프리팹이 없습니다(…)" |
| 개발 명령 | `DebugCommandData`(ID 앞부분 `command`). `Modules/Testing-Assets.md` 3-2 |
| 저장 변환 | `SaveMigrationData`(ID 앞부분 `migration`). `Modules/Save-Settings.md` 8절 |
| 상태 효과 · 패시브 효과 · 밸런싱 값 · 가중치 표 · 화면 · 설정 | ID 앞부분 `status` · `passive` · `balance` · `table` · `screen` · `setting`, 상수 `GameIds.Status` · `Passive` · `Balance` · `WeightTable` · `Screen` · `Setting`. 밸런싱 값 · 가중치 표는 플레이 중에 고치면 0.5초 안에 게임에 반영된다 |

## 10. 플레이 중의 값과 기록 — 통합 모니터

창에 무엇이 어디에 있고 프로젝트가 무엇을 적는지는 `Modules/Hub.md`. 여기는 그 뒤에서 도는 GBible의 규칙이다. **AI가 만드는 것은 그 창에서 쓸 구역 · 명령과 테스트 상황이다**(`Modules/Testing-Assets.md` 3절). Journal의 경고 · 오류는 화면 세션에서 콘솔(`Logs/Editor.log`)로도 나간다.

| 하는 일 | 어디서 | 규칙 |
|---|---|---|
| 값 고치기 | 지금 › 모든 값(판 데이터 · 프로필 데이터 · 상태 효과 · 보정 · 예약 · 월드 상태) | 행동 하나("[개발] 통합 모니터: …")로 기록되어 Undo된다. 멀티면 판정하는 쪽에 한다 |
| 로그 고치기 | 지금 › 로그 | 값만 덮는다(다른 기능은 반응하지 않는다). `로그를 이벤트로 올리기`는 반영 규칙을 거꾸로 따라 실제 이벤트를 쏜다 — 같은 이벤트를 받는 다른 로그 · 도전과제도 반응한다 |
| 도전과제 | 지금 › 도전과제 | `도전과제 조건 채우기`(부족한 로그를 실제 이벤트로 채우고 트리거 이벤트를 쏜다 — 못 채우면 까닭을 알린다) · `도전과제 달성`(로그 · 이벤트 없이 달성만) · `도전과제 처음으로`(달성 표시만 지운다) |
| 이벤트 쏘기 | 명령 › `이벤트 일으키기` | `[GameEvent]`의 값을 채워 1~1000번 쏜다. 매개변수 없는 생성자가 없는 이벤트는 만들 수 없다 |
| 기다리는 선택(`Game.Ask`) | 명령의 맨 위 | 후보를 골라 답한다. 화면이 아직 없어도 된다 |
| 원인 찾기 | 기록 | 행동 · 이벤트의 차례. 줄을 누르면 그 일로 바뀐 것, 실패했으면 까닭. 고리 버퍼 기본 4096줄(`SessionOptions.JournalCapacity`) |

- 테스트로 쏜 행동 · 통합 모니터에서 고친 것은 공개 범위 "개발자" 행동이다. 도전과제 달성 · 보상은 Undo해도 유지된다.
- 행동이 **안 됨**으로 보이는데 본문에 문제가 없으면 그 행동 안에서 쏜 이벤트를 받는 쪽(`Subscribe` · 트리거 결과)이 예외를 던진 것이다. 그 앞의 이벤트를 본다.
- Undo 보관 수(Bootstrap, 새 DB 기본 200)를 넘은 행동은 되돌릴 수 없다.
- Undo · `Modify` 경고의 대응은 `Modules/Testing-Assets.md` 6절.

**기본 명령**: 세션(**Undo** · **이번 판 수치 초기화**) · 저장(**프로필 저장** · **프로필 삭제** · **판 저장** · **판 불러오기** · **새 판** = `GBibleRuntime.StartNewRun`) · 시간(**일시정지 / 재개** · **1프레임 진행** · **배속 0.25·1·2** · **현실 시각 +1시간 · +1일 · 지금으로**). 현실 시각 명령(`TestClock`)은 `Game.Now`를 옮긴다 — 개발 빌드·에디터에서만, 플레이마다 0으로, Undo로 돌아가지 않는다. Steam이 연결되면 "Steam" 분류가 더해진다.

**개발 명령**(`DebugCommandData` — 항목 하나 = 명령 하나, 코드로 거는 `session.Debug.Register`)을 만드는 법은 `Modules/Testing-Assets.md` 3-2.

**코드로 쓰는 API**

- `session.Journal.Append(JournalKind, 시스템 이름, 메시지)` — 기록에 한 줄(`Warning`·`Error`는 화면 세션이면 콘솔에도 "[MomoiProject] …"). `using (journal.Cause(id)) { … }` — 그 범위의 줄을 `id` 줄의 결과로 묶는다. 읽기: `Entries` · `Find(id)` · `CauseChain(id)` · `Consequences(id)` · `LastId` · `Count` · `Capacity` · `Appended`.
- `session.SimulateEvents(이벤트들, 이유)` — 이벤트 목록을 행동 하나로 쏜다. `session.TrySimulateStat(로그 ID, 양, out 설명, out 오류)` · `session.TrySimulateAchievement(도전과제 ID, out 오류)` — 위의 명령과 같다. `EventSimulator.Create(형식, 이름→값)` — 이벤트 객체를 필드 이름으로 만든다.

## 11. 필드 규칙

필드마다 **필수 · 스프라이트 틀 · 미리보기 크기**를 정하는 설정(`FieldRuleData`, 숨은 종류). AI가 반영 스크립트로 항목을 만든다.

| 칸 | 뜻 |
|---|---|
| `targetType` · `field` | 규칙을 붙일 클래스(전체 이름)와 필드 이름. 규칙은 이것으로 찾으므로 ID는 겹치지만 않으면 된다 |
| `required` | 필수(비어 있으면 DB 검증 오류 — 빌드를 막는다) |
| `spriteFrame` · `previewSize` | 스프라이트 틀 · 미리보기 크기(틀의 크기 이름, 기본 "원본 그대로") |
| `source` · `dataType` | 값 출처(키워드 / DB 항목 / 플레이어 데이터 / 자유 입력). 새로 정할 때는 규칙이 아니라 코드 어트리뷰트로 한다(아래) |

- 값 출처는 코드 어트리뷰트로: `[Keyword(typeof(그룹))]` · `[DataRef(typeof(DB 종류))]` · `[PlayerDataRef]` · `[StatRef]` · `[AchievementRef]` · `[EventTypeRef]` · `[IntentTypeRef]`. 통합 모니터에서 그 목록 가운데 고른다.
- 필수 검사는 빈 글자·빈 오브젝트 참조·빈 `[SerializeReference]`·빈 목록을 "비었음"으로 본다(숫자 0은 아니다). 오류 예: "필수 값 'Rarity'(value.rarity)이 비어 있습니다."
- 런타임은 시작할 때 '필수' 규칙을 저장소에 등록한다(`session.Data.Require(형식, 필드)`). 플레이어 데이터 안의 그 형식 객체에서 필드가 비면 기록 경고 "필수 값이 비어 있습니다: 이름 › 경로"와 통합 모니터 › 지금의 "비어 있는 필수 값". 코드로도 더하고(`Require`) 읽는다(`MissingRequired`).
- 코드에서 필드 이름을 바꾸면 규칙도 다시 정한다(검증 "'형식'에 '필드' 필드가 없습니다(이름이 바뀌었는지 확인).").

## 12. 스프라이트 틀

원본 일러에서 잘라 쓸 크기(스탠딩·아이콘 …)를 용도마다 틀 파일 하나의 크기 표로 정한다(`SpriteFrameData`). 화면의 프레임은 그림의 피벗으로 맞추는 것이 기본이고(`Modules/UI-List.md` 4절), 이것은 그림이 아주 많아 작게 구운 것만 메모리에 올려야 하는 프로젝트만 쓴다. 중심은 그 그림의 피벗에 맞춘다. 굽기·맞춤·표는 작업본을 거치지 않고 바로 에셋에 쓴다.

- **틀 만들기**(AI): 요청을 받아 반영 스크립트로(`EditorDatabase.Staging.Add(typeof(SpriteFrameData), "character")`). 크기도 말을 받아 AI가 고친다: 이름(영문 소문자로 시작) · 가로 · 세로(px, 8~8192). 표를 고치면 이 틀로 자른 원본이 다시 구워지고, 크기를 빼면 구운 이미지는 `MomoiProjectBackups/<시각>-sprites/`로 옮겨진다.
- **원본 넣기 · 맞춤**: 개발자가 그림을 주면 AI가 정리해 두고 `Editor.request`에 `그림 맞추기 <틀 ID> <그림 경로>`를 적어 맞춤 창을 연다. 개발자가 중심 · 배율을 **공통** 또는 크기마다 예외 촬영으로 맞추고 **적용 (모든 크기 굽기)**을 누른다.
- 결과: PNG `Assets/MomoiProject/Data/Sprites/<틀>/<크기>/<원본>_<GUID 앞 8자>_<크기>.png`, 맞춤 기록 `Assets/MomoiProject/Data/Resources/MomoiProject/SpriteSpecs.asset`(게임 중에도 읽는다).
- **필드에 연결**: 필드 규칙의 `spriteFrame`·`previewSize`(AI가 반영 스크립트로).
- 예외 촬영이 걸린 크기의 가로·세로가 바뀌면 경고 "크기가 바뀌어 예외 촬영을 확인해야 합니다(…)" — AI가 `그림 맞추기`로 그 원본을 다시 열고 개발자가 확인한다.
- 같은 원본은 맞춤도 틀도 하나다(다른 틀에 넣으면 그 틀로 옮겨 가고, 예전 틀로 구운 이미지는 백업 폴더로). 다른 크기가 필요하면 지금 틀에 크기를 더한다.

```csharp
image.sprite = SpriteSpecs.Get(item.icon, GameIds.SpriteSize.Character.Icon);   // 구운 이미지, 없으면 원본(굽기 전에도 화면이 깨지지 않는다)
```

`SpriteSpecs.Has(원본, 크기)` · `SpriteSpecs.ClearCache()`. 상수: 크기 `GameIds.SpriteSize.틀.크기`, 틀 `GameIds.SpriteFrame.틀`.

## 13. 검증

컴파일한 뒤와 DB가 바뀔 때마다 저장된 항목 전체를 검사한다(플레이 중에는 쉰다). 결과는 두 곳에 나온다.

- 개발자: 통합 모니터의 `DB 오류 n`과 'DB' 칸(`Modules/Hub-Board.md` 6절).
- AI: `Logs/MomoiProject/DbStatus.txt`. 첫 줄이 "상태: 검증 통과"인지 본다. '적용 전' 변경에서 나는 문제와 `GameData`를 상속하지 않은 ScriptableObject도 여기 적힌다.

**오류가 하나라도 있으면 빌드가 막힌다.** 저장된 데이터만 본다. '적용 전'이 남아 있으면 빌드 전에 **그대로 빌드** / **빌드 취소**를 묻는다(배치 모드는 경고만).

| 메시지(요약) | 고치는 법 |
|---|---|
| ID가 없습니다 / 형식 오류 | ID 바꾸기(6절 규칙) |
| ID '…'가 n개 항목에서 중복됩니다 | 복제한 에셋이거나 대소문자만 다르다. 하나를 바꾸고 바꾼 쪽을 가리킬 칸은 다시 고른다 |
| 생성 코드 이름(GameIds의 …)이 같습니다 | 점·대문자 자리만 다른 ID. 하나를 바꾼다 |
| 출시 뒤 '…'(으)로 바꾼 예전 ID입니다 | 이 항목의 ID를 바꾼다 |
| 필드: 없는 (종류) '…'를 가리킵니다 / '…'은(는) (클래스) 인스턴스가 아닙니다 | 다시 고르거나 그 항목을 먼저 만든다 |
| 값 틀 '{balance:…}'의 밸런싱 값이 없습니다(오류) / '{data:…}'·'{count:…}'의 플레이어 데이터가 없습니다(경고) | 틀 글자를 고친다(밸런싱 값이 없으면 그 결과가 도는 행동 전체가 실패한다) |
| (종류)이(가) 선택되지 않았습니다(경고) | 빈 참조. 고르거나 둔다 |
| 필수 값 '…'이 비어 있습니다 | 값을 채운다(11절) |
| 키워드 그룹 …에 없는 키워드입니다 | 다시 고르거나 코드에 키워드를 더한다 |
| 이 칸에서는 '…' 트리거/결과를 쓸 수 없습니다 / 결과가 '…' 하나로 고정된 칸인데 n개입니다 | 허용된 블록으로, 하나만 |
| 조건이 아무 값도 관찰하지 않아 발동할 수 없습니다 | 조건 코드를 고친다 |
| 도전과제 순환 참조 | 한쪽 조건을 바꾼다 |
| 이 항목에 [BindTo] 코드가 n개 연결되어 있습니다(경고) | 하나로 합친다(순서가 정해지지 않는다) |
| 저장 변환의 경로 모양 · 옮길 수 없습니다 | `Modules/Save-Settings.md` 8절 |
| 미리보기 크기가 틀에 없습니다 / 예외 촬영을 확인해야 합니다(경고) | 12절 |
| 검증 중 오류 / 참조 검사 중 오류 | 그 항목의 `ValidateData`·Block `Validate`가 예외를 냈다 |

- 메시지의 '필드'는 `보이는이름(변수이름)`이다. 코드로 만든 Block·DB 종류는 `Validate`·`ValidateData`로 같은 방식의 메시지를 낸다.
- 종류별 검증 문구(로그·플레이어 데이터·인스턴스·상태 효과·패시브 효과·설정 …)는 그 모듈 문서에 있다.

## 14. 그 밖의 설정

- 에디터 코드(반영 스크립트 안)에서 부르는 것: `GameIdsGenerator.Generate(force: true)` · `ScreenSetup.Ensure()` · `TestSceneSetup.Ensure(…)` · `GameSceneSetup.Ensure(…)`.
- 내 코드 범위(통합 모니터가 이벤트 · 행동을 찾고, 저장할 수 있는 형식을 모으는 범위)는 창이 없다. 기본(이 프로젝트의 코드, Unity·패키지·라이브러리·Plugins 제외)으로 충분하고, 바꿀 때는 `ProjectSettings/MomoiProject/ProjectCode.json`(쓸 폴더 · 뺄 폴더 · 뺄 네임스페이스).

## 15. 주의할 점

- 반영 스크립트가 돌지 않음 → 프로젝트에 컴파일 오류가 있다(새 함수가 읽히지 않는다), 함수가 static·매개변수 없음이 아니다, 버전 글자를 그대로 두었다, Unity가 새로 읽지 않았다(`RunTests.request`).
- 플레이에 DB 변경이 안 보임 → '적용 전'이다(런타임에 없다). `DbStatus.txt`에서 까닭을 본다.
- 통합 모니터에서 고친 값·쏜 이벤트는 행동 하나라 Undo된다. 저장·네트워크로 보내지 않는다(개발용).
- 일시정지 중에도 프레임 끝의 Sync와 도전과제 확인은 계속된다.
