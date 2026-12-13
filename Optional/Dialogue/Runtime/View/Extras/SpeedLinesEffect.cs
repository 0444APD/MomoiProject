using System;
using System.Collections.Generic;
using UnityEngine;

namespace GBible.Dialogue
{
    // 집중선: 화면 가운데(대상 줄에 놓으면 그 인물)로 모이는 만화 효과선. 시간 동안 나타났다 사라진다.
    [Serializable, StoryNode("집중선", Category = "움직임", Graphs = GraphKinds.SceneAndPreset)]
    public sealed class SpeedLinesEffect : EffectNode
    {
        // 줄 칸 — 비우면 '화자'가 아니라 '화면' 줄(화면 가운데), 인물 줄로 옮기면 그 ID.
        [StoryField("대상", Lane = true, EmptyLane = TweenLanes.Screen)] public string target = "";
        [StoryField("색")] public Color color = new Color(0f, 0f, 0f, 0.85f);

        public SpeedLinesEffect()
        {
            duration = 0.8f;
            blockInput = false;
        }

        public override string Summary => string.IsNullOrEmpty(target) ? "화면 가운데" : target;
    }

    // 집중선 그리기: 진행도로 나타나고 사라지며, frame.Time으로 떨린다.
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed class SpeedLinesLayer : IStageLayer
    {
        public const int Count = 56;
        const float FlickerRate = 15f;      // 초당 떨림 횟수
        const float FaceHeight = 0.7f;      // 그려진 높이 중 모이는 곳(아래 0 → 위 1) — 얼굴 쪽

        static Sprite wedge;
        static readonly List<Renderer> Drawn = new List<Renderer>();

        public void Draw(TweenFrame frame, IStageCanvas canvas)
        {
            var index = 0;
            foreach (var live in frame.Live)
            {
                if (!(live.Clip.Node is SpeedLinesEffect lines)) continue;
                var focus = FocusOf(canvas, live.Clip.Context, lines.target);
                DrawLines(canvas, lines, focus, live.Progress, live.Eased, frame.Time, index++);
            }
        }

        // 모이는 곳(화면 비율). 빈 칸 = '화면' 줄 → 화면 가운데(Resolve를 부르지 않는다).
        static Vector2 FocusOf(IStageCanvas canvas, EffectContext context, string target)
        {
            var center = new Vector2(0.5f, 0.5f);
            if (string.IsNullOrEmpty(target)) return center;
            var root = canvas.FigureOf(context.Resolve(target));
            if (root == null || canvas.Camera == null) return center;

            // 그려진 크기는 뿌리 아래 Renderer.bounds(월드)로 읽는다 — 읽기만.
            var world = root.position;
            root.GetComponentsInChildren(Drawn);
            var found = false;
            var box = new Bounds();
            foreach (var r in Drawn)
            {
                if (!r.enabled) continue;
                if (found) box.Encapsulate(r.bounds);
                else { box = r.bounds; found = true; }
            }
            Drawn.Clear();
            if (found) world = new Vector3(box.center.x, box.min.y + box.size.y * FaceHeight, box.center.z);
            var view = canvas.Camera.WorldToViewportPoint(world);
            return new Vector2(view.x, view.y);
        }

        static void DrawLines(IStageCanvas canvas, SpeedLinesEffect lines, Vector2 focus, float progress, float eased, float time, int index)
        {
            var fade = Mathf.Clamp01(progress / 0.15f) * Mathf.Clamp01((1f - progress) / 0.45f);
            if (fade <= 0f) return;

            var size = canvas.OverlaySize;
            var diag = size.magnitude;
            Vector3 center = canvas.OverlayPoint(focus);
            var reach = 0f;                                         // 가장 먼 모서리까지
            foreach (var corner in new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one })
                reach = Mathf.Max(reach, Vector2.Scale(corner - focus, size).magnitude);
            var outer = reach + diag * 0.05f;
            var inner = Mathf.Min(size.x, size.y) * 0.32f * Mathf.Lerp(1.35f, 1f, eased);
            var step = Mathf.FloorToInt(time * FlickerRate);
            var sprite = Wedge();

            for (var i = 0; i < Count; i++)
            {
                var angle = (i + 0.8f * (RainLayer.Hash(i, 13) - 0.5f)) / Count * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                var near = inner * (0.75f + 0.5f * RainLayer.Hash(i * 31 + step, 17));
                var width = diag * (0.010f + 0.022f * RainLayer.Hash(i, 19));

                var line = canvas.Part<SpriteRenderer>($"집중선{index}/{i}", StageSpace.Overlay);
                line.sprite = sprite;
                line.transform.localPosition = center + dir * ((near + outer) * 0.5f);
                line.transform.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg - 90f);   // 넓은 끝이 바깥
                line.transform.localScale = new Vector3(width, outer - near, 1f);
                var c = lines.color;
                c.a *= fade;
                line.color = c;
                line.sortingOrder = StageOrders.Dim + 20;
            }
        }

        // 쐐기 그림(1×1, 위가 넓고 아래가 뾰족) — 한 번 만들어 둔다.
        static Sprite Wedge()
        {
            if (wedge != null) return wedge;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var pixels = new Color32[n * n];
            for (var y = 0; y < n; y++)
            {
                var half = 0.5f * n * (y + 0.5f) / n;
                for (var x = 0; x < n; x++)
                {
                    var a = Mathf.Clamp01(half - Mathf.Abs(x + 0.5f - n * 0.5f) + 0.5f);
                    pixels[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false);
            wedge = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n, 0, SpriteMeshType.FullRect);
            wedge.hideFlags = HideFlags.HideAndDontSave;
            return wedge;
        }
    }
}
