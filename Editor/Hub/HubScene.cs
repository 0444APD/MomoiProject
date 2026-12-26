// 통합 모니터 › 게임 화면과 객체 잇기: 게임 화면에서 찍은 것이 어느 객체인지 찾고, 모니터에서 고른 객체가 화면 어디에 있는지 테두리로 보인다.
// 화면에 등록된 것(GameView.Register · RegisterElement)만 찾는다.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace GBible.EditorTools
{
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    static class HubScene
    {
        static VisualElement _catch, _frame;
        static HashSet<string> _ids;
        static Action<string> _picked;
        static string _shown = "";
        static double _until;

        public static bool Picking => _catch?.panel != null;

        // 게임 화면을 한 번 누를 때까지 기다린다. 그동안 게임은 누르기를 받지 않는다. 오른쪽 단추 = 그만.
        public static void Pick(Action<string> picked)
        {
            Stop();
            var overlay = (EditorApplication.isPlaying ? GameScreens.Overlay : null) ?? throw new InvalidOperationException("게임 화면이 아직 없습니다. 게임을 켠 뒤 찍습니다.");
            if (EditorApplication.isPaused) throw new InvalidOperationException("Unity가 멈춰 있어 게임 화면을 찍을 수 없습니다. Scene 창에서 오브젝트를 고르면 됩니다.");
            _ids = HubValues.Ids(HubSession.View);
            _picked = picked;
            _catch = new VisualElement { name = "hub-catch", pickingMode = PickingMode.Position };
            _catch.StretchToParentSize();
            _catch.RegisterCallback<PointerMoveEvent>(e => Point(At(_catch.panel, e.position)));
            _catch.RegisterCallback<PointerDownEvent>(e => e.StopPropagation());
            _catch.RegisterCallback<PointerUpEvent>(e =>
            {
                e.StopPropagation();
                var id = e.button == 0 ? At(_catch.panel, e.position) : null;
                var tell = _picked;
                if (e.button == 0 && id == null) return;   // 빈 곳은 그냥 지나간다
                Stop();
                if (id != null) tell?.Invoke(id);
            });
            overlay.Add(_catch);
        }

        public static void Stop()
        {
            _catch?.RemoveFromHierarchy();
            _catch = null;
            _picked = null;
            Point(null);
        }

        // 그 자리에 있는 객체: 화면의 칸이 먼저(겹치면 작은 것), 그다음 월드의 오브젝트(겹치면 누른 곳이 가운데에 가까운 것).
        static string At(IPanel panel, Vector2 at)
        {
            var element = GameView.AllElements.Where(e => _ids.Contains(e.id) && Visible(e.element) && e.element.worldBound.Contains(at)).OrderBy(e => Area(e.element.worldBound)).Select(e => e.id).FirstOrDefault();
            if (element != null) return element;
            return GameView.All.Where(v => _ids.Contains(v.id)).Select(v => (v.id, on: Bounds(panel, v.view, out var rect), rect)).Where(v => v.on && v.rect.Contains(at)).OrderBy(v => Off(v.rect, at)).Select(v => v.id).FirstOrDefault();
        }

        static float Area(Rect rect) => rect.width * rect.height;
        static float Off(Rect rect, Vector2 at) => Mathf.Max(Mathf.Abs(at.x - rect.center.x) / rect.width, Mathf.Abs(at.y - rect.center.y) / rect.height);
        static bool Visible(VisualElement element) => element.resolvedStyle.display != DisplayStyle.None && element.resolvedStyle.visibility == Visibility.Visible && element.resolvedStyle.opacity > 0;

        // 오브젝트가 화면에서 차지하는 네모.
        static bool Bounds(IPanel panel, GameObject view, out Rect rect)
        {
            rect = default;
            var camera = Camera.main;
            if (camera == null || !view.activeInHierarchy) return false;
            var renderers = view.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToList();
            if (renderers.Count == 0) return false;
            var box = renderers[0].bounds;
            foreach (var r in renderers.Skip(1)) box.Encapsulate(r.bounds);
            Vector2 min = Vector2.one * float.MaxValue, max = Vector2.one * float.MinValue;
            for (int i = 0; i < 8; i++)
            {
                var corner = box.center + Vector3.Scale(box.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i >> 1 & 2) - 1));
                if (camera.WorldToViewportPoint(corner).z <= 0) return false;
                var on = RuntimePanelUtils.CameraTransformWorldToPanel(panel, corner, camera);
                min = Vector2.Min(min, on);
                max = Vector2.Max(max, on);
            }
            rect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            return true;
        }

        // ── 테두리 ────────────────────────────────────────────

        // 잠깐 보였다 사라진다(고른 직후).
        public static void Flash(string id) => Frame(id, 1.6);
        // 가리키는 동안 보인다. null = 그만.
        public static void Point(string id) => Frame(id, id == null ? 0 : 60);

        static void Frame(string id, double seconds)
        {
            _shown = id ?? "";
            _until = EditorApplication.timeSinceStartup + seconds;
            if (_frame?.panel == null && _shown.Length > 0 && EditorApplication.isPlaying && GameScreens.Overlay is VisualElement overlay)
            {
                _frame = new VisualElement { name = "hub-frame", pickingMode = PickingMode.Ignore };
                var s = _frame.style;
                s.position = Position.Absolute;
                s.borderTopWidth = s.borderBottomWidth = s.borderLeftWidth = s.borderRightWidth = 2;
                s.borderTopColor = s.borderBottomColor = s.borderLeftColor = s.borderRightColor = new Color(0.99f, 0.36f, 0.51f);
                s.borderTopLeftRadius = s.borderTopRightRadius = s.borderBottomLeftRadius = s.borderBottomRightRadius = 6;
                _frame.schedule.Execute(Place).Every(33);
                overlay.Add(_frame);
            }
            Place();
        }

        static void Place()
        {
            if (_frame?.panel == null) return;
            var rect = default(Rect);
            var on = _shown.Length > 0 && EditorApplication.timeSinceStartup < _until;
            if (on) on = GameView.FindElement(_shown) is VisualElement element ? Visible(element) && (rect = element.worldBound).width > 0 : GameView.Find(_shown) is GameObject view && view != null && Bounds(_frame.panel, view, out rect);
            _frame.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            if (!on) { if (EditorApplication.timeSinceStartup >= _until || _shown.Length == 0) { _frame.RemoveFromHierarchy(); _frame = null; } return; }
            var corner = _frame.parent.WorldToLocal(rect.position);
            _frame.style.left = corner.x - 4;
            _frame.style.top = corner.y - 4;
            _frame.style.width = rect.width + 8;
            _frame.style.height = rect.height + 8;
        }

        // Scene 창이나 하이어라키에서 고른 오브젝트가 어느 객체인가(부모까지 거슬러 본다).
        public static string IdOf(GameObject picked)
        {
            if (picked == null || !EditorApplication.isPlaying) return null;
            var all = GameView.All.GroupBy(v => v.view).ToDictionary(g => g.Key, g => g.First().id);
            for (var at = picked.transform; at != null; at = at.parent)
                if (all.TryGetValue(at.gameObject, out var id)) return id;
            return null;
        }
    }
}
