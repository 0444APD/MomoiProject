using System;
using UnityEngine;

namespace GBible.Dialogue
{
    // 비: 세기(0~1)를 무대에 남긴다. 0이면 그친다. 시간 동안 앞 세기에서 부드럽게 바뀐다.
    [Serializable, StoryNode("비", Category = "화면", Graphs = GraphKinds.SceneAndPreset)]
    public sealed class RainEffect : EffectNode
    {
        public const string Key = "rain";

        [StoryField("세기"), Range(0f, 1f)] public float intensity = 0.7f;

        public RainEffect()
        {
            duration = 1f;
            blockInput = false;     // 내리고 그치는 연출 — 클릭으로 넘길 수 있다
        }

        public override bool IsState => true;
        public override string Summary => intensity <= 0f ? "그침" : $"세기 {intensity:0.##}";

        public override void ApplyTo(StageState state, EffectContext context)
        {
            state.Custom(Key, true).number = Mathf.Clamp01(intensity);
        }
    }

    // 비 그리기: 화면에 붙은 빗줄기. 자리는 frame.Time과 고정 해시로만 정한다.
    public sealed class RainLayer : IStageLayer
    {
        const int MaxStreaks = 140;
        const float Drift = 0.12f;          // 한 번 떨어지는 동안 옆으로 가는 양(화면 가로 비율)

        public void Draw(TweenFrame frame, IStageCanvas canvas)
        {
            var rain = frame.State.Custom(RainEffect.Key);
            if (rain == null || rain.number <= 0f) return;

            var amount = Mathf.Clamp01(rain.number) * MaxStreaks;
            var count = Mathf.CeilToInt(amount);
            var size = canvas.OverlaySize;
            var time = frame.Time;

            for (var i = 0; i < count; i++)
            {
                var speed = 0.9f + 0.7f * Hash(i, 2);          // 초당 화면 높이
                var length = 0.05f + 0.07f * Hash(i, 3);       // 화면 높이 비율
                var phase = Frac(Hash(i, 1) + time * speed);
                var fall = 1f + 2f * length;
                var y = 1f + length - phase * fall;
                var x = -Drift + Hash(i, 4) * (1f + Drift) + phase * Drift;

                var vx = Drift * size.x;
                var vy = fall * size.y;
                var angle = Mathf.Atan2(vx, vy) * Mathf.Rad2Deg;

                var streak = canvas.Part<SpriteRenderer>("비/" + i, StageSpace.Overlay);
                streak.sprite = canvas.White;
                streak.transform.localPosition = canvas.OverlayPoint(new Vector2(x, y));
                streak.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
                streak.transform.localScale = new Vector3(size.y * 0.0025f, size.y * length, 1f);
                var alpha = (0.25f + 0.35f * Hash(i, 5)) * Mathf.Clamp01(amount - i);
                streak.color = new Color(0.82f, 0.88f, 1f, alpha);
                streak.sortingOrder = StageOrders.Illustration - 10;   // 인물 위, 풀일러 · 카툰 컷 아래
            }
        }

        internal static float Hash(int i, int salt)
        {
            var s = Mathf.Sin(i * 127.1f + salt * 311.7f) * 43758.5453f;
            return s - Mathf.Floor(s);
        }

        static float Frac(float v) => v - Mathf.Floor(v);
    }
}
