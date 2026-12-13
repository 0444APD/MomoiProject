using System;
using UnityEngine;

namespace GBible.Dialogue
{
    // 화면을 가리는 막의 모양(잰 것: 눈꺼풀 · 한쪽에서 지나가는 막).
    public enum CoverShape
    {
        // 위아래에서 닫힌다(눈 감기 · 뜨기).
        [InspectorName("눈꺼풀")] Eyelid,
        [InspectorName("왼쪽부터")] Left,
        [InspectorName("오른쪽부터")] Right,
        [InspectorName("위부터")] Up,
        [InspectorName("아래부터")] Down,
    }

    // 화면 가리기: 막이 화면을 '가림'만큼 덮은 모습을 남긴다. 가림 1로 닫고, 다음 노드에서 0으로 연다.
    [Serializable, StoryNode("화면 가리기", Category = "화면", Graphs = GraphKinds.SceneAndPreset)]
    public sealed class CoverEffect : EffectNode
    {
        public const string Key = "cover";

        [StoryField("모양")] public CoverShape shape = CoverShape.Eyelid;
        [StoryField("가림", Steps = "걷기=0|반=0.5|다 가림=1")] [Range(0, 1)] public float amount = 1f;
        [StoryField("색")] public Color color = Color.black;

        public override bool IsState => true;
        public override string Summary => $"{PresetNode.NameOf(shape)} · {amount:0.##}";

        public override void ApplyTo(StageState state, EffectContext context)
        {
            // 0이어도 값을 남긴다 — 지우면 걷히는 중을 섞을 앞뒤가 없어 한 번에 사라진다.
            var value = state.Custom(Key, true);
            value.number = Mathf.Clamp01(amount);
            value.text = (int)shape + "|" + ColorUtility.ToHtmlStringRGB(color);
        }
    }

    public sealed class CoverLayer : IStageLayer
    {
        // 색 판 위 · 레터박스 밑.
        const int Order = StageOrders.Flash + 5;

        public void Draw(TweenFrame frame, IStageCanvas canvas)
        {
            var value = frame.State.Custom(CoverEffect.Key);
            if (value == null || value.number <= 0.0005f) return;
            var parts = (value.text ?? "").Split('|');
            var shape = parts.Length > 0 && int.TryParse(parts[0], out var index) ? (CoverShape)index : CoverShape.Eyelid;
            if (parts.Length < 2 || !ColorUtility.TryParseHtmlString("#" + parts[1], out var color)) color = Color.black;
            var amount = Mathf.Clamp01(value.number);
            switch (shape)
            {
                case CoverShape.Eyelid:
                    Bar(canvas, "막/위", color, 0f, 1f, 1f - amount * 0.5f, 1f);
                    Bar(canvas, "막/아래", color, 0f, 1f, 0f, amount * 0.5f);
                    break;
                case CoverShape.Left: Bar(canvas, "막/위", color, 0f, amount, 0f, 1f); break;
                case CoverShape.Right: Bar(canvas, "막/위", color, 1f - amount, 1f, 0f, 1f); break;
                case CoverShape.Up: Bar(canvas, "막/위", color, 0f, 1f, 1f - amount, 1f); break;
                default: Bar(canvas, "막/위", color, 0f, 1f, 0f, amount); break;
            }
        }

        // 화면 비율로 준 네모(왼쪽 · 오른쪽 · 아래 · 위)를 그 색으로 덮는다. 가장자리는 조금 넘치게.
        static void Bar(IStageCanvas canvas, string key, Color color, float left, float right, float bottom, float top)
        {
            const float over = 0.02f;
            if (left <= 0f) left = -over;
            if (right >= 1f) right = 1f + over;
            if (bottom <= 0f) bottom = -over;
            if (top >= 1f) top = 1f + over;
            var bar = canvas.Part<SpriteRenderer>(key, StageSpace.Overlay);
            bar.sprite = canvas.White;
            bar.transform.localPosition = canvas.OverlayPoint(new Vector2((left + right) * 0.5f, (bottom + top) * 0.5f));
            bar.transform.localRotation = Quaternion.identity;
            var size = canvas.OverlaySize;
            bar.transform.localScale = new Vector3((right - left) * size.x, (top - bottom) * size.y, 1f);
            color.a = 1f;
            bar.color = color;
            bar.maskInteraction = SpriteMaskInteraction.None;
            bar.sortingOrder = Order;
        }
    }
}
