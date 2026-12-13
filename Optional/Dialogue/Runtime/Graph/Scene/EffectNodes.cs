using System;
using System.Collections.Generic;
using UnityEngine;

namespace GBible.Dialogue
{
    // 효과 하나가 진행 중 내는 신호 지점(예: 50%).
    [Serializable]
    public sealed class ProgressMark
    {
        [HideInInspector] public string id = StoryIds.NewId();
        [Range(0, 100)] public float percent = 50f;
    }

    // 연출 효과. '재생' 신호를 받으면 delay 뒤 시작해 duration 동안 진행하고, 시작 · 진행 지점 · 완료 때 신호를 낸다.
    // 그 신호에 다른 효과를 이어 체인을 만든다.
    //  · 상태 효과(IsState): 유지되는 모습을 바꾼다(ApplyTo = 끝 모습). 진행 중인 모습은 시간표가 앞뒤 모습 사이를 곡선대로 섞어 계산한다(TweenTrack).
    //  · 한 번짜리 효과: 흔들기 · 효과음처럼 한 번 일어나고 끝난다. 조용히 지나갈 때(건너뛰기 · 이어 하기)는 내지 않는다.
    // 프로젝트는 EffectNode를 상속하고 [StoryNode]를 붙여 자기 효과를 더한다(유지되는 값은 state.Custom에 적는다).
    [Serializable]
    public abstract class EffectNode : GraphNode
    {
        public const string PlayPort = "play";
        public const string StartedPort = "started";
        public const string DonePort = "done";
        public const string MarkPrefix = "mark:";

        // 시작 전 기다림(초).
        [StoryField("지연")] [Min(0)] public float delay;
        // 진행 시간(초).
        [StoryField("시간")] [Min(0)] public float duration = 0.4f;
        [StoryField("곡선")] public Ease ease = Ease.OutQuad;
        // 진행 신호 지점(% — 점이 하나씩 생긴다).
        public List<ProgressMark> marks = new List<ProgressMark>();
        // 예전 값('다음 대사로 넘어가도 계속'). 이제 아무 일도 하지 않는다 — 시간표의 토막은 차례로 이어져, 넘기기 단위의 트윈은 다음 순간이 오기 전에 끝난다.
        // 지난 에셋을 그대로 읽으려고 남겨 둔다.
        public bool keepAcrossLines;
        // 진행 중 클릭 막기(효과 시간 보장). 끄면 클릭이 이 효과를 끝 모습으로 건너뛴다.
        // 편집 화면에는 뒤집어 '넘길 수 있음'으로 보인다(넘기기 단위의 트윈마다 넘길 수 있는지).
        [StoryField("넘길 수 있음", Invert = true)] public bool blockInput = true;

        public virtual bool IsState => false;
        public virtual bool HasDuration => true;

        // 시간표에 놓이는 길이(초). 길이를 스스로 셈하는 노드(연출 프리셋 — 느낌 · 방식이 정한다)는 고쳐 쓴다.
        public virtual float Length => Mathf.Max(0f, duration);

        // 진행 중의 모습을 스스로 적는 상태 효과(안에서는 트윈 여러 개의 묶음, 그래프에서는 노드 하나).
        // 거짓(기본)이면 시간표가 앞 모습과 끝 모습(ApplyTo) 사이를 곡선대로 섞는다. 참이면 ApplyAt이 그 순간의 모습을 적는다.
        public virtual bool Staged => false;

        // Staged일 때: 진행도(0~1 — 길이에 대한 시간 비율 그대로)의 모습을 state에 적는다. 1이면 끝 모습(유지되는 모습).
        // since = 이 효과가 시작한 시각(되풀이 모션의 기준 — TweenFrame.Clock과 같은 시계). 같은 입력에 늘 같은 결과여야 한다.
        public virtual void ApplyAt(StageState state, EffectContext context, float progress, float since) => ApplyTo(state, context);

        // Staged일 때 frame.Moving에 적히는 '섞인 정도'(무대가 앞 그림 · 새 그림을 겹쳐 바꿀 때 읽는다).
        public virtual float MixAt(float progress) => progress;

        // 편집 화면: 그 칸(코드 이름)을 지금 띄우나. 고른 값에 따라 쓰는 칸이 다른 노드는 고쳐 쓴다(숨은 칸의 값은 그대로 남는다).
        public virtual bool ShowsField(string field) => true;
        // 그 칸이 딸린 칸이면 부모 칸의 이름(편집 화면이 부모 바로 아래에 들여 보인다). 아니면 null.
        public virtual string ParentOf(string field) => null;

        // 상태 효과: 끝 모습을 state에 적는다.
        public virtual void ApplyTo(StageState state, EffectContext context)
        {
        }

        public override IEnumerable<PortInfo> Ports
        {
            get
            {
                yield return PortInfo.SignalIn(PlayPort, "재생");
                yield return PortInfo.SignalOut(StartedPort, "시작");
                foreach (var mark in marks)
                    yield return PortInfo.SignalOut(MarkPrefix + mark.id, $"{mark.percent:0.#}%");
                yield return PortInfo.SignalOut(DonePort, "완료");
            }
        }
    }

    // 효과가 가리키는 대상을 푸는 데 필요한 것.
    public sealed class EffectContext
    {
        // 지금 대사의 화자.
        public string Speaker = "";
        // 연출 묶음의 대상(묶음 안에서 대상을 비운 효과가 가리킨다). 묶음 밖이면 null.
        public string Target;

        // 대상 칸을 비운 효과는 묶음의 대상, 없으면 지금 화자를 가리킨다.
        public string Resolve(string id) => !string.IsNullOrEmpty(id) ? id : !string.IsNullOrEmpty(Target) ? Target : Speaker;

        public EffectContext With(string target) => new EffectContext { Speaker = Speaker, Target = target };
    }

    // ── 상태 효과: 화면 ───────────────────────────────────────

    // 배경을 바꾸는 방식. 그리는 것은 무대 층(BackgroundChangeLayer)이다 — 자료에는 끝 모습(새 배경)만 남는다.
    public enum BackgroundWay
    {
        // 길이 0 — 한 번에 바뀐다.
        [InspectorName("Cut")] Cut,
        // 앞 배경이 새 배경 위에서 옅어진다.
        [InspectorName("페이드")] Fade,
        // 화면 전체가 검게 덮였다가(유지) 새 배경으로 열린다.
        [InspectorName("검정 거쳐")] Black,
        // 앞 배경을 부드러운 가장자리로 밀어낸다.
        [InspectorName("와이프")] Wipe,
    }

    [Serializable, StoryNode("배경", Category = "화면", Graphs = GraphKinds.SceneAndPreset)]
    public sealed class BackgroundEffect : EffectNode
    {
        // 배경 ID(장소 등)와 예외 그림(있으면 ID 대신).
        [StoryField("배경")] public string background = "";
        [StoryField("그림")] public Sprite sprite;
        [StoryField("방식")] public BackgroundWay way = BackgroundWay.Fade;
        // 와이프: 어느 쪽부터 밀어내나.
        [StoryField("어디서")] public StageSide wipeFrom = StageSide.Left;
        // 검정 거쳐: 검은 화면이 머무는 시간(초 — 진행 시간 안).
        [StoryField("검은 화면 유지", Steps = "없음=0|짧게=0.2|길게=0.6")] [Min(0)] public float blackHold;
        // 이 장면에서만 다르게 쓸 지평선 높이(화면 자리의 세로, 아래가 0). 미리보기에 뜬 선을 끌어 맞춘다.
        // '설정대로'면 그 그림의 DB › 대화 배경 값, 그 항목이 없으면 이야기 설정의 눈높이.
        [StoryField("지평선", Steps = "설정대로=-1")] public float horizon = -1f;
        // 예전 값(쓰지 않는다 — 방식의 '검정 거쳐'가 대신한다). 지난 에셋을 그대로 읽으려고 남겨 둔다.
        public bool viaBlack;

        public override bool IsState => true;
        public override bool HasDuration => way != BackgroundWay.Cut;
        public override float Length => way == BackgroundWay.Cut ? 0f : base.Length;
        public override string Summary => !string.IsNullOrEmpty(background) ? background : sprite != null ? sprite.name : "없음";

        public override bool ShowsField(string field)
        {
            switch (field)
            {
                case nameof(wipeFrom): return way == BackgroundWay.Wipe;
                case nameof(blackHold): return way == BackgroundWay.Black;
                default: return base.ShowsField(field);
            }
        }

        public override string ParentOf(string field) => field == nameof(wipeFrom) || field == nameof(blackHold) ? nameof(way) : base.ParentOf(field);

        // 검정 거쳐: 진행도(시간 비율)에서 검은 막의 세기(0~1)와, 그때 보일 배경이 새것인가.
        public float BlackAt(float progress, out bool swapped)
        {
            var whole = Mathf.Max(0.0001f, Length);
            var hold = Mathf.Min(blackHold, whole);
            var side = (whole - hold) * 0.5f;
            var time = Mathf.Clamp01(progress) * whole;
            swapped = time >= side + hold * 0.5f;
            if (side <= 0f) return progress < 1f ? 1f : 0f;
            if (time < side) return Easing.Apply(ease, time / side);
            if (time <= side + hold) return 1f;
            return 1f - Easing.Apply(ease, (time - side - hold) / side);
        }

        public override void ApplyTo(StageState state, EffectContext context)
        {
            state.background = background;
            state.backgroundSprite = sprite;
            state.horizon = horizon;
        }
    }

    // 어둡게 하는 범위.
    public enum DimRange
    {
        // 화면 전체(컷 · 풀일러까지).
        [InspectorName("화면 전체")] Screen,
        // 배경만(스탠딩 · 컷은 그대로).
        [InspectorName("배경만")] Background,
        // 고른 대상의 뒤 전부(대상이 컷이면 그 컷 밑의 것 모두, 스탠딩 · 소품이면 배경).
        [InspectorName("대상 뒤")] Behind,
    }

    [Serializable, StoryNode("어둡게", Category = "화면", Graphs = GraphKinds.SceneAndPreset)]
    public sealed class DimEffect : EffectNode
    {
        [StoryField("범위")] public DimRange range = DimRange.Screen;
        [StoryField("대상", Choices = StoryChoices.OnStage)] public string behind = "";
        [StoryField("세기", Steps = "풀기=0|약=0.3|중=0.5|강=0.8")] [Range(0, 1)] public float amount = 0.5f;

        public override bool IsState => true;
        public override string Summary => range == DimRange.Screen ? $"{amount:0.##}" : $"{(range == DimRange.Background ? "배경" : "대상 뒤")} {amount:0.##}";
        public override bool ShowsField(string field) => field == nameof(behind) ? range == DimRange.Behind : base.ShowsField(field);
        public override string ParentOf(string field) => field == nameof(behind) ? nameof(range) : base.ParentOf(field);

        public override void ApplyTo(StageState state, EffectContext context)
        {
            if (range == DimRange.Screen)
            {
                state.dim = amount;
                return;
            }
            // 대상 뒤 · 배경만은 '등장'의 딤과 같은 자리(무대에 하나) — 세기 0이면 푼다.
            if (amount <= 0f) StageBackDim.Fade(state, 0f);
            else StageBackDim.Set(state, range == DimRange.Behind ? context.Resolve(behind) : "", range == DimRange.Behind ? BackDimRange.Behind : BackDimRange.Background, amount);
        }
    }

    [Serializable, StoryNode("레터박스", Category = "화면", Graphs = GraphKinds.SceneAndPreset)]
    public sealed class LetterboxEffect : EffectNode
    {
        // 위아래 띠 두께(화면 높이 비율).
        [StoryField("두께")] [Range(0, 0.5f)] public float thickness = 0.1f;

        public override bool IsState => true;
        public override string Summary => $"{thickness:0.##}";
        public override void ApplyTo(StageState state, EffectContext context) => state.letterbox = thickness;
    }

    // 카메라를 어디에 맞추나.
    public enum CameraAim
    {
        [InspectorName("직접 좌표")] Point,
        // 지금 무대에 있는 대상(비우면 화자). 대상이 움직이면 따라간다.
        [InspectorName("대상")] Target,
        // 처음 자리로(옮김 0 · 확대 100%).
        [InspectorName("원래대로")] Reset,
    }

    [Serializable, StoryNode("카메라", Category = "화면", Graphs = GraphKinds.SceneAndPreset)]
    public sealed class CameraEffect : EffectNode
    {
        [StoryField("맞출 곳")] public CameraAim aim = CameraAim.Point;
        [StoryField("대상", Choices = StoryChoices.OnStage)] public string target = "";
        [StoryField("얼마나 가까이")] public CameraFraming framing = CameraFraming.Upper;
        // 옮김(x · y는 화면 비율, z는 앞뒤 — 깊이를 끄면 z는 쓰이지 않는다).
        [StoryField("옮김")] public Vector3 offset;
        // 확대 %(100 = 원래 크기).
        [StoryField("확대 %", Steps = "원래=100|조금=115|가까이=150|아주 가까이=200")] [Min(10)] public float zoomPercent = 100f;

        public override bool IsState => true;
        public override string Summary => aim == CameraAim.Reset ? "원래대로" : aim == CameraAim.Target ? $"{(string.IsNullOrEmpty(target) ? "화자" : target)} · {PresetNode.NameOf(framing)}" : $"{zoomPercent:0}%";

        public override bool ShowsField(string field)
        {
            switch (field)
            {
                case nameof(target):
                case nameof(framing): return aim == CameraAim.Target;
                case nameof(offset): return aim == CameraAim.Point;
                case nameof(zoomPercent): return aim == CameraAim.Point || (aim == CameraAim.Target && framing == CameraFraming.Custom);
                default: return base.ShowsField(field);
            }
        }

        public override string ParentOf(string field)
        {
            switch (field)
            {
                case nameof(target):
                case nameof(framing):
                case nameof(offset): return nameof(aim);
                case nameof(zoomPercent): return aim == CameraAim.Target ? nameof(framing) : nameof(aim);
                default: return base.ParentOf(field);
            }
        }

        public override void ApplyTo(StageState state, EffectContext context)
        {
            switch (aim)
            {
                case CameraAim.Target:
                    state.cameraTarget = context.Resolve(target);
                    state.cameraFraming = framing;
                    if (framing == CameraFraming.Custom) state.cameraZoom = zoomPercent / 100f;
                    break;
                case CameraAim.Reset:
                    state.cameraTarget = "";
                    state.cameraPosition = Vector3.zero;
                    state.cameraZoom = 1f;
                    break;
                default:
                    state.cameraTarget = "";
                    state.cameraPosition = offset;
                    state.cameraZoom = zoomPercent / 100f;
                    break;
            }
        }
    }

    [Serializable, StoryNode("초점", Category = "화면", Graphs = GraphKinds.SceneAndPreset)]
    public sealed class FocusEffect : EffectNode
    {
        [StoryField("방식")] public FocusMode mode = FocusMode.Target;
        // '고른 대상'일 때: 인물 · 소품 ID(비우면 지금 화자).
        [StoryField("초점 대상", Choices = StoryChoices.OnStage)] public string target = "";
        // '거리 지정'일 때.
        [StoryField("거리")] public float depth;

        public override bool IsState => true;
        public override string Summary => mode == FocusMode.Target ? (string.IsNullOrEmpty(target) ? "화자" : target) : mode.ToString();

        public override void ApplyTo(StageState state, EffectContext context)
        {
            state.focusMode = mode;
            state.focusTarget = mode == FocusMode.Target ? context.Resolve(target) : "";
            state.focusDepth = mode == FocusMode.Depth ? depth : 0f;
        }
    }

    // 깊이 켜고 끄기. 끄면 모두 한 평면에 선다(예전 방식).
    [Serializable, StoryNode("깊이 켜기 · 끄기", Category = "화면", Graphs = GraphKinds.SceneAndPreset)]
    public sealed class DepthToggleEffect : EffectNode
    {
        [StoryField("켜기")] public bool on = true;

        public override bool IsState => true;
        public override string Summary => on ? "켜기" : "끄기";
        public override void ApplyTo(StageState state, EffectContext context) => state.depthEnabled = on;
    }

    // ── 상태 효과: 인물(스탠딩) ───────────────────────────────

    // 표정 바꾸기: 대사의 표정 칸이 건다(노드 메뉴에는 없다 — 그래프에서 표정을 바꿀 때는 등장의 방식 "크로스"). 무대에 없는 인물이면 아무것도 하지 않는다.
    [Serializable]
    public sealed class ActorExpressionEffect : EffectNode
    {
        [StoryField("인물", Lane = true)] public string actor = "";
        [StoryField("표정", Choices = StoryChoices.Expression)] public string expression = "";
        [StoryField("그림")] public Sprite sprite;

        public override bool IsState => true;
        public override string Summary => $"{(string.IsNullOrEmpty(actor) ? "화자" : actor)} · {expression}";

        public override void ApplyTo(StageState state, EffectContext context)
        {
            var found = state.Actor(context.Resolve(actor));
            if (found == null) return;
            found.expression = expression;
            found.sprite = sprite;
        }
    }

    // ── 상태 효과: 풀일러 ─────────────────────────────────────

    [Serializable, StoryNode("풀일러 보이기", Category = "컷", Graphs = GraphKinds.SceneAndPreset)]
    public sealed class IllustrationShowEffect : EffectNode
    {
        // 그림 ID(본 그림 기록 등에 쓴다. 비워도 된다).
        [StoryField("그림 ID")] public string illustrationId = "";
        [StoryField("그림")] public Sprite sprite;

        public override bool IsState => true;
        public override string Summary => !string.IsNullOrEmpty(illustrationId) ? illustrationId : sprite != null ? sprite.name : "없음";

        public override void ApplyTo(StageState state, EffectContext context)
        {
            // 새 그림은 처음 구도(옮김 0 · 확대 100%)에서 시작한다. 같은 그림을 다시 보이면 구도는 그대로.
            if (!state.illustrationShown || state.illustration != sprite || state.illustrationId != illustrationId)
            {
                state.illustrationOffset = Vector2.zero;
                state.illustrationZoom = 1f;
            }
            state.illustrationShown = true;
            state.illustrationId = illustrationId;
            state.illustration = sprite;
        }
    }

    // 풀일러의 구도: 옮김과 확대를 끝 값으로 — 팬(긴 시간 · 일정하게) · 한 인물 쪽으로 확대 · 넓게 ↔ 가까이.
    [Serializable, StoryNode("풀일러 움직이기", Category = "컷", Graphs = GraphKinds.SceneAndPreset)]
    public sealed class IllustrationMoveEffect : EffectNode
    {
        // 그림이 움직이는 만큼(화면 비율 — 오른쪽 · 위가 +). 그림의 오른쪽을 보려면 왼쪽(−)으로 옮긴다.
        [StoryField("옮김")] public Vector2 offset;
        [StoryField("확대 %", Steps = "원래=100|조금=115|가까이=150|아주 가까이=200")] [Min(10)] public float zoomPercent = 100f;

        public IllustrationMoveEffect() { duration = 0.6f; }

        public override bool IsState => true;
        public override string Summary => $"{zoomPercent:0}%";

        public override void ApplyTo(StageState state, EffectContext context)
        {
            state.illustrationOffset = offset;
            state.illustrationZoom = Mathf.Max(0.1f, zoomPercent / 100f);
        }
    }

    [Serializable, StoryNode("풀일러 지우기", Category = "컷", Graphs = GraphKinds.SceneAndPreset)]
    public sealed class IllustrationHideEffect : EffectNode
    {
        public override bool IsState => true;

        public override void ApplyTo(StageState state, EffectContext context)
        {
            state.illustrationShown = false;
            state.illustrationId = "";
            state.illustration = null;
            state.illustrationOffset = Vector2.zero;
            state.illustrationZoom = 1f;
        }
    }

    // ── 상태 효과: 소리 ───────────────────────────────────────

    [Serializable, StoryNode("배경 음악", Category = "소리", Graphs = GraphKinds.SceneAndPreset)]
    public sealed class BgmEffect : EffectNode
    {
        public BgmEffect()
        {
            blockInput = false;
        }

        // 비우면 멈춤. 진행 시간이 페이드다.
        [StoryField("소리")] public AudioClip clip;
        [StoryField("음량")] [Range(0, 1)] public float volume = 1f;

        public override bool IsState => true;
        public override string Summary => clip != null ? clip.name : "멈춤";

        public override void ApplyTo(StageState state, EffectContext context)
        {
            state.musicSet = true;
            state.music = clip;
            state.musicVolume = volume;
        }
    }

    // 실행기가 화자가 바뀔 때 만든다(노드 메뉴에는 없다): 무대의 화자 = 초점의 기본 대상을 바꾼다.
    [Serializable]
    public sealed class SpeakerChangeEffect : EffectNode
    {
        public string speaker = "";

        public SpeakerChangeEffect()
        {
            duration = 0.2f;
            blockInput = false;
        }

        public override bool IsState => true;
        public override void ApplyTo(StageState state, EffectContext context) => state.speaker = speaker ?? "";
    }

    // ── 한 번짜리 효과 ────────────────────────────────────────

    [Serializable, StoryNode("효과음", Category = "소리", Graphs = GraphKinds.SceneAndPreset)]
    public sealed class SfxEffect : EffectNode
    {
        public SfxEffect()
        {
            blockInput = false;
        }

        [StoryField("소리")] public AudioClip clip;
        [StoryField("음량")] [Range(0, 1)] public float volume = 1f;

        public override bool HasDuration => false;
        public override string Summary => clip != null ? clip.name : "없음";
    }

    // 흔들림이 어떻게 끝나나(잰 충격 흔들림은 같은 세기로 떨다 뚝 멎는다).
    public enum ShakeEnd
    {
        [InspectorName("잦아듦")] Fade,
        [InspectorName("뚝 멎음")] Cut,
    }

    public enum ShakeAxes
    {
        [InspectorName("가로 · 세로")] Both,
        [InspectorName("가로만")] Across,
        [InspectorName("세로만")] Up,
    }

    // 흔들림의 그 순간 자리(화면 높이 비율). 같은 시각이면 늘 같은 값이다 — 되감기 · 미리보기가 같은 그림을 낸다.
    public static class StageShake
    {
        // 불규칙: 이 간격(초)마다 새 값을 잡아 그 사이를 잇는다(잰 값 — 초당 5 ~ 6번 방향이 바뀐다).
        public const float RandomStep = 1f / 15f;

        public static Vector2 At(float time, float progress, float strength, ShakeAxes axes, ShakeEnd end, bool random)
        {
            var wave = random ? Noise(time) : new Vector2(Mathf.Sin(time * 61f), Mathf.Cos(time * 47f));
            var left = end == ShakeEnd.Fade ? 1f - Mathf.Clamp01(progress) : progress < 1f ? 1f : 0f;
            if (axes == ShakeAxes.Across) wave.y = 0f;
            if (axes == ShakeAxes.Up) wave.x = 0f;
            return wave * (strength * left);
        }

        static Vector2 Noise(float time)
        {
            var at = Mathf.Max(0f, time) / RandomStep;
            var step = Mathf.FloorToInt(at);
            return Vector2.Lerp(Hash(step), Hash(step + 1), at - step);
        }

        static Vector2 Hash(int step)
        {
            var a = Mathf.Sin(step * 127.1f + 311.7f) * 43758.5453f;
            var b = Mathf.Sin(step * 269.5f + 183.3f) * 43758.5453f;
            return new Vector2((a - Mathf.Floor(a)) * 2f - 1f, (b - Mathf.Floor(b)) * 2f - 1f);
        }
    }

    [Serializable, StoryNode("흔들기", Category = "움직임", Graphs = GraphKinds.SceneAndPreset)]
    public sealed class ShakeEffect : EffectNode
    {
        // 대상을 흔든다(끄면 화면 전체 — 풀일러도 함께 흔들린다). 대상 = 인물 · 소품 · 카툰 컷 · 컷 안의 일러.
        [StoryField("대상을 흔듦")] public bool shakeActor;
        [StoryField("대상", Choices = StoryChoices.OnStage)] public string actor = "";
        // 세기(화면 높이 비율).
        [StoryField("세기", Steps = "약=0.008|중=0.02|강=0.04")] [Min(0)] public float strength = 0.02f;
        [StoryField("방향")] public ShakeAxes axes = ShakeAxes.Both;
        [StoryField("끝")] public ShakeEnd end = ShakeEnd.Fade;
        [StoryField("불규칙")] public bool random;

        public override string Summary => !shakeActor ? "화면" : string.IsNullOrEmpty(actor) ? "화자" : actor;
        public override bool ShowsField(string field) => field == nameof(actor) ? shakeActor : base.ShowsField(field);
        public override string ParentOf(string field) => field == nameof(actor) ? nameof(shakeActor) : base.ParentOf(field);

        // 흔들 대상(ID). null이면 화면 전체.
        public string TargetOf(EffectContext context) => shakeActor ? context.Resolve(actor) : null;

        // 그 순간의 흔들림(화면 높이 비율).
        public Vector2 At(float time, float progress) => StageShake.At(time, progress, strength, axes, end, random);
    }

    // 색 판: 화면 전체를 덮는 한 가지 색. '번쩍임' 노드가 켜고 · 머물고 · 꺼지는(또는 남는) 세기를 적고, 무대 층(PlateLayer)이 그린다.
    public static class StagePlate
    {
        public const string Key = "plate";

        public static void Set(StageState state, Color color, float alpha)
        {
            alpha = Mathf.Clamp01(alpha);
            if (alpha <= 0f)
            {
                state.custom.RemoveAll(v => v.key == Key);
                return;
            }
            var value = state.Custom(Key, true);
            value.number = alpha;
            value.text = ColorUtility.ToHtmlStringRGB(color);
        }

        public static bool Read(StageState state, out Color color)
        {
            color = Color.clear;
            var value = state?.Custom(Key);
            if (value == null || value.number <= 0f) return false;
            if (!ColorUtility.TryParseHtmlString("#" + value.text, out color)) color = Color.white;
            color.a = Mathf.Clamp01(value.number);
            return true;
        }
    }

    // 번쩍임 = 색 판을 켰다 끈다: 켜짐(초) → 유지(초) → 꺼짐('시간' — 곡선은 꺼질 때). '남기는 세기'가 있으면 그만큼 남는다(다음 번쩍임이 바꿀 때까지).
    [Serializable, StoryNode("번쩍임", Category = "화면", Graphs = GraphKinds.SceneAndPreset)]
    public sealed class FlashEffect : EffectNode
    {
        [StoryField("색")] public Color color = Color.white;
        [StoryField("켜짐", Steps = "바로=0|빠르게=0.13|천천히=0.6")] [Min(0)] public float rise;
        [StoryField("유지", Steps = "없음=0|짧게=0.2|길게=1")] [Min(0)] public float hold;
        [StoryField("남기는 세기", Steps = "없음=0|반=0.5|전부=1")] [Range(0, 1)] public float remain;

        public override bool IsState => true;
        public override bool Staged => true;
        public override float Length => Mathf.Max(0f, rise) + Mathf.Max(0f, hold) + Mathf.Max(0f, duration);
        public override string Summary => "#" + ColorUtility.ToHtmlStringRGB(color);

        // 그 진행도(시간 비율)의 세기(0~1 — 색의 투명도를 곱하기 전).
        public float LevelAt(float progress)
        {
            if (progress >= 1f) return remain;
            var time = Mathf.Clamp01(progress) * Length;
            if (time < rise) return time / rise;
            if (time < rise + hold || duration <= 0f) return 1f;
            return Mathf.Lerp(1f, remain, Easing.Apply(ease, (time - rise - hold) / duration));
        }

        public override void ApplyAt(StageState state, EffectContext context, float progress, float since) => StagePlate.Set(state, color, LevelAt(progress) * color.a);
        public override void ApplyTo(StageState state, EffectContext context) => StagePlate.Set(state, color, remain * color.a);
    }

    // 이펙트를 어디에 내나.
    public enum FxPlace
    {
        [InspectorName("직접 좌표")] Point,
        // 지금 무대에 있는 대상(비우면 화자)에 붙인다.
        [InspectorName("대상")] Target,
    }

    // 대상의 어디에 붙이나.
    public enum FxAttach
    {
        [InspectorName("머리 위")] Head,
        [InspectorName("몸")] Body,
        [InspectorName("발밑")] Feet,
    }

    // 붙는 곳의 높이(대상의 키에서 — 0 = 바닥 · 1 = 꼭대기): 머리 위는 정수리 바로 위, 몸은 가슴쯤.
    public static class StageAttach
    {
        public static float Up(FxAttach attach) => attach == FxAttach.Head ? 1.06f : attach == FxAttach.Feet ? 0f : 0.7f;
    }

    [Serializable, StoryNode("이펙트 생성", Category = "움직임", Graphs = GraphKinds.SceneAndPreset)]
    public sealed class SpawnFxEffect : EffectNode
    {
        [StoryField("프리팹")] public GameObject prefab;
        [StoryField("낼 곳")] public FxPlace place = FxPlace.Point;
        [StoryField("대상", Choices = StoryChoices.OnStage)] public string actor = "";
        [StoryField("붙는 곳")] public FxAttach attach = FxAttach.Body;
        // 위치(화면 비율 0~1).
        [StoryField("화면 자리")] public Vector2 screenPosition = new Vector2(0.5f, 0.5f);
        [StoryField("거리")] public float depth;

        // 대상에 붙이나(예전 자료는 '인물' 칸만 적었다).
        public bool OnTarget => place == FxPlace.Target || !string.IsNullOrEmpty(actor);

        public override string Summary => prefab != null ? prefab.name : "없음";

        public override bool ShowsField(string field)
        {
            switch (field)
            {
                case nameof(actor):
                case nameof(attach): return OnTarget;
                case nameof(screenPosition):
                case nameof(depth): return !OnTarget;
                default: return base.ShowsField(field);
            }
        }

        public override string ParentOf(string field)
        {
            switch (field)
            {
                case nameof(actor):
                case nameof(attach):
                case nameof(screenPosition):
                case nameof(depth): return nameof(place);
                default: return base.ParentOf(field);
            }
        }
    }

    // ── 연출 묶음 ─────────────────────────────────────────────

    // 연출 묶음을 노드 하나로 쓴다. 점: 재생 · 시작 · 묶음이 내보낸 신호들 · 완료(안의 효과가 모두 끝남).
    [Serializable, StoryNode("연출 묶음", Category = "묶음", Graphs = GraphKinds.SceneAndPreset, Order = -1)]
    public sealed class PresetEffect : EffectNode
    {
        public const string OutputPrefix = "out:";

        [StoryField("묶음")] public EffectPresetAsset preset;
        // 대상(묶음 안에서 대상을 비운 효과가 가리킨다. 비우면 지금 화자).
        [StoryField("대상", Lane = true)] public string target = "";

        public PresetEffect()
        {
            duration = 0f;
        }

        public override bool HasDuration => false;
        public override string Summary => preset != null ? preset.name : "없음";

        public override IEnumerable<PortInfo> Ports
        {
            get
            {
                yield return PortInfo.SignalIn(PlayPort, "재생");
                yield return PortInfo.SignalOut(StartedPort, "시작");
                if (preset != null)
                    foreach (var name in preset.Outputs())
                        yield return PortInfo.SignalOut(OutputPrefix + name, name);
                yield return PortInfo.SignalOut(DonePort, "완료");
            }
        }
    }

    // 묶음이 재생되는 순간. 여기서 나가는 신호로 효과들을 잇는다.
    [Serializable, StoryNode("묶음 시작", Category = "묶음", Graphs = GraphKinds.Preset, Order = -2)]
    public sealed class PresetEntryNode : GraphNode
    {
        public const string StartPort = "start";

        public override IEnumerable<PortInfo> Ports
        {
            get { yield return PortInfo.SignalOut(StartPort, "시작"); }
        }
    }

    // 묶음 밖으로 내보내는 신호. 장면 그래프의 묶음 노드에 같은 이름의 점이 생긴다.
    [Serializable, StoryNode("신호 내보내기", Category = "묶음", Graphs = GraphKinds.Preset, Order = -1)]
    public sealed class PresetOutputNode : GraphNode
    {
        public const string FirePort = "fire";

        [StoryField("신호")] public string signal = "신호";

        public override string Summary => signal;

        public override IEnumerable<PortInfo> Ports
        {
            get { yield return PortInfo.SignalIn(FirePort, "보내기"); }
        }
    }

    // ── 움직임 곡선 ───────────────────────────────────────────

    // 효과 진행 곡선. 진행 신호(n%)는 시간 기준이고, 화면 움직임만 곡선을 따른다. 열린 목록이다(StoryEnums — 프로젝트가 IStoryEase로 더한다).
    public enum Ease
    {
        [InspectorName("일정하게")] Linear,
        [InspectorName("천천히 시작")] InQuad,
        [InspectorName("천천히 끝")] OutQuad,
        [InspectorName("천천히 시작 · 끝")] InOutQuad,
        [InspectorName("살짝 넘쳤다 돌아옴")] OutBack,
        [InspectorName("튕김")] OutBounce,
    }

    public static class Easing
    {
        public static float Apply(Ease ease, float t)
        {
            t = Mathf.Clamp01(t);
            switch (ease)
            {
                case Ease.InQuad: return t * t;
                case Ease.OutQuad: return 1 - (1 - t) * (1 - t);
                case Ease.InOutQuad: return t < 0.5f ? 2 * t * t : 1 - (-2 * t + 2) * (-2 * t + 2) / 2;
                case Ease.OutBack:
                {
                    const float c1 = 1.70158f;
                    const float c3 = c1 + 1;
                    return 1 + c3 * Mathf.Pow(t - 1, 3) + c1 * Mathf.Pow(t - 1, 2);
                }
                case Ease.OutBounce:
                {
                    const float n = 7.5625f;
                    const float d = 2.75f;
                    if (t < 1 / d) return n * t * t;
                    if (t < 2 / d) return n * (t -= 1.5f / d) * t + 0.75f;
                    if (t < 2.5f / d) return n * (t -= 2.25f / d) * t + 0.9375f;
                    return n * (t -= 2.625f / d) * t + 0.984375f;
                }
                case Ease.Linear: return t;
                // 프로젝트가 더한 곡선(열린 목록 — [StoryEnumValue(typeof(Ease), 번호, 이름)]를 붙인 IStoryEase). 없으면 일정하게.
                default:
                {
                    var custom = StoryEnums.Instance<IStoryEase>(typeof(Ease), (int)ease);
                    return custom != null ? custom.Evaluate(t) : t;
                }
            }
        }
    }
}
