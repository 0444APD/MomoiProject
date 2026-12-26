// 통합 모니터 › 대화의 글 고르기. 끌면 문단 · 표 · 코드를 이어서 고르고(두 번 누르면 낱말, 세 번이나 오른쪽 단추로 누르면 문단), 고른 곳 옆에 '복사' · '인용'이 뜬다.
// Unity의 글 고르기는 글 하나 안에서만 된다. 그래서 눌린 것을 먼저 받아 직접 고르고 칠한다 — 글자의 자리는 Unity가 알려 준다.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UIElements;

namespace GBible.EditorTools
{
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed class HubSelect
    {
        struct Spot { public Label On; public int At; }

        // 글 속의 한 줄. 글자 From부터 Next 앞까지가 이 줄에 있다.
        struct Row { public int From, Next; public float Left, Right, Bottom; }

        const float Start = 4, Edge = 24;   // 이만큼 끌면 고르기 시작한다 · 끝에 이만큼 다가가면 굴린다
        static readonly Color Tint = new Color(0.56f, 0.78f, 1f, 0.27f);
        static readonly Regex Tags = new Regex("<(?!\u200B)[^>]*>");

        readonly ScrollView _scroll;
        readonly VisualElement _column, _paint = new VisualElement { pickingMode = PickingMode.Ignore }, _bar;
        readonly Action<string> _copy;
        readonly IVisualElementScheduledItem _roll;
        readonly Dictionary<Label, (string text, float width, List<Row> rows)> _rows = new Dictionary<Label, (string, float, List<Row>)>();
        List<Label> _texts;       // 위에서 아래로. 화면이 바뀌면 다시 모은다
        Spot _from, _to;          // 누른 곳 · 지금 가리키는 곳
        bool _pressed, _dragging;
        Vector2 _down, _at;

        // copy · quote = 고른 것으로 할 일.
        public HubSelect(ScrollView scroll, VisualElement column, Action<string> copy, Action<List<(HubItem item, string text)>> quote)
        {
            (_scroll, _column, _copy) = (scroll, column, copy);
            _paint.AddToClassList("hub-picked__paint");
            _paint.generateVisualContent += Paint;
            _bar = HubUi.Box("hub-picked", HubUi.Button("복사", Copy, "", "클립보드에 복사합니다."), HubUi.Button("인용", () => quote(Pieces()), "", "고른 글과 그 자리를 쓰는 칸에 붙입니다."));
            _bar.name = "hub-picked";
            _bar.Show(false);
            scroll.Add(_paint);
            scroll.Add(_bar);

            column.focusable = true;   // 복사 단축키를 받는다
            column.RegisterCallback<PointerDownEvent>(Down, TrickleDown.TrickleDown);
            column.RegisterCallback<PointerMoveEvent>(Move, TrickleDown.TrickleDown);
            column.RegisterCallback<PointerUpEvent>(Up, TrickleDown.TrickleDown);
            column.RegisterCallback<PointerCaptureOutEvent>(_ => Release());
            column.RegisterCallback<GeometryChangedEvent>(_ => Renew());
            column.RegisterCallback<ValidateCommandEvent>(e => { if (e.commandName == "Copy" && Any) e.StopPropagation(); });
            column.RegisterCallback<ExecuteCommandEvent>(e => { if (e.commandName == "Copy" && Any) { Copy(); e.StopPropagation(); } });
            column.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode == KeyCode.Escape && Any) { Clear(); e.StopPropagation(); } });
            scroll.verticalScroller.valueChanged += _ => { if (Any) _paint.MarkDirtyRepaint(); };
            _roll = scroll.schedule.Execute(Roll).Every(30);
            _roll.Pause();
        }

        public bool Any => _from.On != null && (_from.On != _to.On || _from.At != _to.At);

        public void Clear()
        {
            var any = Any;
            (_from, _to) = (default, default);
            _bar.Show(false);
            _rows.Clear();
            if (any) _paint.MarkDirtyRepaint();
        }

        // 줄이 새로 붙거나 바뀐 뒤: 고른 글이 사라졌으면 놓는다.
        public void Renew()
        {
            _texts = null;
            if (_from.On == null) return;
            if (Gone(_from) || Gone(_to)) { Release(); Clear(); return; }
            _rows.Clear();
            _paint.MarkDirtyRepaint();
        }

        bool Gone(Spot spot) => !_column.Contains(spot.On) || !Seen(spot.On) || spot.At > Plain(spot.On).Length;

        // ── 누르고 끌기 ───────────────────────────────────────

        void Down(PointerDownEvent e)
        {
            var on = e.target as Label;
            if (on == null || !on.selection.isSelectable) { if (e.button == 0) Clear(); return; }
            // 글 하나만 고르는 Unity의 것이 시작되지 않게 한다(오른쪽 단추의 Unity 메뉴도). 링크는 떼는 것을 보므로 그대로 눌린다.
            e.StopImmediatePropagation();
            _column.focusController?.IgnoreEvent(e);
            _column.Focus();
            _texts = null;
            var spot = Find(e.position);
            if (e.button == 1) { if (!Any) Take(spot.On, 0, Plain(spot.On).Length); Offer(); return; }
            if (e.button != 0) return;
            (_pressed, _dragging, _down, _at) = (true, false, e.position, e.position);
            _bar.Show(false);
            if (e.shiftKey && _from.On != null) { _to = spot; _paint.MarkDirtyRepaint(); return; }
            Clear();
            if (e.clickCount == 2) { var (a, b) = Word(Plain(spot.On), spot.At); Take(spot.On, a, b); }
            else if (e.clickCount > 2) Take(spot.On, 0, Plain(spot.On).Length);
            else (_from, _to) = (spot, spot);
        }

        void Move(PointerMoveEvent e)
        {
            if (!_pressed) return;
            if ((e.pressedButtons & 1) == 0) { Release(); return; }
            _at = e.position;
            if (!_dragging)
            {
                if ((_at - _down).magnitude < Start) return;
                _dragging = true;
                _column.CapturePointer(e.pointerId);
                _roll.Resume();
            }
            Extend();
            e.StopImmediatePropagation();
        }

        void Up(PointerUpEvent e)
        {
            if (e.button == 1 && e.target is Label label && label.selection.isSelectable) { e.StopImmediatePropagation(); return; }
            if (!_pressed) return;
            var dragged = _dragging;
            Release();
            if (Any) Offer();
            if (!dragged) return;
            e.StopImmediatePropagation();   // 끌다 뗀 자리의 링크가 열리지 않게
            if (_column.HasPointerCapture(e.pointerId)) _column.ReleasePointer(e.pointerId);
        }

        void Release()
        {
            (_pressed, _dragging) = (false, false);
            _roll.Pause();
        }

        void Extend()
        {
            var to = Find(_at);
            if (to.On == _to.On && to.At == _to.At) return;
            _to = to;
            _paint.MarkDirtyRepaint();
        }

        void Roll()
        {
            var view = _scroll.contentViewport.worldBound;
            var over = _at.y < view.yMin + Edge ? _at.y - view.yMin - Edge : _at.y > view.yMax - Edge ? _at.y - view.yMax + Edge : 0;
            if (over == 0) return;
            HubUi.Roll(_scroll, Mathf.Clamp(over * 0.6f, -48, 48));
            Extend();
        }

        void Take(Label on, int from, int to)
        {
            (_from, _to) = (new Spot { On = on, At = from }, new Spot { On = on, At = to });
            _paint.MarkDirtyRepaint();
        }

        // 고른 끝의 옆에 '복사' · '인용'을 띄운다. 늘 보이는 자리에 둔다.
        void Offer()
        {
            var (_, last) = Ends();
            var head = _to.On == last.On && _to.At == last.At;   // 아래로 끌었으면 아래에, 위로 끌었으면 위에
            var row = Rows(_to.On).FindLast(r => r.From <= _to.At);
            var at = _paint.WorldToLocal(_to.On.LocalToWorld(new Vector2(Caret(_to.On, _to.At).x, row.Bottom)));
            const float wide = 112, tall = 34;
            var (top, view) = (_scroll.scrollOffset.y, _scroll.contentViewport.layout);
            _bar.style.left = Mathf.Clamp(at.x - wide / 2, 8, Mathf.Max(8, view.width - wide - 12));
            _bar.style.top = Mathf.Clamp(head ? at.y + 8 : at.y - Tall(_to.On) - tall - 6, top + 6, Mathf.Max(top + 6, top + view.height - tall - 6));
            _bar.Show(true);
        }

        void Copy()
        {
            _copy(Text());
            _bar.Show(false);
        }

        // ── 글자의 자리 ───────────────────────────────────────

        // 화면에 보이는 글자들(꾸밈 표시를 뺀 것). 자리의 번호는 이 글의 번호와 같다.
        static string Plain(TextElement on) => Tags.Replace(on.text, "");

        // 그 글자 앞의 자리. y는 그 줄의 아래 끝이다.
        static Vector2 Caret(TextElement on, int at)
        {
#if UNITY_6000_7_OR_NEWER
            return on.selection.GetCursorPositionFromStringIndex(at);
#else
            on.selection.cursorIndex = at;
            if (on.selection.cursorIndex == at) return on.selection.cursorPosition;
            _ = on.selection.cursorPosition;   // 자리를 아직 재지 않은 글은 한 번 물으면 잰다
            on.selection.cursorIndex = at;
            return on.selection.cursorPosition;
#endif
        }

        static float Tall(TextElement on) => on.resolvedStyle.fontSize * 1.2f;

        List<Row> Rows(Label on)
        {
            var text = Plain(on);
            if (_rows.TryGetValue(on, out var known) && known.text == text && known.width == on.layout.width) return known.rows;
            var rows = new List<Row>();
            for (int from = 0; ; )
            {
                var start = Caret(on, from);
                int low = from, high = text.Length;
                while (low < high) { var middle = (low + high + 1) / 2; if (Caret(on, middle).y <= start.y + 1) low = middle; else high = middle - 1; }
                var end = Caret(on, low).x;
                var last = low >= text.Length;
                // 줄이 넘어간 자리의 마지막 글자는 다음 자리가 아랫줄이라 폭을 물을 수 없다 — 한글 · 한자의 폭으로 보고 칸 안에서 멈춘다.
                if (!last && !char.IsWhiteSpace(text[low])) end = Mathf.Min(end + on.resolvedStyle.fontSize * (text[low] >= 0x1100 ? 0.87f : 0.55f), on.contentRect.xMax);
                rows.Add(new Row { From = from, Next = last ? text.Length : low + 1, Left = start.x, Right = end, Bottom = start.y });
                if (last) break;
                from = low + 1;
            }
            _rows[on] = (text, on.layout.width, rows);
            return rows;
        }

        bool Seen(VisualElement element)
        {
            for (; element != null && element != _column; element = element.parent)
                if (element.resolvedStyle.display == DisplayStyle.None) return false;
            return true;
        }

        List<Label> Texts() => _texts ??= _column.Query<Label>().Where(l => l.selection.isSelectable && l.text.Length > 0 && l.layout.height > 0 && Seen(l)).ToList();

        // 화면의 그 점에 가장 가까운 글자 자리.
        Spot Find(Vector2 at)
        {
            Label best = null;
            var (down, side) = (float.MaxValue, float.MaxValue);
            foreach (var on in Texts())
            {
                var box = on.worldBound;
                var y = Mathf.Max(box.yMin - at.y, at.y - box.yMax, 0);
                var x = Mathf.Max(box.xMin - at.x, at.x - box.xMax, 0);
                if (y > down || y == down && x >= side) continue;
                (best, down, side) = (on, y, x);
            }
            if (best == null) return default;
            var spot = best.WorldToLocal(at);
            var rows = Rows(best);
            if (spot.y < 0) return new Spot { On = best, At = 0 };
            if (spot.y > best.layout.height) return new Spot { On = best, At = rows[rows.Count - 1].Next };
            var row = rows.FindIndex(r => r.Bottom >= spot.y - 2);
            if (row < 0) row = rows.Count - 1;
            var line = rows[row];
            // 그 줄에서 점의 왼쪽에 있는 마지막 자리와 그다음 자리 가운데 가까운 쪽.
            var most = row == rows.Count - 1 ? line.Next : line.Next - 1;
            int low = line.From, high = most;
            while (low < high) { var middle = (low + high + 1) / 2; if (Caret(best, middle).x <= spot.x) low = middle; else high = middle - 1; }
            var here = Caret(best, low).x;
            if (low < most) { if (Caret(best, low + 1).x - spot.x < spot.x - here) low++; }
            else if (most < line.Next && line.Right > here && spot.x > (here + line.Right) / 2) low++;
            return new Spot { On = best, At = low };
        }

        static (int, int) Word(string text, int at)
        {
            bool Letter(int i) => i >= 0 && i < text.Length && (char.IsLetterOrDigit(text[i]) || text[i] == '_');
            if (!Letter(at) && Letter(at - 1)) at--;
            if (!Letter(at)) return (at, Mathf.Min(at + 1, text.Length));
            var (from, to) = (at, at);
            while (Letter(from - 1)) from--;
            while (Letter(to)) to++;
            return (from, to);
        }

        // ── 고른 것 ───────────────────────────────────────────

        (Spot first, Spot last) Ends()
        {
            if (_from.On == _to.On) return _from.At <= _to.At ? (_from, _to) : (_to, _from);
            return Texts().IndexOf(_from.On) < Texts().IndexOf(_to.On) ? (_from, _to) : (_to, _from);
        }

        IEnumerable<(Label on, int from, int to)> Parts()
        {
            if (!Any) yield break;
            var (first, last) = Ends();
            var texts = Texts();
            for (int i = Mathf.Max(0, texts.IndexOf(first.On)); i < texts.Count; i++)
            {
                yield return (texts[i], texts[i] == first.On ? first.At : 0, texts[i] == last.On ? last.At : Plain(texts[i]).Length);
                if (texts[i] == last.On) yield break;
            }
        }

        public string Text() => string.Join("\n\n", Pieces().Select(p => p.text));

        // 말 하나마다 나눈 글. item = 그 글이 든 대화의 토막.
        public List<(HubItem item, string text)> Pieces()
        {
            var pieces = new List<(HubItem item, string text)>();
            Label was = null;
            var b = new StringBuilder();
            foreach (var (on, from, to) in Parts())
            {
                var part = Plain(on).Substring(from, Mathf.Max(0, to - from)).Replace("\u200B", "");
                if (from == 0 && part.Length > 0 && Up(on, "hub-md__item") is VisualElement row && row[0] is Label mark && mark != on)
                    part = new string(' ', Mathf.Max(0, Mathf.RoundToInt((row.resolvedStyle.marginLeft - 4) / 18)) * 2) + mark.text + " " + part;
                var item = ItemOf(on);
                if (was != null && ItemOf(was) != item) { pieces.Add((ItemOf(was), b.ToString())); b.Clear(); }
                else if (was != null) b.Append(Between(was, on));
                b.Append(part);
                was = on;
            }
            if (was != null) pieces.Add((ItemOf(was), b.ToString()));
            return pieces.Where(p => p.text.Trim().Length > 0).ToList();
        }

        static string Between(VisualElement was, VisualElement now)
        {
            bool Same(string kind) => Up(was, kind) is VisualElement box && box == Up(now, kind);
            if (Same("hub-table__row")) return "\t";
            return Same("hub-table") || Same("hub-diff") || Up(was, "hub-md__item") != null && Up(now, "hub-md__item") != null ? "\n" : "\n\n";
        }

        static VisualElement Up(VisualElement element, string kind)
        {
            while (element != null && !element.ClassListContains(kind)) element = element.parent;
            return element;
        }

        static HubItem ItemOf(VisualElement element)
        {
            while (element != null && !(element.userData is HubItem)) element = element.parent;
            return element?.userData as HubItem;
        }

        // ── 칠하기 ────────────────────────────────────────────

        // 보이는 곳만 칠한다. 옆으로 굴러가는 코드는 그 상자 안에서만.
        void Paint(MeshGenerationContext context)
        {
            if (!Any) return;
            var p = context.painter2D;
            p.fillColor = Tint;
            var view = _scroll.contentViewport.worldBound;
            foreach (var (on, from, to) in Parts())
            {
                if (!on.worldBound.Overlaps(view)) continue;
                var clip = on.GetFirstAncestorOfType<ScrollView>() is ScrollView box && box != _scroll ? box.contentViewport.worldBound : view;
                var tall = Tall(on);
                var rows = Rows(on);
                for (int i = 0; i < rows.Count; i++)
                {
                    var row = rows[i];
                    var under = i + 1 < rows.Count ? Mathf.Clamp(rows[i + 1].Bottom - tall - row.Bottom, 0, 3) : 3;   // 아랫줄의 칠과 겹치지 않게
                    var (a, b) = (Mathf.Max(from, row.From), Mathf.Min(to, row.Next));
                    if (a >= b) continue;
                    var left = a == row.From ? row.Left : Caret(on, a).x;
                    var right = b == row.Next ? row.Right : Caret(on, b).x;
                    var min = on.LocalToWorld(new Vector2(left, row.Bottom - tall));
                    var max = on.LocalToWorld(new Vector2(Mathf.Max(right, left + 4), row.Bottom + under));
                    min = _paint.WorldToLocal(new Vector2(Mathf.Max(min.x, clip.xMin), min.y));
                    max = _paint.WorldToLocal(new Vector2(Mathf.Min(max.x, clip.xMax), max.y));
                    if (max.x <= min.x) continue;
                    p.BeginPath();
                    p.MoveTo(min);
                    p.LineTo(new Vector2(max.x, min.y));
                    p.LineTo(max);
                    p.LineTo(new Vector2(min.x, max.y));
                    p.ClosePath();
                    p.Fill();
                }
            }
        }
    }
}
