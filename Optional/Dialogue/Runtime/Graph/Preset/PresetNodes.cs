// 연출 프리셋 노드: 등장 · 퇴장 · 모션 · 모션 풀기.
//   고르는 순서는 같다 — 방식 하나 → 부가 효과(원하는 만큼) → 속도(길이 단). 곡선은 방식마다 정해져 있어 칸으로 내놓지 않는다.
//   안에서는 트윈 여러 개의 묶음이지만 그래프에서는 노드 하나다: 노드가 그 순간의 모습을 스스로 적는다(EffectNode.Staged · ApplyAt).
//   안쪽 트윈은 대상의 '지금 값'에 곱하거나 더한다(투명도 · 크기는 곱, 자리 · 회전은 더함) — 그래서 다른 트윈 · 프리셋과 겹쳐도 끝나면 제 값으로 돌아온다.
//   대상은 스탠딩 · 소품 · 카툰 프레임 · 컷 안 일러("프레임/이름") 어느 것이나 된다. 비우면 지금 화자(연출 묶음 안에서는 묶음의 대상).
//   길이 · 거리의 정해진 값은 StagePresets.cs(PresetFeels · PresetUnits). 노드마다의 방식 · 부가 효과 표는 Modules/Dialogue.md.
using System;
using UnityEngine;

namespace GBible.Dialogue
{
    // 프리셋 노드의 공통: 대상 · 속도 · 길이, 그리고 물려받은 '시간 · 곡선' 칸을 숨긴다(속도가 정한다).
    [Serializable]
    public abstract class PresetNode : EffectNode
    {
        public const string Category = "연출";

        [StoryField("대상", Lane = true)] public string target = "";

        protected PresetNode()
        {
            // 나타나고 사라지는 연출은 트윈처럼 처음부터 넘길 수 있다. 섞기는 노드가 스스로 한다.
            blockInput = false;
            ease = Ease.Linear;
        }

        public override bool IsState => true;
        public override bool Staged => true;

        // 끝 모습 = 진행도 1(시작한 시각은 되풀이 모션에만 쓰인다 — 시간표는 ApplyAt을 부른다).
        public override void ApplyTo(StageState state, EffectContext context) => ApplyAt(state, context, 1f, 0f);

        public override bool ShowsField(string field) => field != nameof(duration) && field != nameof(ease);

        // 속도가 '직접'일 때의 트윈 지속시간은 속도 칸에 딸린다(네 노드가 같다).
        public override string ParentOf(string field) => field == "seconds" ? "feel" : null;

        protected string Who => string.IsNullOrEmpty(target) ? "화자" : target;

        // 진행도 → 시작한 뒤의 초. 끝(1)이면 모든 안쪽 트윈이 끝난 뒤다.
        protected float TimeAt(float progress) => progress >= 1f ? float.MaxValue : Mathf.Max(0f, progress) * Length;

        public static string NameOf(Enum value)
        {
            var member = value.GetType().GetField(value.ToString());
            var shown = member != null ? (InspectorNameAttribute)Attribute.GetCustomAttribute(member, typeof(InspectorNameAttribute)) : null;
            return shown != null ? shown.displayName : value.ToString();
        }
    }

    // ── 등장 ──────────────────────────────────────────────────

    public enum EnterWay
    {
        // 길이 0 — 그 순간 켜진다(길이 0은 Cut으로 적는다).
        [InspectorName("Cut")] Cut,
        // Fade.Linear 0→1.
        [InspectorName("페이드")] Fade,
        // Scale.Linear 0→1.1 → Scale.OutQuad 1.1→1.
        [InspectorName("팝")] Pop,
        // Fade.Linear 0→1 + Move.OutQuad [어디서]에서 제자리로(길이 비 1 : 1.5).
        [InspectorName("이동")] Move,
        // 앞의 것 Fade 1→0 + 새것 Fade 0→1(같은 길이). 대상이 무대에 없으면 페이드와 같다.
        [InspectorName("크로스")] Cross,
    }

    [Flags]
    public enum EnterExtras
    {
        // 대상 뒤의 것을 어둡게(주 트윈과 같은 길이).
        [InspectorName("딤(Dim)")] BackDim = 1,
        // Scale.InQuad 1.5→1(주 트윈과 같은 길이, 같이 시작).
        [InspectorName("부착")] FromLarge = 2,
        // 주 트윈이 끝난 뒤 Scale.InOutQuad 1.07→1 + Move.Y.InOutQuad 위에서 제자리로.
        [InspectorName("들썩")] Settle = 4,
        // Move.OutQuad 지나침 → Move.InOutQuad 되돌아옴(주 트윈과 같이 시작).
        [InspectorName("급브레이크")] Rebound = 8,
    }

    // 등장이 무엇을 무대에 놓는가.
    public enum EnterWhat
    {
        // 인물(대상 = 캐릭터 ID): 표정 · 자리.
        [InspectorName("스탠딩")] Standing,
        // 카툰 컷(대상 = 프레임 ID): 그림 · 모양 · 자리 · 크기. 대상이 "프레임/이름"이면 그 프레임 안에 일러를 더한다.
        [InspectorName("컷")] Cut,
        // 소품(대상 = 소품 ID): 그림 · 자리 · 크기.
        [InspectorName("소품")] Prop,
        // 이미 무대에 놓인 것(숨겨 둔 것 포함)에 움직임만 준다.
        [InspectorName("놓인 것")] Placed,
    }

    [Serializable, StoryNode("등장", Category = PresetNode.Category, Graphs = GraphKinds.SceneAndPreset, Order = -40)]
    public sealed class EnterPreset : PresetNode
    {
        // 컷에 그림 하나를 넣을 때 그 일러의 이름, 겹쳐 바꾸는 동안 밑에 깔리는 앞 그림의 꼬리표.
        public const string PictureId = "그림";
        public const string GhostSuffix = " 앞";

        [StoryField("방식")] public EnterWay way = EnterWay.Fade;
        // 이동 · 급브레이크: 들어오는 쪽.
        [StoryField("어디서")] public StageSide from = StageSide.Down;
        [StoryField("부가 효과")] public EnterExtras extras;
        // 딤: 어두운 정도(0~1)와 범위.
        [StoryField("딤 세기"), Range(0, 1)] public float dimDepth = 0.5f;
        [StoryField("딤 범위")] public BackDimRange dimRange = BackDimRange.Behind;
        [StoryField("속도")] public PresetFeel feel = PresetFeel.Normal;
        // 속도가 '직접'일 때 주 트윈의 길이(초).
        [StoryField("트윈 지속시간"), Min(0)] public float seconds = 0.6f;

        [StoryField("대상")] public EnterWhat what = EnterWhat.Standing;
        // 스탠딩.
        [StoryField("표정", Choices = StoryChoices.Expression)] public string expression = "";
        [StoryField("자리")] public StageSlot slot = StageSlot.Center;
        // 컷 · 소품.
        [StoryField("그림")] public Sprite picture;
        // 컷: 프레임의 모양(마스크 — 비우면 네모).
        [StoryField("모양")] public Sprite shape;
        // 스탠딩의 '직접 지정' 자리 · 컷 · 소품의 가운데(화면 비율 0~1. 컷 안 일러는 프레임 안 비율).
        [StoryField("가로")] public float x = 0.5f;
        [StoryField("세로")] public float y = 0.5f;
        // 화면 높이 비율(컷 안 일러는 프레임 높이 비율).
        [StoryField("크기"), Min(0.01f)] public float size = 0.6f;

        public bool Has(EnterExtras extra) => (extras & extra) != 0;

        // 주 트윈(페이드 · 팝)의 길이와, 방식 안의 트윈이 모두 끝나는 때.
        public float Main => way == EnterWay.Cut ? 0f : way == EnterWay.Pop ? PresetFeels.Pop(feel, seconds) : PresetFeels.Seconds(feel, seconds);
        public float MainEnd => way == EnterWay.Move ? Main * 1.5f : Main;
        public float SettleLength => PresetFeels.Settle(feel, seconds);

        public override float Length
        {
            get
            {
                var end = MainEnd;
                if (Has(EnterExtras.Settle)) end = MainEnd + SettleLength;
                if (Has(EnterExtras.Rebound)) end = Mathf.Max(end, SettleLength);
                return end;
            }
        }

        public override string Summary => $"{Who} · {NameOf(way)}";

        public override bool ShowsField(string field)
        {
            switch (field)
            {
                case nameof(from): return way == EnterWay.Move || Has(EnterExtras.Rebound);
                case nameof(dimDepth):
                case nameof(dimRange): return Has(EnterExtras.BackDim);
                // Cut은 길이가 없다 — 속도는 들썩 · 급브레이크가 붙었을 때만 쓴다.
                case nameof(feel): return Length > 0f || feel == PresetFeel.Custom;
                case nameof(seconds): return feel == PresetFeel.Custom;
                case nameof(expression):
                case nameof(slot): return what == EnterWhat.Standing;
                case nameof(picture): return what == EnterWhat.Cut || what == EnterWhat.Prop;
                case nameof(shape): return what == EnterWhat.Cut;
                case nameof(x): return what == EnterWhat.Cut || what == EnterWhat.Prop || (what == EnterWhat.Standing && slot == StageSlot.Custom);
                case nameof(y):
                case nameof(size): return what == EnterWhat.Cut || what == EnterWhat.Prop;
                default: return base.ShowsField(field);
            }
        }

        public override string ParentOf(string field)
        {
            switch (field)
            {
                case nameof(from): return way == EnterWay.Move ? nameof(way) : nameof(extras);
                case nameof(dimDepth):
                case nameof(dimRange): return nameof(extras);
                case nameof(expression):
                case nameof(slot):
                case nameof(picture):
                case nameof(shape):
                case nameof(y):
                case nameof(size): return nameof(what);
                case nameof(x): return what == EnterWhat.Standing ? nameof(slot) : nameof(what);
                default: return base.ParentOf(field);
            }
        }

        // 크로스에서 '섞인 정도'는 주 트윈의 진행도다(무대가 인물의 앞 표정 · 새 표정을 이것으로 겹쳐 바꾼다).
        public override float MixAt(float progress) => PresetUnits.Tween(TimeAt(progress), 0f, Main, Ease.Linear);

        public override void ApplyAt(StageState state, EffectContext context, float progress, float since)
        {
            var id = context.Resolve(target);
            if (string.IsNullOrEmpty(id)) return;
            var time = TimeAt(progress);
            var main = Main;
            var k = PresetUnits.Tween(time, 0f, main, Ease.Linear);

            if (Has(EnterExtras.BackDim)) StageBackDim.Set(state, id, dimRange, Mathf.Lerp(StageBackDim.DepthOf(state), dimDepth, k));

            // 크로스는 대상이 이미 있을 때만 겹쳐 바꾼다. 없으면 페이드로 들어온다.
            var swapping = way == EnterWay.Cross && StageTarget.Find(state, id).Found;
            var body = Place(state, id, swapping, k, out var fresh, out var swapped);
            if (!body.Found) return;

            var alpha = 1f;
            var scale = 1f;
            var offset = Vector2.zero;
            switch (way)
            {
                case EnterWay.Fade:
                    alpha = k;
                    break;
                case EnterWay.Cross:
                    if (!swapping) alpha = k;
                    break;
                case EnterWay.Move:
                    alpha = k;
                    offset += PresetUnits.Toward(from) * (PresetUnits.MoveIn * (1f - PresetUnits.Tween(time, 0f, main * 1.5f, Ease.OutQuad)));
                    break;
                case EnterWay.Pop:
                    if (main > 0f)
                    {
                        var up = main * PresetUnits.PopFirst;
                        scale = time < up
                            ? Mathf.Lerp(0f, PresetUnits.PopPeak, time / up)
                            : Mathf.Lerp(PresetUnits.PopPeak, 1f, PresetUnits.Tween(time, up, main - up, Ease.OutQuad));
                    }
                    break;
            }
            if (Has(EnterExtras.FromLarge)) scale *= Mathf.Lerp(PresetUnits.FromLarge, 1f, PresetUnits.Tween(time, 0f, main, Ease.InQuad));
            if (Has(EnterExtras.Settle))
            {
                var settled = PresetUnits.Tween(time, MainEnd, SettleLength, Ease.InOutQuad);
                scale *= Mathf.Lerp(PresetUnits.BumpScale, 1f, settled);
                offset.y += PresetUnits.BumpRise * (1f - settled);
            }
            if (Has(EnterExtras.Rebound))
            {
                var whole = SettleLength;
                var first = whole * PresetUnits.ReboundFirst;
                var away = time < first
                    ? Mathf.Lerp(PresetUnits.ReboundFrom, -PresetUnits.ReboundPast, PresetUnits.Tween(time, 0f, first, Ease.OutQuad))
                    : Mathf.Lerp(-PresetUnits.ReboundPast, 0f, PresetUnits.Tween(time, first, whole - first, Ease.InOutQuad));
                offset += PresetUnits.Toward(from) * away;
            }

            body.Alpha *= alpha;
            if (swapped) fresh.Alpha *= k;
            body.Scale *= scale;
            body.Nudge(offset);
        }

        // 대상을 무대에 놓는다(이미 있으면 고친다). body = 움직일 것, fresh = 겹쳐 바꿀 때 새로 나타나는 것(swapped가 참일 때만).
        StageTarget Place(StageState state, string id, bool swapping, float k, out StageTarget fresh, out bool swapped)
        {
            fresh = default;
            swapped = false;
            switch (what)
            {
                case EnterWhat.Standing:
                {
                    var actor = state.Actor(id);
                    var added = actor == null;
                    if (added) state.actors.Add(actor = new ActorState { id = id });
                    if (added || !string.IsNullOrEmpty(expression))
                    {
                        // 표정이 바뀌면 무대가 앞 그림 위로 새 그림을 겹쳐 바꾼다(MixAt).
                        actor.expression = expression;
                        actor.sprite = null;
                    }
                    if (added || !swapping) actor.x = StageSlots.X(slot, x);
                    if (added) actor.highlighted = true;
                    actor.alpha = 1f;
                    return new StageTarget { Actor = actor };
                }
                case EnterWhat.Cut:
                {
                    if (StageState.SplitCut(id, out var frameId, out var contentId))
                    {
                        // 컷 안 일러: 그 프레임이 무대에 있어야 한다.
                        var owner = state.Frame(frameId);
                        if (owner == null) return default;
                        var content = Put(owner, contentId, swapping, k, out swapped);
                        if (!swapping)
                        {
                            content.x = x;
                            content.y = y;
                            content.size = size;
                        }
                        fresh = new StageTarget { Content = content, Owner = owner };
                        return fresh;
                    }
                    var frame = state.Frame(id);
                    var added = frame == null;
                    if (added)
                    {
                        // 새 컷은 맨 위에 선다.
                        var top = 0;
                        foreach (var other in state.frames) top = Mathf.Max(top, other.order + 1);
                        state.frames.Add(frame = new CutFrameState { id = id, order = top });
                    }
                    if (added || !swapping)
                    {
                        frame.x = x;
                        frame.y = y;
                        frame.size = size;
                    }
                    if (added || shape != null) frame.sprite = shape;
                    if (picture != null || frame.Content(PictureId) != null)
                        fresh = new StageTarget { Content = Put(frame, PictureId, swapping, k, out swapped), Owner = frame };
                    return new StageTarget { Frame = frame };
                }
                case EnterWhat.Prop:
                {
                    var prop = state.Prop(id);
                    var added = prop == null;
                    if (added) state.props.Add(prop = new PropState { id = id });
                    if (swapping && prop.sprite != picture)
                    {
                        swapped = true;
                        if (k < 1f)
                        {
                            var ghost = prop.Clone();
                            ghost.id = id + GhostSuffix;
                            ghost.alpha *= 1f - k;
                            state.props.Insert(state.props.IndexOf(prop), ghost);
                        }
                    }
                    prop.sprite = picture;
                    if (added || !swapping)
                    {
                        prop.x = x;
                        prop.y = y;
                        prop.size = size;
                    }
                    fresh = new StageTarget { Prop = prop };
                    return fresh;
                }
                default:
                    return StageTarget.Find(state, id);
            }
        }

        // 컷에 일러를 넣는다. 겹쳐 바꾸는 중이면 앞 그림을 밑에 남겨 두었다가 걷는다.
        CutContentState Put(CutFrameState owner, string contentId, bool swapping, float k, out bool swapped)
        {
            swapped = false;
            var content = owner.Content(contentId);
            if (content == null)
            {
                owner.contents.Add(content = new CutContentState { id = contentId, size = 1f });
            }
            else if (swapping && content.sprite != picture)
            {
                swapped = true;
                if (k < 1f)
                {
                    var ghost = content.Clone();
                    ghost.id = contentId + GhostSuffix;
                    ghost.alpha *= 1f - k;
                    owner.contents.Insert(owner.contents.IndexOf(content), ghost);
                }
            }
            content.sprite = picture;
            return content;
        }
    }

    // ── 퇴장 ──────────────────────────────────────────────────

    public enum ExitWay
    {
        [InspectorName("Cut")] Cut,
        // Fade.Linear 1→0.
        [InspectorName("페이드")] Fade,
        // Move.InQuad [어디로] 화면 밖.
        [InspectorName("이동")] Move,
        // Scale.Linear 1→0.
        [InspectorName("접기")] Fold,
        // Tint.Linear 원래 색→검정 → Cut 꺼짐.
        [InspectorName("실루엣")] Silhouette,
    }

    [Flags]
    public enum ExitExtras
    {
        // 걸려 있는 딤을 주 트윈과 같은 길이로 푼다.
        [InspectorName("딤 풀기")] ReleaseDim = 1,
    }

    // 대상을 무대에서 뺀다. 그 대상에 걸린 되풀이 모션은 알아서 풀린다.
    [Serializable, StoryNode("퇴장", Category = PresetNode.Category, Graphs = GraphKinds.SceneAndPreset, Order = -39)]
    public sealed class ExitPreset : PresetNode
    {
        [StoryField("방식")] public ExitWay way = ExitWay.Fade;
        [StoryField("어디로")] public StageSide to = StageSide.Right;
        [StoryField("부가 효과")] public ExitExtras extras;
        [StoryField("속도")] public PresetFeel feel = PresetFeel.Normal;
        [StoryField("트윈 지속시간"), Min(0)] public float seconds = 0.6f;

        public bool Has(ExitExtras extra) => (extras & extra) != 0;

        public override float Length => way == ExitWay.Cut ? 0f : PresetFeels.Seconds(feel, seconds);
        public override string Summary => $"{Who} · {NameOf(way)}";

        public override bool ShowsField(string field)
        {
            switch (field)
            {
                case nameof(to): return way == ExitWay.Move;
                case nameof(feel): return way != ExitWay.Cut;
                case nameof(seconds): return way != ExitWay.Cut && feel == PresetFeel.Custom;
                default: return base.ShowsField(field);
            }
        }

        public override string ParentOf(string field) => field == nameof(to) ? nameof(way) : base.ParentOf(field);

        public override void ApplyAt(StageState state, EffectContext context, float progress, float since)
        {
            var id = context.Resolve(target);
            if (string.IsNullOrEmpty(id)) return;
            var whole = Length;
            var time = TimeAt(progress);
            var k = PresetUnits.Tween(time, 0f, whole, Ease.Linear);

            if (Has(ExitExtras.ReleaseDim))
            {
                if (k >= 1f) StageBackDim.Clear(state);
                else StageBackDim.Fade(state, Mathf.Lerp(StageBackDim.DepthOf(state), 0f, k));
            }

            var it = StageTarget.Find(state, id);
            if (k >= 1f)
            {
                if (it.Found) it.Remove(state);
                StageLoops.Release(state, id);
                return;
            }
            if (!it.Found) return;
            switch (way)
            {
                case ExitWay.Fade:
                    it.Alpha *= 1f - k;
                    break;
                case ExitWay.Fold:
                    it.Scale *= 1f - k;
                    break;
                case ExitWay.Silhouette:
                {
                    var tint = it.Tint;
                    it.Tint = Color.Lerp(tint, new Color(0f, 0f, 0f, tint.a), k);
                    break;
                }
                case ExitWay.Move:
                {
                    var eased = PresetUnits.Tween(time, 0f, whole, Ease.InQuad);
                    switch (to)
                    {
                        case StageSide.Left:
                            it.X = Mathf.Lerp(it.X, PresetUnits.OffLeft, eased);
                            break;
                        case StageSide.Right:
                            it.X = Mathf.Lerp(it.X, PresetUnits.OffRight, eased);
                            break;
                        case StageSide.Up:
                            it.Y += PresetUnits.OffVertical * eased;
                            break;
                        default:
                            it.Y -= PresetUnits.OffVertical * eased;
                            break;
                    }
                    break;
                }
            }
        }
    }

    // ── 모션 ──────────────────────────────────────────────────

    public enum MotionKind
    {
        // Move.InOutQuad [어디로].
        [InspectorName("이동")] Shift,
        // Scale.InOutQuad 1.07→1 + Move.Y.InOutQuad 위에서 제자리로.
        [InspectorName("들썩")] Bump,
        // Shake.Random [폭] — 잦아들며 멎는다.
        [InspectorName("흔들림")] Shake,
        // Scale.Linear 1→1.1 + Rotate.Linear 0→−2°(끝 모습이 남는다).
        [InspectorName("다가옴")] Approach,
        // 이 인물만 밝게, 나머지는 어둡게(그 순간).
        [InspectorName("강조")] Highlight,
        // Tint.Linear 원래 색→검정(끝 모습이 남는다).
        [InspectorName("실루엣")] Silhouette,
        // 아래 셋은 되풀이 — '모션 풀기'나 그 대상의 '퇴장'으로 풀 때까지 돈다.
        [InspectorName("떨림(되풀이)")] Tremble,
        [InspectorName("둥실(되풀이)")] Float,
        [InspectorName("흐름(되풀이)")] Flow,
    }

    public enum BesideSide
    {
        [InspectorName("왼쪽")] Left,
        [InspectorName("오른쪽")] Right,
    }

    public enum ShiftTo
    {
        // 자리(가로)로.
        [InspectorName("자리로")] Slot,
        // 지금 자리에서 적은 만큼.
        [InspectorName("만큼")] By,
        // 지금 무대에 있는 다른 대상의 옆으로.
        [InspectorName("누구 옆으로")] Beside,
        // 배경의 바닥 위 한 점으로 걸어간다(스탠딩만). 얼마나 멀어지고 작아지는지는 그 배경의 지평선으로 셈한다.
        [InspectorName("바닥 자리로")] Floor,
    }

    [Serializable, StoryNode("모션", Category = PresetNode.Category, Graphs = GraphKinds.SceneAndPreset, Order = -38)]
    public sealed class MotionPreset : PresetNode
    {
        [StoryField("모션")] public MotionKind kind = MotionKind.Shift;
        // 이동.
        [StoryField("어디로")] public ShiftTo shiftTo = ShiftTo.Slot;
        [StoryField("자리")] public StageSlot slot = StageSlot.Center;
        [StoryField("가로")] public float x = 0.5f;
        // 가로 비율 · 세로 비율(위가 +).
        [StoryField("가로만큼")] public float shiftX;
        [StoryField("세로만큼")] public float shiftY;
        // 누구 옆으로: 그 대상의 어느 쪽에, 얼마나 떨어져(화면 가로 비율) 서나.
        [StoryField("누구", Choices = StoryChoices.OnStage)] public string beside = "";
        [StoryField("어느 쪽")] public BesideSide besideSide = BesideSide.Right;
        [StoryField("간격", Steps = "붙어서=0.08|가까이=0.16|떨어져=0.28")] [Min(0)] public float besideGap = 0.16f;
        // 바닥 자리로: 발이 딛는 배경 위의 점(화면 자리 — 기준 카메라에서 본 화면 비율, 아래가 0). 미리보기에서 바닥을 찍어 정한다.
        [StoryField("바닥 자리")] public Vector2 floorPoint = new Vector2(0.5f, 0.1f);

        // 흔들림: 폭(화면 높이 비율).
        [StoryField("폭", Steps = "약=0.005|중=0.01|강=0.025"), Min(0)] public float shakeAmount = 0.01f;
        [StoryField("방향")] public ShakeAxes shakeAxes = ShakeAxes.Both;
        [StoryField("끝")] public ShakeEnd shakeEnd = ShakeEnd.Fade;
        [StoryField("불규칙")] public bool shakeRandom;
        // 떨림: 폭 · 자리가 바뀌는 주기(초).
        [StoryField("폭"), Min(0)] public float trembleAmount = 0.004f;
        [StoryField("주기"), Min(0.01f)] public float tremblePeriod = 0.08f;
        // 둥실: 위아래 폭 · 한 번 오가는 주기(초).
        [StoryField("폭"), Min(0)] public float floatAmount = 0.012f;
        [StoryField("주기"), Min(0.01f)] public float floatPeriod = 1.6f;
        // 흐름: 방향 · 초당 빠르기(화면 높이 비율).
        [StoryField("방향")] public StageSide flowSide = StageSide.Left;
        [StoryField("빠르기"), Min(0)] public float flowSpeed = 0.03f;

        // 이동은 잰 값이 0.3 ~ 0.38초라 '느리게'가 기본이다. 되풀이에서는 세기가 차오르는 길이다.
        [StoryField("속도")] public PresetFeel feel = PresetFeel.Slow;
        [StoryField("트윈 지속시간"), Min(0)] public float seconds = 0.6f;

        // 되풀이하는 모션인가(푸는 노드가 있어야 한다 — StoryChecks).
        public bool Loops => kind == MotionKind.Tremble || kind == MotionKind.Float || kind == MotionKind.Flow;

        public LoopKind Loop => kind == MotionKind.Float ? LoopKind.Float : kind == MotionKind.Flow ? LoopKind.Flow : LoopKind.Tremble;

        public override float Length => kind == MotionKind.Highlight ? 0f : PresetFeels.Seconds(feel, seconds);
        public override string Summary => $"{Who} · {NameOf(kind)}";

        public override bool ShowsField(string field)
        {
            switch (field)
            {
                case nameof(feel): return kind != MotionKind.Highlight;
                case nameof(seconds): return kind != MotionKind.Highlight && feel == PresetFeel.Custom;
                case nameof(shiftTo): return kind == MotionKind.Shift;
                case nameof(slot): return kind == MotionKind.Shift && shiftTo == ShiftTo.Slot;
                case nameof(x): return kind == MotionKind.Shift && shiftTo == ShiftTo.Slot && slot == StageSlot.Custom;
                case nameof(shiftX):
                case nameof(shiftY): return kind == MotionKind.Shift && shiftTo == ShiftTo.By;
                case nameof(beside):
                case nameof(besideSide):
                case nameof(besideGap): return kind == MotionKind.Shift && shiftTo == ShiftTo.Beside;
                case nameof(floorPoint): return kind == MotionKind.Shift && shiftTo == ShiftTo.Floor;
                case nameof(shakeAmount):
                case nameof(shakeAxes):
                case nameof(shakeEnd):
                case nameof(shakeRandom): return kind == MotionKind.Shake;
                case nameof(trembleAmount):
                case nameof(tremblePeriod): return kind == MotionKind.Tremble;
                case nameof(floatAmount):
                case nameof(floatPeriod): return kind == MotionKind.Float;
                case nameof(flowSide):
                case nameof(flowSpeed): return kind == MotionKind.Flow;
                default: return base.ShowsField(field);
            }
        }

        public override string ParentOf(string field)
        {
            switch (field)
            {
                case nameof(shiftTo):
                case nameof(shakeAmount):
                case nameof(shakeAxes):
                case nameof(shakeEnd):
                case nameof(shakeRandom):
                case nameof(trembleAmount):
                case nameof(tremblePeriod):
                case nameof(floatAmount):
                case nameof(floatPeriod):
                case nameof(flowSide):
                case nameof(flowSpeed): return nameof(kind);
                case nameof(slot):
                case nameof(shiftX):
                case nameof(shiftY):
                case nameof(beside):
                case nameof(besideSide):
                case nameof(besideGap):
                case nameof(floorPoint): return nameof(shiftTo);
                case nameof(x): return nameof(slot);
                default: return base.ParentOf(field);
            }
        }

        public override void ApplyAt(StageState state, EffectContext context, float progress, float since)
        {
            var id = context.Resolve(target);
            if (string.IsNullOrEmpty(id)) return;
            var whole = Length;
            var time = TimeAt(progress);
            var k = PresetUnits.Tween(time, 0f, whole, Ease.Linear);

            if (kind == MotionKind.Highlight)
            {
                foreach (var actor in state.actors) actor.highlighted = actor.id == id;
                return;
            }
            if (Loops)
            {
                // 되풀이: '돌고 있다'만 적는다(자리는 그리는 순간에 StageLoops.Apply가 얹는다). 세기는 속도의 길이만큼 차오른다.
                var loop = Loop;
                var full = loop == LoopKind.Float ? floatAmount : loop == LoopKind.Flow ? flowSpeed : trembleAmount;
                var period = loop == LoopKind.Float ? floatPeriod : loop == LoopKind.Flow ? 0f : tremblePeriod;
                var direction = loop == LoopKind.Flow ? PresetUnits.Toward(flowSide) : Vector2.zero;
                StageLoops.Set(state, loop, id, Mathf.Lerp(0f, full, k), period, direction, since);
                return;
            }

            var it = StageTarget.Find(state, id);
            if (!it.Found) return;
            switch (kind)
            {
                case MotionKind.Shift:
                {
                    var eased = PresetUnits.Tween(time, 0f, whole, Ease.InOutQuad);
                    if (shiftTo == ShiftTo.Floor)
                    {
                        // 스탠딩만 바닥을 딛는다. 떠난 자리에서 땅 위의 곧은 길로 — 그리는 쪽이 원근을 입힌다.
                        if (it.Actor != null) it.Actor.WalkTo(floorPoint.x, true, floorPoint.y, eased);
                    }
                    else if (shiftTo == ShiftTo.Slot)
                    {
                        // 바닥에 서 있던 인물은 걸어서 앞(예전 자리)으로 돌아온다.
                        if (it.Actor != null && it.Actor.grounded) it.Actor.WalkTo(StageSlots.X(slot, x), false, 0f, eased);
                        else it.X = Mathf.Lerp(it.X, StageSlots.X(slot, x), eased);
                    }
                    else if (shiftTo == ShiftTo.Beside)
                    {
                        // 그 대상이 무대에 없으면 움직이지 않는다(편집 화면이 경고한다).
                        var other = StageTarget.Find(state, context.Resolve(beside));
                        if (other.Found) it.X = Mathf.Lerp(it.X, other.X + (besideSide == BesideSide.Left ? -besideGap : besideGap), eased);
                    }
                    else
                    {
                        it.X += shiftX * eased;
                        it.Y += shiftY * eased;
                    }
                    break;
                }
                case MotionKind.Bump:
                {
                    var settled = PresetUnits.Tween(time, 0f, whole, Ease.InOutQuad);
                    it.Scale *= Mathf.Lerp(PresetUnits.BumpScale, 1f, settled);
                    it.Nudge(new Vector2(0f, PresetUnits.BumpRise * (1f - settled)));
                    break;
                }
                case MotionKind.Shake:
                    // 같은 시각이면 늘 같은 자리(시작한 뒤의 초로만 정한다).
                    if (k < 1f) it.Nudge(StageShake.At(time, k, shakeAmount, shakeAxes, shakeEnd, shakeRandom));
                    break;
                case MotionKind.Approach:
                    it.Scale *= Mathf.Lerp(1f, PresetUnits.ApproachScale, k);
                    it.Rotation += PresetUnits.ApproachTilt * k;
                    break;
                case MotionKind.Silhouette:
                {
                    var tint = it.Tint;
                    it.Tint = Color.Lerp(tint, new Color(0f, 0f, 0f, tint.a), k);
                    break;
                }
            }
        }
    }

    // ── 모션 풀기 ─────────────────────────────────────────────

    public enum LoopPick
    {
        [InspectorName("전부")] All,
        [InspectorName("떨림")] Tremble,
        [InspectorName("둥실")] Float,
        [InspectorName("흐름")] Flow,
    }

    // 대상에 걸린 되풀이 모션을 푼다: 세기가 속도의 길이만큼 잦아든 뒤 사라진다.
    [Serializable, StoryNode("모션 풀기", Category = PresetNode.Category, Graphs = GraphKinds.SceneAndPreset, Order = -37)]
    public sealed class MotionRelease : PresetNode
    {
        [StoryField("모션")] public LoopPick pick = LoopPick.All;
        [StoryField("속도")] public PresetFeel feel = PresetFeel.Normal;
        [StoryField("트윈 지속시간"), Min(0)] public float seconds = 0.6f;

        public override float Length => PresetFeels.Seconds(feel, seconds);
        public override string Summary => $"{Who} · {NameOf(pick)}";

        public override bool ShowsField(string field) => field == nameof(seconds) ? feel == PresetFeel.Custom : base.ShowsField(field);

        // 그 되풀이 모션을 푸는가(검사가 읽는다).
        public bool Releases(LoopKind kind) =>
            pick == LoopPick.All || (pick == LoopPick.Tremble && kind == LoopKind.Tremble) || (pick == LoopPick.Float && kind == LoopKind.Float) || (pick == LoopPick.Flow && kind == LoopKind.Flow);

        public override void ApplyAt(StageState state, EffectContext context, float progress, float since)
        {
            var id = context.Resolve(target);
            if (string.IsNullOrEmpty(id)) return;
            LoopKind? only = pick == LoopPick.All ? (LoopKind?)null : pick == LoopPick.Float ? LoopKind.Float : pick == LoopPick.Flow ? LoopKind.Flow : LoopKind.Tremble;
            var k = PresetUnits.Tween(TimeAt(progress), 0f, Length, Ease.Linear);
            if (k >= 1f)
            {
                StageLoops.Release(state, id, only);
                return;
            }
            foreach (var key in StageLoops.KeysOf(state, id, only))
            {
                var value = state.Custom(key);
                if (value != null) value.number = Mathf.Lerp(value.number, 0f, k);
            }
        }
    }
}
