# GBible 업데이트 기록

GBible을 쓰는 모든 프로젝트의 AI가 **세션을 시작할 때** 읽는 곳이다(`Documentation~/AI/Maintain/GBibleUpdate.md` 2절). 프로젝트의 결정 기록(`Docs/Decisions.md` 'GBible' 절)에 적힌 **적용한 버전**보다 새 항목을 오래된 것부터 본다. '알아 둘 것'을 읽고 '프로젝트에서 할 일'을 한 뒤 세션 일을 이어 간다. '바뀐 것'은 까닭이 필요할 때만 찾아본다.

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

## 0.14.0 — 2026-12-30

**바뀐 것** — 다른 게임의 화면을 메뉴얼만으로 다시 만들 수 있는지 견줘, 개발자가 승인한 공백을 메웠다.
- **조절 슬라이더 `kit-slider`**(`Modules/UI-Kit-Gauge.md` 4절). Unity의 `Slider`에 붙인다. `KitGauge`는 보이기만 하는 것이다.
- **툴팁 `KitTip`**(`Modules/UI-Kit-Basics.md` 6절). 하나를 돌려쓰고, 요소 곁에 뜨거나 마우스를 따라간다.
- **버튼의 면 · 내용 · 올렸을 때를 속성으로 나눴다**(`Modules/UI-Kit-Basics.md`의 버튼 표). 면 없음 · 줄 · 카드, 옆으로 · 위로 · 돌기 · 커지기 · 펼침을 섞어 쓴다. 아이콘 버튼 · 글 버튼 · 카드 버튼을 따로 만들지 않는다.
- **트리 그래프 `KitGraph`**(`Modules/UI-Kit-Board.md` 1절). 스킬트리 · 해금.
- **타일 지도의 미니맵 `KitMap`과 안개 덮개 `KitMapCover`**(`Modules/UI-Kit-Board.md` 2절). 맵이 타일맵일 때 칸의 종류로 그리고, 시야와 전장의 안개가 있으면 지나간 곳을 지워 나가는 덮개를 얹는다.
- **스프라이트 시트 캐릭터**(`Modules/View-Scenes.md` 7-7). 시트를 칸으로 나눠 행동마다 넘긴다.
- **인벤토리의 기본 조작**(`Modules/Inventory.md` 5절). 옮기는 법을 묻지 않고 이 절로 만든다. '주의할 점'은 6절로 옮겼다.
- **문서 · 틀을 실제 구현에 맞췄다**: 발광 속성의 이름은 `glow`다(`glow-strength`는 없다). 빠져 있던 게이지 · 그림자 · 사선 · 선의 속성을 적었다. `UI-Design.md` 0절에서 설정 · 선택지 · 인벤토리 화면으로 간다. 대화 화면 틀은 역할 변수와 글 · 간격 단계를 쓴다.
- **UI 점검이 UXML 맨 위 주석의 다섯 가지**(주제 · 주인공 · 흐름 · 툴팁 · 영역)를 모두 보고, 빠진 것의 이름을 알린다.
- **화면 전환의 기본을 층 쌓기 · 층 바꾸기로 정했다**([필수] — `Modules/UI-Design.md` 1-2 · `Modules/UI-Screens.md` 3-1절). 배경과 뒤 화면은 살아 있고 맨 위의 층만 바뀐다. 그동안 뒤 화면을 숨기고 되살리는 일을 프로젝트마다 화면 코드에 따로 짰고, 빠뜨리면 글이 겹쳤다. 이제 라이브러리가 한다.
  - `GameScreens.Swap(화면)`: 그 층의 맨 위만 닫고 바꿔 연다.
  - DB › 화면에 칸 셋: **아래 화면**(가려질 때 저절로 · 그대로 둠 · 창만 숨김 · 모두 숨김), **함께 깔 배경**(여러 화면이 한 배경 화면을 나눠 쓴다 — 바꿔 열어도 다시 만들지 않는다), **가려지면 치운다**(무거운 화면을 가려진 동안 없애고, 위가 닫히면 같은 값으로 다시 연다).
  - 뒷배경(블러 · 어둡게)은 겹쳐도 한 장만 그린다. 가려진 화면은 다시 그리지 않고, 드러날 때 밀린 것을 한 번 그린다. 고르던 요소도 돌아온다.
  - 화면 코드에서 `IsCovered` · `OnCover(bool)`. 플레이 요청의 `screens`는 가려진 화면에 "(가려짐)"을 붙이고, 가려진 화면은 `click`하지 않는다.
- **스크롤 막대는 옵션이다**(`Modules/UI-List.md` 5절). `KitScroll`은 끝이 사라지는 그라데이션만 보이고, `bar="true"`를 적은 스크롤에만 막대가 나온다.
- **키트 요소를 새로 만들 때의 원칙 — 확장성이 먼저**(`Modules/UI-Kit.md` 5절). 성능 문제가 없으면 부분마다 속성을 열어 둔다. 이 원칙으로 셋을 더했다: 줄 `KitRow`(`Modules/UI-Kit-Basics.md` 7절) · 하나 고르기 `KitTabs`(같은 문서 3절) · 아이템 칸 `KitFrame`(`Modules/UI-List.md` 1 · 2절).
- **스킬 칸의 쿨타임은 게이지로 보인다**(개발자 결정 — `Modules/UI-Kit-Basics.md` 8절). 자리 칸을 `KitSlot` 하나로 모았다: 단축키 · 수량 · 쿨타임(`Cool(남은 시간)`) · 끝났을 때 반짝임 · 자원 모자람 · 남은 양이 모두 속성이다. 덮개는 `KitGauge`이고, 게이지에 시계 반대 방향 채우기(`CounterClockwise`) · 끝 선(`edge`) · 덮개 클래스(`kit-gauge--cover`)를 더했다(`Modules/UI-Kit-Gauge.md` 1절).
- **조절 슬라이더의 빈 쪽 선이 또렷하다**(`--kit-slider-track`). 장면 위에 놓으면 빈 쪽이 보이지 않아 어디까지가 끝인지 알 수 없었다.
- **목록의 줄 · 칸은 코드로 조립하지 않고 UXML 항목으로 만든다**(`Modules/UI-Code.md` 4절). `GameScreen.List`가 화면의 `WaitForPresentation`을 따른다 — 꺼 둔 화면의 목록은 연출을 기다리지 않고 바로 바뀐다.
- **데이터가 아닌 값이 바뀌면 화면 코드가 `Draw()`를 부른다**고 적었다(`Modules/UI-Code.md` 4절).

**알아 둘 것**: 화면을 만들거나 전환을 짜기 전에 `Modules/UI-Screens.md` 3-1절을 읽는다. 키트 요소를 만들기 전에 `Modules/UI-Kit.md` 5절을 읽는다. 화면을 만들기 전에 `Modules/UI-Design.md` 0절의 표를 다시 본다. 툴팁이 없는 화면도 주석에 '툴팁: 없음'이라고 적는다. 아이템을 옮기는 화면이 있으면 `Modules/Inventory.md` 5절을 읽는다.

**프로젝트에서 할 일**(키트를 들인 프로젝트만)
1. `Templates/UI/Code/KitTip.cs.txt` · `KitGraph.cs.txt` · `KitMap.cs.txt`와 `Resources/KitMap.shader`를 프로젝트의 키트 폴더로 옮기고(`Modules/UI-Kit.md` 2절), `KitIcon`(글리프 `Lock`)을 갈고, `Kit.uss`에서 새로 생긴 클래스를 옮긴다. 프로젝트가 바꾼 색 변수는 그대로 둔다. 쓰지 않을 `KitGraph` · `KitMap`은 옮기지 않아도 된다.
2. 직접 칠한 슬라이더 · 직접 만든 툴팁이 있으면 `kit-slider` · `KitTip`으로 바꾼다.
3. 플레이로 화면을 찍어 'UI 점검'의 "맨 위 주석에 빠진 것"을 채운다.
4. 이미 만든 인벤토리의 조작이 `Modules/Inventory.md` 5절과 다르면 바꾸지 말고, 다른 점을 알려 개발자에게 묻는다.
5. `Templates/UI/Code/KitRow.cs.txt` · `KitTabs.cs.txt` · `KitFrame.cs.txt` · `KitSlot.cs.txt`를 키트 폴더로 옮기고 `KitScroll` · `KitGauge`를 갈고, `Kit.uss`에서 `kit-scroll` · `kit-row` · `kit-tab` · `kit-frame` · `kit-slot` · `kit-gauge` · `kit-slider` 줄과 새 색 변수 `--kit-cover` · `--kit-slider-track`을 옮긴다. 직접 만든 스킬 칸 · 쿨타임 덮개는 `KitSlot`으로 바꾼다. 막대가 보여야 하는 스크롤에만 `bar="true"`를 적는다.
6. 뒤 화면을 직접 숨기고 되살리는 코드(맨 위가 아닌 화면에 클래스를 붙이는 것 · 창을 열 때 아래를 끄는 것)를 지운다. 여러 화면이 같은 배경을 저마다 깔고 있으면 배경만 담은 화면 하나를 만들어 DB › 화면의 '함께 깔 배경'에 적는다.
7. 화면을 오가며 찍어, 배경이 그대로이고 닫으면 뒤 화면이 있던 그대로 돌아오는지 본다.

---

## 0.13.0 — 2026-12-28

**바뀐 것**
- **전용 편집 창의 지침을 두었다**(`Maintain/Requests.md` 2-1절). 개발자가 레벨 디자인의 핵심(퀘스트 그래프 · 웨이브 표 …)을 직접 만들고 이을 창을 요청하면, AI가 게임 프로젝트의 상단 메뉴 `레벨 디자인/…`에 만든다. '항목을 만들고 지우는 것은 AI가 한다' · '메뉴를 만들지 않는다'(`Modules/DB-Editor.md` 4 · 5-1절 · `Modules/Testing-Assets.md` 2-7)에는 이 창이 예외라고 적었다.
- **패널을 두지 않는 것이 기본임을 [필수]로 못 박았다**(`Modules/UI-Design.md` 1-5 · 4-1 · `Modules/UI-Check.md`). '최대한 피한다'로만 적혀 있어, 흐리게 · 어둡게 깐 창 위에 패널을 또 두는 일이 있었다. 패널은 인게임 · 일러 바로 앞에만 두고, 화면을 쓰기 전 패널마다 바로 뒤에 무엇이 있는지와 까닭을 적으며, 찍은 뒤 패널을 하나씩 짚는다.
- **스크롤에는 끝이 사라지는 그라데이션 마스크가 반드시 함께 온다**([필수] — `Modules/UI-Design.md` 1-9 · `Modules/UI-List.md` 5절). 키트에 `KitScroll`(스크롤) · `KitMask`(가장자리 마스크)와 셰이더 `KitMask.shader`를 더했다. `ui:ScrollView`를 바로 쓴 화면은 'UI 점검'이 "끝이 뚝 잘리는 스크롤"로 알린다(`Editor/Data/UiCheck.cs`). 대화 화면 틀의 지난 대화도 `KitScroll`로 바꿨다.
- **그림의 피벗으로 여러 프레임을 맞춘다**(`Modules/UI-List.md` 4절). 스탠딩 일러 하나에 피벗(얼굴의 자리와 크기)을 한 번 정하면 정사각형 · 가로 · 세로 칸과 큰 스탠딩이 모두 그 피벗으로 맞는다. 프레임마다 다른 피벗은 개발자가 먼저 말할 때만 둔다. 키트에 `KitPicture`, DB 종류 틀에 `Rules/PicturePivotData.cs.txt`를 더했다. 스프라이트 틀(`Modules/DB-Editor.md` 12절)은 그림을 구워 가볍게 해야 할 때만 쓴다.
- **채팅의 질문마다 그 질문으로 가는 링크를 붙인다**([필수] — `Start/Common.md` 5절).
- **상단바 · 하단바와 가운데 내용의 좌우 여백을 맞춘다**([필수] — `Modules/UI-Design.md` 1-5).
- **UI의 빛을 HDR 발광과 블룸 셰이더로 바꿨다**(`Modules/UI-Kit-Shape.md` 4절). 0.12까지의 빛은 둘레에 그림자를 두르거나 흐린 겹을 여러 번 포갠 것이라 층이 보이고 뿌옇게 번졌다(개발자 지적). 이제 빛나는 모양만 HDR 버퍼에 '색 × 세기'로 그리고(1보다 밝다) 블룸을 거쳐 화면에 더한다. 새 `KitLight`(버퍼 · 펜)와 셰이더 `KitLight.shader` · `KitLightOver.shader`를 더했고 `KitGlow` · `KitGauge` · `KitPanel` · `KitLine` · `KitSlash` · `KitMask`가 이것을 쓴다. 값의 뜻이 바뀌었다: `--glow-strength`는 HDR 세기(기본 2)이고, 빛 면적(`--glow-size` · `KitGauge`의 `glow-size`)은 없다 — 세게 켤수록 멀리 번진다. 베기는 `filter: drop-shadow` 대신 `--slash-glow`. 빛나는 꼬리표는 `KitGlow`(`kit-glow kit-glow--own`)로 감싼다. 빛은 옅고 넓게 번진다 — 블룸의 층마다 몫(`KitLight`의 `Layers`)을 넓은 층 쪽으로 옮기고 전체를 은은하게 낮췄다(선에 붙어 진하고 좁다 · 너무 세다는 개발자 지적).
- **지바이블 내 기울기는 모양과 상관없이 항상 동일한 경사로 잘린다**([필수] — `Modules/UI-Kit-Shape.md` 1절 · `Modules/UI-Kit-Gauge.md` 1절). 밀린 px로 적었기 때문에 높이가 다른 평행사변형끼리 기울기가 달라 보였다. 경사는 `KitGeometry.Slope` 하나(가로 0.5 : 세로 1)이고, `KitGauge`의 `slant`는 없어졌다. `--panel-skew`는 어느 쪽으로 기우는지만 정한다(1 · −1).
- **빛이 번지는 크기와 밝기가 색에 상관없이 같다**(`KitLight` · `Modules/UI-Kit-Shape.md` 4절). 같은 세기라도 흰색처럼 밝은 색이 더 넓고 밝게 번지던 것을, 색의 밝기로 나눠 맞춘다. 색은 그대로다.

**알아 둘 것**: 레벨 디자인을 요청받으면 `Maintain/Requests.md` 2-1절도 본다. 화면을 만들거나 고치기 전에 `Modules/UI-Design.md` 1-5 · 1-9 · 4-1과 `Modules/UI-List.md` 4 · 5절을 다시 읽는다. 빛 · 평행사변형을 쓰기 전에 `Modules/UI-Kit-Shape.md` 1 · 4절과 `Modules/UI-Kit-Gauge.md` 1절을 다시 읽는다. 질문을 적기 전에 `Start/Common.md` 5절을 본다.

**프로젝트에서 할 일**(키트를 들인 프로젝트만)
1. 키트에 `Code/KitMask.cs.txt` · `KitScroll.cs.txt` · `KitPicture.cs.txt`, `Resources/KitMask.shader`, `Rules/PicturePivotData.cs.txt`를 들이고(`Modules/UI-Kit.md` 2절), 프로젝트의 `Kit.uss`에 `.kit-scroll` 줄을 옮긴다.
2. 화면 UXML의 `ui:ScrollView`를 `MomoiProject.KitScroll`로, 코드의 `new ScrollView(…)`를 `new KitScroll(…)`로 바꾼다. 플레이로 화면을 찍어 'UI 점검'에 "끝이 뚝 잘리는 스크롤"이 없는지 본다.
3. 캐릭터 그림을 쓰는 화면은 DB › 그림 피벗을 만들고 그 그림 칸을 `KitPicture`로 바꾼다. 따로 잘라 둔 얼굴 그림을 계속 쓸지는 개발자에게 묻는다.
4. 빛: `Code/KitLight.cs.txt`(새 파일) · `KitGlow` · `KitGauge` · `KitPanel` · `KitLine` · `KitSlash` · `KitMask`와 `Resources/KitLight.shader` · `KitLightOver.shader`를 프로젝트 사본에 옮기고, `Kit.uss`의 `.kit-glow` · `.kit-glow--own` · `.kit-slash` 줄을 바꾼다. 화면에서 빛을 내려고 쓴 `box-shadow` · `filter: drop-shadow` · `--glow-size` · `glow-size`를 찾아 `KitGlow` · `glow-strength`로 바꾸고, 밝기를 화면으로 다시 맞춘다(예전 0.6 ≒ 이제 2).
5. 평행사변형: UXML의 `slant="…"` 속성을 지우고, `--panel-skew`의 px 값을 `1`(위 변이 오른쪽) 또는 `-1`로 바꾼다. 자리를 밀린 px에 맞춰 둔 요소가 있으면 `KitGeometry.Slope × 높이`로 다시 맞춘다.

## 0.12.0 — 2026-12-27

**바뀐 것**
- **스킬 `/think-momoi`와 개발자용 안내서(`Documentation~/Guide/`), README를 없앴다.** 설치하는 법은 `Modules/Setup.md` 2절. 스킬이 하던 일은 늘 읽는 목차 `Index.md`와 `Start/Common.md`가 한다. 새 프로젝트는 개발자가 말로 시작한다. 쓰는 법은 AI가 `Work/Explain.md`를 보고 직접 설명한다.
- **AI의 추론과 확정을 갈랐다.** 정해지지 않은 것은 AI가 추론해도 되지만 `(추론 — 확인 전)`으로 드러내고 '확인 기다리는 것'에 적는다. 뼈대에 닿거나 되돌리기 어려운 것은 만들기 전에 멈추고 개발자와 상의해 확정받는다. 비워 둔 칸 · 대답이 없는 것 · 문서에 적힌 기본값과 추천도 확정이 아니다. 개발자에게 보이지 않는 구현(고정 틱 수 · 저장 간격 …)은 묻지 않고 AI가 정한다(`Start/Common.md` 2절).
- **문서를 그때 읽을 만큼으로 나눴다.** 세션마다 읽는 것은 `Index.md`와 새 문서 `Start/Common.md`(세션을 시작할 때 · 추론과 확정 · 결정 기록 · 질문 · 답 · 커밋과 빌드) 둘이다. `Modules/Core.md`는 늘 필요한 것만 남기고 `Core-Rules`(규칙 코드) · `Core-View`(화면 · 씬 코드) · `Core-Map`(하고 싶은 일 → 쓸 것)으로, `Modules/Gimmicks.md`는 메인 룰만 남기고 `Gimmicks-List`(효과 → 부품)로 나눴다. 단계 문서의 앞에는 차례마다 무엇을 읽는지가 있다.
- **진행 규칙을 채웠다.** 단계 2에 재미를 보는 샘플(대표 기믹 두세 개를 연출 · 효과 · 소리까지)을 더하고, 단계 2 뒤에는 시스템 목록에 됨 · 임시 · 아직을 표시한다. 요청 하나를 끝내면 게임 프로젝트를 커밋하고, 빌드는 새 패키지 · 플러그인을 들였을 때와 최종 빌드 전에만 한다.
- **개발자가 말로 시키는 일의 지침을 두었다**(`Documentation~/AI/Work/`): 파일 · 객체 · 리소스 · 에러 · 테스트 환경 · 임시 더미는 `Work/Guideline.md` 한 장, 숫자는 `Work/Balance.md`. 꼭 지킬 것만 짧게 적었고, 도구의 쓰는 법은 `Modules/Testing-Assets.md` 7절에 있다.
  - 그대로 할 수 있게 더한 것: 통합 모니터의 명령을 이름과 값으로 부르기(`Editor.request`의 `명령` · `명령 찾기`, `Play.request`의 `command 이름 | 값`) · 상태를 한 줄로 보는 `지금 상태` · 밸런싱 기준을 벗어난 항목을 경고로 알리는 `[BalanceCheck("기준 이름")]`(`Modules/Testing-Assets.md` 2-7 · `Work/Balance.md` 3절).
  - **게임이 켜진 동안에는 Unity가 바뀐 코드 · 리소스를 저절로 읽지 않는다.** AI가 코드를 써도 하던 판이 깨지지 않고, 게임을 끄면 그동안 바뀐 것을 읽는다(`Editor/Data/PlayGuard.cs`. 손으로 새로 읽기는 그대로 된다).
  - **AI가 게임을 직접 조작한다.** 플레이 요청에 키보드 · 마우스 · 패드로 누르고 끄는 단계, 판의 값과 화면을 글로 읽는 `see`, 될 때까지 기다리는 `until`, 게임을 얼린 채 결과를 보고 이어 가는 `stay`, 조작 함수 `[PlayPilot]`을 더했다(`Modules/Testing-Assets.md` 2-8 — 다시 읽는다). Input System을 쓰는 프로젝트에서만 된다.
  - 플레이 요청에 `measure [초]`를 더했다 — 화면 한 장마다 걸린 시간을 재서 느려지는 때를 견준다.
  - **쓰는 곳이 남은 DB 항목은 지워지지 않는다.** 반영 스크립트의 `Remove`가 '적용 전'으로 남고, 어느 항목의 어느 칸인지 까닭에 나온다(`Modules/DB-Editor.md` 6절).
  - AI는 스스로 씬에 배치하지 않지만, 짚어서 시킨 물체는 놓고 옮긴다(`Modules/Testing-Assets.md` 7-4).
- **통합 모니터**를 더했다(상단 도구 줄의 MomoiProject 버튼, `Editor/Hub/`, 문서 `Modules/Hub.md`). 창 한 장에 여섯 칸:
  - 대화: Claude 앱(이나 터미널)에서 하는 대화를 Unity 안에서 이어 보고(지난 대화 · 한 일 · 고친 파일 · 지금 하는 일) 말 · 질문의 답 · 오류 · 화면 · 파일을 그 대화에 넣는다. Unity는 Claude를 돌리지 않는다 — 앱 · 브라우저 · 휴대폰과 같은 대화 하나를 쓴다. 말은 모드 `hub-link`가 앱에서 친 말처럼 넣어 앱에도 보이고, 모드가 받지 못하면 훅 `.claude/hooks/hub-say.sh`가 넣는다(`Modules/Hub.md` · `Setup.md` 12절).
  - 대화에서 앱으로 넘어가지 않고 하는 것: 허락 · AI가 띄운 선택지에 답하기 · 멈추기 · 모델과 노력 바꾸기 · 사용량 보기 · 새 대화 시작. 앱과 창에 함께 뜨고 먼저 답한 쪽이 쓰인다(훅 `hub-ask.sh` · 모드 `hub-link`).
  - 질문: `Docs/OpenQuestions.md`를 블럭으로 보이고, 고르거나 쓴 답을 같은 파일에 적는다.
  - 지금: 판의 흐름과 나와 있는 객체를 갈래마다 한 줄씩 늘어놓는다. 객체를 고르면(창 · Scene · Game 어디서든) 상세 창이 따로 떠서 맨 왼쪽에 먼저 볼 속성과 그 객체에게 할 수 있는 일을 늘 보이고, 그 옆에 접어 둔 묶음 · 걸린 상태 효과를 좌우 두 줄로 보인다. 이어진 것(↗)을 누르면 그것의 창이 또 뜨고, 원래 DB 항목 · 프리팹 · 씬의 물체로도 간다. 보이는 수는 그 자리에서 고치고 되돌릴 수 있다. 모든 값 · 값 찾기 · 멀티 · 로그 · 도전과제 · 대화 수치는 공통이다.
  - DB: 만들어져 값이 채워진 DB 항목과 프로젝트의 프리팹을 갈래마다 늘어놓고, 같은 상세 창에서 값을 고친다(고치면 바로 저장, 게임을 켜지 않아도 된다). 만들고 지우는 것은 없다. 적지 않은 종류도 저절로 나오고, 프로젝트는 `HubProject.Entries`에 갈래와 먼저 보일 값을 적는다(`Modules/Hub-Board.md` 6절).
  - 명령: 게임 행동 · 이벤트 · 개발 명령 · 저장 · 시간 · 멀티 · 리플레이가 저절로 모이고, 분류 단추 · 찾기 · '자주'로 고른다. 프로젝트는 `HubProject`를 이어받아 구역 · 분류 · 말만 정한다.
  - 기록: 되풀이되는 일을 접은 행동 · 이벤트의 차례와 결과, 그때로 되감기.
  - 소리(지금 안의 구역): 채널마다 어떤 소리가 들어오고 빠지는지 막대로 흐른다. 채널 음량 · 음소거 · 모두 멈추기도 있다. 새 코드 `GameAudio.Sounding(목록)` · `AudioNow`.
  - 대화의 글을 끌어서 골라 복사하거나 인용한다. 인용은 고른 글과 그 말의 때 · 기록 번호 · 기록 파일을 함께 보낸다(`Modules/Hub.md`).
  - 화면 배치: 왼쪽 Scene · Game, 오른쪽 통합 모니터만 남기고 나머지 창을 숨긴다(윗줄의 작은 단추로 쓰던 배치와 오간다).
- **상단 메뉴 `MomoiProject › …`를 모두 없앴다.** 개발자의 입구는 도구 줄의 MomoiProject 버튼 하나(통합 모니터)다. 드물게 쓰는 창과 기능(시작 설정 · 그림 맞추기 · 번역 시트 · 출시됨 · 처음 상태로 되돌리기 …)은 개발자가 말하면 AI가 `Logs/MomoiProject/Editor.request`로 부른다(`Modules/Testing-Assets.md` 2-7, 코드 `[EditorTask]`). 테스트 씬과 씬 모니터는 통합 모니터의 명령에도 있다.
  - 함께 없어진 것: 창 탭 막대 숨기기 · Claude Code 파일 지금 맞추기(저절로 맞춘다) · 바로 적용 단추(설정 파일로).
- **에셋 관리 창과 오디오 창을 없앴다.** 밖에서 온 그림 · 소리 · 모델은 개발자가 대화에 붙이거나 프로젝트 폴더의 `Inbox/`에 담고 어디에 쓸지 말하면, AI가 이름 · 폴더 · 가져오기 설정 · DB 연결까지 한다(`Modules/Testing-Assets.md` 7절). `Inbox/`는 에디터를 열 때 저절로 생기고, 든 것은 저장소에 올라가지 않는다.
  - 없어진 코드: `AssetTools` · `AssetRequests`(임시 에셋과 넣을 것 목록) · 클립 우클릭의 `오디오 재생`. 리소스가 없는 칸은 비워 두고, 비면 볼 수 없는 것만 임시로 만든다(`Modules/Testing-Assets.md` 7-3).
- **DB 창을 없앴다.** DB를 다루는 창은 이제 통합 모니터의 'DB' 칸뿐이다.
  - 검증 오류는 통합 모니터로 옮겼다: 윗줄의 `DB 오류 n`(Unity 오류를 세는 `오류 n`의 옆)과 'DB' 칸 이름 옆의 수. 누르면 항목마다 묶인 창이 뜨고, 항목마다 또는 한꺼번에 대화에 붙인다. 항목의 상세 창 맨 위에도 그 항목의 문제가 보인다(`Editor/Hub/HubChecks.cs`).
  - 말로 시키는 것: 표 파일 내보내기 · 가져오기, 선택 기능 켜기 · 끄기, 그림 맞추기, 'DB 변경 저장' · 'DB 변경 되돌리기'(`Modules/Testing-Assets.md` 2-7의 작업). 키워드 · 클래스 · Bootstrap 칸은 AI가 읽어 답하고 고친다.
  - 개발자가 통합 모니터에서 고친 값은 고치는 순간 저장된다. `Ctrl+S`와 구조 편집(잠금)이 없어졌다. 씬 모니터의 'DB' 단추는 통합 모니터의 'DB' 칸을 연다.
  - 이벤트 · 행동을 고르는 칸(`[EventTypeRef]` · `[IntentTypeRef]`)은 통합 모니터에서 목록으로 고른다.
  - 함께 없어진 코드: 목록과 상세 화면(`CodexTree` · `CodexPage` · `GsDetailPanel` …) · 조건식과 문장 편집기(`GsExpressionEditor`) · 배치 편집(`GsLayoutBlock` · `[LayoutBlock]`) · `EditorPolicy` · `IInlineChoiceProvider` · `GsDropdown` · `GsField` · `DataCsv.ExportToFile` · `ImportFromFile`, 그리고 어디에서도 읽지 않게 된 것: 어트리뷰트 `[FieldPathScope]` · `[FieldOpRef]` · `[FieldValueRef]` · `[EventFieldRef]` · `[ClassTypeRef]` · `[GameDataTypeRef]` · `[MemberRef]` · `[DataTypeRef]` · `[FieldPath]` · `[FieldPathRoot]` · `[DataRow]`, `[Database]`의 `Page` · `HideWhenEmpty`, `[BlockInfo]`의 `Sentence` · `Keyword`, `[OutcomeSlot]`의 `BindTo`, 인터페이스 `IOrderedData` · `IGroupedData` · `INestedData`.
  - 읽지 않는 파일: `ProjectSettings/MomoiProject/`의 `DatabaseViews.json` · `CodexFolders.json` · `Layouts.json`.
- **DB 항목은 종류를 가리지 않고 AI만 만들고 지우고 ID를 바꾼다.** 스테이지 같은 레벨도 요청을 받아 AI가 만들어 채우고, 개발자는 값을 고친다. 종류마다 만들기를 열던 `[Database(DeveloperAuthored = true)]`와 `EditorPolicy.CanAddRemove` · `CanEditStructureOf`, Project 창의 `Create › MomoiProject` 아래 DB 종류를 없앴다(스토리 지도 · 장면 그래프 · 텍스트 표는 DB 항목이 아니므로 그대로).
- **질문은 질문 블럭과 채팅에 함께 낸다**(`Start/Common.md` 4 · 5절): 단계 0 · 추천 승인 · 기능을 넣을지 · 확인 · 인터뷰 모두. 답은 어느 쪽으로 와도 같다.
- 규칙 테스트를 돌린 뒤 Unity가 가만히 있어도 CPU를 계속 쓰던 것(코어 하나의 44%)을 고쳤다. Test Framework가 '쉴 때 천천히 돌기' 설정을 0으로 남기는 것을 `TestRequests`가 기본으로 되돌린다.
- 이벤트 목록(`ProjectCode.Events`)을 부를 때마다 형식을 모두 훑던 것을 코드나 설정이 바뀔 때만 훑는다.
- 통합 모니터에는 웬만한 것이 모두 들어간다. 무엇을 뺄지가 아니라 어떻게 나누고 먼저 보일지를 정하는 규칙이다: 게임의 축 다섯(나아감 · 끝 · 고르기 · 걸린 값 · 숨긴 것)을 적고, 속성마다 물음 다섯을 위에서부터 대 본다(`Modules/Hub-Board.md`). 적지 않은 속성은 저절로 접혀 나온다.
- **옛 모니터 창(MomoiProject › 모니터)과 게임 안 테스트 패널(F1)을 없앴다.** 하던 일은 모두 통합 모니터에 있다(`Modules/DB-Editor.md` 10절). `TestScene`은 시작 상황 · 시드 · 슬롯 · 속도 · 멀티 시험만 맡는다. 플레이 요청의 `testpanel` 단계도 없앴다.
  - 함께 없어진 코드: `IInspectable` · `InspectNode` · `GameSession.Inspectables` · 시스템마다 있던 `Inspect()` · `InspectName`. 새 시스템이 관찰 계약을 지킬 필요가 없다 — 플레이어 데이터에 두면 저절로 보인다.
- **UI 키트를 개념 + 속성표로 바꿨다.** 완성품과 견본을 늘어놓지 않는다. 개념(슬라이더 · 패널 · 선 · 별 · 그라데이션 · 블러 · 빛 번짐 · 글 · 버튼 · 메뉴 · 목록 요소 · 테마 · 배경 앞에 놓는 것)마다 속성표가 있고, 사용자가 고르면 바로 미리보기를 보내고 피드백으로 정한다(`UI-Kit.md` 1절 · 속성표는 `UI-Kit-*.md` · `UI-List.md`).
- 견본(`Templates/UI/Samples/`)을 모두 없앴다. 견본 화면이 있으면 AI가 그것을 그대로 옮겨 짰다. 대신 후보를 놓고 찍는 미리보기 판 `Preview.uxml`을 둔다(`UI-Kit.md` 2절).
- `Kit.uss`를 최소 요소와 역할 변수로 다시 썼다.
  - 역할 변수: UI 배경 · 판 · 들어간 판 · 반전 판 · 장면 판 · 글 · 흐린 글 · 선 · 조작 · 강조 · 꺼짐 · 상태 넷(좋음 · 주의 · 위험 · 알림) · 모서리 둘 · 게이지.
  - 짙은 문맥: `kit-dark` · `kit-surface--inverse` · `kit-surface--scene` 안에서는 같은 변수가 짙은 값이 된다(요소 클래스는 그대로).
  - 요소: 글 크기 단계(그대로) · 판 · 버튼(역할 넷 · 크기 셋 · 아이콘) · 메뉴 · 줄 · 칸 · 꼬리표 · 입력 칸 · 나눔선 · 그림 자리 · 게이지 · 배치 도우미(`kit-fill` · `kit-center` · `kit-h` · `kit-grow` · `kit-wrap`).
- 메뉴(`kit-tabs` · `kit-tab`)를 판 없는 글 메뉴로 바꿨다. 고른 표시는 속성이다: 아래 줄(기본) · `--line-top` · `--dot` · `--dot-top` · `--plain` · `--pill`. 칸을 넓히고(좌우 16px · 높이 40px), 영역 안의 메뉴는 `--fill`로 아래 요소 묶음과 너비를 맞춘다.
- `KitPanel`을 모양만 남겼다: 사각 · 라운딩 · 깎음 · 알약 · 평행사변형(`--panel-skew`)과 조각 무늬의 명도 차이(`--panel-shard`). 겹 선 · 좌우 두 색 · 그림자 · 빛 · 원 모양은 뺐다. 면 색은 판 클래스(`kit-surface` …)를 그대로 붙인다.
- 선을 `KitLine` 하나로 합쳤다: 공백 · 종류 · 두께 · 그릴 변 · 끊기 · 치우치기 · 심볼이 속성이고, 여러 줄이면 여러 개를 넣는다. `KitOutline` · `KitAccent`는 없앴다. 별(`KitSpark`)은 파인 정도(`--spark-pinch`)를 바꾼다.
- `KitFade`(그라데이션)를 다시 짰다: 요소의 상자 = 컨텐츠 면적(100), 옅어지는 부분은 그 바깥에 저절로 덧붙는다. 속성은 옅어지는 쪽 `fade` · 폭 `--fade-width` · 색과 불투명도 `--fade-color`.
- `KitBlur`(블러)를 더했다: 요소의 상자 뒤에 보이는 것을 흐린다. 고르게 흐림(확인 창의 뒷배경에 쓰던 것)과 붓터치(짧고 얇은 붓자국) 두 가지이고, 흐린 정도 · 어둡기 · 붓의 폭 · 길이 · 기울기 · 종이 결이 속성이다. 붓터치는 셰이더 `Resources/KitBrush.shader`를 함께 쓴다.
- `KitGlow`(빛 번짐)를 감싸는 요소로 바꿨다: 스프라이트 · 패널 · 글 · 선 무엇이든 안에 넣는다. 속성은 색 · 밝기 · 면적 · 숨 쉬기.
- `KitGauge`(슬라이더)의 종류를 없애고 속성으로 바꿨다: 모양(사각 · 평행사변형 · 원형 · 스프라이트) · 채우는 방향(시계 방향 포함) · 칸 · 색(단색 · 그라데이션) · 발광 · 테두리 · 눈금(모양 · 두께) · 가운데 글(`KitHalo`). 움직임은 그대로다.
- 연출은 베기만 남겼다(`KitSlash`). `KitFx`(불티 · 고리 · 빛살 · 획득 · 공개 · 강화 · 숫자 펑 · 누른 자리) · `KitSheen` · `KitTween` · `KitColor`는 없앴다.
- 글 단계(`kit-t-*`)가 Unity 기본 Label 여백(위아래 · 좌우 약 3px)을 지운다. 높이가 정해진 줄(메뉴 줄 등)에서 큰 제목이 이 숨은 여백 때문에 눌려, 위 정렬된 글이 아래로 밀렸다(뒤로 가기 · 제목 · 메뉴가 한 줄에서 위아래로 어긋남).
- UI 배경 `--kit-bg`를 흰색(252, 252, 251)으로 바꾸고, 조각 무늬 세기 `--kit-bg-shard`를 더했다. 무늬는 `KitPanel`에 `kit-bg`를 붙여 그린다.
- 장면 위 글의 옛 방식 `kit-t-number`(외곽선 · 그림자)를 없앴다. 외곽선이 글자를 깎아 얇아 보였다. 판 없이 놓인 글은 모두 `KitHalo`다 — 텍스트 키(`binding-path`)를 받고, 메뉴 탭(`kit-tab`) 안에도 넣는다. 게이지의 글도 `KitHalo`로 바꿨다.
- 목록 프레임 `kit-frame`을 더했다: 약간 세로로 긴 틀(기본 112 × 132 · `--small` 69 × 80), 위 정사각형 = 그림 자리, 아래 = 글 영역 또는 그라데이션 영역(고를 때만). 바탕은 테마와 상관없이 어둡고(`--kit-frame`), 아이템의 등급을 나눌 때만 붙이는 아래 띠(`kit-grade-1`~`5` · `--kit-grade-1`~`5`), 고름 = 바깥 고리(`kit-frame-ring`). 
- 포인트 색을 밝고 맑은 톤으로 바꿨다: 상태 넷(`--kit-good` 민트 · `-warn` 노랑 · `-bad` 코랄 · `-info` 하늘), 등급 띠, 게이지 기본 색(`--kit-gauge-fill`). 상태 면이 밝아져 그 위의 글은 짙은 `--kit-status-ink` 하나를 쓰고, 상태 색의 글은 `--kit-good-text` · `--kit-bad-text`로 따로 둔다(밝은 판에서 대비를 지키려고).
- `KitHalo`의 그림자가 속성이 됐다: `shadow="Thin"`(기본 — 얇고 부드럽게 옅어진다) · `Thick`(전에 하나뿐이던 두꺼운 것) · `None`.
- **UI 디자인 문서를 나눴다.** 늘 읽는 `UI-Design.md`(대전제 · 흐름 · 어기면 깨지는 것 · 점검)와, 화면에 쓸 것만 골라 읽는 문서 여덟(`UI-Code` 문법과 움직임 · `UI-Kit` 고르는 흐름과 설치와 색 · `UI-Kit-Basics` 글 · 버튼 · 메뉴 · 줄 · 칸 · 아이콘 · `UI-Kit-Gauge` 슬라이더 · 베기 · `UI-Kit-Backdrop` 그라데이션 · 블러 · `UI-Kit-Shape` 패널 · 선 · 별 · 빛 번짐 · `UI-List` 목록 · 그림 자리 · `UI-Hud` HUD · 월드에 붙는 칸)이다. 무엇을 읽을지는 `UI-Design.md` 0절의 표가 정한다.
- **UI 점검**을 더했다(`Editor/Data/UiCheck.cs`): 플레이 요청이 화면을 찍으면 `PlayResults.txt` 끝에 ① 그 화면이 쓴 요소마다의 문서 ② 도구가 잰 것(칸을 넘는 글 · 간격 단계 · 색 값 · 누름 크기 · 판 깊이 · 포커스 · 없는 클래스 · 번지는 속성 · 텍스트 키가 아닌 글 · 아래 누름을 막는 덮개 · 맨 위 주석) ③ 대전제 물음(`UI-Check.md`)이 저절로 적힌다. 대전제 점검은 쓰기 전과 찍은 뒤, 화면마다 두 번 한다(`UI-Design.md` 4절).
- 화면 UXML의 맨 위 주석에 `주제 · 주인공 · 흐름 · 툴팁 · 영역`을 남긴다(HUD는 빼고).
- `Modules/UI-Design.md` 1절을 정보 정리의 대전제로 다시 썼다(개발자가 정한 것):
  - 지향(1-1): 그림과 캐릭터가 먼저다. 주인공은 크기와 자리로 만들고, 캐릭터의 존재감은 기능만큼의 가치이며, 공간은 모드로 바꿔 쓴다. 캐릭터는 어울리는 씬에만 세운다.
  - 정보 정리(1-2~1-8): 한 화면 한 주제 · 주인공 하나, 좌 → 우 · 위 → 아래로 읽히는 계층과 한 줄을 다 쓰는 메뉴(씬 이름 · 뒤로 가기를 함께 묶음, 누르는 영역과 고른 표시는 글보다 넉넉하게), 툴팁으로 숨김, 여백 → 선 · 그림 → 패널, 글과 그림(같은 것 두 번 안 보임 · 그림 먼저 · 목록 제목 강조 안 함 · 목록 요소의 크기는 한 화면에 함께 나타나는 수로 · 약간 세로로 긴 프레임), 뒤로 가기 좌측 상단 · 주 행동 우측 하단, 판 없는 글의 그림자.
  - 씬의 크기(1-2): 내용은 필요한 만큼만 공간을 쓰고, 화면을 다 못 채우는 내용은 다른 씬과 함께 두거나 사이드 패널로 뺀다. 한 대상을 보는 씬은 그림 + 한쪽 사이드 전체의 정보. 한 요소를 골라 여러 일을 하면 전체 씬 아래 계층을 바꾼다.
  - 툴팁(1-4): 목록의 낱개 정보는 호버 툴팁, 한 대상의 정보는 툴팁에 숨기지 않는다.
  - 사이드 영역의 판(1-5): 벽에 붙임 · 벽에서 약간 띄워 위아래 끝까지 · 한쪽 벽 그라데이션(옅어지는 구간은 단색 판이었을 폭 바깥에 덧붙인다). 그래도 판 없음이 먼저.
  - 여백과 정렬(1-5): 요소 사이는 바깥 여백보다 좁게, 한 영역의 요소는 좌우 여백이 맞게, 부모의 여백 규칙은 자식(메뉴 · 요소 나열)이 똑같이 받는다 — 영역에 속한 메뉴는 전체 크기를 아래 요소 묶음의 좌우 여백에 맞춘다.
  - 바탕(1-8): 지시 없는 단색 배경은 흰색 + 아주 옅은 폴리곤 조각 무늬. 대사 글(1-8)은 하단 그라데이션 위에, 쓰지 못하면 따로 둔 패널 위에.
  - 기준(1-9 — 간격 · 정렬 · 위계 · 행동 · 읽힘 · 상태 · 면 · 흔들림 · 일관)과 HUD 바닥(`UI-Hud.md` 1절)은 남겼다.
- 대화 화면 틀(`Templates/Dialogue/`)을 새 방식으로 바꿨다: 글 띠를 그림(`gradient_up.png`) 대신 `KitFade`로 그리고, 이름 · 대사의 그림자를 없애고, 선택지를 키트 역할 색으로 맞췄다. `Templates/UI/Textures/`는 없앴다.
- **기본 화면(설정 · 세이브 슬롯 · 고르기 · 확인 · 일시정지 · 알림)을 없앴다.** 이 화면들도 `UI-Design.md` 1절의 규칙과 키트로 프로젝트가 만든다. 라이브러리에는 화면을 열고 닫는 기능만 남는다.
  - 없어진 코드: `BuiltInScreens.cs`(`ScreenUi` · `ChoiceWindow` · `ConfirmWindow` · `SettingsWindow` · `SlotsWindow` · `PauseWindow` · `ConfirmRequest` · `SlotsRequest`), `GameScreens`의 `Choice` · `Confirmation` · `Settings` · `Slots` · `Pause` · `Confirm` · `Reroll` · `QuitToTitle`.
  - 더한 코드: `GameScreens.Notice`(알림을 그리는 일 — `Toast`가 보낸 글이 여기로 온다. 비면 콘솔) · `GameScreens.PauseScreen` · `Texts.GetOr(키, 기본 글, 값들)`(`ScreenUi.Text` 대신).
  - DB › 화면 설정: '고르기 창 저절로' · '고르는 동안 게임 시간 멈춤' · 'Esc로 일시정지 메뉴' 대신 **'고르기 화면' · '일시정지 화면'**(화면 ID — 때가 되면 저절로 연다).
  - `Screens.uss`에는 뒷배경 셋과 나타남 · 사라짐만 남았다. 테마 변수도 `--momoi-ui-backdrop` · `--momoi-backdrop` · `--momoi-text` · `--momoi-font-size` 넷뿐이다.
  - 화면마다 잇는 곳은 `UI-Screens.md` 8절, 고르기 화면을 그리는 법은 `Statuses-Choices.md` 6-6, 세이브 슬롯 화면이 지킬 것은 `Dialogue.md` 6-1로 옮겼다.
- 대화 선택지의 나머지 모양(도형 · 그림 · 무대 위의 대상 · 세로 카드)도 키트의 모서리 · 간격 · 색으로 맞췄다. 세로 카드의 모양은 코드에서 USS(`story-ch-column`)로 옮겼다.
- 새로 만드는 프로젝트 테마(`UI/Theme.uss`)에 기본값을 적어 두지 않는다. 적어 두면 기본값이 바뀌어도 그 프로젝트만 옛 색에 묶인다.
- 템플릿 사본을 갈기 전에 프로젝트가 고친 사본인지 먼저 견주는 규칙을 더했다(`Maintain/GBibleUpdate.md` 2절).
- 고침: 맥에서 화면 기록 권한이 없을 때 에디터 창 찍기(`capturewindow`)가 화면 읽기로 넘어가면 Unity가 통째로 꺼지던 것 — 권한을 먼저 보고, 없으면 읽지 않고 이유를 알린다.
- 고침: 테스트가 도는 도중에 플레이를 켜면 결과가 틀리거나, 그 뒤의 테스트 요청(`RunTests.request`)을 에디터를 다시 켤 때까지 받지 못하던 것 — 그 결과는 버리고 플레이가 끝나면 다시 돌린다.

**알아 둘 것**
- 개발자에게 문서를 열어 보라고 하지 않는다. 설명하는 법은 `Work/Explain.md`.
- **다시 읽을 곳**: `Index.md`와 `Start/Common.md` 전체. 나머지는 그 일을 할 때 `Index.md`의 표대로 읽는다.
- **옮겨진 절**(결정 기록 · 인수인계 · 코드 주석이 옛 번호를 가리키면 고친다):
  - `Start/Flow.md`: 1 그대로 · 3 → `Start/Common.md` 2절 · 4 → `Start/Flow.md` 3절 · 5 · 6 · 7 → `Start/Common.md` 3 · 4 · 5절
  - `Modules/Core.md`: 1 → `Core.md` 1절과 `Core-Rules.md` 1절 · 2 → `Core-Map.md` 1 · 3절 · 3 → `Core-Map.md` 5절 · 4 → `Core.md` 2절(이미 있는 Block은 `Core-Map.md` 2절) · 5 → `Core.md` 3절 · 6 · 7 → `Core-Rules.md` 2 · 3절 · 8 → `Core-View.md` · 9 → `Core-Rules.md` 4절 · 10 → `DB-Editor.md` 5-1 · 5-2 · 11 → `Core-Rules.md` 6절 · 12 → `Testing-Assets.md` 3 · 4절과 `Core.md` 5절 · 13 → `Core.md` 4절 · 14 → `Core-Rules.md` 5절 · 15 → `Core-Map.md` 4절 · 16 → `Core-Rules.md` 7절
  - `Modules/Gimmicks.md`: 2 → `Gimmicks-List.md` 1~13절 · 3 · 4 · 5 → `Gimmicks.md` 2 · 3 · 4절
  - `Start/SpecGuide.md` 5 → `Gimmicks-List.md` 14절 · `Start/Systems.md` 6 → 5절
- **"알아서"와 "추천대로"를 갈랐다.** "추천대로"는 승인이고, "알아서"는 맡긴 것이다. 맡겨도 뼈대와 콘텐츠는 고른 것을 먼저 보이고 승인받은 뒤에 적는다(`Start/Common.md` 2절).
- **효과로 되감는 것은 `Game.MarkRewind` · `Rewind`다**(싱글도 같다 — `Modules/Multiplayer.md` 6절). `session.UndoTo`는 행동 안에서 쓸 수 없어 플레이어가 누르는 무르기에만 쓴다.
- 멀티를 할지 아직 모르는 프로젝트의 길을 정했다(`Start/SpecGuide.md` 1-1 · `Modules/Multiplayer.md` 앞의 '읽을 것'). 싱글로 만든 뒤에 붙이면 데이터 구조부터 고쳐야 한다 — "고칠 것이 없다"던 옛 문장은 틀렸다.
- 시스템 목록은 게임의 말로 적어 확인받고, 클래스 · 함수 · DB 항목의 이름은 단계 1에서 덧붙인다(`Start/SpecGuide.md` 4절).
- 되던 것이 그대로 되는지 다시 돌리는 플레이 확인 묶음을 둔다(`Docs/PlayChecks/`, `Modules/Testing-Assets.md` 2-9).
- **단계 0을 더 깊게 했다**(`Start/Absorb.md`): 이동 · 적 · 판정 · 카메라 · 맵의 가능성을 살피고, 답을 받을 때마다 다시 점검하고, 한 판을 글로 따라가며 확인받는다(명세서 0 · 7 · 14절에 칸을 더했다). '나중에'라는 답은 밀어붙이지 않고 어느 쪽이든 되게 열어 둔다. 묻는 것은 방향과 뼈대이고, 기믹과 세부 디자인은 강요하지 않는다 — 한 바퀴를 굴릴 가안도 개발자가 정한다(`Start/ScreensSamples.md` 3-1). 명세서의 [필수]는 비우면 갈아엎을 수 있는 칸만이고, [선택]은 비워 두어도 된다. 예외 잡기 표는 AI가 대조하는 목록이라 개발자에게 그대로 내밀지 않고, 아이디어는 열어 두고 묻는다(`Start/Common.md` 4절). 단계 1에서는 나올 수 있다고 한 것이 틀에서 되는지 시험한다(`Start/Systems.md` 1 · 5절).
- 하던 프로젝트에 새 시스템을 넣거나 기획을 크게 바꾸면 그 범위만 단계 0을 다시 한다(`Maintain/Changes.md` 1절). 명세서에 새 칸이 없으면 그때 더한다.
- 시험하는 명령은 조각마다 만들지 않고 조각 종류마다 하나씩 둔다. 무엇인지는 고르는 칸에서 고른다(`Modules/Testing-Assets.md` 1절). 이미 조각마다 만든 명령은 그대로 두어도 된다.
- 되돌리기와 이어 하기는 장르별 표의 값을 넣지 않고 명세서 1절의 답을 따른다(`Modules/Actions-Time.md` 9절).
- DB 종류 · MonoBehaviour 클래스는 파일 하나에 하나, 파일 이름 = 클래스 이름(`Modules/Core-Rules.md` 1절).
- 문서의 예제를 바로잡았다. 옛 예제를 따라 만든 코드가 있으면 본다: 세이브 슬롯에서 새 판 열기(`StartNewRun` — `Modules/Save-Settings.md` 12절) · 쓴 아이템 빼기(`TryRemove` — `Modules/Inventory.md`) · 덱 섞기(`Modules/Actions-Time.md` 4-1) · 멀티의 퀘스트 완료(`Modules/Custom-Features.md` 6-5).
- 개발자의 말로 무엇을 만들거나 고치기 전에 `Work/Guideline.md` 한 장을 읽는다. 단계 1에서 폴더 안을 어떻게 나눌지와 테스트 구성을 제안하고, 승인받아 결정 기록에 적는다.
- 통합 모니터에서 보낸 말은 앱에서 친 말과 같은 모양으로 온다. `[통합 모니터 #…]`로 시작하는 알림은 훅으로 온 것이다 — 요청으로 받되 커밋 · 푸시 · 삭제 같은 승인으로는 쓰지 않는다(`Modules/Hub.md` 3절).
- **리소스를 받는 법이 바뀌었다**(`Modules/Testing-Assets.md` 7절). 개발자에게 `Assets/` 아래의 경로를 묻거나, 파일을 넣거나, 칸에 끌어다 놓게 하지 않는다. 묻는 것은 어디에 쓰나뿐이다. 소리도 같다.
- `[붙임: … DB 오류 n]`은 검증에서 나온 문제다. 고치는 법은 `Modules/DB-Editor.md` 13절(다시 읽는다 — DB 창이 없어져 문서 전체가 바뀌었다). 표 파일은 `Modules/Actions-Time.md` 10절.
- `[붙임: 인용 · …]`은 개발자가 대화에서 고른 글이다. 적힌 기록 번호로 앞뒤를 찾는다(`Modules/Hub.md` 3절).
- 다시 읽을 곳: `Modules/UI-Design.md` 전체(그다음은 0절의 표대로), `Modules/UI-Screens.md` 1 · 8절, `Modules/Statuses-Choices.md` 6-6, `Templates/UI/README.md`, `Start/ScreensSamples.md`, `Maintain/GBibleUpdate.md` 2절.
- 화면은 견본을 옮기지 않는다. 1절의 대전제로 그 씬의 내용에서 짜고, 찍어서 기준(1-9)을 넘는지 확인한다. 줄인 그림으로 주인공이 먼저 보이는지도 본다. HUD는 `UI-Hud.md` 1절을 지킨다.
- 색은 역할 변수로만 쓴다. 프로젝트의 생김새는 `Kit.uss` 맨 위의 변수 값을 바꿔서 정한다(`UI-Kit.md` 3절).
- **키트 사본은 저절로 바뀌지 않는다.** 받기만 하면 프로젝트가 만든 화면은 그대로다. 사본을 갈 때 옛 이름이 남으면 이렇게 된다 — 없어진 요소(`KitOutline` 등)는 오류와 함께 화면에 `Unknown type` 글이 뜨고, **없어진 속성과 클래스는 오류 없이 무시되어 모양만 바뀐다**(예: `kind="Orb"` 구슬이 사각 막대가 된다). 컴파일과 테스트로는 찾을 수 없다.

**프로젝트에서 할 일**
- `.claude/skills/think-momoi/`는 에디터를 열 때 저절로 지워진다. 남아 있으면 지운다. `CLAUDE.md`의 표시한 칸 밖에 `/think-momoi`를 적어 두었으면 뺀다.
- `Docs/PlanningSpec.md` 0절에 '무엇이 재미인 게임인가'와 '방향' 칸을 더하고, 자료 · 결정 기록에서 이미 들은 말을 옮긴다. 들은 것이 없으면 지어 쓰지 않고 묻는다.
- `Docs/Decisions.md`: 이제 세션을 시작할 때 '결정' 표는 '정한 것' 칸만 훑는다. 맨 위 안내를 새 틀(`Templates/Decisions.md`)대로 바꾸고, 여러 가지를 묶어 적은 줄("추천 승인 목록 1")은 그 칸에 무엇무엇인지 적는다. '미룬 것'에는 지금은 어떻게 해 두었는지를 더한다.
- 명세서 0절의 멀티가 비어 있거나 모른다고 되어 있으면 `Start/SpecGuide.md` 1-1의 '아직 모름'대로 묻는다.
- 단계 2가 끝난 프로젝트는 다음 요청을 끝낼 때 `Docs/SystemList.md`의 항목마다 됨 · 임시 · 아직을 표시한다. 없으면 명세서에서 만든다.
- 커밋하지 않은 변경이 쌓여 있으면 첫 커밋 전에 넣을 것과 뺄 것을 보여 개발자에게 묻는다. 빌려 온 그림 폴더는 `.gitignore`에 넣는다.
- 이미 있는 리소스는 옮기지 않는다. 새 파일도 있던 자리와 이름 방식을 따른다(`Work/Guideline.md` 3절).
- 항목을 지우는 반영 스크립트가 있으면 한 번 돌려 '적용 전'이 남지 않는지 본다. 남으면 까닭에 적힌 칸을 고친다.
- 결정 기록에 밸런싱 범위("일반 몹은 3~5대")가 있으면 `[BalanceCheck]`로 옮길지 개발자에게 묻는다.
- 통합 모니터와 대화를 잇는 파일: 에디터를 열면 `.claude/hooks/hub-say.sh` · `hub-ask.sh` · `.claude/skills/hub-link/`와 `.claude/settings.json`의 줄이 저절로 들어간다. 들어갔는지 보고, 앱을 껐다 켠다(모드는 대화를 켤 때 읽힌다).
- 통합 모니터: `Assets/MomoiProject/Code/Editor/Hub/GameHub.cs`를 만들어 이 게임의 흐름 · 객체와 상세 창 · 명령의 분류 · 부르는 말을 정한다(`Modules/Hub-Board.md`). 없어도 창은 열리고 모든 값 · 기록 · 명령을 쓸 수 있다. `Docs/OpenQuestions.md` 맨 위 안내를 새 틀(`Templates/OpenQuestions.md`)대로 바꾼다.
- 메뉴를 부르던 곳: `grep -rnE "MomoiProject/|MenuItem" Assets/MomoiProject --include="*.cs"`로 찾는다. 프로젝트가 `[MenuItem("MomoiProject/…")]`를 두었으면 `[EditorTask("이름")]`이나 통합 모니터의 명령으로 옮긴다. `Play.request`에 적던 `menu MomoiProject/DB`와 `task DB 창`은 지운다(통합 모니터의 'DB' 칸을 찍는다).
- 리소스 코드: `grep -rnE "AssetRequests|AssetTools|AudioPreview|GroupedCodexPage|CodexGroups|GsSheet|GsMotion|GsProgress|GsSegmented" Assets/MomoiProject --include="*.cs"`로 찾는다. `AssetRequests.Sprite` · `Audio` · `Request`를 부르던 반영 스크립트는 그 줄을 지우고(이미 만든 그림과 연결은 그대로다) 월드에 서는 것만 7-4의 `Temp`로 바꾼다. `Assets/MomoiProject/Data/AssetRequests.json`에 아직 넣지 않은 것이 있으면 개발자에게 필요한 리소스로 알린 뒤 파일을 지운다. 개발자에게는 이제 `Inbox/`나 대화로 주면 된다고 알린다.
- DB 창을 쓰던 코드: `grep -rnE "EditorPolicy|CodexPage|CodexTree|DetailPanel|LayoutBlock|IInlineChoiceProvider|GsDropdown|GsField|FieldPathScope|FieldOpRef|FieldValueRef|EventFieldRef|ClassTypeRef|GameDataTypeRef|MemberRef|DataTypeRef|FieldPath\b|FieldPathRoot|DataRow|Sentence = |BindTo = |Keyword = \"|HideWhenEmpty|IOrderedData|IGroupedData|INestedData" Assets/MomoiProject --include="*.cs"`로 찾는다(남아 있으면 컴파일이 멈춘다). 어트리뷰트와 `[Database]`의 `Page` · `HideWhenEmpty`, `[OutcomeSlot]`의 `BindTo`, `[BlockInfo]`의 `Keyword`는 그 표시만 지우면 된다 — 데이터와 동작은 그대로다. `[BlockInfo]`의 `Sentence`는 지우면서 그 문장을 `Describe`로 옮긴다(`Reward`처럼 이미 있으면 지우기만). 옮기지 않으면 통합 모니터에 표시 이름만 보인다. 프로젝트가 만든 DB 탭 · 배치 블록은 `GameHub`의 `Entries`로 옮긴다(`Modules/Hub-Board.md` 6절).
- `ProjectSettings/MomoiProject/`에 `DatabaseViews.json` · `CodexFolders.json` · `Layouts.json`이 있으면 지운다.
- 결정 기록 · 명세서 · 인수인계 문서에 "DB 창에서" · "Ctrl+S로 적용"이 있으면 통합 모니터의 'DB' 칸으로 고친다. 개발자에게는 값을 고치면 바로 저장되고, 오류는 `DB 오류 n`으로 나오며, 표 파일과 선택 기능은 말로 시키면 된다고 알린다.
- DB 종류: `grep -rnE "DeveloperAuthored|CreateAssetMenu" Assets/MomoiProject --include="*.cs"`로 찾아, `DeveloperAuthored = true`를 지우고(컴파일이 멈춘다) DB 종류에 붙은 `[CreateAssetMenu]`도 지운다. 만들어 둔 항목은 그대로다. 개발자가 직접 만들던 종류가 있었으면 이제 요청으로 만든다고 알린다(`Modules/DB-Editor.md` 4절).
- 없어진 창을 쓰던 코드: `grep -rnE "IInspectable|InspectNode|Inspectables|InspectName|MonitorWindow|testpanel" Assets/MomoiProject --include="*.cs"`로 찾아 지운다. 프로젝트가 만든 모니터 창은 통합 모니터의 구역 · 명령으로 옮기고 지울지 개발자에게 묻는다. 빌드에서 시험 단추를 쓰던 프로젝트는 자기 개발 메뉴를 만든다.
- **기본 화면을 쓰던 프로젝트는 받으면 컴파일이 멈춘다.** 먼저 쓰는 곳을 찾는다:
  `grep -rnE "GameScreens\.(Settings|Slots|Pause\b|Choice|Confirmation|Confirm|Reroll|QuitToTitle)|ScreenUi|SlotsRequest|ConfirmRequest|momoi\.(settings|slots|pause|choice|confirm|ui)" Assets/MomoiProject --include="*.cs" --include="*.asset"`
  개발자에게 묻는다 — 새로 만들지(추천: 1절의 규칙과 키트로 그 게임에 맞게), 옛 화면을 그대로 옮길지.
  - 새로 만들 때: 화면 항목(DB)을 먼저 만들고 → `GameIds.Screen` 상수가 생기면 화면 코드를 쓴다. 알림(`GameScreens.Notice`)도 함께 — 없으면 플레이어가 실패 이유를 보지 못한다.
  - 옛 화면을 옮길 때: `git show v0.11.0:Runtime/Unity/Screens/BuiltInScreens.cs`를 `Code/Client/Screens/`로 복사 → 네임스페이스를 프로젝트 것으로, `protected internal override`를 `protected override`로 → `GameScreens.Confirm` · `Reroll` · `QuitToTitle` · 화면 ID는 프로젝트의 static 클래스 하나에 두고 그것을 부르게 고친다 → 같은 태그의 `Resources/MomoiProject/Screens.uss`에서 `momoi-panel` … `momoi-toast` 클래스와 변수를 테마로 → 빈 UXML로 DB › 화면 항목 다섯(ID `momoi.choice` · `confirm` · `settings` · `slots` · `pause`. 층과 뒷배경은 같은 태그 `GameScreens.cs`의 `BuiltInSpec`)을 만들고 클래스마다 `[BindTo(ID)]`를 붙인다. 알림은 `Notice`에서 그린다.
- DB › 화면 설정: 고르기 창을 저절로 띄우던 게임은 '고르기 화면'에, Esc 메뉴를 켰던 게임은 '일시정지 화면'에 그 화면의 ID를 넣는다(전에 `momoi.pause`처럼 같은 ID로 바꿔 만든 화면이 있으면 그 ID 그대로). 비어 있으면 저절로 열리지 않는다.
- 테마(`Assets/MomoiProject/UI/Theme.uss`)에서 위의 넷을 뺀 `--momoi-…` 변수는 읽는 곳이 없다. 프로젝트 USS가 쓰지 않으면 지운다. `--momoi-ui-backdrop` · `--momoi-backdrop`은 옛 기본값 그대로면 지운다(그대로 두면 뒷배경만 옛 회색으로 남는다).
- **키트 사본을 갈지 개발자에게 먼저 묻는다.** 이미 화면이 많은 프로젝트는 그대로 두어도 돌아간다. 그대로 두면 결정 기록에 "UI 키트: 0.11.0 사본"이라고 적고, 키트 이름과 속성은 `UI-Kit-*.md`가 아니라 v0.11.0 태그의 `UI-Design.md` 5절을 본다. 아래는 갈 때의 일이다.
- 사본을 견준다(`Maintain/GBibleUpdate.md` 2절). 프로젝트가 고친 것(예: `KitGauge`에 더한 모양 · 무늬)이 있으면 프로젝트 이름의 요소로 옮기고 그것을 쓰는 UXML · 코드의 이름을 바꾼 뒤 간다.
- `Assets/MomoiProject/UI/Kit/Kit.uss`를 새 것으로 바꾼다. `Code/Client/Kit/`는 새 `Templates/UI/Code/`의 아홉 파일로 갈고 없어진 파일(`KitOutline` · `KitAccent` · `KitFx` · `KitColor`)을 지운다. `Templates/UI/Resources/KitBrush.shader`를 `UI/Kit/Resources/`에 넣는다.
- 프로젝트의 UXML · USS · C#에서 빠진 이름을 찾는다(오류가 나지 않으니 반드시 아래 명령으로 찾는다. 프로젝트가 스스로 만든 요소의 같은 이름 속성은 빼고 센다).
  - 빠진 클래스: `kit-bt--black` · `--white` · `--sand` · `--line` · `--text` · `--off` · `--pill` · `--circle` · `--square` · `--cut` · `--leaf`, `kit-bt-face` · `kit-bt-mark` · `kit-bt-row` · `kit-bt-text`, `kit-card*`, `kit-frame*`, `kit-head*`, `kit-info-*`, `kit-menu*`, `kit-money*`, `kit-nav*`, `kit-titlebar*`, `kit-tag--on`, `kit-slot-mark`, `kit-on-dark` · `kit-on-paper` · `kit-no-third`.
  - 빠진 변수: `--kit-paper` · `--kit-sand*` · `--kit-black*` · `--kit-white*` · `--kit-stone` · `--kit-gray` · `--kit-dark` · `--kit-light` · `--kit-dim` · `--kit-label` · `--kit-up*` · `--kit-slot*` · `--kit-line-dark` · `--kit-line-paper` · `--kit-line-scene` · `--kit-accent-dark*` · `--kit-accent-paper`. 새 변수는 `UI-Kit.md` 3절.
  - 찾는 명령(프로젝트 폴더에서 — 키트 폴더 밖만):
    `grep -rnE "KitOutline|KitAccent|KitFx|KitSheen|KitTween|KitColor|kit-pn-|kit-t-number|kit-on-(scene|dark|paper)|kit-bt--(black|white|sand|line|text|off|pill|circle|square|cut|leaf)|toward=|--fade-length|--kit-(paper|sand|black|white|stone|gray|dark|dim|label|up|slot)" Assets/MomoiProject --include="*.uxml" --include="*.uss" --include="*.cs" | grep -v "/Kit/"`
    `grep -rnE "KitGauge[^>]*(kind|segments|units|frame|from-right|end-color|glow)=" Assets/MomoiProject --include="*.uxml"`
  - 도형 판: `kit-pn-*` 색 클래스 → `kit-surface` · `--sunken` · `--inverse`(테두리와 무늬는 `KitLine` · `--panel-shard`로). `pattern` · `line` 속성은 없다. `shape="Circle"` → 정사각형에 `Pill`.
  - 그라데이션: `toward="Up"` → `fade="up"`. `--fade-length`(비율) → `--fade-width`(px)이고, 요소의 크기를 컨텐츠 면적으로 줄인다(옅어지는 만큼은 바깥에 저절로 붙는다).
  - 게이지: `kind="Line"` 지움 · `kind="Orb"` → `shape="Circle" fill="Up"` · `kind="Ring"` → `shape="Circle" fill="Clockwise" thickness="8"` · `kind="Units" units="n"` → `cells="n"` · `frame="Inset"` → `border="2"` · `segments` → `ticks` · `from-right` → `fill="Left"` · `glow` → `glow-size="12"` · `end-color` → `stops`. 마름모는 스프라이트로.
  - 글: 두꺼운 그림자를 그대로 두려면 `KitHalo`에 `shadow="Thick"`.
- 빠진 이름을 쓰는 화면이나 지운 화면 짜임 견본을 옮겨 만든 화면이 있으면 개발자에게 묻는다: 새 기준으로 다시 짤지(추천 — `UI-Design.md` 1절의 대전제로, 2절 순서대로), 예전 모양을 둘지(0.11.0 태그의 `Kit.uss`에서 그 부분을 프로젝트 USS로 옮긴다).
- 없어진 연출(`KitFx` · `KitSheen`)을 쓰는 화면이 있으면 개발자에게 묻는다: 뺄지(추천), 프로젝트 요소로 옮겨 남길지.
- 대화 화면 틀을 들인 프로젝트: 프로젝트의 `UI/Screens/Dialogue.uxml` · `Dialogue.uss`를 새 `Templates/Dialogue/`와 견주어 맞춘다(글 띠 `box`가 `KitFade`가 됐다 — UXML과 USS를 함께 바꾼다. `DialogueScreen.cs`의 '메뉴' 버튼은 화면 설정의 '일시정지 화면'을 연다). 프로젝트에서 고친 모양이 있으면 그것은 남긴다. 다른 곳에서 쓰지 않으면 `UI/Images/gradient_up.png`를 지운다.
- 미리보기 판을 들인다: `UI-Kit.md` 2절의 5단계(`Preview.uxml`, 화면 `kitSheet`).
- 글 단계(`kit-t-*`)의 기본 여백이 없어져 그 글을 쓰는 화면의 글 사이가 약 3px씩 좁아진다. 바뀐 화면을 찍어 본다.
- 메뉴가 판 없는 글로 바뀐다. 메뉴 칸이 넓어지고 탭 사이의 바깥 여백은 없어진다. 알약 모양을 그대로 두려면 `kit-tabs`에 `kit-tabs--pill`을 붙인다.
- 늘어서는 목록(아이템 · 캐릭터 · 카드)의 요소를 `kit-slot`으로 그린 화면이 있으면 `kit-frame`으로 바꾼다. 크기는 한 화면에 함께 나타나는 수로 고르고(20개 내외 = 기본, 그보다 많으면 `--small`), 아이템에 등급 띠를 둘지 · 단계 수와 색은 개발자에게 묻는다(`kit-grade-*` — `UI-Design.md` 1-6 · `UI-List.md` 1절).
- 게이지 기본 색이 밝은 코랄로 바뀐다. 게이지 색을 따로 주지 않은 화면을 찍어 본다. `Code/Client/Kit/`의 `KitHalo.cs` · `KitGauge.cs`를 새 것으로 바꾼다.
- `kit-t-number`를 쓰는 글을 찾아 바꾼다: 판 없이 장면 위에 놓인 글은 `KitHalo`(코드의 `Label`도 `KitHalo`로), 칸 · 판 위의 글은 그림자 없이 굵게.
- UI 배경이 흰색으로 바뀐다. 조각 무늬를 쓰려면 화면 뿌리의 `kit-bg` 요소를 `<MomoiProject.KitPanel shape="Square" class="kit-fill kit-bg">`로 바꾼다.
- 화면 UXML의 맨 위 주석에 주제 · 주인공이 없는 화면은 다음에 그 화면을 고칠 때 적는다(UI 점검이 알려 준다). 한꺼번에 채우려고 지어내지 않는다.
- 확인: 컴파일 · 테스트가 통과하고, 바꾼 화면을 찍어 1-9 기준을 넘는지 본다.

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
