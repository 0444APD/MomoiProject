# 다이얼로그 시스템(선택 모듈)

대사 · 선택지 · 조건 분기를 노드 그래프로 만들고, 배경 · 스탠딩 · 카메라 · 음악 같은 연출을 신호 체인으로 잇는다. 게임 코드는 `Dialogues.Play("다이얼로그 ID")` 한 줄로 연다. 대화가 중심인 게임(비주얼 노벨)이면 **4절(규칙과 잇기)과 9절(현재 동작)을 만들기 전에 먼저** 읽는다.
모듈은 `Optional/Dialogue`(어셈블리 `GBible.Dialogue` · `GBible.Dialogue.Editor` · `.Tests`, 네임스페이스 `GBible.Dialogue`)다. 코어는 이 모듈을 참조하지 않는다. 화면의 기본 모양은 템플릿이 가진다(`Modules/UI-Design.md` 3-10).

말: **다이얼로그**(노드 그래프 하나 `DialogueData`, 대사 한 줄 = 노드 하나) · **흐름**(흰 선 · 둥근 점 — 어디로 가나. 나가는 흐름 점 하나는 한 곳으로만) · **신호**(분홍 선 · 네모 점 — 연출이 언제 시작하나. 한 점이 여러 곳으로) · **효과**(연출 노드 — **상태**는 유지되는 화면 모습, **큐**는 한 번 일어나고 끝남. 규칙의 상태 효과와 다른 것) · **체인**(효과의 시작 · n% · 완료 신호에 다른 효과를 이은 것) · **연출 프리셋**(효과 묶음 그래프 `EffectPresetData`) · **스탠딩 프로필**(다이얼로그 전용 화자 정보 `StandingProfileData` — 게임의 캐릭터 데이터와 따로) · **장소**(배경 이미지 + 이름 `LocationData`).

## 1. 핵심 규칙

- [필수] 대사 내용 · 그래프는 **개발자가 만든다**. AI는 기능 켜기 · UI 템플릿 · 자리용 다이얼로그(2절 — 요청받으면 예시 그래프 하나) · 열기와 신호 받기 코드를 만들고, 정한 신호 이름 · 시작 ID를 개발자에게 알린다.
- 다이얼로그는 말과 연출만 맡는다. 골드 검사 · 덱에 카드 넣기처럼 규칙이 있는 일은 행동에 둔다(4절).
- [필수] 프로젝트 흐름 노드(`CustomFlowNode`)의 `Run` 안에서 값을 바꾸지 않는다(값 바꾸기는 '값 바꾸기' 노드로).
- 호감도처럼 규칙 함수가 행동 직전 이벤트를 거쳐 바꾸는 값은 '플레이어 데이터에 주기'가 아니라 프로젝트 `Reward`로 바꾼다(4-1).
- 규칙이 정하는 대화(하루 끝 이벤트 · 엔딩)는 행동의 결과 '다이얼로그 재생'으로 연다(4-4).
- 어셈블리: Rules는 이 모듈을 참조하지 않는다. `Dialogues` · `DialoguePlayer`를 부르는 코드와 프로젝트 전용 노드는 Client에, '값 바꾸기'에 쓸 프로젝트 `Reward`는 Rules에 둔다(`Reward`는 코어 형식이라 그래프 목록에 그대로 나온다).
- 이 모듈의 형식을 쓰는 코드는 기능을 켜고 Unity가 다시 컴파일한 뒤에 쓴다.

## 2. 켜기와 준비

1. **켜기**(선택 기능 ID `dialogue`): AI는 `ProjectSettings/MomoiProject/Features.json`의 `enabled`에 `dialogue`를 더한다(명세서에 켠 것만). 개발자 쪽 버튼은 DB 사이드바 "다이얼로그 시스템" › **기능 활성화**. 다시 컴파일될 때 스크립팅 심볼 `GBIBLE_DIALOGUE`와 프로젝트 asmdef 참조(Client · Editor에 `GBible.Dialogue`, Editor에 `GBible.Dialogue.Editor` — Rules에는 넣지 않는다)가 저절로 맞춰지고, 스탠딩 프로필 · 장소 탭과 메뉴 `MomoiProject → 다이얼로그 시스템 → …`가 열린다(`Modules/Setup.md`). 끄면 모두 빠지고 빌드에도 안 들어가며 만든 데이터는 남는다. 이 모듈의 클래스는 DB › 클래스 목록에 나오지 않는다. 스탠딩 프로필 · 장소의 필드는 그 탭 머리 **필드 연결**로 연다.
2. **UI 템플릿**: AI가 DB 반영 스크립트에서 `GBible.EditorTools.Graph.DialogueTemplate.Create()`를 부른다(메뉴 없음). `Assets/MomoiProject/Data/DialogueUI/`에 모든 기능이 연결된 한 벌(프리팹 `DialogueSystem`, `DialogueUI.uxml` · `DialogueUI.uss` · 선택지 `DialogueChoice.uxml`, 패널 설정 · 런타임 테마, 기본 UI 모션 셋(열림 · 선택지 나타남 · 고름), 흰 스프라이트, 그림 — 글 띠 `DialogueGradient.exr` · 로그 버튼 아이콘)과 설정 `Assets/MomoiProject/Data/Resources/MomoiProject/DialogueSettings.asset`을 만든다. 설정의 **playerPrefab**이 비어 있으면 이 프리팹으로 정해진다. **부를 때마다 새 한 벌**(`DialogueUI 1` …)을 만들므로 한 번만 부른다 — '모두 다시 돌리기'에도 안전하게:
   `if (AssetDatabase.LoadAssetAtPath<DialogueSettings>(DialogueTemplate.SettingsPath)?.playerPrefab == null) DialogueTemplate.Create();`
3. DB › **스탠딩 프로필**(개발자가 추가 · 삭제): `expressions`(스탠딩 ID · 스프라이트, 기본 `default` 하나) · `defaultExpression`(비우면 첫 스탠딩) · `nameColor` · `standingPrefab`(스파인 등 `StandingView`가 붙은 프리팹, 비우면 스프라이트) · `standingScale` · `logIcon`(대사 로그 얼굴 — 스파인이면 꼭) · `extras`(추가 글: 키 · 글). 보일 이름은 텍스트 `<프로필 ID>.name`.
4. DB › **장소**: `background`(배경 이미지) · `extras`. 이름은 텍스트 `<장소 ID>.name`.

- 템플릿이 만드는 것: 글꼴 칸(`DialogueUI` › 글꼴 에셋)에 지금 글꼴 세 벌(`FontSetup.Current()`)의 SemiBold를 넣는다(굵기 표 700에 Bold). 프로젝트가 글꼴을 바꾸면(`FontSetup.Replace`) 다이얼로그 관리자의 기본 프리팹 칸도 따라 바뀌고, `Restore`하면 돌아온다.
- 프로젝트가 Linear 색 공간이면 `Create()`가 템플릿의 반투명 값(감마로 섞은 값)을 같아 보이는 알파로 바꿔 굽는다(USS 맨 위에 그렇게 적은 줄이 붙는다). 그 뒤 색 공간을 바꾸면 템플릿을 새로 만든다.
- 한글이 네모로 보이면 UI 오브젝트의 `DialogueUI › font`에 한글 TTF를(SDF 폰트 에셋이면 `fontAsset`) 넣는다.
- 다이얼로그(`DialogueData`)와 연출 프리셋은 DB 사이드바에 없다. 그래프 창에서 만들고 고친다.

**자리용 다이얼로그**(AI): 샘플 · 이벤트 표의 '다이얼로그 재생'이 가리킬 다이얼로그가 없으면 DB 검증이 오류를 낸다. 반영 스크립트로 자리만 만든다 — 그래프 창 **+ 새로**와 같은 모양(시작 노드 → 대사 노드 하나)이고 개발자가 그래프 창에서 채운다.

```csharp
// Assets/MomoiProject/Code/Editor/Seeds/DialogueSeeds.cs
using GBible.Data;          // DialogueData
using GBible.Dialogue;      // StartNode · LineNode · GraphNode
using GBible.EditorTools;   // DbSeed · EditorDatabase
using UnityEngine;

static class DialogueSeeds
{
    [DbSeed("1")]
    static void Placeholders()
    {
        foreach (var id in new[] { "seoa.talk1", "endingGood" })
        {
            if (EditorDatabase.Instance.FindById(id) != null) continue;          // 개발자가 채운 것은 건드리지 않는다
            var dialogue = (DialogueData)EditorDatabase.Staging.Add(typeof(DialogueData), id);
            var start = new StartNode { position = Vector2.zero };               // 시작 ID "start"
            var line = new LineNode { position = new Vector2(320, 0), text = "(대사 자리)" };
            dialogue.graph.Add(start);
            dialogue.graph.Add(line);
            dialogue.graph.Connect(start.guid, StartNode.NextPort, line.guid, GraphNode.FlowInPort);
        }
    }
}
```

## 3. 그래프

창: `MomoiProject → 다이얼로그 시스템 → 그래프`. 편집은 에셋에 바로 저장되고 Unity Undo가 된다. **+ 새로**는 시작 노드와 "첫 대사" 노드가 이어진 다이얼로그를 만든다(id는 lowerCamelCase, 예 `shopIntro`). 흐름 점은 흐름 점과만, 신호 점은 신호 점과만, 나가는 점 → 들어오는 점으로 잇는다. 칸 이름표는 코드의 변수 이름이다. 창 머리가 경고한다: 시작 노드 없음 · 시작 ID 중복 · 대사 키 중복 · 흐름이 들어오지 않는 노드 · 빈 대사 · 대사 문법 오류 · 선택지가 모두 조건부인 대사 · 신호가 고리로 이어진 효과.

### 3-1. 흐름 노드

| 노드(분류 › 이름) | 점 | 하는 일 |
|---|---|---|
| 흐름 › **시작** | 신호 "시작 신호", 흐름 "다음" | 들어오는 곳. `entryId`(시작 ID — 한 다이얼로그 안에서 겹치지 않게, 기본 `start`) |
| 흐름 › **대사** | 흐름 입력, 신호 입력 "대사 시작", 신호 "진입" · "타이핑 완료" · "넘김", 흐름 "다음" 또는 선택지마다 하나 + "고를 선택지 없음" | 대사 한 줄. 선택지가 모두 조건에 막히면 클릭(시간 진행이면 머문 뒤)으로 "고를 선택지 없음" 쪽으로(잇지 않았으면 끝) |
| 흐름 › **조건 분기** | 흐름 "참" · "거짓" | `condition`(도전과제와 같은 조건 블록). 비면 참 |
| 흐름 › **값 바꾸기** | 흐름 "다음" | `rewards`(코딩한 결과 `Reward` 목록, 4-1) |
| 흐름 › **신호 보내기** | 흐름 "다음" | `signal`(신호 이름). 게임 코드로 보내고 기다리지 않고 다음으로(4-2) |
| 흐름 › **다른 다이얼로그로** | (끝) | `dialogue`(비우면 이 다이얼로그) · `entryId`로 이어 간다. 돌아오지 않는 이동 |
| 흐름 › **끝** | — | 끝. 흐름이 이어지지 않은 점도 끝 |
| 정리 › **메모** · **그룹 상자** | — | 실행에 영향 없음 |

**대사 노드의 칸**: `speaker`(화자 = 스탠딩 프로필, 비우면 해설) · `speakerName`(다른 이름: ??? · 병사 A, 프로필 없이 이름만 — 번역 키 `<대사 키>.speaker`) · `thought`(속마음 — UI 클래스 `dialogue--thought`) · `highlight`(화자 강조: 자동 / 그대로) · `expression`(화자 스탠딩 ID, 비우면 그대로) · `expressionSprite`(예외 스프라이트) · `text`(원문) · `voice`(비우면 이전 목소리를 멈춘다) · `options`(선택지: `text` · `condition` 보일 조건(비우면 항상) · `showWhenLocked` 조건이 안 맞아도 흐리게 보임) · `typingSpeed`(초당 글자, 0이면 기본) · `advance`(클릭 / 시간 진행(클릭 무시) / 시간 진행(클릭 가능)) · `holdSeconds`(시간 진행: 글이 다 나온 뒤 머무는 시간) · `extras` · `comment`(번역 시트의 메모 칸으로).
- 대사 · 선택지에는 번역 키(`line.xxxxxxxxxx`)가 저절로 붙는다. 바꾸지 않는다. 노드를 복사하면 키가 바뀐다(그래도 겹치면 경고 "대사 키 '…'가 겹칩니다"). 글은 대사 키로 텍스트 표를 찾고 없으면 원문이다.
- 대사의 화자는 대사와 스탠딩을 묶지 않는다. 화자 자동 강조(기본 켬, `DialogueRunner.AutoHighlightSpeaker`): 화자가 나와 있으면 화자만 밝게 · 나머지 어둡게, 화자가 없거나 해설이면 모두 원래대로. '그대로'면 그 줄은 건드리지 않는다.

### 3-2. 효과 노드

공통 칸: `delay`(시작 전 기다림) · `duration` · `ease`(일정하게 · 천천히 시작 · 천천히 끝 · 천천히 시작·끝 · 살짝 넘쳤다 돌아옴 · 튕김) · `marks`(`percent`를 더하면 그 진행 신호 점이 생긴다) · `keepAcrossLines`(다음 대사로 넘어가도 계속) · `blockInput`(진행 중 클릭 막기 = 효과 시간 보장. 기본 켬, 배경 음악 · 효과음은 끔). 점: 신호 입력 "재생", 신호 "시작" · "n%" · "완료".

| 분류 | 효과 · 고유 칸 | 종류 |
|---|---|---|
| 화면 | **배경** `location` · `sprite`(예외 이미지) · `viaBlack` · `blackHold`(검은 화면 유지 — 진행 시간 안) / **배경 어둡게** `amount` / **레터박스** `thickness` / **카메라** `zoomPercent`(100 = 원래) · `offset` | 상태 |
| 화면 | **번쩍임** `color` / **UI 모션** `element`(비우면 다이얼로그 상자) · `motion` · `useMotionLength` | 큐 |
| 소리 | **배경 음악** `clip`(비우면 멈춤) · `volume` | 상태 |
| 소리 | **효과음** `clip` · `volume` | 큐 |
| 스탠딩 | **등장** `character` · `expression` · `sprite` · `slot`(가로 자리) · `x` · `highlighted` · `frame` · `frameMask`(창 모드) / **퇴장** / **바꾸기** / **이동** `slot` · `x` / **강조** `on` · `onlyThis` / **창 바꾸기** | 상태 |
| 이미지 | **이미지 표시** `slot`(자리 이름, 기본 `cg`) · `sprite` · `screenPosition` · `size` / **이미지 지우기** `slot`(비우면 모두) | 상태 |
| 움직임 | **흔들기** `shakeCharacter`(끄면 화면 전체) · `character` · `strength` / **이펙트 생성** `prefab` · `screenPosition` · `character` | 큐 |
| 흐름 제어 | **기다리기** | 큐 |
| 프리셋 | **연출 프리셋** `preset` · `character`(대상) | — |

- `character` 칸을 비우면 **현재 화자**(프리셋 안에서는 프리셋 노드의 대상)다.
- 상태 효과는 **시작하는 순간 논리 상태(`StageState`)를 끝 모습으로** 바꾸고 화면은 앞뒤 모습 사이를 그린다. 그래서 클릭 · 스킵 · 미리보기 시간 이동 · 저장 이어 가기가 모두 같은 결과 화면을 만든다.
- 짜기 예: 연출이 끝난 뒤 말하기 = 대사 "진입" → 배경(진행 지점 90%) → "90%" 점을 대사 "대사 시작"에(그 신호가 올 때까지 글이 안 나온다). 체인 = 배경 "완료" → 스탠딩 등장 "재생" → 그 "완료" → 흔들기 "재생".
- 효과끼리 신호가 고리로 이어지면(A 완료 → B 재생 → A 재생) 끝없이 반복된다. 첫 바퀴만 클릭을 막고, 빨리 감기 · 넘기기는 고리를 한 번씩만 끝내며, 그 줄을 넘기면(계속 설정이 아니면) 고리도 멈춘다. 다이얼로그가 끝나면 모두 멈춘다. 대사 없이 도는 흐름 고리는 일정 단계 뒤 끊고 경고한다.

### 3-3. 연출 프리셋 · 미리보기

- 프리셋 창 `MomoiProject → 다이얼로그 시스템 → 연출 프리셋`: **프리셋 시작**의 "시작" 신호에 효과를 잇는다. 프리셋 › **신호 내보내기**(`signal`)를 두면 다이얼로그 그래프의 프리셋 노드에 그 이름의 점이 생긴다(한 이름은 한 곳에서). 프리셋 노드의 점: "재생" · "시작" · 내보낸 신호들 · "완료"(안에서 시작한 효과가 모두 끝남).
- 미리보기(그래프 창 위 막대)는 플레이 모드에서 씬의 `DialoguePlayer`로(없으면 템플릿 프리팹을 잠시 꺼내) 재생한다. 시간 막대를 끌어 **감는 동안은 값 바꾸기 · 신호를 하지 않고** 지나간 한 번짜리 연출도 내지 않는다('클릭' 대사는 `DialoguePlayer.previewClickDelay`초 뒤 넘어간 것으로 치고, 선택지 앞에서 멈춘다). 0초부터 재생하면 값 바꾸기 · 신호를 그대로 한다. 판 저장의 진행 칸은 건드리지 않는다.

## 4. 규칙과 잇기 — 값 바꾸기 · 신호 · 조건 · '다이얼로그 재생'

그래프는 기믹을 직접 돌리지 않는다. 플레이어 데이터와 이벤트로 넘기면 패시브 효과(`Modules/Custom-Features.md`) · 상태 효과(`Modules/Statuses-Choices.md`)가 받는다. 연결 길은 넷이다.

| 길 | 그래프 → 규칙 | 규칙 → 그래프 |
|---|---|---|
| 값 바꾸기 노드 | `Reward`가 행동 하나로 값을 바꾼다 | — |
| 신호 보내기 노드 | Client 코드가 받아 행동을 보낸다 | — |
| 조건 분기 · 선택지 보일 조건 | — | '플레이어 데이터 검사'로 규칙이 바꾼 값을 읽는다 |
| 결과 '다이얼로그 재생' | — | 행동 · 도전과제 · 효과의 결과가 다이얼로그를 연다 |

### 4-1. 값 바꾸기 노드

- **행동 하나다**: `DialogueSetAction` 행동으로 실행되어 Undo 한 단위가 된다(행동 탭에 "다이얼로그 값 바꾸기 (다이얼로그 ID)"). 프로젝트 코드가 행동 안에서 연 다이얼로그면 그 행동 안에서 바로 바뀐다. 행동에 기록되는 것은 다이얼로그 ID · 노드뿐이고, 기록만 받아 다시 실행할 때(다시 돌리기 · 멀티)는 DB의 그 노드에서 바꿀 값을 다시 찾는다. 노드를 지웠거나 ID가 바뀌었으면 아무것도 바꾸지 않고 경고를 남긴다.
- **고를 수 있는 것은 `Reward`만**: 기본은 '플레이어 데이터에 주기' · '다이얼로그 재생' 둘, 나머지는 프로젝트 `Reward`. '대상에게 효과' · '이벤트 쏘기' · '선택 요구' · '가중치 표에서 주기'는 고를 수 없다(상태 효과 걸기 · 이벤트 쏘기는 신호 → 행동으로). 블록의 `Context`(트리거 순간)는 비어 있다.
- **'플레이어 데이터에 주기'로 되는 것**: 패시브 효과의 가진 목록(`run › relics` 등)에 ID 넣기(선택지 "가호를 받는다" → 그때부터 가진 것) · 플래그. 바뀐 값은 '조건 충족' 발동 · `modifierWhen`(보정 조건)이 읽는다.
- **핵심 동사 값은 프로젝트 `Reward`로**: 호감도처럼 효과가 고칠 값(행동 직전 이벤트를 거치는 규칙 함수)은 '플레이어 데이터에 주기'로 필드를 직접 올리지 않는다 — 행동 직전 이벤트 · 이벤트를 건너뛰어 "선물 호감도 두 배" 같은 패시브가 붙지 않는다. 그 규칙 함수를 부르는 프로젝트 `Reward`(예: `ChangeAffection { character, amount }`가 `Rules.ChangeAffection`을 부름 — Rules에 둔다, `Modules/Triggers-Outcomes.md`)를 만들어 노드에서 고른다.
- **무작위로 가르기**: 그래프 조건의 '확률'은 늘 거짓이다(4-3). 프로젝트 `Reward`가 행동 안에서 `Game.Random`으로 뽑아 플레이어 데이터에 적고, 조건 분기가 그 값을 본다.
- **실패하면 그 대사에 머문다**: 다음 대사로 가기 전에 그 사이의 값 바꾸기를 미리 해 본다(아무것도 남지 않는다). 실패하면(골드 부족 등 `Game.Fail`) 실패 글을 알림으로 보이고 그 대사에 머문다 — 선택지면 다른 것을 고를 수 있고 고른 결정은 남지 않는다(미리 해 보기는 통과했는데 실제로 실패해도 같다). 선택지 없는 대사 뒤의 값 바꾸기가 실패할 수 있으면(돈을 내는 일) 그 앞에 조건 분기나 선택지 조건을 둔다 — 아니면 클릭할 때마다 알림만 뜨고 넘어가지 않는다. 첫 대사 전의 값 바꾸기가 실패하면 다이얼로그를 열지 않는다.

### 4-2. 신호 보내기 노드

- Client 코드가 `Dialogues.Signaled`로 받아 행동을 `GameScreens.Do`한다(또는 화면을 연다). 행동이 이벤트를 쏘거나 `Game.ApplyStatus`로 상태 효과를 걸면 패시브 효과 · 상태 효과의 '이벤트 받기'가 받는다.
- **신호 · `Game.Ask`는 대화를 멈추지 않는다**: 신호 뒤 흐름은 바로 다음 노드로 간다. 받은 코드가 상점을 열거나 고르기를 요구해도 다이얼로그는 기다리지 않는다. 기다려야 하면 신호 다음을 '끝'으로 두고, 게임 쪽 일이 끝난 뒤 다른 시작 ID로 다시 연다(`Dialogues.Play("shopIntro", "afterShop")`).
- 신호를 받은 코드의 `Dialogues.Play`는 지금 다이얼로그에 끼어든다(5-1 한 채널).

```csharp
// Client — 신호 받기. Signaled는 플레이 시작 때 비워지므로 AfterAssembliesLoaded에서 +=
static class DialogueHooks
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
    static void Hook() => Dialogues.Signaled += signal =>
    {
        if (signal == "openShop") GameScreens.Open(GameIds.Screen.Shop);              // 화면 열기
        if (signal == "giveGift") GameScreens.Do(() => new GiveGift { character = "seoa" });   // 데이터는 행동으로
    };
}

// 화면 코드 — 들어올 때 열기 · 돈이 모자라면 알림 대신 대사로(같은 다이얼로그의 다른 시작 ID)
if (!Dialogues.IsPlaying) Dialogues.Play(GameIds.Dialogue.Shopkeeper);
if (!Game.CanDo(new BuyCard { source = card }, out _)) Dialogues.Play(GameIds.Dialogue.Shopkeeper, "noGold");
else GameScreens.Do(() => new BuyCard { source = card });
```

- 화면이 열린 동안만 받으려면 화면 코드의 `OnOpen`에서 `Dialogues.Signaled += OnSignal`, `OnClose`에서 `-=`.

### 4-3. 조건 분기 · 선택지의 보일 조건

- 기믹이 바꾼 플레이어 데이터를 '플레이어 데이터 검사'로 읽는다. 비싼 선택지는 보일 조건에 `run`의 `gold` 이상 + `showWhenLocked`(흐리게 보이고 고를 수 없다). 모든 선택지에 조건을 달았으면 "고를 선택지 없음" 점을 대사("살 수 있는 게 없네")로 잇는다.
- **트리거 순간이 없다**: 이벤트 · 사용자 없이 평가한다. '확률'은 늘 거짓. '상태 효과 검사'는 중첩 0으로 비교한다('<= 0'이면 늘 참). '사용자 필드 검사' · '자리 검사'는 거짓.
- **평가 시점**: 선택지 조건은 글이 다 나와 선택지가 뜰 때 한 번 본다(고르는 동안 값이 바뀌어도 다시 보지 않는다). 조건 분기는 흐름이 지나갈 때. 저장 이어 가기에서는 둘 다 다시 보지 않고 저장할 때의 결정을 따른다.
- 세션 없이(`DialogueRunner.Session`을 비움) 돌리면 조건은 늘 참, 값 바꾸기는 하지 않는다. `DialoguePlayer`는 재생할 때 `GBibleRuntime.Session`을 넣는다.

### 4-4. 결과 '다이얼로그 재생'(`PlayDialogueReward`) — 코드 없이 열기

도전과제 · 액티브 효과 등의 결과(코딩한 결과 목록)와 대사 그래프의 '값 바꾸기'에 있는 블록이다(분류 "다이얼로그 시스템"). 칸: `dialogue` · `entryId`.

- 규칙 안에서 바로 열지 않는다. 요청 이벤트 `DialoguePlayRequested`를 쏘고, 다이얼로그 관리자가 `SubscribeAfterAction`으로 받아 연다. 그래서:
  - 행동이 **성공한 뒤에** 열린다. 미리보기 · `CanDo` · 실패한 행동에서는 열리지 않는다.
  - 멀티에서는 그 행동을 한 플레이어 화면에서만 열린다(`IOwnedEvent`). 행동 밖에서 준 보상(조건 충족으로 행동 뒤에 달성한 도전과제 등)은 플레이어를 알 수 없어 모두의 화면에서 열린다.
  - 스냅샷 되감기가 도전과제 보상을 다시 줄 때는 다시 열지 않는다.
- 이미 대사가 열려 있으면 5-1 '한 채널'대로 열린다: 다른 행동이 연 것은 지금 대사에 끼어들고(끝나면 돌아온다), 같은 행동이 한꺼번에 연 것(마지막 칸 이벤트 대사 + 엔딩)은 요청한 순서대로 앞이 끝난 뒤 연다. 돌아오지 않고 바로 넘기려면 '다른 다이얼로그로' 노드를 쓴다(흐름도 그래프에 보인다).

### 4-5. 대사 속 값 `{…}`

- 대사 원문의 `{…}`에는 모든 플레이어 데이터가 **ID**로 넘어간다: `{playerGold}`(ID) · `{run.gold}` · `{run.hero.hp}`(ID + 필드 경로). 이름 그대로인 플레이어 데이터가 없으면 점 앞부분을 ID, 뒷부분을 필드 경로로 읽는다(ID 자체에 점이 있어도 그 ID가 먼저). 목록 펼치기(`deck[].upgraded`)는 첫 값.
- 플레이어 데이터 밖의 값(지역 변수 · 이벤트 값)은 넘어오지 않는다. 없는 ID · 경로면 `{run.gold}`가 글자 그대로 보인다.
- 나머지 틀 문법(`{item:을}`, `[[burn]]`)은 `Modules/Text.md` 3-2.

## 5. 코드

### 5-1. 다이얼로그 관리자 — `Dialogues`

어디서든 부르는 정적 입구. 씬에 `DialoguePlayer`가 있으면 그것을, 없으면 설정의 프리팹을 만들어 씬이 바뀌어도 남긴다. 설정의 **createOnStart**(기본 켬)면 게임 시작 때 미리 만들어 숨겨 두어 첫 다이얼로그도 바로 뜬다.

| 멤버 | 뜻 |
|---|---|
| `bool Play(다이얼로그 ID, 시작 ID = "start")` | 열기. 성공하면 참 |
| `IsPlaying` · `Advance()` · `Choose(번호)` · `SkipToChoice()` | 열렸나 · 클릭 · 선택지(`Choices` 순서) · 다음 선택지까지 |
| `Stop()` | 지금 대사를 닫고 기다리던 것 · 돌아갈 곳도 비운다 |
| `bool BlocksInput`(기본 참) | 대사가 열린 동안 `GameView.Busy`가 참 → 화면 버튼의 행동(`OnClick(이름, () => new 행동())`)이 무시된다. 화면 일(`OnClick(이름, Action)` — 메뉴 · 저장 버튼)은 돈다. 걸으면서 듣는 대사처럼 막지 않을 게임은 `AfterAssembliesLoaded` 함수에서 거짓으로(플레이 시작 때 참으로 돌아간다) |
| `Started`(`Action<string>` — ID) · `Ended`(`Action` — 인자 없음, 어느 것이었는지는 `Started`에서 받아 둔다) · `Signaled`(`Action<string>`) | 셋은 플레이 시작 때 비워지므로 `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]` 함수에서 `+=`(Client) |
| `WaitingCount` · `InterruptedCount` · `MaxDepth`(8) | 지금 대사 뒤에 열 수 · 돌아갈 대화 수 · 끼어들기 최대 겹 |
| `ResumeSaved()` | 판을 불러온 뒤 저장된 진행부터 이어 간다(5-4) |
| `Player` | 지금 쓰는 `DialoguePlayer`(없으면 만든다, 못 만들면 `null`) |

**한 채널** — 대사는 늘 하나만 열린다(병렬 없음).
- **끼어들기**: 대사가 열린 동안 다른 행동(결과 '다이얼로그 재생' — 대사의 값 바꾸기가 돌린 행동 포함)이나 코드(`Dialogues.Play`)가 다이얼로그를 열면, 지금 대사의 **진행 기록만 남기고** 멈춘 뒤 새 것을 연다. 새 것이 끝나면 남긴 기록으로 **이전 다이얼로그를 다시 연다** — 기록을 조용히 다시 밟아 그 대사로 돌아간다(값 바꾸기 · 신호는 다시 안 하고, 배경 · 스탠딩은 그때 모습으로).
- 같은 행동이 한꺼번에 연 것은 끼어들지 않고 요청 순서대로 차례로. '다른 다이얼로그로' 노드는 돌아오지 않는 이동이라 쌓이지 않는다. 돌아오지 않고 넘어가려면 그 노드, 끝내려면 `Dialogues.Stop`.
- 끼어든 상태로 판을 저장하면 돌아갈 곳도 저장된다(진행 기록의 `resume` — `ResumeSaved`가 되살린다). 끼어들기는 8겹까지(넘으면 지금 대사 뒤에 연다 — 서로 부르는 고리 막기).
- `Started`는 열릴 때마다(돌아갈 때도), **`Ended`는 아무것도 남지 않았을 때만** 온다.

### 5-2. 재생기 — `DialoguePlayer`

프리팹 구성: `DialoguePlayer`(실행기 · 입력 · 게임 시간 멈춤 · 신호) › `Stage`(`DialogueStage`: 게임 카메라 앞에 배경 두 장 · 어둡게 · 스탠딩 · 이펙트 · 카메라 · 음악) · `UI`(`UIDocument` + `DialogueUI`).

- 인스펙터: **typingSpeed**(초당 글자, 기본 30) · **pauseGame**(다이얼로그 중 `GameTime.Pause("다이얼로그")`, 기본 켬 — 다이얼로그 연출과 다이얼로그가 만든 스탠딩 · 이펙트의 파티클(`useUnscaledTime`) · 애니메이터(Unscaled Time) · 스파인(`unscaledTime`)은 멈추지 않는 시간으로 돈다. 프로젝트 효과가 만든 것은 그 효과가 맞춘다) · **onStarted**(시작할 수 있을 때만 — 없는 다이얼로그 · 시작 ID, 첫 대사 전 값 바꾸기 실패면 안 부름) · **onSignal**(`UnityEvent<string>`) · **onEnded** · **saveProgress**(기본 켬) · **autoMode** · **autoDelay**(기본 1.2초) · **previewClickDelay**.
- 멤버: `Play` · `Advance` · `Choose` · `SkipToChoice` · `FastForward`(진행 중 연출을 끝 모습으로 + 글 다 보이기) · `Stop` · `ResumeSaved` · `Paused` · `IsPlaying` · `Runner` · `Signaled`.
- 입력: 클릭 · Space · Enter · 숫자 1~9는 `DialogueUI`가 받는다. 게임패드 등은 `Advance` / `Choose`를 직접 부른다.

### 5-3. 실행기 — `DialogueRunner`

Unity 컴포넌트 없이 도는 실행기(테스트 · 도구 · 직접 만든 화면용). 게임 쪽은 `Tick` · `Advance` · `Choose`만 부른다.

```csharp
var runner = DialogueRunner.FromDatabase(GameDatabase.Load());
runner.Session = GBibleRuntime.Session;    // 조건 · 값 바꾸기 · 대사 속 {플레이어 데이터}. 비우면 조건은 늘 참, 값 바꾸기는 안 함
runner.Stage = null;                       // IDialogueStage 구현(화면). null이면 시간만 흐른다
runner.Signaled += signal => UnityEngine.Debug.Log(signal);
runner.Start("shopIntro");
runner.Tick(0.016f);                       // 매 프레임(Time.unscaledDeltaTime)
runner.Advance();
```

| 멤버 | 뜻 |
|---|---|
| `Start(id[, entry])` · `Start(DialogueData[, entry])` · `CanStart(…)` | 시작(첫 대사 전 값 바꾸기가 실패하면 시작하지 않고 거짓) · 미리 해 보기 |
| `Phase` | `Idle` · `WaitingForText`(연출 중) · `Typing` · `Shown`(클릭 대기 — 선택지가 모두 막힌 줄 포함) · `Choosing` · `Ended` |
| `Line` · `Text` · `VisibleCharacters` · `Choices`(`DialogueChoice`: Index · OptionId · Text · Enabled) | 지금 대사 · 글 · 보이는 글자 수 · 선택지 |
| `Advance()` · `Choose(i)` · `FastForward()` · `SkipToChoice()` · `Stop()` | 입력(값 바꾸기가 실패하면 그 대사에 머물고 거짓) |
| `AutoMode` · `AutoDelay` · `ClickCooldown`(기본 0.12초) · `DefaultTypingSpeed` · `AutoHighlightSpeaker` | 동작 설정 |
| `InputBlocked` · `IsActive` · `RunningEffects` · `State`(`StageState`) · `Replaying` · `WaitingForServer` | 상태(조용히 다시 밟는 중 · 멀티 클라이언트가 서버 결과를 기다리는 중) |
| `History` · `Log` | 지나온 줄(그때 화면 상태 포함) · 대사 로그 |
| `Snapshot()` / `Resume(snapshot)` · `Progress` / `Restore(progress)` | 지금 줄과 화면 상태 / 그 줄부터 다시 띄우기(값은 되돌리지 않는다) · 진행 기록 저장 · 이어 가기 |
| `Quietly()` · `Simulate(초, …)` | 미리보기 시간 이동: `using (runner.Quietly()) { runner.StartAt(…); runner.Simulate(…); }` — 값 바꾸기 · 신호 · 한 번짜리 연출 없이 감는다 |
| `RefreshTexts()` | 언어가 바뀐 뒤 대사 · 선택지 · 로그를 새 언어로(`DialoguePlayer`가 `GameLanguage.Changed`에서 부른다) |
| `ServerResult` | 멀티 클라이언트: 보낸 값 바꾸기의 결과(`null` 기다림 · 참 · 거짓) |
| `LineEntered` · `Signaled` · `Ended` · `EffectStarted` · `ProgressChanged` · `Failed` | 이벤트(`Failed`: 값 바꾸기가 실패해 머물 때의 플레이어용 글 — `DialoguePlayer`는 실패 알림으로 보인다) |
| `SpeakerNameOf(line)` · `TextArguments()` | 보일 화자 이름 · 틀에 넘기는 값(모든 플레이어 데이터) |

### 5-4. 저장과 이어 가기

- 진행 기록(시작 위치, 분기 · 선택 · 프로젝트 흐름 노드가 고른 점 · '고를 선택지 없음'의 순서, 지난 대사 수)이 플레이어 데이터 `dialogue.progress`(세션 구역)에 남아 판 저장(`run.json`)에 들어간다.
- 판을 불러온 뒤 `Dialogues.ResumeSaved()`를 부르면 같은 길을 조용히 다시 밟아 저장한 대사부터 이어 간다. 값 바꾸기 · 신호 · 프로젝트 노드의 `Run`을 다시 하지 않고, 조건도 지금 값으로 다시 보지 않고 기록한 결정을 따른다(산 뒤 골드가 줄어 숨은 선택지도 그대로 고른다). 화면은 지나온 연출의 끝 모습으로 맞춰지고(지나온 줄의 효과음 · 이펙트 · 목소리는 내지 않는다), 저장한 대사의 연출부터 보통으로 재생한다. 길이 맞지 않으면 거짓을 돌려주고 저장된 진행은 지우지 않는다.
- 이어 하기(`GBibleRuntime.LoadRun`)가 성공한 다음에 부른다: `if (GBibleRuntime.LoadRun(GBibleRuntime.Session)) Dialogues.ResumeSaved();`
- **멀티**(`Modules/Multiplayer.md`): 진행은 플레이어마다 `dialogue.progress:<번호>`(그 플레이어만 보는 칸, `DialogueProgressKeys`)에, `DialoguePlayer`가 행동 `DialogueProgressAction`으로 보내 서버(방장)가 남긴다(클라이언트가 행동 밖에서 쓴 값은 서버 값에 덮이므로). 혼자 하기는 행동 밖에서 바로 쓴다(대사마다 Undo 단위가 생기지 않게). 클라이언트의 값 바꾸기는 서버로 보내고 결과가 올 때까지 흐름을 멈춘다(그동안 클릭 · 선택 안 받음 — `WaitingForServer`). 결과가 오면 서버가 바꾼 값으로 뒤의 조건 · `{값}`을 보고, 거절되면 그 대사로 돌아온다(실패 알림은 `GameNet`이 낸다). 서버는 받은 값 바꾸기가 그 플레이어가 마지막으로 알린 대사(또는 시작)에서 서버 값으로 실제로 닿는 노드인지 보고, 앞의 것을 건너뛰거나 같은 것을 다시 보내면 거절한다(텍스트 키 `momoi.dialogue.outOfStep`). 방장 자신의 행동은 보지 않는다. 한계: 어느 다이얼로그 · 시작 ID를 여는지는 게임 코드가 정해 서버가 확인하지 않고, 진행 기록(자리)도 클라이언트를 믿는다 — 중요한 보상은 서버 쪽 규칙(행동의 `Validate` · `Reward` 안의 검사)으로 한 번 더 지킨다.

## 6. 프로젝트 확장

**흐름 노드 — `CustomFlowNode`**: `Run`이 돌려준 점 ID로 흐름이 이어진다(`null`이면 끝). `[GraphNode("이름", Category = …)]`를 붙이면 우클릭 메뉴에 나온다. 고른 점은 진행 기록에 남아 저장 이어 가기에서는 `Run`을 다시 부르지 않는다. 미리보기 시간 이동처럼 조용히 다시 밟는 중(`runner.Replaying`)에도 불릴 수 있다. `Run` 안에서 값을 바꾸지 않는다(1절).

```csharp
[Serializable, GraphNode("골드 많으면 통과", Category = "흐름")]
public sealed class RichCheckNode : CustomFlowNode
{
    public double threshold = 1000;
    public override string Run(DialogueRunner runner)
    {
        var gold = runner.Session?.Data.GetNumber("playerGold") ?? 0;
        return gold >= threshold ? NextPort : null;   // 모자라면 끝
    }
}
```

**효과 노드 — `EffectNode`**: `[GraphNode("날씨", Category = "화면", Graphs = GraphKinds.Both)]`(다이얼로그 · 프리셋 둘 다). 화면 그리기는 `CreatePlayer(stage, context, before, after)`에서 `IEffectPlayer`(`Evaluate(t)` — t = 0~1 곡선 적용 · `Finish()`)를 만든다. 유지되는 값은 `IsState`를 참으로 하고 `ApplyTo(state, context)`에서 `state.Custom("키", true)`에 적는다(스킵 · 저장 이어 가기 · `Resume`에 따라간다). `Summary`가 노드 요약이다. 상태 효과는 '앞 모습 → 뒤 모습'에서 바뀐 값만 섞으므로 새 상태 효과를 더해도 화면 코드를 고칠 일이 거의 없다.

**UI — 이름 규격**: 코드는 요소를 **이름**으로만 찾는다. 이름만 지키면 나머지(배치 · 스프라이트 · 클래스)는 자유다(이름이 다르면 `DialogueUI`의 이름 칸을 고친다). 인스펙터 아래 '요소 연결 확인'이 이름 규격의 요소가 있는지 보여 준다. 여러 모양은 프리팹 변형(Prefab Variant)에서 UXML · 모션만 바꾼다. 고치는 법(템플릿 USS 끝에 프로젝트 절)은 `Modules/UI-Design.md` 3-10.

| 이름 | 없으면 |
|---|---|
| `dialogue-root` · `dialogue-name` · `dialogue-text` · `dialogue-choices` | **필수** |
| `dialogue-box` · `dialogue-next`(클릭 대기 표시) · `dialogue-letterbox-top` / `-bottom` · `dialogue-flash` · `dialogue-fade` · `dialogue-tooltip` · `dialogue-log` · `dialogue-log-button` · `dialogue-auto-button`(자동 진행 켜고 끄기) · `dialogue-skip-button`(다음 선택지 직전까지) · `dialogue-extra-location`(장소 이름) … | 그 기능만 꺼진다. 템플릿 기본에는 건너뛰기 · 자동 진행 버튼과 클릭 대기 표시가 없다 — 요청이 있으면 이 이름의 요소를 더한다 |

- 루트 상태 클래스: `dialogue--open` · `--staging` · `--typing` · `--waiting` · `--choosing` · `--narration` · `--thought` · `--speaker-<ID>` · `--has-<키>` · `--log-open` · `--auto`.
- **글 더하기(코드 없음)**: 프로필 · 장소 · 대사 노드의 추가 글에 키(예 `affiliation`)와 글을 적고(대사가 우선), UXML에 `name="dialogue-extra-<키>"` Label을 둔다. 글이 비면 그 요소에 `dialogue-extra--empty`, 있으면 루트에 `dialogue--has-<키>`. 번역은 `<프로필 ID>.<키>` · `<대사 키>.<키>` 텍스트. 템플릿에 소속(`affiliation`) 예시가 있다.
- **동작 더하기**: `DialogueUIExtension`(또는 `IDialogueUIExtension`)을 상속한 컴포넌트를 UI 오브젝트(또는 자식)에 붙이면 열림 · 닫힘 · 대사(`OnLine(DialogueUI ui, DialogueLineInfo line)` — 대사 노드 · 프로필 · 이름 · 글 · 추가 글) · 선택지 순간에 불린다. 요소는 `ui.Element("이름")`.
- **움직임**: UI Toolkit 요소는 Animator로 움직이지 않는다. '상태가 바뀌면 부드럽게'는 USS `transition` + 루트 상태 클래스로. 키프레임 · 반복 · 프레임 애니메이션은 **UI 모션** 에셋(`Create → MomoiProject → 다이얼로그 시스템 → UI 모션`: 투명도 · 이동 · 크기 · 회전 · 색 곡선, 프레임 목록, 한 번/반복/왕복)을 `DialogueUI`의 모션 칸(순간 × 요소 이름 × 모션 — 순간: 열림 · 닫힘 · 줄 시작 · 화자 바뀜 · 클릭 대기 · 선택지 나타남 · 선택지 고름)이나 그래프의 'UI 모션' 효과로 재생한다.
- 대사 로그 줄 모양은 `DialogueUI.logEntryTemplate`(UXML).
- **스탠딩**: '스탠딩 프리팹'이 비면 표정 스프라이트 두 장을 크로스페이드(`SpriteStandingView`, 높이 `standingHeight`). 스파인은 프리팹에 `SpineStandingView`(스파인 런타임 들이기는 `Modules/Testing-Assets.md`): 런타임을 이름으로 찾아(`SkeletonAnimation` · `SkeletonGraphic` · `SkeletonMecanim` — 붙일 때 한 번만) 표정 ID와 같은 이름의 애니메이션을 튼다(다르면 짝 목록). 예외 스프라이트는 스파인에 쓸 수 없고, 로그 얼굴은 프로필의 logIcon을 넣어야 보인다. 다른 방식(Live2D 등)은 `StandingView`를 상속한다.

## 7. 동작 규칙(클릭 · 시간 · 오디오)

- 클릭 한 번에 한 단위: 연출 대기 중이면 막지 않는 효과를 끝 모습으로 보내고 대사를 시작, 타이핑 중이면 글을 다 보이고, 다 나왔으면 다음 대사로.
- '진행 중 클릭 막기'가 켜진 효과가 도는 동안(시작 전 기다림 포함) 클릭 · 선택은 무시된다(신호 고리의 두 번째 바퀴부터는 막지 않는다). 클릭 뒤 0.12초는 다음 클릭을, 선택지를 고른 뒤 고름 모션(`choicePickDelay`) 동안은 다른 고름을 버린다.
- 스킵(`SkipToChoice`): 막는 효과까지 끝 모습으로 보내며 다음 선택지(또는 끝)까지 간다. 지나가는 줄의 한 번짜리 연출(효과음 · 이펙트 · 번쩍임 · 흔들기 · UI 모션 · 프로젝트 효과)과 목소리는 내지 않는다. **값 바꾸기 · 신호는 그대로 한다.**
- '시간 진행(클릭 무시)' 대사는 클릭을 받지 않고, 머무는 시간은 막는 효과가 끝난 뒤부터 잰다. 자동 진행: '클릭' 대사가 다 나오고 막는 효과가 없으면 autoDelay 뒤 클릭한 것으로 친다(목소리가 나오는 동안은 기다린다).
- 다음 줄로 넘어갈 때 이 줄에서 시작한 효과는 끝 모습으로 마무리한다('다음 대사로 넘어가도 계속' 제외).
- 오디오(`Modules/Audio.md`): 배경 음악 → 브금 채널(효과의 진행 시간 = 페이드. 끝나면 다이얼로그 전 브금으로 — 음량 · 반복 포함, `DialogueStage.restoreMusicOnEnd`. 브금을 정하지 않은 다이얼로그는 건드리지 않는다), 효과음 → 효과음 채널, 목소리 → 목소리 채널(목소리 없는 대사에서 멈춤).
- 끝나면 목소리를 멈추고 브금 · 카메라를 되돌리고 남은 이펙트를 지운다. `DialogueStage.clearOnEnd`(기본 켬)는 배경 · 스탠딩 · 이미지 · 어둡게 · 레터박스를 지울지만 정한다.
- 대사 로그(로그 버튼 또는 글상자 위에서 휠을 위로)를 보는 동안 다이얼로그 시간이 멈춘다. 얼굴은 로그 얼굴 → 그때 스탠딩 → 기본 스탠딩 순으로 찾는다.
- 언어를 바꾸면 지금 대사 · 선택지 · 로그가 새 언어로 다시 그려진다(목소리 · 모션은 다시 내지 않는다).
- 타이핑은 알려진 리치 텍스트 태그(`<b>` · `<color=…>` · `<link=…>` …)만 태그로 센다. "<주인공>"처럼 태그가 아닌 꺾쇠 글은 글자라 한 글자씩 나온다.

## 8. 시트

`MomoiProject → 다국어 → 시트 내보내기 (CSV)`(`Modules/Text.md` 6절)에 다이얼로그 대본이 재생 순서대로(분기 · 선택지 모두) 함께 나간다: 키, 문맥 열 `dialogue` · `location`(그때 장소 이름) · `speaker`(화자 이름, "(생각)", 해설, 선택지는 "▶ 선택지"), 원문(그래프), 번역 칸, 메모(대사 노드의 `comment`). 화자 다른 이름 · 추가 글, 원문 표에 아직 없는 프로필 · 장소 이름도 나간다. 연출은 내보내지 않는다. 가져올 때 대사의 원문 칸은 읽지 않는다(원문은 그래프가 기준). 다이얼로그 시스템이 `ITextSheetSource`로 행을 더한다. 시트 규격은 아직 임시다.

## 9. 현재 동작 — 대화가 중심인 게임에서 알아 둘 것

- **대사 진행은 행동 밖이다**: 클릭 · 선택지 고르기는 행동이 아니다. Undo는 대사 위치를 되돌리지 않는다(값 바꾸기 행동을 Undo하면 값만 돌아간다). 다이얼로그 선택지는 선택 대기(`Game.Ask`)가 아니라 `Game.IsWaiting`은 거짓이다. 대신 대사가 열린 동안 `GameView.Busy`가 참이다(`BlocksInput`).
- **진행 저장 시점**: `dialogue.progress`는 시작할 때 · 대사에 들어갈 때 · 끝날 때 행동 밖에서 바뀐다. 판 저장(행동마다 · N초마다 · 이벤트 때)은 행동 · 이벤트가 계기라, 대사만 넘긴 진행은 다음 저장(다음 행동 뒤, 또는 끌 때)에 함께 들어간다. 그사이 강제 종료되면 넘긴 대사는 남지 않는다. 더 자주 남기려면 화면 코드가 행동 밖에서 `GBibleRuntime.SaveRun(session)`(장면이 바뀔 때 등).
- **이전 대사로 되감기는 없다**: `Resume(snapshot)`은 그 줄의 화면 상태를 적용하고 그 줄부터 다시 띄울 뿐, 그 뒤의 값 바꾸기를 되돌리지 않는다. 스냅샷에는 지나온 길이 없어 이어 간 대화는 진행 기록을 남기지 않는다(판 저장의 진행 칸이 비워진다 — 저장 이어 가기는 `ResumeSaved`). 대사 로그는 보기만 한다.
- **읽은 대사 기록은 없다**: 읽은 대사만 건너뛰기는 없다(`SkipToChoice`는 읽었는지와 상관없이 선택지까지). 대사 로그(`Log`)는 지금 재생 중인 것만 들고 저장하지 않는다.
- **세이브 여러 칸**: 프로필 하나에 판 저장을 여러 칸 두려면 DB › 시작 파일 › Bootstrap의 '세이브 슬롯이 프로필을 함께 씀'을 켠다(해금 · 갤러리는 모든 칸이 함께, 칸마다는 판만 — `Modules/Save-Settings.md`). 끄면(기본) 슬롯이 프로필 · 판을 함께 묶어 해금 · 갤러리도 칸마다 따로 논다. 어느 쪽인지는 묻는다(`Modules/Core.md` 1절). 대사 중에 저장해도 진행이 판에 함께 들어간다.

## 10. 주의할 점

- "[다이얼로그] 다이얼로그 재생기가 없습니다…" → 반영 스크립트에서 UI 템플릿을 만든다(2절).
- "[다이얼로그] '…'에 시작 ID '…'가 없습니다." → 시작 노드의 시작 ID를 확인한다. "[다이얼로그] 다이얼로그 '…'가 없습니다(시작 ID '…')." → ID 오타이거나 자리용 다이얼로그를 만들지 않았다.
- 대사 중 화면 버튼의 행동이 안 먹음(`BlocksInput`) · 다이얼로그가 열리면 전투 연출(`GameView.Present`)이 멈춤(`pauseGame`이 게임 시간을 멈춘다) · 미리보기 시간 막대를 옮겨도 값이 안 바뀜 → 정상이다.
