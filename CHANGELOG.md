# GBible 업데이트 기록

GBible을 쓰는 모든 프로젝트의 AI가 **세션을 시작할 때** 읽는 곳이다(`Documentation~/AI/Maintain/GBibleUpdate.md` 2절). 프로젝트의 결정 기록(`Docs/Decisions.md` 'GBible' 절)에 적힌 **적용한 버전**보다 새 항목을 오래된 것부터 읽고, '알아 둘 것'을 숙지하고 '프로젝트에서 할 일'을 한 뒤 세션 일을 이어 간다.

## 쓰는 법(GBible을 고칠 때 — `Documentation~/AI/Maintain/GBibleUpdate.md` 4 · 5절)

라이브러리 세션이든, 깃 관계자가 게임 프로젝트 세션에서 대화로 업데이트를 말한 때(서브모듈 `Packages/com.momoi.gbible`, `Maintain/GBibleUpdate.md` 4절)든 순서는 같다.

1. **먼저 적는다**: 고치기 전에 맨 위 '다음 배포'에 무엇을 왜 바꾸는지 적는다(게임 프로젝트의 수정 요청이면 그 요청 줄을 옮긴다).
2. **고친다**: 코드 · 문서 · 테스트, 실험실(UITemplateLab) 또는 그 게임 프로젝트의 Unity로 확인.
3. **배포한다**: '다음 배포'를 실제로 한 것과 맞추고 버전 · 날짜를 붙인다 → `package.json`의 `version`을 같은 값으로 → 커밋(작성자 = 업데이트를 하는 깃 사용자의 이름 — 그 PC의 git `user.name`) → `git push origin rebuild:master` → 태그 `v버전`을 붙여 올린다(`git tag v0.2.0` · `git push origin v0.2.0`).

- 버전은 `0.가.나`. **가**를 올리는 것: 프로젝트에서 할 일이 생기는 변경(규칙 · API 이름 · 템플릿 · 데이터 모양 · CLAUDE.md 칸). **나**를 올리는 것: 프로젝트에서 할 일이 없는 고침 · 문서 보충.
- 항목마다 세 칸을 쓴다. 없는 칸은 "없음".
  - **바뀐 것**: 한 줄씩.
  - **알아 둘 것**: 바뀐 규칙과 다시 읽을 문서 · 절(AI가 그 절을 다시 읽는다).
  - **프로젝트에서 할 일**: AI가 읽고 그대로 할 수 있게 — 무엇을 · 어디서 · 어떻게 확인. 개발자가 정할 것(기획 · 저장 모양)은 "개발자에게 묻는다"로.

---

## 0.11.0 — 2026-12-18

**바뀐 것**
- **URP를 전제한다.** `package.json` 의존성에 `com.unity.render-pipelines.universal`. 무대 초점 흐림 셰이더(`GBibleStageBlur`)를 URP 셰이더 라이브러리(`Core.hlsl` · `TEXTURE2D` · `SAMPLE_TEXTURE2D`)로 다시 썼다(옛 `UnityCG.cginc` 대신).
- **UI 키트에 새 틀 셋**: 인접색 `KitColor`(Oklab — 밝기만 조금 다른 같은 계열 색) · 그림자 두른 글 `KitHalo` · 그라데이션 판 `KitFade`(그림 없이 메시로). `Kit.uss`에 `--kit-halo` · `--kit-shade`와 `kit-halo-*` · `kit-fade`.
- **KitPanel(도형 판)**: 원 `shape="Circle"` · 기울기 `--panel-skew` · 좌우 두 색 `--panel-fill-right` · 선 색을 면의 인접색으로 `--panel-line-auto` · 겹 선 `--panel-line2` · `--panel-outer` · `--panel-outer2` · 또렷한 그림자 `--panel-shadow` · 빛 번짐 `--glow`. 불투명한 둥근 면 · 원은 둘레를 매끄럽게 칠한다. `KitGeometry`에 `Quad` · `GrowQuad` · `Circle` · `ClipX` · `RoundRadius`, `Outline`이 볼록한 네모(꼭짓점 넷)도 받는다(직사각형 윤곽은 예전과 같다). 쓰지 않던 `Outline(Rect, KitPanel.Shape, float, bool[])`는 뺐다.
- **공통 빛 `KitGlow`**: USS `--glow` · `--glow-size` · `--glow-strength`를 KitPanel · KitGauge가 읽는다. `KitGlow.Apply` · `IsPoint` · `Brightest` · `Read`.
- 견본: `Panels`에 '그리는 방법' 줄, `ElementSpec`의 그라데이션을 `KitFade`로.
- 문서: 시각 효과는 GBible 틀부터 쓰고, 특정 모양은 틀 위에 프로젝트 요소로 덧붙이고, 일반화할 기법은 틀로 넣을지 묻는다. 기법이 닿는 대상(화면 UI · 2D · 3D) 표. 예시 `WorldPointer.Pick`이 2D · 3D 충돌체를 함께 본다.

**알아 둘 것**
- 다시 읽을 곳: `Modules/UI-Design.md` 2-1 · 5-2 · 5-3, `Modules/View-Scenes.md` 9절과 7절 첫 예시, `Modules/Setup.md` 2절, `Modules/Core.md`의 화면 쪽 도구 줄, `Maintain/GBibleUpdate.md` 3절.
- 화면 쪽 도구: 입력 · 카메라 · 이동은 그대로 프로젝트에만 만든다. UI · 시각 효과는 모양을 뺀 기법만 GBible 틀로 넣을지 개발자에게 묻는다.

**프로젝트에서 할 일**
- 프로젝트가 URP가 아니면(Project Settings › Graphics에 렌더 파이프라인 에셋이 없으면) 개발자에게 알린다 — 무대 초점 흐림은 URP에서만 그린다.
- UI 키트를 들인 프로젝트: `Templates/UI/Code/`의 `KitColor` · `KitHalo` · `KitFade`를 `Code/Client/Kit/`에 들이고 `KitPanel` · `KitFx` · `KitGauge`를 새 틀로 바꾼다(키트 사본을 프로젝트가 고쳤으면 그 부분을 살려 합친다). `Kit.uss`에 새 변수와 `kit-halo-*` · `kit-fade` 규칙을 옮긴다. 컴파일 뒤 패널을 쓰는 화면을 찍어 예전과 같은지 본다.
- 같은 일을 하는 프로젝트 코드(그림자 글 · 그라데이션 판 · 빛 번짐)가 이미 있으면 그대로 둔다 — 키트 것으로 바꿀지는 개발자가 정한다.

---

## 0.10.1 — 2026-12-16

**바뀐 것**
- 3D 필드 메뉴얼과 키트: 3D 배경 위에 2D 스프라이트를 세우는 탑다운 필드의 기법을 문서 `Modules/Field-3D.md`와 틀 `Templates/Field3D/`(셰이더 · 메시 만들기 · 붓 자국 그림 만들기)로 넣는다 — ① 스프라이트가 카메라에 대해 눕는 기울기 ② 타일 지도에서 로우폴리 배경을 세우는 방식과 붓 자국 텍스처 ③ 바닥 면의 변주(카펫 · 타일 톤) ④ 물 ⑤ 전장의 안개(벽은 한 칸 두께의 틀, 속은 조금 낮게 덮는 면) ⑥ 2D 요소의 그림자 ⑦ 원형 투과. 이유: 게임 프로젝트에서 다듬어 확정한 기법을 다른 프로젝트가 처음부터 다시 찾지 않게(깃 관계자 요청).
- 키트의 셰이더 · 코드는 게임 프로젝트(Unity 6000.7 · URP 17 Forward+)에서 쓰는 파일 그대로다(낮은 시점 · 탑다운 두 시점에서 화면으로 확인).
- GBible 런타임에는 넣지 않는다: 키트는 프로젝트에 복사해 고쳐 쓰는 출발점이다(UI 키트와 같은 방식 — 장르마다 다른 화면 쪽 도구는 프로젝트에 만든다는 원칙 그대로).

**알아 둘 것**
- 3D 배경 위에 2D 스프라이트를 쓰는 필드를 만들 때는 `Modules/Field-3D.md`를 먼저 읽는다(`Index.md` · `Modules/Core.md` 2-4 지도에 한 줄씩).

**프로젝트에서 할 일**
- 없음.

---

## 0.10.0 — 2026-12-14

**바뀐 것**
- 계정 값 각자 PC 보관(친구 방 협동): `GameNet.ClientAccounts`를 켜면 참가자가 들어갈 때 이 PC의 계정 값(계정 저장소의 `local:이름`)을 가져가고, 서버는 그 값을 그 사람 몫에 넣되 서버 저장소에 쓰지 않는다. 참가자는 받은 자기 계정 값을 이 PC에 쓴다(바뀌면 2초마다 · 끊길 때 · 나갈 때). 방장 자신의 계정은 지금처럼 방장 PC의 저장소. 이유: 각자 키운 진행이 어느 친구의 방에서나 이어져야 한다 — 지금은 참가자의 값이 그 방장 컴퓨터에만 남는다(게임 프로젝트 요청).
- 멀티플레이 규격 4: Hello에 가져온 계정 값, Welcome에 '이 사람 계정 값은 그 사람 PC가 맡는다'(서버가 그 값을 읽지 못했으면 거짓 — 참가자가 처음 값으로 자기 파일을 덮지 않는다). 규격 3의 클라이언트 · 서버와는 섞이지 않는다.

**알아 둘 것**
- 데이터 귀속(`Modules/Multiplayer.md` 1절 12 · 18, 4절 '계정 값'): 친구 방 협동은 계정 값을 각자 PC에 둘 수 있다(치트를 막지 못함 — 협동 · 유료 판매 전 단계용). 자체 서버로 가면 끄고 계정 저장소를 서버 DB로.

**프로젝트에서 할 일**
- 없음(기본은 꺼짐 — 지금 동작 그대로).

---

## 0.9.2 — 2026-12-13

**바뀐 것**
- 컴파일 검사 훅이 Unity 6.7에서도 돈다: `dotnet`을 `NetCoreRuntime`에 없으면 `DotNetSdk`에서 찾는다(`compile-check.ps1` · `.sh`). 이유: 6.7에는 `NetCoreRuntime` 폴더가 없어 검사가 매번 "C# 컴파일러를 찾지 못해 건너뜁니다"로 끝났다(게임 프로젝트 요청).
- 컴파일 검사 훅(Windows)이 빈칸이 든 프로젝트 경로에서도 돈다: 출력 경로를 따옴표로 감싼다. 이유: `C:\Unity\새 폴더`처럼 빈칸이 있으면 모든 어셈블리가 CS2001로 막혔다.
- Unity 6.7 경고 0: 정적 값을 가진 형식 122개에 `[NoAutoStaticsCleanup]`(6.7 이상에서만 — `#if UNITY_6000_7_OR_NEWER`). 6.7의 정적 값 자동 정리는 쓰지 않고 지금처럼 GBible이 플레이 시작 때 직접 비운다(동작은 그대로). 폐기된 API(`FindFirstObjectByType` → `FindAnyObjectByType`, `FindObjectsSortMode`, 씬 모니터 부가 효과 칸의 `GenericDropdownMenu.DropDown(…, bool)`)를 바꾸고, 다이얼로그의 형식 찾기가 `AppDomain` 대신 `GameAssemblies`를 쓴다. 이유: 6.7의 새 분석기 경고(UAL0010 · UAL0013 · UAC0005)와 폐기 경고 860여 개가 콘솔을 덮었다(게임 프로젝트 요청).
- 문서: 검증한 Unity 버전에 6000.7.0f1(README · `Modules/Setup.md` 2절), 라이브러리 코드 규칙에 정적 값 형식의 어트리뷰트(`Maintain/LibraryDev.md` 8절).

**알아 둘 것**
- 없음.

**프로젝트에서 할 일**
- 없음(에디터를 열면 `.claude/hooks/compile-check.ps1` · `.sh`가 저절로 새 것으로 바뀐다).

---

## 0.9.1 — 2026-12-13

**바뀐 것**
- AI 문서 정리(0.8.0 · 0.9.0에 들어간 줄): 두 곳에 있던 규칙을 한 곳으로 모으고, 자리가 어긋난 줄을 맞는 절로 옮기고, 내력 · 속 구조를 뺐다. 동작은 그대로다.

**알아 둘 것**
- 옮긴 자리: 참고 그림의 반투명 보정 · 그라데이션 디더는 `Modules/UI-Design.md` 3-9, Painter2D 둥근 면 함정은 3-4. `UseIntent.reason`은 `Modules/Stats-Abilities.md` 5-6. 찍은 그림을 붙이는 규칙은 `Start/Flow.md` 7절 머리(진행 답에도). `Modules/Dialogue-Extend.md`의 '하지 말 것'은 본문 규칙과 겹쳐 빠졌고 '형식 한눈에'가 13절이다.

**프로젝트에서 할 일**
- 없음.

---

## 0.9.0 — 2026-12-13

**바뀐 것**
- **컴파일 검사 훅이 macOS에서도 돈다.** 새 원본 `Tools~/compile-check.sh`(macOS는 zsh로 직접 검사, Windows는 Git Bash에서 `compile-check.ps1`로 넘김). 훅 한 줄이 두 OS 공통 `sh "$CLAUDE_PROJECT_DIR/.claude/hooks/compile-check.sh"`로 바뀌고, 시작 설정이 예전 PowerShell 한 줄을 새 줄로 바꾼다. 이유: Mac과 Windows를 오가는 프로젝트에서 Mac일 때 훅이 돌지 않았다(아스트라에 요청).
- **AI 요청 파일 둘을 더한다**: `Stop.request`(개발자가 켜 둔 플레이를 멈춘다 → `StopResults.txt`) · `GameView.request`(게임 뷰를 `1920x1080` 같은 고정 해상도로 · `restore`로 되돌림 → `GameViewResults.txt`). 플레이 요청이 바깥에서 멈추면 결과가 `상태: 중간에 멈춤 — n/m번 단계까지`다. 이유: 켜 둔 플레이가 컴파일 · 테스트를 막았고, 작게 도킹된 게임 뷰로는 캡처의 글이 읽히지 않았다(아스트라에에서 만들어 쓰던 것).
- **플레이 요청이 에디터 창을 다룬다**: 단계 `menu` · `capturewindow` · `clickwindow` · `setwindow`(창 찍기 공용 코드 `EditorWindowShots` — 씬 모니터 원격도 이것을 쓴다). 이유: DB · 모니터 · 프로젝트 도구 창을 찍고 눌러 볼 길이 없었다.
- 기본 화면(확인 · 고르기 · 일시정지)의 버튼에 이름: `yes` · `no` · `ok` · `skip` · `reroll` · `option-<ID>` · `resume` · `settings` · `toTitle` · `quit`(`ScreenUi.Button`에 `name` 인자). 이유: 플레이 요청의 `click`이 이름으로만 찾아 '예'를 누를 수 없었다.
- 에디터 UI 키트(`Gs.Apply`)가 창에 Pretendard를 입힌다(`EditorFont`가 다이얼로그 모듈에서 코어 `GBible.EditorTools.UI`로). 이유: DB · 모니터 창이 Unity 기본 글꼴에 한글만 OS 대체 글꼴이 섞여 그려졌다.
- `Game.TryUse(…, out string reason)` 겹: 못 쓴 까닭(조건 글 · '사용'을 막은 쪽이 `UseIntent.reason`에 적은 글 · 기본 글 `FailureKeys.UseBlocked`). 이유: 막히면 부른 쪽이 알 수 없었다.
- DB 반영 스크립트 바로 적용: 열어 두기만 한 작업본은 개발자 것으로 세지 않는다. 개발자가 고치던 작업본을 반영 스크립트도 고쳤으면 그것만으로도 경고하고, 적용될 때까지 그 스크립트를 돈 것으로 기록하지 않는다. 이유: 아무 알림 없이 '적용 전'으로 남고 다시 돌지 않았다.
- DB › 시작 파일의 이벤트 칸(판 저장 · 판 끝 · Undo 끊는 이벤트)이 켜진 선택 기능의 이벤트도 고른다. 이유: 다이얼로그를 켜면 넣는 판 저장 이벤트(`StoryNodeEntered` · `StoryEnded`)가 '찾을 수 없음'으로 보였다(동작은 맞았다).
- `package.json` 의존성에 `com.unity.modules.screencapture`. 이유: URP 빈 템플릿에는 없어 처음 여는 프로젝트가 컴파일 오류로 시작했다.
- 템플릿 `Templates/Elements/PassiveData.cs.txt`: 기본 가진 목록(`run` › `relics`)을 들일 때 고친다는 줄. 새 틀 `Templates/OpenQuestions.md`(답 기다리는 질문).
- 문서: 답 기다리는 질문 파일 `Docs/OpenQuestions.md`(`Start/Flow.md` 6절) · 눈에 보이는 것을 만들면 찍은 그림을 붙여 그림 기준으로 설명(7절) · 재사용 Block 자리(`Modules/Core.md` 5절) · 명세서 용어와 이름 문서가 다를 때(`Modules/Naming.md` 1절) · Painter2D 둥근 면 칠하기 함정(`Modules/UI-Design.md` 3-9).

**알아 둘 것**
- 다시 읽을 절: `Modules/Testing-Assets.md` 2절 표 · 2-2(새 단계 · 버튼 이름 · 상태 줄) · 2-6 · `Start/Flow.md` 6 · 7절 · `Modules/Setup.md` 12절(훅) · `Modules/Stats-Abilities.md` 7-3.
- 개발자가 켜 둔 플레이는 `Stop.request`로 멈출 수 있다 — 그 플레이의 상태가 사라지므로 꼭 필요할 때만 쓰고 보고에 적는다.

**프로젝트에서 할 일**
- 에디터를 한 번 열면 훅 한 줄 · 스크립트가 저절로 바뀐다. 확인: `.claude/settings.json`의 Stop 훅이 `sh "$CLAUDE_PROJECT_DIR/.claude/hooks/compile-check.sh"`이고 `.claude/hooks/`에 `.sh` · `.ps1`이 둘 다 있다.
- 프로젝트에 같은 일을 하는 도구(플레이 멈춤 요청 · 게임 뷰 해상도 요청 · 확인 창 버튼에 이름 붙이기)를 따로 두었으면 지운다(같은 요청 파일을 두 번 처리한다).
- `Packages/manifest.json`에 `com.unity.modules.screencapture`를 직접 더했으면 그대로 두어도 된다.
- `Docs/OpenQuestions.md`가 없고 '확인 기다리는 것'에 질문이 있으면 틀로 만들어 옮긴다.

## 0.8.0 — 2026-12-13

**바뀐 것**
- **다이얼로그 시스템을 통째로 바꾼다.** 옛 다이얼로그 모듈(`Dialogues.Play` · `DialogueData` · `DialoguePlayer` · `DialogueStage` · `DialogueUI` 템플릿 · 스탠딩 프로필 · 장소 · 결과 '다이얼로그 재생' · 이벤트 `DialoguePlayRequested`)을 지우고, 게임 프로젝트 아스트라에에서 만든 것을 같은 자리(`Optional/Dialogue`, 기능 ID `dialogue`, 네임스페이스 `GBible.Dialogue`)에 넣는다: 스토리 지도(장면 · 이벤트 · 전투 · 분기 · 엔딩) · 장면 그래프(대사 · 선택 · 값 바꾸기 + 연출 노드) · 시간표로 그리는 무대(깊이 · 카툰 컷 · 풀일러 · 바닥 자리) · 연출 프리셋(등장 · 퇴장 · 모션 · 모션 풀기) · 연출 묶음 · 씬 모니터(플로우 화면 · 연출 탭 · 모니터링 · AI 요청 파일 `Monitor.request`). 이유: 개발자 결정 — GBible을 쓰는 모든 프로젝트가 같은 사양의 다이얼로그를 쓴다.
- 이 모듈은 규칙(행동 · 이벤트 · 판 데이터)까지 한 어셈블리다 — 켜면 프로젝트 Rules · Client · Editor · Tests asmdef가 모두 `GBible.Dialogue`를 참조한다(Editor · Tests는 `GBible.Dialogue.Editor`도). 선택 기능 동기화가 저절로 맞춘다.
- 멀티: 이야기 진행 · 값은 플레이어마다(주인만 보는 칸). 클라이언트의 값 바꾸기 · 비용 · 확률 결과는 서버가 그 노드에서 다시 찾아 하고, 그 사람의 진행에서 닿는 노드인지 본다(어긋나면 `fail.story.outOfStep`). 이벤트 `StoryNodeEntered` · `StoryEnded`는 그 플레이어에게만 간다.
- 새 틀 `Documentation~/AI/Templates/Dialogue/`: 대화 화면(`DialogueScreen.cs.txt` · `Dialogue.uxml` · `DialogueLogLine.uxml` · `Dialogue.uss`)과 DB 종류 '캐릭터'(`CharacterData.cs.txt` — `IStoryCharacter`).
- 대사의 '목소리'가 목소리 채널로 나고 자동 진행이 목소리를 기다린다. 장면 그래프의 대사 · 고를 것이 텍스트 시트로 나간다(문맥 열 `dialogue`(장면) · `speaker` — `location` 열은 없어졌다).
- 선택지 버튼 클래스 `story-ch-*`, 화면 글 키 `momoi.dialogue.*`(자동 · 건너뛰기 · 메뉴 · 로그 · 잠김 · 비용 · 건너뛸 대사 없음), 에셋 만들기 메뉴 `Create › MomoiProject › 다이얼로그 시스템 › 스토리 지도 · 장면 그래프 · 연출 묶음`(가안).
- 버린 것: 스파인 스탠딩 · 결과 '다이얼로그 재생'과 끼어들기 대기열 · DB '스탠딩 프로필' · '장소'.

**알아 둘 것**
- `Modules/Dialogue.md`를 처음부터 다시 읽는다(전부 새로 썼다 — 켜기와 준비 2절, 노드 매뉴얼 4 · 5절). 새 노드 · 무대 층 · 선택지 방식 · 게임과 잇기는 새 문서 `Modules/Dialogue-Extend.md`.
- 다시 읽을 줄: `Modules/Core.md` 2절 지도(다이얼로그 줄 · Block 목록) · `Modules/Text.md` 시트 형식 · `Modules/Save-Settings.md` '파일 밖에서 판을 불러올 때' · `Modules/UI-Design.md` 3-10 · `Modules/Triggers-Outcomes.md` 이벤트 표.

**프로젝트에서 할 일**
- 다이얼로그를 켜지 않은 프로젝트: 없음.
- 옛 다이얼로그를 켠 프로젝트: 옛 그래프 에셋 · 템플릿 프리팹 · 스탠딩 프로필 · 장소 · `Dialogues.*` 호출 · 결과 '다이얼로그 재생'은 새 시스템으로 옮겨지지 않는다(컴파일 오류 · DB 검증 오류로 드러난다). 무엇을 다시 만들지 개발자에게 묻고, 답에 따라 `Modules/Dialogue.md` 2절의 준비(틀 · 캐릭터 종류 · 시작 코드 · Bootstrap 칸)를 한다. 확인: 테스트 씬에서 시험 장면이 처음부터 끝까지 흐른다.

## 0.7.0 — 2026-12-09

**바뀐 것**
- **한 일 · 고친 것은 적지 않는다.** 결정 기록에는 정한 것만 적는다 — 진행 메모 · 수정 내역 · 테스트 결과 · 잰 값은 어느 문서에도 쌓지 않는다(코드 · DB · 깃이 가진다). 요청 작업에서 받은 다듬기(모양 · 수치 · 연출 · 버그 고침)는 결정이 아니라서 표에 올리지 않는다. 이유: 쓰는 비용은 큰데 다시 읽히지 않았다(게임 프로젝트에서 결정 기록이 진행 메모로 260KB까지 불었다).
- **새 문서 `Docs/Troubles.md`(어렵게 푼 문제)** — 푸는 데 큰 비용이 든 문제만 적는다. 틀 `Templates/Troubles.md`.
- 결정 기록 틀에서 **'바뀐 것' 절을 없앴다.** 정한 것을 바꾸면 표의 그 줄을 고친다. GBible 버전을 올릴 때도 'GBible' 절의 적용한 버전만 고친다.

**알아 둘 것**
- `Start/Flow.md` 5절(결정 기록)을 다시 읽는다. `Index.md` 첫 문단에 한 줄이 늘었다.

**프로젝트에서 할 일**
- `Docs/Decisions.md`에서 '바뀐 것' 절과, '지금 단계'에 쌓인 진행 기록(단계 · 다음에 할 것 두 줄 말고 전부)을 지운다. 지우기 전에 그 안에 푸는 데 큰 비용이 든 문제가 있으면 `Docs/Troubles.md`(없으면 틀로 만든다)로 옮긴다. 양이 많아 지울지 보관할지 애매하면 개발자에게 묻는다.
- 결정 표의 지난 줄은 그대로 둔다(다듬기 줄을 골라내지 않는다).

## 0.6.0 — 2026-12-05

**바뀐 것**
- **AI 문서를 전부 다시 썼다**(문서 리뉴얼). 네 갈래로 나눴다 — 늘 읽는 목차 `AI/Index.md` 하나 · 첫 프로젝트 단계 `AI/Start/` · 그 뒤의 요청 · 변경 · 업데이트 `AI/Maintain/` · 기능별 `AI/Modules/`. 기술 규칙은 그대로 옮겼고 설명 · 예제 · 이력을 줄였다.
- CLAUDE.md 칸은 세 줄 + `@…/AI/Index.md` 하나만 불러온다(전에는 메뉴얼 지도 + 프로젝트 관례 전체). 코드 작업을 시작할 때 `Modules/Core.md`를 한 번 읽는다.
- 옛 문서를 지웠다: `Documentation~/Manual/` · `AI/BuildGuide/` · `AI/DryRuns/` · `AI/ProjectFlow.md` · `ProjectConventions.md` · `Reference.md` · `ManualMap.md` · `PlanningSpecGuide.md` · `NamingGuide.md` · `GimmickCatalog.md` · `Multiplayer.md` · `UiGuide.md` · `PlanningSpec-CardDungeon.md` · 패키지 `Documentation~/`의 `Architecture.md` · `Coding.md` · `CodingSyntax.md` · `Review.md` 등. 명세서 빈 양식은 `AI/Templates/PlanningSpec.md`로 옮겼다.
- **문서 전체를 가볍게 줄였다**(개발자 지시 — 당연한 것은 AI가 판단한다. 가볍되 핵심은 남긴다):
  - 뺀 것: 상식 수준의 규칙 · 세부 절차와 양식 강제(질문마다 여섯 칸 · 열린 결정 수 세기 등) · 여러 문서에 되풀이되던 규칙(집 한 곳에만 남김 — 공통 기술 규칙은 `Modules/Core.md` 1절, 질문 · 결정 기록은 `Start/Flow.md`, 박자는 `Core.md` 10절) · 본문을 되풀이하던 '주의할 점' 줄 · 긴 이유와 겹치는 예시.
  - 남긴 것: API 이름 · 서명 · 칸 표 · 동작 서술 · 어기면 깨지는 함정 · 역할과 결정 기록의 뼈대. API 이름은 문서에서 사라지지 않았다.
  - 모듈 문서의 1절은 이제 그 기능만의 규칙만 담는다(공통 규칙은 `Core.md` 1절). 모듈 문서는 그 기능을 처음 쓸 때 읽는다.
  - 바로잡은 사실: 조건 감시는 등록할 때 이미 참이어도 발동하지 않는다(값이 바뀌거나 `Watcher.EvaluateAll()` 때 — `Triggers-Outcomes.md` 4-1) · 열린 대사 중의 '다이얼로그 재생'은 다른 행동이 연 것이면 끼어든다(`Dialogue.md` 4-4 · 5-1) · 구조체 이벤트는 쏠 수 있지만 멀티에서 클라이언트에 보내지 않는다(`Core.md` 1절) · 장르 표의 자리는 `Actions-Time.md` 9절.
- **화면 규칙이 바뀌었다**(`Modules/UI-Design.md`):
  - 크기 · 위치 · 세부 모양(둥글림 여부와 크기 · 자름 · 색)은 더 이상 지침이 아니다. 크기 표 · 색과 면 표 · 패널 중첩 한계 · 화면 자리 표 · 선 포인트 수치 · 움직임 시간 같은 디자인 규칙을 모두 뺐다. UI 키트 · 견본 · 기본 화면에 든 값은 예시이고 프로젝트마다 바뀐다. 예외는 글이다 — 글 크기 단계와 글꼴 속성(굵기 · 자간)은 3-3의 표를 그대로 쓴다.
  - 디자인 전제 다섯 가지가 생겼다(지키면 좋은 것 — 필수가 아니다): 정보의 우선순위대로 강조 · 여백이 먼저 · 글과 목록이 많은 화면은 중요한 것만 보이고 나머지는 넘어가서 · 패널 계층은 얕게 · 인게임이나 일러스트 배경 위의 UI는 패널로 감싼다. 나머지는 AI가 판단한다.
  - 장식(`KitAccent` · `KitOutline` · `KitFx` 등)은 개발자가 지시하거나 참고 그림에 있을 때만 넣는다. 견본을 옮길 때도 견본에 든 장식은 뺀다.
  - 개발자는 화면마다 텍스트 설명이나 참고 그림을 선택으로 준다. 주면 그대로 만들고, 없으면 AI가 글로 쓴 배치 안을 한두 개 내고 고른 대로 만든다.
  - 기술 규칙(UXML · USS · 화면 코드의 문법과 함정)은 그대로다 — 3절.
  - DB › 화면 '뒷배경'의 선택지 이름과 설명에서 쓰임 제한을 뺐다(`일반 배경(뒤 장면이 그대로)` · `블러(뒤를 흐리게)` · `UI 배경(화면 전체를 덮음)`). 동작은 그대로다.
- 멀티: 친구 방도 '방이 끝나도 서버에 남김' 값이 남는다(그 방장 컴퓨터의 파일에) — 옛 문서의 "남길 방법이 없다"는 서술을 코드에 맞게 고쳤다(`Modules/Multiplayer.md` 1절 18 · 4절).
- 인계 문서 `HANDOVER.md`를 지금 상태만 남기고 다시 썼다(옛 내용은 git 이력).

**알아 둘 것**
- 이 항목보다 오래된 항목이 가리키는 옛 문서 이름은 아래로 읽는다.

  | 옛 문서 | 새 문서 |
  |---|---|
  | 진행 매뉴얼(`ProjectFlow.md`) 0~7 · 13절 | `Start/Flow.md` · `Start/Absorb.md` · `Start/Systems.md` · `Start/ScreensSamples.md` |
  | 진행 매뉴얼 8~12절 | `Maintain/Requests.md` · `Maintain/Changes.md` |
  | 진행 매뉴얼 14절 · 업데이트 절차 | `Maintain/GBibleUpdate.md` |
  | 프로젝트 관례 · 참조(`Reference.md`) · 메뉴얼 지도 | `Modules/Core.md`(지도는 2절) · `Index.md` |
  | 명세서 읽는 법 | `Start/SpecGuide.md` |
  | 명명 가이드라인 · 기믹 목록 · UI 가이드 · `Multiplayer.md` | `Modules/Naming.md` · `Gimmicks.md` · `UI-Design.md` · `Multiplayer.md` |
  | 매뉴얼 01 · 03 · 04 · 05장 / 02 · 07 · 33장 | `Modules/Data.md` / `Actions-Time.md` |
  | 매뉴얼 10~13장 / 14 · 15 · 30장 | `Modules/Triggers-Outcomes.md` / `Progress-Balance.md` |
  | 매뉴얼 16 · 28장 / 29장 / 17장 | `Modules/Stats-Abilities.md` / `Statuses-Choices.md` / `Custom-Features.md` |
  | 매뉴얼 06 · 31장 / 20장 / 21 · 22 · 27장 | `Modules/Save-Settings.md` / `Setup.md` / `DB-Editor.md` |
  | 매뉴얼 32장 / 35장 / 23장 / 24장 / 25장 / 26장 | `Modules/View-Scenes.md` / `UI-Screens.md` / `Text.md` / `Dialogue.md` / `Inventory.md` / `Audio.md` |
  | 매뉴얼 36 · 37장 / 38 · 39장 / 40장 / 34장 | `Modules/Grid-Placement.md` / `Testing-Assets.md` / `Multiplayer.md` / `Steam.md` |
  | `HANDOVER.md` 3.2 · `Architecture.md` · `Coding.md` | `Maintain/LibraryDev.md` |

- 질문 규칙이 가벼워졌다(`Start/Flow.md` 6절): 선택지와 추천(이유 한 줄)을 붙여 묻고, 뒤집기 비용이 큰 것부터 하나씩, 선택지는 게임 안에서 무엇이 달라지는지로 말한다. 질문마다 여섯 칸 · 열린 결정 수 세기는 없어졌다.
- 다시 읽을 문서: `Index.md` 전체 · 지금 단계의 `Start/` 또는 `Maintain/` 문서 · 코드 작업 전 `Modules/Core.md` · 화면 작업 전 `Modules/UI-Design.md`(1 · 2절이 새로 바뀐 곳).

**프로젝트에서 할 일**
- CLAUDE.md 칸과 `.claude/skills/think-momoi/SKILL.md`: 에디터를 열 때 저절로 맞춰진다(바로 맞추려면 메뉴 'MomoiProject › 개발 › Claude Code 파일 지금 맞추기'). 확인: CLAUDE.md 칸에 `Documentation~/AI/Index.md`를 불러오는 줄이 있다.
- `Docs/Decisions.md` · `Docs/PlanningSpec.md` · 프로젝트 코드 주석에 옛 문서 이름("진행 매뉴얼 5-3" · "관례 18절" · "매뉴얼 35장")이 적혀 있으면 그대로 둔다(위 표로 읽는다). 새로 적는 것부터 새 이름을 쓴다.
- 이미 만든 화면: 고치지 않는다. 옛 크기 · 모양 규칙에 맞춰 둔 값은 그대로 두어도 되고, 개발자가 바꾸라고 하면 바꾼다.

## 0.5.0 — 2026-10-26

**바뀐 것**
- 스킬 `/think-momoi`를 **개발자가 직접 입력하면 늘 새 프로젝트의 시작**이다(개발자 2026-10-26). 다른 세션 · 다른 프로젝트의 내용(대화 기억 · 메모리 · 다른 폴더의 결정)은 참조하지도 기억하지도 않고 새로 시작한다. 다른 프로젝트를 진행하던 세션에서 입력되면 시작하기 전에 한 번 확인 질문을 하고, 진행한다는 답을 받으면 그 뒤로는 그 세션의 구 프로젝트 기억을 완전히 배제한다. 폴더에 이전 진행(결정 기록 · 산출물)이 남아 있으면 무엇을 비울지 먼저 묻는다(지우는 것은 백업한 뒤). AI가 진행 매뉴얼에 따라 스스로 스킬을 부를 때(같은 프로젝트를 이어 하는 세션)는 지금처럼 결정 기록을 읽고 이어 간다.
- **GBible 업데이트를 대화로**(개발자 2026-10-26): 깃 관계자(이 저장소에 푸시할 수 있는 개발자)가 게임 프로젝트 세션에서 GBible 업데이트를 말하면, 그 세션의 AI가 서브모듈 `Packages/com.momoi.gbible`에서 이 파일의 '쓰는 법' 순서대로 고치고, 전부 마치면 커밋 · 푸시까지 한다. 커밋 작성자 = 업데이트를 하는 깃 사용자의 이름(그 PC의 git `user.name` — 예: hatobato). 진행 매뉴얼 14-3(새 절). 수정 요청 파일(`Docs/GBibleRequests.md`, 14-2)은 AI가 진행 중에 찾은 것을 개발자에게 알릴 때 쓴다.
- 세션 시작 확인(14-1): GBible이 서브모듈(내장 패키지)이 아니라 Package Manager git URL로 들어와 있으면(`Library/PackageCache/com.momoi.gbible@…`) 받기 · 고치기를 할 수 없다 — 서브모듈로 바꾸기를 권하고, 개발자의 승인을 받아 바꾼다.

**알아 둘 것**
- 진행 매뉴얼 0-1(새 절) · 14-1 · 14-2 · 14-3(새 절), 관례 0절 · 14절, 메뉴얼 지도 맨 위 '전제' · '메뉴얼을 고치라는 지시를 받으면', 스킬 틀 '시작할 때', CLAUDE 틀, HANDOVER 3.2, 이 파일 '쓰는 법'.

**프로젝트에서 할 일**
- CLAUDE.md 칸과 `.claude/skills/think-momoi/SKILL.md`: 에디터를 열 때 저절로 맞춰진다(바로 맞추려면 메뉴 'MomoiProject › 개발 › Claude Code 파일 지금 맞추기'). 확인: CLAUDE.md에 "`/think-momoi`를 개발자가 직접 입력하면 새 프로젝트" 줄이 있다.
- GBible을 Package Manager git URL로 들인 프로젝트: 서브모듈로 바꾼다(내려받기 · 게임 저장소 커밋이 들어가므로 개발자에게 묻는다). 게임 저장소 폴더에서 `git submodule add https://github.com/0444APD/MomoiProject.git Packages/com.momoi.gbible` → `Packages/manifest.json`의 `"com.momoi.gbible"` 줄을 지운다 → Unity가 새로 읽은 뒤 `Packages/packages-lock.json`의 그 항목이 `"source": "embedded"`인지, CLAUDE.md의 문서 경로가 `Packages/com.momoi.gbible/…`인지 확인한다.

## 0.4.0 — 2026-10-22

**바뀐 것**
- DB 반영 스크립트(AI)가 바꾼 것은 모두 Ctrl+S 없이 바로 적용한다(개발자 2026-10-22 — 2026-10-11 L7 '새 항목만 바로, 고치기 · 지우기는 Ctrl+S'를 넓힘): 새 항목 · 고치기(`Staging.Work`) · 지우기(`Remove`) · ID 바꾸기(`Rename`)와 반영 스크립트가 부른 도구(`ScreenSetup.Ensure` · `FontSetup.Replace` …)의 고치기까지. 단, 개발자가 DB 창에서 고치다 저장하지 않은 항목을 반영 스크립트도 고쳤으면(한 작업본에 섞여 AI 것만 떼어 적용할 수 없다) 이번 반영 스크립트의 고치기 · 지우기는 '적용 전'으로 남기고 그 항목을 알린다(새 항목은 적용). 메뉴 'DB 반영 스크립트 — 바로 적용'을 끄면 예전처럼 모두 '적용 전'. 실험실에서 새 항목 · 고치기 + ID 바꾸기 · 지우기 · 섞임(개발자 작업본)을 차례로 확인했다.

**알아 둘 것**
- 관례 15절 · CLAUDE.md 칸의 DB 반영 스크립트 줄 · 매뉴얼 21장 3-1: AI가 개발자에게 Ctrl+S를 부탁하는 것은 위 '섞인' 경우와 개발자 자신의 저장 안 한 변경뿐이다.

**프로젝트에서 할 일**
- 없음(CLAUDE.md 칸은 에디터를 열 때 저절로 맞춰진다). 이미 '적용 전'으로 남아 있는 예전 반영 스크립트의 고치기는 한 번 Ctrl+S로 적용한다.

## 0.3.0 — 2026-10-21

**바뀐 것**
- GitHub 저장소 이름: `UnitySystem` → `MomoiProject`(2026-10-21 개발자) — 새 주소 `https://github.com/0444APD/MomoiProject.git`. 옛 주소는 GitHub가 새 주소로 이어 준다(같은 계정에 `UnitySystem` 저장소를 새로 만들면 끊긴다).
- 0.2.0 항목 보충: 0.1.0 → 0.2.0 사이의 멀티 변경(통신 규격 3 · 직접 접속 계정 = 기기 + 이름 · 멀티 지침 · `Bootstrap.RegisterRules`)이 빠져 있어 0.2.0 항목의 '프로젝트에서 할 일'에 더했다.
- UI 가이드 1-7: 장면 위 화면(바탕 층 · '아래 입력 막기' 끔)의 버튼은 `focusable="false"` — UI Toolkit이 WASD · 방향키로 포커스를 옮기고 Enter · Space로 포커스된 버튼을 눌러, 채팅 Enter가 HUD의 '나가기'를 누르던 것(MultiTest 2026-10-21).

**알아 둘 것**
- README '설치'의 주소가 바뀌었다.
- UI 가이드 1-7의 새 줄(장면 위 버튼과 키보드 포커스).
- 0.2.0을 이미 적용한 멀티 프로젝트: 0.2.0 항목의 '멀티 프로젝트' 보충을 읽고, 아직 하지 않은 것을 한다(빌드를 모두 새로 · '같은 이름 · 다른 기기' 규칙 테스트 · `RegisterRules`).

**프로젝트에서 할 일**
- `Packages/com.momoi.gbible`에서 원격을 새 주소로: `git remote set-url origin https://github.com/0444APD/MomoiProject.git`(서브모듈이면 게임 저장소의 `.gitmodules` url도 고치고 `git submodule sync`).
- 바탕 층 화면과 '아래 입력 막기'를 끈 화면의 UXML에서 `ui:Button`(키트 버튼 포함)에 `focusable="false"`를 붙인다. 글 입력 칸은 그대로. 확인: 버튼을 마우스로 누른 뒤 WASD로 움직이고 Enter · Space를 눌러도 그 버튼이 다시 눌리지 않는다.

## 0.2.0 — 2026-10-21

이 기록의 첫 항목이다. 이전 배포(0.1.0)는 기록이 없다 — 결정 기록에 GBible 절이 없는 프로젝트는 0.1.0으로 보고 이 항목부터 적용한다.

**바뀐 것**
- 다이얼로그 기본 디자인 확정: 화면 아래 전체 폭 그라데이션 글 띠(Linear 색 공간 알파 보정 · 디더로 계단 없음) · 이름 오른쪽 금색 소속 · 대사 SemiBold · 옅은 글 그림자 · 오른쪽 위 로그 버튼만 · 장식(별) 없음. 건너뛰기 · 자동 진행 버튼과 클릭 대기 표시는 템플릿에서 뺐다(이름 규격은 그대로).
- 기본 글꼴 Pretendard(SIL OFL 1.1)를 GBible에 넣었다(`Fonts/Pretendard`). `FontSetup`이 프로젝트에 글꼴 에셋 세 벌을 만들어 화면 설정 · 다이얼로그에 넣고, 프로젝트가 바꾸면 기본을 `Fonts/Default`로 빼 둔다(`Replace` · `Restore`).
- 설치: 대상 프로젝트의 `Packages/com.momoi.gbible`로 GitHub에서 git clone(또는 submodule). 배포 브랜치 `master`.
- 업데이트 절차: 이 파일 · 진행 매뉴얼 14절(세션마다 버전 확인 · GBible 수정 요청) · 결정 기록 'GBible' 절.

**알아 둘 것**
- 진행 매뉴얼 14절 전체(세션 시작 확인 · 수정 요청 `Docs/GBibleRequests.md`).
- 관례 6절 '글꼴은 GBible 기본을 쓴다' — 글꼴을 따로 묻거나 받지 않는다.
- UI 가이드 1-10(다이얼로그 기본 디자인 · 반투명 보정 · 디더), 매뉴얼 24장 1절 '주의할 점', 매뉴얼 35장 2-7(글꼴).
- README '설치'.

**프로젝트에서 할 일**
- 결정 기록에 'GBible' 절이 없으면 더한다(`Documentation~/AI/Templates/Decisions.md`의 모양 — 적용한 버전 · 받기). 적용한 버전은 이 항목의 할 일을 마친 뒤 0.2.0으로 적는다.
- 화면을 쓰는 프로젝트: DB › 화면 설정의 글꼴 · 글꼴 에셋이 둘 다 비었으면, DB 반영 스크립트의 `ScreenSetup.Ensure()`를 한 번 더 돌린다(그 반영 스크립트 버전을 올림) — 기본 글꼴이 '적용 전'으로 들어간다. 개발자에게 Ctrl+S를 알린다. 프로젝트가 이미 넣은 글꼴은 그대로 둔다(그 프로젝트가 고른 글꼴이다).
- 멀티 프로젝트(0.1.0 → 0.2.0 사이 2026-10-16 멀티 변경 — 보충 2026-10-21, MultiTest를 올리며 빠진 것을 찾음):
  - 통신 규격 1 → 3(Hello에 기기 번호 · 매칭큐 계정 방): 옛 빌드와 새 빌드는 서로 접속하지 못한다 — 방장 · 참가자 빌드를 모두 새로 만든다.
  - 직접 접속 계정 = 기기 + 이름(`GameNet.DeviceId`): 옛 버전은 이름만 봐서 기본 이름이 같은 두 컴퓨터가 한 자리로 합쳐졌다. 접속 이름에 컴퓨터 사용자 이름을 미리 넣는 프로젝트는 규칙 테스트에 '같은 이름 · 다른 기기'(`new NetClient(…) { Device = "pcA" }`)를 하나 둔다.
  - 지침: `Multiplayer.md` 전체 · 매뉴얼 40장 · 관례 20절을 다시 읽는다 — 데이터 귀속(기기 = 설정만 · 나머지 서버) · 플레이어마다 칸 · 게임 규칙 등록은 `Bootstrap.RegisterRules`(`GBibleRuntime.SessionCreated`) 한 곳 · 시험은 플레이 요청 첫 단계 `net test 0.1`.
  - `Client/Bootstrap.cs`에 `RegisterRules`가 없으면(10-16 전 시작 설정) 시작 설정 틀대로 더한다.
- 다이얼로그를 쓰는 프로젝트: 이미 만든 템플릿 폴더(`Assets/MomoiProject/Data/DialogueUI/`)는 새 기본 디자인으로 저절로 바뀌지 않는다. 그 폴더의 USS · UXML을 프로젝트가 고치지 않았으면 개발자에게 알리고 새로 만든다(반영 스크립트 버전을 올려 폴더를 지우고 `DialogueTemplate.Create()` — 기본 프리팹으로 다시 등록되게 `DialogueSettings.playerPrefab`을 비운 뒤). 고쳤으면 다시 만들지 개발자에게 묻는다.
