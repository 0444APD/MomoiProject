# UI 키트 — 패널 모양 · 선 · 별 · 빛 번짐

라운딩 밖의 패널 모양 · 뚜렷한 조각 무늬 · 패널 안팎의 선과 심볼 · 별 · 빛 번짐은 꾸미는 속성이다(`Modules/UI-Design.md` 2-1). 모서리 크기와 영역을 나누는 선은 꾸밈이 아니다. **굵은 것**이 기본값이다. 색은 `--kit-…` 역할 변수만 쓴다(이름 모음과 바꾸는 법은 `Modules/UI-Kit.md` 3절 — 색을 새로 줄 때만 읽는다). USS 속성(`--…`)은 프로젝트 USS의 클래스에 적는다(UXML의 `style`에 적지 않는다 — `Modules/UI-Design.md` 3절).

## 1. 패널

사각 · 라운딩만이면 보통 요소에 `kit-surface`. 다른 모양이면 `<MomoiProject.KitPanel shape="Chamfer" class="kit-surface">`.

| 속성 | 선택지 | 쓰는 것 |
|---|---|---|
| 형태 | 사각 · **라운딩** · 깎음 · 알약(가로 = 세로면 원) · 평행사변형 | `shape="Square · Round · Chamfer · Pill"` · 평행사변형은 `--panel-skew`(위 변이 밀린 px — 어느 모서리와도 함께 쓴다) |
| 모서리 | 크기 px(**12**) · 고른 모서리만 · 모서리마다 다르게 | `--panel-corner` · `corners="tr bl"` · `"tl:24 br:8c"`(c 깎기 · r 둥글게) |
| 면 | 판과 같다(`Modules/UI-Kit-Basics.md` 4절) · 불투명도 | `kit-surface…` · `--panel-fill`의 알파 |
| 조각 무늬 | **없음** · 명도 차이(0.01 겨우 보임 · 0.05 뚜렷) · 조각 수 · 다른 모양으로 | `--panel-shard` · `pieces` · `seed` |

## 2. 선

패널 안에 `<MomoiProject.KitLine gap="8" class="kit-line" />`. 선 하나가 요소 하나다. 여러 줄이면 여러 개를 넣고 저마다 다르게 준다. 홀로 긋는 나누는 선은 `<MomoiProject.KitRule class="kit-rule" />`(실선 1px이면 `kit-divider`).

| 속성 | 선택지 | 쓰는 것 |
|---|---|---|
| 자리 | 패널 안쪽 공백 px(**8**) · 가장자리 0 · 바깥(음수) | `gap` |
| 종류 | **실선** · 점선 · 끊긴 선 | `kind="Solid · Dotted · Dashed"` |
| 두께 · 색 | px(**1**) | `--line-width` · `--line-color` |
| 그릴 변 | **네 변** · 고른 변만 | `sides="left bottom"` |
| 끊기 | **없음** · 변의 어느 구간 | `cut="top:0.4-0.6"`(변의 시계 방향 비율) |
| 치우치기 | **없음** · 한쪽으로 밀기 px(패널에 가려지는 곳은 그리지 않는다) | `gap="0" shift="6 6"` |
| 심볼 | **없음** · 점 · 별 · 기운 별 · 십자 · ㄱ자, 자리 여덟(모서리 넷 · 변 가운데 넷), 선 위 · 선을 끊고 · 안쪽 · 바깥쪽, 크기 | `marks="tl:star:cut bc:dot"` · `--line-mark` |

## 3. 별

`<MomoiProject.KitSpark class="kit-spark" />`. 선의 심볼에도 같은 속성이 먹는다. 속성: 파인 정도 `--spark-pinch`(0 마름모 · **0.64** · 1 바늘) · 크기와 비율(가로 · 세로) · 색 `--spark-color`.

## 4. 빛 번짐

빛낼 것을 감싼다: `<MomoiProject.KitGlow class="kit-glow"> 스프라이트 · 패널 · 글 · 선 · 별 </MomoiProject.KitGlow>`. 일부만 빛나게 하려면 그것만 감싼다. 코드는 `KitGlow.Apply(요소, 색, 밝기, 면적)`. 속성: 색 `--glow-color` · 밝기 `--glow-strength`(**0.6** — 1을 넘으면 심이 더 밝다) · 빛 면적 `--glow-size`(**16**px) · 숨 쉬기 `--glow-pulse`(한 바퀴 초, **0** = 없음).
