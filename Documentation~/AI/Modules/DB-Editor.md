# DB 창 · 모니터 · 필드 규칙 · 스프라이트 틀

`MomoiProject → DB`(게임 데이터를 만들고 고치는 창)와 `MomoiProject → 모니터`(플레이 중인 세션을 보고 조작하는 창), 그리고 필드 규칙·스프라이트 틀을 다룬다.
AI는 두 창을 볼 수 없다. 항목은 **DB 반영 스크립트**로 만들고, 상태는 파일(`Logs/MomoiProject/DbStatus.txt`·`Logs/Editor.log`)로 읽는다. 개발자는 DB에서 읽고 값을 바꾸며, 모니터로 테스트한다.
DB 항목을 만들거나 고칠 때, DB 종류를 새로 만들 때, 검증 오류를 고칠 때 읽는다. 한 응답 안의 박자(반영 스크립트 → 새로 읽기 → 상수를 쓰는 코드)는 `Modules/Core.md`의 박자를 따른다.

## 1. 핵심 규칙

- [필수] `Staging.Work(항목)`이 돌려준 작업본을 고친다. 넘긴 원본 에셋을 직접 고치지 않는다(작업본을 거치지 않으면 저절로 적용·섞임 검사·`GameIds` 맞추기를 지나지 않고, 디스크에 남는다는 보장도 없다).
- [필수] 구조를 고칠 때(`Work`)도 숫자 칸은 덮지 않는다(개발자가 맞춘 값).

## 2. DB 창의 구성

- 메뉴 `MomoiProject → DB`. 왼쪽 사이드바에 그룹별 탭(탭 옆 숫자 = 항목 수, 오류가 있으면 "n · 오류 m"), 그 아래 "저장 안 된 변경 n건"(**저장  Ctrl+S** · **되돌리기**)과 검증 상태("검증 통과" / "경고 n건" / "검증 오류 n건 · 빌드가 막힙니다"). `GameData`를 상속하지 않은 ScriptableObject가 있으면 "등록되지 않은 데이터 타입 n개".
- 같은 내용(+ '적용 전' 변경)이 **`Logs/MomoiProject/DbStatus.txt`**에 쓰인다(DB 창이 닫혀 있어도 컴파일 뒤·DB가 바뀔 때 다시). AI는 이 파일의 첫 줄 "상태: 검증 통과"를 본다.

| 그룹 | 탭(종류) | 만드는 곳 |
|---|---|---|
| 시작 파일 | Bootstrap(세션 옵션 — `GameDatabase` 에셋) | 화면에서 고치면 바로 저장. **cs 열기**로 `Client/Bootstrap.cs`(`Modules/Setup.md` 5절) |
| 요소 | 키워드(`[KeywordGroup]` 코드) · 클래스(`[Serializable]` 클래스·DB 종류, 읽기 전용) · 로그(`StatData`) · 이벤트(`[GameEvent]`, 읽기 전용) · 플레이어 데이터(`PlayerDataEntry`, **cs ↗**로 `PlayerData.cs`) · 설정(`SettingData`) | 키워드·클래스·이벤트는 코드, 나머지는 DB |
| DB | 액티브 효과(`AbilityData`) · 상태 효과(`StatusData`) · 패시브 효과(`PassiveData`) — 선택 요소(템플릿에서 들임) · 밸런싱 값(`BalanceData`) · 가중치 표(`WeightTableData`) · 화면(`ScreenData`) · 인스턴스(`InstanceData`) · 프리팹(`PrefabData`) | DB |
| 데이터 | 프로젝트가 만든 DB 종류(7절) | DB |
| 개발 | 도전과제(`AchievementData`) · 개발 명령(`DebugCommandData`) · 저장 변환(`SaveMigrationData`) · 화면 설정(`ScreenSettingsData`, 하나) | DB |
| 선택 기능 | 다이얼로그 시스템(기능 활성화 · 이야기 설정 · 대화 배경) · 인벤토리 시스템 · 입력(키 바꾸기) · Steam(기능 활성화 · DB › Steam, 하나) | 그룹 첫 줄 **기능 활성화**. AI는 `Features.json`(`Modules/Setup.md` 9절) |
| Dev | `Assets/Dev` 바로 아래 폴더마다 탭 하나(그 폴더의 모든 에셋, 깊은 폴더는 접는 묶음) | Project 창에서 정리. 스프라이트 틀 파일도 여기 보인다 |

- 숨겨진 종류: 필드 규칙(`FieldRuleData`, 클래스 상세에서 정한다 — 11절). 다이얼로그의 지도 · 장면 · 연출 묶음은 DB 종류가 아니라 에셋이다(씬 모니터에서 고친다).
- **빈 탭 숨기기**: 'DB' 그룹의 로직 종류와 `[Database(HideWhenEmpty = true)]` 종류(도전과제·로그)는 항목이 없으면 탭이 숨는다. AI가 항목을 만들면 나타난다.
- **선택 요소**(상태 효과·패시브 효과·액티브 효과)는 프로젝트가 템플릿에서 클래스를 들여야 탭과 그 요소의 기본 Block·이벤트가 보인다(`Modules/Stats-Abilities.md`).
- 클래스·이벤트 탭은 `Assets/MomoiProject/Code` 안의 것만 이름순 한 목록으로 보인다(폴더 경로는 보이지 않는다). 라이브러리·선택 기능의 클래스는 그 종류 탭 머리의 **필드 연결**로 연다.

**폴더 목록**(모든 탭 공용) — 항목 줄에 "오류", "새 항목 · 적용 전" / "변경 · 적용 전" 배지가 붙는다.

- 폴더의 뜻: 키워드 탭은 **그룹**, 그 밖의 종류는 **정리용**(게임 동작·디스크 위치와 상관없다 — `ProjectSettings/MomoiProject/CodexFolders.json`). 폴더 정리도 Ctrl+S로 적용된다.
- 검색 칸: ID(키워드는 상수 이름도)·폴더 이름. **`invalid`**는 검증 오류가 있는 항목만.
- **CSV**(맨 위 폴더 줄의 **CSV로 내보내기…** / **CSV 가져오기…**, 인스턴스 탭은 값의 클래스마다): 한 줄 = 항목 하나(첫 칸 `id`), 칸 = 단순 필드(묶음 필드 안쪽 `curve.step`, 목록 `entries[0].weight`·`tags[1]`). Block 칸은 빠진다. 가져온 것은 작업본('적용 전')으로 들어간다. 잠긴 종류는 없는 id를 건너뛴다 — **로직 쪽 새 항목은 CSV가 아니라 반영 스크립트로 만든다.** UTF-8이 아닌 파일은 읽지 않는다.

## 3. 저장 흐름 — 작업본 · Ctrl+S · '적용 전'

DB에서 한 모든 변경은 **작업본**(메모리 사본)에 모였다가 **Ctrl+S**(또는 사이드바 **저장**)로 한 번에 에셋에 쓴다. 아직 Unity에 적용되지 않은 상태가 **'적용 전'**이다. DB는 코드를 고치지 않는다.

- Ctrl+S는 확인 없이 저장한다(콘솔 "[MomoiProject] 저장했습니다: DB 항목 n건, …"). 막히거나 일부가 실패하면 경고 "[MomoiProject] 저장하지 못한 DB 변경이 남아 있습니다 …"와 함께 "저장 안 된 변경"이 남는다.
- 저장하지 않고 DB 창을 닫거나·플레이를 시작하거나·Unity를 끄면 "DB에 저장 안 된 변경" 창(**저장** / **취소** / **되돌리기**)이 뜬다. 작업본은 도메인 리로드 뒤에도 남지만 Unity를 닫으면 사라진다.
- 저장할 때 **적용한 뒤의 모습을 먼저 본다.** 두 항목이 같은 ID(대소문자만 달라도)가 되거나 출시 뒤 예전 ID를 다른 항목이 다시 쓰게 되면 **아무것도 적용하지 않는다**(콘솔 오류 "[MomoiProject] 저장하지 못했습니다 — 아무것도 적용하지 않았고 변경은 그대로 남아 있습니다. …" 아래 항목마다 까닭).
- 문제가 없으면 차례로: 지운 항목을 휴지통으로 → 작업본 내용(ID 포함)을 에셋에 → 에셋 파일 이름 → 출시 이력·이름 텍스트(`<ID>.name`)·씬 흐름의 플레이어 데이터 키 → 새 항목 에셋(`Assets/MomoiProject/Data/<종류 폴더>/<ID>.asset`, 종류 폴더는 영어 `Ability`·`PlayerData` …) → 폴더 정리, `GameDatabase`·`GameIds.cs` 갱신(`GameIds.cs`는 적용된 항목만으로 만든다). 하나가 실패하면 그것만 남기고 알린다.
- **바로 적용되는 것**(작업본을 거치지 않음): 스프라이트 굽기·맞춤·틀의 크기 표, 프리팹 컴포넌트 수정, 선택 기능 켜고 끄기, Bootstrap 칸, 보기 설정·배치 같은 화면 설정, 씬 모니터의 지도 · 장면 편집.
- '적용 전' 항목은 런타임(`GameDatabase`)과 `GameIds`에 없다. 빌드에도 저장한 데이터만 들어간다(검증도 저장한 데이터만 본다 — 13절).
- **저장(적용)은 Ctrl+Z로 되돌리지 않는다.** 저장 전 변경은 **되돌리기**로 버린다.

## 4. 구조 잠금

DB 창은 기본으로 구조를 잠근다(`EditorPolicy`). 개발자는 값만 바꾸고, 구조는 AI에게 말로 요청한다.

| 잠김(구조 — AI에게 요청) | 열림(값 — 개발자가 바꾼다) |
|---|---|
| 블록(트리거·조건·결과·효과·대상) 더하기·빼기·바꾸기·순서, 조건식 조립(AND/OR·괄호·NOT) | 문장 안의 값 칸: 숫자 · 고르는 값(enum·키워드) · 참조 드롭다운 |
| 규칙 줄(`TriggerRule`·블록이 든 요소) 더하기·빼기 | 데이터 목록·딕셔너리의 줄 더하기·빼기. **데이터 줄**(`[DataRow]` — 가중치 표 항목 줄·패시브 효과 보정 줄)은 Block 칸을 품어도 줄 더하기·빼기가 열린다(줄 안의 Block 칸은 잠김) |
| 인스턴스의 기능 필드 붙이기·떼기 | 인스턴스·항목의 값 |
| 로직 쪽 항목 추가·삭제·ID 바꾸기, 키워드 만들기·지우기, 코드를 고쳐야 하는 연결(`[Hide]`·키워드 그룹 연결) | 폴더 정리 · CSV 가져오기 · 스프라이트 틀 · 필수 체크 |

- **개발자가 만드는 종류**(`[Database(…, DeveloperAuthored = true)]` — 스프라이트 틀, 프로젝트의 레벨 배치 종류)는 추가·삭제·ID 바꾸기가 열리고, 그 에셋 안의 구조(Block·조건식·결과 목록·규칙 줄)도 개발자가 짠다(`EditorPolicy.CanEditStructureOf(에셋)`). 레벨 배치처럼 개발자가 늘리고 줄일 데이터는 인스턴스가 아니라 이런 종류로 둔다.
- 잠긴 종류의 머리에는 "값을 바꿉니다(추가·삭제·구조는 AI에게)"가 보이고 **+ 새로 만들기**·**삭제**가 없으며 상세 창 제목(ID)을 고칠 수 없다.
- 잠금을 푸는 메뉴: **MomoiProject › 개발 › 구조 편집 열기(라이브러리 개발용)**(이 컴퓨터에만, 기본 꺼짐).

## 5. DB 반영 스크립트 — AI가 항목을 만드는 절차

**함수** — `Assets/MomoiProject/Code/Editor`(에디터 어셈블리)의 **매개변수 없는 static 함수**에 `[DbSeed("버전")]`(네임스페이스 `GBible.EditorTools`). 모양이 틀리면 경고 "[DbSeed] '…'는 매개변수 없는 static 함수여야 합니다." 파일은 보통 `Editor/Seeds/<주제>Seeds.cs`.

- 내용을 바꾸면 버전 글자를 바꾼다(`"1"` → `"2"`). 기록(`ProjectSettings/MomoiProject/DbSeeds.json`)과 버전이 다른 함수만 돈다.

**함수 안에서 쓰는 것**(`EditorDatabase.Staging`)

| 호출 | 하는 일 |
|---|---|
| `Add(typeof(종류), "id")` | 새 항목(메모리)을 돌려준다. 그 객체의 칸을 채운다. ID가 규칙에 어긋나거나 **어느 종류에서든** 이미 쓰는 ID면 `ArgumentException` — 그래서 먼저 `EditorDatabase.Instance.FindById(id) == null`을 본다('적용 전' 항목도 찾는다) |
| `Work(항목)` | **작업본(사본)을 돌려준다.** 돌려받은 객체를 고친다(1절) |
| `Remove(항목)` | 지우기. 그 ID의 `GameIds` 상수를 쓰는 코드도 같이 지운다 |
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
3. **반영 스크립트가 바꾼 것은 모두 저절로 적용된다** — 새 항목 · 고치기 · 지우기 · ID 바꾸기, 그리고 반영 스크립트 안에서 부른 도구(`ScreenSetup.Ensure`·`FontSetup` …)의 고치기까지. 에셋이 생기거나 바뀌고 `GameDatabase`가 맞춰지며 콘솔·DB 창에 "[MomoiProject] DB 반영 스크립트가 바꾼 것 n개를 적용했습니다: …". ID가 겹치는 등으로 적용하지 못한 것은 '적용 전'으로 남는다.
4. 적용된 것으로 `GameIds.cs`가 다시 쓰이고 Unity가 한 번 더 컴파일한다. **그 상수를 쓰는 코드는 이 뒤에 쓴다**(먼저 쓰면 컴파일 오류로 1단계가 막힌다).
5. **예외 — 개발자의 저장 안 한 작업본과 섞인 때**: 개발자가 DB 창에서 고치다 저장하지 않은 항목을 반영 스크립트도 고치면 AI 것만 떼어 적용할 수 없다. 그 번의 고치기·지우기는 '적용 전'으로 남고(새 항목은 적용) 경고 "[MomoiProject] DB 반영 스크립트가 개발자가 고치던(저장 안 한) 항목도 고쳐 … '적용 전'으로 남겼습니다: <ID> — DB에서 보고 Ctrl+S로 적용하세요."가 뜬다. 이때만 보고에 Ctrl+S 요청을 적는다. 개발자가 고치던 다른 항목은 건드리지 않는다.

**기록** — 남은 '적용 전'이 없으면 바로 "이 버전은 돌았다". 남았으면 Ctrl+S로 적용할 때 기록하고, 버리면(되돌리기) 다음 컴파일 뒤 다시 돈다. 함수가 예외를 던지면 오류 "[MomoiProject] DB 반영 스크립트 '…'(버전 n)가 실패했습니다: …"를 남기고 기록하지 않는다(다음 컴파일 뒤 다시 돈다). 던지기 전에 `Add`한 항목은 적용되므로 '이미 있으면 건너뛰기'로 이어 가게 쓴다.

**메뉴** — **MomoiProject › 개발 › DB 반영 스크립트 — 바로 적용**(체크, 기본 켬)을 끄면 반영 스크립트가 바꾼 것을 모두 '적용 전'으로 둔다(`ProjectSettings/MomoiProject/DbSeedOptions.json`, 칸 이름 `autoApplyNew`). **MomoiProject › 개발 › DB 반영 스크립트 모두 다시 돌리기**는 기록과 상관없이 모두 돌린다(이미 있으면 건너뛰므로 안전하다).

**확인과 보고** — `DbStatus.txt` 첫 줄 "상태: 검증 통과"와 '적용 전' 남은 것, `Logs/Editor.log`의 반영 스크립트 결과·`[MomoiProject]` 경고. 보고에는 적용된 것과 '적용 전'으로 남은 것(있을 때만 Ctrl+S 요청)을 적는다.

## 6. 항목 ID — 규칙 · 바꾸기 · 지우기

- **ID 규칙**(`IdRules`): 영문 소문자로 시작, 영문·숫자만, 단어 사이는 대문자(lowerCamelCase), 분류는 점(.). 64자 이하. 예: `playerGold`, `player.inventory`, `ability.fireball`.
- **ID는 모든 종류를 통틀어 하나다**(퀘스트 `fireball`과 액티브 효과 `fireball`은 함께 있을 수 없다). 대소문자만 다른 ID도 같은 ID다. 같은 종류 안에서 점·대문자 자리만 달라 생성 이름이 같아지는 ID도 안 된다(`bossDragon`·`boss.dragon` → 둘 다 `BossDragon`). 같은 대상에 딸린 다른 종류 항목은 `potion.fx`처럼 갈래를 붙인다(`Modules/Naming.md`). 인스턴스 ID에 `instance.` 접두어를 붙이지 않는다.
- 항목은 **ID로만 식별**한다(표시 이름 필드가 없다). 플레이어에게 보일 이름은 텍스트 `<ID>.name`.
- **ID 바꾸기**(반영 스크립트 `Rename`, 개발자는 상세 창 제목): 가리키는 참조 칸(`[DataRef]`·플레이어 데이터 키 칸 …)의 작업본이 함께 바뀐다. 적용은 저장할 때 — 에셋 파일 이름·`GameIds`·이름 텍스트(모든 언어 표)·씬 흐름의 키가 함께 바뀐다. 서로 바꾸기(a ↔ b)·비운 ID 다시 쓰기도 맞다.
- 값 틀 글자 안의 ID(`{balance:…}`·`{data:…}`)는 ID 바꾸기가 따라가지 않는다 — 직접 고친다(13절).
- 같은 ID 항목이 둘이면(Project 창에서 복제) 참조는 옮기지 않는다(남은 항목을 그대로 가리킨다). 바꾼 쪽을 가리켜야 할 칸은 다시 고른다.
- **출시 뒤**(`출시됨 (저장 호환 유지)`)면 저장할 때 이름 바꾸기 이력이 남아 예전 이름의 저장 값을 이어받는다. 그래서 이력의 예전 ID와 이번에 바꾸는 중인 항목의 예전 ID는 **다른 항목이 쓸 수 없다**. 같은 항목이 예전 이름으로 돌아가는 것은 된다(`Modules/Save-Settings.md` 7절).
- **지우기**: 가리키는 곳이 있으면 지울 수 없다("삭제할 수 없습니다", 사용처 최대 10곳). 저장하면 에셋이 휴지통으로 간다. 프리팹 항목은 DB에서 지우지 않는다(Project 창에서 프리팹을 지우면 항목이 정리된다).
- ID가 없는 에셋(`Create` 메뉴로 만든 것)은 저절로 ID가 붙는다(파일 이름을 쓸 수 있으면 그것, 아니면 접두어 + 번호).

## 7. DB 종류 만들기(코드)

- **`GameData` 상속** — 이것만으로 "데이터" 그룹에 탭이 생긴다. 추상 클래스·제네릭 정의·테스트 어셈블리의 종류는 나오지 않는다. 숨기려면 `[HideInDatabase]`.
- **`[Database(표시 이름, Group, Order, IdPrefix, Hidden, Page, DeveloperAuthored, Single, HideWhenEmpty)]`** — 탭 이름·그룹(비우면 "데이터", 기본 종류는 `요소`·`DB`·`개발`)·순서, 새 ID 앞부분(없으면 클래스 이름에서: `MonsterData` → `monster`), 사이드바 숨김, 전용 화면 키, 개발자가 만드는 종류(레벨 배치 종류만 켠다), 하나만 두는 설정, 비면 탭 숨김.
- **`[DataRef(typeof(X))]`** — string(또는 `List<string>`) 필드가 X 항목의 ID다. 칸이 드롭다운이 되고, 검증이 없는 ID를 찾고, ID를 바꾸면 따라 바뀌며, 가리키는 곳이 있는 항목은 지울 수 없다.
- **`ValidateData(IValidationContext)`** — 항목 고유 검증. `context.Error(...)`는 빌드를 막고 `context.Warning(...)`은 표시만.
- 칸의 이름표는 **코드의 변수 이름**이다. `[FieldLabel("설명")]`은 마우스를 올리면 보이는 설명이다.
- `[ShowIf(nameof(형제 칸), 값…)]`은 형제 칸 값에 따라 칸을 숨긴다(값 여럿 = 그중 하나일 때). 상세 창 맨 위·묶음 필드 안·목록 줄·블록 안·조건식·값 탐색기 모두 같다. `[Hide]`는 늘 숨김.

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

## 8. 상세 창

항목·클래스를 누르면 열린다(개발자가 값을 바꾸는 곳).

- 제목 = ID, 부제 = 종류(새 항목이면 "새 항목(적용 전)"). 도전과제·액티브 효과·로그는 요약 줄("트리거"·"결과" / "방식"·"반영").
- `[BindTo]`로 연결된 항목은 결과가 "코드: 클래스·함수 이름"으로 보이고 그 칸은 잠긴다.
- 트리거·조건·결과의 문장은 자연어로 보이고 **Alt**를 누르면 코드식으로 보인다. 검증 문제는 위에 알림으로, 필드 이름이 든 문구면 그 칸도 빨간 이름표.

## 9. 탭별 요점

기능 자체는 각 모듈 문서가 다룬다. 여기는 DB 쪽 요점만.

| 탭 | 요점 |
|---|---|
| 키워드 | 원본은 코드 `[KeywordGroup("표시 이름")] static class` + `const string`(새 그룹은 `Assets/MomoiProject/Code/Rules/Keywords/그룹이름.cs`). 탭은 읽기만, "연결된 필드" 칩을 보인다. 필드 연결은 `[Keyword(typeof(그룹))]`. 키워드 ID는 모든 그룹을 통틀어 겹치지 않게. 그룹 클래스를 지우거나 이름을 바꾸면 쓰는 필드가 컴파일 오류 — 함께 고친다(`Modules/Data.md`) |
| 클래스 | 읽기 전용. 클래스 상세: 필드마다 이름·형식, 키워드 그룹(보기만), `[Hide]`·`[ShowIf]`·기능 필드 안내, 에디터 설정 **스프라이트 틀**·**미리보기 크기**·**필수**(11절) |
| 로그 | `StatData`. `scope`(이번 판/누적) · `aggregate`(합계·최고치·최저치·마지막 값) · `triggers`(트리거는 "이벤트 받기"만, 결과는 "로그에 기록" 하나 고정) (`Modules/Progress-Balance.md`) |
| 플레이어 데이터 | `zone`(`Session`/`Meta`) · `valueType` · `defaultValue`(단순 값만, 클래스·컬렉션은 클래스 초기값). `run`·`profile`은 시작 설정이 만든다 |
| 인스턴스 | `instanceType`을 고르면 `value`에 빈 객체가 생긴다. 기능 필드(비어 있을 수 있는 `[SerializeReference]`)는 **+ 기능**으로 붙인다 — 구조라 잠김(AI가 반영 스크립트로) |
| 프리팹 | `prefab` 칸. 컴포넌트 수정은 바로 적용. 프리팹이 없어져도 다른 항목이 가리키거나 고치는 중이면 지우지 않고 두고 경고 "프리팹이 없습니다(…)" |
| 개발 명령 | `DebugCommandData`(ID 앞부분 `command`). `Modules/Testing-Assets.md` 3-2 |
| 저장 변환 | `SaveMigrationData`(ID 앞부분 `migration`). `Modules/Save-Settings.md` 8절 |
| 상태 효과 · 패시브 효과 · 밸런싱 값 · 가중치 표 · 화면 · 설정 | ID 앞부분 `status`·`passive`·`balance`·`table`·`screen`·`setting`, 상수 `GameIds.Status`·`Passive`·`Balance`·`WeightTable`·`Screen`·`Setting`. 밸런싱 값·가중치 표는 플레이 중에 고치면 저장 전이라도 0.5초 안에 게임에 반영된다. 상태 효과·패시브 효과 ID에 `[BindTo]`를 붙이면 `outcomes` 칸만 잠긴다 |

## 10. 모니터 — `MomoiProject → 모니터`

플레이 중에 열면 0.25초마다 새로 그린다. AI는 이 창을 볼 수 없다: Journal의 경고·오류는 화면 세션에서 콘솔(`Logs/Editor.log`)로 나가고, 규칙은 규칙 테스트, 화면·흐름은 플레이 요청으로 확인한다. **AI가 만드는 것은 이 창에서 쓸 개발 명령과 테스트 상황이다**(`Modules/Testing-Assets.md` 3절).

- 머리 줄 "시드 n · 틱 n · n초 · Undo할 수 있는 행동 n · 기록 n/4096"(필수 값이 비면 "필수 값 비어 있음 n"), 시간 조절(**일시정지/재개** · **1프레임** · 배속 **0.25× · 0.5× · 1× · 2× · 4×**, `GameTime` — `Modules/Actions-Time.md`), **Undo**. 멀티면 **세션 고르기**(서버 · 이 화면 · 화면 없는 클라이언트 · 방마다).

| 탭 | 하는 일 |
|---|---|
| 타임라인 | 통합 기록(Journal). 묶어 보기(원인별)/시간순, 값 하나로 거르기, 종류 칩, 줄을 고르면 "인과 관계". 고리 버퍼 기본 4096줄(`SessionOptions.JournalCapacity`) |
| 데이터 | 판 데이터(세션 구역) · 프로필 데이터(메타 구역) · 로그 · 도전과제 달성 · "필수 값 비어 있음 (n)". 고친 값은 행동 하나("[개발] 모니터에서 … 고침")로 기록되어 Undo된다. 멀티 클라이언트 세션의 값은 고치지 않는다(서버를 골라 고친다) |
| 도전과제 | **트리거로 달성**(부족한 로그를 실제 이벤트로 채우고 트리거 이벤트를 쏜다 — 행동 하나) · **강제 달성** · **초기화**. 자동으로 못 채우면 이유를 알린다(그때는 강제 달성) |
| 로그 | **직접 수정**(값만 덮음) · **이벤트로 더하기/기록**(반영 규칙을 거꾸로 따라 실제 이벤트를 쏜다 — 같은 이벤트를 받는 다른 로그·도전과제도 반응) |
| 이벤트 | `[GameEvent]`의 값을 채워 1~1000번 쏜다(행동 하나 "[테스트] … — 모니터 이벤트 호출"). 매개변수 없는 생성자가 없는 이벤트는 만들 수 없다 |
| 행동 | 행동 로그(실행 / Undo됨 / 실패, 공개 범위). 실패한 줄에 마우스를 올리면 오류 |
| 명령 | 위에서부터 선택 대기 패널(`Game.Ask` 후보를 골라 **답하기**) → 테스트 상황 패널(**지금 저장** → `Assets/MomoiProject/Data/Tests/이름.json`, 누르면 불러오기 — `Modules/Testing-Assets.md`) → 분류별 명령 버튼 |

- 테스트로 쏜 행동·모니터 수정은 공개 범위 "개발자" 행동이다. 도전과제 달성·보상은 Undo해도 유지된다.
- 행동이 **실패**로 보이는데 본문에 문제가 없으면 그 행동 안에서 쏜 이벤트를 받는 쪽(`Subscribe`·트리거 결과)이 예외를 던진 것이다. 타임라인의 "행동 실패, 변경 취소: …" 앞 이벤트를 본다.
- Undo 보관 수(Bootstrap, 새 DB 기본 200)를 넘은 행동은 되돌릴 수 없다.
- Undo·`Modify` 경고의 대응은 `Modules/Testing-Assets.md` 6절.

**기본 명령**: 세션(**Undo** · **이번 판 수치 초기화**) · 저장(**프로필 저장** · **프로필 삭제** · **판 저장** · **판 불러오기** · **새 판** = `GBibleRuntime.StartNewRun`) · 시간(**일시정지 / 재개** · **1프레임 진행** · **배속 0.25·1·2** · **현실 시각 +1시간 · +1일 · 지금으로**). 현실 시각 명령(`TestClock`)은 `Game.Now`를 옮긴다 — 개발 빌드·에디터에서만, 플레이마다 0으로, Undo로 돌아가지 않는다. Steam이 연결되면 "Steam" 분류가 더해진다.

**개발 명령**(DB › 개발 › 개발 명령 `DebugCommandData` — 항목 하나 = 명령 탭의 버튼 하나, 코드로 거는 `session.Debug.Register`)을 만드는 법은 `Modules/Testing-Assets.md` 3-2.

**코드로 쓰는 모니터 API**

- `session.Journal.Append(JournalKind, 시스템 이름, 메시지)` — 기록에 한 줄(`Warning`·`Error`는 화면 세션이면 콘솔에도 "[MomoiProject] …"). `using (journal.Cause(id)) { … }` — 그 범위의 줄을 `id` 줄의 결과로 묶는다. 읽기: `Entries` · `Find(id)` · `CauseChain(id)` · `Consequences(id)` · `LastId` · `Count` · `Capacity` · `Appended`.
- `session.SimulateEvents(이벤트들, 이유)` — 이벤트 목록을 행동 하나로 쏜다. `session.TrySimulateStat(로그 ID, 양, out 설명, out 오류)` · `session.TrySimulateAchievement(도전과제 ID, out 오류)` — 모니터 버튼과 같다. `EventSimulator.Create(형식, 이름→값)` — 이벤트 객체를 필드 이름으로 만든다.

## 11. 필드 규칙

필드마다 **필수 · 스프라이트 틀 · 미리보기 크기**를 에디터에서 정하는 설정(`FieldRuleData`, 숨은 종류). 개발자는 DB › 클래스 → 클래스 상세의 필드 줄에서 정하고(라이브러리 종류는 탭 머리 **필드 연결**), AI는 반영 스크립트로 항목을 만든다.

| 칸 | 뜻 |
|---|---|
| `targetType` · `field` | 규칙을 붙일 클래스(전체 이름)와 필드 이름. 규칙은 이것으로 찾으므로 ID는 겹치지만 않으면 된다 |
| `required` | 필수(비어 있으면 DB 검증 오류 — 빌드를 막는다) |
| `spriteFrame` · `previewSize` | 스프라이트 틀 · 미리보기 크기(틀의 크기 이름, 기본 "원본 그대로") |
| `source` · `dataType` | 값 출처(키워드 / DB 항목 / 플레이어 데이터 / 자유 입력). 새로 정할 때는 규칙이 아니라 코드 어트리뷰트로 한다(아래) |

- 값 출처는 코드 어트리뷰트로: `[Keyword(typeof(그룹))]` · `[DataRef(typeof(DB 종류))]` · `[PlayerDataRef]` · `[StatRef]` · `[AchievementRef]` · `[EventTypeRef]`. 칸이 그 목록의 드롭다운이 된다.
- 필수 검사는 빈 글자·빈 오브젝트 참조·빈 `[SerializeReference]`·빈 목록을 "비었음"으로 본다(숫자 0은 아니다). 오류 예: "필수 값 'Rarity'(value.rarity)이 비어 있습니다."
- 런타임은 시작할 때 '필수' 규칙을 저장소에 등록한다(`session.Data.Require(형식, 필드)`). 플레이어 데이터 안의 그 형식 객체에서 필드가 비면 기록 경고 "필수 값이 비어 있습니다: 이름 › 경로"와 모니터 "필수 값 비어 있음 (n)". 코드로도 더하고(`Require`) 읽는다(`MissingRequired`).
- 코드에서 필드 이름을 바꾸면 규칙도 다시 정한다(검증 "'형식'에 '필드' 필드가 없습니다(이름이 바뀌었는지 확인).").

## 12. 스프라이트 틀

원본 일러에서 잘라 쓸 크기(스탠딩·아이콘 …)를 용도마다 틀 파일 하나의 크기 표로 정한다(`SpriteFrameData`, 개발자가 만드는 종류). 필요한 프로젝트만 쓴다. 굽기·맞춤·표는 작업본을 거치지 않고 바로 에셋에 쓴다.

- **틀 만들기**(개발자): Project 창(보통 `Assets/Dev` 아래) **Create › MomoiProject › 스프라이트 틀**. 파일 이름이 ID(`Character` → `character`). 인스펙터의 **크기** 표에 이름(영문 소문자로 시작) · 가로 · 세로(px, 8~8192). 표를 고치면 이 틀로 자른 원본이 다시 구워지고, 크기를 빼면 구운 이미지는 `MomoiProjectBackups/<시각>-sprites/`로 옮겨진다.
- **원본 넣기 · 맞춤**(개발자): 틀 인스펙터의 **원본 넣기**에 끌어 놓거나, 틀을 연결한 스프라이트 필드에 원본을 넣으면 맞춤 창이 열린다(중심 · 배율을 **공통** 또는 크기마다 예외 촬영으로 맞추고 **적용 (모든 크기 굽기)**).
- 결과: PNG `Assets/MomoiProject/Data/Sprites/<틀>/<크기>/<원본>_<GUID 앞 8자>_<크기>.png`, 맞춤 기록 `Assets/MomoiProject/Data/Resources/MomoiProject/SpriteSpecs.asset`(게임 중에도 읽는다).
- **필드에 연결**: 필드 규칙의 `spriteFrame`·`previewSize`(보통 AI가 반영 스크립트로).
- 예외 촬영이 걸린 크기의 가로·세로가 바뀌면 경고 "크기가 바뀌어 예외 촬영을 확인해야 합니다(…)" — 개발자가 틀 인스펙터 **이 틀로 자른 원본**의 **맞추기**로 다시 본다.
- 같은 원본은 맞춤도 틀도 하나다(다른 틀에 넣으면 그 틀로 옮겨 가고, 예전 틀로 구운 이미지는 백업 폴더로). 다른 크기가 필요하면 지금 틀에 크기를 더한다. 틀의 ID 바꾸기는 Ctrl+Z로 되돌리지 않는다.

```csharp
image.sprite = SpriteSpecs.Get(item.icon, GameIds.SpriteSize.Character.Icon);   // 구운 이미지, 없으면 원본(굽기 전에도 화면이 깨지지 않는다)
```

`SpriteSpecs.Has(원본, 크기)` · `SpriteSpecs.ClearCache()`. 상수: 크기 `GameIds.SpriteSize.틀.크기`, 틀 `GameIds.SpriteFrame.틀`.

## 13. 검증

DB는 열 때·바뀔 때마다 전체를 검사한다(저장 안 된 변경까지). **빌드할 때는 저장(적용)한 데이터만** 검사하고 오류가 하나라도 있으면 빌드가 막힌다("[MomoiProject] 데이터 검증 오류 n건으로 빌드를 중단합니다. DB 창에서 확인하세요."). 저장 안 된 변경이 있으면 빌드 전에 **그대로 빌드** / **빌드 취소**를 묻는다(배치 모드는 경고만).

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
- 탭별 검증 문구(로그·플레이어 데이터·인스턴스·상태 효과·패시브 효과·설정 …)는 그 모듈 문서에 있다.

## 14. 그 밖의 메뉴·설정

- 개발 메뉴: 반영 스크립트 두 메뉴·구조 편집 열기(4·5절), 출시됨(`Modules/Save-Settings.md` 7절), 시작 설정·처음 상태로 되돌리기·Claude Code 파일(`Modules/Setup.md`).
- 메뉴 없이 에디터 코드(반영 스크립트 안)에서 부르는 것: `GameIdsGenerator.Generate(force: true)` · `ScreenSetup.Ensure()` · `TestSceneSetup.Ensure(…)` · `GameSceneSetup.Ensure(…)`.
- 내 코드 범위(클래스를 고르는 목록에 보일 범위)는 창이 없다. 기본(이 프로젝트의 코드, Unity·패키지·라이브러리·Plugins 제외)으로 충분하고, 바꿀 때는 `ProjectSettings/MomoiProject/ProjectCode.json`(쓸 폴더 · 뺄 폴더 · 뺄 네임스페이스).

## 15. 주의할 점

- 반영 스크립트가 돌지 않음 → 프로젝트에 컴파일 오류가 있다(새 함수가 읽히지 않는다), 함수가 static·매개변수 없음이 아니다, 버전 글자를 그대로 두었다, Unity가 새로 읽지 않았다(`RunTests.request`).
- 플레이에 DB 변경이 안 보임 → '적용 전'이다(런타임에 없다). 저장한다.
- 모니터에서 고친 값·쏜 이벤트는 행동 하나라 Undo된다. 저장·네트워크로 보내지 않는다(개발용).
- 일시정지 중에도 프레임 끝의 Sync와 도전과제 확인은 계속된다.
