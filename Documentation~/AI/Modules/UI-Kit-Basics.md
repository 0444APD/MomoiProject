# UI 키트 — 글 · 버튼 · 메뉴 · 줄 · 칸 · 바탕

거의 모든 화면이 쓰는 요소다. **굵은 것**이 기본값이다. 색은 `--kit-…` 역할 변수만 쓴다(이름 모음과 바꾸는 법은 `Modules/UI-Kit.md` 3절 — 색을 새로 줄 때만 읽는다). USS 속성(`--…`)은 프로젝트 USS의 클래스에 적는다(UXML의 `style`에 적지 않는다 — `Modules/UI-Design.md` 3절).

## 1. 글

판 위의 글은 `<ui:Label class="kit-t-body" />`, 장면 위의 글은 `<MomoiProject.KitHalo text="1,280" class="kit-t-heading" />`(코드 `new KitHalo(글)` · `.Text` · 텍스트 키는 `binding-path="@키"`).

| 속성 | 선택지 | 쓰는 것 |
|---|---|---|
| 진하기 | **본문 색** · 흐리게 · 좋음 · 나쁨 | `kit-dim` · `kit-good` · `kit-bad` |
| 그림자 | 판 위 **없음** · 장면 위 **얇게** · 두껍게 | `KitHalo`의 `shadow="Thin · Thick · None"` · 색 `--kit-halo` |
| 빛 | **없음** · 빛 번짐 | 테두리는 `KitGlow`를 비워서 넣고, 모양은 감싼다(`Modules/UI-Kit-Shape.md` 4절) |

글 자체에 외곽선 · `text-shadow`를 주지 않는다 — 외곽선은 글자 안쪽을 깎고 `text-shadow`는 거의 보이지 않는다. `KitHalo`는 글 하나마다 필터를 따로 그리므로 여러 줄 묶음은 판이나 그라데이션 위에 둔다.

**글 단계 — 그대로 쓴다.** 글 크기를 화면마다 새로 짓지 않고 여기서 고른다. 개발자가 바꾸라고 할 때만 바꾼다.

| 단계 | 키트 클래스 | 크기 · 속성 | 쓰임 |
|---|---|---|---|
| 큰 제목 | `kit-t-display` | 44 굵게 | 화면 이름 |
| 제목 | `kit-t-title` | 28 굵게 | 팝업 · 패널 이름 |
| 소제목 | `kit-t-heading` | 20 굵게 | 구역 이름 |
| **본문** | `kit-t-body` | 16 | 기본 글 |
| 작은 글 | `kit-t-small` | 14 | 부제 · 메타 |
| 꼬리표 | `kit-t-caption` | 12 굵게 · 자간 2 | 분류 줄 · 구역 꼬리표 |

- 가장 작은 글은 12다. 타이틀 로고처럼 그림 구실을 하는 글은 이 표 밖이다.
- 장면 위에 놓이는 글은 `KitHalo`를 글 단계 클래스와 함께 쓴다. 기본은 얇게, 밝고 복잡한 장면 · 일러 위라 더 짙게 둘러야 하면 두껍게.
- 버튼 · 고르기 · 줄 · 꼬리표의 글 크기는 키트 요소가 글 단계에서 이미 골라 두었다.

## 2. 버튼

`<ui:Button class="kit-bt" />`. 끔은 `SetEnabled(false)`(클래스로 끄지 않는다).

| 속성 | 선택지 | 쓰는 것 |
|---|---|---|
| 역할 | 주 행동 · **보조** · 글자만 · 위험 | `--primary` · (없음) · `--quiet` · `--danger` |
| 크기 | 32 · **40** · 48 | `--small` · (없음) · `--large` |
| 내용 | **글** · 아이콘만 · 아이콘 + 글 | `--icon` · 안에 `KitIcon`(5절) |
| 모양 | **라운딩**(크기 `--kit-radius`) · 깎음 · 알약 · 평행사변형 · 선 | 라운딩 밖이면 버튼에 `kit-bt--shape`를 붙이고 `text`를 비운 뒤 안에 `<MomoiProject.KitPanel shape="Chamfer" class="kit-bt-shape" />` → 글 `<ui:Label />`. 선은 그 패널 안에 `KitLine`(`Modules/UI-Kit-Shape.md`) |

## 3. 메뉴

`kit-tabs` 안의 `<ui:Button class="kit-tab" />`, 고른 것 `kit-tab--on`. 판 없는 바탕에 놓고, 고른 것을 아래 가운데 하나로 나타낸다.

| 속성 | 선택지 | 쓰는 것 |
|---|---|---|
| 고른 표시 | **아래 줄** · 위 줄 · 아래 점 · 위 점 · 글 굵기와 색만 · 알약 | (없음) · `--line-top` · `--dot` · `--dot-top` · `--plain` · `--pill`(모두 `kit-tabs`에) |
| 방향 | **가로** · 세로 | `kit-tabs--vertical` |
| 너비 | 칸마다 글에 맞게(영역 밖의 메뉴) · 아래 요소 묶음에 맞춰 똑같이 나눔(영역 안의 메뉴) | (없음) · `kit-tabs--fill` |
| 장면 위 | 글에 그림자 | 탭의 `text`를 비우고 안에 `KitHalo` |

점은 탭 안의 `<ui:VisualElement class="kit-tab-dot" />`이고, 그때 글은 위 점이면 `<ui:Label class="kit-tab-text" />`로 넣는다. 누르는 칸은 글보다 넉넉하다(좌우 16px · 높이 40px, 줄은 칸 너비만큼).

## 4. 테마와 바탕

밝음과 짙음 둘이고, 뿌리 하나로 바뀐다. 요소에 색을 따로 주지 않는다.

| 속성 | 선택지 | 쓰는 것 |
|---|---|---|
| 테마 | **밝음** · 짙음 | (없음) · 묶음의 뿌리에 `kit-dark` |
| 화면 바탕 | **흰 바탕 + 옅은 조각 무늬**(명도 차이 `--kit-bg-shard`) · 그림 · 장면 그대로 | `<MomoiProject.KitPanel shape="Square" class="kit-fill kit-bg">` |
| 색 | 역할 변수를 바꾼다 | `Modules/UI-Kit.md` 3절 |

**판** — 두기 전에 `Modules/UI-Design.md` 1-5를 넘는지 본다(인게임 · 일러 바로 앞에만). 보통 요소에 `kit-surface`(라운딩 · 모서리 크기 `--kit-radius-large`). 면은 **판** · `--sunken` 움푹 · `--inverse` 짙은 판 · `--scene` 반투명 판(장면 위) · 없음. 짙은 판과 반투명 판 안에서는 글 · 버튼 색이 저절로 바뀐다. 모서리를 다르게 하거나 다른 모양이면 `Modules/UI-Kit-Shape.md` 1절.

## 5. 줄 · 칸 · 그 밖

| 요소 | 쓰는 것 |
|---|---|
| 줄(목록 · 설정 · 스탯) | `kit-row`(좌우 안여백 12) 안에 이름 `kit-row-main`(왼쪽) · 값 `kit-row-side`(오른쪽). 선 `--line` · 누름 `--button` · 고름 `--on` |
| 칸(목록이 아닌 정사각형 자리 — 핫키 등) | `kit-slot`(`--small` 56 · **80** · `--large` 112) 안에 `kit-slot-art` · `kit-slot-count`. `--button` · `--on` · `--empty` · `--off` |
| 꼬리표 | `kit-tag` + `--accent` · `--good` · `--warn` · `--bad` · `--info`. 어두운 배경에서 눈에 띄어야 하는 것(새 것 · 받을 것)은 꼬리표를 `<MomoiProject.KitGlow class="kit-glow kit-glow--own">`로 감싼다 — 꼬리표의 색으로 빛난다 |
| 입력 칸 | `<ui:TextField class="kit-field" />` |
| 나누는 선 | `kit-divider`(세로는 `--vertical`) |
| 아이콘 | `<MomoiProject.KitIcon glyph="Close" class="kit-icon" />` — 글 색을 따르는 임시 아이콘. glyph: Close · Back · Home · Menu · Settings · Map · Bag · Pause · Play · Star · Shield · Sword · Heart · Coin · Gem · Plus · Check · Refresh · Info · Help · Card. DB 항목의 그림이 들어갈 칸은 `KitIcon.Fill`(`Modules/UI-List.md` 3절) |
| 툴팁 | 키트에 없다. Unity의 `tooltip` 속성은 게임 화면에 뜨지 않으므로, 마우스를 올리면(`PointerEnterEvent`) 띄우는 프로젝트 요소로 만든다 |
| 배치 도움 | 부모 전체를 덮기 `kit-fill` · 전체 + 가운데 `kit-center` · 가로 줄 `kit-h` · 늘이기 `kit-grow` · 줄바꿈 `kit-wrap` |
