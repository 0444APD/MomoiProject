# UI 키트 — 슬라이더(게이지) · 베기

**굵은 것**이 기본값이다. 색은 `--kit-…` 역할 변수만 쓴다(이름 모음과 바꾸는 법은 `Modules/UI-Kit.md` 3절 — 색을 새로 줄 때만 읽는다). USS 속성(`--…`)은 프로젝트 USS의 클래스에 적는다(UXML의 `style`에 적지 않는다 — `Modules/UI-Design.md` 3절).

## 1. 슬라이더

`<MomoiProject.KitGauge value="0.7" class="kit-gauge" />`. 체력 · 경험치 · 로딩 · 재사용 대기 · 버프 지속처럼 0~1을 채우는 것 전부.

| 속성 | 선택지 | 쓰는 것 |
|---|---|---|
| 모양 | **사각** · 평행사변형(경사는 크기와 상관없이 늘 하나 — `Modules/UI-Kit-Shape.md` 1절) · 원형(두께를 주면 고리) · 특수 스프라이트 | `shape="Rect · Slant · Circle · Sprite"` · `thickness` · `--gauge-sprite: url(…)`(그림은 흰색 바탕으로 — 색이 곱해진다) |
| 모서리 | 둥글기 px(**2**) | `radius` |
| 채우는 방향 | **왼→오** · 오→왼 · 아래→위 · 위→아래 · 시계 방향 | `fill="Right · Left · Up · Down · Clockwise"` |
| 칸 | **하나로** · 몇 칸(칸마다 모양 하나 — 스프라이트면 그림 하나가 한 칸) · 칸 사이 px(**4**) | `cells` · `cell-gap` |
| 색 | **단색**(기본 색 `--kit-gauge-fill`) · 그라데이션(자리마다 색 고정 / 지금 값의 색으로 전체가 바뀜) · 뒤 판 색 | `--gauge-fill` · `gradient="Along · ByValue"` + `stops="0:#…, 100:#…"` · `--gauge-track` |
| 발광 | **없음** · 세기(HDR — `Modules/UI-Kit-Shape.md` 4절) · 색(기본은 지금 값의 색) | `glow-strength` · `--gauge-glow` |
| 테두리 | **없음** · 두께 px · 색(기본은 뒤 판과 같은 색) | `border` · `--gauge-border` |
| 눈금 | **없음** · 한 칸을 몇으로 · 모양(끝까지 · 절반 · 양 끝만 · 점) · 두께 · 색 | `ticks` · `tick-shape="Full · Half · Edges · Dot"` · `tick-width` · `--gauge-tick` |
| 가운데 글 | **없음** · 수치(그림자 **얇게** · 두껍게 · 없음) | `text`(글자 그대로 보인다 — 코드에서 `.Text`로 바꾼다. 크기 12라 굵기 20에 놓는다) · `text-shadow="Thin · Thick · None"` |
| 크기 | 굵기 **12** · 얇게 6 · 두껍게 20 · 그 밖은 px | `kit-gauge--thin` · `--thick` · `height` |
| 움직임 | 늘고 줆 · 타격 · 미리보기(고를 것 없음 — 모든 모양이 같다) | 2절 |

## 2. 슬라이더의 움직임

슬라이더의 움직임은 모든 모양에서 같다(메인 게이지 뒤에 뒷 게이지 하나).

- 깎일 때: 메인이 먼저 깎이고 뒷 게이지가 따라 준다(`Drop` → `Follow`). 찰 때: 뒷 게이지가 먼저 떠 있다가 메인이 찬다(`Raise` → `FillUp`). `Set(값)`은 둘을 저절로 잇는다.
- 타격 `Hit`: 깎임 · 번쩍 · 흔들림 · 따라 줆을 한 번에. 연타면 뒷 게이지는 첫 타 자리에 남았다가 마지막 타 뒤에 한꺼번에 준다.
- 미리보기: 얻을 몫 `Raise(값, fill: false)`(확정은 `FillUp()`) · 잃을 몫 `Preview(-양)`(0이면 지움).
- 시간과 세기는 속성이다: `follow-delay` · `follow-seconds` · `fill-delay` · `fill-seconds` · `hit-cut` · `hit-flash` · `hit-shake` · `hit-shake-seconds`.

## 3. 베기

`<MomoiProject.KitSlash class="kit-slash" />`. 꾸미는 속성이다(`Modules/UI-Design.md` 2-1). 베기는 화면 맨 위에 깔아 둔 `kit-slash`에서 부른다: `Play(시작, 끝, 초, 두께, 색)`. 게이지의 깎인 끝을 벨 때는 `EdgeOf(값)`(끝 변의 두 점 · 화면 좌표), 숫자를 띄울 자리는 `PointOf(값)`. 베기의 빛은 `--slash-glow`(HDR 세기, **3**).

```csharp
var hp = Q<KitGauge>("hp");
hp.Set(now / (float)max);          // 늘면 Raise, 줄면 Drop을 저절로
hp.Hit(now / (float)max);          // 맞았을 때 — 깎임 · 번쩍 · 흔들림 · 따라 줆
var (a, b) = hp.EdgeOf(now / (float)max);
slash.Play(slash.WorldToLocal(a), slash.WorldToLocal(b), 0.22f, 7f);
```
