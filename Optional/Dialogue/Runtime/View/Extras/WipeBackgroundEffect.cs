using System;
using UnityEngine;

namespace GBible.Dialogue
{
    public enum WipeDirection { 왼쪽부터, 오른쪽부터 }

    // 와이프로 배경 바꾸기: 끝 모습은 새 배경. 도는 동안은 층이 앞 배경을 부드러운 가장자리로 밀어낸다.
    // 이제 '배경' 노드의 방식(와이프)이 같은 일을 한다 — 이 노드는 지난 자료용으로 남기고 메뉴에는 띄우지 않는다.
    [Serializable, StoryNode("와이프로 배경 바꾸기", Category = "화면", Graphs = GraphKinds.SceneAndPreset, Hidden = true)]
    public sealed class WipeBackgroundEffect : EffectNode
    {
        [StoryField("배경")] public Sprite sprite;
        [StoryField("방향")] public WipeDirection direction = WipeDirection.왼쪽부터;

        public WipeBackgroundEffect() { duration = 1f; }

        public override bool IsState => true;
        public override string Summary => (sprite != null ? sprite.name : "(없음)") + " · " + direction;

        public override void ApplyTo(StageState state, EffectContext context)
        {
            state.backgroundSprite = sprite;
            state.background = "";     // 그림으로 정한 배경 — ID는 비운다
        }
    }

    // 와이프 그리기: 무대는 이미 새 배경을 그리고 있다. 앞 모습(Before)의 배경을 무대 배경과 같은
    // 거리 · 자리 · 크기로(FitBackground) 그 위에 덮고, 진행도만큼 걷어 낸다.
    // 부드러운 가장자리 = 띠를 여러 줄로 나눠 줄마다 앞 배경 한 장 · 마스크 하나 · 투명도 하나.
    public sealed class WipeBackgroundLayer : IStageLayer
    {
        public const int Steps = 12;            // 가장자리 띠를 나눈 줄 수(+ 다 덮인 쪽 한 줄)
        public const float Band = 0.16f;        // 가장자리 띠 너비(화면 가로 비율)
        const int OrdersPerWipe = 2 * (Steps + 1) + 2;

        public void Draw(TweenFrame frame, IStageCanvas canvas)
        {
            var index = 0;
            foreach (var moving in frame.Moving)
            {
                if (!(moving.Clip.Node is WipeBackgroundEffect wipe)) continue;
                if (SameBackground(moving.Before, moving.After)) continue;
                var baseOrder = StageOrders.Background + 1 + index * OrdersPerWipe;     // 새 배경 바로 위
                if (baseOrder + OrdersPerWipe > StageOrders.Standing) break;           // 인물 밑까지만
                DrawWipe(canvas, moving.Before, Mathf.Clamp01(moving.Eased), wipe.direction == WipeDirection.왼쪽부터 ? StageSide.Left : StageSide.Right, $"와이프{index++}", baseOrder);
            }
        }

        public const int Orders = OrdersPerWipe;

        public static bool SameBackground(StageState before, StageState after) =>
            before.backgroundSprite == after.backgroundSprite && (before.background ?? "") == (after.background ?? "");

        // from = 밀어내기 시작하는 쪽(그쪽부터 새 배경이 드러난다). key = 부품 이름의 머리(겹쳐 도는 것마다 다르게).
        public static void DrawWipe(IStageCanvas canvas, StageState before, float progress, StageSide from, string key, int baseOrder)
        {
            var size = canvas.OverlaySize;
            var edge = -Band * 0.5f + progress * (1f + Band);       // 띠 가운데(시작 쪽 0 → 끝 쪽 1)

            for (var s = 0; s <= Steps; s++)
            {
                float low, high, alpha;
                if (s < Steps)
                {
                    low = edge - Band * 0.5f + s * Band / Steps;
                    high = low + Band / Steps;
                    alpha = (s + 0.5f) / Steps;
                }
                else
                {
                    low = edge + Band * 0.5f;
                    high = 1.02f;
                    alpha = 1f;
                }
                low = Mathf.Max(low, -0.02f);
                high = Mathf.Min(high, 1.02f);
                if (high <= low) continue;

                var forward = from == StageSide.Left || from == StageSide.Down;
                var left = forward ? low : 1f - high;
                var right = forward ? high : 1f - low;
                var upright = from == StageSide.Up || from == StageSide.Down;
                var order = baseOrder + 2 * s;

                // 앞 배경 한 장(무대 안 — 무대 배경과 같은 거리 · 자리 · 크기 · 패럴랙스)
                var picture = canvas.Part<SpriteRenderer>($"{key}/그림{s}");
                picture.color = Color.white;                                       // 그림이면 흰색, ID만 있으면 FitBackground가 자리용 색을 적는다
                if (!canvas.FitBackground(picture, before))
                {
                    picture.color = Color.clear;                                   // 앞 모습에 배경이 없었다 — 덮을 것이 없다
                    return;
                }
                var color = picture.color;
                color.a *= alpha;
                picture.color = color;
                picture.sortingOrder = order;
                picture.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;

                // 이 줄만 남기는 마스크(화면에 붙음 — 화면 가로 비율로 자른다)
                var mask = canvas.Part<SpriteMask>($"{key}/가림{s}", StageSpace.Overlay);
                mask.sprite = canvas.White;
                mask.transform.localPosition = canvas.OverlayPoint(upright ? new Vector2(0.5f, (left + right) * 0.5f) : new Vector2((left + right) * 0.5f, 0.5f));
                mask.transform.localRotation = Quaternion.identity;
                mask.transform.localScale = upright ? new Vector3(size.x * 1.04f, (right - left) * size.y, 1f) : new Vector3((right - left) * size.x, size.y * 1.04f, 1f);
                mask.isCustomRangeActive = true;                                  // 이 줄의 그림 하나만 자른다
                mask.frontSortingLayerID = picture.sortingLayerID;
                mask.backSortingLayerID = picture.sortingLayerID;
                mask.frontSortingOrder = order;
                mask.backSortingOrder = order - 1;
            }
        }
    }
}
