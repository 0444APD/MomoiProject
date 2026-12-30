# UI 키트 — 글 · 버튼 · 메뉴 · 줄 · 칸 · 바탕

거의 모든 화면이 쓰는 요소다. **굵은 것**이 기본값이다. 색은 `--kit-…` 역할 변수만 쓴다(이름 모음과 바꾸는 법은 `Modules/UI-Kit.md` 3절 — 색을 새로 줄 때만 읽는다). USS 속성(`--…`)은 프로젝트 USS의 클래스에 적는다(UXML의 `style`에 적지 않는다 — `Modules/UI-Design.md` 3절).

## 1. 글

판 위의 글은 `<ui:Label class="kit-t-body" />`, 장면 위의 글은 `<MomoiProject.KitHalo text="1,280" class="kit-t-heading" />`(코드 `new KitHalo(글)` · `.Text` · 텍스트 키는 `binding-path="@키"`).

| 속성 | 선택지 | 쓰는 것 |
|---|---|---|
| 진하기 | **본문 색** · 흐리게 · 좋음 · 나쁨 | `kit-dim` · `kit-good` · `kit-bad` |
| 그림자 | 판 위 **없음** · 장면 위 **얇게** · 두껍게 | `KitHalo`의 `shadow="Thin · Thick · None"` · 색 `--kit-halo` · 퍼지는 폭 `--halo-spread`(글 크기의 비율, **0.08**) |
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
| 면 | **있음** · 없음(올려도 면이 생기지 않는다 — 장면 · 일러 위의 뒤로 가기 · 설정) | (없음) · `--bare`. 아이콘에 `kit-icon--shadow`, 글은 `KitHalo` |
| 내용 | **글** · 아이콘만 · 아이콘 + 글 · 이름과 오른쪽 표시(꼬리표 · 값) · 그림 카드(그림 + 이름 + 설명) | `--icon` · `--row` · `--card`. 글 하나가 아니면 버튼의 `text`를 비우고 안에 넣는다(아래) |
| 올렸을 때 | **면이 밝아짐** · 옆으로 밀림 · 떠오름 · 돌기 · 커짐 · 글 뒤로 면이 펼쳐짐 | (없음) · `--move-left` · `--move-right` · `--move-up` · `--move-turn` · `--move-grow` · `--move-wipe` |
| 모양 | **라운딩**(크기 `--kit-radius`) · 깎음 · 알약 · 평행사변형 · 선 | 라운딩 밖이면 버튼에 `kit-bt--shape`를 붙이고 `text`를 비운 뒤 안에 `<MomoiProject.KitPanel shape="Chamfer" class="kit-bt-shape" />` → 글 `<ui:Label />`. 선은 그 패널 안에 `KitLine`(`Modules/UI-Kit-Shape.md`) |

속성은 서로 섞어 쓴다. 움직이는 것은 버튼이 아니라 **안의 `kit-bt-in`**이다 — 누르는 자리가 함께 움직이면 가장자리에서 떨린다. 움직임은 마우스를 올렸을 때와 키보드 · 패드로 골랐을 때가 같다.

```xml
<ui:Button class="kit-bt kit-bt--icon kit-bt--bare kit-bt--move-left"><MomoiProject.KitIcon glyph="Back" class="kit-icon kit-icon--shadow kit-bt-in" /></ui:Button>
<ui:Button class="kit-bt kit-bt--row"><ui:Label class="kit-bt-name" /><ui:Label class="kit-tag kit-tag--accent" /></ui:Button>
<ui:Button class="kit-bt kit-bt--bare kit-bt--row kit-bt--move-wipe kit-bt--move-right"><ui:VisualElement class="kit-bt-wipe" /><ui:Label class="kit-bt-name kit-bt-in" /></ui:Button>
<ui:Button class="kit-bt kit-bt--card kit-bt--move-up"><ui:VisualElement class="kit-bt-in"> 그림 · 이름 · 설명 </ui:VisualElement></ui:Button>
```

## 3. 메뉴

`KitTabs` — 하나를 고르는 것 전부(메뉴 · 탭 · 켜기와 끄기 · 선택지). 판 없는 바탕에 놓는다.

| 속성 | 선택지 | 쓰는 것 |
|---|---|---|
| 고른 것 | 안에 넣은 버튼의 `name` | `value` |
| 고른 표시 | **아래 줄** · 위 줄 · 아래 점 · 위 점 · 글 굵기와 색만 · 알약 | `mark="Line · LineTop · Dot · DotTop · Plain · Pill"` |
| 방향 | **가로** · 세로 | `vertical` |
| 너비 | **칸마다 글에 맞게**(영역 밖의 메뉴) · 아래 요소 묶음에 맞춰 똑같이 나눔(영역 안의 메뉴) | `fill` |
| 장면 위 글의 그림자 | **없음** · 얇게 · 두껍게 | `text-shadow="None · Thin · Thick"` |

```xml
<MomoiProject.KitTabs name="menu" value="skill"><ui:Button name="skill" binding-path="@ui.skill" /><ui:Button name="item" binding-path="@ui.item" /></MomoiProject.KitTabs>
```
```csharp
var menu = Q<KitTabs>("menu");
menu.Changed += value => { … };                                  // 플레이어가 바꿨을 때만 온다
menu.Set(GameSettings.ChoicesOf(id)); menu.value = GameSettings.Choice(id);   // 고를 것이 데이터면 코드로((값, 글) 목록)
menu.Tab("item").SetEnabled(false);
```

- 누르는 칸은 글보다 넉넉하다(좌우 16px · 높이 40px, 줄은 칸 너비만큼). 바꾸려면 USS `kit-tabs` · `kit-tab` · `kit-tab--on` · `kit-tab-dot`.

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
| 줄(목록 · 설정 · 스탯 · 저장 칸) | `KitRow` — 7절 |
| 칸(목록이 아닌 정사각형 자리 — 스킬 · 핫키 · 장비 · 인벤토리) | `KitSlot` — 8절 |
| 꼬리표 | `kit-tag` + `--accent` · `--good` · `--warn` · `--bad` · `--info`. 어두운 배경에서 눈에 띄어야 하는 것(새 것 · 받을 것)은 꼬리표를 `<MomoiProject.KitGlow class="kit-glow kit-glow--own">`로 감싼다 — 꼬리표의 색으로 빛난다 |
| 입력 칸 | `<ui:TextField class="kit-field" />` |
| 나누는 선 | `kit-divider`(세로는 `--vertical`) |
| 아이콘 | `<MomoiProject.KitIcon glyph="Close" class="kit-icon" />` — 글 색을 따르는 임시 아이콘. glyph: Close · Back · Home · Menu · Settings · Map · Bag · Pause · Play · Star · Shield · Sword · Heart · Coin · Gem · Plus · Check · Refresh · Info · Help · Card · Lock. DB 항목의 그림이 들어갈 칸은 `KitIcon.Fill`(`Modules/UI-List.md` 3절) |
| 툴팁 | `KitTip.On(요소, () => (이름, 설명))` — 6절. Unity의 `tooltip` 속성은 게임 화면에 뜨지 않는다 |
| 배치 도움 | 부모 전체를 덮기 `kit-fill` · 전체 + 가운데 `kit-center` · 가로 줄 `kit-h` · 늘이기 `kit-grow` · 줄바꿈 `kit-wrap` |

## 6. 툴팁

마우스를 올린 요소 곁에 이름과 설명이 뜬다. 무엇을 툴팁으로 뺄지는 `Modules/UI-Design.md` 1-4.

| 속성 | 선택지 | 쓰는 것 |
|---|---|---|
| 자리 | **요소 옆**(넘치면 반대쪽) · 마우스를 따라감(칸이 촘촘한 인벤토리) | (없음) · `follow: true` |
| 내용 | **이름 + 설명** · 이름과 값의 줄(스탯) · 그 밖의 요소 | `() => (이름, 설명)` · 채우는 함수의 `Title` · `Text` · `Row(이름, 값)` · `Add(요소)` |

```csharp
KitTip.On(cell, () => (Texts.NameOf(id), Texts.Get(id + ".desc")));
KitTip.On(cell, tip => { if (slot.IsEmpty) return; tip.Title(Texts.NameOf(slot.item)); tip.Row(Texts.Get("stat.weight"), weight); }, follow: true);   // 채운 것이 없으면 뜨지 않는다
```

- 글은 뜰 때마다 새로 읽는다. 목록 칸에는 만들 때(`OnCreate`) 한 번만 잇고, 함수 안에서 지금 값을 읽는다.
- 떠 있는 동안 값이 바뀌면 `KitTip.Refresh(요소)`. 끄기 `KitTip.Off(요소)`. 찍어 볼 때처럼 마우스 없이 띄우기 `KitTip.Show(요소)`.
- 손에 든 것이 있거나 끌고 있을 때는 채우지 않아 뜨지 않게 한다.

## 7. 줄

`<MomoiProject.KitRow text="…" side="…" line="true" />`. 이름은 왼쪽, 값은 오른쪽에 두는 것 전부. 비운 부분은 자리도 차지하지 않는다.

| 속성 | 선택지 | 쓰는 것 |
|---|---|---|
| 왼쪽 | 이름 · 이름 옆 꼬리표 · 이름 아래 작은 글 | `text`(`binding-path`) · `tag` · `note` |
| 맨 왼쪽 그림 | **없음** · 그림 · ID로 고른 샘플 아이콘 | `picture` · `key` |
| 오른쪽 | 값 · 값 아래 작은 글 · 조절하는 요소(슬라이더 · `KitTabs` · 버튼) | `side` · `side-note` · 안에 넣는다 |
| 나누는 선 | **없음** · 아래 선 | `line` |
| 상태 | 누름 · 고름 · 끔 | `button`(`row.clicked`) · `on` · `SetEnabled(false)` |
| 부분마다의 글 단계 · 색 | 클래스를 더한다 | `main-class="kit-t-heading"` · `tag-class="kit-tag--accent"` · `note-class` · `side-class` · `side-note-class` |
| 크기 · 여백 | USS | `kit-row`(높이 40 · 좌우 안여백 12) · `-art` · `-body` · `-head` · `-main` · `-tag` · `-note` · `-content` · `-end` · `-side` · `-side-note` |

```xml
<MomoiProject.KitRow name="row" line="true" binding-path="@settings.volume"><ui:Slider name="slider" fill="true" class="kit-slider" /></MomoiProject.KitRow>
```

코드에서는 속성이 곧 이름이고(`row.side = "12"`), 부분을 꺼내려면 `row.Main` · `Tag` · `Note` · `Side` · `SideNote` · `Art`.

## 8. 칸

`<MomoiProject.KitSlot key="…" hotkey="Q" button="true" />`. 자리가 정해진 정사각형 칸 전부 — 스킬 · 핫키 · 장비 · 인벤토리가 따로 있지 않고 켠 속성이 다를 뿐이다. 아이템 · 캐릭터를 늘어놓는 목록은 `KitFrame`(`Modules/UI-List.md` 1절).

| 속성 | 선택지 | 쓰는 것 |
|---|---|---|
| 그림 | 그림 · ID로 고른 샘플 아이콘 / **둘레를 띄움** · 칸을 꽉 채움 | `picture` · `key` / `full` |
| 구석 글 | 오른쪽 아래(수량 · 쌓인 횟수) · 왼쪽 위(단축키 이름) | `text`(`binding-path`) · `hotkey` |
| 쿨타임 | 남은 시간을 넣으면 덮개가 걷히고 가운데에 뜬다 | 코드에서 `Cool(남은 시간)` · UXML로 모양만 볼 때 `cooldown="0.6"` |
| 걷히는 방향 | **위에서 아래로** · 시계 방향 · 그 밖은 게이지의 채우는 방향 | `cool-fill="Up · CounterClockwise · …"` |
| 남은 시간의 글 | **1초 밑은 소수** · 정수만(턴) · 없음 | `cool-text="Auto · Whole · None"` |
| 덮개 끝의 선 · 끝났을 때 반짝임 | px(**2**) · **켬** | `cool-edge` · `ready-flash="false"` · 직접 `Flash()` |
| 남은 양 | **없음** · 아래의 얇은 게이지(내구도 · 탄약) | `amount`(0~1, 음수면 없음) |
| 상태 | 누름 · 고름 · 빈 칸 · 자원이 모자람(그림만 흐리고 눌린다) · 잠김 | `button`(`slot.clicked`) · `on` · `empty` · `poor` · `off` |
| 크기 · 모양 | 56 · **80** · 112 · 그 밖은 px / **네모** · 둥긂 | `size="Small · Normal · Large"` · `width` · `height` / `round` |
| 부분마다의 글 단계 · 색 | 클래스를 더한다 | `text-class` · `hotkey-class` · `cover-class` · `amount-class` |

```csharp
var slot = Q<KitSlot>("skill");
slot.hotkey = keyName;
slot.poor = mana < cost;
slot.Cool(left);        // 남은 초 — 화면의 Tick에서 매 프레임. 턴이면 바뀔 때. 전체 시간은 시작할 때의 값을 기억한다(이미 돌던 것을 이어 보이면 Cool(left, whole))
```

- 안에 넣은 요소(가림 · 누르는 게이지 · 새 것 표시)는 덮개 위 · 구석 글 아래에 놓인다.
- 모자라거나 도는 중에 누르면 무엇이 모자란지는 화면 코드가 알린다.
- 부분을 꺼내려면 `slot.Art` · `Count` · `Hotkey` · `Cover` · `Amount`.
