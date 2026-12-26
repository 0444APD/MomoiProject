# 라이브러리 개발 — GBible 자체를 고치는 세션의 규칙

GBible 저장소 자체를 고치는 세션(라이브러리 세션)과, 깃 관계자의 대화 업데이트 동안의 게임 프로젝트 세션(`Maintain/GBibleUpdate.md` 4절)이 따른다. 게임을 만드는 규칙은 `Start/` · `Modules/`가 가진다. 지금 상태 · 안건 · 미해결은 패키지 루트 `HANDOVER.md`, 배포 절차는 `Maintain/GBibleUpdate.md` 5절, 문서를 고치는 곳은 같은 문서 6절.

## 1. 대화 · 보고

- 개발자에게는 존댓말. 개발자가 "정리"를 요청하면 번호 · 불릿 · 표 · 그림 없이 문단만.
- 작업 · 테스트의 양은 말하지 않는다.
- 직접 확인하지 못한 것(실제 화면 · 소리 · 스파인 · 마우스 조작)은 답에 늘어놓지 않고 `Documentation~/PendingChecks.md`에 쌓는다. 개발자가 "뭐부터 차례대로 확인하면 돼?"라고 물을 때만 단계별로 알려 준다.
- 니즈에 대한 방안은 상세히 설명한다. 경고 · 주의는 3요소(7-1)를 침범할 때만 하고, 해결하다 생긴 새 문제도 3요소를 침범하지 않으면 조용히 해결한다. 개발자가 확인 · 답해야 할 것만 나열한다. 3요소를 거스르지 않는 선에서는 기능을 자유롭게 덧붙여도 된다.
- 개발자는 기본 문법과 Unity 작동 방식을 아는 정도다. 멀티플레이 · 고도의 래핑 · 추상화 구현은 구조 · 흐름 · 개념 · 작동 방식을 설명한다.
- 설계 선택이 필요하면 추천을 붙여 묻고, 개발자가 정한 것은 되묻지 않는다.
- 새 기능 · 개념의 화면 이름(메뉴 · 창 · DB 칸 · Block · 문서 용어)은 임의로 짓지 않고 개발자에게 확인받는다(확인 전에는 가안). 코드 안 이름은 AI가 쓰기 편한 쪽으로 짓는다.

## 2. Git

- 저장소 = 패키지 폴더 `Packages/com.momoi.gbible`(embedded 패키지 `com.momoi.gbible`, 표시 이름 GBible). 원격 `https://github.com/0444APD/MomoiProject`(옛 이름 `UnitySystem` — GitHub가 옛 주소를 이어 주지만, 같은 계정에 `UnitySystem` 저장소를 새로 만들면 끊긴다). 작업 브랜치 `rebuild`.
- 브랜치: `master`(원격 = **배포 브랜치** — 다른 프로젝트가 받는 곳. 올릴 때는 `git push origin rebuild:master`, 빨리 감기만). `legacy`(로컬에만 있다 — 옛 시스템 참고용, 원격에는 `master` 이력의 첫 커밋들에 옛 시스템이 남아 있다). 태그 `momoi-final`(커밋 c0923a0 — 지운 작성 전용 코드 · 도움말 · 샘플이 남아 있다).
- **푸시는 개발자가 요청할 때만.** 평소에는 로컬 커밋만. 깃 관계자가 게임 프로젝트 세션에서 대화로 GBible 업데이트를 말한 때는 그 말이 커밋 · 푸시의 요청이다(`Maintain/GBibleUpdate.md` 4절).
- 커밋 작성자는 **업데이트를 하는 깃 사용자의 이름** — 그 PC의 git `user.name` · `user.email` 그대로(예: 저장소 주인은 `0444APD`, 관계자는 `hatobato`). 메시지 끝에 일한 모델의 이름으로 `Co-Authored-By: Claude … <noreply@anthropic.com>`. 여러 줄 메시지는 파일로(`git commit -F`).

## 3. 파일 편집 주의 — 실제로 사고가 났던 것

- **PowerShell 5.1 `Get-Content`는 BOM 없는 UTF-8을 cp949로 읽어 한글을 깨뜨린다.** 편집은 Edit/Write 도구 또는 `[IO.File]::ReadAllText` · `WriteAllText`만. PowerShell 5.1 스크립트 파일에 한글이 있으면 BOM이 필요하다.
- Unity가 읽는 폴더의 새 파일에는 `.meta`를 직접 만든다(`fileFormatVersion: 2` + 새 GUID, 폴더는 `folderAsset: yes`, asmdef는 AssemblyDefinitionImporter). Unity가 꺼져 있으면 저절로 생기지 않고, 빈 `.meta`면 그 파일이 무시된다. `~`로 끝나는 폴더(`Documentation~` · `Tools~`)와 점으로 시작하는 폴더는 Unity가 읽지 않으므로 `.meta`를 만들지 않는다.
- ScriptableObject · MonoBehaviour 클래스는 **파일 이름과 클래스 이름이 같아야** 한다(DB 종류마다 파일 하나).
- 정적 참조로 **파괴된 Unity 오브젝트를 만지지 않는다**(Unity null 비교를 쓴다 — 플레이 모드 뒤 에디터 업데이트가 로그를 수 GB로 채운다).
- 필드 이름 `position`은 `GraphNode.position`과 겹친다(효과의 화면 위치는 `screenPosition`).
- UXML 주석 안에 `--`를 쓰지 않는다. XML로 읽히지 않으면 Unity는 콘솔에 파일 이름 없이 한 번 남기고 예전 가져오기를 쓴다 — 컴파일 검사 훅(`Tools~/compile-check.sh` · `.ps1` — 둘은 같은 검사다. 한쪽을 고치면 다른 쪽도)이 UXML도 XML로 읽어 막는다.

## 4. 검증 절차

맥에서는 컴파일 검사(게임 프로젝트 폴더에서 `sh .claude/hooks/compile-check.sh --always < /dev/null`)와 아래 4를 한다. 1~3의 검증 스크립트(`Tools/*.ps1`)는 Windows PowerShell 스크립트라 맥에서 돌지 않는다 — 서버 조건 컴파일과 플레이어 조건 컴파일은 맥에서 확인되지 않은 것으로 남기고 알린다.

- 스크립트 자리: 개발 프로젝트 루트의 `Tools/`(저장소 밖 — 예전 개발 프로젝트 `D:/Unity/Projects/UnitySystemProject`). 패키지 위치는 `Packages/com.momoi.gbible` · 예전 `Assets/Code/System` 둘 다 찾는다.

1. `powershell -File Tools/CompileOffline.ps1` — 에디터를 연 채로 모든 어셈블리(모듈 포함) 오프라인 컴파일. 경고 0을 유지한다.
   - `powershell -File Tools/CompilePlayer.ps1 [-Extra "DEVELOPMENT_BUILD" | "UNITY_SERVER"]` — 런타임 어셈블리만 플레이어 빌드처럼(에디터 심볼 · UnityEditor 참조 없이). `#if UNITY_EDITOR` 밖에서 에디터 API를 쓰면 여기서 걸린다(직렬화 칸의 CS0649 경고는 정상).
   - `Tools/VerifyServerCore.ps1` — 코어를 서버 조건으로 컴파일.
   - `Tools/CompileMatrix.ps1`은 예전 구조 기준이라 쓰지 않는다.
2. `powershell -File Tools/RunCoreTests.ps1` — Unity 없이 코어 테스트(자체 NUnit 대역 `Tools/CoreTestHarness/Shim.cs` — `Assert.IsInstanceOf`가 없다). 새 코어 테스트 파일은 스크립트의 목록에 등록한다.
3. `powershell -File Tools/Verify.ps1 [-Filter 이름] [-SkipPlayMode]` — Unity 배치 테스트(EditMode · PlayMode). **개발자의 에디터가 이 프로젝트를 열고 있으면 못 돌린다**(에디터 로그 `Logs/Editor.log`). 결과 로그 `Logs/Verify/`.
4. **Unity를 연 채로**: 규칙 테스트는 `Logs/MomoiProject/RunTests.request`(→ `TestResults.txt`, 내용이 `all`이면 GBible 테스트까지), 화면 확인은 `Logs/MomoiProject/Play.request`(→ `PlayResults.txt` + `Captures/*.png` — 플레이에 들어가 열기 · 누르기 · 테스트 명령 · 찍기, `Editor/Data/PlayRequests.cs`. 키보드 · 마우스 · 패드로 조작하고 읽는 단계는 `PlayActs.cs` · `PlayHands.cs` · `PlaySight.cs`). 둘 다 요청마다 에셋을 새로 읽는다(Unity는 창을 볼 때만 저절로 새로 읽는다). 요청 파일이 남아 있으면 에디터가 모달 창에서 멈춘 것이다 — 창 목록은 Win32 `EnumWindows`로 읽을 수 있다. 창의 단추는 대신 고르지 않는다.
5. **실험실** `D:\Unity\Projects\UITemplateLab`: 이 저장소의 git 클론을 Packages에 둔 Unity 프로젝트(원격 = GitHub). 고친 것은 이 저장소에 커밋하고 실험실에서 받는다. 화면 · Unity 안의 동작은 여기서 확인한다(보드 런 자원은 쓰지 않는다).

- Unity 안에서만 도는 시험: 다이얼로그 `Optional/Dialogue/Tests`(에디터), 인벤토리 `GBible.Inventory.Tests`, 화면 쪽 `Tests/Editor/PresentationTests.cs`(EditMode — 대기열은 돌지 않고 넣기 · 남은 것까지) · `Tests/PlayMode`(`GBible.Tests.PlayMode` — 플레이 중 호스트 코루틴으로 대기열을 돌린다. `GameView.StallSeconds`를 줄여 멈춘 연출 넘기기를 본다). Test Runner로 돈다. `TestRuns` + `GBIBLE_TEST_FRAMEWORK`(Test Framework 1.1 이상)가 Test Runner 실행 동안 테스트 어셈블리를 고정한다(`GameAssemblies.KeepTests`).

## 5. 명명 · 표현

- 말의 뜻 · 바로잡은 이름은 `Modules/Naming.md`(쓰지 않는 말 표 — 스탯 · 밸런싱 값 · 액티브 효과 · 패시브 효과 · DB · 인스턴스 · 컨텍스트 …). 여기는 라이브러리 코드 · 에디터 화면의 규칙만 둔다.
- ID는 lowerCamelCase와 점(`playerGold` · `player.inventory` · `item.ironSword`). 대소문자만 다른 ID는 중복으로 막는다. 새 항목 ID 제안은 접두어 + 번호(`keyword3`). ID는 구조 의미를 갖지 않는다(번역 키도 고정 무작위 ID `line.xxxxxxxxxx`).
- 에디터 글은 한국어. 칸 이름은 `[FieldLabel]`, 없으면 프로젝트의 낱말(`GameHub.Words`), 그것도 없으면 코드의 변수 이름이다. 논리 Block은 `&& AND` · `|| OR` · `! NOT`. 조건 · 결과는 자연어 문장(`Natural`)으로 보인다.
- 탭 "로그", 로그 조건 Block "비교", "플레이어 데이터", 기능 이름 "다이얼로그 시스템"(탭 "이야기 설정" · "대화 배경", 창 "씬 모니터").
- 플레이어 데이터를 "상태" · State로 부르지 않는다(코드 이름도 `PlayerData…`). 다른 뜻의 이름(`StageState` · `SetupState`)은 그대로. 저장 파일 JSON의 `"state"` 키는 호환을 위해 그대로 둔다(화면에 안 보임).
- 이벤트는 **쏜다**(알린다)와 **받는다**(신호를 받고 매개변수를 읽는다)로 말한다.

## 6. 알아둘 기술 사항

### 6-1. 구조

Unity 6000.6.3f1(Unity 6.6)에서 개발한다. PC 전용(모바일은 고려하지 않는다).

| 폴더 | 어셈블리 | 내용 |
|---|---|---|
| `Runtime/Core` | `GBible.Core` | 게임 로직. **UnityEngine을 쓰지 않는다**(.NET 서버에서도 그대로 컴파일 · 동작, 경고를 에러로 검사) |
| `Runtime/Unity` | `GBible.Unity` | 데이터 에셋(`GameData`) · 런타임 시작 · 저장 · 게임 시간 · 화면 · 다국어의 Unity 쪽 · 오디오 · 멀티 창구 |
| `Editor` | `GBible.Editor` | 디자인 시스템(`Gs*`) · DB · 상세 · 통합 모니터 · 테스트 씬 도구 · DB 반영 스크립트 · 검증기 · 생성 코드 · AI 요청 파일 |
| `CodeGen` | `Unity.GBible.CodeGen` | 생성 코드(`MirrorWeaver` · `MirrorILPostProcessor`). Unity는 이름이 `Unity.`로 시작하고 `.CodeGen`으로 끝나는 어셈블리에만 ILPostProcessor 참조를 붙인다(네임스페이스는 `GBible.CodeGen`). 의존 `com.unity.nuget.mono-cecil` |
| `Optional/Dialogue` | `GBible.Dialogue` · `.Editor` · `.Tests` | 선택 모듈(규칙 · 그래프 · 무대 · 씬 모니터). 코어는 참조하지 않는다 |
| `Optional/Inventory` · `Input` · `Steam` | `GBible.Inventory`(+ `.Tests`) · `GBible.Input` · `GBible.Steam` | 선택 모듈(입력은 Input System, Steam은 Steamworks.NET 패키지가 있어야 켜진다) |
| `Tests` | `GBible.Tests.Editor` · `GBible.Tests.PlayMode` | 시험 |
| `Fonts/Pretendard` · `Tools~` · `Documentation~` | — | 기본 글꼴(SIL OFL 1.1 원본 — 파일과 `LICENSE.txt`를 고치지 않고 함께 둔다) · 컴파일 검사 훅 · 문서(Unity가 읽지 않는다) |

- 모든 asmdef는 `overrideReferences`로 외부 DLL 자동 참조를 막는다.
- 게임 프로젝트 쪽 자리: 시스템 · AI = `Assets/MomoiProject/`(`Code` · `Data` · `UI` · `Generated` — `ProjectFolders`), 받은 리소스와 게임 씬 = `Assets/Dev`, 받을 파일 = `Inbox/`, 설정 `ProjectSettings/MomoiProject/`.

### 6-2. 코드 사실

- `EditorDatabase.All`(작업본 포함) vs `Committed`(실제 에셋). 생성 코드 · 런타임 목록은 `Committed`.
- 클래스 목록을 새로 만들면 `ProjectCode` 필터(내 코드 범위 — 프로젝트의 데이터 클래스만)를 거친다. 필요할 때만 `ProjectSettings/MomoiProject/ProjectCode.json`에 쓸 폴더 · 뺄 폴더 · 뺄 네임스페이스를 더한다.
- 규칙 등록 자리는 `GBibleRuntime.SessionCreated`(모든 세션 — 화면 · 멀티 서버 · 시험 모드 · 매칭 방)다. `Started`는 화면 세션에만 와서, 거기 두면 서버 세션에서 규칙 등록이 빠진다.
- 코어에 static 전역 상태가 없다(세션 인스턴스의 `Game`). 정적인 것은 클라이언트 편의용 `GBibleRuntime.Game`뿐.
- 새 선택 기능은 `GameFeatures.All`에 한 항목(이름 · 심볼 · 어셈블리 · 데이터 클래스)을 더하고 asmdef에 `defineConstraints`. 상태의 원본은 `ProjectSettings/MomoiProject/Features.json`, 심볼은 거기서 파생된다(`GameFeatures`). 켠 기능의 에디터 어셈블리는 `GameFeature.EditorAssemblies`로 프로젝트 Editor asmdef가 저절로 참조한다.
- 실행 중 리플렉션 대신 생성 코드: `MirrorWeaver`가 `[Serializable]` · `[PlayerData]` · `[GameEvent]` 형식에 `__gb_*` 메서드를 만들고 `MirrorCode.RegisterAccess`로 등록한다(생성 코드가 없으면 리플렉션 + `Mirror.Warn` 한 번). 남긴 리플렉션은 시작 때 · 개발 도구(`Simulation`) · 선택 패키지 연결(`LocalizedText` · Spine) · 익명 객체 텍스트 인자뿐이다.
- 라이브러리 내부 id는 `$` 접두어(`$mod1` · `$status1` …), 라이브러리 키는 `$modifiers` · `$statuses` · `$schedule` · `$choices` · `$world` — DB id와 겹치지 않는다.
- 옛 이름 `GameSystems`를 잇는 코드: `TypeResolver`(옛 형식 이름) · `GameFeatures`(옛 심볼 `GAME_SYSTEMS_*`) · `LegacyNames`(저장하지 않은 DB 변경) · `EventTrigger.ResolvedType`(옛 이벤트 이름).
- 확장 입구: `ITextSheetSource`(텍스트 시트에 행) · 통합 모니터의 `HubProject`(지금 · DB · 명령에 보일 것) · 다이얼로그의 출구(`EffectNode` · `IStageLayer` · `IChoicePresenter` · `StoryLink` … — `Modules/Dialogue-Extend.md`).
- 선택 요소 템플릿(`Documentation~/AI/Templates/Elements/*.cs.txt`)은 `Tests/Editor/Elements`의 사본(네임스페이스만 다름)으로 컴파일 · 비교한다(`ElementTemplateTests`) — 템플릿을 고치면 사본도.
- 프로젝트로 복사되는 틀(CLAUDE.md 칸 · 훅 · 모드 `hub-link` · 명세서 · 결정 기록)은 `Editor/Data/ClaudeFiles.cs`가 맞춘다.
- enum 한글 이름은 `InspectorName`(Core는 `#if UNITY_2020_1_OR_NEWER`).
- UI Toolkit: 패널에 붙지 않은 요소는 클릭 이벤트가 전달되지 않고 `ScrollView.ScrollTo`가 예외(패널 확인 필요). `maxVisibleCharacters`가 없다(→ 알파 태그 방식). `backdrop-filter` · `filter` · `-unity-material` · 텍스트 외곽선/그림자 · 링크 이벤트 · 월드 공간 패널은 지원(6000.6에서 확인). USS 곡선에는 quad가 없다. URP 포스트(블룸)는 UI Toolkit 화면에 닿지 않는다.

## 7. 설계 원칙의 핵심

### 7-1. 정체 · 최상위 기준 · 3요소

- 정체: 로직 · DB 항목 · 화면 · 테스트 도구는 AI가 문서를 보고 코드로 만든다. GBible은 개발자가 그것을 에디터에서 읽고 · 밸런싱 값을 바꾸고 · 테스트하는 도구다. 개발자가 직접 하는 것은 밸런싱 값 · 다이얼로그 그래프 · 씬의 레벨 배치 · 리소스 주기. DB 항목은 레벨까지 모두 요청으로 만든다.
- 최상위 기준(아래 모든 원칙보다 우선): 범용 기능을 최대한 구축해 작업을 줄이고, 테스팅과 레벨디자인(아이템 · 유닛 추가 등) 단계의 비용을 줄인다. 단, 요소마다의 고유 로직과 프로젝트마다의 런(게임 플로우 진행) 스크립트는 프로젝트에서 쓰는 것이 기본이다.
- 모든 설계는 **3요소**를 지킨다. 니즈를 채우는 유일한 방법이 3요소를 침범할 때만 개발자에게 경고한다.
  1. **AI가 틀리지 않고, 되돌아가지 않으며, 예외가 생기지 않는다**(첫 단계에서 예외를 막는다). `List` 대신 래핑된 새 타입 · 추가 문법을 통해서만 요소를 제어 · 타입마다 예외 처리 같은 것은 피하고 다른 방법을 먼저 찾는다(어트리뷰트는 괜찮다).
  2. **멀티플레이와 연동되고 패킷 송수신 성능이 뛰어나다**(프레임 지연 · 렉 없는 멀티).
  3. **실행 중 리플렉션 같은 무거운 작업으로 성능 문제가 생기지 않는다** — 게임이 켜질 때의 첫 초기화는 무거워도 되니 리플렉션은 그때 몰아넣는다.

### 7-2. 원칙

- **개발자는 에디터에서 읽고 바꾼다.** 명세 · 이름 · 연결 · 수치 · 연출은 에디터에서 보이고 바뀐다. "코드에는 빈 필드만, 의미는 에디터에서"(키워드 연결 · 필드 규칙)가 기본 패턴. 코드로 쓸 필요가 없는 것은 전부 DB와 에셋의 칸으로 — 바꾸는 일은 AI가 말을 듣고 한다.
- **실수는 사람의 주의가 아니라 도구가 막는다.** 타이핑하는 문자열을 최소화하고(ID는 목록에서 고르기 · 드롭다운), 검증기 · 계약 테스트가 편집 · 저장 · 빌드 시점에 차단한다(검증 오류면 빌드가 막힌다).
- **정보 전달이 뚜렷하다.** 모든 조건 · 결과는 사람이 읽는 문장으로, 모든 변화는 원인과 함께 기록된다.
- **독립성.** 어느 프로젝트에 넣어도 동작한다. 의존이 없으면 에러 없이 비활성화된다.
- **구축 비용보다 사용 편의.** 판단 기준은 이후의 사용 편의다.
- **식별자는 한 곳에서.** ID로만 식별하고(표시 이름 필드 없음), DB에서 짓고 어디서든 고른다. 이름 바꾸기는 모든 참조 · 저장 · 생성 코드가 따라간다. 플레이어에게 보일 이름은 텍스트 `<id>.name`. 예외는 밸런싱 값의 개발자용 표시 이름(`label`)뿐이다.
- **안전한 편집 흐름.** 개발자가 통합 모니터에서 고친 값은 그 항목에 바로 쓴다. AI의 반영 스크립트가 바꾼 것은 겹치는 ID를 먼저 확인하고 한꺼번에 적용한다(막힌 것만 '적용 전').
- **상태로 푼다.** Undo · 스킵 · 미리보기 시간 이동 · 저장 · 불러오기를 "행동 기록 + 상태"로 해결한다(연출도 끝 모습 상태 → 앞뒤 차이로 그리기).
- **선택 모듈과 코어의 분리.** 모든 게임에 필요한 것(오디오 · 다국어 등)은 코어, 선택적인 것(다이얼로그 · 인벤토리 · 입력 · Steam)은 모듈. 코어는 모듈을 모르고, 모듈은 확장 입구로 끼어든다.
- **추측으로 만들지 않는다.** 프로젝트마다 달라지는 부분은 확장 입구를 두되, 장르마다 완전히 다른 것(UI · 카메라 · 조종 … — 7-6)은 GBible 코드에 넣지 않고 AI가 프로젝트마다 만든다. 일반화한 UI · 시각 효과 기법은 복사해 쓰는 틀(`Documentation~/AI/Templates/`)로 둔다. 잔재 코드는 과감히 지운다.
- **UI는 계약(이름) 기반.** 코드는 이름으로만 요소를 찾고(처음 한 번, 이후 캐시), 모양 · 계층 · 스프라이트는 프로젝트가 바꾼다. 템플릿은 출발점(복사본을 만든다 — 라이브러리 업데이트가 디자인을 덮지 않는다), 상태 클래스 + USS 전환 + UI 모션 에셋, 인스펙터 연결 확인.
- **상속보다 조립.** 한 개념 = 한 클래스. 기능은 기능마다 비어 있을 수 있는 `[SerializeReference]` 필드(`public Usable usable;` — null이면 없음, `if (item.usable is { } use)`).
- **다국어가 기본.** 모든 플레이어용 글은 텍스트 키 · 문장 틀로, 한국어 조사 · 복수형까지 문법으로.
- **정의와 런타임 상태를 구분한다.** 정의는 DB(원본 ScriptableObject, 항목당 에셋 1개, Force Text — git diff · 머지), 플레이 중 값은 통합 모니터. DB 등록은 `GameData` 상속(opt-in, TypeCache 탐색 — 추상 · 제네릭 · `[HideInDatabase]` 제외). 항목 안의 일반 클래스는 독립 표가 아니라 항목 내부 필드.
- **관찰성은 공통 계약.** 모든 시스템은 상태를 확인할 수 있어야 한다: 스냅샷 · 변경 기록(대상 · 이전 → 새 값 · 원인) · 디버그 명령. 모든 기록은 원인 기록 ID를 가져 인과 사슬을 따라간다(통합 기록 Journal). 출시 빌드에서는 기록 비용을 없앤다.
- **폴링 없는 평가.** 조건은 읽은 키에 연결되어 바뀐 키의 조건만 평가한다. 시간 조건만 주기(`PollInterval`). 불러온 직후 전체 평가(소급 달성).
- **블록은 적게.** 블록 조합으로 스크립트 언어를 만들지 않는다. 복잡한 동작은 새 Block 클래스로. 블록 계약(기본값 생성 · `Describe` · 의존 키 또는 주기 · 저장 → 복원 동일)을 계약 테스트가 강제한다(의존도 주기도 없으면 "조용히 동작하지 않는 조건"이라 실패).
- **데이터 클래스에는 데이터 필드만.** 데이터 ↔ 화면 연결은 타입별 하드코딩 없이.

### 7-3. 행동 · 데이터 제약

- 모든 플레이어 행동은 데이터(`GameAction`)이고 행동 처리기를 거친다 — 이 한 경로가 멀티 · 행동 로그 · Undo · 리플레이를 함께 맡는다. 행동은 즉시 끝나고(확정 단계 없음) Undo는 이력에서 뒤부터.
- 행동마다 역연산 코드를 쓰지 않는다(부수효과 누락 시 조용히 어긋난다). 되돌리기는 기록된 변화 · 스냅샷으로.
- 모든 플레이어 데이터는 프레임워크가 추적하는 저장소에 둔다(숨은 static 상태 금지). 관찰 기록과 되돌리기 기록은 같은 데이터다. 행동 하나 = 한 트랜잭션 = Undo 단위.
- 도전과제 달성 · 결과는 Undo 이력에 넣지 않는다(`Data.Permanent`). 값만 돌아가므로 같은 진행을 되풀이해도 쌓이지 않는다(파밍 차단).
- 게임 로직은 `UnityEngine.Random` · `System.Random` · `Time`을 직접 쓰지 않고 시드 난수 스트림(용도별, 정수 기반 — 기기 간 같은 순서)과 게임 시계를 쓴다. Undo는 난수도 행동 직전으로 되돌린다("좋은 결과 나올 때까지 Undo" 차단).
- 결정론은 난수만 필수다. 전체 시뮬레이션 결정론은 게임별 선택. 되감기 · 리플레이는 재계산이 아니라 기록된 상태로.
- 로직과 표현을 나눈다 — 화면(트윈 · 파티클 · 다이얼로그)은 상태로부터 다시 맞춘다.
- 플레이어 데이터는 구역 둘: 판(세션 — 되감긴다) · 프로필(메타 — 도전과제 · 누적 · 해금, 되감기지 않는다).

### 7-4. 멀티 설계

- 셋 다 GBible 방식 4블록(행동만 올리고 바뀐 곳 · 이벤트를 내린다, 전송만 갈아 끼운다): 매칭큐(턴제 + 느린 실시간 서버 틱, 서버 권한) · 사설 호스트(실시간 친구 방, 방장 권한, Steam 로비 · 릴레이 — 내 캐릭터 이동은 각자, 판정은 방장) · 시험 모드. NGO · Mirror · Fish-Net 같은 동기화 라이브러리는 쓰지 않는다(플레이어 데이터 · Undo · 통합 모니터가 이미 ChangeSet 위에 있다).
- 서버 = Unity 서버 빌드(게임 규칙 코드 · DB를 그대로). .NET 전용 서버 · 정의 JSON 내보내기는 하지 않는다. 서버 코드 자체는 엔진 없는 코어라 시험에서 Unity 없이 돈다.
- 매칭 · 인증 · 저장은 창구(`INetMatchmaker` · `INetAuthenticator` · `INetPlayerStore`) + 가짜 구현, 실제 서비스 자리 `GameNet.TokenSource` · `GameNet.Rooms`. 플랫폼(Steam)은 어댑터로만.
- 2~4명. 방장 이어받기는 하지 않는다(방장이 나가면 판 끝). 멀티에서 플레이어 일반 무르기는 없다(기믹은 부분 되감기).
- 데이터 귀속: 기기 = 설정만, Steam 계정 = 도전과제, 나머지 전부 서버(사설 서버 · 매칭큐 모두).
- 서버 권한 쪽 보안: 클라이언트는 행동만 보내고 서버가 검증 · 실행한다. 재화 · 인벤토리 · 구매 내역은 서버의 플레이어 데이터에만. 숨긴 정보는 보내지 않는다. 경쟁 매치의 시드는 서버만 갖는다(끝난 뒤 리플레이용으로 공개). 결제 지급은 Steam 서버 확정 뒤, 주문 ID로 중복 방지. 모든 행동 · 결제에 고유 번호(멱등).

### 7-5. 에디터 디자인 언어

- UI Toolkit만(IMGUI · Odin 금지). 통합 모니터의 부품은 `HubUi`와 `Hub.uss`, 그 밖의 창(시작 설정 · 그림 맞추기 · 씬 모니터)은 `Gs*`와 `GsTheme.uss`를 쓴다. 창마다 따로 만들지 않는다.
- 다크 테마에 포인트 컬러 한 가지(핫핑크 `#FD5D83`)다. 목록은 이름만 늘어놓고 편집은 상세 창에서 한다.
- 게임 화면의 디자인은 `Modules/UI-Design.md`다(에디터 디자인과 다르다).

### 7-6. 하지 않기로 한 것

장르 프리셋(시작 설정에서 장르 고르기 — 명세서 · 질문으로 정한다) · UPM git URL 배포(서브모듈 · clone으로 쓴다) · 오디오 확장 · GBible 안의 UI · 인벤토리 UI · 2D/3D 유틸(런타임 코드로는 넣지 않는다 — 다듬어 확정한 화면 기법은 UI 키트 · 3D 필드 키트처럼 문서 + 복사해 쓰는 틀로 남긴다) · 카메라 · 조종 · 모바일 대응 · 이벤트 알림 컴포넌트 · 방장 이어받기 · 부분 유료화(팔 상품이 정해진 프로젝트가 생길 때까지) · 범용 '대상 고르기 · 필드 바꾸기' Block(기능 로직은 코드로) · 도움말 · 시작하기 안내 창 · 개발자용 안내서(지웠다 — 설명은 AI가 `Work/Explain.md`를 보고 직접 한다).

## 8. 라이브러리 코드 규칙

- 전용 네임스페이스(`GBible` …)에 둔다. 전역 네임스페이스 금지. 샘플 · 시험용 형식은 본체와 분리한다(시험이 만든 Block은 에디터 목록에서 숨는다 — `BlockTypes`).
- Core는 UnityEngine을 참조하지 않는다. 새 코어 코드는 서버 조건 컴파일(4절)을 통과해야 한다.
- 정적 필드 · 자동 속성 · 이벤트를 가진 형식에는 `#if UNITY_6000_7_OR_NEWER` / `[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]` / `#endif`를 붙인다(Unity 6.7 분석기 UAL0010 · UAL0013 경고 — 정적 값은 GBible이 플레이 시작 때 직접 비운다). 어셈블리에는 붙일 수 없다.
- 외부 에셋 의존 최소화: Odin Inspector · DOTween을 쓰지 않는다(프로젝트에 설치되어 있어도 — 내 코드 범위에서 저절로 빠진다). 연출은 자체 트윈(다이얼로그 효과 · UI 모션). 스파인은 직접 참조하지 않고 리플렉션 어댑터. 외부 패키지 들이기는 내려받기라 먼저 묻는다.
- [필수] 메뉴(`[MenuItem("MomoiProject/…")]`)를 만들지 않는다 — 개발자의 입구는 상단 도구 줄의 MomoiProject 버튼 하나다(`EditorTaskTests`가 막는다). 개발자가 자주 누를 것은 통합 모니터의 명령에, 드물게 쓰는 창과 기능은 `[EditorTask]`에 둔다(`Modules/Testing-Assets.md` 2-7). 저절로 되거나 AI가 코드로 하는 일에는 둘 다 두지 않는다.
- 기능을 넣거나 바꾸면 함께: 테스트 · 해당 모듈 문서 · 개발자에게 설명할 것이 달라지면 `Work/Explain.md` · Unity에서만 볼 수 있는 것은 `PendingChecks.md` · 업데이트 기록 '다음 배포'(`Maintain/GBibleUpdate.md` 5절).
- API 이름은 문서에 쓰기 전에 소스와 대조한다.
