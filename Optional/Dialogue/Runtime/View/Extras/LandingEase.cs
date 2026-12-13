using UnityEngine;

namespace GBible.Dialogue
{
    // 착지: 떨어지듯 닿고, 작게 한 번 튀었다가 멈춘다(보통 바운스보다 작다).
    [StoryEnumValue(typeof(Ease), 100, "착지")]
    public sealed class LandingEase : IStoryEase
    {
        public const float Touch = 0.6f;        // 처음 닿는 시각
        public const float Rebound = 0.28f;     // 튀는 힘(되튐 계수) — 튀는 높이는 이것의 제곱
        public static float BounceEnd => Touch * (1f + 2f * Rebound);   // 다시 닿는 시각

        public float Evaluate(float t)
        {
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            if (t < Touch) { var u = t / Touch; return u * u; }          // 점점 빨리 떨어진다
            var gravity = 2f / (Touch * Touch);
            var lift = Rebound * 2f / Touch;                              // 되튀는 첫 속도
            var s = t - Touch;
            var height = lift * s - 0.5f * gravity * s * s;
            return height > 0f ? 1f - height : 1f;                        // 다시 닿으면 멈춘다
        }
    }
}
