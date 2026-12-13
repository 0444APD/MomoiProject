using UnityEngine;

namespace GBible.Dialogue
{
    // '배경' 노드가 바뀌는 중을 그린다(방식: 페이드 · 검정 거쳐 · 와이프). 무대는 이미 새 배경을 그리고 있다.
    //   페이드     = 앞 배경을 새 배경 위에 덮고 옅어지게.
    //   검정 거쳐  = 화면 전체를 검은 막으로 덮었다 연다. 막이 다 덮이기 전까지는 앞 배경을 그대로 보인다.
    //   와이프     = 앞 배경을 부드러운 가장자리로 밀어낸다(WipeBackgroundLayer.DrawWipe).
    public sealed class BackgroundChangeLayer : IStageLayer
    {
        // 색 판 바로 밑(인물 · 컷 · 어둡게 위) — 검은 막은 장면 전체를 덮는다.
        const int BlackOrder = StageOrders.Flash - 1;
        // 배경을 바꾸는 층이 쓰는 칸의 끝(이 위는 배경 색 · 딤).
        const int Top = StageOrders.Standing - 4;

        public void Draw(TweenFrame frame, IStageCanvas canvas)
        {
            var index = 0;
            foreach (var moving in frame.Moving)
            {
                if (!(moving.Clip.Node is BackgroundEffect change)) continue;
                if (WipeBackgroundLayer.SameBackground(moving.Before, moving.After)) continue;
                var baseOrder = StageOrders.Background + 1 + index * WipeBackgroundLayer.Orders;
                if (baseOrder + WipeBackgroundLayer.Orders > Top) break;
                var key = $"배경 바꿈{index++}";
                switch (change.way)
                {
                    case BackgroundWay.Fade:
                        DrawOld(canvas, moving.Before, key, baseOrder, 1f - Mathf.Clamp01(moving.Eased));
                        break;
                    case BackgroundWay.Wipe:
                        WipeBackgroundLayer.DrawWipe(canvas, moving.Before, Mathf.Clamp01(moving.Eased), change.wipeFrom, key, baseOrder);
                        break;
                    case BackgroundWay.Black:
                    {
                        var black = change.BlackAt(moving.Progress, out var swapped);
                        if (!swapped) DrawOld(canvas, moving.Before, key, baseOrder, 1f);
                        var cover = canvas.Part<SpriteRenderer>(key + "/검정", StageSpace.Overlay);
                        cover.sprite = canvas.White;
                        cover.transform.localPosition = canvas.OverlayPoint(new Vector2(0.5f, 0.5f));
                        cover.transform.localRotation = Quaternion.identity;
                        var size = canvas.OverlaySize;
                        cover.transform.localScale = new Vector3(size.x * 1.02f, size.y * 1.02f, 1f);
                        cover.color = new Color(0f, 0f, 0f, Mathf.Clamp01(black));
                        cover.maskInteraction = SpriteMaskInteraction.None;
                        cover.sortingOrder = BlackOrder;
                        break;
                    }
                }
            }
        }

        static void DrawOld(IStageCanvas canvas, StageState before, string key, int order, float alpha)
        {
            if (alpha <= 0f) return;
            var old = canvas.Part<SpriteRenderer>(key + "/앞");
            if (!canvas.FitBackground(old, before))
            {
                old.color = Color.clear;        // 앞 모습에 배경이 없었다 — 덮을 것이 없다
                return;
            }
            var color = old.color;
            color.a *= alpha;
            old.color = color;
            old.maskInteraction = SpriteMaskInteraction.None;
            old.sortingOrder = order;
        }
    }
}
