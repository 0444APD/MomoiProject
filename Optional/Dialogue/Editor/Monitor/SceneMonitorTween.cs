// 씬 모니터 — 연출(트윈) 화면의 모델. 장면 하나를 '트리거와 트윈의 연속'으로 펴서 그래프 모양으로 놓는다.
//   맨 윗줄 = 트리거(시작 · 대사 · 선택 …)가 흐름 차례로 선다. 트리거마다 '순간'(뜰 때 · 글이 다 나오면 · 넘긴 뒤 …)이 있고, 순간의 점에서 트윈 줄이 시작한다.
//   그 아래 = 대상마다 줄(화면 · 화자 · 인물 ID … · 소리). 트윈 노드는 자기 대상의 줄에, 이어진 차례대로 왼쪽에서 오른쪽으로 선다(자리는 늘 자동이다).
//   이벤트처럼 대상이 없는 노드는 앞뒤 노드의 줄을 따른다(줄을 정해 줄 수도 있다).
//   트랙 보기: 대상은 등장해야 무대에 있다 — 줄마다 '등장 노드 ~ 퇴장 노드' 구간(TweenSpan)을 재어 두고, 창이 그 구간만 트랙으로 그린다. 줄은 접을 수 있다(접힌 줄의 노드는 얇은 칩).
// 시각 계산은 그래프 코어의 TweenTrack이 한다. 여기는 놓는 자리와 장면 에셋을 고치는 일(TweenEdit)만 한다.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace GBible.Dialogue
{
    // 노드 안에 뜨는 입력 칸 하나.
    public sealed class TweenInput
    {
        public FieldInfo field;
        public string label = "";
        // 참 · 거짓을 뒤집어 보인다('넘길 수 있음' = 클릭 막기의 반대).
        public bool invert;
        // 고르는 칸이면 목록 이름(StoryChoices — 목록은 StoryFieldChoices가 준다).
        public string choices;
        // 딸린 칸의 깊이(0 = 늘 있는 칸, 1 · 2 = 위 칸의 값에 따라 생긴 칸 — 들여 보인다).
        public int depth;
        // 값 단추([StoryField(Steps = "약=0.01|중=0.02")]): 이름과 값. 없으면 null(숫자 칸만).
        public List<(string name, float value)> steps;

        public static List<(string name, float value)> ParseSteps(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            var list = new List<(string, float)>();
            foreach (var part in text.Split('|'))
            {
                var at = part.LastIndexOf('=');
                if (at <= 0) continue;
                if (float.TryParse(part.Substring(at + 1), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var value))
                    list.Add((part.Substring(0, at).Trim(), value));
            }
            return list.Count > 0 ? list : null;
        }
    }

    public sealed class TweenOut
    {
        public string port = "";
        public string label = "";
        // 상자 위쪽에서 점까지.
        public float y;
        public bool wired;
    }

    // 트윈 노드 한 칸.
    public sealed class TweenCell
    {
        public GraphNode node;
        // 창 · 요청 파일이 이 칸을 부르는 이름('위치' · '위치 2').
        public string key = "";
        public string kind = "";
        public string lane = "";
        // 줄을 옮길 수 있다(대상이 있는 노드 · 지연 · 이벤트).
        public bool movable;
        public TweenMoment moment;
        public int column;
        public Vector2 position;
        public float height;
        // 들어오는 점(없으면 빈 글자 — 이벤트 받기).
        public string inPort = "";
        public bool entered;
        public readonly List<TweenOut> outs = new List<TweenOut>();
        public readonly List<TweenInput> inputs = new List<TweenInput>();

        // 접힌 줄에 있다(얇은 칩으로 그린다 — 점은 칩의 가운데 높이에 하나씩).
        public bool folded;

        // 이 노드가 시작할 때 무대에 있는 대상(트랙이 열려 있는 줄)과 그 밖의 대상 줄. 대상을 고르는 칸의 목록.
        public readonly List<string> onStage = new List<string>();
        public readonly List<string> offStage = new List<string>();
        // 대상을 고르는 칸 가운데 그때 무대에 없는 대상을 가리키는 것("칸 이름 → 대상").
        public readonly List<string> missing = new List<string>();

        public string Id => node.guid;
        // 들어오는 점 · 이벤트 선이 닿는 높이.
        public float PortY => folded ? TweenBoard.ChipHeight / 2 : TweenBoard.PortTop;
        public Vector2 InPoint => position + new Vector2(0, PortY);
        public Vector2 OutPoint(int index) => position + new Vector2(TweenBoard.NodeWidth, folded ? TweenBoard.ChipHeight / 2 : outs[index].y);
        public Rect Rect => new Rect(position, new Vector2(TweenBoard.NodeWidth, height));
    }

    // 트리거의 한 순간(신호가 나가는 점 하나). 그 아래로 트윈 줄이 시작한다.
    public sealed class TweenMoment
    {
        public int index;
        public TweenTrigger trigger;
        public string port = "";
        public string label = "";
        // 이 순간이 든 토막(시간). '글이 다 나오면'은 '뜰 때'와 같은 토막이다.
        public TweenSegment segment;
        public float x;
        public float width;
        public int columns;
        // 점의 자리 · 세로 줄(레일)의 끝.
        public Vector2 dot;
        public float railBottom;
        public bool wired;
        // 어디에도 이어지지 않은 노드를 모아 둔 자리(트리거가 없다).
        public bool loose;
    }

    public sealed class TweenOption
    {
        public string port = "";
        public string label = "";
        public bool followed;
        public bool wired;
    }

    // 맨 윗줄의 칸 하나(흐름 노드). 순간이 있는 것이 트리거다.
    public sealed class TweenTrigger
    {
        public GraphNode node;
        public string kind = "";
        public string name = "";
        // 플레이어가 무언가 해야 넘어간다(바리게이트).
        public bool barricade;
        public float x;
        public float width;
        public readonly List<TweenMoment> moments = new List<TweenMoment>();
        // 갈림길(선택 · 조건 분기)의 길들 — 누르면 그 길을 따라가 본다.
        public readonly List<TweenOption> options = new List<TweenOption>();

        public string Id => node != null ? node.guid : "";
    }

    // 트랙의 한 구간: 그 대상이 무대에 있는 동안(등장 노드 ~ 퇴장 노드).
    public sealed class TweenSpan
    {
        public float x0;
        public float x1;
        // 등장 노드 없이 처음부터 있다(화면 · 화자 · 소리) · 퇴장 없이 판 끝까지 간다.
        public bool openStart;
        public bool openEnd;

        public bool Covers(float x) => (openStart || x >= x0) && (openEnd || x < x1);
    }

    public sealed class TweenLane
    {
        public string name = "";
        // 컷 안의 일러 줄이면 그 프레임 줄(프레임 줄 바로 아래에 들여 선다).
        public string parent = "";
        public float y;
        public float height;
        public int count;
        // 트랙 보기: 대상이 무대에 있는 구간들 · 늘 있는 줄(화면 · 화자 · 소리) · 노드는 있는데 등장이 없다 · 접혔다.
        public readonly List<TweenSpan> spans = new List<TweenSpan>();
        public bool always;
        public bool unentered;
        public bool folded;
        // 앞 장면에서 이어받은 대상이다.
        public bool inherited;
    }

    public sealed class TweenWire
    {
        public string fromNode = "";
        public string fromPort = "";
        public string toNode = "";
        public Vector2 a;
        public Vector2 b;
        // 순간의 세로 줄에서 옆으로 나오는 짧은 선.
        public bool stub;
        // 이벤트(보내기 ⇢ 받기): 선으로 이어진 것이 아니라 이름으로 닿는다.
        public bool echo;
    }

    public sealed class TweenBoard
    {
        public const float NodeWidth = 208;
        public const float ColumnGap = 48;
        public const float HeadHeight = 48;
        public const float PortTop = 14;
        public const float PortStep = 20;
        public const float InputHeight = 24;
        public const float LabelWidth = 104;
        public const float TriggerTop = 14;
        public const float TriggerHeight = 68;
        public const float LanesTop = TriggerTop + TriggerHeight + 30;
        public const float RailInset = 18;
        public const float RailPad = 46;
        public const float EmptyWidth = 132;
        public const float TriggerGap = 26;
        public const float PlainWidth = 132;
        public const float LanePad = 10;
        public const float LaneMin = 64;
        public const float StackGap = 10;
        // 트랙 보기: 줄 맨 위의 이름 띠 · 구간이 노드 밖으로 나가는 폭 · 접힌 줄의 칩.
        public const float TrackHead = 16;
        public const float SpanPad = 12;
        public const float ChipHeight = 22;
        public const float ChipGap = 4;
        public const float FoldPad = 5;
        const int MaxColumns = 24;

        public SceneGraphAsset scene;
        public TweenTrack track;
        public readonly List<TweenTrigger> triggers = new List<TweenTrigger>();
        public readonly List<TweenMoment> moments = new List<TweenMoment>();
        public readonly List<TweenLane> lanes = new List<TweenLane>();
        public readonly List<TweenCell> cells = new List<TweenCell>();
        public readonly List<TweenWire> wires = new List<TweenWire>();
        public Vector2 size;

        public TweenCell Cell(string id) => string.IsNullOrEmpty(id) ? null : cells.FirstOrDefault(c => c.Id == id);
        public TweenCell Named(string key) => cells.FirstOrDefault(c => c.key == key);
        public TweenTrigger Trigger(string id) => string.IsNullOrEmpty(id) ? null : triggers.FirstOrDefault(t => t.Id == id);
        public TweenLane Lane(string name) => lanes.FirstOrDefault(l => l.name == name);

        // 그 높이(세로 자리)의 줄. 줄 밖이면 null.
        public TweenLane LaneAt(float y) => lanes.FirstOrDefault(l => y >= l.y && y < l.y + l.height);

        public static string KindOf(GraphNode node) => node?.GetType().GetCustomAttribute<StoryNodeAttribute>(false)?.Name ?? node?.GetType().Name ?? "";

        static bool IsTweenNode(GraphNode node) => node is EffectNode || node is TweenEventNode || node is TweenListenNode;

        static string InPortOf(GraphNode node) => node is EffectNode ? EffectNode.PlayPort : node is TweenEventNode ? TweenEventNode.FirePort : "";

        // 노드 안에 뜰 입력 칸: [StoryField]가 붙은 칸에서 줄을 정하는 칸만 뺀다. 시간이 없는 노드는 시간 · 곡선을 뺀다.
        public static List<TweenInput> InputsOf(GraphNode node)
        {
            var list = new List<TweenInput>();
            // 자기 칸이 먼저, 공통 칸(지연 · 시간 · 곡선)이 뒤에 온다.
            var fields = node.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance).OrderBy(f => f.DeclaringType == typeof(EffectNode) ? 1 : 0).ThenBy(f => f.MetadataToken);
            foreach (var field in fields)
            {
                var info = field.GetCustomAttribute<StoryFieldAttribute>();
                if (info == null || info.Lane) continue;
                if (field.DeclaringType == typeof(EffectNode))
                {
                    if (node is EffectNode e && !e.HasDuration && field.Name != nameof(EffectNode.delay)) continue;
                    if (node is SpriteSwapTween && field.Name == nameof(EffectNode.ease)) continue;
                }
                // 고른 값에 따라 쓰는 칸이 다른 노드(연출 프리셋 — 방식 · 부가 효과 · 느낌)는 지금 쓰는 칸만 띄운다.
                if (node is EffectNode shown && !shown.ShowsField(field.Name)) continue;
                list.Add(new TweenInput { field = field, label = info.Name, invert = info.Invert, choices = info.Choices, depth = DepthOf(node as EffectNode, field.Name), steps = field.FieldType == typeof(float) ? TweenInput.ParseSteps(info.Steps) : null });
            }
            return list;
        }

        // 딸린 칸의 깊이: 부모 칸을 거슬러 센다(두 단까지만 들인다).
        static int DepthOf(EffectNode node, string field)
        {
            var depth = 0;
            for (var parent = node?.ParentOf(field); !string.IsNullOrEmpty(parent) && depth < 2; parent = node.ParentOf(parent)) depth++;
            return depth;
        }

        // 그 가로 자리 위의 순간(그 순간의 레일 아래 칸들이 선 폭). 이어지지 않은 노드를 모아 둔 자리는 뺀다.
        public TweenMoment MomentAt(float x) => moments.FirstOrDefault(m => !m.loose && m.trigger != null && x >= m.x && x < m.x + m.width);

        public static float HeightOf(TweenCell cell) =>
            Mathf.Max(HeadHeight, PortTop * 2 + Mathf.Max(0, cell.outs.Count - 1) * PortStep) + (cell.inputs.Count > 0 ? cell.inputs.Count * InputHeight + 8 : 0);

        // pick: 갈림길에서 따라갈 길(TweenTrack.Build와 같다). tracks: 트랙 보기의 자리(줄마다 이름 띠가 붙는다) · folded: 접은 줄.
        // carried: 앞 장면에서 이어받은 대상(줄이 생기고, 트랙이 처음부터 열려 있다).
        public static TweenBoard Build(SceneGraphAsset scene, string entryId = EntryNode.DefaultId, Func<GraphNode, string> pick = null, bool tracks = false, ICollection<string> folded = null,
            ICollection<string> carried = null)
        {
            // 대사의 표정이 바뀌는 시간은 게임과 같게 DB › 이야기 설정에서.
            var settings = GBible.EditorTools.EditorDatabase.Instance.OfType<StorySettingsData>().FirstOrDefault();
            var fade = settings != null ? settings.expressionFade : TweenTrack.DefaultExpressionChange;
            var board = new TweenBoard { scene = scene, track = TweenTrack.Build(scene, entryId, pick, expressionChange: fade) };
            if (scene == null) return board;
            var graph = scene.graph;
            var track = board.track;

            // 1. 맨 윗줄: 따라간 흐름의 노드.
            foreach (var node in track.Flow)
            {
                var trigger = new TweenTrigger { node = node, kind = KindOf(node), name = node.Summary ?? "" };
                void Moment(string port, string label)
                {
                    var segment = track.Segments.FirstOrDefault(s => s.Trigger == node && (s.Port == port || (port == LineNode.TypedPort && s.Port == LineNode.EnterPort)));
                    var moment = new TweenMoment { index = board.moments.Count, trigger = trigger, port = port, label = label, segment = segment, wired = graph.HasWireFrom(node.guid, port) };
                    trigger.moments.Add(moment);
                    board.moments.Add(moment);
                }
                void Options()
                {
                    var followed = pick?.Invoke(node);
                    var ports = node.Ports.Where(p => p.Kind == PortKind.Flow && p.Side == PortSide.Out).ToList();
                    if (string.IsNullOrEmpty(followed) || ports.All(p => p.Id != followed)) followed = ports.FirstOrDefault(p => graph.HasWireFrom(node.guid, p.Id)).Id;
                    foreach (var port in ports)
                        trigger.options.Add(new TweenOption { port = port.Id, label = port.Label, followed = port.Id == followed, wired = graph.HasWireFrom(node.guid, port.Id) });
                }
                switch (node)
                {
                    case EntryNode entry:
                        trigger.kind = "시작";
                        trigger.name = entry.entryId == EntryNode.DefaultId ? "장면이 시작할 때" : entry.entryId;
                        Moment(EntryNode.StartedPort, "시작");
                        break;
                    case ClickNode click:
                        trigger.kind = "클릭 대기";
                        trigger.name = click.Summary;
                        trigger.barricade = click.advance == LineAdvance.Click;
                        Moment(LineNode.EnterPort, "기다릴 때");
                        Moment(LineNode.LeavePort, "누른 뒤");
                        break;
                    case LineNode line:
                        trigger.kind = string.IsNullOrEmpty(line.speaker) ? "대사 · 해설" : "대사 · " + line.speaker;
                        trigger.name = line.text ?? "";
                        trigger.barricade = line.advance == LineAdvance.Click;
                        Moment(LineNode.EnterPort, "뜰 때");
                        Moment(LineNode.TypedPort, "글이 다 나오면");
                        Moment(LineNode.LeavePort, "넘긴 뒤");
                        break;
                    case ChoiceNode _:
                        trigger.kind = "선택";
                        trigger.barricade = true;
                        Moment(ChoiceNode.ShownPort, "뜰 때");
                        Moment(ChoiceNode.PickedPort, "고른 뒤");
                        Options();
                        break;
                    case BranchNode _:
                        Options();
                        break;
                }
                board.triggers.Add(trigger);
            }

            // 2. 순간마다: 그 점에서 닿는 노드를 깊이(몇 번째로 이어졌나)대로 놓는다. 먼저 놓인 노드는 다시 놓지 않는다.
            var placed = new Dictionary<string, TweenCell>();
            var order = new List<TweenCell>();
            void Spread(TweenMoment moment, IEnumerable<GraphNode> roots, GraphNode from, string port)
            {
                var depth = new Dictionary<GraphNode, int>();
                var path = new HashSet<GraphNode>();
                void Reach(GraphNode source, string sourcePort, int at)
                {
                    foreach (var edge in graph.From(source.guid, sourcePort).ToList())
                    {
                        var target = graph.Find(edge.toNode);
                        if (target != null && IsTweenNode(target) && edge.toPort == InPortOf(target)) Visit(target, at);
                    }
                }
                void Visit(GraphNode node, int at)
                {
                    if (placed.ContainsKey(node.guid) || path.Contains(node) || at > MaxColumns) return;
                    if (depth.TryGetValue(node, out var known) && known >= at) return;
                    depth[node] = at;
                    path.Add(node);
                    switch (node)
                    {
                        case EffectNode effect:
                            foreach (var o in effect.Ports.Where(p => p.Kind == PortKind.Signal && p.Side == PortSide.Out).ToList()) Reach(effect, o.Id, at + 1);
                            break;
                        case TweenEventNode sender:
                            foreach (var listener in graph.OfType<TweenListenNode>().Where(l => l.eventName == sender.eventName).ToList()) Visit(listener, at + 1);
                            break;
                        case TweenListenNode listener:
                            Reach(listener, TweenListenNode.HeardPort, at + 1);
                            break;
                    }
                    path.Remove(node);
                }
                if (from != null) Reach(from, port, 0);
                if (roots != null)
                    foreach (var root in roots)
                        Visit(root, 0);
                foreach (var pair in depth.OrderBy(p => p.Value).ThenBy(p => graph.nodes.IndexOf(p.Key)))
                {
                    var cell = new TweenCell { node = pair.Key, kind = KindOf(pair.Key), moment = moment, column = pair.Value, inPort = InPortOf(pair.Key), movable = TweenLanes.Movable(pair.Key) };
                    foreach (var o in pair.Key.Ports.Where(p => p.Kind == PortKind.Signal && p.Side == PortSide.Out))
                        cell.outs.Add(new TweenOut { port = o.Id, label = o.Label, y = PortTop + cell.outs.Count * PortStep, wired = graph.HasWireFrom(pair.Key.guid, o.Id) });
                    cell.inputs.AddRange(InputsOf(pair.Key));
                    cell.height = HeightOf(cell);
                    cell.entered = cell.inPort.Length > 0 && graph.HasWireTo(pair.Key.guid, cell.inPort);
                    placed[pair.Key.guid] = cell;
                    order.Add(cell);
                    moment.columns = Mathf.Max(moment.columns, pair.Value + 1);
                }
            }
            foreach (var moment in board.moments) Spread(moment, null, moment.trigger.node, moment.port);

            // 3. 따라가지 않은 길의 트리거에 달린 노드는 보이지 않는다. 어디에도 달리지 않은 노드는 맨 끝에 모은다.
            var hidden = new HashSet<string>();
            {
                var stack = new Stack<GraphNode>();
                foreach (var node in graph.nodes)
                {
                    if (node == null || IsTweenNode(node) || track.Flow.Contains(node)) continue;
                    foreach (var port in node.Ports.Where(p => p.Kind == PortKind.Signal && p.Side == PortSide.Out).ToList())
                        foreach (var edge in graph.From(node.guid, port.Id))
                            if (graph.Find(edge.toNode) is GraphNode target && IsTweenNode(target))
                                stack.Push(target);
                }
                while (stack.Count > 0)
                {
                    var node = stack.Pop();
                    if (placed.ContainsKey(node.guid) || !hidden.Add(node.guid)) continue;
                    foreach (var port in node.Ports.Where(p => p.Kind == PortKind.Signal && p.Side == PortSide.Out).ToList())
                        foreach (var edge in graph.From(node.guid, port.Id))
                            if (graph.Find(edge.toNode) is GraphNode target && IsTweenNode(target))
                                stack.Push(target);
                    if (node is TweenEventNode sender)
                        foreach (var listener in graph.OfType<TweenListenNode>().Where(l => l.eventName == sender.eventName))
                            stack.Push(listener);
                }
            }
            var rest = graph.nodes.Where(n => n != null && IsTweenNode(n) && !placed.ContainsKey(n.guid) && !hidden.Contains(n.guid)).ToList();
            if (rest.Count > 0)
            {
                var loose = new TweenMoment { index = board.moments.Count, label = "이어지지 않은 노드", loose = true };
                board.moments.Add(loose);
                var set = new HashSet<string>(rest.Select(n => n.guid));
                bool Fed(GraphNode node) => graph.edges.Any(e => e != null && e.toNode == node.guid && set.Contains(e.fromNode))
                    || (node is TweenListenNode listener && rest.OfType<TweenEventNode>().Any(s => s.eventName == listener.eventName));
                Spread(loose, rest.Where(n => !Fed(n)).ToList(), null, null);
                // 고리만 남은 것.
                Spread(loose, rest.Where(n => !placed.ContainsKey(n.guid)).ToList(), null, null);
            }
            board.cells.AddRange(order);

            // 이름: 종류가 같은 칸은 뒤에 2 · 3 …
            var counts = new Dictionary<string, int>();
            foreach (var cell in board.cells)
            {
                counts.TryGetValue(cell.kind, out var seen);
                counts[cell.kind] = seen + 1;
                cell.key = seen == 0 ? cell.kind : $"{cell.kind} {seen + 1}";
            }

            // 4. 줄: 대상이 정한다. 대상이 없는 노드(지연 · 이벤트)는 자기를 부른 노드의 줄, 그것도 없으면 자기가 부르는 노드의 줄.
            var feeders = new Dictionary<string, List<TweenCell>>();
            foreach (var cell in board.cells)
            {
                foreach (var o in cell.outs)
                    foreach (var edge in graph.From(cell.Id, o.port))
                        if (placed.TryGetValue(edge.toNode, out var target))
                        {
                            if (!feeders.TryGetValue(target.Id, out var list)) feeders[target.Id] = list = new List<TweenCell>();
                            list.Add(cell);
                        }
                if (cell.node is TweenEventNode sender)
                    foreach (var listener in board.cells.Where(c => c.node is TweenListenNode l && l.eventName == sender.eventName))
                    {
                        if (!feeders.TryGetValue(listener.Id, out var list)) feeders[listener.Id] = list = new List<TweenCell>();
                        list.Add(cell);
                    }
            }
            foreach (var cell in board.cells) cell.lane = TweenLanes.Of(cell.node);
            foreach (var cell in board.cells.OrderBy(c => c.moment.index).ThenBy(c => c.column))
            {
                if (cell.lane.Length > 0) continue;
                // 이벤트 받기는 떨어져 있는 줄의 머리다 — 보낸 쪽이 아니라 자기가 부르는 쪽의 줄에 선다.
                if (!(cell.node is TweenListenNode) && feeders.TryGetValue(cell.Id, out var from))
                    cell.lane = from.Select(f => f.lane).FirstOrDefault(l => l.Length > 0) ?? "";
            }
            string Ahead(TweenCell cell, int guard)
            {
                if (guard > 8) return "";
                foreach (var next in board.cells.Where(c => feeders.TryGetValue(c.Id, out var list) && list.Contains(cell)))
                {
                    if (next.lane.Length > 0) return next.lane;
                    var further = Ahead(next, guard + 1);
                    if (further.Length > 0) return further;
                }
                return "";
            }
            foreach (var cell in board.cells.Where(c => c.lane.Length == 0).ToList()) cell.lane = Ahead(cell, 0);
            foreach (var cell in board.cells.Where(c => c.lane.Length == 0)) cell.lane = TweenLanes.Screen;

            // 줄의 차례: 화면 → 적어 둔 줄 → 화자 → 대사에 나오는 인물 → 노드가 선 줄(나온 차례) → 소리.
            var names = new List<string> { TweenLanes.Screen };
            void Name(string lane)
            {
                if (!string.IsNullOrEmpty(lane) && lane != TweenLanes.Sound && !names.Contains(lane)) names.Add(lane);
            }
            foreach (var lane in scene.lanes) Name(lane);
            Name(TweenLanes.Speaker);
            foreach (var line in track.Flow.OfType<LineNode>().Where(l => !(l is ClickNode))) Name(line.speaker);
            foreach (var cell in board.cells) Name(cell.lane);
            if (carried != null)
                foreach (var lane in carried)
                    Name(lane);
            // 컷 안의 일러 줄은 자기 프레임 줄 바로 아래로(프레임 줄이 없으면 그 자리에 프레임 줄을 세운다).
            foreach (var child in names.Where(n => TweenLanes.ParentOf(n).Length > 0).ToList())
            {
                var parent = TweenLanes.ParentOf(child);
                if (!names.Contains(parent)) names.Insert(names.IndexOf(child), parent);
            }
            var grouped = new List<string>();
            foreach (var name in names.Where(n => TweenLanes.ParentOf(n).Length == 0))
            {
                grouped.Add(name);
                grouped.AddRange(names.Where(n => TweenLanes.ParentOf(n) == name));
            }
            names = grouped;
            if (board.cells.Any(c => c.lane == TweenLanes.Sound) || scene.lanes.Contains(TweenLanes.Sound)) names.Add(TweenLanes.Sound);

            // 5. 자리.
            var x = LabelWidth + 18f;
            foreach (var trigger in board.triggers)
            {
                trigger.x = x;
                if (trigger.moments.Count == 0)
                {
                    trigger.width = PlainWidth;
                    x += trigger.width + TriggerGap;
                    continue;
                }
                foreach (var moment in trigger.moments)
                {
                    moment.x = x;
                    moment.width = moment.columns > 0 ? RailPad + moment.columns * (NodeWidth + ColumnGap) : EmptyWidth;
                    x += moment.width;
                }
                trigger.width = x - trigger.x;
                x += TriggerGap;
            }
            foreach (var moment in board.moments.Where(m => m.loose))
            {
                moment.x = x + 20;
                moment.width = RailPad + Mathf.Max(1, moment.columns) * (NodeWidth + ColumnGap);
                x = moment.x + moment.width;
            }
            var width = x + 40;

            var y = LanesTop;
            foreach (var name in names)
            {
                var lane = new TweenLane { name = name, parent = TweenLanes.ParentOf(name), y = y };
                var inLane = board.cells.Where(c => c.lane == name).ToList();
                lane.count = inLane.Count;
                lane.folded = tracks && folded != null && folded.Contains(name);
                var head = tracks ? TrackHead : 0f;
                var pad = lane.folded ? FoldPad : LanePad;
                var gap = lane.folded ? ChipGap : StackGap;
                var tall = 0f;
                foreach (var stack in inLane.GroupBy(c => (c.moment.index, c.column)))
                {
                    var top = 0f;
                    foreach (var cell in stack.OrderBy(c => track.ClipsOf(c.node).Select(k => k.Start).DefaultIfEmpty(float.MaxValue).First()).ThenBy(c => board.cells.IndexOf(c)))
                    {
                        cell.folded = lane.folded;
                        if (lane.folded) cell.height = ChipHeight;
                        cell.position = new Vector2(cell.moment.x + RailPad + cell.column * (NodeWidth + ColumnGap), y + head + pad + top);
                        top += cell.height + gap;
                    }
                    tall = Mathf.Max(tall, top - gap);
                }
                lane.height = lane.folded ? head + Mathf.Max(ChipHeight, tall) + pad * 2 : Mathf.Max(LaneMin, head + tall + pad * 2);
                board.lanes.Add(lane);
                y += lane.height;
            }
            // 트랙의 구간: 늘 있는 줄은 처음부터 끝까지, 대상 줄은 등장 노드에서 퇴장 노드까지(퇴장이 없으면 판 끝까지). 이어지지 않은 노드는 세지 않는다.
            foreach (var lane in board.lanes)
            {
                lane.always = lane.name == TweenLanes.Screen || lane.name == TweenLanes.Speaker || lane.name == TweenLanes.Sound;
                if (lane.always)
                {
                    lane.spans.Add(new TweenSpan { x0 = LabelWidth, x1 = width, openStart = true, openEnd = true });
                    continue;
                }
                // 이어받은 대상은 장면이 시작할 때 이미 무대에 있다.
                lane.inherited = carried != null && carried.Contains(lane.name);
                var open = lane.inherited ? new TweenSpan { x0 = LabelWidth, x1 = width, openStart = true, openEnd = true } : null;
                var live = board.cells.Where(c => c.lane == lane.name && !c.moment.loose).OrderBy(c => c.position.x).ThenBy(c => c.position.y).ToList();
                foreach (var cell in live)
                {
                    if (open == null && StageCarry.Enters(cell.node)) open = new TweenSpan { x0 = cell.position.x - SpanPad, x1 = width, openEnd = true };
                    if (open != null && StageCarry.Exits(cell.node))
                    {
                        open.x1 = cell.position.x + NodeWidth + SpanPad;
                        open.openEnd = false;
                        lane.spans.Add(open);
                        open = null;
                    }
                }
                if (open != null) lane.spans.Add(open);
                // 컷 안의 일러는 그 프레임이 퇴장하면 같이 사라진다.
                var owner = lane.parent.Length > 0 ? board.Lane(lane.parent) : null;
                if (owner != null)
                    foreach (var span in lane.spans.Where(s => s.openEnd))
                    {
                        var around = owner.spans.FirstOrDefault(s => s.Covers(span.x0 + SpanPad));
                        if (around == null || around.openEnd) continue;
                        span.x1 = around.x1;
                        span.openEnd = false;
                    }
                lane.unentered = lane.spans.Count == 0 && live.Count > 0;
            }
            // 노드마다: 그 노드가 시작할 때 무대에 있는 대상(트랙이 그 자리를 덮는 줄)과 없는 대상, 없는 대상을 가리키는 칸.
            foreach (var cell in board.cells)
            {
                foreach (var lane in board.lanes)
                {
                    if (lane.always) continue;
                    var there = cell.moment.loose ? lane.spans.Count > 0 : lane.spans.Any(span => span.Covers(cell.position.x + 1f));
                    (there ? cell.onStage : cell.offStage).Add(lane.name);
                }
                foreach (var input in cell.inputs)
                {
                    if (input.choices != StoryChoices.OnStage || cell.moment.loose) continue;
                    var id = input.field.GetValue(cell.node) as string ?? "";
                    if (id.Length > 0 && !cell.onStage.Contains(id)) cell.missing.Add($"{input.label} → {id}");
                }
            }
            foreach (var moment in board.moments)
            {
                moment.dot = new Vector2(moment.x + RailInset, moment.loose ? LanesTop - 10 : TriggerTop + TriggerHeight);
                moment.railBottom = moment.dot.y;
            }
            board.size = new Vector2(width, y + 24);

            // 6. 선.
            foreach (var moment in board.moments.Where(m => !m.loose))
                foreach (var edge in graph.From(moment.trigger.node.guid, moment.port))
                {
                    if (!placed.TryGetValue(edge.toNode, out var target)) continue;
                    var own = target.moment == moment && target.column == 0;
                    board.wires.Add(new TweenWire
                    {
                        fromNode = moment.trigger.node.guid, fromPort = moment.port, toNode = target.Id, stub = own,
                        a = own ? new Vector2(moment.dot.x, target.InPoint.y) : moment.dot, b = target.InPoint,
                    });
                    if (own) moment.railBottom = Mathf.Max(moment.railBottom, target.InPoint.y);
                }
            foreach (var cell in board.cells)
            {
                for (int i = 0; i < cell.outs.Count; i++)
                    foreach (var edge in graph.From(cell.Id, cell.outs[i].port))
                        if (placed.TryGetValue(edge.toNode, out var target))
                            board.wires.Add(new TweenWire { fromNode = cell.Id, fromPort = cell.outs[i].port, toNode = target.Id, a = cell.OutPoint(i), b = target.InPoint });
                if (cell.node is TweenEventNode sender)
                    foreach (var listener in board.cells.Where(c => c.node is TweenListenNode l && l.eventName == sender.eventName))
                        board.wires.Add(new TweenWire
                        {
                            fromNode = cell.Id, toNode = listener.Id, echo = true,
                            a = cell.position + new Vector2(NodeWidth, cell.PortY), b = listener.position + new Vector2(0, listener.PortY),
                        });
            }
            return board;
        }
    }

    // 더할 수 있는 노드의 종류 하나.
    public sealed class TweenKind
    {
        public Type type;
        public string name = "";
        public string category = "";
        public int order;
        // 스스로 서는 줄: 화면 · 소리 · 화자(대상이 있다) · ""(어느 줄이든).
        public string lane = "";
        public bool movable;
    }

    // 장면 에셋을 고친다(연출 화면의 조작). 안 되면 까닭, 되면 null.
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class TweenEdit
    {
        static List<TweenKind> _kinds;

        public static IReadOnlyList<TweenKind> Kinds()
        {
            if (_kinds != null) return _kinds;
            _kinds = new List<TweenKind>();
            foreach (var type in TypeCache.GetTypesWithAttribute<StoryNodeAttribute>())
            {
                if (type.IsAbstract || !(typeof(EffectNode).IsAssignableFrom(type) || type == typeof(TweenEventNode) || type == typeof(TweenListenNode))) continue;
                var info = type.GetCustomAttribute<StoryNodeAttribute>(false);
                if (info == null || info.Hidden || (info.Graphs & GraphKinds.Scene) == 0) continue;
                GraphNode sample;
                try { sample = (GraphNode)Activator.CreateInstance(type); }
                catch (Exception) { continue; }
                _kinds.Add(new TweenKind { type = type, name = info.Name, category = info.Category ?? "", order = info.Order, lane = TweenLanes.Of(sample), movable = TweenLanes.Movable(sample) });
            }
            _kinds = _kinds.OrderBy(k => k.category == PresetNode.Category ? 0 : 1).ThenBy(k => k.category, StringComparer.Ordinal).ThenBy(k => k.order).ThenBy(k => k.name, StringComparer.Ordinal).ToList();
            return _kinds;
        }

        public static TweenKind Kind(string name) => Kinds().FirstOrDefault(k => k.name == name);

        // 그 줄에 둘 수 있는 종류(줄을 주지 않으면 모두). 화면 · 소리 줄에는 거기에 거는 것만, 대상의 줄에는 대상이 있는 것만.
        public static List<TweenKind> KindsFor(string lane)
        {
            if (string.IsNullOrEmpty(lane)) return Kinds().ToList();
            return Kinds().Where(k => k.lane.Length == 0 || (lane == TweenLanes.Screen || lane == TweenLanes.Sound ? k.lane == lane : k.movable)).ToList();
        }

        // 노드를 더한다. lane = 설 줄(비우면 그 종류가 스스로 서는 줄), from · port = 이 점에 잇는다(비우면 잇지 않는다).
        public static string Add(NodeGraph graph, Type type, string lane, string from, string port, out string made)
        {
            made = "";
            if (type == null || !typeof(GraphNode).IsAssignableFrom(type)) return "더할 수 없는 종류입니다.";
            var node = (GraphNode)Activator.CreateInstance(type);
            if (!string.IsNullOrEmpty(lane) && TweenLanes.Movable(node)) TweenLanes.Set(node, lane);
            graph.Add(node);
            made = node.guid;
            if (string.IsNullOrEmpty(from)) return null;
            // 이벤트 받기는 들어오는 점이 없다 — 더하기만 한다.
            return node is TweenListenNode ? null : Link(graph, from, port, node.guid);
        }

        public static string Link(NodeGraph graph, string from, string port, string to)
        {
            var target = graph.Find(to);
            if (target == null) return "없는 노드입니다.";
            var into = target is EffectNode ? EffectNode.PlayPort : target is TweenEventNode ? TweenEventNode.FirePort : "";
            if (into.Length == 0) return target is TweenListenNode ? "'이벤트 받기'는 선으로 잇지 않습니다 — 같은 이름의 '이벤트 보내기'가 부릅니다." : "여기에는 이을 수 없습니다.";
            if (!graph.CanConnect(from, port, to, into, out var reason)) return reason;
            // 들어오는 선은 하나 — 트윈은 '바로 앞의 것'(트리거의 순간이나 앞 트윈)을 기준으로 시작한다. 새로 이으면 전의 선은 떨어진다.
            graph.edges.RemoveAll(e => e != null && e.toNode == to && e.toPort == into && !(e.fromNode == from && e.fromPort == port));
            graph.Connect(from, port, to, into);
            return null;
        }

        // 트리거 뒤에 클릭 대기를 넣는다 — 흐름이 그 트리거 → 클릭 대기 → (전에 이어지던 곳)으로 바뀐다. 시작 · 대사 · 클릭 대기 뒤에만.
        public static string InsertClick(NodeGraph graph, string afterId, out ClickNode made)
        {
            made = null;
            var node = graph.Find(afterId);
            if (node == null) return "없는 노드입니다.";
            var port = node is EntryNode ? EntryNode.NextPort : node is LineNode ? LineNode.NextPort : null;
            if (port == null) return "클릭 대기는 시작 · 대사 · 클릭 대기 뒤에 넣습니다.";
            var next = graph.Next(node, port);
            made = graph.Add(new ClickNode { position = node.position + new Vector2(260f, 0f) });
            graph.Connect(node.guid, port, made.guid, GraphNode.FlowInPort);
            if (next != null) graph.Connect(made.guid, LineNode.NextPort, next.guid, GraphNode.FlowInPort);
            return null;
        }

        // 클릭 대기를 지운다 — 앞뒤 흐름은 다시 잇는다. 거기 걸린 트윈은 이어지지 않은 노드가 된다.
        public static string RemoveClick(NodeGraph graph, string id)
        {
            if (!(graph.Find(id) is ClickNode click)) return "클릭 대기가 아닙니다.";
            var next = graph.Next(click, LineNode.NextPort);
            var into = graph.edges.Where(e => e != null && e.toNode == id && e.toPort == GraphNode.FlowInPort).ToList();
            graph.Remove(click);
            if (next != null)
                foreach (var edge in into)
                    graph.Connect(edge.fromNode, edge.fromPort, next.guid, GraphNode.FlowInPort);
            return null;
        }

        // 선을 끊는다. to를 비우면 그 점에서 나가는 선 모두.
        public static string Cut(NodeGraph graph, string from, string port, string to = "")
        {
            var removed = graph.edges.RemoveAll(e => e != null && e.fromNode == from && e.fromPort == port && (string.IsNullOrEmpty(to) || e.toNode == to));
            return removed > 0 ? null : "끊을 선이 없습니다.";
        }

        // 그 노드로 들어오는 선을 모두 끊는다.
        public static string Detach(NodeGraph graph, string id)
        {
            var node = graph.Find(id);
            if (node == null) return "없는 노드입니다.";
            var removed = graph.edges.RemoveAll(e => e != null && e.toNode == id && graph.Find(e.fromNode) != null && (node is EffectNode ? e.toPort == EffectNode.PlayPort : e.toPort == TweenEventNode.FirePort));
            return removed > 0 ? null : "들어오는 선이 없습니다.";
        }

        public static string Delete(NodeGraph graph, string id)
        {
            var node = graph.Find(id);
            if (node == null) return "없는 노드입니다.";
            if (!(node is EffectNode || node is TweenEventNode || node is TweenListenNode)) return "트리거는 여기서 지우지 않습니다.";
            graph.Remove(node);
            return null;
        }

        public static string SetLane(NodeGraph graph, string id, string lane)
        {
            var node = graph.Find(id);
            if (node == null) return "없는 노드입니다.";
            lane = (lane ?? "").Trim();
            if (!TweenLanes.Movable(node)) return "이 노드는 줄을 옮길 수 없습니다(화면 · 소리에 거는 연출).";
            // 지연 · 이벤트는 어느 줄에든 선다. 대상이 있는 노드는 대상의 줄에만(흔들기 · 비우면 화면인 칸은 화면에도).
            var free = TweenLanes.Of(NewLike(node)).Length == 0;
            if (!free && lane == TweenLanes.Sound) return $"이 노드는 '{lane}' 줄에 둘 수 없습니다.";
            return TweenLanes.Set(node, lane) ? null : $"이 노드는 '{lane}' 줄에 둘 수 없습니다.";
        }

        static GraphNode NewLike(GraphNode node) => (GraphNode)Activator.CreateInstance(node.GetType());

        public static string SetField(NodeGraph graph, string id, FieldInfo field, object value)
        {
            var node = graph.Find(id);
            if (node == null) return "없는 노드입니다.";
            if (field == null || !field.DeclaringType.IsInstanceOfType(node)) return "없는 칸입니다.";
            if (value is float number && field.GetCustomAttribute<MinAttribute>() is MinAttribute least) value = Mathf.Max(least.min, number);
            if (value is int count && field.GetCustomAttribute<MinAttribute>() is MinAttribute fewest) value = Mathf.Max((int)fewest.min, count);
            if (value is float ranged && field.GetCustomAttribute<RangeAttribute>() is RangeAttribute range) value = Mathf.Clamp(ranged, range.min, range.max);
            field.SetValue(node, value);
            return null;
        }

        // 글자로 받은 값을 그 칸의 종류로 바꿔 적는다(요청 파일).
        public static string SetFieldText(NodeGraph graph, string id, string label, string text)
        {
            var node = graph.Find(id);
            if (node == null) return "없는 노드입니다.";
            var input = TweenBoard.InputsOf(node).FirstOrDefault(i => i.label == label);
            if (input == null) return $"'{label}' 칸이 없습니다({string.Join(" · ", TweenBoard.InputsOf(node).Select(i => i.label))}).";
            var type = input.field.FieldType;
            object value;
            try
            {
                if (type == typeof(float)) value = float.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
                else if (type == typeof(int)) value = int.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
                else if (type == typeof(bool)) value = (text == "1" || text == "true" || text == "켬") != input.invert;
                else if (type == typeof(string)) value = text;
                else if (type.IsEnum) value = StoryEnums.TryParse(type, text, out var listed) ? Enum.ToObject(type, listed) : Enum.Parse(type, text, true);
                else if (type == typeof(Color)) value = ColorUtility.TryParseHtmlString(text, out var color) ? color : throw new FormatException();
                else if (type == typeof(Vector2))
                {
                    var parts = text.Split(',');
                    if (parts.Length != 2) throw new FormatException();
                    value = new Vector2(float.Parse(parts[0].Trim(), System.Globalization.CultureInfo.InvariantCulture), float.Parse(parts[1].Trim(), System.Globalization.CultureInfo.InvariantCulture));
                }
                else return $"'{label}' 칸은 글자로 적을 수 없습니다.";
            }
            catch (Exception)
            {
                return $"'{text}'은(는) '{label}' 칸에 맞지 않습니다.";
            }
            return SetField(graph, id, input.field, value);
        }

        // 빈 줄을 더한다(대상 ID). 줄의 차례는 장면 에셋에 적힌다.
        // 그림을 골라 새 소품 · 새 컷을 만든다: 그림 이름으로 줄을 더하고(겹치면 번호를 붙인다), 그 줄에 그 그림의 '등장' 노드를 선 없이 놓는다.
        public static string AddTarget(SceneGraphAsset scene, Sprite picture, EnterWhat what, out string made)
        {
            made = "";
            if (scene == null) return "고칠 장면 에셋이 없습니다.";
            if (picture == null) return "그림을 고르세요.";
            if (what != EnterWhat.Prop && what != EnterWhat.Cut) return "소품이나 컷만 그림으로 만듭니다.";
            var taken = new HashSet<string>(scene.lanes);
            foreach (var node in scene.graph.nodes)
            {
                var lane = TweenLanes.Of(node);
                if (!string.IsNullOrEmpty(lane)) taken.Add(lane);
            }
            var name = picture.name.Replace(StageState.CutSeparator, '-').Trim();
            if (name.Length == 0) name = what == EnterWhat.Cut ? "컷" : "소품";
            var unique = name;
            for (var i = 2; taken.Contains(unique); i++) unique = name + " " + i;
            scene.lanes.Add(unique);
            var enter = new EnterPreset { target = unique, what = what, picture = picture };
            scene.graph.Add(enter);
            made = enter.guid;
            return null;
        }

        // 미리보기에서 끌어 옮기기: delta = 화면 비율로 끈 만큼(오른쪽 · 위가 +), wheel = 휠 칸 수(+ 키움). 숫자 칸을 적는 것과 같은 값을 고친다.
        public static string Nudge(NodeGraph graph, string id, Vector2 delta, int wheel)
        {
            var grow = Mathf.Pow(1.08f, wheel);
            switch (graph.Find(id))
            {
                case EnterPreset enter when enter.what == EnterWhat.Standing:
                    if (enter.slot != StageSlot.Custom)
                    {
                        enter.x = StageSlots.X(enter.slot, enter.x);
                        enter.slot = StageSlot.Custom;
                    }
                    enter.x += delta.x;
                    return null;
                case EnterPreset enter:
                    enter.x += delta.x;
                    enter.y += delta.y;
                    enter.size = Mathf.Max(0.01f, enter.size * grow);
                    return null;
                case MotionPreset motion when motion.kind == MotionKind.Shift && motion.shiftTo == ShiftTo.By:
                    motion.shiftX += delta.x;
                    motion.shiftY += delta.y;
                    return null;
                case MotionPreset motion when motion.kind == MotionKind.Shift && motion.shiftTo == ShiftTo.Slot:
                    if (motion.slot != StageSlot.Custom)
                    {
                        motion.x = StageSlots.X(motion.slot, motion.x);
                        motion.slot = StageSlot.Custom;
                    }
                    motion.x += delta.x;
                    return null;
                case CameraEffect camera when camera.aim == CameraAim.Point:
                    // 그림을 끄는 것이므로 카메라는 반대로 간다. 확대한 만큼 덜 움직인다.
                    camera.offset -= (Vector3)(delta / Mathf.Max(0.1f, camera.zoomPercent / 100f));
                    camera.zoomPercent = Mathf.Max(10f, camera.zoomPercent * grow);
                    return null;
                case CameraEffect camera when camera.aim == CameraAim.Target && camera.framing == CameraFraming.Custom:
                    camera.zoomPercent = Mathf.Max(10f, camera.zoomPercent * grow);
                    return null;
                case IllustrationMoveEffect move:
                    move.offset += delta;
                    move.zoomPercent = Mathf.Max(10f, move.zoomPercent * grow);
                    return null;
                case SpawnFxEffect spawn when !spawn.OnTarget:
                    spawn.screenPosition += delta;
                    return null;
                case SpriteFxEffect fx:
                    if (string.IsNullOrEmpty(fx.target)) fx.screenPosition += delta;
                    fx.size = Mathf.Max(0.005f, fx.size * grow);
                    return null;
                case null: return "없는 노드입니다.";
                default: return "이 노드에는 미리보기에서 끌어 옮길 값이 없습니다.";
            }
        }

        // 미리보기에서 찍어 정하는 노드인가: 모션의 '바닥 자리로'(바닥의 점) · 배경(지평선).
        public static bool CanPoint(GraphNode node)
        {
            switch (node)
            {
                case MotionPreset motion: return motion.kind == MotionKind.Shift && motion.shiftTo == ShiftTo.Floor;
                case BackgroundEffect _: return true;
                default: return false;
            }
        }

        // 찍은 자리(배경 위의 화면 자리)를 그 노드에 적는다. 적은 값을 말로 돌려준다(note). 안 되면 까닭.
        public static string Point(NodeGraph graph, string id, Vector2 point, out string note)
        {
            note = "";
            switch (graph.Find(id))
            {
                case MotionPreset motion when motion.kind == MotionKind.Shift && motion.shiftTo == ShiftTo.Floor:
                    motion.floorPoint = new Vector2(Mathf.Round(point.x * 1000f) / 1000f, Mathf.Round(point.y * 1000f) / 1000f);
                    note = $"바닥 자리 {motion.floorPoint.x:0.###}, {motion.floorPoint.y:0.###}";
                    return null;
                case BackgroundEffect background:
                    background.horizon = Mathf.Max(0f, Mathf.Round(point.y * 1000f) / 1000f);
                    note = $"지평선 {background.horizon:0.###}";
                    return null;
                case null: return "없는 노드입니다.";
                default: return "이 노드에는 미리보기에서 찍을 값이 없습니다.";
            }
        }

        // 그 노드를 미리보기에서 끌어 옮길 수 있나.
        public static bool CanNudge(GraphNode node)
        {
            switch (node)
            {
                case EnterPreset _:
                case IllustrationMoveEffect _:
                case SpriteFxEffect _: return true;
                case MotionPreset motion: return motion.kind == MotionKind.Shift && motion.shiftTo != ShiftTo.Beside && motion.shiftTo != ShiftTo.Floor;
                case CameraEffect camera: return camera.aim == CameraAim.Point || (camera.aim == CameraAim.Target && camera.framing == CameraFraming.Custom);
                case SpawnFxEffect spawn: return !spawn.OnTarget;
                default: return false;
            }
        }

        public static string AddLane(SceneGraphAsset scene, string name)
        {
            name = (name ?? "").Trim();
            if (name.Length == 0) return "줄의 이름(대상 ID)을 적으세요.";
            if (scene.lanes.Contains(name)) return "이미 있는 줄입니다.";
            scene.lanes.Add(name);
            return null;
        }
    }
}
