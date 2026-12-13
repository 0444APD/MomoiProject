using System;
using UnityEngine;

namespace GBible.Dialogue
{
    // 효과 스프라이트가 나타나며 펼쳐지는 방식.
    public enum FxSpread
    {
        [InspectorName("없음")] None,
        // 가로로 늘어나며(흰 선 · 번개 줄).
        [InspectorName("가로로")] Across,
        [InspectorName("세로로")] Up,
        [InspectorName("커지며")] Grow,
    }

    // 효과 스프라이트: 그림 한 장을 잠깐 띄운다(번개 줄 · 흰 선 · 감정 표시). 한 번짜리 — 무대에 남지 않는다.
    // 대상 줄에 놓으면 그 대상에 붙고(머리 위 · 몸 · 발밑), 화면 줄에 놓으면 '화면 자리'에 뜬다.
    // 시간 = 전체 길이. 그 안에서 '나타남' 동안 떠오르고 마지막 '사라짐' 동안 꺼진다. 펼침은 곡선대로 처음부터 끝까지.
    [Serializable, StoryNode("효과 스프라이트", Category = "움직임", Graphs = GraphKinds.SceneAndPreset)]
    public sealed class SpriteFxEffect : EffectNode
    {
        [StoryField("대상", Lane = true, EmptyLane = TweenLanes.Screen)] public string target = "";
        [StoryField("그림")] public Sprite sprite;
        [StoryField("붙는 곳")] public FxAttach attach = FxAttach.Head;
        [StoryField("화면 자리")] public Vector2 screenPosition = new Vector2(0.5f, 0.5f);
        // 그림의 높이(화면 높이 비율).
        [StoryField("크기", Steps = "작게=0.08|보통=0.18|크게=0.4")] [Min(0.005f)] public float size = 0.18f;
        [StoryField("색")] public Color color = Color.white;
        [StoryField("펼침")] public FxSpread spread = FxSpread.None;
        [StoryField("나타남", Steps = "바로=0|빠르게=0.05|천천히=0.2")] [Min(0)] public float rise = 0.05f;
        [StoryField("사라짐", Steps = "바로=0|빠르게=0.1|천천히=0.3")] [Min(0)] public float fall = 0.1f;

        public SpriteFxEffect() { duration = 0.5f; blockInput = false; }

        public override string Summary => sprite != null ? sprite.name : "없음";

        public override bool ShowsField(string field)
        {
            switch (field)
            {
                case nameof(attach): return !string.IsNullOrEmpty(target);
                case nameof(screenPosition): return string.IsNullOrEmpty(target);
                default: return base.ShowsField(field);
            }
        }

        // 그 진행도(시간 비율)의 투명도(0~1 — 색의 투명도를 곱하기 전).
        public float AlphaAt(float progress)
        {
            var whole = Length;
            if (whole <= 0f) return 0f;
            var time = Mathf.Clamp01(progress) * whole;
            var alpha = 1f;
            if (rise > 0f) alpha = Mathf.Min(alpha, time / rise);
            if (fall > 0f) alpha = Mathf.Min(alpha, (whole - time) / fall);
            return Mathf.Clamp01(alpha);
        }
    }

    public sealed class SpriteFxLayer : IStageLayer
    {
        // 카툰 컷 위 · 어둡게 밑.
        const int Order = StageOrders.Dim - 20;

        public void Draw(TweenFrame frame, IStageCanvas canvas)
        {
            var count = 0;
            foreach (var live in frame.Live)
            {
                if (!(live.Clip.Node is SpriteFxEffect fx)) continue;
                var alpha = fx.AlphaAt(live.Progress) * fx.color.a;
                if (alpha <= 0f) continue;
                var part = canvas.Part<SpriteRenderer>("효과 스프라이트/" + fx.guid);
                part.sprite = fx.sprite != null ? fx.sprite : canvas.White;
                var place = canvas.StagePoint(fx.screenPosition, 0f);
                var id = !string.IsNullOrEmpty(fx.target) ? fx.target : live.Clip.Context?.Target;
                // 대상에 붙는 자리는 카메라를 대상에 맞출 때와 같은 셈(자료에서)이다 — 그림의 빈 여백에 끌려가지 않는다.
                if (!string.IsNullOrEmpty(id) && canvas.TargetPoint(frame.State, id, StageAttach.Up(fx.attach), out var anchor)) place = anchor + new Vector3(0f, 0f, -0.01f);
                part.transform.localPosition = place;
                part.transform.localRotation = Quaternion.identity;
                // 그림의 높이를 화면 높이 비율로 맞춘다(그림이 없으면 흰 네모).
                var tall = fx.size * canvas.ViewHeight;
                var natural = fx.sprite != null ? fx.sprite.bounds.size.y : 1f;
                var scale = natural > 0f ? tall / natural : tall;
                var k = Mathf.Clamp01(live.Eased);
                var wide = fx.spread == FxSpread.Across || fx.spread == FxSpread.Grow ? k : 1f;
                var high = fx.spread == FxSpread.Up || fx.spread == FxSpread.Grow ? k : 1f;
                part.transform.localScale = new Vector3(scale * wide, scale * high, 1f);
                var color = fx.color;
                color.a = alpha;
                part.color = color;
                part.maskInteraction = SpriteMaskInteraction.None;
                part.sortingOrder = Order + Mathf.Min(count++, 15);
            }
        }
    }
}
