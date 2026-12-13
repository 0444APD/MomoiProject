using UnityEngine;

namespace GBible.Dialogue
{
    // 딤 그리기(연출 프리셋 '등장'의 부가 효과 — StageBackDim): 대상 뒤의 것을 검은 막으로 덮는다.
    //   뒤 전부 = 대상이 카툰 컷이면 그 컷 바로 밑(배경 · 스탠딩 · 뒤 컷이 어두워진다), 스탠딩 · 소품이면 스탠딩 밑(배경이 어두워진다).
    //   배경만 = 배경 바로 위(스탠딩 · 컷은 그대로).
    // 화면 전체 '어둡게'(StageState.dim)는 컷까지 덮으므로 따로 둔다.
    public sealed class BackDimLayer : IStageLayer
    {
        // 배경 위 · 스탠딩 밑(배경을 바꾸는 층이 쓰는 칸보다 위).
        const int OverBackground = StageOrders.Standing - 2;
        const int UnderStanding = StageOrders.Standing - 1;

        public void Draw(TweenFrame frame, IStageCanvas canvas)
        {
            if (!StageBackDim.Read(frame.State, out var target, out var range, out var depth)) return;
            var cover = canvas.Part<SpriteRenderer>("딤", StageSpace.Overlay);
            cover.sprite = canvas.White;
            cover.transform.localPosition = canvas.OverlayPoint(new Vector2(0.5f, 0.5f));
            cover.transform.localRotation = Quaternion.identity;
            var size = canvas.OverlaySize;
            cover.transform.localScale = new Vector3(size.x, size.y, 1f);
            cover.color = new Color(0f, 0f, 0f, depth);
            cover.maskInteraction = SpriteMaskInteraction.None;
            cover.sortingOrder = OrderOf(canvas, target, range);
        }

        static int OrderOf(IStageCanvas canvas, string target, BackDimRange range)
        {
            if (range == BackDimRange.Background) return OverBackground;
            // 컷 안 일러("프레임/이름")면 그 프레임.
            var frameId = StageState.SplitCut(target, out var owner, out _) ? owner : target;
            var order = string.IsNullOrEmpty(frameId) ? -1 : canvas.FrameOrder(frameId);
            // 그 컷의 첫 칸 바로 밑 = 앞 컷의 맨 위 칸(이름표 자리)이라 앞 컷의 그림을 모두 덮는다.
            return order >= 0 ? order - 1 : UnderStanding;
        }
    }
}
