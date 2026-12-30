# UI 키트 — 슬라이더(게이지 · 조절) · 베기

**굵은 것**이 기본값이다. 색은 `--kit-…` 역할 변수만 쓴다(이름 모음과 바꾸는 법은 `Modules/UI-Kit.md` 3절 — 색을 새로 줄 때만 읽는다). USS 속성(`--…`)은 프로젝트 USS의 클래스에 적는다(UXML의 `style`에 적지 않는다 — `Modules/UI-Design.md` 3절).

## 1. 슬라이더

`<MomoiProject.KitGauge value="0.7" class="kit-gauge" />`. 체력 · 경험치 · 로딩 · 쿨타임 · 버프 지속처럼 0~1을 채워 **보이는** 것 전부. 플레이어가 끌어서 바꾸는 것은 4절, 스킬 칸의 쿨타임은 이 게이지를 품은 `KitSlot`(`Modules/UI-Kit-Basics.md` 8절).

| 속성 | 선택지 | 쓰는 것 |
|---|---|---|
| 모양 | **사각** · 평행사변형(경사는 크기와 상관없이 늘 하나 — `Modules/UI-Kit-Shape.md` 1절) · 원형(두께를 주면 고리) · 특수 스프라이트 | `shape="Rect · Slant · Circle · Sprite"` · `thickness` · `--gauge-sprite: url(…)`(그림은 흰색 바탕으로 — 색이 곱해진다) |
| 모서리 | 둥글기 px(**2**) | `radius` |
| 채우는 방향 | **왼→오** · 오→왼 · 아래→위 · 위→아래 · 시계 방향 · 시계 반대 방향(줄어들 때는 시계 방향으로 걷힌다) | `fill="Right · Left · Up · Down · Clockwise · CounterClockwise"` |
| 칸 | **하나로** · 몇 칸(칸마다 모양 하나 — 스프라이트면 그림 하나가 한 칸) · 칸 사이 px(**4**) | `cells` · `cell-gap` |
| 색 | **단색**(기본 색 `--kit-gauge-fill`) · 그라데이션(자리마다 색 고정 / 지금 값의 색으로 전체가 바뀜) · 뒤 판 색 | `--gauge-fill`(코드로 바꾸는 색은 `color`) · `gradient="Along · ByValue"` + `stops="0:#…, 100:#…"`(두 색이면 USS `--gauge-fill-end`만) · `--gauge-track`(`track-color`) |
| 발광 | **없음** · 세기(HDR — `Modules/UI-Kit-Shape.md` 4절) · 색(기본은 지금 값의 색) | `glow`(0 = 끔 · 2 은은하게 · 6 넘게 네온) · `--gauge-glow` |
| 테두리 | **없음** · 두께 px · 색(기본은 뒤 판과 같은 색) | `border` · `--gauge-border` |
| 눈금 | **없음** · 한 칸을 몇으로 · 모양(끝까지 · 절반 · 양 끝만 · 점) · 두께 · 색 | `ticks` · `tick-shape="Full · Half · Edges · Dot"` · `tick-width` · `--gauge-tick` |
| 끝 선 | **없음** · 찬 몫이 끊기는 자리의 선 px · 색 | `edge` · `--gauge-edge` |
| 덮개 | **아님** · 부모를 덮고 줄어든다(뒤 판 없이 어두운 반투명 — `--kit-cover`) | `class="kit-gauge kit-gauge--cover"` |
| 가운데 글 | **없음** · 수치(그림자 **얇게** · 두껍게 · 없음) | `text`(글자 그대로 보인다 — 코드에서 `.Text`로 바꾼다. 크기 12라 굵기 20에 놓는다) · `text-shadow="Thin · Thick · None"` |
| 크기 | 굵기 **12** · 얇게 6 · 두껍게 20 · 그 밖은 px | `kit-gauge--thin` · `--thick` · `height` |
| 움직임 | 늘고 줆 · 타격 · 미리보기(고를 것 없음 — 모든 모양이 같다) | 2절 |

## 2. 슬라이더의 움직임

슬라이더의 움직임은 모든 모양에서 같다(메인 게이지 뒤에 뒷 게이지 하나).

- 깎일 때: 메인이 먼저 깎이고 뒷 게이지가 따라 준다(`Drop` → `Follow`). 찰 때: 뒷 게이지가 먼저 떠 있다가 메인이 찬다(`Raise` → `FillUp`). `Set(값)`은 둘을 저절로 잇는다.
- 타격 `Hit`: 깎임 · 번쩍 · 흔들림 · 따라 줆을 한 번에. 연타면 뒷 게이지는 첫 타 자리에 남았다가 마지막 타 뒤에 한꺼번에 준다.
- 미리보기: 얻을 몫 `Raise(값, fill: false)`(확정은 `FillUp()`) · 잃을 몫 `Preview(-양)`(0이면 지움).
- 뒷 게이지와 미리보기의 색은 메인 색에서 저절로 나온다. 바꾸려면 `--gauge-loss`(줄 때) · `--gauge-gain`(찰 때) · `--gauge-preview`(잃을 몫).
- 시간과 세기는 속성이다: `follow-delay` · `follow-seconds` · `fill-delay` · `fill-seconds` · `hit-cut` · `hit-flash` · `hit-shake` · `hit-shake-seconds`.

## 3. 베기

`<MomoiProject.KitSlash class="kit-slash" />`. 꾸미는 속성이다(`Modules/UI-Design.md` 2-1). 베기는 화면 맨 위에 깔아 둔 `kit-slash`에서 부른다: `Play(시작, 끝, 초, 두께, 색)`. 게이지의 깎인 끝을 벨 때는 `EdgeOf(값)`(끝 변의 두 점 · 화면 좌표), 숫자를 띄울 자리는 `PointOf(값)`. 색은 날 `--slash-color` · 가운데 심 `--slash-core`, 빛은 `--slash-glow`(HDR 세기, **3**).

```csharp
var hp = Q<KitGauge>("hp");
hp.Set(now / (float)max);          // 늘면 Raise, 줄면 Drop을 저절로
hp.Hit(now / (float)max);          // 맞았을 때 — 깎임 · 번쩍 · 흔들림 · 따라 줆
var (a, b) = hp.EdgeOf(now / (float)max);
slash.Play(slash.WorldToLocal(a), slash.WorldToLocal(b), 0.22f, 7f);
```

## 4. 조절 슬라이더

플레이어가 끌어서 값을 바꾸는 것(음량 · 밝기 · 감도 · 수량). Unity의 `Slider` · `SliderInt`에 키트 클래스를 붙인다.

```xml
<ui:Slider name="volume" low-value="0" high-value="1" fill="true" class="kit-slider" />
<ui:Label name="volume-value" class="kit-t-body kit-slider-value" />
```

| 속성 | 선택지 | 쓰는 것 |
|---|---|---|
| 찬 부분 | **칠함** · 줄만 | `fill="true"` · (없음) |
| 길이 | px(**240**) · 줄의 남는 폭 | `width` · `kit-grow` |
| 값의 글 | 오른쪽에 너비를 고정해 둔다 | `kit-slider-value`(너비 64) |

- 값이 바뀌면 `RegisterValueChangedCallback`에서 바로 적용하고(소리는 들으며 맞춘다), 바깥 값이 바뀌어 맞출 때는 `SetValueWithoutNotify`를 쓴다.
- 놓을 때 한 번만 할 일(저장 · 확인 소리)은 `PointerCaptureOutEvent`에서 한다.
- 설정의 값이면 `GameSettings`에 잇는다(`Modules/Save-Settings.md` 10절).
