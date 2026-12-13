using UnityEngine;

namespace GBible.Dialogue
{
    // 폭발 컷 테두리: 모양 그림이 '폭발'(CutBurst)인 카툰 프레임 뒤에 굵은 검은 테를 그린다.
    // 같은 모양을 검게 칠해 여러 방향으로 조금씩 밀어 겹친다 → 고른 굵기의 바깥 테.
    // 자리는 프레임 뿌리(FigureOf) · 순서는 그 장의 +0 칸(FrameOrder) · 크기는 모양 그림과 size로만 정한다.
    public sealed class CutBurstOutlineLayer : IStageLayer
    {
        public const string ShapeName = "CutBurst";
        public const int Directions = 12;
        public const float Thickness = 0.03f;      // 프레임 높이 대비 테 굵기

        public void Draw(TweenFrame frame, IStageCanvas canvas)
        {
            foreach (var cut in frame.State.frames)
            {
                if (cut == null || cut.sprite == null || cut.sprite.name != ShapeName) continue;
                var root = canvas.FigureOf(cut.id);
                var order = canvas.FrameOrder(cut.id);
                if (root == null || order < 0) continue;                                 // 지금 그려진 프레임이 아니다
                var alpha = Mathf.Clamp01(cut.alpha) * cut.tint.a;
                if (alpha <= 0f) continue;

                var height = cut.size * canvas.ViewHeight;                               // 뿌리 안에서 모양 그림의 높이
                var fit = height / cut.sprite.bounds.size.y;                             // 모양 그림의 크기 배율
                var center = -(Vector3)cut.sprite.bounds.center * fit;                   // 그림 가운데를 뿌리에
                var edge = height * Thickness;                                           // 테 굵기(뿌리 안 단위)

                for (var i = 0; i < Directions; i++)
                {
                    var angle = i * Mathf.PI * 2f / Directions;
                    var part = canvas.Part<SpriteRenderer>($"폭발 테/{cut.id}/{i}");      // 무대 안 — 프레임 뿌리와 같은 좌표계
                    part.sprite = cut.sprite;
                    part.transform.localRotation = root.localRotation;
                    part.transform.localScale = root.localScale * fit;
                    var offset = center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * edge;
                    part.transform.localPosition = root.localPosition + root.localRotation * Vector3.Scale(root.localScale, offset);
                    part.color = new Color(0f, 0f, 0f, alpha);
                    part.maskInteraction = SpriteMaskInteraction.None;
                    part.sortingOrder = order;                                           // +0 칸 — 바탕 뒤, 마스크 밖
                }
            }
        }
    }
}
