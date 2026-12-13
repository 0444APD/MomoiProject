using System;
using UnityEngine;

namespace GBible.Dialogue
{
    // 배경 색: 배경에만 색을 입힌 모습을 남긴다(붉게 · 어둡게 — 인물 · 컷은 그대로). 세기 0으로 푼다.
    [Serializable, StoryNode("배경 색", Category = "화면", Graphs = GraphKinds.SceneAndPreset)]
    public sealed class BackgroundTintEffect : EffectNode
    {
        public const string Key = "backTint";

        [StoryField("색")] public Color color = new Color(0.8f, 0.1f, 0.1f, 1f);
        [StoryField("세기", Steps = "풀기=0|약=0.2|중=0.4|강=0.7")] [Range(0, 1)] public float amount = 0.4f;

        public override bool IsState => true;
        public override string Summary => $"#{ColorUtility.ToHtmlStringRGB(color)} · {amount:0.##}";

        public override void ApplyTo(StageState state, EffectContext context)
        {
            // 0이어도 값을 남긴다(풀리는 중을 섞으려고). 색은 시작하는 순간 새 색으로 바뀐다.
            var value = state.Custom(Key, true);
            value.number = Mathf.Clamp01(amount);
            value.text = ColorUtility.ToHtmlStringRGB(color);
        }
    }

    public sealed class BackgroundTintLayer : IStageLayer
    {
        // 배경을 바꾸는 층 위 · 딤(BackDimLayer) 밑.
        const int Order = StageOrders.Standing - 3;

        public void Draw(TweenFrame frame, IStageCanvas canvas)
        {
            var value = frame.State.Custom(BackgroundTintEffect.Key);
            if (value == null || value.number <= 0.0005f) return;
            if (!ColorUtility.TryParseHtmlString("#" + value.text, out var color)) color = Color.red;
            color.a = Mathf.Clamp01(value.number);
            var cover = canvas.Part<SpriteRenderer>("배경 색", StageSpace.Overlay);
            cover.sprite = canvas.White;
            cover.transform.localPosition = canvas.OverlayPoint(new Vector2(0.5f, 0.5f));
            cover.transform.localRotation = Quaternion.identity;
            var size = canvas.OverlaySize;
            cover.transform.localScale = new Vector3(size.x * 1.02f, size.y * 1.02f, 1f);
            cover.color = color;
            cover.maskInteraction = SpriteMaskInteraction.None;
            cover.sortingOrder = Order;
        }
    }
}
