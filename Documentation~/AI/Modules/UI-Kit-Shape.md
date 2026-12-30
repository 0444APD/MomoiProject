# UI 키트 — 패널 모양 · 선 · 별 · 빛 번짐

라운딩 밖의 패널 모양 · 뚜렷한 조각 무늬 · 패널 안팎의 선과 심볼 · 별 · 빛 번짐은 꾸미는 속성이다(`Modules/UI-Design.md` 2-1). 모서리 크기와 영역을 나누는 선은 꾸밈이 아니다. **굵은 것**이 기본값이다. 색은 `--kit-…` 역할 변수만 쓴다(이름 모음과 바꾸는 법은 `Modules/UI-Kit.md` 3절 — 색을 새로 줄 때만 읽는다). USS 속성(`--…`)은 프로젝트 USS의 클래스에 적는다(UXML의 `style`에 적지 않는다 — `Modules/UI-Design.md` 3절).

## 1. 패널

사각 · 라운딩만이면 보통 요소에 `kit-surface`. 다른 모양이면 `<MomoiProject.KitPanel shape="Chamfer" class="kit-surface">`.

| 속성 | 선택지 | 쓰는 것 |
|---|---|---|
| 형태 | 사각 · **라운딩** · 깎음 · 알약(가로 = 세로면 원) · 평행사변형 | `shape="Square · Round · Chamfer · Pill"` · 평행사변형은 `--panel-skew: 1`(위 변이 오른쪽으로) · `-1`(왼쪽으로) — 어느 모서리와도 함께 쓴다 |
| 모서리 | 크기 px(**12**) · 고른 모서리만 · 모서리마다 다르게 | `--panel-corner` · `corners="tr bl"` · `"tl:24 br:8c"`(c 깎기 · r 둥글게) |
| 면 | 판과 같다(`Modules/UI-Kit-Basics.md` 4절) · 불투명도 | `kit-surface…` · `--panel-fill`의 알파 |
| 조각 무늬 | **없음** · 명도 차이(0.01 겨우 보임 · 0.05 뚜렷) · 조각 수 · 다른 모양으로 | `--panel-shard` · `pieces` · `seed` |

[필수] **지바이블 내 기울기는 모양과 상관없이 항상 동일한 경사로 잘릴 것.** 높이 · 크기가 달라도 패널 · 게이지 · 칸의 기운 변은 모두 나란하다. 경사는 코드의 `KitGeometry.Slope` 하나(가로 0.5 : 세로 1)이고 요소마다 px로 정하지 않는다. 기운 모양을 새로 그리면 이 값을 읽는다. 경사를 바꾸려면 이 값 하나를 바꾼다.

## 2. 선

패널 안에 `<MomoiProject.KitLine gap="8" class="kit-line" />`. 선 하나가 요소 하나다. 여러 줄이면 여러 개를 넣고 저마다 다르게 준다. 홀로 긋는 나누는 선은 `<MomoiProject.KitRule class="kit-rule" />`(실선 1px이면 `kit-divider`).

| 속성 | 선택지 | 쓰는 것 |
|---|---|---|
| 자리 | 패널 안쪽 공백 px(**8**) · 가장자리 0 · 바깥(음수) | `gap` |
| 종류 | **실선** · 점선 · 끊긴 선 | `kind="Solid · Dotted · Dashed"` |
| 두께 · 색 | px(**1**) | `--line-width` · `--line-color` |
| 그릴 변 | **네 변** · 고른 변만 | `sides="left bottom"` |
| 끊기 | **없음** · 변의 어느 구간 · 선에 걸친 글이나 버튼의 둘레 | `cut="top:0.4-0.6"`(변의 시계 방향 비율) · 같은 패널 안의 그 요소에 `kit-line-block` |
| 치우치기 | **없음** · 한쪽으로 밀기 px(패널에 가려지는 곳은 그리지 않는다) | `gap="0" shift="6 6"` |
| 심볼 | **없음** · 점 · 별 · 기운 별 · 십자 · ㄱ자, 자리 여덟(모서리 넷 · 변 가운데 넷), 선 위 · 선을 끊고 · 안쪽 · 바깥쪽, 크기 | `marks="tl:star:cut bc:dot"` · `--line-mark` |

## 3. 별

`<MomoiProject.KitSpark class="kit-spark" />`. 선의 심볼에도 같은 속성이 먹는다. 속성: 파인 정도 `--spark-pinch`(0 마름모 · **0.64** · 1 바늘) · 크기와 비율(가로 · 세로) · 색 `--spark-color`.

## 4. 빛 번짐

빛은 HDR 발광이다. `KitLight`가 빛나는 모양만 HDR 버퍼에 '색 × 세기'로 그리고, 블룸을 거쳐 화면에 더한다(URP의 후처리는 UI Toolkit 화면에 닿지 않는다). [필수] 그림자(`box-shadow` · `filter: drop-shadow`)나 반투명한 겹을 포개 빛을 흉내 내지 않는다 — 층이 보이고 뿌옇다.

- **테두리가 빛난다**: 빛낼 칸 · 버튼 안에 비워서 넣는다. `<ui:VisualElement class="…"><MomoiProject.KitGlow class="kit-glow" /></ui:VisualElement>`
- **모양이 빛난다**: `KitPanel` · `KitLine` · `KitRule` · `KitSpark`나 테두리 · 바탕색이 있는 상자를 감싼다. `<MomoiProject.KitGlow class="kit-glow"> … </MomoiProject.KitGlow>`. 게이지는 `KitGauge`의 `glow`(`Modules/UI-Kit-Gauge.md` 1절).
- 글은 빛나지 않는다(띄우는 것은 `KitHalo`). 글 요소(Label · 글이 있는 버튼)에는 넣지 말고 감싼다 — 자식을 넣으면 글의 크기를 잃는다. 상자의 제 색으로 빛내려면 `kit-glow kit-glow--own`.
- 코드: `KitLight.Set(요소, 색, 세기)` · 모양을 직접 적으면 `KitLight.Set(요소, 색, 세기, pen => pen.Line(점들, 4))` · 모양이 바뀌면 `Touch(요소)` · 끄기 `Clear(요소)`.

속성: 색 `--glow-color`(투명 = 상자의 제 색) · 세기 `--glow-strength`(**2** — 은은하다 · 6 넘게 켜진 네온 · 15 넘게 눈부신 심) · 테두리의 굵기 `--glow-width`(**2**px) · 숨 쉬기 `--glow-pulse`(한 바퀴 초, **0** = 없음). 같은 세기면 어느 색이든 번지는 크기와 밝기가 같다 — 색마다 세기를 따로 맞추지 않는다. 번지는 넓이는 따로 정하지 않는다 — 세게 켤수록 멀리 번지고, 가는 선일수록 센 값이 필요하다. 빛은 화면마다 하나로 모인다. 더 좁은 자리에만 비추려면 그 자리의 요소에 `kit-light-stage` 클래스를 준다. 선에 붙어 진하고 좁아 보이거나 너무 멀리 번지면 세기가 아니라 `KitLight`의 `Layers`(블룸의 층마다 몫)를 넓은 층이나 좁은 층 쪽으로 옮긴다 — 화면 전체의 빛이 함께 바뀐다. 뿌옇게 보이면 세기를 낮추기 전에 빛나는 면적부터 줄인다(면 전체가 아니라 테두리 · 선만).
