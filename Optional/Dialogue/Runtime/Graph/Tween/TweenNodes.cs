// 트윈 노드: 대상 하나의 속성 하나를 끝 값으로 옮기는 최소 단위. 연출 효과(EffectNode)의 한 갈래라 지연 · 시간 · 곡선 · 재생/시작/완료 점을 그대로 쓴다.
//   대상 = 인물 · 소품 ID(비우면 지금 화자). 편집 화면에서는 대상마다 줄이 나뉘고, 입력 칸은 노드 안에 뜬다([StoryField]).
//   끝 모습은 무대의 논리 상태(StageState)에 남는다 — 그래서 어느 시점이든 계산으로 그 순간의 모습을 낼 수 있다(TweenTrack.Evaluate).
// 이벤트 노드: '이벤트 보내기'는 줄 끝에서 이름을 알리고, 떨어져 있는 '이벤트 받기'(같은 이름)가 그때 자기 줄을 시작한다.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace GBible.Dialogue
{
    // 노드 안에 입력 칸으로 뜨는 값(편집 화면이 읽는다). Name = 개발자에게 보이는 이름.
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class StoryFieldAttribute : Attribute
    {
        public string Name { get; }
        // 이 칸이 어느 줄(대상)인지 정한다 — 편집 화면은 줄로 보이므로 노드 안에는 띄우지 않는다.
        public bool Lane { get; set; }
        // 줄 칸을 비웠을 때 선 줄(기본 TweenLanes.Speaker — 비우면 지금 화자). TweenLanes.Screen이면 비운 칸 = 화면 전체(화면 줄에 선다).
        public string EmptyLane { get; set; }
        // 참 · 거짓 칸을 뒤집어 보인다(예: 값은 '클릭 막기', 보이는 이름은 '넘길 수 있음').
        public bool Invert { get; set; }
        // 글 칸을 목록에서 고르게 한다(StoryChoices의 이름). 목록은 프로젝트의 편집기 코드가 준다 — 목록이 없으면 그냥 글 칸.
        public string Choices { get; set; }
        // 숫자 칸을 단추로 고르게 한다: "약=0.01|중=0.02|강=0.04"처럼 이름=값을 |로 잇는다. 편집 화면은 이 이름들과 '직접'을 고르게 하고, '직접'일 때만 숫자 칸을 연다.
        public string Steps { get; set; }

        public StoryFieldAttribute(string name)
        {
            Name = name;
        }
    }

    // 고르는 칸의 목록 이름(StoryField.Choices). 목록을 채우는 것은 프로젝트다(편집기가 그 이름으로 묻는다).
    public static class StoryChoices
    {
        // 인물 ID(캐릭터 목록).
        public const string Actor = "actor";
        // 그 줄(인물)의 표정 ID. 줄이 '화자'면 누구인지 몰라 글 칸으로 남는다.
        public const string Expression = "expression";
        // 대상 ID(인물 · 소품 · 카툰 컷) — 그 노드의 시각에 무대에 있는 것이 먼저 나온다. 비우면 지금 화자.
        public const string OnStage = "onStage";
    }

    [Serializable]
    public abstract class TweenNode : EffectNode
    {
        [StoryField("대상", Lane = true)] public string target = "";

        protected TweenNode()
        {
            blockInput = false;
        }

        public override bool IsState => true;

        public override void ApplyTo(StageState state, EffectContext context)
        {
            var id = context.Resolve(target);
            var actor = state.Actor(id);
            if (actor != null)
            {
                Apply(actor);
                return;
            }
            var prop = state.Prop(id);
            if (prop != null)
            {
                Apply(prop);
                return;
            }
            // 카툰 컷: "프레임/이름"이면 컷 안의 일러, 프레임 ID면 프레임.
            var content = state.CutContent(id);
            if (content != null)
            {
                Apply(content);
                return;
            }
            var frame = state.Frame(id);
            if (frame != null) Apply(frame);
        }

        protected abstract void Apply(ActorState actor);
        protected abstract void Apply(PropState prop);
        protected abstract void Apply(CutFrameState frame);
        protected abstract void Apply(CutContentState content);

        protected string Who => string.IsNullOrEmpty(target) ? "화자" : target;
    }

    public enum MoveAxis
    {
        [InspectorName("가로")] X,
        [InspectorName("세로")] Y,
        [InspectorName("가로 · 세로")] Both,
    }

    // 위치. 가로 = 화면 비율(0 왼쪽 끝 ~ 1 오른쪽 끝). 세로 = 인물은 제자리에서 옮긴 만큼(화면 높이 비율, 위가 +), 소품은 화면 자리(0 아래 ~ 1 위).
    [Serializable, StoryNode("위치", Category = "트윈", Graphs = GraphKinds.Preset, Order = -6)]
    public sealed class MoveTween : TweenNode
    {
        [StoryField("축")] public MoveAxis axis = MoveAxis.X;
        [StoryField("가로")] public float x = 0.5f;
        [StoryField("세로")] public float y;

        public override string Summary => axis == MoveAxis.X ? $"{Who} · 가로 {x:0.##}" : axis == MoveAxis.Y ? $"{Who} · 세로 {y:0.##}" : $"{Who} · {x:0.##}, {y:0.##}";

        protected override void Apply(ActorState actor)
        {
            if (axis != MoveAxis.Y) actor.x = x;
            if (axis != MoveAxis.X) actor.y = y;
        }

        protected override void Apply(PropState prop)
        {
            if (axis != MoveAxis.Y) prop.x = x;
            if (axis != MoveAxis.X) prop.y = y;
        }

        // 프레임 = 화면 자리(0~1), 컷 안 일러 = 프레임 안 자리(0~1).
        protected override void Apply(CutFrameState frame)
        {
            if (axis != MoveAxis.Y) frame.x = x;
            if (axis != MoveAxis.X) frame.y = y;
        }

        protected override void Apply(CutContentState content)
        {
            if (axis != MoveAxis.Y) content.x = x;
            if (axis != MoveAxis.X) content.y = y;
        }
    }

    // 크기(1 = 원래).
    [Serializable, StoryNode("크기", Category = "트윈", Graphs = GraphKinds.Preset, Order = -5)]
    public sealed class ScaleTween : TweenNode
    {
        [StoryField("배율")] public float scale = 1f;

        public override string Summary => $"{Who} · {scale:0.##}배";
        protected override void Apply(ActorState actor) => actor.scale = scale;
        protected override void Apply(PropState prop) => prop.scale = scale;
        protected override void Apply(CutFrameState frame) => frame.scale = scale;
        protected override void Apply(CutContentState content) => content.scale = scale;
    }

    // 회전(도, 시계 반대 방향이 +).
    [Serializable, StoryNode("회전", Category = "트윈", Graphs = GraphKinds.Preset, Order = -4)]
    public sealed class RotateTween : TweenNode
    {
        [StoryField("각도")] public float degrees;

        public override string Summary => $"{Who} · {degrees:0.#}°";
        protected override void Apply(ActorState actor) => actor.rotation = degrees;
        protected override void Apply(PropState prop) => prop.rotation = degrees;
        protected override void Apply(CutFrameState frame) => frame.rotation = degrees;
        protected override void Apply(CutContentState content) => content.rotation = degrees;
    }

    // 투명도(0 = 안 보임, 1 = 다 보임).
    [Serializable, StoryNode("투명도", Category = "트윈", Graphs = GraphKinds.Preset, Order = -3)]
    public sealed class FadeTween : TweenNode
    {
        [StoryField("투명도"), Range(0, 1)] public float alpha = 1f;

        public override string Summary => $"{Who} · {alpha:0.##}";
        protected override void Apply(ActorState actor) => actor.alpha = alpha;
        protected override void Apply(PropState prop) => prop.alpha = alpha;
        protected override void Apply(CutFrameState frame) => frame.alpha = alpha;
        protected override void Apply(CutContentState content) => content.alpha = alpha;
    }

    // 색(곱하는 색 — 흰색이 원래).
    [Serializable, StoryNode("색", Category = "트윈", Graphs = GraphKinds.Preset, Order = -2)]
    public sealed class TintTween : TweenNode
    {
        [StoryField("색")] public Color color = Color.white;

        public override string Summary => $"{Who} · #{ColorUtility.ToHtmlStringRGB(color)}";
        protected override void Apply(ActorState actor) => actor.tint = color;
        protected override void Apply(PropState prop) => prop.tint = color;
        protected override void Apply(CutFrameState frame) => frame.tint = color;
        protected override void Apply(CutContentState content) => content.tint = color;
    }

    // 스프라이트 바꾸기: 그 순간 그림이 바뀐다(시간 0이 기본). 인물 · 컷 안 일러는 표정 ID나 그림, 소품은 그림, 프레임은 모양(마스크) 그림.
    [Serializable, StoryNode("스프라이트 바꾸기", Category = "트윈", Graphs = GraphKinds.Preset, Order = -1)]
    public sealed class SpriteSwapTween : TweenNode
    {
        [StoryField("표정", Choices = StoryChoices.Expression)] public string expression = "";
        [StoryField("그림")] public Sprite sprite;

        public SpriteSwapTween()
        {
            duration = 0f;
        }

        public override string Summary => $"{Who} · {(!string.IsNullOrEmpty(expression) ? expression : sprite != null ? sprite.name : "없음")}";

        protected override void Apply(ActorState actor)
        {
            actor.expression = expression;
            actor.sprite = sprite;
        }

        protected override void Apply(PropState prop) => prop.sprite = sprite;

        protected override void Apply(CutFrameState frame)
        {
            if (sprite != null) frame.sprite = sprite;
        }

        protected override void Apply(CutContentState content)
        {
            content.expression = expression;
            content.sprite = sprite;
        }
    }

    // ── 이벤트 ────────────────────────────────────────────────

    // 줄 끝에서 "이 덩어리가 끝났다"를 이름으로 알린다. 같은 이름의 '이벤트 받기'가 그 순간 시작한다(선으로 이어져 있지 않아도).
    [Serializable, StoryNode("이벤트 보내기", Category = "이벤트", Graphs = GraphKinds.SceneAndPreset, Order = 5)]
    public sealed class TweenEventNode : GraphNode
    {
        public const string FirePort = "fire";

        [StoryField("이름")] public string eventName = "이벤트";
        // 편집 화면에서 선 줄(대상). 실행에는 영향이 없다.
        [StoryField("줄", Lane = true)] public string lane = "";

        public override string Summary => eventName;

        public override IEnumerable<PortInfo> Ports
        {
            get { yield return PortInfo.SignalIn(FirePort, "보내기"); }
        }
    }

    // 같은 이름의 이벤트가 오면 '받음' 신호를 낸다. 여기서 줄을 시작한다.
    [Serializable, StoryNode("이벤트 받기", Category = "이벤트", Graphs = GraphKinds.SceneAndPreset, Order = 6)]
    public sealed class TweenListenNode : GraphNode
    {
        public const string HeardPort = "heard";

        [StoryField("이름")] public string eventName = "이벤트";
        [StoryField("줄", Lane = true)] public string lane = "";

        public override string Summary => eventName;

        public override IEnumerable<PortInfo> Ports
        {
            get { yield return PortInfo.SignalOut(HeardPort, "받음"); }
        }
    }
}
