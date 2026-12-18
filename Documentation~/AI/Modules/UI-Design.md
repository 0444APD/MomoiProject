# UI 디자인

화면을 만들 때의 디자인 전제 · 만드는 흐름 · 문법(UXML · USS · 화면 코드) · 움직임 · UI 키트를 담는다. 화면 '시스템'의 API(열기 · 닫기 · 층 · DB › 화면 · 값 잇기)는 `Modules/UI-Screens.md`.

- 언제 읽나: 단계 2(UI · 샘플)를 시작할 때, 화면을 만들거나 고칠 때.
- **이 문서는 크기 · 위치 · 세부 모양을 정하지 않는다.** 여백 · 요소의 크기와 자리 · 패널의 둥글기와 그 크기 · 색 같은 값은 화면과 프로젝트마다 AI가 판단해 정하고, 개발자 지시 · 참고 그림이 있으면 그것을 따른다. UI 키트와 견본에 든 값도 출발점일 뿐이다 — 언제든 바뀐다고 보고 쓴다(5-1).
- **예외는 글이다.** 글 크기 단계와 글꼴 속성(굵기 · 자간)은 3-3의 표를 그대로 쓴다.
- 규칙의 세기:
  - 1절(디자인 전제)은 **지키면 좋은 가이드라인**이다. 반드시는 아니다 — 화면에 더 맞는 길이 있으면 그렇게 한다.
  - 3절(문법)은 기술 사실이다. `[필수]`가 붙은 줄은 어기면 화면이 깨지거나 기능이 돌지 않는다.
  - 나머지는 기본이다.

---

## 1. 디자인 전제 — 지키면 좋은 것

1. **정보에 우선순위를 둔다.** 화면에 놓이는 정보마다 중요도를 정하고, 높을수록 강조한다. 글은 크게 · 굵게, 카드 · 일러 같은 요소는 화면에서 차지하는 크기를 키운다.
2. **여백이 가장 중요하다.** 정보를 채우는 것보다 비우는 것이 중요하다. 화면이 알차게 다 찰 필요가 없다.
3. **많으면 줄이고 넘긴다.** 글이 많은 화면, 목록형 화면(인벤토리 · 캐릭터 목록)은 간결하게 보인다. 요소의 모든 정보를 한 화면에 다 넣지 않는다 — 정말 중요한 몇 가지만 띄우고 나머지는 화면을 넘어가서 보인다.
4. **패널 계층은 얕을수록 좋다.** 대부분의 묶음은 여백 · 선 · 간격 정리만으로 된다. 패널을 피할 수 있으면 피한다.
5. **배경이 인게임 장면이나 일러스트면 UI를 패널로 감싼다.** 한 줄 정도의 글은 글만 띄우기도 한다.

이 밖의 당연한 것(정렬 · 읽는 흐름 · 조작의 자리 · 일관성 · 가독성)은 적지 않는다. AI가 화면에 맞게 판단한다.

---

## 2. 만드는 흐름

### 2-1. 무엇을 받았나

- **개발자가 텍스트 설명이나 참고 그림을 줬다** → 그대로 만든다. 두 가지로 읽히는 곳만 확인한다.
- **아무것도 없다** → 개발자와 협의한다. 글로 쓴 배치 안(무엇이 주인공인지 · 구역 · 조작)을 한두 개, 추천을 붙여 제안하고 고른 것으로 만든다.
- **장식은 지시가 있을 때만 넣는다.** 꾸미려고 덧붙이는 요소(선 장식 · 라인 디자인 · 변칙 모양 · 그라데이션 판 · 빛 번짐 · 순간 연출 — 키트의 `KitAccent` · `KitOutline` · `KitFade` · `KitGlow` · `KitFx`)가 그것이다. 지시가 없으면 최소한의 간결한 모양으로 두고 배치와 화면 구성에 힘을 쓴다.
- **시각 효과(UI · 셰이더 · 입자 · 화면 연출)를 요청받으면 GBible 틀부터 본다.**
  1. 틀(`Templates/` — UI 키트 5절 · 대화 화면 · 그 밖의 틀)에 쓸 도구가 있으면 그것으로 만든다. 무엇이 화면 UI · 2D · 3D에 닿는지는 `Modules/View-Scenes.md` 9절.
  2. 특정 모양의 디자인(별 모양 · 무늬 · 정해진 다각형 · 궤도 같은 그림)은 들인 틀 사본을 고치지 않고, 틀의 기능 위에 프로젝트 요소(프로젝트 접두어의 파일 · 클래스)로 덧붙인다.
  3. 만든 것 가운데 모양을 빼고 일반화할 만한 기법 · 로직 · 효과가 있으면 GBible 틀에 넣을지 추천을 붙여 개발자에게 묻는다. 넣기로 하면 수정 요청(`Maintain/GBibleUpdate.md` 3절).
- 버튼 하나하나의 자리 · 크기 · 순서 같은 세부는 묻지 않는다. AI가 정해 가안으로 보고한다.
- 화면마다 정한 구성은 결정 기록에 한 줄씩 남긴다 — 다음 세션이 같은 종류의 화면을 같은 식으로 만들 수 있다.
- 기획에 속하는 것(무엇을 고를 수 있나 · 못 고르는 것을 숨기나 · 꽉 찼을 때의 동작)은 디자인이 아니다. 넘겨짚지 않고 묻는다(`Start/Flow.md` 6절).

### 2-2. 순서

1. 화면 목록(명세서 7절)과 화면마다 받은 입력을 모은다. 입력이 없는 화면은 협의한다(2-1).
2. UI 키트를 들인다(5-2).
3. 테마 변수 → 프로젝트 USS → UXML → 반영 스크립트(DB › 화면) → 새로 읽기 → 화면 코드 → 넣을 에셋.
4. 플레이로 확인한다(2-3).
5. 보고: 화면마다 정한 구성(짧게) · 넣을 에셋 · 플레이로 확인한 것과 개발자가 볼 것.

### 2-3. 플레이로 확인

- `Logs/MomoiProject/Play.request`에 화면을 차례로 여는 둘러보기(열기 · 누르기 · 테스트 명령 · 찍기)를 적어 돌린다. 문법은 `Modules/Testing-Assets.md` 2절.
- 결과(`PlayResults.txt`)와 찍은 그림(`Captures/*.png`)을 읽고 겹침 · 잘림 · 글 대비 · 오류를 고쳐 다시 돌린다. 둘러보기가 오류 없이 끝나고 그림이 의도대로일 때 넘긴다.
- 화면마다 한 장, 상호작용마다 앞뒤 한 장씩 찍는다. 움직임은 `record`로 찍어 본다. 영상(`.mp4`)은 개발자가 요청할 때만 보낸다.
- 플레이 요청은 창을 띄우지 않는다: DB의 '적용 전' 변경은 묻지 않고 적용된 데이터로 돈다. 열린 씬에 저장 안 한 변경이 있으면 시작하지 않는다.

---

## 3. 문법 — UXML · USS · 화면 코드

### 3-1. 화면 하나

- 화면 = `Assets/MomoiProject/UI/Screens/<이름>.uxml` + 공통 USS + DB › 화면 항목(층 · 뒤로로 닫기 · 열 씬 · 뒷배경 — 반영 스크립트) + 필요하면 `Code/Client/Screens/<이름>Screen.cs`(`[BindTo(GameIds.Screen.X)] : GameScreen`).
- [필수] 순서: UXML · USS · 반영 스크립트 → Unity 새로 읽기(`RunTests.request`) → `GameIds.Screen` 상수가 생긴 뒤 화면 코드. 상수가 없는 동안 그 상수를 쓰는 코드를 넣으면 컴파일이 막혀 반영 스크립트도 돌지 않는다(`Modules/Core.md` 10절).
- 기본 화면(고르기 · 확인 · 설정 · 슬롯 · 일시정지 · 알림)은 새로 만들지 않는다. 모양은 테마로 맞춘다(5-5). 통째로 바꿔야 하면 `Modules/UI-Screens.md`.
- 기준 해상도는 1920×1080(패널 설정)이다.

### 3-2. 파일과 이름

| 무엇 | 규칙 |
|---|---|
| USS | 테마 `UI/Theme.uss` = 변수 · 기본 화면 덮어쓰기만. 키트 `UI/Kit/Kit.uss`. 프로젝트 화면 모양은 `UI/Screens/<프로젝트>.uss` 한 파일(첫 줄에서 키트 `@import`, 화면마다 절로 나눔)을 모든 화면 항목에 붙인다 |
| 겹침 층 예외 | 겹침 층(`GameScreens.Overlay`)의 요소(피해 숫자 · 씬 전환 막)는 화면 트리 밖이라 화면 항목의 USS가 닿지 않고 라이브러리 기본 + 테마 USS만 닿는다. 그 요소의 클래스는 테마에 둔다. 키트 모양(`kit-t-number` 등)을 쓰면 그 클래스와 변수도 같은 이름으로 테마에 옮겨 적는다 |
| 목록 칸 | `UI/Items/<이름>Item.uxml`(또는 `<이름>.uxml`). 쓰는 화면 UXML에 `<ui:Template>`으로, 또는 DB › 화면의 '목록 칸 UXML' 칸(`Item()`은 둘 다 찾는다) |
| 클래스 | 키트는 `kit-`, 프로젝트는 접두어 2~3자(`br-`) + 블록(`br-card`) · 부분(`br-card-title`) · 상태(`br-card--picked`) |
| 요소 이름(`name`) | 코드가 찾는 것만, kebab-case. 모양은 클래스로 준다 — `#이름` 선택자 · 인라인 `style`은 피한다(값을 한곳에서 바꿀 수 있게) |
| 값 | 색 · 크기처럼 바뀔 값은 USS 변수(키트 `--kit-…` · 테마 `--momoi-…`)나 클래스 한곳에 모은다. 프로젝트 USS 여기저기에 값을 흩어 적지 않는다 |
| `momoi-*` | 라이브러리 클래스. 프로젝트 USS에서 다시 정의하지 않는다(덮어쓰기는 테마에서만) |
| UXML 주석 | [필수] `--`를 쓰지 않는다(XML이 막는다 — 가져오기에 실패해 화면이 예전 모습이나 빈 채로 열린다). 변형 클래스는 주석에 `kit-bt +pill`처럼. 컴파일 검사 훅이 UXML을 XML로 읽어 막는다 |
| 쓰는 클래스 | UXML · 코드가 쓰는 클래스는 키트 · 프로젝트 USS 어딘가에 있어야 한다(없으면 그 칸은 모양 없이 왼쪽 위에 쌓인다). USS를 고칠 때 옛 클래스를 지웠는지 본다 |

### 3-3. 글

- 화면 글은 텍스트 키로만: 고정 글은 UXML `binding-path="@키"`, 값이 든 글은 코드 `Texts.Get`, DB 항목 이름은 `Texts.NameOf(id)`. 문법은 `Modules/Text.md`.
- [필수] 코드가 쓰는 Label에는 `binding-path`를 달지 않는다 — 다시 그릴 때마다 바인딩이 코드 글을 덮는다.
- 값을 보이기만 하는 칸은 `binding-path="run:경로"`. 계산 · 조건이 들어갈 때만 코드.
- 글꼴은 GBible 기본(Pretendard — Regular · SemiBold · Bold)을 쓴다. 글꼴을 따로 묻거나 받지 않는다. 개발자가 바꾼다고 할 때만 `FontSetup.Replace`(`Modules/UI-Screens.md`).
- **글 단계 — 그대로 쓴다**(이 문서에서 값이 정해진 유일한 곳. 개발자가 바꾸라고 할 때만 바꾼다). 글 크기를 화면마다 새로 짓지 않고 이 단계에서 고른다:

| 단계 | 키트 클래스 | 크기 · 속성 | 쓰임 |
|---|---|---|---|
| 큰 제목 | `kit-t-display` | 44 굵게 | 화면 이름 |
| 제목 | `kit-t-title` | 28 굵게 | 팝업 · 패널 이름 |
| 소제목 | `kit-t-heading` | 20 굵게 | 구역 이름 |
| 본문 | `kit-t-body` | 16 | 기본 글 |
| 작은 글 | `kit-t-small` | 14 | 부제 · 메타 |
| 꼬리표 | `kit-t-caption` | 12 굵게 · 자간 2 | 분류 줄 · 구역 꼬리표 |

  - 가장 작은 글은 12다. 타이틀 로고처럼 그림 구실을 하는 글은 이 표 밖이다.
  - 장면 위에 홀로 놓이는 숫자 · 글은 `kit-t-number`(외곽선 · 그림자)를 글 단계 클래스와 함께 쓴다. 밝고 복잡한 장면 · 일러 위라 더 짙게 둘러야 하면 그림자 두른 글 `KitHalo`(5-3).

### 3-4. 화면 코드

| 자리 | 하는 일 |
|---|---|
| `OnOpen` | 버튼 잇기(`OnClick(이름, () => 행동)`) · 목록 만들기(`List<T>`) · 코드로 만드는 칸(격자 · 지도 노드) |
| `Draw` | 데이터에 따라 바뀌는 것(`Watch` 키가 바뀌면 프레임 끝에 한 번). 가볍게 |
| `Tick` | 시간에 따라 흐르는 것 — 타이머 · 게이지 · 진행 막대 · 월드 오브젝트를 따라가는 칸의 위치 |

- 상태 변경은 행동으로만(`OnClick` · `GameScreens.Do` — Busy · 실패 알림이 따라온다). 다른 화면은 `GameScreens.Open(id, 값)`.
- 화면에만 있는 고르기 상태(카드를 골라 대상을 기다리는 중)는 `Code/Client`의 작은 static 도우미에 둔다. 규칙 데이터가 아니다.
- 데이터가 바뀌지 않는 화면 상태를 바꿨으면 `Draw()`를 직접 부른다.
- 코드로 칠하는 둥근 불투명 면(Painter2D `Fill` — 점으로 이은 호 · `ArcTo` 모두)은 둥근 모서리 둘레를 매끄럽게 칠하지 못해 모서리 옆이 0.5px 남짓 튀어나와 보인다. 반지름만큼 안으로 들인 뾰족한 면을 칠하고, 그 둘레를 굵기 2×반지름 · 둥근 이음(`lineJoin = LineJoin.Round`)의 선으로 덧그린다.

### 3-5. 목록

- `List<T>(컨테이너, Item("칸"), () => 항목들, (칸, 항목) => …)`, 클릭은 `OnCreate`에서 한 번 잇는다. 칸 번호가 필요하면 그릴 때 `element.userData`에.
- 목록 칸의 뿌리는 **TemplateContainer**다 — 절대 위치로 놓을 칸은 그 뿌리의 `position` · `left` · `top` · `width`를 정하고, 안쪽 요소는 `flex-grow: 1`로 채운다.

### 3-6. 배치의 토대

- GameScreens는 모든 화면 트리를 화면 전체(왼쪽 위 기준 절대 위치)로 깐다. 그래서 창은 `전체 + 가운데` 감싸개 안에 둔다(`<VisualElement class="xx-full xx-center">` → 창). 감싸개 없이 두면 왼쪽 위에 붙는다.
- 화면을 덮는 감싸개 · 꾸밈 요소는 `picking-mode="Ignore"` — 아래(다른 화면 · 월드)를 누를 수 있게.
- 가운데 맞춤을 `left: 50%` + `translate: -50% 0`으로 했고 그 요소에 `translate` 전환(등장 움직임)이 있으면, 대신 margin으로 맞춘다(움직임이 translate를 덮는다).

### 3-7. 층 · 뒷배경 · 입력

| 층 | 무엇 | 메모 |
|---|---|---|
| 바탕(Base) | HUD · 장면 위 칸 · 노드 화면 | DB '열 씬'으로 저절로 열린다(끝 `*` = 앞부분이 같은 씬 모두. 테스트 씬도 게임 씬 이름으로 맞으므로 '열 씬'에는 게임 씬 이름만). 상태가 맞지 않으면 화면 코드가 스스로 숨긴다 |
| 창(Window) | 메뉴 · 인벤토리 · 지도 · 편성 | 뒤로(Esc)로 닫힘. 플레이 중 아래의 조작과 함께 쓰는 창은 '아래 입력 막기'를 끈다 |
| 팝업(Popup) | 결과 · 확인 · 상세 | 아래를 막는다 |
| 알림(Toast) | 실패 · 알림 | 기본 화면 |

- 뒷배경(일반 = 장면이 그대로 · 블러 · UI 배경 = 화면 전체를 덮는 면)은 DB › 화면의 '뒷배경' 칸이 깐다. 화면 UXML에 흐림 · 어둡게 막을 직접 넣지 않는다.
- [필수] 장면 위 화면(바탕 층 · '아래 입력 막기'를 끈 화면)의 버튼은 `focusable="false"`. UI Toolkit 런타임은 방향키 · WASD로 포커스를 옮기고 Enter · Space로 포커스된 버튼을 누른다 — 마우스로 누른 HUD 버튼에 포커스가 남으면 이동 키 · 채팅 · 점프가 그 버튼을 누른다. 글 입력 칸(채팅)은 그대로 두고 닫을 때 `Blur()`. 창 · 팝업 층의 버튼은 키보드 · 패드로 고를 수 있게 그대로 둔다.

### 3-8. 월드와 UI를 나누기

- 장면에 놓이는 것(배경 층 · 걷는 캐릭터 · 움직이는 조각)은 월드(2D SpriteRenderer · 3D 모델 프리팹 — `Modules/View-Scenes.md`, 섞어 쓰는 장면은 그 문서 9절). 다이얼로그를 켰으면 장면이 열린 동안 무대가 자기 카메라로 씬 위를 덮는다(`Modules/Dialogue.md`).
- HUD · 글 · 메뉴는 UI Toolkit. 움직이지 않는 카드형 조각(보드 위 유닛 카드)은 UI여도 된다.
- 월드 오브젝트에 붙는 칸(이름 · 체력 막대 · 누름 자리)은 `Tick`에서 `RuntimePanelUtils.CameraTransformWorldToPanel`로 위치를 맞춘다. 월드 쪽은 데이터 id로 발 위치 · 키를 내주는 static 함수 하나로 연다(안에서 `GameView.Find(id)`).
- 월드 오브젝트를 누르는 대신 그 위에 투명한 UI 누름 자리를 두면 레이캐스트 · 충돌체가 필요 없다.

### 3-9. 그림 자리

- 그림 칸은 `background-image` + `-unity-background-scale-mode`(일러 `scale-to-fit`, 카드 · 칸 `scale-and-crop`). USS에 색 상자를 두고 코드가 DB 원본의 그림 칸(`Sprite`)을 넣는다 — 비어 있으면 색 상자 그대로.
- 화면 고정 그림(로비 배경 등)은 반영 스크립트의 `AssetRequests.Sprite`로 임시 그림을 만들고 USS가 그 경로를 바로 쓴다(`url("/Assets/Dev/Art/…")`) — 개발자가 같은 자리에 진짜 그림을 넣으면 바로 바뀐다(`Modules/Testing-Assets.md` 7절).
- 캐릭터가 서는 큰 자리는 DB 원본에 그림이 없어도 비지 않게 USS 기본값으로 임시 그림을 둔다.
- 아이콘 자리는 `KitIcon.Fill(칸, 그림, ID)` — 그림이 없으면 단색 샘플 아이콘. 진짜 아이콘 · 캐릭터 SD · 일러는 개발자가 준 것을 쓴다.
- **참고 그림의 반투명은 보정해 옮긴다.** 그림에서 잰 알파는 감마 값으로 섞은 것이라 Linear 색 공간(Unity 기본)에 그대로 적으면 옅어 보인다.
- 부드러운 그라데이션 그림은 알파에 ±1/255 디더를 섞어 16비트(EXR · Half)로 굽는다 — 어두운 쪽의 계단을 흩뜨린다.

### 3-10. 다이얼로그 화면

- 대화 화면은 보통 화면(`GameScreen`)이다 — 틀 `Templates/Dialogue/`(코드 · UXML · USS, 들이는 법은 `Modules/Dialogue.md` 2절)를 들여 다른 화면처럼 테마 변수 · 키트 클래스로 고친다. 요소 이름(`advance` · `box` · `speaker` · `text` · `bar` · `log-panel` · `choices` …)은 화면 코드가 찾으므로 지킨다.
- 선택지 버튼은 모듈이 `story-ch-*` 클래스로 만든다 — 모양은 USS의 그 클래스로만 고친다. 새 방식 · 버튼 모양은 `Modules/Dialogue-Extend.md` 8절.

---

## 4. 움직임

- 화면(창 · 팝업 · 바탕)이 열리고 닫히는 페이드는 GBible이 저절로 한다(`ScreenMotion.Enter` · `Leave` — `GameScreens.Open` · `Close`).
- 화면 안의 패널이 오는 쪽에서 들어오게 하려면 클래스 `momoi-motion` + 오는 쪽 `--left` · `--right` · `--down`(없으면 아래에서). 열린 화면 안에서 패널 하나를 보이고 숨길 때는 `ScreenMotion.Show(요소, 참거짓)`.
- 시간 · 거리는 라이브러리 값(`ScreenMotion` · 라이브러리 `Screens.uss`)을 그대로 쓴다. 바꾸라는 지시가 있을 때만 바꾼다.
- `translate`로 가운데 맞춘 요소에는 `momoi-motion`을 붙이지 않는다(3-6).
- 씬 전환: 라이브러리에 기본 페이드가 없다(`GameScenes.Transition`을 비우면 바로 연다). 필요하면 프로젝트가 하나 둔다(`Modules/View-Scenes.md`).
- 카드 움직임(뽑기 · 쓰기 · 버리기)은 연출이다(`GameView.Present` · `Play` — `Modules/View-Scenes.md`). 연출은 행동이 끝난 뒤(`SubscribeAfterAction`)에 부른다.
- 칸을 차례로 나타나게 할 때 USS `transition-delay`로 늦추지 않는다(지연 중인 칸이 페이드 없이 바로 뜬다 — Unity 6.6). 칸마다 '나타나기 전' 클래스를 떼는 때를 미룬다(`schedule.Execute(…).StartingIn`).
- USS 곡선에 quad는 없다(`ease-out-quad`는 경고와 함께 무시). 쓸 수 있는 것: ease · ease-in · ease-out · ease-in-out · linear와 sine · cubic · circ · back · elastic · bounce의 in · out · in-out.

---

## 5. UI 키트

### 5-1. 무엇인가 — 값은 바뀐다

- 위치: GBible `Documentation~/AI/Templates/UI/`. 프리팹이 아니라 UI Toolkit의 USS · UXML · 코드 틀이고, 프로젝트에 복사해 쓴다.
- 키트가 주는 것은 **구성 요소의 기능과 구조**(조각을 그리는 패널 · 게이지 · 아이콘 · 버튼 · 메뉴 · 칸)다.
- **키트와 견본에 든 크기 · 자리 · 모양(둥글기 · 모서리 · 선) · 색은 예시 값이다.** 지침이 아니다(글 단계 `kit-t-…`만 예외 — 3-3). 프로젝트와 화면에 맞게 자유롭게 바꾼다 — 색은 `Kit.uss` 맨 위 변수(`--kit-…`), 크기 · 모서리 · 시간은 요소의 속성 · USS 클래스 · 함수 매개변수. 그래서 값은 한곳(변수 · 클래스)에 모아 두고, 값이 바뀌어도 화면 코드가 깨지지 않게 짠다.
- 지금 키트의 기본 생김새(차가운 검정 + 종이 흰색, 매트 · 플랫)는 출발점이다. 개발자가 다른 방향을 말하면 그쪽으로 간다.
- 새 견본은 개발자가 승인한 것만 키트에 더한다.

### 5-2. 설치(단계 2를 시작할 때 한 번)

1. `Kit.uss` → `Assets/MomoiProject/UI/Kit/Kit.uss`. 프로젝트 화면 USS 첫 줄: `@import url("../Kit/Kit.uss");` 프로젝트 색은 `Kit.uss` 맨 위 변수 블록에서 바꾼다(또는 프로젝트 USS에서 같은 이름의 변수를 다시 정한다).
2. `Code/*.cs.txt` 전부 → `Assets/MomoiProject/Code/Client/Kit/<이름>.cs`: `KitPanel`(패널 + 모서리 기하 `KitGeometry`) · `KitOutline` · `KitAccent` · `KitLine`(`KitRule` 나누는 선 · `KitSpark`) · `KitFx`(+ 공통 빛 `KitGlow`) · `KitIcon` · `KitGauge` · `KitColor` · `KitHalo` · `KitFade`. 서로 부르므로 일부만 들이지 않는다. 네임스페이스가 `MomoiProject`가 아니면 UXML의 `MomoiProject.Kit…`도 바꾼다.
3. 테마(`UI/Theme.uss`)의 `--momoi-…` 변수(기본 화면의 색)를 키트 색과 맞춘다(5-5).
4. 글꼴은 화면 준비(`ScreenSetup.Ensure`)가 저절로 넣는다(3-3).

### 5-3. 요소

| 요소 | 쓰는 것 | 메모 |
|---|---|---|
| 글 | `kit-t-display` · `-title` · `-heading` · `-body` · `-small` · `-caption` | 글 단계. 장면 위에 홀로 놓이는 숫자 · 글은 `kit-t-number`(외곽선 · 그림자로 읽히게) |
| 그림자 두른 글 | `<MomoiProject.KitHalo text="1,280" class="kit-t-display" />` · 코드 `new KitHalo(글)` · `.Text` | 판 없이 장면 · 일러 위에 놓이는 글 · 숫자를 짙은 반투명 그림자로 두른다. 크기 · 굵기 · 색 · 정렬은 이 요소의 클래스를 따른다. 그림자 색 `--kit-halo` · 폭 `--halo-spread`(글 크기 비율). 그림자가 글 크기 × 0.08 + 2.2px씩 위아래로 붙으므로, 높이가 정해진 칸의 숫자(Pretendard 숫자 높이 0.728)는 글 크기 ≤ (칸 높이 − 4.4) ÷ 0.888 |
| 패널 | `<MomoiProject.KitPanel shape="Round" pattern="Shards" seed="n" class="kit-pn-dark kit-pn-c12">` | `shape` Square · Round · Chamfer · Pill · `pattern` None · Shards(+ `seed` · `pieces`) · 색 `kit-pn-dark · paper · gray · stone · sand` · 조각 세기 `kit-pn-faint` · 기본 · `kit-pn-max` · 모서리 크기 `kit-pn-c*` · 모서리 고르기 `corners="tr bl"` · 모서리마다 `"tr:24 bl:72"`(뒤에 `r` 둥글게 · `c` 자르기) · 선 `line="Inset · Outer · Double"`. 면 색은 `--panel-fill`(`background-color`를 주지 않는다) |
| 도형 판(패널의 그리는 방법) | KitPanel + USS | 원 `shape="Circle"` · 기울기 `--panel-skew`(px) · 좌우 두 색 `--panel-fill-right` · 선 색을 면의 인접색으로 `--panel-line-auto`(밝기 차) · 겹 선 `--panel-line2` · `--panel-outer` · `--panel-outer2`(각각 `-gap` · `-width`) · 또렷한 그림자 `--panel-shadow` · `-x` · `-y` · 빛 번짐 `--glow: 1`. 견본 `Panels`의 '그리는 방법' 줄 |
| 버튼 | `<ui:Button class="kit-bt kit-bt--pill kit-bt--black" />` | 모양 `--circle · --pill · --square · --cut · --leaf`(뒤 둘은 면 `kit-bt-face` + 글 `kit-bt-text`) · 색 `--white · --sand · --black · --off` · 아웃라인 `--line` · 글자만 `--text` · 작게 `--small` · 판 맥락 `kit-on-paper · kit-on-dark` |
| 가로 메뉴 | 막대 `<MomoiProject.KitPanel shape="Pill" pattern="None" class="kit-menu">` + 고른 칸 `kit-menu-on` 안의 `kit-menu-item` | 다른 방식은 견본 `Menus` |
| 제목 막대 | `<MomoiProject.KitPanel … class="kit-titlebar">` + `kit-titlebar-text` · `-count` | |
| 칸 | `kit-slot`(단순 칸) · `kit-card`(그림 + 이름) · `--on` · `--empty` | |
| 정보 정리 | `kit-info-*`(견본 조각 `InfoBody.uxml`) · 꼬리표 `kit-tag` | |
| 화면 머리 · 목록 | `kit-head-*` · `kit-money-*` · `kit-nav-*` | |
| 틀 | `kit-frame-*`(틀 + 머리 띠 + 안판) | |
| 게이지 | `<MomoiProject.KitGauge kind="Line" value="0.7" class="kit-gauge" />` | 5-6 |
| 그라데이션 판(장식) | `<MomoiProject.KitFade toward="Up" class="kit-fade" />` | 한 색이 한쪽(`toward` Up · Down · Left · Right)으로 옅어지는 판 — HUD 아래 · 패널 뒤 · 글 띠 뒤의 어둠. 그림 파일 없이 그린다. 색 `--fade-color`(알파 = 가장 짙은 곳, 키트 기본 `--kit-shade`) · 옅어지는 구간 `--fade-length`(비율) · 곡선 `--fade-curve` · 옆 변 흐림 `--fade-edge`(px). 자리 · 크기는 화면 USS |
| 인접색 | `KitColor.Adjacent(색, 밝기 차)` | 같은 계열에서 밝기만 조금 다른 색(+ 밝게 · − 어둡게, 0.1 안팎) — 면 위의 선 · 테두리 · 그늘. 채도를 지키고 색상을 조금 돌려 탁해지지 않는다(Oklab). 패널은 `--panel-line-auto`로 바로 쓴다 |
| 빛 번짐(장식) | USS `--glow: 1`(+ `--glow-size` · `--glow-strength`) | KitPanel · KitGauge가 읽는다. 포인트 색(밝거나 채도 있는 색 — `KitGlow.IsPoint`) 부분만 번지고 검정 · 회색 면과 글은 번지지 않는다. 다른 요소에 걸 때는 포인트 색 부분만 그린 층에 `KitGlow.Apply(층, 색, 크기, 세기)` — 필터는 자식까지 번지게 한다 |
| 아이콘 | `<MomoiProject.KitIcon glyph="Close" class="kit-icon" />` | 단색 벡터 — 글 색(`color`)을 따르고 크기는 USS. 샘플 아이콘을 임시로 돌려쓰고, 데이터 칸은 `KitIcon.Fill` |
| 라인 디자인(장식) | `<MomoiProject.KitOutline layer="Front" … class="kit-outline" />` | 패널을 따라 도는 선 · 끝 장식. 지시가 있을 때 |
| 선 포인트(장식) | `<MomoiProject.KitAccent kind="BackBox" class="kit-accent" />` | 지시가 있을 때 |
| 순간 연출(장식) | 연출 층 `<MomoiProject.KitFx class="kit-fx" />`(화면 맨 끝) · 훑는 빛 `<MomoiProject.KitSheen class="kit-sheen" />` | `fx.Reward` · `Reveal` · `Buff` · `NumberPop` · `PopIn` · `Tap` · `Burst` · `Ring` · `Rays` · `Slash` · 자리 `fx.CenterOf(요소)` · `KitGlow` · `KitTween.Run`. 예: `EffectsSample.cs.txt`. 지시가 있을 때, 행동이 끝난 뒤(`SubscribeAfterAction`)에 부른다. 메시는 시계 방향 삼각형만 그려진다 |

### 5-4. 견본(`Samples/`)

- 견본은 키트 요소를 조합한 **예시 화면**이다. 구성 요소를 어떻게 엮는지 볼 때 쓴다. 견본의 배치 · 크기 · 모양을 화면의 정답으로 삼지 않는다 — 화면은 1절 전제와 내용에 맞춰 새로 짠다.
- 견본은 그대로 화면이 되지 않는다. 견본 코드 `*Sample.cs.txt`는 `[BindTo(GameIds.Screen.X)]`를 붙여 쓰는 `GameScreen`이라 화면 항목과 상수가 생긴 뒤에 들인다(3-1). 띄워 볼 때는 `Kit.uss`와 `Samples/Samples.uss`를 함께 붙인다.
- 견본에서 가져올 때: 견본 전용 모양(`sample-…`)은 프로젝트 USS로 옮겨 프로젝트 접두어로 바꾸고, 글은 텍스트 키로 바꾸고, 견본에 든 장식은 지시가 없으면 뺀다.

| 견본 | 무엇 |
|---|---|
| `PopupPlain.uxml` | 장면이 그대로 보이는 뒷배경 앞의 작은 팝업 |
| `NoticeBlur.uxml` | 블러 앞 알림 |
| `SplitScreen.uxml` | UI 배경 위 나눈 화면 — 목록 \| 칸 판 \| 상세 |
| `InfoBody.uxml` | 정보 정리 조각(다른 화면에 `<ui:Template>`) |
| `Panels.uxml` · `Buttons.uxml` · `Menus.uxml` | 패널 · 버튼 · 가로 메뉴의 변형들 |
| `Gauges.uxml` + `GaugesSample.cs.txt` · `GaugeHit.uxml` + `GaugeHitSample.cs.txt` | 게이지의 종류와 증감 · 타격 |
| `LinePoints.uxml` · `ElementSpec.uxml` · `VariantSet.uxml` · `Effects.uxml` + `EffectsSample.cs.txt` | 장식 — 선 포인트 · 라인 디자인 · 변칙 모양 · 순간 연출 |

### 5-5. 테마 — 기본 화면의 색 맞추기

GBible 기본 화면(고르기 · 확인 · 설정 · 세이브 슬롯 · 일시정지 · 알림)의 모양은 라이브러리 `Screens.uss`에 있다. 그 파일은 고치지 않고 테마(`Assets/MomoiProject/UI/Theme.uss`)에서 변수와 클래스를 덮는다(`Modules/UI-Screens.md` 1절).

- 테마 변수(기본값은 라이브러리 `Screens.uss`의 `:root`):
  - 글 · 판 · 버튼: `--momoi-text` · `--momoi-dim` · `--momoi-panel` · `--momoi-panel-text` · `--momoi-button` · `--momoi-button-hover` · `--momoi-button-text` · `--momoi-accent` · `--momoi-accent-text` · `--momoi-radius` · `--momoi-font-size`
  - 뒷배경 · 틀: `--momoi-backdrop`(블러의 옅은 어둡게) · `--momoi-ui-backdrop`(UI 배경 색) · `--momoi-ui-text` · `--momoi-line-on-dark` · `--momoi-accent-line`
  - 면 색: `--momoi-paper`(· `-text` · `-dim`) · `--momoi-folder`(· `-text`) · `--momoi-cover`(· `-text`) · `--momoi-stone`(· `-text`) · `--momoi-colorpaper`(· `-text`)
  - 상태 · 등급: `--momoi-good` · `-info` · `-warn` · `-danger` · `-danger-face` · `--momoi-rarity-1`~`4`
- 키트로 짠 프로젝트 화면의 색은 키트 변수(`--kit-…`)에서 바꾸고, 테마의 `--momoi-…`를 그 색에 맞춘다.

```css
/* Assets/MomoiProject/UI/Theme.uss — 값은 예시 */
:root {
    --momoi-cover: rgb(30, 32, 38);
    --momoi-paper: rgb(246, 245, 242);
    --momoi-panel: rgb(246, 245, 242);
    --momoi-accent: rgb(190, 176, 150);
}
```

- 기본 화면의 클래스(테마에서만 덮는다): `.momoi-panel` · `.momoi-title` · `.momoi-hint` · `.momoi-section` · `.momoi-message` · `.momoi-row` · `.momoi-button`(`--primary` · `--line` · `--light`) · `.momoi-options` · `.momoi-option`(`--selected` · `__desc`) · `.momoi-setting` · `.momoi-value` · `.momoi-toast` · `.momoi-backdrop`(`--plain` · `--blur` · `--ui`). 화면마다 판에 `.momoi-choice` · `.momoi-confirm` · `.momoi-settings` · `.momoi-slots` · `.momoi-pause`가 붙는다.
- 나눈 화면(설정 · 세이브 슬롯 — `ScreenUi.Split`)의 클래스: `.momoi-split`(뿌리) · `-head` · `-home` · `-title` · `-close` · `-nav` · `.momoi-nav-item`(`--on` · `--current`) · `-dot` · `-text` · `-sub` · `.momoi-split-frame` · `-frame-head` · `-mark` · `-frame-title` · `-rule` · `-count` · `-inner` · `-foot` · `.momoi-slot-summary` · `.momoi-slot-fact`(`-name` · `-value`).
- 프로젝트 화면에서 같은 나눈 짜임이 필요하면 `ScreenUi.Split` · `NavItem`을 써도 된다.

### 5-6. 게이지 — `KitGauge`

0~1을 채우는 것(체력 · 마나 · 경험치 · 로딩 · 버프 지속)은 `KitGauge` 하나로 만든다. 모양 · 색 · 시간은 속성으로 고른다(견본 `Gauges` · `GaugeHit`).

- 속성: `kind`(Line 직선 · Orb 원형 패널 · Ring 원 테두리 · Units 도형 나열) · `shape`(Rect · Slant · Diamond) · `frame`(Flush · Inset) · `value` · `color` · `end-color` · `track-color` · `loss-color` · `gain-color` · `segments` · `units` · `from-right` · `text` · `gradient`(Along · ByValue) + `stops` · `glow` · `radius` · `inset`.
- 색은 프로젝트 USS 클래스에서 `--gauge-fill: var(--kit-…)`로 준다. UXML 속성 `color` · `end-color` · `track-color`는 USS 변수를 읽지 못하므로 값을 적는다.
- 증감(메인 뒤에 뒷 게이지 하나):
  - 깎일 때: 메인이 먼저 깎이고 뒷 게이지가 따라 준다(`Drop` → `Follow`).
  - 찰 때: 뒷 게이지가 먼저 떠 있다가 메인이 찬다(`Raise` → `FillUp`). 뒷 게이지만 미리 띄울 수 있다(`Raise(값, fill: false)` → `FillUp()`).
  - `Set(값)`은 늘면 Raise, 줄면 Drop을 저절로 잇는다.
  - 타격 `Hit`: 깎임 · 번쩍 · 흔들림 · 따라 줆을 한 번에(`hit-cut` · `hit-flash` · `hit-shake` · `hit-shake-seconds` · `follow-delay` · `follow-seconds`). 연타면 뒷 게이지는 첫 타 자리에 남았다가 마지막 타 뒤에 한꺼번에 준다.
- 잃을 몫 미리보기 `Preview(-양)`(0이면 지움) · 글 `Text` · 자리 `PointOf(값)` · 끝 변 `EdgeOf` · 통째 그라데이션 `Gradient`. 예: `GaugesSample.cs.txt`.

---

## 6. 보내기 전 확인

디자인

- [ ] 1절 전제를 다시 본다 — 무엇이 가장 중요한지 한눈에 보이나 · 비워 둘 곳을 비웠나 · 한 화면에 너무 많이 넣지 않았나 · 없어도 되는 패널이 없나 · 장면이나 일러 위의 UI가 읽히나.
- [ ] 받은 설명 · 참고 그림대로인가. 장식은 지시받은 것만 있나.

문법

- [ ] 글은 모두 텍스트 키, 코드가 쓰는 Label에 `binding-path` 없음(3-3)
- [ ] UXML 주석에 `--` 없음 · 쓰는 클래스가 모두 USS에 있음 · 값은 변수 · 클래스 한곳에(3-2)
- [ ] 창은 `전체 + 가운데` 감싸개 안 · 덮는 요소는 `picking-mode="Ignore"`(3-6) · 장면 위 버튼은 `focusable="false"`(3-7)
- [ ] 따라가는 칸은 `Tick`(3-8) · 목록 칸의 절대 위치는 TemplateContainer에(3-5)
- [ ] `GameIds.Screen` 상수는 새로 읽기 뒤에(3-1)
- [ ] 플레이 둘러보기가 오류 없이 끝났고 찍은 그림을 모두 봄(2-3)
