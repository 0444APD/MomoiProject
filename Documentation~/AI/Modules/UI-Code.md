# UI 코드 — UXML · USS · 화면 코드 · 움직임

화면 파일을 쓰거나 고칠 때 읽는다. 어기면 깨지는 것([필수])은 `Modules/UI-Design.md` 3절에 모아 두었다. 열기 · 닫기 · 층 · 값 잇기의 API는 `Modules/UI-Screens.md`.

## 1. 화면 하나

- 화면 = `Assets/MomoiProject/UI/Screens/<이름>.uxml` + 공통 USS + DB › 화면 항목(층 · 뒤로로 닫기 · 열 씬 · 뒷배경 — 반영 스크립트) + 필요하면 `Code/Client/Screens/<이름>Screen.cs`(`[BindTo(GameIds.Screen.X)] : GameScreen`).
- 기준 해상도는 1920×1080(패널 설정)이다.

## 2. 파일과 이름

| 무엇 | 규칙 |
|---|---|
| USS | 테마 `UI/Theme.uss` = 화면 시스템의 공통 바탕(뒷배경 색 · 기본 글자) · 겹침 층 요소만. 키트 `UI/Kit/Kit.uss`. 프로젝트 화면 모양은 `UI/Screens/<프로젝트>.uss` 한 파일(첫 줄에서 키트 `@import`, 화면마다 절로 나눔)을 모든 화면 항목에 붙인다 |
| 겹침 층 예외 | 겹침 층(`GameScreens.Overlay`)의 요소(피해 숫자 · 씬 전환 막)는 화면 트리 밖이라 화면 항목의 USS가 닿지 않고 라이브러리 기본 + 테마 USS만 닿는다. 그 요소의 클래스는 테마에 둔다. 키트 모양(`KitHalo`의 `kit-halo-*` 등)을 쓰면 그 클래스와 변수도 같은 이름으로 테마에 옮겨 적는다 |
| 목록 칸 | `UI/Items/<이름>Item.uxml`(또는 `<이름>.uxml`). 쓰는 화면 UXML에 `<ui:Template>`으로, 또는 DB › 화면의 '목록 칸 UXML' 칸(`Item()`은 둘 다 찾는다) |
| 클래스 | 키트는 `kit-`, 프로젝트는 접두어 2~3자(`br-`) + 블록(`br-card`) · 부분(`br-card-title`) · 상태(`br-card--picked`) |
| 요소 이름(`name`) | 코드가 찾는 것만, kebab-case. 모양은 클래스로 준다 — `#이름` 선택자 · 인라인 `style`은 피한다(값을 한곳에서 바꿀 수 있게) |
| 값 | 색은 키트 역할 변수(`--kit-…` — `Modules/UI-Kit.md` 3절)로만 쓴다. 프로젝트에 새 역할이 필요하면 프로젝트 USS 맨 위에 변수로 더한다 |
| `momoi-*` | 라이브러리 클래스. 프로젝트 USS에서 다시 정의하지 않는다(덮어쓰기는 테마에서만) |
| 쓰는 클래스 | UXML · 코드가 쓰는 클래스는 키트 · 프로젝트 USS 어딘가에 있어야 한다(없으면 그 칸은 모양 없이 왼쪽 위에 쌓인다). USS를 고칠 때 옛 클래스를 지웠는지 본다 |

## 3. 글을 넣는 법

- 화면 글은 텍스트 키로만: 고정 글은 UXML `binding-path="@키"`, 값이 든 글은 코드 `Texts.Get`, DB 항목 이름은 `Texts.NameOf(id)`. 문법은 `Modules/Text.md`.
- 값을 보이기만 하는 칸은 `binding-path="run:경로"`. 계산 · 조건이 들어갈 때만 코드.
- 글꼴은 GBible 기본(Pretendard — Regular · SemiBold · Bold)을 쓴다. 글꼴을 따로 묻거나 받지 않는다. 개발자가 바꾼다고 할 때만 `FontSetup.Replace`(`Modules/UI-Screens.md` 9절).

## 4. 화면 코드

| 자리 | 하는 일 |
|---|---|
| `OnOpen` | 버튼 잇기(`OnClick(이름, () => 행동)`) · 목록 만들기(`List<T>`) · 코드로 만드는 칸(격자 · 지도 노드) |
| `Draw` | 데이터에 따라 바뀌는 것(`Watch` 키가 바뀌면 프레임 끝에 한 번). 가볍게 |
| `Tick` | 시간에 따라 흐르는 것 — 타이머 · 게이지 · 진행 막대 · 월드 오브젝트를 따라가는 칸의 위치 |

- 상태 변경은 행동으로만(`OnClick` · `GameScreens.Do` — Busy · 실패 알림이 따라온다). 다른 화면은 `GameScreens.Open(id, 값)`.
- 화면에만 있는 고르기 상태(카드를 골라 대상을 기다리는 중)는 `Code/Client`의 작은 static 도우미에 둔다. 규칙 데이터가 아니다.
- `Watch`에 없는 것(고른 칸 · 탭 · 방 · 다른 시스템의 이벤트)이 바뀌었으면 그 자리에서 `Draw()`를 직접 부른다. 가짜 키를 걸거나 `Tick`에서 글을 견주지 않는다. 시스템의 이벤트는 `OnOpen`에서 잇고 `Own`에 맡긴다.
- 되풀이되는 줄 · 칸은 코드로 요소를 짜지 않는다. 모양은 `UI/Items/`의 UXML에 두고(`KitRow` · `KitFrame` · `KitTabs`) 코드는 값만 넣는다(`List<T>`).
- 코드로 칠하는 둥근 불투명 면(Painter2D `Fill` — 점으로 이은 호 · `ArcTo` 모두)은 둥근 모서리 둘레를 매끄럽게 칠하지 못해 모서리 옆이 0.5px 남짓 튀어나와 보인다. 반지름만큼 안으로 들인 뾰족한 면을 칠하고, 그 둘레를 굵기 2×반지름 · 둥근 이음(`lineJoin = LineJoin.Round`)의 선으로 덧그린다.

## 5. 배치의 토대

- GameScreens는 모든 화면 트리를 화면 전체(왼쪽 위 기준 절대 위치)로 깐다. 그래서 창은 `전체 + 가운데` 감싸개 안에 둔다(`<VisualElement class="kit-center">` → 창). 감싸개 없이 두면 왼쪽 위에 붙는다.
- 화면을 덮는 감싸개 · 꾸밈 요소는 `picking-mode="Ignore"` — 아래(다른 화면 · 월드)를 누를 수 있게.
- 가운데 맞춤을 `left: 50%` + `translate: -50% 0`으로 했고 그 요소에 `translate` 전환(등장 움직임)이 있으면, 대신 margin으로 맞춘다(움직임이 translate를 덮는다).

## 6. 층과 뒷배경

화면이 바뀔 때는 맨 위의 층만 바꾼다(쌓기 · 층 바꾸기 · 함께 깔 배경 — `Modules/UI-Screens.md` 3-1).

| 층 | 무엇 | 메모 |
|---|---|---|
| 바탕(Base) | HUD · 장면 위 칸 · 노드 화면 · 함께 깔 배경 | DB '열 씬'으로 저절로 열린다(`Modules/UI-Screens.md` 3절). 상태가 맞지 않으면 화면 코드가 스스로 숨긴다 |
| 창(Window) | 메뉴 · 인벤토리 · 지도 · 편성 | 뒤로(Esc)로 닫힘. 플레이 중 아래의 조작과 함께 쓰는 창은 '아래 입력 막기'를 끈다 |
| 팝업(Popup) | 결과 · 확인 · 상세 | 아래를 막는다 |
| 알림(Toast) | 실패 · 알림 | 늘 열어 두고 글이 올 때만 줄을 보인다 |

- 뒷배경(일반 = 장면이 그대로 · 블러 · UI 배경 = 화면 전체를 덮는 면)은 DB › 화면의 '뒷배경' 칸이 깐다. 화면 UXML에 흐림 · 어둡게 막을 직접 넣지 않는다(붓터치로 흐리는 창과 그림 위의 블러는 `KitBlur`로 넣는다 — `Modules/UI-Kit-Backdrop.md` 1절).

## 7. 움직임

- 화면(창 · 팝업 · 바탕)이 열리고 닫히는 페이드는 GBible이 저절로 한다(`ScreenMotion.Enter` · `Leave` — `GameScreens.Open` · `Close`).
- 화면 안의 패널이 오는 쪽에서 들어오게 하려면 클래스 `momoi-motion` + 오는 쪽 `--left` · `--right` · `--down`(없으면 아래에서). 열린 화면 안에서 패널 하나를 보이고 숨길 때는 `ScreenMotion.Show(요소, 참거짓)`. 처음에 숨겨 둘 패널은 USS에 `display: none`을 적어 둔다(`Show`가 되살린다).
- `translate`로 가운데 맞춘 요소에는 `momoi-motion`을 붙이지 않는다(5절).
- 시간 · 거리는 라이브러리 값(`ScreenMotion` · 라이브러리 `Screens.uss`)을 그대로 쓴다. 바꾸라는 지시가 있을 때만 바꾼다.
- 씬 전환: 라이브러리에 기본 페이드가 없다(`GameScenes.Transition`을 비우면 바로 연다). 필요하면 프로젝트가 하나 둔다(`Modules/View-Scenes.md`).
- 카드 움직임(뽑기 · 쓰기 · 버리기)은 연출이다(`GameView.Present` · `Play` — `Modules/View-Scenes.md`). 연출은 행동이 끝난 뒤(`SubscribeAfterAction`)에 부른다.
- 칸을 차례로 나타나게 할 때 USS `transition-delay`로 늦추지 않는다(지연 중인 칸이 페이드 없이 바로 뜬다 — Unity 6.6). 칸마다 '나타나기 전' 클래스를 떼는 때를 미룬다(`schedule.Execute(…).StartingIn`).
- USS 곡선에 quad는 없다(`ease-out-quad`는 경고와 함께 무시). 쓸 수 있는 것: ease · ease-in · ease-out · ease-in-out · linear와 sine · cubic · circ · back · elastic · bounce의 in · out · in-out.
