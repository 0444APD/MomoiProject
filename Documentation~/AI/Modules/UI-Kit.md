# UI 키트 — 고르는 흐름 · 설치 · 색

키트를 들일 때 · 개발자와 요소를 고를 때 · 색을 정할 때 · 시각 효과를 요청받았을 때 읽는다. 요소마다의 속성표는 `Modules/UI-Design.md` 0절의 표에서 골라 읽는다.

키트는 완성품을 늘어놓은 것이 아니다. 개념(슬라이더 · 패널 · 선 · 그라데이션 · 블러 · 빛 번짐 · 글 · 버튼 · 메뉴 …)마다 속성이 있고, 생김새의 차이는 모두 속성의 차이다. 개념은 특정 요소에 매이지 않는다 — 그라데이션과 빛 번짐과 선은 어디에든 쓴다.

## 1. 고르는 흐름

개발자가 어떤 요소를 쓰겠다고 하면:

1. **선택지를 나열한다.** 그 개념의 속성표를 개발자 말로 옮겨 보인다 — 코드 이름은 빼고, 속성마다 선택지와 기본값, 추천 하나. 이미 말한 것은 채워 둔다. 잘 안 쓰는 속성은 이름만 한 줄로 덧붙인다.
2. **개발자가 고른다.** 말하지 않은 것은 기본값이다. 명칭으로 바로 요청하면("깎인 패널", "알약 메뉴") 묻지 않고 그 속성을 준다.
3. **바로 미리보기를 보낸다**(2절). 움직이는 것(슬라이더의 증감 · 숨 쉬는 빛 · 베기 · 누름)은 짧은 영상, 나머지는 스크린샷. 후보를 견줄 때는 셋까지.
4. **피드백을 받아 속성만 바꿔 다시 보낸다.** 정해질 때까지 3 · 4를 되풀이한다.
5. **정해지면** 프로젝트 USS의 클래스 하나로 이름을 붙이고, 고른 속성을 결정 기록에 한 줄로 적는다. 같은 쓰임의 요소는 다음부터 묻지 않고 그 클래스를 쓴다.

- 조합 견본을 모아 두지 않는다. 미리보기는 정하는 동안만 쓰고 비운다.
- 화면 전체를 맡기면(받은 설명도 참고 그림도 없으면) 요소마다 묻지 않는다. 기본값으로 짜서 화면으로 보이고, 고칠 요소만 위 흐름을 탄다.
- 속성으로 되지 않는 요청이면 비슷한 것으로 때우지 않는다. 무엇이 안 되는지 말하고, 키트에 속성을 더할지 프로젝트 요소로 만들지 묻는다.

## 2. 설치와 미리보기 판

설치(단계 2를 시작할 때 한 번) — GBible `Documentation~/AI/Templates/UI/`에서 프로젝트로 복사해 쓴다. 라이브러리 업데이트가 프로젝트 사본을 덮지 않는다.

1. `Kit.uss` → `Assets/MomoiProject/UI/Kit/Kit.uss`. 프로젝트 화면 USS 첫 줄: `@import url("../Kit/Kit.uss");`
2. `Code/*.cs.txt` 전부 → `Assets/MomoiProject/Code/Client/Kit/<이름>.cs`: `KitPanel` · `KitLine`(`KitRule` · `KitSpark`) · `KitFade` · `KitBlur` · `KitLight` · `KitGlow` · `KitHalo` · `KitGauge` · `KitSlash` · `KitIcon` · `KitMask` · `KitScroll` · `KitPicture` · `KitTip` · `KitRow` · `KitTabs` · `KitFrame` · `KitSlot` · `KitGraph` · `KitMap`. 서로 부르므로 일부만 들이지 않는다. 네임스페이스가 `MomoiProject`가 아니면 UXML의 `MomoiProject.Kit…`도 바꾼다.
3. `Resources/KitBrush.shader`(붓터치 블러) · `Resources/KitMask.shader`(가장자리 마스크) · `Resources/KitLight.shader` · `KitLightOver.shader`(빛) · `Resources/KitMap.shader`(타일 지도) → `Assets/MomoiProject/UI/Kit/Resources/`(`Resources` 폴더여야 코드가 이름으로 읽는다). `Rules/PicturePivotData.cs.txt` → `Assets/MomoiProject/Code/Rules/`의 원본 폴더(DB 종류 — `KitPicture`가 읽는다).
4. 글꼴은 화면 준비(`ScreenSetup.Ensure`)가 저절로 넣는다.
5. 미리보기 판: `Preview.uxml` → `Assets/MomoiProject/UI/Kit/`, 반영 스크립트로 DB › 화면 항목(ID `kitSheet` · 층 `ScreenLayer.Window` · 뒷배경 UI 배경 · 뒤로로 닫기 · 더할 USS = 프로젝트 화면 USS)을 만든다.

미리보기: 프로젝트의 `Preview.uxml`에 후보를 놓고 `Play.request`로 `open kitSheet` → `capture` 또는 `record`. 실제로 쓰일 바탕(흰 바탕 · 짙은 바탕 · 장면) 위에, 실제로 쓰일 크기와 글로 놓는다. 테마를 바꿀 때도 쓰는 요소를 여기에 놓고 찍어 대비 · 상태를 본다.

## 3. 색 — 역할 변수

모든 화면의 생김새는 키트 역할 변수가 정한다(프로젝트 사본 `UI/Kit/Kit.uss` 맨 위 — 프로젝트가 바꾼다).

- 면: `--kit-bg`(UI 배경) · `--kit-surface`(판) · `--kit-sunken`(움푹) · `--kit-inverse`(반전 판) · `--kit-scene`(장면 판)
- 목록 프레임: `--kit-frame` · `-hover` · `--kit-frame-ink`(위 글 · 아이콘) · 아이템 등급 띠 `--kit-grade-1`~`5`(고를 때만 — 쓰는 단계 수와 색은 프로젝트가 정한다). 늘 어두우므로 짙은 맥락 블록에서 다시 정하지 않는다
- 글 · 선: `--kit-ink` · `--kit-ink-dim` · `--kit-line`
- 누르는 것: `--kit-control` · `-hover`(보조) · `--kit-accent` · `-hover` · `--kit-accent-ink`(주 · 고른 것) · `--kit-off` · `--kit-off-ink`(끔)
- 상태(포인트 색 — 밝고 맑은 톤): 면 · 점 · 막대 `--kit-good` · `--kit-warn` · `--kit-bad` · `--kit-info` · 그 면 위의 글 `--kit-status-ink`(짙은 글) · 상태 색의 글 `--kit-good-text` · `--kit-bad-text`(밝은 판 위에서는 짙게, 짙은 맥락에서는 면 색과 같게)
- 장면 위: 글 `--kit-number` · 그 그림자 `--kit-halo` · 그라데이션 `--kit-shade` · 블러 위의 어둡기 `--kit-veil` · 빛 `--kit-light`
- 모서리: `--kit-radius`(버튼 · 칸 · 입력) · `--kit-radius-large`(판)

바꿀 때:

- 짙은 맥락 블록(`.kit-dark, .kit-surface--inverse, .kit-surface--scene`)은 같은 이름의 변수를 짙은 바탕에 맞는 값으로 다시 정한다. 밝은 쪽을 바꾸면 짙은 쪽도 함께 본다.
- 바꾼 뒤에는 쓰는 요소를 미리보기 판(2절)에 놓고 찍어 대비를 본다.
- 화면 시스템의 공통 바탕은 테마(`Assets/MomoiProject/UI/Theme.uss`)에서 바꾼다. 바꿀 것만 적는다(적어 두면 업데이트로 기본값이 바뀌어도 옛 값에 묶인다): `--momoi-ui-backdrop`(뒷배경 'UI 배경') · `--momoi-backdrop`(뒷배경 '블러'의 어둡게) · `--momoi-text` · `--momoi-font-size`(색 · 크기를 주지 않은 글).
- `--kit-bg`를 바꾸면 `--momoi-ui-backdrop`을, `--kit-veil`을 바꾸면 `--momoi-backdrop`을 같은 색으로 맞춘다.

## 4. 시각 효과(UI · 셰이더 · 입자 · 화면 연출)를 요청받으면

GBible 틀부터 본다.

1. 틀(`Templates/` — UI 키트 · 대화 화면 · 그 밖의 틀)에 쓸 도구가 있으면 그것으로 만든다. 무엇이 화면 UI · 2D · 3D에 닿는지는 `Modules/View-Scenes.md` 9절.
2. 특정 모양의 디자인(별 모양 · 무늬 · 정해진 다각형 · 궤도 같은 그림)은 들인 틀 사본을 고치지 않고, 틀의 기능 위에 프로젝트 요소(프로젝트 접두어의 파일 · 클래스)로 덧붙인다.
3. 만든 것 가운데 모양을 빼고 일반화할 만한 기법 · 로직 · 효과가 있으면 GBible 틀에 넣을지 추천을 붙여 개발자에게 묻는다. 넣기로 하면 수정 요청(`Maintain/GBibleUpdate.md` 3절).

## 5. 요소를 새로 만들 때 — 확장성이 먼저

- [필수] 성능에 문제가 되지 않으면 확장성이 좋은 쪽으로 만든다. 성능이 비슷하면 늘 확장성이다. 느릴 것 같다는 짐작으로 줄이지 않고, 재 보고 문제가 될 때만 줄인다.
- [필수] 되풀이해 쓸 것(모듈)이면 **모든 부분의 속성을 연다.** 지금 한 가지로만 쓰더라도 그렇다. 키트 요소의 양식을 따른다:
  - UXML 요소 하나(`[UxmlElement]`)로 만들고, 내용 · 켜고 끔 · 모양 · 방향 · 상태 · 시간은 `[UxmlAttribute]`, 색 · 크기 · 간격은 USS 클래스와 `--…` 변수로 연다. UXML · USS · 코드에서 모두 바꿀 수 있어야 한다.
  - 부분(그림 · 이름 · 값 · 꼬리표 …)마다 클래스를 붙이고, 코드에서 그 부분을 꺼낼 수 있게 한다.
  - 정해진 종류를 두지 않는다. 생김새의 차이는 속성의 차이이고 서로 섞인다. 아무것도 적지 않으면 가장 흔한 모습이 나온다.
  - 비운 부분은 자리도 차지하지 않는다. 안에 다른 요소를 넣을 자리를 하나 둔다.
- 있는 요소에 속성을 더하면 되는 것은 새로 만들지 않는다.
- 속성은 그 요소 문서의 표에 선택지와 기본값으로 적는다.
