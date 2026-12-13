# 다이얼로그 확장 — 새 노드 · 무대 층 · 선택지 방식 · 게임과 잇기

다이얼로그 시스템(`Modules/Dialogue.md`)에 새 기능을 더할 때 이 문서만 읽는다: 움직임 속도 · 페이드 · 카툰 컷 · 장면 안 전환 · 화면 효과 · 선택지 방식 · 흐름 노드 · 지도 노드 · 게임과 잇기. 모듈 코드를 읽지 않아도 되게 썼다(형식 · 이름은 14절). 여기 적힌 출구로 안 되는 일이면 모듈 코드(`Optional/Dialogue`)를 고치지 말고, 무엇이 막혔는지 보고한다(GBible 수정 요청 — `Maintain/GBibleUpdate.md`).

## 0. 큰 그림

- **장면 그래프**(`SceneGraphAsset`) = 흐름 노드(대사 · 선택 · 분기 …)와 연출 노드(효과). 효과는 **신호**(재생 · 시작 · n% · 완료)로 이어진다.
- **시간표**(`TweenTrack`)가 그래프를 '트리거의 순간 + 효과 클립'으로 펴고, 어느 시각이든 계산으로 그 순간의 모습 **`TweenFrame`**을 낸다.
- `TweenFrame` = `State`(무대의 모습 `StageState` — 진행 중인 효과는 앞뒤 사이가 섞여 있다) + `Live`(진행 중인 한 번짜리 효과) + `Moving`(진행 중인 상태 효과, 앞 · 끝 모습과 함께) + `Started`(방금 시작한 것 — 게임에서만) + `Time` · `Clock`.
- **무대**(`IStoryStage`를 구현한 것 — 게임은 `StoryStage`)가 frame을 그린다. 게임의 무대와 씬 모니터 연출 탭의 미리보기는 같은 무대 코드다 → **무대 층**에 그린 것은 둘 다에 나온다.
- [필수] 그림은 늘 받은 frame으로 계산한다. 앞 프레임을 기억하거나 `Time.time` · `Update`로 움직이지 않는다. 그래서 되감기 · 배속 · 건너뛰기 · 이어 하기 · 미리보기가 같은 그림을 낸다.

## 1. 무엇을 만들고 싶나 → 출구

| 만들 것 | 출구 | 만드는 것 |
|---|---|---|
| 새 움직임 속도(탄성 · 느긋 · 툭 멈춤 …) | 곡선 — 4절 | 클래스 1 |
| 인물 · 소품 · 컷을 새 방식으로 옮기기 · 바꾸기 | 트윈 노드 — 2.2 | 노드 1 |
| 무대에 남는 새 모습(화면 색 · 날씨 · 필터 · 자막) | 상태 효과 + 프로젝트 값 + 무대 층 — 2.1 · 3 · 5 | 노드 1 + 층 1 |
| 한 번 일어나는 연출(번개 · 집중선 · 화면 깨짐) | 한 번짜리 효과 + 무대 층 — 2.3 · 5 | 노드 1 + 층 1 |
| 장면 안 전환(배경을 와이프 · 원형으로 바꾸기) | 상태 효과 + 무대 층의 `Moving`(앞 · 끝 모습) + `FitBackground` — 5.4 | 노드 1 + 층 1 |
| 새 카툰 컷 모양 · 테두리 | 모양 그림(마스크) + 무대 층의 `FrameOrder` — 6 | 그림 1 (+ 층 1) |
| 자주 쓰는 연출 세트 | 연출 묶음 에셋 — 7 | 코드 없음 |
| 새 선택지 방식 · 버튼 모양 | `IChoicePresenter` · `IChoiceLook` — 8 | 클래스 1 |
| 새 흐름 노드 · 조건 · 값 바꾸기 | `CustomFlowNode` · `StoryCondition` · `StoryChange` — 9 | 클래스 1 |
| 새 지도 노드(미니게임 · 상점) | `MapRequestNode` — 10 | 클래스 1 |
| 지도를 게임에 잇기(전투 · 씬 이동) | `StoryLink` — 10 | 클래스 1 |
| 무대의 화면 보정 · 인물 재질 | `StageLook` — 10 | 정적 칸 |
| 게임 화면(씬) 사이 전환 | `ISceneTransition` — 10 | 클래스 1 |
| 씬 모니터에 프로젝트 씬의 쪽(전투 판) | `SceneMonitorExtension` — 12 | 클래스 1 |
| 에셋 없이 여는 시험 장면 | `StageDemos` — 12 | 편집기 코드 |

모든 출구는 **찾아서 쓰인다**(10 · 12절의 등록 자리 빼고) — 클래스를 만들고 표시(특성)만 붙이면 씬 모니터 메뉴 · 게임 · 미리보기에 함께 나온다.

- **네임스페이스**: 모두 `GBible.Dialogue`. 프로젝트 코드는 `namespace MomoiProject` 안에 `using GBible.Dialogue;`를 둔다.
- **둘 곳**: 흐름 노드 · 조건 · 값 바꾸기 · 지도 노드 · `StoryLink`는 Rules(멀티 서버도 그래프를 읽는다). 연출 노드 · 무대 층 · 곡선 · 선택지 방식 · 씬 전환 · `StageLook`은 Client. 씬 모니터 확장 · 시험 장면 · 고르는 칸 목록은 Editor. 시험(NUnit) 어셈블리의 클래스는 찾지 않는다.

## 2. 연출 노드

### 2.1 효과 노드 `EffectNode`

```csharp
[Serializable, StoryNode("화면 색", Category = "화면", Graphs = GraphKinds.SceneAndPreset)]
public sealed class ScreenTintEffect : EffectNode
{
    [StoryField("색")] public Color color = new Color(1f, 0.6f, 0.6f, 0.3f);

    public ScreenTintEffect() { duration = 1f; blockInput = false; }  // 이 노드의 기본값은 생성자에서

    public override bool IsState => true;                       // 무대에 남는 모습(아래 '상태 효과')
    public override string Summary => "#" + ColorUtility.ToHtmlStringRGBA(color);
    public override void ApplyTo(StageState state, EffectContext context)
    {
        var value = state.Custom("screenTint", true);          // 프로젝트 값(3절) — 숫자는 섞인다
        value.number = color.a;
        value.text = ColorUtility.ToHtmlStringRGB(color);
    }
}
```

- **`[StoryNode(이름)]`**: 노드 메뉴에 "분류 › 이름". `Graphs` = `Scene`(장면 — 기본) · `Preset`(연출 묶음 — 커스텀의 재료로만) · `SceneAndPreset` · `Map`(지도). `Order`(메뉴 순서) · `Color`("#RRGGBB" 머리 색) · `Hidden`(메뉴에서 숨김 — 옛 장면의 노드는 그대로 돈다)은 골라서. 클래스에 `[Serializable]`도 붙인다.
- **`[StoryField(이름)]`**를 붙인 public 칸이 노드 안 입력 칸이 된다. 그릴 수 있는 형식: `float` · `int` · `bool` · `string` · enum(`[Flags]`면 여러 개를 켜는 칸) · `Color` · `Vector2` · `Vector3` · Unity 에셋(`Sprite` · `AudioClip` · `GameObject` …). `[Range]` · `[Min]`이 지켜진다. `Invert = true`면 참 · 거짓을 뒤집어 보인다. enum 값의 보이는 이름은 `[InspectorName("…")]`.
- **물려받는 칸**(기본값): `delay` = 0(지연 초) · `duration` = 0.4(시간 초) · `ease` = `Ease.OutQuad`(곡선, 4절) · `blockInput` = 참(도는 동안 클릭으로 못 넘김 — 화면에는 '넘길 수 있음'으로 뒤집혀 보임). 노드마다 다른 기본값은 **생성자에서** 적는다(나타났다 사라지는 연출은 `blockInput = false`).
- **고쳐 쓰는 것**: `IsState`(기본 거짓) · `HasDuration`(기본 참 — 시간이 없는 것은 거짓, 시간 · 곡선 칸이 숨는다) · `ApplyTo(state, context)` · `Summary`(노드 머리의 짧은 글) · `ShowsField(칸 이름)`(지금 쓰는 칸만 띄움) · `ParentOf(칸 이름)`(값에 따라 생기는 칸의 부모 — 부모 바로 아래에 들여 보인다, 두 단까지).
- **줄(대상)**: `[StoryField("인물", Lane = true)] public string actor = "";`처럼 `Lane = true`인 `string` 칸이 그 노드의 줄이다. 줄 칸은 입력 칸으로 뜨지 않는다 — 노드를 어느 줄에 놓거나 옮기면 그 줄의 ID가 들어간다. 비우면 '화자' 줄. **비우면 화면 전체**여야 하는 칸은 `EmptyLane = TweenLanes.Screen`. 줄 칸이 없으면 '화면' 줄.
- **고르는 칸**(`string`): `Choices = StoryChoices.Actor`면 캐릭터 ID 목록(`IStoryCharacter`를 구현한 DB 종류), `StoryChoices.Expression`이면 그 인물의 표정 ID 목록(주인은 같은 노드의 `Actor` 칸, 없으면 그 노드의 줄), `StoryChoices.OnStage`면 그 노드가 시작할 때 무대에 있는 대상이 먼저 뜬다(비우면 '(화자)'. 대상을 받는 칸은 손으로 적는 ID 칸 대신 이것을 쓴다). 목록에 없는 값도 그대로 지닌다. 새 목록은 편집기 코드에서 `StoryFieldChoices.Register("이름", (owner, into) => into.Add((값, 보일 이름)))`를 `[InitializeOnLoad]` 정적 생성자에서 부르고 칸에 `Choices = "이름"`.
- **값 단추**(`float`): `[StoryField("세기", Steps = "약=0.008|중=0.02|강=0.04")]`면 그 이름들 + '직접'에서 고르고, '직접'일 때만 숫자 칸이 열린다. 느낌으로 고르는 값(세기 · 가까이 · 크기)에 쓴다.
- **대상 or 좌표**: 자리를 받는 노드는 '대상 / 직접 좌표'를 고르는 enum 칸을 두고 `ShowsField`로 고른 쪽 칸만 연다(`CameraEffect.aim` · `SpawnFxEffect.place`가 본보기). 미리보기에서 끌어 옮기기는 모듈 편집기(`TweenEdit.Nudge`)가 아는 노드만 된다 — 새 노드에 필요하면 요청한다.
- **칸 이름**: `GraphNode`가 이미 지닌 이름(`position` · `guid`)을 칸 이름으로 쓰지 않는다 — Unity가 같은 이름을 두 번 직렬화하지 못해 그 노드가 통째로 빠진다(화면 자리는 `screenPosition`).
- **대상 풀기**: `string context.Resolve(id)` — 칸에 ID가 있으면 그대로, 비면 연출 묶음의 대상, 그것도 없으면 지금 화자. `EmptyLane = TweenLanes.Screen`인 칸은 비었을 때 `Resolve`를 부르지 않고 '화면'으로 다룬다.

**상태 효과**(`IsState => true`): `ApplyTo`에 **끝 모습만** 적는다. 진행 중의 모습은 시간표가 앞 모습과 끝 모습 사이를 곡선대로 섞어 만든다(3절의 섞기 규칙). 저장 · 건너뛰기 · 이어 하기는 끝 모습만 쓴다. [필수] `ApplyTo`는 같은 입력에 늘 같은 결과여야 한다(무작위 · 시계 · 바깥 상태 금지 — 여러 번 불린다).

### 2.2 트윈 노드 `TweenNode` — 대상 하나의 속성 하나를 끝 값으로

`target` 칸(줄)이 이미 있다. 대상 종류 넷마다 무엇을 바꿀지 적는다(넷 다 고쳐 써야 한다 — 바꾸지 않을 종류는 빈 몸통 `{ }`). 상태 효과다.

```csharp
[Serializable, StoryNode("기울이기", Category = "트윈", Graphs = GraphKinds.Preset)]
public sealed class TiltTween : TweenNode
{
    [StoryField("각도")] public float degrees = 8f;
    public override string Summary => $"{Who} · {degrees:0.#}°";
    protected override void Apply(ActorState actor) => actor.rotation = degrees;
    protected override void Apply(PropState prop) => prop.rotation = degrees;
    protected override void Apply(CutFrameState frame) => frame.rotation = degrees;
    protected override void Apply(CutContentState content) => content.rotation = degrees;
}
```

대상 ID 규칙: 인물 · 소품 ID, 카툰 프레임 ID, 컷 안의 일러는 `"프레임/이름"`. `Who`는 대상의 보이는 이름. 트윈은 커스텀의 재료라 `Graphs = GraphKinds.Preset`이 기본이다(장면에서는 연출 프리셋으로 짠다).

### 2.3 한 번짜리 효과(`IsState => false`, 기본)

무대에 남지 않는다. 진행 중(진행도 0~1)인 동안 `frame.Live`에 든다 → 무대 층(5절)이 진행도로 그린다. 시작한 순간 게임에서 `frame.Started`에도 한 번 든다(소리 · 프리팹처럼 한 번 내는 것은 여기서 — 건너뛰거나 이어 하기로 조용히 지나간 것은 들지 않는다).

### 2.4 연출 프리셋 — 노드 하나 안에서 트윈 여러 개가 도는 상태 효과

등장 · 퇴장 · 모션 · 모션 풀기(목록은 `Modules/Dialogue.md` 5-2)가 이 꼴이다. 새 프리셋 노드를 만들 때:

- `PresetNode`를 물려받는다(`IsState` · `Staged` 참, 줄 칸 `target`, 시간 · 곡선 칸 숨김, 갈래 "연출" — 노드 메뉴 맨 위).
- `Length`(초)를 고쳐 쓴다 — 시간표는 `duration` 대신 이것으로 클립을 놓는다. 속도 단은 `PresetFeels.Seconds(feel, custom)`.
- `ApplyAt(state, context, progress, since)`에 **그 진행도(0 ~ 1)의 모습**을 적는다. 시간표가 섞어 주지 않는다 — 안의 트윈마다 길이 · 곡선이 달라도 된다(`PresetUnits.Tween(시각, 시작, 길이, 곡선)`, 시각 = `TimeAt(progress)`). `progress`가 1이면 끝 모습이고, 저장 · 건너뛰기 · 이어 하기는 이것만 쓴다. 무작위 · 시계를 쓰지 않는 것은 상태 효과와 같다.
- 안쪽 트윈은 대상의 지금 값에 곱하거나 더한다(투명도 · 크기는 곱, 자리 · 회전은 더함) — 다른 트윈 · 프리셋과 겹쳐도 끝나면 제 값으로 돌아온다.
- 대상은 `StageTarget.Find(state, id)`로 찾는다 — 스탠딩 · 소품 · 프레임 · "프레임/이름" 일러를 한 꼴로 다룬다(`Alpha` · `Scale` · `Tint` · `Nudge` · `Remove`).
- 되풀이는 모습이 아니라 **"돌고 있다"는 상태**로 남긴다: `StageLoops.Set / Release`. 그리는 순간에만 `StageLoops.Apply(state, frame.Clock)`가 자리를 흔든다 — `TweenFrame.Clock`은 플레이어를 기다리는 동안에도 가는 시계다(미리보기에서는 `Time`과 같다).
- 딤은 `StageBackDim.Set / Clear`(프로젝트 값 `backDim`) — 그리는 것은 무대 층 `BackDimLayer`.

### 2.5 신호 점

기본 점: 들어오는 `EffectNode.PlayPort`(재생), 나가는 `StartedPort`(시작) · `DonePort`(완료) · `marks`의 n% 점. 다른 점이 필요하면 `Ports`를 고쳐 쓴다(`PortInfo.SignalIn/SignalOut(id, 이름)`).

## 3. 무대의 모습 `StageState`

상태 효과가 고치는 값. 화면 비율 좌표는 0~1(왼쪽 아래가 0). 거리(depth)는 0 = 기준 평면, 클수록 멀다. 숫자는 모두 `float`(`order`만 `int`), 색은 `Color`, 그림은 `Sprite`.

| 무리 | 값 |
|---|---|
| 화면 | `background`(string — 배경 ID) · `backgroundSprite`(Sprite) · `horizon`(그 장면만의 지평선, -1이면 대화 배경 · 설정대로) · `cameraPosition`(Vector3 — x · y 화면 비율, z 거리) · `cameraZoom`(1 = 원래) · `cameraTarget` · `cameraFraming` · `dim`(0~1) · `letterbox`(0~0.5) · `illustrationShown`(bool) / `illustrationId` / `illustration`(풀일러) / `illustrationOffset` · `illustrationZoom` · `focusMode` / `focusTarget` / `focusDepth` · `depthEnabled`(bool) · `speaker`(string) |
| 인물 `actors`(`state.Actor(id)` — 없으면 null) | `id` · `expression` · `sprite`(예외 그림) · `x`(가로) · `y`(제자리에서 위로 옮긴 만큼) · `depth` · `scale` · `rotation` · `alpha` · `tint` · `highlighted`(bool) · `grounded` · `ground`(바닥 자리) |
| 소품 `props`(`state.Prop(id)`) | `id` · `sprite` · `x` · `y` · `depth` · `size`(화면 높이 비율) · `scale` · `rotation` · `alpha` · `tint` · `highlighted` |
| 카툰 프레임 `frames`(`state.Frame(id)`) | `id` · `sprite`(모양 = 마스크) · `x` · `y` · `size`(화면 높이 비율) · `order`(int) · `scale` · `rotation` · `alpha` · `tint` · `contents`(컷 안의 일러: `id` · `sprite` 또는 `actor`+`expression` · 프레임 안 `x` · `y` · `size`(프레임 높이 비율) · `scale` · `rotation` · `alpha` · `tint`) |
| 소리 | `musicSet` · `music`(AudioClip) · `musicVolume` |
| **프로젝트 값** | `state.Custom(key, create)` → `CustomStateValue { string key; float number; string text; Object asset; }`(없고 `create`가 거짓이면 null) · 목록은 `state.custom` |

- **인물 그림**: 인물 ID = 캐릭터 ID(`IStoryCharacter`). 무대는 `sprite`(그 장면만의 예외 그림)가 있으면 그것을, 없으면 그 캐릭터의 `expression` 그림을 그린다(비우면 기본 표정). 둘 다 없으면 자리용 색 상자 + 이름표. 층에서 같은 그림이 필요하면 `StoryStage.SpriteOf(actor)`.
- **인물 크기 · 자리**: 기준점은 눈높이 선에 있다. 크기 셈은 `Modules/Dialogue.md` 5-3. `depth`가 크면 기준점 쪽으로 작아지고, `scale` · `rotation`도 기준점 중심이다. 바닥을 딛고 선 인물(`grounded`)은 그 배경의 지평선 · 그린 눈높이로 크기를 셈한다(`StoryStage.FloorDrop · FloorGrow · FloorWalk · StandPlace` · `PictureOf · HorizonOf`).
- [필수] **새 모습은 프로젝트 값에 적는다.** `StageState`에 필드를 더하지 않는다. 키는 기능 이름으로(겹치지 않게). 값을 지울 때는 `state.custom.RemoveAll(v => v.key == key)` — 부드럽게 사라지게 하려면 먼저 `number`를 0으로 옮기는 효과를 둔다.
- **배경**: 그림(`backgroundSprite`)이 있으면 그것을, 그림 없이 ID만 있으면 ID마다 정해진 자리용 색을 그린다. 기본 노드 '배경'(`BackgroundEffect`)이 둘 다 적는다. 바뀌는 방식(Cut · 페이드 · 검정 거쳐 · 와이프)은 `BackgroundChangeLayer`가 그린다 — 상태는 처음부터 새 배경이고, 층이 앞 배경(`live.Before`)을 그 위에 덮어 걷는다. 무대가 그린 그대로의 배경을 층에서 다시 그릴 때는 5.4의 `canvas.FitBackground`.
- 화면 보정(톤 · 색 보정)은 프로젝트가 `StageLook.NewGrade`로 건다(10절) — 무대 카메라가 그린 것 전체(층 포함)에 걸리므로 층에서 색을 따로 맞추지 않는다.

**섞기 규칙**(진행 중의 모습): 숫자 · 색은 곡선대로 섞인다. 그림 · 글 · ID는 시작하는 순간 끝 모습으로 바뀐다. 새로 들어온 인물 · 소품 · 프레임 · 컷 일러는 투명도가 0에서 올라오고, 빠지는 것은 내려가다 사라진다. 프로젝트 값은 `number`만 섞이고(앞에 없던 키는 0에서 올라온다) `text` · `asset`은 바로 바뀐다. 이 규칙과 다른 모습이 진행 중에 필요하면(와이프 · 크로스페이드 …) 무대 층이 `frame.Moving`의 앞 · 끝 모습으로 직접 그린다(5.4).
**인물 그림은 예외** — 무대가 직접 겹쳐 바꾼다: 진행 중인 상태 효과의 앞 · 끝 모습에서 그 인물의 그림이 다르면(등장의 크로스 · 스프라이트 바꾸기 · 대사의 표정) 앞 그림을 밑에 깔고 새 그림이 그 위로 진행도대로 나타나며, 앞 그림은 마지막 10%에만 빠진다. 대사의 표정은 이야기 설정의 '표정이 바뀌는 시간'(시험에서 시간표를 직접 지을 때는 `TweenTrack.Build(…, expressionChange: 초)` — 주지 않으면 0). 층이 따로 그릴 일은 없다.

## 4. 곡선 — 열린 목록

효과의 `ease` 칸은 **열린 목록**이다: enum 파일을 고치지 않고 값을 더한다.

```csharp
[StoryEnumValue(typeof(Ease), 100, "탄성")]
public sealed class ElasticEase : IStoryEase
{
    public float Evaluate(float t) => t <= 0f ? 0f : t >= 1f ? 1f : Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * 2f * Mathf.PI / 3f) + 1f;
}
```

- 번호는 **100부터**, 프로젝트 안에서 겹치지 않게(겹치면 먼저 찾은 것만 쓰고 경고). 칸에 저장되는 것은 번호다 — 한 번 쓴 번호는 바꾸지 않는다.
- `Evaluate`: 0 → 0, 1 → 1. 사이는 넘쳐도 된다. 위치 · 크기 · 카메라는 넘친 만큼 넘치고, 투명도 · 색은 0~1로 잘린다.
- 코드에서는 `(Ease)100`, 값 계산은 `Easing.Apply(ease, t)`. 기본 곡선(0~5): `Linear` · `InQuad` · `OutQuad` · `InOutQuad` · `OutBack` · `OutBounce`.
- 같은 방식의 열린 목록: `ChoicePresentation` · `ChoiceLook`(8절). 도구는 14절의 `StoryEnums`.

## 5. 무대 층 `IStageLayer` — 새 모습 · 효과를 그린다

```csharp
public sealed class ScreenTintLayer : IStageLayer
{
    public void Draw(TweenFrame frame, IStageCanvas canvas)
    {
        var tint = frame.State.Custom("screenTint");
        if (tint == null || tint.number <= 0f) return;          // 부르지 않은 부품은 무대가 치운다
        var cover = canvas.Part<SpriteRenderer>("막", StageSpace.Overlay);
        cover.sprite = canvas.White;
        cover.transform.localPosition = canvas.OverlayPoint(new Vector2(0.5f, 0.5f));
        var size = canvas.OverlaySize;
        cover.transform.localScale = new Vector3(size.x, size.y, 1f);
        ColorUtility.TryParseHtmlString("#" + tint.text, out var color);
        color.a = Mathf.Clamp01(tint.number);
        cover.color = color;
        cover.sortingOrder = StageOrders.Dim + 10;
    }
}
```

### 5.1 약속

- `IStageLayer`를 구현한(빈 생성자) 클래스는 무대마다 하나씩 만들어져, 무대가 기본 그림을 그린 뒤 **매번** `Draw(frame, canvas)`로 불린다. 게임 · 연출 탭 미리보기 둘 다.
- 부품은 `canvas.Part<T>(key, space)`로 받는다 — key마다 하나, 처음이면 만든다. **이번 Draw에서 부르지 않은 부품은 무대가 치운다** → 안 보일 때는 그냥 부르지 않는다. 부품의 위치 · 회전 · 크기 · 색 · 순서는 매번 다 적는다.
- `T`: `SpriteRenderer` · `SpriteMask` · `TextMesh`(무대 글꼴이 들어 있다) · `LineRenderer` · `TrailRenderer` 같은 컴포넌트. `Transform`이면 빈 오브젝트(부품을 묶는 뿌리 — 그 아래 자식은 직접 만들고 지운다).
- 코드로 만든 그림(`Texture2D` · `Sprite`)은 한 번 만들어 static으로 두고 다시 쓴다(`hideFlags = HideFlags.HideAndDontSave`).
- 예외가 나면 그 층만 멈추고 첫 예외를 한 번 기록한다.

### 5.2 자리 · 크기

| 공간 | 무엇 | 자리(부품의 `localPosition`) | 크기 |
|---|---|---|---|
| `StageSpace.Stage`(기본) | 무대 안 — 카메라가 옮기면 함께 움직이고(패럴랙스) 거리만큼 뒤에 선다. 인물 · 소품 · 카툰 프레임 · 배경이 있는 곳 | `canvas.StagePoint(화면 비율, 거리)` | 화면 높이 비율 × `canvas.ViewHeight` |
| `StageSpace.Overlay` | 화면에 붙음 — 카메라 앞 고정 평면(+x 오른쪽 · +y 위) | `canvas.OverlayPoint(화면 비율)` | `canvas.OverlaySize`(그 평면에서 화면 전체 가로 · 세로) |

- 회전은 `localRotation = Quaternion.Euler(0, 0, 도)`(시계 반대 방향이 +). `canvas.White`: 1×1 흰 네모(가운데 기준).
- `canvas.FigureOf(id)`: 지금 그려진 인물 · 소품 · 카툰 프레임의 뿌리(Transform, 없으면 null). **무대 안 부품과 같은 좌표계**다. 인물의 뿌리는 발 가운데, 소품 · 프레임은 가운데. 그려진 크기는 뿌리 아래 켜진 `Renderer`들의 `bounds`를 합쳐 읽는다. 그림 속 얼굴 같은 자리는 무대가 모른다 — 높이 비율로 어림한다(인물이면 위에서 약 30%가 얼굴 쪽). `canvas.TargetPoint(state, id, up, out point)`: 대상의 한 점(자료에서 셈 — up 0 바닥 · 1 꼭대기).
- 화면 비율 ↔ 월드: `canvas.Camera.WorldToViewportPoint(월드 위치)`의 x · y.
- `frame.Time`(그 순간의 시각 — 반복 무늬는 이것과 고정 해시로). `canvas.LiveOutput`: 소리 · 프리팹을 내도 되는가(미리보기는 거짓 — 그림만).

### 5.3 그리는 순서 · 가리기

- `StageOrders`: `Background`(-100) · `Standing`(0) · `Illustration`(500 — 풀일러) · `Frames`(1000 — 카툰 프레임, 한 장에 `FrameBand` = 20칸) · `Dim`(3000) · `Flash`(3100) · `Letterbox`(3200) · `Caption`(3300). 사이 값을 골라 끼운다. 순서가 자리(앞뒤 거리)보다 먼저다.
- 카툰 프레임 한 장의 칸: `canvas.FrameOrder(프레임 ID)` = 그 장의 첫 칸(없으면 -1). +0 테두리 자리 · +1 바탕(모양 그림) · +2부터 컷 안의 일러. 그 장의 마스크는 +1 ~ +19에만 듣는다.
- **가리기**(`SpriteMask`): 무대의 마스크는 모두 자기 칸에만 듣는다(`isCustomRangeActive`). 층의 마스크도 그렇게 둔다 — `backSortingOrder` < 자를 부품의 순서 ≤ `frontSortingOrder`. 잘릴 부품은 `maskInteraction = VisibleInsideMask`(또는 Outside). 마스크는 가장자리가 딱 떨어진다 — 부드러운 가장자리는 띠를 여러 줄로 나누거나 가장자리가 흐린 그림을 덮는다.

### 5.4 진행 중인 효과 읽기

- 한 번짜리: `foreach (var live in frame.Live) if (live.Clip.Node is 내효과 e) …` — `live.Progress`(0~1 시간), `live.Eased`(곡선 적용), 대상은 `live.Clip.Context.Resolve(e.actor)`.
- 상태 효과가 바뀌는 중: `frame.Moving`의 항목(`TweenLive`)에 `Before`(이 효과가 섞기 시작한 모습) · `After`(끝 모습)가 있다. `frame.State`는 그 사이를 `Eased`만큼 섞은 것 — 그림 · ID는 이미 끝 모습이라, 배경을 바꾸는 효과면 무대는 **새 배경**을 그리고 있다. 기본 섞기로 안 되는 전환은 `Before`의 것을 그 위에 덮고 진행도대로 걷어 낸다. 둘 다 읽기만 한다.
- `frame.Moving`은 **시작한 순서**다. 같은 종류가 겹치면 뒤의 것을 위에(순서를 더 높게) 그린다. 겹칠 수 있는 수만큼 순서 칸을 미리 잡고, 넘치면 그리지 않는다.
- 앞 배경 다시 그리기: `canvas.FitBackground(부품, live.Before)` — 무대 안 `SpriteRenderer` 부품을 그 모습의 배경과 같은 거리 · 자리 · 크기 · 그림 · 색으로 맞춘다(투명도는 그 뒤에 `color.a`에 곱한다). 앞 모습에 배경이 없으면 거짓을 돌려주고 부품을 비운다.

```csharp
foreach (var moving in frame.Moving)
{
    if (!(moving.Clip.Node is WipeEffect)) continue;
    var old = canvas.Part<SpriteRenderer>("앞 배경");                       // 무대 안
    if (!canvas.FitBackground(old, moving.Before)) continue;             // 앞 모습에 배경이 없었다
    old.sortingOrder = StageOrders.Background + 1;                       // 새 배경 바로 위
    old.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
    var keep = canvas.Part<SpriteMask>("남은 쪽", StageSpace.Overlay);     // 아직 안 걷힌 오른쪽만
    keep.sprite = canvas.White;
    var left = Mathf.Clamp01(moving.Eased);
    keep.transform.localPosition = canvas.OverlayPoint(new Vector2((left + 1f) * 0.5f, 0.5f));
    keep.transform.localScale = new Vector3((1f - left) * canvas.OverlaySize.x, canvas.OverlaySize.y, 1f);
    keep.isCustomRangeActive = true;
    keep.backSortingOrder = StageOrders.Background;
    keep.frontSortingOrder = StageOrders.Background + 1;
}
```

## 6. 카툰 컷 모양

카툰 프레임의 모양은 그림 한 장이다(등장 노드에서 대상을 컷으로 골랐을 때의 '모양' 칸 · `CutFrameState.sprite`). 그림의 **알파가 모양**이 되어 컷 안의 일러가 그 밖으로 잘리고, 그림 자체가 프레임 바탕으로 보인다(그림 색 × `tint`). 모양 그림이 없으면 네모 프레임.

- 새 모양 = 알파가 있는 그림 하나를 Sprite로 넣는다. 바탕을 `tint`로 물들이려면 흰색으로 칠한다. 임포트: Texture Type = Sprite(Single), 알파 투명, 밉맵 끔. 크기는 상관없다 — 무대가 프레임의 `size`에 맞춰 늘린다.
- 모양 둘레에 테두리를 더하려면 무대 층에서 그 장의 **+0 칸**(`canvas.FrameOrder(id)`)에 그린다 — 바탕 뒤라 테두리만 보이고 마스크에 잘리지 않는다. 어느 모양인지는 그림 이름으로 가린다. 본보기: 모듈의 `CutBurstOutlineLayer`(폭발 모양에 검은 테 — 그림은 편집기 `CutBurstSpriteMaker`가 만든다).
- 나타나는 · 사라지는 움직임은 등장 · 퇴장과 곡선으로.

## 7. 연출 묶음(코드 없음)

`EffectPresetAsset`: 효과 노드의 작은 그래프 — 장면에서는 노드 하나('연출 묶음')로 쓴다. 안에서 대상을 비운 효과는 묶음 노드의 '대상'을 가리킨다. 단 `EmptyLane = TweenLanes.Screen`인 칸은 묶음 안에서도 비우면 화면이다. '신호 내보내기' 노드의 이름이 묶음 노드의 나가는 점이 된다. 자주 쓰는 조합은 새 코드 대신 묶음으로(연출 탭의 "커스텀으로 저장").

## 8. 선택지 방식 · 버튼 모양 — 열린 목록

```csharp
[StoryEnumValue(typeof(ChoicePresentation), 100, "부채꼴")]
public sealed class FanPresenter : IChoicePresenter
{
    public bool HidesDialogue => false;                          // 대화 글상자를 숨기나
    public void Show(ChoiceView view)
    {
        foreach (var choice in view.Choices)
            view.Layer.Add(view.Button(choice));                 // 버튼 모양 틀을 따른다(잠김 · 비용 표시 포함)
    }
    public void Tick(ChoiceView view, float deltaTime) { }       // 매 프레임(무대 위 자리를 따라갈 때) — 실제 시간 초
}
```

- `ChoiceView`(UI Toolkit): `Layer`(화면 전체를 덮는 그릴 층 — 누름은 그 위에 놓은 것만 받는다) · `Node`(`ChoiceNode`) · `Choices`(`StoryChoice` — 글 · 잠김 · 대상) · `Prompt`(물음 글) · `Look` · `Stage`(무대 — 인물 · 소품의 화면 자리를 물을 때) · `Pick`(`Action<StoryChoice>`) · `Button(choice, small = false, look = null)` → `Button`.
- 방식은 받은 버튼의 크기 · 여백 · 자리를 인라인 스타일로 바꿔도 된다(인라인이 USS보다 먼저다).
- `HidesDialogue`가 참이면 글상자(물음 글 포함)가 숨는다 → 물음은 방식이 `Prompt`로 직접 띄운다.
- 버튼 모양: `[StoryEnumValue(typeof(ChoiceLook), 100, "이름")]` + `IChoiceLook.Make(StoryChoice choice, bool small, Action<StoryChoice> pick)` → `Button` — 뼈대는 `ChoiceUi.NewButton(choice, pick, 클래스…)`, 글은 `ChoiceUi.AddLabel`, 잠긴 까닭은 `ChoiceUi.AddLockNote`. 기본 모양의 클래스는 `story-ch-*`(대화 화면 USS가 모양을 준다 — 템플릿 `Dialogue.uss`).
- 새 방식의 기본 버튼 모양은 '글'. 본보기: 모듈의 `VerticalCardPresenter`.

## 9. 흐름 노드 · 조건 · 값 바꾸기

- **흐름 노드** `CustomFlowNode`(+ `[StoryNode]`): `string Run(SceneRunner runner)`가 돌려준 점으로 흐름이 이어진다(기본 점 `NextPort` — 갈래가 더 있으면 `Ports`를 고쳐 `PortInfo.FlowOut(id, 이름)`). 고른 점은 진행 기록에 남아 이어 하기 때 `Run`을 다시 부르지 않는다. [필수] `Run` 안에서 값을 바꾸지 않는다.
- **조건** `StoryCondition`: `bool Evaluate(IStoryValueReader values)` — 지도 분기 · 조건 분기 · 선택지 조건 칸에서 고를 수 있다.
- **값 바꾸기** `StoryChange`: `void Apply(IStoryValueWriter values)` — 안 되는 일이면 `StoryFailure(key, 글)`을 던진다(묶음 전체가 되돌려지고 그 멈춘 곳에 머문다).
- 셋 다 `[Serializable]` 클래스, 칸은 public 필드. `Summary`를 고쳐 쓰면 편집 화면에 짧게 보인다.
- **게임 규칙의 값을 바꾸는 값 바꾸기**: `values`가 `GameStoryValues`일 때(행동 안 — 혼자 하기 · 멀티 서버) 그 `Game`으로 규칙 함수를 부른다. 멀티 클라이언트가 먼저 해 볼 때는 다른 형식이 오므로 그때는 이야기 값만 다룬다(규칙 쪽 판정은 서버가 한다).

```csharp
[Serializable]
public sealed class ChangeAffection : StoryChange
{
    public string character = "";
    public int amount = 1;
    public override string Summary => $"{character} 호감도 {amount:+0;-0}";
    public override void Apply(IStoryValueWriter values)
    {
        if (values is GameStoryValues story) Rules.ChangeAffection(story.Game, character, amount);   // 규칙 함수(행동 직전 이벤트를 거친다)
    }
}
```

## 10. 게임과 잇기

- **`StoryLink`**(세션마다 하나 — `Bootstrap.RegisterRules`에서 `StoryRules.Link(session, new 내것())`, 규칙 쪽 `Code/Rules/Story/`): 잇지 않아도 장면 · 이벤트 · 분기 · 엔딩은 흐른다. 전투 · 프로젝트 노드는 누군가 `CompleteStoryNode`를 할 때까지 기다린다.

| 고쳐 쓰는 것 | 언제 · 할 일 |
|---|---|
| `Entered(game, entered)` | 지도의 새 노드에 들어섬(행동 안 — `StoryNodeEntered`를 쏘기 직전). 씬 정하기 · 전투 시작 |
| `Ended(game, ended)` | 엔딩에 닿음(행동 안). 타이틀로 |
| `ResultOf(game, node)` | 결과를 스스로 내는 노드(전투)의 결과 이름. null이면 `CompleteStoryNode`가 받은 결과. 아직 없으면 `Game.Fail` |
| `Retry(game, node, result)` | 그 결과에서 나가는 선이 없다 — 참이면 그 노드에 다시 들어선다(전투 다시 하기) |
| `Abandon(game)` | 개발 도구가 다른 노드로 건너뜀 — 하던 것을 결과 없이 그만둔다 |
| `Resumed(game, node)` | 판을 불러온 뒤 지금 노드가 장면이 아니다 — 그 노드를 다시 연다(행동 밖) |
| `Attached(host, subscriptions)` | 이야기 창구가 열림 — 흐름 지점(`host.Flow.Mark(종류, 이름)`)처럼 창구에 물릴 것을 건다(목록에 넣은 구독은 창구와 함께 닫힌다) |

- **지도 노드** `MapRequestNode`(+ `[StoryNode(…, Graphs = GraphKinds.Map)]`): `Results`(나가는 결과 이름들) · `CreateRequest()`(`new CustomRequest("종류")` — 더 실을 것이 있으면 상속). 들어서면 화면 쪽은 `StoryHost.CustomEntered`(`entered.target` · 노드는 `StoryRules.CurrentNode(game)`)를 받고, 끝나면 `CompleteStoryNode { result }`.
- **`StageLook`**(무대의 그리는 방식 — 게임 값이 아니다): `NewGrade`(`Func<Camera, IStageGrade>` — 무대 카메라에 화면 보정을 걸어 돌려준다. `Set(bool)`은 배경 그림이 있을 때만 켠다) · `CharacterMaterial`(인물 그림 재질) · `MarkCharacter`(무대가 만든 인물 재질에 프로젝트 표시). 게임과 편집기 미리보기가 같은 무대를 쓰므로 `[RuntimeInitializeOnLoadMethod]`와 편집기 `[InitializeOnLoadMethod]` 둘 다에서 건다.
- **실행기 이벤트**(`SceneRunner`): `LineEntered` · `ChoiceShown` · `ChoicePicked` · `Signaled`('신호 보내기'의 이름) · `EffectStarted`(재생에서만) · `ValuesRequested` · `LineRead` · `Failed` · `Ended` · `ProgressChanged`. 게임 코드가 그래프에 반응할 때는 '신호 보내기' + `Signaled`가 기본이다.
- **앞 장면의 무대 이어받기**: 지도의 장면 노드 `inheritStage`를 켠 장면만 바로 앞에 끝난 장면의 끝 모습에서 시작한다. 실행기는 `Start(scene, entryId, from)` · `Restore(scene, progress, from)`의 `from`에서 시작하고, 끝난 장면의 끝 모습은 `State`, 그 기록은 `LastProgress`다. 무대는 저장하지 않는다 — 창구가 끝난 장면의 기록(`StoryState.carry`)으로 `EndLook`을 조용히 다시 밟아 세운다. 편집 화면 · 검사는 `StageCarry`(`Sources` · `Inherited` · `Needs` · `Gaps`)를 쓴다.
- **게임 화면(씬) 사이 전환**: `ISceneTransition { IEnumerator Cover(); IEnumerator Reveal(); void Clear(); }` — `Cover`가 끝나면 화면이 완전히 덮여 있어야 하고, `Clear`는 도중에 멈춰도 덮개를 치운다. 실제 시간(`Time.unscaledDeltaTime`)으로. `SceneTransitions.Current = new 내전환();`으로 갈아 끼운다. 씬을 바꾸지 않는 덮기는 `SceneTransitions.Covered(할 일)`. 장면 그래프 안의 전환은 이것이 아니라 5.4.

## 11. 확인하는 법

- 씬 모니터의 연출 탭: 노드 메뉴에 새 노드가 뜨고, 미리보기가 게임과 같은 무대로 그린다(무대 층 포함). 시각을 끌어 진행 중 모습을 본다. AI는 `Monitor.request`의 `topen` · `tadd` · `tset` · `tplay` · `trecord`로 짜고 굽는다(`Modules/Dialogue.md` 3절).
- 테스트(그래픽 없이): 장면을 코드로 짓고 시간표로 그 순간의 모습을 잰다.

```csharp
var scene = ScriptableObject.CreateInstance<SceneGraphAsset>();
var graph = scene.graph;
var entry = graph.Add(new EntryNode());
var line = graph.Add(new LineNode { text = "가" });
graph.Connect(entry.guid, EntryNode.NextPort, line.guid, GraphNode.FlowInPort);
var tint = graph.Add(new ScreenTintEffect { duration = 1f, ease = Ease.Linear });
graph.Connect(entry.guid, EntryNode.StartedPort, tint.guid, EffectNode.PlayPort);   // 장면 시작에 재생
var frame = TweenTrack.Build(scene).Evaluate(0.5f);
Assert.AreEqual(0.15f, frame.State.Custom("screenTint").number, 1e-4f);              // 0 → 0.3의 절반
Assert.AreEqual(1, frame.Moving.Count);
```

- 흐름 · 값: `new SceneRunner { ClickCooldown = 0, Values = new StoryValueBag() }`로 `Start` · `Advance` · `Choose`를 부르고 `Line` · `Phase` · `LastEnd.Result`를 잰다. 지도까지: `new StoryHost(session)`(무대 없이) + `session.Do(new StartStory())`.
- 시험 클래스에는 `[StoryNode]` · `[StoryEnumValue]` · `IStageLayer`를 붙이지 않는다(편집 화면 메뉴에 끼어든다) — 시험할 출구 클래스는 게임 코드에 둔다.

## 12. 편집기 확장

- **씬 모니터 쪽** `SceneMonitorExtension`(편집기 — `[InitializeOnLoadMethod]`에서 `SceneMonitorExtensions.Register(new 내것())`): 프로젝트 씬(전투 …)이 돌 때의 모니터링 화면.

| 고쳐 쓰는 것 | 뜻 |
|---|---|
| `Key` · `Title` | 쪽의 키(원격 명령이 부르는 이름) · 보이는 이름 |
| `IsActive(session)` | 지금 이 씬이 돌고 있나(이야기보다 먼저 본다) |
| `Page(session, host, options)` | 판 · 인스펙터 · 행동을 담은 `MonitorPage` |
| `NoWire(node, result)` | 프로젝트 노드의 결과에 선이 없을 때 일어나는 일의 글 |
| `StoryPage(page, session, node)` | 지도가 프로젝트 노드에 있을 때 이야기 쪽에 더할 상태 · 버튼 |
| `MapResult(line, game, node, result, next)` | 지도 표의 '결과' 줄 버튼(참이면 기본 버튼 대신) |
| `CollectReads(game, node, reads)` | 지금 노드가 보는 이야기 값(`SceneMonitor.Collect`로) |
| `Record(table, game)` | '기록' 표에 줄 더하기 |

- **시험 장면** `StageDemos`(편집기): `Scenes`(이름 → 메모리의 장면) · `Maps`(이름 → 그 장면을 품은 지도 — 이어받기를 보일 때) · `Commands`(원격 명령 `stage …`). 걸면 연출 탭의 '@이름'과 원격 명령으로 에셋 없이 새 노드 · 층을 열어 보고 찍는다. 미리보기 무대는 `PreviewStage`.

## 13. 하지 말 것

- 코어 enum(`Ease` · `ChoicePresentation` · `ChoiceLook`)에 값을 더하거나, `StageState` · 무대 코드 · 실행기를 고치지 않는다 — 열린 목록 · 프로젝트 값 · 무대 층으로.
- 층에서 앞 프레임 · 실제 시간 · `Update`에 기대지 않는다. `frame.State` · `Before` · `After`와 `FigureOf`가 준 뿌리를 바꾸지 않는다. 무대가 그린 것의 자식을 이름 · 구조로 뒤지거나 고치지 않는다(그려진 크기를 읽는 `Renderer.bounds`만 예외).
- 미리보기(`LiveOutput` 거짓)에서 소리 · 프리팹을 내지 않는다.

## 14. 형식 한눈에

```csharp
[StoryNode(string name)]  { string Category; GraphKinds Graphs = Scene; int Order; string Color; bool Hidden; }   // GraphKinds: Scene · Preset · SceneAndPreset · Map
[StoryField(string name)] { bool Lane; string EmptyLane; bool Invert; string Choices; string Steps; }
static class StoryChoices { const string Actor = "actor", Expression = "expression", OnStage = "onStage"; }
static class TweenLanes { const string Speaker = "화자", Screen = "화면", Sound = "소리"; }
abstract class EffectNode : GraphNode {
    float delay = 0; float duration = 0.4f; Ease ease = Ease.OutQuad; bool blockInput = true; List<ProgressMark> marks;
    virtual bool IsState => false; virtual bool HasDuration => true; virtual string Summary { get; }
    virtual void ApplyTo(StageState state, EffectContext context);
    virtual float Length => duration; virtual bool Staged => false; virtual bool ShowsField(string field) => true; virtual string ParentOf(string field) => null;
    virtual void ApplyAt(StageState state, EffectContext context, float progress, float since);
    const string PlayPort, StartedPort, DonePort; virtual IEnumerable<PortInfo> Ports { get; } }
abstract class TweenNode : EffectNode { string target; protected string Who { get; }
    protected abstract void Apply(ActorState a); Apply(PropState p); Apply(CutFrameState f); Apply(CutContentState c); }
abstract class PresetNode : EffectNode { const string Category = "연출"; string target; protected string Who; protected float TimeAt(float progress); }
sealed class EnterPreset · ExitPreset · MotionPreset · MotionRelease : PresetNode
enum PresetFeel { Short, Normal, Slow, Custom }  static class PresetFeels { const float Short = 0.05f, Normal = 0.2f, Slow = 0.35f; static float Seconds(PresetFeel feel, float custom); }
static class PresetUnits { static float Tween(float time, float start, float length, Ease ease); static Vector2 Toward(StageSide side); }
struct StageTarget { static StageTarget Find(StageState state, string id); bool Found; float Alpha, Scale, X, Y, Rotation; Color Tint; void Nudge(Vector2 by); void Remove(StageState state); }
static class StageLoops { static void Set(…); static void Release(StageState state, string target, LoopKind? kind = null); static void Apply(StageState state, float clock); }
static class StageBackDim { const string Key = "backDim"; static void Set(StageState state, string target, BackDimRange range, float depth); static void Clear(StageState state); }
static class StageShake { static Vector2 At(float time, float progress, float strength, ShakeAxes axes, ShakeEnd end, bool random); }
static class StagePlate { static void Set(StageState state, Color color, float alpha); static bool Read(StageState state, out Color color); }
sealed class EffectContext { string Speaker; string Target; string Resolve(string id); }
sealed class TweenFrame { float Time; float Clock; StageState State; List<TweenLive> Live; List<TweenLive> Moving; List<TweenClip> Started; }
sealed class TweenLive  { TweenClip Clip; float Progress; float Eased; StageState Before; StageState After; }   // Before · After는 Moving에서만
sealed class TweenClip  { GraphNode Node; EffectContext Context; float Start; float Duration; }
sealed class TweenTrack { static TweenTrack Build(SceneGraphAsset scene, string entryId = "start", Func<GraphNode, string> pick = null,
    float typingSpeed = 30f, float expressionChange = 0f); TweenFrame Evaluate(float time); }
sealed class StageState { … 3절 …; CustomStateValue Custom(string key, bool create = false); ActorState Actor(string id); PropState Prop(string id);
    CutFrameState Frame(string id); StageState Clone(); }
static class Easing { static float Apply(Ease ease, float t); }
interface IStoryEase { float Evaluate(float t); }
[StoryEnumValue(Type list, int value, string name)]                                              // 클래스에, 번호 100부터
static class StoryEnums { const int FirstProjectValue = 100; string NameOf(Type list, int value); T Instance<T>(Type list, int value) where T : class; }
interface IStageLayer { void Draw(TweenFrame frame, IStageCanvas canvas); }
enum StageSpace { Stage, Overlay }
interface IStageCanvas {
    Camera Camera { get; } bool LiveOutput { get; } float ViewHeight { get; } Sprite White { get; }
    Vector3 StagePoint(Vector2 screen, float depth); Vector3 OverlayPoint(Vector2 screen); Vector2 OverlaySize { get; }
    Transform FigureOf(string id); int FrameOrder(string frameId); bool FitBackground(SpriteRenderer part, StageState state);
    bool TargetPoint(StageState state, string id, float up, out Vector3 point);
    T Part<T>(string key, StageSpace space = StageSpace.Stage) where T : Component; }
static class StageOrders { Background = -100; Standing = 0; Illustration = 500; Frames = 1000; FrameBand = 20; Dim = 3000; Flash = 3100; Letterbox = 3200; Caption = 3300; }
abstract class CustomFlowNode : GraphNode { const string NextPort = "next"; abstract string Run(SceneRunner runner); }
abstract class StoryCondition { abstract bool Evaluate(IStoryValueReader values); virtual string Summary; }
abstract class StoryChange { abstract void Apply(IStoryValueWriter values); virtual string Summary; }      // StoryFailure(string key, string message)
interface IStoryValueReader { double GetNumber(string name); bool GetFlag(string name); }
interface IStoryValueWriter : IStoryValueReader { void SetNumber(string name, double value); void SetFlag(string name, bool value); }
sealed class GameStoryValues : IStoryValues, IStoryValueWriter { GameApi Game; }
abstract class MapRequestNode : MapNode { abstract IEnumerable<string> Results { get; } abstract StoryRequest CreateRequest(); static string ResultPort(string result); }
class CustomRequest : StoryRequest { string Kind; MapNode Node; bool Resumed; }
abstract class StoryLink { … 10절 … }   static class StoryRules { static void Link(GameSession s, StoryLink l); static StoryState State(GameApi g); static StoryRecord Record(GameApi g); static MapNode CurrentNode(GameApi g); static bool HasWire(GameApi g, string result); }
interface IStoryCharacter { string Id; Sprite SpriteOf(string expression); IEnumerable<string> ExpressionIds; float Height; float PictureHeight; }   static class StoryCharacters { static IStoryCharacter Find(string id); }
interface IStageGrade : IDisposable { void Set(bool on); }   static class StageLook { Func<Camera, IStageGrade> NewGrade; Func<Material> CharacterMaterial; Action<Material> MarkCharacter; }
// 화면
interface IChoicePresenter { bool HidesDialogue { get; } void Show(ChoiceView view); void Tick(ChoiceView view, float deltaTime); }
interface IChoiceLook { Button Make(StoryChoice choice, bool small, Action<StoryChoice> pick); }
sealed class ChoiceView { VisualElement Layer; ChoiceNode Node; IReadOnlyList<StoryChoice> Choices; string Prompt; ChoiceLook Look; StoryStage Stage;
    Action<StoryChoice> Pick; Button Button(StoryChoice choice, bool small = false, ChoiceLook? look = null); }
interface ISceneTransition { IEnumerator Cover(); IEnumerator Reveal(); void Clear(); }         // SceneTransitions.Current = … · Around · Covered
static Sprite StoryStage.SpriteOf(ActorState actor);
static class StoryDriver { static StoryHost Host; static StoryStage Stage; static bool InStoryScene; static void Attach(GameSession s, string storyScene = "", Action<StoryHost> setup = null); }
// 편집기
static class StoryFieldChoices { delegate void Fill(string owner, List<(string value, string label)> into); static void Register(string choices, Fill fill); }
abstract class SceneMonitorExtension { … 12절 … }   static class SceneMonitorExtensions { static void Register(SceneMonitorExtension e); }
static class StageDemos { Func<string, SceneGraphAsset> Scenes; LooseMap Maps; Func<string, string> Commands; }
```
