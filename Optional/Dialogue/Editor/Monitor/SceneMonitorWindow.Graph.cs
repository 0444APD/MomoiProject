// 씬 모니터 — 플로우 화면의 그래프식. 타임라인식과 같은 지도를 진짜 노드 그래프로 보인다(창마다 토글로 바꾼다).
// 노드: 자리가 자유다(끌어서 옮긴다 — GraphNode.position · 폴더는 GraphFolder.position). 왼쪽에 들어오는 점, 오른쪽에 나가는 점(길마다 하나).
// 선: 나가는 점을 끌어 다른 노드에 놓으면 이어진다(나가는 점 하나에 선 하나 — 전의 선은 떨어진다). 빈 곳에 놓으면 '새 노드 · 새 폴더' 메뉴가 뜬다.
//   선 · 나가는 점을 오른쪽으로 누르면 '선 끊기'. 빈 곳을 오른쪽으로 누르면 그 자리에 '새 노드 · 새 폴더'.
// 폴더: 노드 하나로 선다(두 번 누르면 탭으로 연다). 노드를 끌어 폴더 노드에 놓으면 담긴다.
// 화면: 휠 · 가운데 버튼 끌기 · Alt + 끌기 = 옮기기, Ctrl/Cmd + 휠 = 확대 축소, 빈 곳 끌기 = 범위 고르기.
// 자리가 없는 노드(0, 0)는 타임라인 모양으로 놓여 보이고, 그래프식에서 무엇이든 고치면 그 자리가 함께 적힌다(FlowGraphLayout).
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using GBible.EditorTools.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace GBible.Dialogue
{
    // 그래프식 하나를 그릴 때 창이 넘기는 것(없는 것은 그 조작이 없다).
    public sealed class FlowCanvasOptions
    {
        public ICollection<string> picked = new List<string>();
        // 칸마다 설 자리(비우면 FlowGraphLayout.Positions).
        public Dictionary<string, Vector2> positions;
        public float zoom = 1f;
        public Vector2 pan;
        public bool fill;
        // 칸을 눌렀다: 칸 · 두 번 누름 · 더하기(Ctrl/Cmd · Shift).
        public Action<FlowNode, bool, bool> pick;
        // 범위로 골랐다.
        public Action<List<string>> pickMany;
        public Action clear;
        // 화면을 옮겼다(다시 그리지 않는다 — 적어만 둔다).
        public Action<Vector2> panned;
        // Ctrl/Cmd + 휠: 바뀌는 양 · 마우스 자리(화면 안).
        public Action<float, Vector2> zoomBy;
        // 칸들을 옮겼다: 옮긴 칸 · 새 자리.
        public Action<List<string>, Dictionary<string, Vector2>> moved;
        // 칸들을 폴더 노드에 놓았다: 옮긴 칸 · 폴더.
        public Action<List<string>, string> into;
        // 선을 이었다: 나가는 노드 · 점 → 닿는 칸.
        public Action<string, string, string> link;
        // 빈 곳에서 메뉴를 연다: 그래프 안의 자리 · 창 안의 자리 · 선을 끌어 왔으면 그 노드 · 점.
        public Action<Vector2, Vector2, string, string> addAt;
        // 선 · 나가는 점을 오른쪽으로 눌렀다: 창 안의 자리 · 노드 · 점.
        public Action<Vector2, string, string> cutAt;
    }

    // 그래프식의 요소가 무엇인지(userData): 칸 · 나가는 점(port가 있다) · 시작 상자.
    public sealed class FlowCanvasHit
    {
        public FlowNode node;
        public FlowBranch port;
        public bool start;
    }

    public sealed partial class SceneMonitorWindow
    {
        public const string FlowCanvasClass = "sm-flow-canvas";
        public const string FlowPortClass = "sm-flow-port";
        public const string StartKey = "시작";
        const float DotRadius = 6;
        const float DotHit = 20;
        // 배경 바둑무늬: 한 칸의 크기(배율 100%일 때) · 짙기.
        const float CheckerCell = 90;
        const float CheckerAlpha = 0.02f;

        public static string PortName(string node, string port) => "port:" + node + ":" + port;

        sealed class CanvasEdge
        {
            public FlowNode from;
            public int index;
            public FlowBranch branch;
            public string to;
        }

        // 그래프식. 테스트가 돌려 보려고 밖에 열어 둔다.
        public static VisualElement RenderFlowCanvas(MonitorMap view, FlowCanvasOptions o = null)
        {
            o = o ?? new FlowCanvasOptions();
            var positions = o.positions ?? FlowGraphLayout.Positions(view, out _);
            var picked = o.picked ?? new List<string>();
            var zoom = Mathf.Max(0.05f, o.zoom);
            var pan = o.pan;

            var viewport = new VisualElement();
            viewport.AddToClassList(FlowCanvasClass);
            viewport.style.overflow = Overflow.Hidden;
            viewport.style.backgroundColor = Gs.WithAlpha(Gs.Text, 0.02f);
            Outline(viewport, Gs.WithAlpha(Gs.Text, 0.08f), 8);
            if (o.fill)
            {
                viewport.style.flexGrow = 1;
                viewport.style.minHeight = 0;
            }
            else viewport.style.height = 250;

            // 배경: 매우 옅은 바둑무늬(화면을 옮기면 함께 움직여 얼마나 옮겼는지 보인다).
            var grid = new VisualElement { pickingMode = PickingMode.Ignore };
            grid.style.position = Position.Absolute;
            grid.style.left = grid.style.top = grid.style.right = grid.style.bottom = 0;
            grid.generateVisualContent += context =>
            {
                var size = grid.contentRect.size;
                var cell = CheckerCell * zoom;
                if (cell < 8 || float.IsNaN(size.x)) return;
                var painter = context.painter2D;
                painter.fillColor = Gs.WithAlpha(Gs.Text, CheckerAlpha);
                // 칸마다 따로 칠한다(한 길로 모아 칠하면 칸 사이에 삼각형 얼룩이 생긴다).
                var firstColumn = Mathf.FloorToInt(-pan.x / cell);
                for (var row = Mathf.FloorToInt(-pan.y / cell); row * cell + pan.y < size.y; row++)
                    for (var column = firstColumn; column * cell + pan.x < size.x; column++)
                    {
                        if (((row + column) & 1) != 0) continue;
                        var x = column * cell + pan.x;
                        var y = row * cell + pan.y;
                        painter.BeginPath();
                        painter.MoveTo(new Vector2(x, y));
                        painter.LineTo(new Vector2(x + cell, y));
                        painter.LineTo(new Vector2(x + cell, y + cell));
                        painter.LineTo(new Vector2(x, y + cell));
                        painter.ClosePath();
                        painter.Fill();
                    }
            };
            viewport.Add(grid);

            var content = new VisualElement { pickingMode = PickingMode.Ignore };
            content.style.position = Position.Absolute;
            content.style.left = content.style.top = 0;
            content.style.transformOrigin = new TransformOrigin(Length.Percent(0), Length.Percent(0));
            content.style.scale = new Scale(new Vector3(zoom, zoom, 1));
            content.style.translate = new Translate(pan.x, pan.y);
            viewport.Add(content);

            // 칸: 지도의 칸 + 시작 상자(보는 범위에 시작이 있을 때).
            var cells = new List<FlowNode>();
            FlowNode start = null;
            if (view.startId.Length > 0)
            {
                start = new FlowNode { id = view.startId, key = StartKey, kind = "시작", name = "여기서 시작" };
                start.outs.Add(new FlowBranch { port = MapStartNode.NextPort, label = "다음", to = view.first, from = view.startId, fromPort = MapStartNode.NextPort });
                cells.Add(start);
            }
            cells.AddRange(view.nodes);
            foreach (var cell in cells)
                if (!positions.ContainsKey(cell.id))
                    positions[cell.id] = new Vector2(FlowGraphLayout.Margin, FlowGraphLayout.Margin);

            var edges = new List<CanvasEdge>();
            var entered = new HashSet<string>();
            foreach (var cell in cells)
                for (int i = 0; i < cell.outs.Count; i++)
                    if (cell.outs[i].Wired && positions.ContainsKey(cell.outs[i].to))
                    {
                        edges.Add(new CanvasEdge { from = cell, index = i, branch = cell.outs[i], to = cell.outs[i].to });
                        entered.Add(cell.outs[i].to);
                    }

            // 폴더 탭: 밖에서 들어오는 선 · 밖으로 나가는 선은 짧은 토막으로 보인다.
            var inward = new HashSet<string>();
            if (view.scope.Length > 0)
                foreach (var id in view.starts)
                    if (!view.loose.Contains(id) && positions.ContainsKey(id))
                    {
                        inward.Add(id);
                        entered.Add(id);
                    }
            var outward = new List<CanvasEdge>();
            foreach (var cell in cells)
                for (int i = 0; i < cell.outs.Count; i++)
                    if (cell.outs[i].outside.Length > 0)
                        outward.Add(new CanvasEdge { from = cell, index = i, branch = cell.outs[i] });

            // 선의 겹(맨 밑): 그래프 전체를 덮는 큰 요소에 그린다(자리는 origin만큼 민다).
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            foreach (var cell in cells)
            {
                min = Vector2.Min(min, positions[cell.id]);
                max = Vector2.Max(max, positions[cell.id] + new Vector2(FlowGraphLayout.NodeWidth, FlowGraphLayout.HeightOf(cell)));
            }
            if (cells.Count == 0) min = max = Vector2.zero;
            const float Spread = 4000;
            var origin = min - new Vector2(Spread, Spread);
            var layer = new VisualElement { pickingMode = PickingMode.Ignore };
            layer.style.position = Position.Absolute;
            layer.style.left = origin.x;
            layer.style.top = origin.y;
            layer.style.width = max.x - min.x + Spread * 2;
            layer.style.height = max.y - min.y + Spread * 2;
            content.Add(layer);

            // 조작의 상태(이 그림이 살아 있는 동안만).
            const int ModeNone = 0, ModeNode = 1, ModeWire = 2, ModePan = 3, ModeMarquee = 4;
            var mode = ModeNone;
            var dragged = false;
            Vector2 downAt = default, wireEnd = default;
            FlowNode pressed = null;
            FlowCanvasHit pressedHit = null;
            FlowBranch wirePort = null;
            var moving = new List<string>();
            var before = new Dictionary<string, Vector2>();
            string target = null;
            CanvasEdge hover = null;
            var boxes = new Dictionary<string, VisualElement>();
            var byId = cells.ToDictionary(c => c.id, c => c);
            VisualElement band = null;

            Vector2 From(CanvasEdge edge) => FlowGraphLayout.OutPoint(positions[edge.from.id], edge.from, edge.index) + new Vector2(DotRadius, 0);
            Vector2 To(CanvasEdge edge) => FlowGraphLayout.InPoint(positions[edge.to]) - new Vector2(DotRadius + 1, 0);

            layer.generateVisualContent += context =>
            {
                var painter = context.painter2D;
                painter.lineCap = LineCap.Round;
                painter.lineJoin = LineJoin.Round;
                foreach (var edge in edges)
                {
                    var lit = edge == hover;
                    var color = edge.branch.taken ? Gs.Accent : edge.branch.likely ? Gs.WithAlpha(Gs.Accent, 0.75f) : Gs.WithAlpha(Gs.Text, lit ? 0.95f : 0.55f);
                    Wire(painter, From(edge) - origin, To(edge) - origin, color, lit || edge.branch.taken ? 2.5f : 1.75f, true);
                }
                var faint = Gs.WithAlpha(Gs.Text, 0.55f);
                foreach (var id in inward)
                {
                    var end = FlowGraphLayout.InPoint(positions[id]) - new Vector2(DotRadius + 1, 0);
                    Wire(painter, end - new Vector2(OutsideStub, 0) - origin, end - origin, faint, 1.75f, true);
                }
                foreach (var edge in outward)
                    Wire(painter, From(edge) - origin, From(edge) + new Vector2(OutsideStub, 0) - origin, edge.branch.taken ? Gs.Accent : faint, 1.75f, true);
                if (mode == ModeWire && pressed != null && wirePort != null && dragged)
                {
                    var a = FlowGraphLayout.OutPoint(positions[pressed.id], pressed, pressed.outs.IndexOf(wirePort)) + new Vector2(DotRadius, 0);
                    var b = target != null ? FlowGraphLayout.InPoint(positions[target]) - new Vector2(DotRadius + 1, 0) : wireEnd;
                    Wire(painter, a - origin, b - origin, Gs.Accent, 2f, target != null);
                }
            };

            // 칸을 놓는다.
            foreach (var cell in cells)
            {
                var box = CanvasNode(view, cell, cell == start, picked.Contains(cell.id), entered.Contains(cell.id), inward.Contains(cell.id));
                box.style.left = positions[cell.id].x;
                box.style.top = positions[cell.id].y;
                boxes[cell.id] = box;
                content.Add(box);
            }

            Vector2 Local(Vector2 world) => viewport.WorldToLocal(world);
            Vector2 Canvas(Vector2 world) => (Local(world) - pan) / zoom;
            FlowCanvasHit Hit(IEventHandler handler)
            {
                for (var element = handler as VisualElement; element != null && element != viewport; element = element.parent)
                    if (element.userData is FlowCanvasHit found)
                        return found;
                return null;
            }
            // 그 자리에 선 칸(skip은 빼고 — 위에 그린 것부터).
            string Under(Vector2 at, ICollection<string> skip, bool foldersOnly)
            {
                for (int i = cells.Count - 1; i >= 0; i--)
                {
                    var cell = cells[i];
                    if (cell == start || (skip != null && skip.Contains(cell.id)) || (foldersOnly && !cell.group)) continue;
                    if (new Rect(positions[cell.id], new Vector2(FlowGraphLayout.NodeWidth, FlowGraphLayout.HeightOf(cell))).Contains(at)) return cell.id;
                }
                return null;
            }
            void Aim(string id)
            {
                if (id == target) return;
                if (target != null && boxes.TryGetValue(target, out var old)) CanvasFrame(old, byId[target], picked.Contains(target), false);
                target = id;
                if (target != null && boxes.TryGetValue(target, out var now)) CanvasFrame(now, byId[target], picked.Contains(target), true);
            }
            CanvasEdge Near(Vector2 at)
            {
                CanvasEdge best = null;
                var reach = 7f / zoom;
                foreach (var edge in edges)
                {
                    var distance = WireDistance(From(edge), To(edge), at);
                    if (distance >= reach) continue;
                    reach = distance;
                    best = edge;
                }
                return best;
            }
            void Reset()
            {
                Aim(null);
                mode = ModeNone;
                dragged = false;
                pressed = null;
                pressedHit = null;
                wirePort = null;
                band?.RemoveFromHierarchy();
                band = null;
                layer.MarkDirtyRepaint();
            }

            viewport.RegisterCallback<PointerDownEvent>(e =>
            {
                if (mode != ModeNone) return;
                var hit = Hit(e.target);
                downAt = e.position;
                dragged = false;
                if (e.button == 1)
                {
                    if (hit?.port != null && hit.port.Wired) o.cutAt?.Invoke(e.position, hit.port.from, hit.port.fromPort);
                    else if (hit == null && hover != null) o.cutAt?.Invoke(e.position, hover.branch.from, hover.branch.fromPort);
                    else if (hit == null) o.addAt?.Invoke(Canvas(e.position), e.position, "", "");
                    e.StopPropagation();
                    return;
                }
                if (e.button == 2 || (e.button == 0 && e.altKey)) mode = ModePan;
                else if (e.button != 0) return;
                else if (hit?.port != null)
                {
                    if (o.link == null) return;
                    mode = ModeWire;
                    pressed = hit.node;
                    wirePort = hit.port;
                    wireEnd = Canvas(e.position);
                }
                else if (hit != null)
                {
                    if (e.clickCount == 2 && !hit.start)
                    {
                        o.pick?.Invoke(hit.node, true, false);
                        e.StopPropagation();
                        return;
                    }
                    mode = ModeNode;
                    pressed = hit.node;
                    pressedHit = hit;
                }
                else mode = ModeMarquee;
                viewport.CapturePointer(e.pointerId);
                e.StopPropagation();
            });

            viewport.RegisterCallback<PointerMoveEvent>(e =>
            {
                var at = Canvas(e.position);
                if (mode == ModeNone)
                {
                    var near = Hit(e.target) == null ? Near(at) : null;
                    if (near == hover) return;
                    hover = near;
                    layer.MarkDirtyRepaint();
                    return;
                }
                if (!dragged)
                {
                    if (((Vector2)e.position - downAt).magnitude < DragStartDistance) return;
                    dragged = true;
                    if (mode == ModeNode)
                    {
                        moving.Clear();
                        if (picked.Contains(pressed.id)) moving.AddRange(picked.Where(boxes.ContainsKey));
                        else moving.Add(pressed.id);
                        before.Clear();
                        foreach (var id in moving) before[id] = positions[id];
                        foreach (var id in moving) boxes[id].BringToFront();
                    }
                    else if (mode == ModeMarquee)
                    {
                        band = new VisualElement { pickingMode = PickingMode.Ignore };
                        band.style.position = Position.Absolute;
                        band.style.backgroundColor = Gs.WithAlpha(Gs.Accent, 0.1f);
                        Outline(band, Gs.WithAlpha(Gs.Accent, 0.7f), 2);
                        viewport.Add(band);
                    }
                }
                if (mode == ModeNode)
                {
                    if (o.moved == null) return;
                    var delta = ((Vector2)e.position - downAt) / zoom;
                    foreach (var id in moving)
                    {
                        positions[id] = before[id] + delta;
                        boxes[id].style.left = positions[id].x;
                        boxes[id].style.top = positions[id].y;
                    }
                    Aim(o.into != null && !moving.Contains(view.startId) ? Under(at, moving, true) : null);
                    layer.MarkDirtyRepaint();
                }
                else if (mode == ModeWire)
                {
                    wireEnd = at;
                    Aim(Under(at, new[] { pressed.id }, false));
                    layer.MarkDirtyRepaint();
                }
                else if (mode == ModePan)
                {
                    pan += (Vector2)e.deltaPosition;
                    content.style.translate = new Translate(pan.x, pan.y);
                    grid.MarkDirtyRepaint();
                }
                else if (mode == ModeMarquee && band != null)
                {
                    var a = Local(downAt);
                    var b = Local(e.position);
                    band.style.left = Mathf.Min(a.x, b.x);
                    band.style.top = Mathf.Min(a.y, b.y);
                    band.style.width = Mathf.Abs(a.x - b.x);
                    band.style.height = Mathf.Abs(a.y - b.y);
                }
                e.StopPropagation();
            });

            viewport.RegisterCallback<PointerUpEvent>(e =>
            {
                if (mode == ModeNone) return;
                var was = mode;
                var moved = dragged;
                var node = pressed;
                var hit = pressedHit;
                var port = wirePort;
                var aimed = target;
                var at = Canvas(e.position);
                var world = (Vector2)e.position;
                var corner = Canvas(downAt);
                var more = e.ctrlKey || e.commandKey || e.shiftKey;
                if (viewport.HasPointerCapture(e.pointerId)) viewport.ReleasePointer(e.pointerId);
                Reset();
                e.StopPropagation();
                switch (was)
                {
                    case ModeNode:
                        if (!moved)
                        {
                            if (hit != null && !hit.start) o.pick?.Invoke(node, false, more);
                        }
                        else if (aimed != null) o.into?.Invoke(moving.ToList(), FlowMaps.FolderId(aimed));
                        else o.moved?.Invoke(moving.ToList(), moving.ToDictionary(id => id, id => positions[id]));
                        break;
                    case ModeWire:
                        if (!moved) break;
                        if (aimed != null) o.link?.Invoke(port.from, port.fromPort, aimed);
                        else if (Under(at, null, false) == null && !new Rect(positions[node.id], new Vector2(FlowGraphLayout.NodeWidth, FlowGraphLayout.HeightOf(node))).Contains(at))
                            o.addAt?.Invoke(at, world, port.from, port.fromPort);
                        break;
                    case ModePan:
                        o.panned?.Invoke(pan);
                        break;
                    case ModeMarquee:
                        if (!moved)
                        {
                            o.clear?.Invoke();
                            break;
                        }
                        var area = Rect.MinMaxRect(Mathf.Min(corner.x, at.x), Mathf.Min(corner.y, at.y), Mathf.Max(corner.x, at.x), Mathf.Max(corner.y, at.y));
                        var found = cells.Where(c => c != start && area.Overlaps(new Rect(positions[c.id], new Vector2(FlowGraphLayout.NodeWidth, FlowGraphLayout.HeightOf(c))))).Select(c => c.id).ToList();
                        if (more) found = picked.Concat(found).Distinct().ToList();
                        o.pickMany?.Invoke(found);
                        break;
                }
            });

            viewport.RegisterCallback<PointerCaptureOutEvent>(_ =>
            {
                if (mode == ModeNone) return;
                // 끌다가 끊기면 옮기던 칸을 제자리로 돌린다.
                if (mode == ModeNode && dragged)
                    foreach (var id in moving)
                    {
                        positions[id] = before[id];
                        boxes[id].style.left = positions[id].x;
                        boxes[id].style.top = positions[id].y;
                    }
                Reset();
            });

            viewport.RegisterCallback<WheelEvent>(e =>
            {
                if (e.ctrlKey || e.commandKey) o.zoomBy?.Invoke(e.delta.y < 0 ? 0.1f : -0.1f, Local(e.mousePosition));
                else
                {
                    pan -= new Vector2(e.delta.x, e.delta.y) * 14f;
                    content.style.translate = new Translate(pan.x, pan.y);
                    grid.MarkDirtyRepaint();
                    o.panned?.Invoke(pan);
                }
                e.StopPropagation();
            }, TrickleDown.TrickleDown);

            return viewport;
        }

        // 선 하나: 옆으로 나가 옆으로 들어가는 곡선 + 화살촉.
        static void Wire(Painter2D painter, Vector2 a, Vector2 b, Color color, float width, bool arrow)
        {
            var tip = b;
            if (arrow) b -= new Vector2(ArrowLength - 1, 0);
            var reach = Mathf.Max(40f, Mathf.Abs(b.x - a.x) * 0.5f);
            painter.strokeColor = color;
            painter.fillColor = color;
            painter.lineWidth = width;
            painter.BeginPath();
            painter.MoveTo(a);
            painter.BezierCurveTo(a + new Vector2(reach, 0), b - new Vector2(reach, 0), b);
            painter.Stroke();
            if (!arrow) return;
            painter.BeginPath();
            painter.MoveTo(tip);
            painter.LineTo(new Vector2(tip.x - ArrowLength, tip.y - ArrowHalf));
            painter.LineTo(new Vector2(tip.x - ArrowLength, tip.y + ArrowHalf));
            painter.ClosePath();
            painter.Fill();
        }

        // 그 자리에서 선까지의 거리(곡선을 잘게 나눠 잰다).
        static float WireDistance(Vector2 a, Vector2 b, Vector2 at)
        {
            b -= new Vector2(ArrowLength - 1, 0);
            var reach = Mathf.Max(40f, Mathf.Abs(b.x - a.x) * 0.5f);
            var c1 = a + new Vector2(reach, 0);
            var c2 = b - new Vector2(reach, 0);
            var best = float.MaxValue;
            var last = a;
            const int Steps = 24;
            for (int i = 1; i <= Steps; i++)
            {
                var t = i / (float)Steps;
                var u = 1 - t;
                var point = u * u * u * a + 3 * u * u * t * c1 + 3 * u * t * t * c2 + t * t * t * b;
                var along = point - last;
                var length = along.sqrMagnitude;
                var k = length > 0.0001f ? Mathf.Clamp01(Vector2.Dot(at - last, along) / length) : 0f;
                best = Mathf.Min(best, (at - (last + along * k)).magnitude);
                last = point;
            }
            return best;
        }

        // 상자의 테두리 · 바탕(고름 · 놓을 곳에 따라 바뀐다). 바탕은 비치지 않는다(선이 상자 뒤로 지나간다).
        static void CanvasFrame(VisualElement box, FlowNode node, bool selected, bool aimed)
        {
            var fork = node.outs.Count > 1;
            var hollow = node.blank || node.empty;
            var edge = aimed ? Gs.Accent : node.current ? Gs.Accent : Gs.WithAlpha(Gs.Text, selected ? 0.9f : fork ? 0.5f : hollow ? 0.35f : 0.22f);
            var width = aimed || node.current || selected ? 2 : 1;
            box.style.borderTopWidth = box.style.borderBottomWidth = box.style.borderRightWidth = width;
            box.style.borderLeftWidth = node.group ? 5 : width;
            box.style.borderTopColor = box.style.borderBottomColor = box.style.borderRightColor = box.style.borderLeftColor = edge;
            if (node.group && !node.current && !aimed) box.style.borderLeftColor = Gs.WithAlpha(Gs.Text, selected ? 0.9f : 0.5f);
            box.style.backgroundColor = node.current ? Gs.Blend(Gs.Background, Gs.Accent, 0.18f) : Gs.Blend(Gs.Background, Gs.Text, selected ? 0.16f : node.group ? 0.1f : hollow ? 0.03f : 0.07f);
        }

        // 칸 하나(상자): 머리(종류 · 이름) + 나가는 점이 둘 이상이면 점마다 이름 한 줄. 점은 상자의 옆 테두리에 걸친다.
        static VisualElement CanvasNode(MonitorMap map, FlowNode node, bool start, bool selected, bool entered, bool inward = false)
        {
            var box = new VisualElement { name = CellName(node.id) };
            box.AddToClassList(FlowNodeClass);
            box.userData = new FlowCanvasHit { node = node, start = start };
            box.style.position = Position.Absolute;
            box.style.width = FlowGraphLayout.NodeWidth;
            box.style.height = FlowGraphLayout.HeightOf(node);
            box.style.borderTopLeftRadius = box.style.borderTopRightRadius = box.style.borderBottomLeftRadius = box.style.borderBottomRightRadius = 8;
            CanvasFrame(box, node, selected, false);
            if (map.playing && !node.visited && !start) box.style.opacity = 0.7f;
            box.tooltip = start ? "시작 — 오른쪽 점을 끌어 첫 노드에 잇습니다."
                : node.group ? "폴더 — 누르면 고르고, 두 번 누르면 탭으로 엽니다. 노드를 끌어다 놓으면 이 폴더에 담깁니다."
                : node.blank ? "빈 노드 — 누르면 아래에서 종류(전투 · 장면 …)를 정합니다."
                : "누르면 아래에 자세한 것이 뜹니다. 끌면 자리를 옮깁니다. 오른쪽 점을 끌어 다른 노드에 놓으면 선이 이어집니다.";
            // 테두리 굵기만큼 안쪽 자리가 밀린다(점 · 글의 자리를 상자 밖 기준으로 맞춘다).
            var top = box.style.borderTopWidth.value;
            var left = box.style.borderLeftWidth.value;

            var head = Gs.Col();
            head.pickingMode = PickingMode.Ignore;
            head.style.position = Position.Absolute;
            head.style.left = 12 - left;
            head.style.right = 12;
            head.style.top = -top;
            head.style.height = FlowGraphLayout.HeadHeight;
            head.style.justifyContent = Justify.Center;
            var mark = node.current ? "지금 · " : node.visited && map.playing ? "✓ " : "";
            var kind = Gs.Label(mark + (node.group ? node.empty ? "폴더 · 비어 있음" : $"폴더 · 노드 {node.filled}" : node.kind));
            kind.pickingMode = PickingMode.Ignore;
            kind.style.fontSize = 11;
            kind.style.color = node.current ? Gs.Accent : Gs.WithAlpha(Gs.Text, 0.5f);
            head.Add(kind);
            var name = Gs.Label(node.name);
            name.pickingMode = PickingMode.Ignore;
            name.style.unityFontStyleAndWeight = FontStyle.Bold;
            name.style.overflow = Overflow.Hidden;
            name.style.textOverflow = TextOverflow.Ellipsis;
            name.style.whiteSpace = WhiteSpace.NoWrap;
            if (node.blank || start) name.style.color = Gs.WithAlpha(Gs.Text, 0.6f);
            head.Add(name);
            box.Add(head);

            if (!start)
            {
                var at = FlowGraphLayout.InPoint(Vector2.zero);
                var dot = CanvasDot(entered, false);
                dot.style.left = at.x - DotHit / 2 - left;
                dot.style.top = at.y - DotHit / 2 - top;
                dot.pickingMode = PickingMode.Ignore;
                box.Add(dot);
                if (inward)
                {
                    var from = OutsideNote("밖에서");
                    from.style.left = at.x - DotRadius - OutsideStub - 6 - 60 - left;
                    from.style.width = 60;
                    from.style.top = at.y - 8 - top;
                    from.style.unityTextAlign = TextAnchor.MiddleRight;
                    box.Add(from);
                }
            }
            for (int i = 0; i < node.outs.Count; i++)
            {
                var branch = node.outs[i];
                var at = FlowGraphLayout.OutPoint(Vector2.zero, node, i);
                if (node.outs.Count > 1)
                {
                    var text = Gs.Label((branch.taken ? "✓ " : branch.likely ? "▶ " : "") + branch.label + (branch.outside.Length > 0 ? " → 밖 · " + branch.outside : ""));
                    text.pickingMode = PickingMode.Ignore;
                    text.style.position = Position.Absolute;
                    text.style.left = 12 - left;
                    text.style.right = 14;
                    text.style.top = at.y - FlowGraphLayout.PortHeight / 2 - top;
                    text.style.height = FlowGraphLayout.PortHeight;
                    text.style.unityTextAlign = TextAnchor.MiddleRight;
                    text.style.fontSize = 11;
                    text.style.overflow = Overflow.Hidden;
                    text.style.textOverflow = TextOverflow.Ellipsis;
                    text.style.whiteSpace = WhiteSpace.NoWrap;
                    text.style.color = branch.taken || branch.likely ? Gs.Accent : Gs.WithAlpha(Gs.Text, branch.Wired || branch.outside.Length > 0 ? 0.8f : 0.5f);
                    box.Add(text);
                }
                else if (branch.outside.Length > 0)
                {
                    var to = OutsideNote("밖 · " + branch.outside);
                    to.style.left = at.x + DotRadius + OutsideStub + 6 - left;
                    to.style.top = at.y - 8 - top;
                    box.Add(to);
                }
                var dot = CanvasDot(branch.Wired || branch.outside.Length > 0, branch.taken);
                dot.name = PortName(branch.from, branch.fromPort);
                dot.AddToClassList(FlowPortClass);
                dot.userData = new FlowCanvasHit { node = node, port = branch, start = start };
                dot.style.left = at.x - DotHit / 2 - left;
                dot.style.top = at.y - DotHit / 2 - top;
                dot.tooltip = (node.outs.Count > 1 ? "" : branch.label + " — ") + (branch.outside.Length > 0 ? "이 폴더 밖의 '" + branch.outside + "'(으)로 갑니다. " : "") + "끌어서 다른 노드에 놓으면 선이 이어집니다(전의 선은 떨어집니다). 오른쪽 누름 = 선 끊기.";
                var core = dot[0];
                dot.RegisterCallback<MouseEnterEvent>(_ => core.style.borderTopColor = core.style.borderBottomColor = core.style.borderLeftColor = core.style.borderRightColor = Gs.Accent);
                dot.RegisterCallback<MouseLeaveEvent>(_ => core.style.borderTopColor = core.style.borderBottomColor = core.style.borderLeftColor = core.style.borderRightColor = Gs.WithAlpha(Gs.Text, 0.85f));
                box.Add(dot);
            }
            return box;
        }

        // 폴더 탭에서 밖과 이어진 선 토막의 길이 · 그 옆의 작은 글.
        const float OutsideStub = 44;

        static Label OutsideNote(string text)
        {
            var note = Gs.Label(text);
            note.pickingMode = PickingMode.Ignore;
            note.style.position = Position.Absolute;
            note.style.height = 16;
            note.style.fontSize = 11;
            note.style.whiteSpace = WhiteSpace.NoWrap;
            note.style.color = Gs.WithAlpha(Gs.Text, 0.5f);
            return note;
        }

        // 점: 누르기 쉽게 둘레(DotHit)를 넓게 잡고, 가운데에 동그라미를 그린다. 선이 이어진 점은 채운다.
        static VisualElement CanvasDot(bool wired, bool strong)
        {
            var dot = new VisualElement();
            dot.style.position = Position.Absolute;
            dot.style.width = dot.style.height = DotHit;
            dot.style.alignItems = Align.Center;
            dot.style.justifyContent = Justify.Center;
            var core = new VisualElement { pickingMode = PickingMode.Ignore };
            core.style.width = core.style.height = DotRadius * 2;
            Outline(core, Gs.WithAlpha(Gs.Text, 0.85f), DotRadius, 2);
            core.style.backgroundColor = strong ? Gs.Accent : wired ? Gs.Blend(Gs.Background, Gs.Text, 0.85f) : Gs.Background;
            dot.Add(core);
            return dot;
        }

        // ── 창 쪽(그래프식의 조작을 지도 고치기로 잇는다) ────────

        // 창마다: 자리가 없어 자동으로 놓인 칸(그래프식에서 무엇을 고칠 때 함께 적어 둔다).
        readonly Dictionary<FlowPane, Dictionary<string, Vector2>> _unplaced = new Dictionary<FlowPane, Dictionary<string, Vector2>>();

        VisualElement RenderGraphPane(int index, MonitorMap view)
        {
            var pane = _panes[index];
            var positions = FlowGraphLayout.Positions(view, out var unplaced);
            _unplaced[pane] = unplaced;
            // 칸 전체가 차지하는 자리(전체 보기가 쓴다).
            var heights = view.nodes.ToDictionary(n => n.id, n => FlowGraphLayout.HeightOf(n));
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            foreach (var pair in positions)
            {
                min = Vector2.Min(min, pair.Value);
                max = Vector2.Max(max, pair.Value + new Vector2(FlowGraphLayout.NodeWidth, heights.TryGetValue(pair.Key, out var tall) ? tall : FlowGraphLayout.HeadHeight));
            }
            _bounds[pane] = positions.Count > 0 ? Rect.MinMaxRect(min.x, min.y, max.x, max.y) : new Rect();
            // 원점: 지금 노드, 없으면 처음 노드(지도 전체면 시작 다음 · 폴더 탭이면 밖에서 들어오는 노드), 그것도 없으면 시작 상자.
            var home = view.nodes.FirstOrDefault(n => n.current) ?? view.nodes.FirstOrDefault(n => n.id == (view.first.Length > 0 ? view.first : view.start));
            var homeId = home != null ? home.id : view.startId;
            if (homeId.Length > 0 && positions.TryGetValue(homeId, out var homeAt))
                _home[pane] = homeAt + new Vector2(FlowGraphLayout.NodeWidth, home != null ? FlowGraphLayout.HeightOf(home) : FlowGraphLayout.HeadHeight) / 2;
            else _home.Remove(pane);
            var canvas = RenderFlowCanvas(view, new FlowCanvasOptions
            {
                picked = _picked, positions = positions, zoom = pane.Zoom, pan = pane.Pan, fill = true,
                pick = (node, twice, add) => PickNode(index, node, null, twice, add, false),
                pickMany = ids => SetPicked(index, ids),
                clear = () =>
                {
                    if (_picked.Count == 0) return;
                    _picked.Clear();
                    Refresh(true);
                },
                panned = at => pane.Pan = at,
                zoomBy = (delta, anchor) => ZoomAt(index, pane.Zoom + delta, anchor),
                moved = (ids, at) => Report(MoveCells(index, ids, at)),
                into = (ids, folder) =>
                {
                    _pane = _pickPane = index;
                    _picked.Clear();
                    _picked.AddRange(ids);
                    Carry(_page.map);
                    Report(GraphEdit(index, "폴더에 담기", graph => FlowEdit.Into(graph, _picked, folder, _carried)));
                    _picked.Clear();
                    Refresh(true);
                },
                link = (from, port, cell) => Report(GraphEdit(index, "선 잇기", graph => FlowEdit.Link(graph, from, port, cell))),
                addAt = (at, world, from, port) => OpenMenuAt(world, null,
                    ("새 노드", "빈 노드를 이 자리에 만듭니다. 만든 뒤 눌러서 종류(전투 · 장면 …)를 정합니다.", () => AddAt(index, false, at, from, port)),
                    ("새 폴더", "빈 폴더를 이 자리에 만듭니다. 노드를 끌어 폴더 노드에 놓으면 담깁니다.", () => AddAt(index, true, at, from, port))),
                cutAt = (world, from, port) => OpenMenuAt(world, null,
                    ("선 끊기", "이 선을 끊습니다. 되돌리기는 Ctrl/Cmd + Z.", () => GraphEdit(index, "선 끊기", graph => FlowEdit.Cut(graph, from, port)))),
            });
            _canvas[pane] = canvas;
            // 마지막으로 잰 화면 크기 — 다시 그린 직후(아직 크기를 모를 때)에도 원점 · 전체 보기가 쓴다.
            canvas.RegisterCallback<GeometryChangedEvent>(e =>
            {
                if (!float.IsNaN(e.newRect.width) && e.newRect.width >= 80) _viewSize[pane] = e.newRect.size;
            });
            // 이 탭을 그래프식으로 처음 본다: 크기가 잡히면 전체가 보이게 맞춘다(너무 작아지지는 않게).
            if (!pane.Framed)
                canvas.RegisterCallback<GeometryChangedEvent>(_ => canvas.schedule.Execute(() =>
                {
                    if (canvas.panel != null && !pane.Framed) FitPane(index, FirstFitZoom);
                }));
            return canvas;
        }

        // 창마다: 지금 그려진 그래프식 화면 · 칸 전체가 차지하는 자리.
        readonly Dictionary<FlowPane, VisualElement> _canvas = new Dictionary<FlowPane, VisualElement>();
        readonly Dictionary<FlowPane, Rect> _bounds = new Dictionary<FlowPane, Rect>();
        readonly Dictionary<FlowPane, Vector2> _home = new Dictionary<FlowPane, Vector2>();
        readonly Dictionary<FlowPane, Vector2> _viewSize = new Dictionary<FlowPane, Vector2>();

        Vector2 ViewSize(FlowPane pane, VisualElement canvas)
        {
            var size = canvas.layout.size;
            if (!float.IsNaN(size.x) && size.x >= 80 && size.y >= 80) return size;
            return _viewSize.TryGetValue(pane, out var known) ? known : size;
        }

        // 원점으로: 지금 노드(없으면 처음 노드)가 화면 한가운데에 오게 한다. 배율은 그대로다.
        public string HomePane(int paneIndex)
        {
            if (paneIndex < 0 || paneIndex >= _panes.Count) return "없는 창입니다.";
            var pane = _panes[paneIndex];
            if (!pane.graph) return "그래프식이 아닙니다.";
            if (!_canvas.TryGetValue(pane, out var canvas)) return "그려진 화면이 없습니다.";
            if (!_home.TryGetValue(pane, out var home)) return "원점으로 삼을 노드가 없습니다.";
            var size = ViewSize(pane, canvas);
            if (float.IsNaN(size.x) || size.x < 80 || size.y < 80) return $"화면 크기를 아직 모릅니다({size.x:0} × {size.y:0}).";
            pane.Pan = size / 2 - home * pane.Zoom;
            Refresh(true);
            return null;
        }

        public string HomeActive()
        {
            if (FlowPane.IsScene(ActivePane.Scope)) return TweenHome(ActivePaneIndex);
            return HomePane(ActivePaneIndex);
        }
        const float FirstFitZoom = 0.7f;

        // 전체 보기: 칸이 모두 보이게 배율(least까지만 줄인다)과 화면 자리를 맞춘다. 그래도 넘치면 앞머리(왼쪽 위)부터 보인다.
        public void FitPane(int paneIndex, float least)
        {
            if (paneIndex < 0 || paneIndex >= _panes.Count) return;
            var pane = _panes[paneIndex];
            if (!pane.graph || !_canvas.TryGetValue(pane, out var canvas) || !_bounds.TryGetValue(pane, out var bounds)) return;
            var size = canvas.layout.size;
            if (float.IsNaN(size.x) || size.x < 80 || size.y < 80) return;
            var room = FlowGraphLayout.Margin;
            var zoom = 1f;
            if (bounds.width > 0 && bounds.height > 0)
                zoom = Mathf.Clamp(Mathf.Floor(Mathf.Min((size.x - room * 2) / bounds.width, (size.y - room * 2) / bounds.height) * 10) / 10f, Mathf.Max(ZoomMin, least), 1f);
            float Along(float span, float low, float high) => (high - low) * zoom <= span - room * 2 ? span / 2 - (low + high) / 2 * zoom : room - low * zoom;
            pane.Zoom = zoom;
            pane.Pan = new Vector2(Along(size.x, bounds.xMin, bounds.xMax), Along(size.y, bounds.yMin, bounds.yMax));
            Refresh(true);
        }

        // 그래프식에서 지도를 고친다: 자동으로 놓여 있던 칸의 자리를 먼저 적어 둔다(고친 뒤에 저절로 움직이지 않게).
        string GraphEdit(int paneIndex, string label, Func<NodeGraph, string> edit)
        {
            var pane = _panes[Mathf.Clamp(paneIndex, 0, _panes.Count - 1)];
            _unplaced.TryGetValue(pane, out var unplaced);
            return EditMap(label, graph =>
            {
                if (pane.graph) FlowEdit.SetPositions(graph, unplaced);
                return edit(graph);
            });
        }

        void SetPicked(int paneIndex, IEnumerable<string> ids)
        {
            _pane = _pickPane = paneIndex;
            _picked.Clear();
            _picked.AddRange(ids);
            Refresh(true);
        }

        string MoveCells(int paneIndex, List<string> ids, Dictionary<string, Vector2> at)
        {
            var error = GraphEdit(paneIndex, "노드 옮기기", graph => FlowEdit.SetPositions(graph, at));
            // 고르지 않은 칸을 끌었으면 그 칸을 고른다.
            if (error == null && !ids.All(_picked.Contains))
            {
                _pane = _pickPane = paneIndex;
                _picked.Clear();
                _picked.AddRange(ids);
            }
            return error;
        }

        string AddAt(int paneIndex, bool folder, Vector2 at, string from, string port)
        {
            var pane = _panes[Mathf.Clamp(paneIndex, 0, _panes.Count - 1)];
            var made = "";
            // 상자의 머리 한가운데가 누른 자리에 오게 놓는다.
            at -= new Vector2(from.Length > 0 ? 0 : FlowGraphLayout.NodeWidth / 2, FlowGraphLayout.HeadHeight / 2);
            var error = GraphEdit(paneIndex, folder ? "새 폴더" : "새 노드", graph => FlowEdit.AddAt(graph, folder, at, pane.Scope, from, port, out made));
            if (error == null && made.Length > 0)
            {
                _pane = _pickPane = paneIndex;
                _picked.Clear();
                _picked.Add(made);
            }
            return error;
        }

        // 확대 축소(그래프식): 마우스 밑의 자리가 그대로 있게 화면을 함께 옮긴다.
        void ZoomAt(int paneIndex, float zoom, Vector2 anchor)
        {
            if (paneIndex < 0 || paneIndex >= _panes.Count) return;
            var pane = _panes[paneIndex];
            var next = Mathf.Clamp(Mathf.Round(zoom * 10) / 10f, ZoomMin, ZoomMax);
            if (Mathf.Approximately(next, pane.Zoom)) return;
            pane.Pan = anchor - (anchor - pane.Pan) * (next / pane.Zoom);
            pane.Zoom = next;
            Refresh(true);
        }

        // 타임라인식 ↔ 그래프식.
        public void SetGraphMode(int paneIndex, bool graph)
        {
            if (paneIndex < 0 || paneIndex >= _panes.Count || _panes[paneIndex].graph == graph) return;
            _panes[paneIndex].graph = graph;
            Refresh(true);
        }

        // 자동 정렬: 지금 탭의 칸을 타임라인 모양으로 다시 놓고, 화면을 처음 자리로 돌린다.
        public string ArrangePane(int paneIndex)
        {
            if (paneIndex < 0 || paneIndex >= _panes.Count || _page?.map == null) return "지도가 없습니다.";
            var pane = _panes[paneIndex];
            var view = FlowMaps.View(_page.map, pane.Scope, pane.Shown);
            var error = EditMap("자동 정렬", graph => FlowEdit.SetPositions(graph, FlowGraphLayout.Auto(view)));
            // 다시 그릴 때(칸 전체의 자리가 새로 잡힌 뒤) 전체가 보이게 맞춘다.
            if (error == null) pane.Unframe();
            return error;
        }

        // 타임라인식 | 그래프식 토글(창 머리).
        VisualElement ModeToggle(int paneIndex)
        {
            var pane = _panes[paneIndex];
            var row = Gs.Row();
            row.style.alignItems = Align.Center;
            Outline(row, Gs.WithAlpha(Gs.Text, 0.18f), 9);
            row.style.overflow = Overflow.Hidden;
            void Side(string label, bool graph, string tooltip)
            {
                var on = pane.graph == graph;
                var text = Gs.Label(label);
                text.style.fontSize = 12;
                text.style.paddingLeft = text.style.paddingRight = 10;
                text.style.paddingTop = text.style.paddingBottom = 3;
                text.style.color = Gs.WithAlpha(Gs.Text, on ? 1f : 0.55f);
                text.style.unityFontStyleAndWeight = on ? FontStyle.Bold : FontStyle.Normal;
                text.style.backgroundColor = on ? Gs.WithAlpha(Gs.Text, 0.14f) : new Color(0, 0, 0, 0);
                text.tooltip = tooltip;
                text.RegisterCallback<ClickEvent>(e =>
                {
                    e.StopPropagation();
                    _pane = paneIndex;
                    SetGraphMode(paneIndex, graph);
                });
                row.Add(text);
            }
            Side("타임라인", false, "고른 길 한 줄 + 갈림길로 봅니다.");
            Side("그래프", true, "진짜 노드 그래프로 봅니다 — 자리가 자유고, 점을 끌어 선을 잇습니다.");
            return row;
        }

        // ── 보기 상태 기록 ─────────────────────────────────
        // 노드 · 폴더의 자리는 지도 에셋에 있다. 여기서는 사람마다 다른 보기 상태 — 창 나눔 · 탭 · 배율 · 타임라인식/그래프식 · 화면 자리 · 펴짐 접힘 — 를 지도마다 파일에 적는다.
        // 그래서 토글로 오가도, 에디터를 껐다 켜도 전에 보던 모양이 그대로 돌아온다.

        public const string FlowViewPath = "UserSettings/MomoiProject/FlowView.json";
        // 거짓이면 읽지도 적지도 않는다(요청 파일로 찍는 창 · 테스트).
        public bool RemembersView = true;
        string _viewMap;
        string _viewJson;
        FlowViewFile _viewFile;

        static string ViewKey(MonitorMap map)
        {
            var path = map.asset != null ? AssetDatabase.GetAssetPath(map.asset) : "";
            var guid = string.IsNullOrEmpty(path) ? "" : AssetDatabase.AssetPathToGUID(path);
            return string.IsNullOrEmpty(guid) ? map.id : guid;
        }

        // 그 지도를 처음 그릴 때 한 번: 적어 둔 보기 상태가 있으면 창들을 그대로 되살린다.
        void LoadFlowView(MonitorMap map)
        {
            if (!RemembersView) return;
            var key = ViewKey(map);
            if (_viewMap == key) return;
            _viewMap = key;
            if (_viewFile == null)
            {
                _viewFile = new FlowViewFile();
                try
                {
                    if (File.Exists(FlowViewPath)) JsonUtility.FromJsonOverwrite(File.ReadAllText(FlowViewPath), _viewFile);
                }
                catch (Exception)
                {
                    _viewFile = new FlowViewFile();
                }
                _viewJson = JsonUtility.ToJson(_viewFile, true);
            }
            var saved = _viewFile.maps.FirstOrDefault(m => m.map == key);
            if (saved == null || saved.panes == null || saved.panes.Count == 0) return;
            _panes.Clear();
            foreach (var pane in saved.panes.Take(MaxPanes)) _panes.Add(FlowPane.Import(pane));
            _pane = Mathf.Clamp(saved.pane, 0, _panes.Count - 1);
            _pickPane = Mathf.Clamp(_pickPane, 0, _panes.Count - 1);
        }

        // 그린 뒤 · 창을 닫을 때: 바뀐 것이 있으면 파일에 적는다.
        void SaveFlowView()
        {
            if (!RemembersView || _viewMap == null || _viewFile == null) return;
            var state = _viewFile.maps.FirstOrDefault(m => m.map == _viewMap);
            if (state == null) _viewFile.maps.Add(state = new FlowMapState { map = _viewMap });
            state.pane = _pane;
            state.panes = _panes.Select(p => p.Export()).ToList();
            var json = JsonUtility.ToJson(_viewFile, true);
            if (json == _viewJson) return;
            _viewJson = json;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FlowViewPath));
                File.WriteAllText(FlowViewPath, json);
            }
            catch (Exception)
            {
                // 적지 못해도 창은 그대로 쓴다(다음에 다시 적는다).
            }
        }

        // ── 밖에서 부르기(요청 파일) ─────────────────────────────

        public void SetGraphMode(bool graph) => SetGraphMode(ActivePaneIndex, graph);

        public string ArrangeActive() => ArrangePane(ActivePaneIndex);

        // 그 칸의 그 길(이름을 비우면 첫 나가는 점)에서 다른 칸으로 선을 잇는다. '시작'은 시작 상자다.
        public string LinkCells(string key, string label, string to)
        {
            var view = ActiveView;
            if (view == null) return "지도가 없습니다.";
            var target = view.nodes.FirstOrDefault(n => n.key == to);
            if (target == null) return $"없는 칸 '{to}'";
            string from, port;
            if (key == StartKey)
            {
                if (view.startId.Length == 0) return "이 탭에는 시작이 없습니다.";
                from = view.startId;
                port = MapStartNode.NextPort;
            }
            else
            {
                var node = view.nodes.FirstOrDefault(n => n.key == key);
                if (node == null) return $"없는 칸 '{key}'";
                var branch = string.IsNullOrEmpty(label) ? node.outs.FirstOrDefault() : node.outs.FirstOrDefault(b => b.label == label);
                if (branch == null) return $"'{key}'에 그 길이 없습니다.";
                from = branch.from;
                port = branch.fromPort;
            }
            return GraphEdit(ActivePaneIndex, "선 잇기", graph => FlowEdit.Link(graph, from, port, target.id));
        }

        public string MoveCellTo(string key, Vector2 at)
        {
            var view = ActiveView;
            var id = key == StartKey ? view?.startId : view?.nodes.FirstOrDefault(n => n.key == key)?.id;
            if (string.IsNullOrEmpty(id)) return $"없는 칸 '{key}'";
            return MoveCells(ActivePaneIndex, new List<string> { id }, new Dictionary<string, Vector2> { { id, at } });
        }

        public string AddAtPoint(bool folder, Vector2 at) => AddAt(ActivePaneIndex, folder, at, "", "");

        public void PanActive(Vector2 pan)
        {
            ActivePane.Pan = pan;
            Refresh(true);
        }
    }
}
