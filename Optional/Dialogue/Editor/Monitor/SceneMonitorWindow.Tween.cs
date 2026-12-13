// 씬 모니터 — 연출(트윈) 화면. 플로우 화면의 탭 하나로 열린다(장면 · 이벤트 노드를 두 번 누르거나 '연출 열기').
// 모양: 맨 윗줄에 트리거가 흐름 차례로 서고(오른쪽 테두리가 굵은 것 = 플레이어를 기다리는 바리게이트), 그 아래 대상마다 줄이 있다.
//   트윈 노드는 자기 대상의 줄에 서고, 속성 입력 칸이 노드 안에 있다. 순간의 점 · 노드의 나가는 점(시작 · 완료)에서 선이 이어진다.
// 조작: 점을 누르면 그 점에 이어질 노드를 고르는 메뉴, 점을 끌어 다른 노드에 놓으면 선 잇기(빈 곳에 놓으면 그 줄에 새 노드).
//   노드를 다른 줄로 끌면 대상이 바뀐다. 선 · 점 · 노드를 오른쪽으로 누르면 끊기 · 지우기. 빈 곳 끌기 · 휠 = 화면 옮기기, Ctrl/Cmd + 휠 = 확대 축소.
// 재생: 위의 재생 막대(재생 · 정지 · 되감기 · 배속 · 아무 시각으로 · 고른 노드부터). 시계만 움직이고 모습은 늘 TweenTrack.Evaluate(시각)이다.
//   노드의 테두리가 진행만큼 차오르고(지연 = 옅은 색, 진행 = 강조색), 바리게이트에서는 트리거의 테두리가 켜진 채 '넘기기'를 기다린다.
// 장면 에셋을 고치는 일은 SceneMonitorTween.cs의 TweenEdit이 한다.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GBible.EditorTools.UI;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace GBible.Dialogue
{
    // 연출 화면 하나를 그릴 때 창이 넘기는 것(없는 것은 그 조작이 없다).
    public sealed class TweenBoardOptions
    {
        public string picked = "";
        public float zoom = 1f;
        public Vector2 pan;
        public bool fill;
        // 노드 · 트리거를 눌렀다(빈 곳이면 빈 글자).
        public Action<string> pick;
        public Action<Vector2> panned;
        public Action<float, Vector2> zoomBy;
        // 선을 이었다: 나가는 노드 · 점 → 닿는 노드.
        public Action<string, string, string> link;
        // 노드를 더한다: 창 안의 자리 · 줄(null이면 종류가 정한다) · 이을 노드 · 점(없으면 빈 글자).
        public Action<Vector2, string, string, string> addAt;
        // 선 · 점을 오른쪽으로 눌렀다: 창 안의 자리 · 나가는 노드 · 점 · 닿는 노드(점이면 빈 글자).
        public Action<Vector2, string, string, string> cutAt;
        // 노드를 오른쪽으로 눌렀다.
        public Action<Vector2, string> nodeMenu;
        // 트리거 상자를 오른쪽 눌렀다(트리거 노드 ID).
        public Action<Vector2, string> triggerMenu;
        // 노드를 다른 줄에 놓았다.
        public Action<string, string> toLane;
        // 노드 안의 칸을 고쳤다.
        public Action<string, FieldInfo, object> set;
        // 갈림길에서 따라갈 길을 골랐다: 노드 · 점.
        public Action<string, string> follow;
        // 두 번 눌렀다: 여기서부터 재생.
        public Action<string> playFrom;
        // 트랙 보기: 줄을 '등장 ~ 퇴장' 구간으로 그리고, 왼쪽 이름은 지금 왼쪽 끝에 걸친 구간의 것만 띄운다(끄면 전의 그림 그대로).
        public bool tracks;
        // 줄을 접거나 편다(줄 이름).
        public Action<string> fold;
    }

    // 연출 화면의 요소가 무엇인지(userData).
    public sealed class TweenHit
    {
        public TweenCell cell;
        public int output = -1;
        public TweenMoment moment;
        public TweenTrigger trigger;
        public TweenOption option;
        // 줄의 접기 단추.
        public TweenLane lane;
    }

    public sealed class TweenBoardView
    {
        public VisualElement root;
        // 재생 위치를 보인다(테두리 강조 · 게이지 · 퍼센트). null을 주면 지운다.
        public Action<TweenPlayback> show;
    }

    // 테두리 게이지 하나.
    sealed class TweenRing
    {
        public VisualElement element;
        public TweenPhase phase = TweenPhase.Before;
        public float progress;

        public bool Set(TweenPhase next, float value)
        {
            if (next == phase && Mathf.Abs(value - progress) < 0.002f) return false;
            var changed = next != phase;
            phase = next;
            progress = value;
            element.MarkDirtyRepaint();
            return changed;
        }
    }

    // 열어 둔 연출 탭 하나의 상태(창을 다시 그려도 남는다).
    sealed class TweenSession
    {
        public string scope = "";
        public SceneGraphAsset scene;
        public string entry = EntryNode.DefaultId;
        public TweenBoard board;
        public TweenPlayback playback;
        // 고른 노드 · 트리거.
        public string picked = "";
        // 갈림길마다 따라가 보는 길(노드 → 점).
        public readonly Dictionary<string, string> follow = new Dictionary<string, string>();
        public bool preview = true;
        // 접어 둔 줄(트랙 보기).
        public readonly HashSet<string> folded = new HashSet<string>();
        // 앞 장면의 무대 이어받기: 이 장면의 지도 노드 · 이어받은 무대(없으면 null) · 그 무대의 대상 · 들어오는 앞 장면들 · 보는 길(앞 장면 노드) · 구멍.
        public SceneMapNode mapNode;
        public StageState carried;
        public List<string> carriedTargets = new List<string>();
        public List<SceneMapNode> sources = new List<SceneMapNode>();
        public string from = "";
        public List<string> gaps = new List<string>();
        public bool dirty;
        // 마지막 클릭이 한 일 — 상태 글에 보인다.
        public TweenClick clicked;
    }

    // 지금 그려진 연출 화면에서 재생하는 동안 고칠 것들.
    sealed class TweenPaneView
    {
        public TweenSession session;
        public TweenBoardView board;
        public Label time;
        public Label status;
        public Slider slider;
        public GsButton play;
        public VisualElement pass;
        public Action<TweenFrame> stage;
    }

    public sealed partial class SceneMonitorWindow
    {
        public const string TweenBoardClass = "sm-tween-board";
        public const string TweenNodeClass = "sm-tween-node";
        public const string TweenInputClass = "sm-tween-input";
        static readonly float[] TweenSpeeds = { 0.25f, 0.5f, 1f, 2f };

        public static string TweenCellName(string key) => "tween:" + key;
        public static string TweenPortName(string key, string label) => "tween:" + key + "/" + label;
        public static string TriggerKey(int index) => "T" + (index + 1);

        // ── 그리기(테스트가 돌려 보려고 밖에 열어 둔다) ─────────

        public static TweenBoardView RenderTweenBoard(TweenBoard board, TweenBoardOptions o = null)
        {
            o = o ?? new TweenBoardOptions();
            var zoom = Mathf.Max(0.05f, o.zoom);
            var pan = o.pan;
            var view = new TweenBoardView();

            var viewport = new VisualElement();
            viewport.AddToClassList(TweenBoardClass);
            viewport.style.overflow = Overflow.Hidden;
            viewport.style.backgroundColor = Gs.WithAlpha(Gs.Text, 0.02f);
            Outline(viewport, Gs.WithAlpha(Gs.Text, 0.08f), 8);
            if (o.fill)
            {
                viewport.style.flexGrow = 1;
                viewport.style.minHeight = 0;
            }
            else viewport.style.height = 420;
            view.root = viewport;

            var content = new VisualElement { pickingMode = PickingMode.Ignore };
            content.style.position = Position.Absolute;
            content.style.left = content.style.top = 0;
            content.style.transformOrigin = new TransformOrigin(Length.Percent(0), Length.Percent(0));
            content.style.scale = new Scale(new Vector3(zoom, zoom, 1));
            content.style.translate = new Translate(pan.x, pan.y);
            viewport.Add(content);

            // 왼쪽에 붙어 있는 줄 이름(가로로 옮겨도 그대로 보인다).
            var labels = new VisualElement { pickingMode = PickingMode.Ignore };
            labels.style.position = Position.Absolute;
            labels.style.left = labels.style.top = 0;
            labels.style.transformOrigin = new TransformOrigin(Length.Percent(0), Length.Percent(0));
            labels.style.scale = new Scale(new Vector3(zoom, zoom, 1));
            labels.style.translate = new Translate(0, pan.y);

            const float Spread = 3000;
            var origin = new Vector2(-Spread, -Spread);
            var layer = new VisualElement { pickingMode = PickingMode.Ignore };
            layer.style.position = Position.Absolute;
            layer.style.left = origin.x;
            layer.style.top = origin.y;
            layer.style.width = board.size.x + Spread * 2;
            layer.style.height = board.size.y + Spread * 2;
            content.Add(layer);

            // 조작의 상태(이 그림이 살아 있는 동안만).
            const int ModeNone = 0, ModeNode = 1, ModeWire = 2, ModePan = 3;
            var mode = ModeNone;
            var dragged = false;
            Vector2 downAt = default, wireEnd = default, wireFrom = default, nodeAt = default;
            TweenHit pressed = null;
            string aimed = null;
            TweenLane aimedLane = null;
            TweenWire hover = null;
            TweenSegment active = null;
            var boxes = new Dictionary<string, VisualElement>();
            var rings = new Dictionary<string, TweenRing>();
            var times = new Dictionary<string, Label>();
            var restText = new Dictionary<string, string>();
            var triggerRings = new Dictionary<TweenTrigger, TweenRing>();
            var waits = new Dictionary<TweenTrigger, Label>();
            var momentLabels = new Dictionary<TweenMoment, Label>();
            var sticky = new List<(TweenLane lane, VisualElement name)>();
            var lanesBottom = board.lanes.Count > 0 ? board.lanes[board.lanes.Count - 1].y + board.lanes[board.lanes.Count - 1].height : TweenBoard.LanesTop;

            layer.generateVisualContent += context =>
            {
                var painter = context.painter2D;
                painter.lineCap = LineCap.Round;
                painter.lineJoin = LineJoin.Round;
                // 트랙 보기: 대상이 무대에 있는 구간만 띠로 그린다(등장 노드에서 시작해 퇴장 노드에서 끝난다).
                if (o.tracks) PaintTracks(painter, board, origin, aimedLane, Spread);
                // 줄의 띠.
                for (int i = 0; !o.tracks && i < board.lanes.Count; i++)
                {
                    var lane = board.lanes[i];
                    var lit = lane == aimedLane;
                    if (i % 2 == 0 || lit)
                    {
                        painter.fillColor = lit ? Gs.WithAlpha(Gs.Accent, 0.1f) : Gs.WithAlpha(Gs.Text, 0.03f);
                        painter.BeginPath();
                        painter.MoveTo(new Vector2(0, lane.y) - origin);
                        painter.LineTo(new Vector2(board.size.x, lane.y) - origin);
                        painter.LineTo(new Vector2(board.size.x, lane.y + lane.height) - origin);
                        painter.LineTo(new Vector2(0, lane.y + lane.height) - origin);
                        painter.ClosePath();
                        painter.Fill();
                    }
                }
                // 순간의 세로 줄: 선이 이어진 데까지는 또렷하게, 그 아래는 옅게.
                foreach (var moment in board.moments)
                {
                    if (moment.loose) continue;
                    var lit = active != null && moment.segment == active;
                    painter.lineWidth = 1f;
                    painter.strokeColor = Gs.WithAlpha(Gs.Text, 0.1f);
                    painter.BeginPath();
                    painter.MoveTo(new Vector2(moment.dot.x, moment.railBottom) - origin);
                    painter.LineTo(new Vector2(moment.dot.x, lanesBottom) - origin);
                    painter.Stroke();
                    if (moment.railBottom <= moment.dot.y) continue;
                    painter.lineWidth = lit ? 2.5f : 1.75f;
                    painter.strokeColor = lit ? Gs.Accent : Gs.WithAlpha(Gs.Text, 0.55f);
                    painter.BeginPath();
                    painter.MoveTo(moment.dot - origin);
                    painter.LineTo(new Vector2(moment.dot.x, moment.railBottom) - origin);
                    painter.Stroke();
                }
                foreach (var wire in board.wires)
                {
                    var lit = wire == hover;
                    if (wire.echo)
                    {
                        DashedWire(painter, wire.a + new Vector2(DotRadius, 0) - origin, wire.b - new Vector2(DotRadius + 1, 0) - origin, Gs.WithAlpha(Gs.Accent, 0.7f), 1.5f);
                        continue;
                    }
                    var color = Gs.WithAlpha(Gs.Text, lit ? 0.95f : 0.55f);
                    var a = wire.stub ? wire.a : wire.a + new Vector2(wire.a.y <= TweenBoard.TriggerTop + TweenBoard.TriggerHeight ? 0 : DotRadius, 0);
                    Wire(painter, a - origin, wire.b - new Vector2(DotRadius + 1, 0) - origin, color, lit ? 2.5f : 1.75f, true);
                }
                if (mode == ModeWire && dragged)
                {
                    var target = aimed != null ? board.Cell(aimed) : null;
                    Wire(painter, wireFrom - origin, (target != null ? target.InPoint - new Vector2(DotRadius + 1, 0) : wireEnd) - origin, Gs.Accent, 2f, target != null);
                }
            };

            // 맨 윗줄: 트리거.
            for (int i = 0; i < board.triggers.Count; i++)
            {
                var trigger = board.triggers[i];
                var box = TriggerBox(board, trigger, i, o.picked == trigger.Id, momentLabels, out var wait);
                box.style.left = trigger.x;
                box.style.top = TweenBoard.TriggerTop;
                content.Add(box);
                boxes[trigger.Id] = box;
                waits[trigger] = wait;
                triggerRings[trigger] = Ring(box, 8);
            }
            foreach (var moment in board.moments.Where(m => m.loose))
            {
                var note = Gs.Label(moment.label);
                note.pickingMode = PickingMode.Ignore;
                note.style.position = Position.Absolute;
                note.style.left = moment.x + TweenBoard.RailPad;
                note.style.top = TweenBoard.TriggerTop + 22;
                note.style.fontSize = 12;
                note.style.color = Gs.WithAlpha(Gs.Text, 0.5f);
                content.Add(note);
            }

            // 트윈 노드.
            foreach (var cell in board.cells)
            {
                var box = cell.folded ? TweenChipBox(board, cell, o.picked == cell.Id, out var time) : TweenNodeBox(board, cell, o.picked == cell.Id, o.set, out time);
                box.style.left = cell.position.x;
                box.style.top = cell.position.y;
                content.Add(box);
                boxes[cell.Id] = box;
                times[cell.Id] = time;
                restText[cell.Id] = time.text;
                rings[cell.Id] = Ring(box, 8);
            }

            // 줄 이름(왼쪽에 붙는다).
            var gutter = new VisualElement { pickingMode = PickingMode.Ignore };
            gutter.style.position = Position.Absolute;
            gutter.style.left = 0;
            gutter.style.top = -Spread;
            gutter.style.width = TweenBoard.LabelWidth;
            gutter.style.height = board.size.y + Spread * 2;
            gutter.style.backgroundColor = Gs.Blend(Gs.Background, Gs.Text, 0.04f);
            gutter.style.borderRightWidth = 1;
            gutter.style.borderRightColor = Gs.WithAlpha(Gs.Text, 0.12f);
            labels.Add(gutter);
            var head = Faint("트리거");
            head.pickingMode = PickingMode.Ignore;
            head.style.position = Position.Absolute;
            head.style.left = 14;
            head.style.top = TweenBoard.TriggerTop + 24;
            labels.Add(head);
            foreach (var lane in board.lanes)
            {
                var name = Gs.Col();
                name.pickingMode = PickingMode.Ignore;
                name.style.position = Position.Absolute;
                var inner = lane.parent.Length > 0;
                // 트랙 보기: 접기 단추의 자리만큼 들인다. 접힌 줄은 이름 한 줄만.
                var indent = o.tracks ? 8 : 0;
                name.style.left = (inner ? 24 : 14) + indent;
                name.style.width = TweenBoard.LabelWidth - (inner ? 30 : 20) - indent;
                name.style.top = lane.folded ? lane.y + (lane.height - 16) / 2 : lane.y + TweenBoard.LanePad;
                var text = Gs.Label(inner ? "└ " + lane.name.Substring(lane.parent.Length + 1) : lane.name);
                text.pickingMode = PickingMode.Ignore;
                text.style.unityFontStyleAndWeight = FontStyle.Bold;
                text.style.fontSize = 12;
                text.style.overflow = Overflow.Hidden;
                text.style.textOverflow = TextOverflow.Ellipsis;
                text.style.whiteSpace = WhiteSpace.NoWrap;
                name.Add(text);
                var frameLane = board.lanes.Any(l => l.parent == lane.name) || board.cells.Any(c => c.lane == lane.name && (c.node is EnterPreset { what: EnterWhat.Cut }));
                var kind = Faint(lane.inherited ? "앞 장면에서" : lane.unentered && o.tracks ? "등장 없음" : lane.name == TweenLanes.Screen ? "화면 전체" : lane.name == TweenLanes.Sound ? "소리" : lane.name == TweenLanes.Speaker ? "지금 말하는 인물"
                    : inner ? "컷 안 일러" : frameLane ? "카툰 프레임" : "대상");
                kind.pickingMode = PickingMode.Ignore;
                if (!lane.folded) name.Add(kind);
                labels.Add(name);
                if (!o.tracks) continue;
                sticky.Add((lane, name));
                labels.Add(FoldButton(lane));
                // 구간의 머리에 붙는 이름(가로로 옮겨 구간이 왼쪽 끝에 걸치면 왼쪽 칸이 이 이름을 이어받는다).
                if (lane.always) continue;
                foreach (var span in lane.spans)
                {
                    // 처음부터 열린 구간(이어받은 대상)은 왼쪽 칸의 이름이 곧 머리다.
                    if (span.openStart) continue;
                    var tag = Gs.Label(inner ? lane.name.Substring(lane.parent.Length + 1) : lane.name);
                    tag.pickingMode = PickingMode.Ignore;
                    tag.style.position = Position.Absolute;
                    tag.style.left = span.x0 + 10;
                    tag.style.top = lane.y + 3;
                    tag.style.fontSize = 11;
                    tag.style.unityFontStyleAndWeight = FontStyle.Bold;
                    tag.style.color = Gs.WithAlpha(Gs.Text, 0.7f);
                    content.Add(tag);
                    tag.SendToBack();
                }
            }
            layer.SendToBack();
            viewport.Add(labels);

            // 왼쪽 이름: 지금 왼쪽 끝(이름 칸의 오른쪽 가장자리)에 걸친 구간이 있는 줄만 또렷하다. 구간 밖이면 감춘다(등장이 없는 줄은 옅게 둔다).
            void Names()
            {
                var edge = TweenBoard.LabelWidth - pan.x / zoom;
                foreach (var (lane, name) in sticky)
                {
                    var on = lane.always || lane.spans.Any(span => span.Covers(edge));
                    name.style.opacity = on ? 1f : lane.spans.Count == 0 ? 0.45f : 0f;
                }
            }
            Names();

            Vector2 Local(Vector2 world) => viewport.WorldToLocal(world);
            Vector2 Canvas(Vector2 world) => (Local(world) - pan) / zoom;
            TweenHit Hit(IEventHandler handler)
            {
                for (var element = handler as VisualElement; element != null && element != viewport; element = element.parent)
                    if (element.userData is TweenHit found)
                        return found;
                return null;
            }
            bool InInput(IEventHandler handler)
            {
                for (var element = handler as VisualElement; element != null && element != viewport; element = element.parent)
                    if (element.ClassListContains(TweenInputClass))
                        return true;
                return false;
            }
            string Under(Vector2 at, string skip)
            {
                for (int i = board.cells.Count - 1; i >= 0; i--)
                {
                    var cell = board.cells[i];
                    if (cell.Id == skip || cell.inPort.Length == 0) continue;
                    if (cell.Rect.Contains(at)) return cell.Id;
                }
                return null;
            }
            void Aim(string id)
            {
                if (id == aimed) return;
                if (aimed != null && boxes.TryGetValue(aimed, out var old)) NodeFrame(old, o.picked == aimed, false);
                aimed = id;
                if (aimed != null && boxes.TryGetValue(aimed, out var now)) NodeFrame(now, o.picked == aimed, true);
            }
            TweenWire Near(Vector2 at)
            {
                TweenWire best = null;
                var reach = 7f / zoom;
                foreach (var wire in board.wires)
                {
                    if (wire.echo) continue;
                    var distance = WireDistance(wire.a, wire.b - new Vector2(DotRadius + 1, 0), at);
                    if (distance >= reach) continue;
                    reach = distance;
                    best = wire;
                }
                return best;
            }
            void Reset()
            {
                Aim(null);
                aimedLane = null;
                mode = ModeNone;
                dragged = false;
                pressed = null;
                layer.MarkDirtyRepaint();
            }
            void Place()
            {
                content.style.translate = new Translate(pan.x, pan.y);
                labels.style.translate = new Translate(0, pan.y);
                Names();
            }

            viewport.RegisterCallback<PointerDownEvent>(e =>
            {
                if (mode != ModeNone || InInput(e.target)) return;
                var hit = Hit(e.target);
                downAt = e.position;
                dragged = false;
                if (hit?.lane != null)
                {
                    if (e.button == 0) o.fold?.Invoke(hit.lane.name);
                    e.StopPropagation();
                    return;
                }
                if (e.button == 1)
                {
                    if (hit?.cell != null && hit.output >= 0) o.cutAt?.Invoke(e.position, hit.cell.Id, hit.cell.outs[hit.output].port, "");
                    else if (hit?.moment != null) o.cutAt?.Invoke(e.position, hit.moment.trigger.Id, hit.moment.port, "");
                    else if (hit?.cell != null) o.nodeMenu?.Invoke(e.position, hit.cell.Id);
                    else if (hit?.trigger != null && hit.option == null) o.triggerMenu?.Invoke(e.position, hit.trigger.Id);
                    else if (hit == null && hover != null) o.cutAt?.Invoke(e.position, hover.fromNode, hover.fromPort, hover.toNode);
                    else if (hit == null)
                    {
                        // 줄의 빈 곳: 그 자리 위의 순간(트리거)에 이어서 놓는다 — 프리셋 노드 하나가 '그 트리거에 재생되는 연출'이다.
                        var spot = Canvas(e.position);
                        var above = board.MomentAt(spot.x);
                        o.addAt?.Invoke(e.position, board.LaneAt(spot.y)?.name, above != null ? above.trigger.Id : "", above != null ? above.port : "");
                    }
                    e.StopPropagation();
                    return;
                }
                if (e.button == 2 || (e.button == 0 && e.altKey)) mode = ModePan;
                else if (e.button != 0) return;
                else if (hit?.option != null)
                {
                    o.follow?.Invoke(hit.trigger.Id, hit.option.port);
                    e.StopPropagation();
                    return;
                }
                else if (hit != null && (hit.output >= 0 || hit.moment != null))
                {
                    mode = ModeWire;
                    pressed = hit;
                    wireFrom = hit.moment != null ? hit.moment.dot : hit.cell.OutPoint(hit.output) + new Vector2(DotRadius, 0);
                    wireEnd = Canvas(e.position);
                }
                else if (hit != null)
                {
                    if (e.clickCount == 2)
                    {
                        o.playFrom?.Invoke(hit.cell != null ? hit.cell.Id : hit.trigger.Id);
                        e.StopPropagation();
                        return;
                    }
                    mode = ModeNode;
                    pressed = hit;
                    if (hit.cell != null) nodeAt = hit.cell.position;
                }
                else mode = ModePan;
                viewport.CapturePointer(e.pointerId);
                e.StopPropagation();
            });

            viewport.RegisterCallback<PointerMoveEvent>(e =>
            {
                var at = Canvas(e.position);
                if (mode == ModeNone)
                {
                    var near = Hit(e.target) == null && !InInput(e.target) ? Near(at) : null;
                    if (near == hover) return;
                    hover = near;
                    layer.MarkDirtyRepaint();
                    return;
                }
                if (!dragged)
                {
                    if (((Vector2)e.position - downAt).magnitude < DragStartDistance) return;
                    dragged = true;
                    if (mode == ModeNode && pressed.cell != null && boxes.TryGetValue(pressed.cell.Id, out var lifted)) lifted.BringToFront();
                }
                if (mode == ModeNode)
                {
                    // 트윈 노드만 끈다(줄 옮기기). 트리거는 여기서 옮기지 않는다.
                    if (pressed.cell == null || !pressed.cell.movable || o.toLane == null) return;
                    var delta = ((Vector2)e.position - downAt) / zoom;
                    var box = boxes[pressed.cell.Id];
                    box.style.left = nodeAt.x + delta.x;
                    box.style.top = nodeAt.y + delta.y;
                    var lane = board.LaneAt(at.y);
                    aimedLane = lane != null && lane.name != pressed.cell.lane && lane.name != TweenLanes.Sound ? lane : null;
                    layer.MarkDirtyRepaint();
                }
                else if (mode == ModeWire)
                {
                    wireEnd = at;
                    Aim(Under(at, pressed.cell?.Id));
                    aimedLane = aimed == null ? board.LaneAt(at.y) : null;
                    layer.MarkDirtyRepaint();
                }
                else if (mode == ModePan)
                {
                    pan += (Vector2)e.deltaPosition;
                    Place();
                }
                e.StopPropagation();
            });

            viewport.RegisterCallback<PointerUpEvent>(e =>
            {
                if (mode == ModeNone) return;
                var was = mode;
                var moved = dragged;
                var hit = pressed;
                var target = aimed;
                var lane = aimedLane;
                var at = Canvas(e.position);
                var world = (Vector2)e.position;
                if (viewport.HasPointerCapture(e.pointerId)) viewport.ReleasePointer(e.pointerId);
                Reset();
                e.StopPropagation();
                switch (was)
                {
                    case ModeNode:
                        if (!moved) o.pick?.Invoke(hit.cell != null ? hit.cell.Id : hit.trigger.Id);
                        else if (hit.cell != null && boxes.TryGetValue(hit.cell.Id, out var box))
                        {
                            box.style.left = nodeAt.x;
                            box.style.top = nodeAt.y;
                            if (lane != null) o.toLane?.Invoke(hit.cell.Id, lane.name);
                        }
                        break;
                    case ModeWire:
                    {
                        var from = hit.moment != null ? hit.moment.trigger.Id : hit.cell.Id;
                        var port = hit.moment != null ? hit.moment.port : hit.cell.outs[hit.output].port;
                        // 누르기만 했다: 그 점에 이어질 노드를 고른다(노드의 점이면 그 노드의 줄에).
                        if (!moved) o.addAt?.Invoke(world, hit.cell?.lane, from, port);
                        else if (target != null) o.link?.Invoke(from, port, target);
                        else if (Under(at, null) == null) o.addAt?.Invoke(world, board.LaneAt(at.y)?.name, from, port);
                        break;
                    }
                    case ModePan:
                        if (!moved) o.pick?.Invoke("");
                        else o.panned?.Invoke(pan);
                        break;
                }
            });

            viewport.RegisterCallback<PointerCaptureOutEvent>(_ =>
            {
                if (mode == ModeNone) return;
                if (mode == ModeNode && dragged && pressed?.cell != null && boxes.TryGetValue(pressed.cell.Id, out var box))
                {
                    box.style.left = nodeAt.x;
                    box.style.top = nodeAt.y;
                }
                Reset();
            });

            viewport.RegisterCallback<WheelEvent>(e =>
            {
                if (e.ctrlKey || e.commandKey) o.zoomBy?.Invoke(e.delta.y < 0 ? 0.1f : -0.1f, Local(e.mousePosition));
                else
                {
                    pan -= new Vector2(e.delta.x, e.delta.y) * 14f;
                    Place();
                    o.panned?.Invoke(pan);
                }
                e.StopPropagation();
            }, TrickleDown.TrickleDown);

            // 재생 위치: 노드마다 테두리 게이지 + 퍼센트, 지금 트리거의 테두리.
            view.show = playback =>
            {
                var track = board.track;
                var resting = playback == null || (!playback.Playing && playback.Time <= 0f);
                var time = playback != null ? playback.Time : 0f;
                var reached = playback != null ? playback.Reached : int.MaxValue;
                foreach (var cell in board.cells)
                {
                    TweenClip clip = null;
                    if (!resting)
                        foreach (var candidate in track.ClipsOf(cell.node))
                            if (clip == null || candidate.Signaled <= time)
                                clip = candidate;
                    // 바리게이트 뒤의 토막은 시각이 같아도 아직 시작하지 않았다.
                    var phase = clip == null || clip.Segment.Index > reached ? TweenPhase.Before : clip.PhaseAt(time);
                    var progress = phase == TweenPhase.Delay ? (clip.Wait > 0f ? Mathf.Clamp01((time - clip.Signaled) / clip.Wait) : 1f) : phase == TweenPhase.Running ? clip.ProgressAt(time) : 0f;
                    var ring = rings[cell.Id];
                    var was = ring.phase;
                    if (ring.Set(phase, progress) || was != phase)
                        boxes[cell.Id].style.backgroundColor = phase == TweenPhase.Running ? Gs.Blend(Gs.Background, Gs.Accent, 0.2f) : NodeFill(o.picked == cell.Id);
                    var label = times[cell.Id];
                    var text = phase == TweenPhase.Running ? $"{Mathf.RoundToInt(progress * 100)}% · {restText[cell.Id]}" : phase == TweenPhase.Delay ? $"지연 {Mathf.RoundToInt(progress * 100)}% · {restText[cell.Id]}" : restText[cell.Id];
                    if (label.text != text) label.text = text;
                    // 쉬는 동안의 색: 무대에 없는 대상을 가리키면 경고 색.
                    label.style.color = phase == TweenPhase.Running || cell.missing.Count > 0 ? Gs.Accent : Gs.WithAlpha(Gs.Text, 0.5f);
                }
                var now = resting ? null : playback.Barrier ?? track.SegmentAt(time);
                var ended = !resting && playback.Barrier == null && playback.Ended;
                if (now != active)
                {
                    active = now;
                    layer.MarkDirtyRepaint();
                }
                foreach (var trigger in board.triggers)
                {
                    var ring = triggerRings[trigger];
                    var on = now != null && !ended && now.Trigger == trigger.node;
                    var waiting = on && playback.Barrier != null;
                    var last = trigger.moments.Count > 0 ? trigger.moments[trigger.moments.Count - 1].segment : null;
                    if (on) ring.Set(TweenPhase.Running, waiting ? 1f : now.Length > 0f ? Mathf.Clamp01((time - now.Start) / now.Length) : 1f);
                    else ring.Set(!resting && last != null && last.End <= time + 0.0001f ? TweenPhase.Done : TweenPhase.Before, 0f);
                    waits[trigger].style.display = waiting ? DisplayStyle.Flex : DisplayStyle.None;
                    foreach (var moment in trigger.moments)
                        if (momentLabels.TryGetValue(moment, out var label))
                            label.style.color = on && moment.segment == now ? Gs.Accent : Gs.WithAlpha(Gs.Text, moment.wired ? 0.8f : 0.5f);
                }
            };
            return view;
        }

        // 트랙 보기의 바탕: 줄 사이의 가는 금 + 구간의 띠(닫힌 끝은 둥글고 막대가 선다 · 열린 끝은 판 밖으로 이어진다).
        static void PaintTracks(Painter2D painter, TweenBoard board, Vector2 origin, TweenLane aimed, float spread)
        {
            const float Round = 7f;
            foreach (var lane in board.lanes)
            {
                var top = lane.y + 3;
                var bottom = lane.y + lane.height - 3;
                if (lane == aimed)
                {
                    painter.fillColor = Gs.WithAlpha(Gs.Accent, 0.1f);
                    Band(painter, new Vector2(0, lane.y) - origin, new Vector2(board.size.x, lane.y + lane.height) - origin, false, false, 0);
                }
                painter.lineWidth = 1f;
                painter.strokeColor = Gs.WithAlpha(Gs.Text, 0.05f);
                painter.BeginPath();
                painter.MoveTo(new Vector2(0, lane.y) - origin);
                painter.LineTo(new Vector2(board.size.x, lane.y) - origin);
                painter.Stroke();
                foreach (var span in lane.spans)
                {
                    var left = span.openStart ? -spread : span.x0;
                    var right = span.openEnd ? board.size.x + spread : span.x1;
                    painter.fillColor = Gs.WithAlpha(Gs.Text, lane.always ? 0.025f : 0.065f);
                    Band(painter, new Vector2(left, top) - origin, new Vector2(right, bottom) - origin, !span.openStart, !span.openEnd, Round);
                    if (lane.always) continue;
                    painter.lineWidth = 3f;
                    painter.strokeColor = Gs.WithAlpha(Gs.Text, 0.5f);
                    if (!span.openStart)
                    {
                        painter.BeginPath();
                        painter.MoveTo(new Vector2(left + 1.5f, top + Round) - origin);
                        painter.LineTo(new Vector2(left + 1.5f, bottom - Round) - origin);
                        painter.Stroke();
                    }
                    if (!span.openEnd)
                    {
                        painter.BeginPath();
                        painter.MoveTo(new Vector2(right - 1.5f, top + Round) - origin);
                        painter.LineTo(new Vector2(right - 1.5f, bottom - Round) - origin);
                        painter.Stroke();
                    }
                }
            }
        }

        static void Band(Painter2D painter, Vector2 min, Vector2 max, bool roundLeft, bool roundRight, float radius)
        {
            var l = roundLeft ? radius : 0f;
            var r = roundRight ? radius : 0f;
            painter.BeginPath();
            painter.MoveTo(new Vector2(min.x + l, min.y));
            painter.LineTo(new Vector2(max.x - r, min.y));
            if (r > 0f) painter.ArcTo(new Vector2(max.x, min.y), new Vector2(max.x, min.y + r), r);
            painter.LineTo(new Vector2(max.x, max.y - r));
            if (r > 0f) painter.ArcTo(new Vector2(max.x, max.y), new Vector2(max.x - r, max.y), r);
            painter.LineTo(new Vector2(min.x + l, max.y));
            if (l > 0f) painter.ArcTo(new Vector2(min.x, max.y), new Vector2(min.x, max.y - l), l);
            painter.LineTo(new Vector2(min.x, min.y + l));
            if (l > 0f) painter.ArcTo(new Vector2(min.x, min.y), new Vector2(min.x + l, min.y), l);
            painter.ClosePath();
            painter.Fill();
        }

        public static string TweenFoldName(string lane) => "tween-fold:" + lane;

        // 줄의 접기 단추(왼쪽 이름 칸): 펴져 있으면 아래, 접혀 있으면 오른쪽을 가리키는 세모.
        static VisualElement FoldButton(TweenLane lane)
        {
            var button = new VisualElement { name = TweenFoldName(lane.name) };
            button.userData = new TweenHit { lane = lane };
            button.style.position = Position.Absolute;
            button.style.left = 2;
            button.style.width = button.style.height = 18;
            button.style.top = lane.folded ? lane.y + (lane.height - 18) / 2 : lane.y + TweenBoard.LanePad - 1;
            button.tooltip = lane.folded ? "이 줄을 폅니다." : "이 줄을 접습니다 — 노드가 얇은 칩이 되고, 선은 그대로 보입니다.";
            var folded = lane.folded;
            var over = false;
            button.generateVisualContent += context =>
            {
                var painter = context.painter2D;
                painter.fillColor = Gs.WithAlpha(Gs.Text, over ? 0.95f : 0.55f);
                var c = new Vector2(9, 9);
                painter.BeginPath();
                if (folded)
                {
                    painter.MoveTo(c + new Vector2(-2.5f, -4.5f));
                    painter.LineTo(c + new Vector2(3.5f, 0));
                    painter.LineTo(c + new Vector2(-2.5f, 4.5f));
                }
                else
                {
                    painter.MoveTo(c + new Vector2(-4.5f, -2.5f));
                    painter.LineTo(c + new Vector2(4.5f, -2.5f));
                    painter.LineTo(c + new Vector2(0, 3.5f));
                }
                painter.ClosePath();
                painter.Fill();
            };
            button.RegisterCallback<MouseEnterEvent>(_ =>
            {
                over = true;
                button.MarkDirtyRepaint();
            });
            button.RegisterCallback<MouseLeaveEvent>(_ =>
            {
                over = false;
                button.MarkDirtyRepaint();
            });
            return button;
        }

        // 접힌 줄의 노드: 이름 · 시각만 있는 얇은 칩. 점은 양 끝에 하나씩이고(이어져 있으면 채워진다), 선은 그 점에 닿는다. 잇기 · 값 고치기는 줄을 펴서 한다.
        static VisualElement TweenChipBox(TweenBoard board, TweenCell cell, bool selected, out Label time)
        {
            var box = new VisualElement { name = TweenCellName(cell.key) };
            box.AddToClassList(TweenNodeClass);
            box.userData = new TweenHit { cell = cell };
            box.style.position = Position.Absolute;
            box.style.width = TweenBoard.NodeWidth;
            box.style.height = TweenBoard.ChipHeight;
            box.style.borderTopLeftRadius = box.style.borderTopRightRadius = box.style.borderBottomLeftRadius = box.style.borderBottomRightRadius = 6;
            NodeFrame(box, selected, false);
            box.style.backgroundColor = NodeFill(selected);
            box.tooltip = "접힌 줄의 노드 — 누르면 고르고, 두 번 누르면 여기서부터 재생합니다. 값과 선은 줄을 펴서 고칩니다.";
            var top = box.style.borderTopWidth.value;
            var left = box.style.borderLeftWidth.value;

            var kind = Gs.Label(cell.kind);
            kind.pickingMode = PickingMode.Ignore;
            kind.style.position = Position.Absolute;
            kind.style.left = 14 - left;
            kind.style.top = (TweenBoard.ChipHeight - 16) / 2 - top;
            kind.style.unityFontStyleAndWeight = FontStyle.Bold;
            kind.style.fontSize = 12;
            box.Add(kind);

            var clip = board.track.ClipsOf(cell.node).FirstOrDefault();
            time = Gs.Label(clip == null ? "이어지지 않음" : clip.Duration > 0f ? $"{Seconds(clip.Start)} ~ {Seconds(clip.End)}초" : $"{Seconds(clip.Start)}초에");
            time.pickingMode = PickingMode.Ignore;
            time.style.position = Position.Absolute;
            time.style.left = 76;
            time.style.right = 14;
            time.style.top = (TweenBoard.ChipHeight - 14) / 2 - top;
            time.style.fontSize = 10;
            time.style.unityTextAlign = TextAnchor.MiddleRight;
            time.style.overflow = Overflow.Hidden;
            time.style.whiteSpace = WhiteSpace.NoWrap;
            time.style.color = Gs.WithAlpha(Gs.Text, 0.5f);
            box.Add(time);

            if (cell.inPort.Length > 0)
            {
                var dot = CanvasDot(cell.entered, false);
                dot.pickingMode = PickingMode.Ignore;
                dot.style.left = -DotHit / 2 - left;
                dot.style.top = TweenBoard.ChipHeight / 2 - DotHit / 2 - top;
                box.Add(dot);
            }
            if (cell.outs.Count > 0)
            {
                var dot = CanvasDot(cell.outs.Any(o => o.wired), false);
                dot.pickingMode = PickingMode.Ignore;
                dot.style.left = TweenBoard.NodeWidth - DotHit / 2 - left;
                dot.style.top = TweenBoard.ChipHeight / 2 - DotHit / 2 - top;
                box.Add(dot);
            }
            return box;
        }

        // 이름으로 닿는 선(이벤트): 끊어진 점선.
        static void DashedWire(Painter2D painter, Vector2 a, Vector2 b, Color color, float width)
        {
            var reach = Mathf.Max(40f, Mathf.Abs(b.x - a.x) * 0.5f);
            var c1 = a + new Vector2(reach, 0);
            var c2 = b - new Vector2(reach, 0);
            painter.strokeColor = color;
            painter.lineWidth = width;
            const int Steps = 36;
            var last = a;
            for (int i = 1; i <= Steps; i++)
            {
                var t = i / (float)Steps;
                var u = 1 - t;
                var point = u * u * u * a + 3 * u * u * t * c1 + 3 * u * t * t * c2 + t * t * t * b;
                if (i % 2 == 1)
                {
                    painter.BeginPath();
                    painter.MoveTo(last);
                    painter.LineTo(point);
                    painter.Stroke();
                }
                last = point;
            }
        }

        static Color NodeFill(bool selected) => Gs.Blend(Gs.Background, Gs.Text, selected ? 0.16f : 0.07f);

        static void NodeFrame(VisualElement box, bool selected, bool aimed)
        {
            var width = aimed || selected ? 2 : 1;
            box.style.borderTopWidth = box.style.borderBottomWidth = box.style.borderRightWidth = box.style.borderLeftWidth = width;
            box.style.borderTopColor = box.style.borderBottomColor = box.style.borderRightColor = box.style.borderLeftColor = aimed ? Gs.Accent : Gs.WithAlpha(Gs.Text, selected ? 0.9f : 0.22f);
        }

        // 테두리 게이지: 지연 = 옅은 색이 차오른다, 진행 = 강조색이 차오른다, 끝남 = 옅은 강조색 테두리.
        static TweenRing Ring(VisualElement box, float radius)
        {
            var ring = new TweenRing();
            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            element.style.position = Position.Absolute;
            element.style.left = element.style.top = element.style.right = element.style.bottom = -3;
            element.generateVisualContent += context =>
            {
                if (ring.phase == TweenPhase.Before) return;
                var size = element.contentRect.size;
                if (float.IsNaN(size.x) || size.x < 8 || size.y < 8) return;
                var rect = new Rect(1.5f, 1.5f, size.x - 3, size.y - 3);
                var painter = context.painter2D;
                painter.lineCap = LineCap.Round;
                painter.lineJoin = LineJoin.Round;
                switch (ring.phase)
                {
                    case TweenPhase.Delay:
                        StrokeRing(painter, rect, radius, 1f, Gs.WithAlpha(Gs.Text, 0.2f), 2f);
                        StrokeRing(painter, rect, radius, ring.progress, Gs.WithAlpha(Gs.Text, 0.8f), 2f);
                        break;
                    case TweenPhase.Running:
                        StrokeRing(painter, rect, radius, 1f, Gs.WithAlpha(Gs.Accent, 0.3f), 3f);
                        StrokeRing(painter, rect, radius, ring.progress, Gs.Accent, 3f);
                        break;
                    case TweenPhase.Done:
                        StrokeRing(painter, rect, radius, 1f, Gs.WithAlpha(Gs.Accent, 0.45f), 1.5f);
                        break;
                }
            };
            box.Add(element);
            ring.element = element;
            return ring;
        }

        static readonly List<Vector2> RingPoints = new List<Vector2>();

        // 둥근 네모의 둘레를 왼쪽 위에서 시계 방향으로 fraction만큼 긋는다.
        static void StrokeRing(Painter2D painter, Rect rect, float radius, float fraction, Color color, float width)
        {
            fraction = Mathf.Clamp01(fraction);
            if (fraction <= 0f) return;
            var r = Mathf.Min(radius + 2, Mathf.Min(rect.width, rect.height) / 2);
            var points = RingPoints;
            points.Clear();
            points.Add(new Vector2(rect.xMin + r, rect.yMin));
            RingArc(points, new Vector2(rect.xMax - r, rect.yMin + r), r, -90f);
            RingArc(points, new Vector2(rect.xMax - r, rect.yMax - r), r, 0f);
            RingArc(points, new Vector2(rect.xMin + r, rect.yMax - r), r, 90f);
            RingArc(points, new Vector2(rect.xMin + r, rect.yMin + r), r, 180f);
            points.Add(points[0]);
            var total = 0f;
            for (int i = 1; i < points.Count; i++) total += (points[i] - points[i - 1]).magnitude;
            var left = total * fraction;
            painter.strokeColor = color;
            painter.lineWidth = width;
            painter.BeginPath();
            painter.MoveTo(points[0]);
            for (int i = 1; i < points.Count; i++)
            {
                var step = (points[i] - points[i - 1]).magnitude;
                if (step >= left && fraction < 1f)
                {
                    if (step > 0.0001f) painter.LineTo(Vector2.Lerp(points[i - 1], points[i], left / step));
                    break;
                }
                painter.LineTo(points[i]);
                left -= step;
            }
            painter.Stroke();
        }

        static void RingArc(List<Vector2> points, Vector2 center, float radius, float from)
        {
            const int Steps = 6;
            for (int i = 0; i <= Steps; i++)
            {
                var angle = (from + 90f * i / Steps) * Mathf.Deg2Rad;
                points.Add(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
            }
        }

        // 맨 윗줄의 칸. 순간이 있는 것이 트리거고, 오른쪽 테두리가 굵은 것은 플레이어를 기다린다(바리게이트).
        static VisualElement TriggerBox(TweenBoard board, TweenTrigger trigger, int index, bool selected, Dictionary<TweenMoment, Label> momentLabels, out Label wait)
        {
            var plain = trigger.moments.Count == 0;
            var box = new VisualElement { name = TweenCellName(TriggerKey(index)) };
            box.userData = new TweenHit { trigger = trigger };
            box.style.position = Position.Absolute;
            box.style.width = trigger.width;
            box.style.height = TweenBoard.TriggerHeight;
            box.style.borderTopLeftRadius = box.style.borderTopRightRadius = box.style.borderBottomLeftRadius = box.style.borderBottomRightRadius = 8;
            NodeFrame(box, selected, false);
            if (trigger.barricade)
            {
                box.style.borderRightWidth = 5;
                box.style.borderRightColor = Gs.WithAlpha(Gs.Text, selected ? 0.9f : 0.6f);
            }
            box.style.backgroundColor = plain ? Gs.Blend(Gs.Background, Gs.Text, 0.03f) : Gs.Blend(Gs.Background, Gs.Text, selected ? 0.16f : 0.1f);
            box.tooltip = plain ? "흐름 노드 — 여기서는 트윈이 시작하지 않습니다."
                : (trigger.barricade ? "트리거(바리게이트) — 플레이어가 넘겨야 다음으로 갑니다. " : "트리거 — 기다리지 않고 지나갑니다. ")
                  + "아래의 점을 누르면 그 순간에 시작하는 트윈을 더합니다. 두 번 누르면 여기서부터 재생합니다.";
            var top = box.style.borderTopWidth.value;
            var left = box.style.borderLeftWidth.value;

            var kind = Gs.Label(trigger.kind + (trigger.barricade ? " · 넘겨야 진행" : ""));
            kind.pickingMode = PickingMode.Ignore;
            kind.style.position = Position.Absolute;
            kind.style.left = 12 - left;
            kind.style.top = 6 - top;
            kind.style.fontSize = 11;
            kind.style.color = Gs.WithAlpha(Gs.Text, 0.5f);
            box.Add(kind);

            wait = Gs.Label("기다리는 중 — 넘기기");
            wait.pickingMode = PickingMode.Ignore;
            wait.style.position = Position.Absolute;
            wait.style.right = 12;
            wait.style.top = 6 - top;
            wait.style.fontSize = 11;
            wait.style.color = Gs.Accent;
            wait.style.display = DisplayStyle.None;
            box.Add(wait);

            if (trigger.options.Count > 0)
            {
                // 갈림길: 길마다 칩 — 누르면 그 길을 따라가 본다.
                var row = Gs.Row();
                row.style.position = Position.Absolute;
                row.style.left = 12 - left;
                row.style.right = 12;
                row.style.top = 23 - top;
                row.style.height = 20;
                row.style.overflow = Overflow.Hidden;
                foreach (var option in trigger.options)
                {
                    var chip = Gs.Label((option.followed ? "▶ " : "") + (string.IsNullOrEmpty(option.label) ? "길" : option.label));
                    chip.userData = new TweenHit { trigger = trigger, option = option };
                    chip.style.fontSize = 11;
                    chip.style.marginRight = 4;
                    chip.style.paddingLeft = chip.style.paddingRight = 7;
                    chip.style.paddingTop = chip.style.paddingBottom = 1;
                    chip.style.whiteSpace = WhiteSpace.NoWrap;
                    chip.style.color = option.followed ? Gs.Accent : Gs.WithAlpha(Gs.Text, option.wired ? 0.8f : 0.4f);
                    Outline(chip, option.followed ? Gs.Accent : Gs.WithAlpha(Gs.Text, 0.25f), 9);
                    chip.tooltip = option.wired ? "이 길을 따라가 봅니다(보이는 트리거와 재생이 이 길로 바뀝니다)." : "선이 이어지지 않은 길입니다.";
                    row.Add(chip);
                }
                box.Add(row);
            }
            else
            {
                var name = Gs.Label(trigger.name);
                name.pickingMode = PickingMode.Ignore;
                name.style.position = Position.Absolute;
                name.style.left = 12 - left;
                name.style.right = 12;
                name.style.top = 23 - top;
                name.style.unityFontStyleAndWeight = FontStyle.Bold;
                name.style.overflow = Overflow.Hidden;
                name.style.textOverflow = TextOverflow.Ellipsis;
                name.style.whiteSpace = WhiteSpace.NoWrap;
                if (plain) name.style.color = Gs.WithAlpha(Gs.Text, 0.6f);
                box.Add(name);
            }

            foreach (var moment in trigger.moments)
            {
                var at = moment.x - trigger.x + TweenBoard.RailInset;
                var label = Gs.Label(moment.label);
                label.pickingMode = PickingMode.Ignore;
                label.style.position = Position.Absolute;
                label.style.left = at + 12 - left;
                label.style.top = TweenBoard.TriggerHeight - 22 - top;
                label.style.fontSize = 11;
                label.style.whiteSpace = WhiteSpace.NoWrap;
                label.style.color = Gs.WithAlpha(Gs.Text, moment.wired ? 0.8f : 0.5f);
                box.Add(label);
                momentLabels[moment] = label;

                var dot = CanvasDot(moment.wired, false);
                dot.name = TweenPortName(TriggerKey(index), moment.label);
                dot.AddToClassList(FlowPortClass);
                dot.userData = new TweenHit { trigger = trigger, moment = moment };
                dot.style.left = at - DotHit / 2 - left;
                dot.style.top = TweenBoard.TriggerHeight - DotHit / 2 - top;
                dot.tooltip = $"'{moment.label}' — 누르면 이 순간에 시작하는 트윈을 더합니다. 끌어서 노드에 놓으면 선이 이어집니다. 오른쪽 누름 = 선 끊기.";
                var core = dot[0];
                dot.RegisterCallback<MouseEnterEvent>(_ => core.style.borderTopColor = core.style.borderBottomColor = core.style.borderLeftColor = core.style.borderRightColor = Gs.Accent);
                dot.RegisterCallback<MouseLeaveEvent>(_ => core.style.borderTopColor = core.style.borderBottomColor = core.style.borderLeftColor = core.style.borderRightColor = Gs.WithAlpha(Gs.Text, 0.85f));
                box.Add(dot);
            }
            return box;
        }

        static string Seconds(float value) => value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

        // 트윈 노드 한 칸: 머리(종류 · 시각) + 나가는 점 + 속성 입력 칸.
        static VisualElement TweenNodeBox(TweenBoard board, TweenCell cell, bool selected, Action<string, FieldInfo, object> set, out Label time)
        {
            var box = new VisualElement { name = TweenCellName(cell.key) };
            box.AddToClassList(TweenNodeClass);
            box.userData = new TweenHit { cell = cell };
            box.style.position = Position.Absolute;
            box.style.width = TweenBoard.NodeWidth;
            box.style.height = cell.height;
            box.style.borderTopLeftRadius = box.style.borderTopRightRadius = box.style.borderBottomLeftRadius = box.style.borderBottomRightRadius = 8;
            NodeFrame(box, selected, false);
            box.style.backgroundColor = NodeFill(selected);
            box.tooltip = "트윈 노드 — 누르면 고르고, 두 번 누르면 여기서부터 재생합니다. 다른 줄로 끌면 대상이 바뀝니다. 오른쪽 점을 누르거나 끌어 다음 노드를 잇습니다.";
            var top = box.style.borderTopWidth.value;
            var left = box.style.borderLeftWidth.value;

            var kind = Gs.Label(cell.kind);
            kind.pickingMode = PickingMode.Ignore;
            kind.style.position = Position.Absolute;
            kind.style.left = 14 - left;
            kind.style.top = 5 - top;
            kind.style.unityFontStyleAndWeight = FontStyle.Bold;
            kind.style.fontSize = 13;
            box.Add(kind);

            // 둘째 줄: 이 노드가 도는 시각(트랙 처음부터) — 재생 중에는 앞에 퍼센트가 붙는다.
            var clip = board.track.ClipsOf(cell.node).FirstOrDefault();
            var when = clip == null ? "이어지지 않음" : clip.Duration > 0f ? $"{Seconds(clip.Start)} ~ {Seconds(clip.End)}초" : $"{Seconds(clip.Start)}초에";
            // 넘길 수 없는 트윈: 이것이 도는 동안은 클릭을 받지 않는다.
            if (cell.node is EffectNode locked && locked.blockInput && locked.HasDuration) when += " · 넘길 수 없음";
            // 무대에 없는 대상을 가리키는 칸: 시각 줄에 경고를 적고 색을 바꾼다.
            var missing = cell.missing.Count > 0;
            if (missing) when = "무대에 없음 · " + string.Join(" · ", cell.missing.Select(m => m.Substring(m.IndexOf('→') + 2)));
            time = Gs.Label(when);
            if (missing) time.tooltip = "이 노드가 시작할 때 그 대상은 무대에 없습니다(등장 전이거나 퇴장한 뒤). 대상을 바꾸거나 노드를 옮기세요.";
            time.pickingMode = PickingMode.Ignore;
            time.style.position = Position.Absolute;
            time.style.left = 14 - left;
            time.style.right = 58;
            time.style.top = 25 - top;
            time.style.fontSize = 11;
            time.style.overflow = Overflow.Hidden;
            time.style.whiteSpace = WhiteSpace.NoWrap;
            time.style.color = missing ? Gs.Accent : Gs.WithAlpha(Gs.Text, 0.5f);
            box.Add(time);

            if (cell.inPort.Length > 0)
            {
                var dot = CanvasDot(cell.entered, false);
                dot.pickingMode = PickingMode.Ignore;
                dot.style.left = -DotHit / 2 - left;
                dot.style.top = TweenBoard.PortTop - DotHit / 2 - top;
                box.Add(dot);
            }
            for (int i = 0; i < cell.outs.Count; i++)
            {
                var o = cell.outs[i];
                var text = Gs.Label(o.label);
                text.pickingMode = PickingMode.Ignore;
                text.style.position = Position.Absolute;
                text.style.right = 14;
                text.style.width = 70;
                text.style.top = o.y - 9 - top;
                text.style.height = 18;
                text.style.unityTextAlign = TextAnchor.MiddleRight;
                text.style.fontSize = 11;
                text.style.color = Gs.WithAlpha(Gs.Text, o.wired ? 0.8f : 0.5f);
                box.Add(text);

                var dot = CanvasDot(o.wired, false);
                dot.name = TweenPortName(cell.key, o.label);
                dot.AddToClassList(FlowPortClass);
                dot.userData = new TweenHit { cell = cell, output = i };
                dot.style.left = TweenBoard.NodeWidth - DotHit / 2 - left;
                dot.style.top = o.y - DotHit / 2 - top;
                dot.tooltip = $"'{o.label}' — 누르면 이때 이어질 노드를 더합니다. 끌어서 다른 노드에 놓으면 선이 이어집니다. 오른쪽 누름 = 선 끊기.";
                var core = dot[0];
                dot.RegisterCallback<MouseEnterEvent>(_ => core.style.borderTopColor = core.style.borderBottomColor = core.style.borderLeftColor = core.style.borderRightColor = Gs.Accent);
                dot.RegisterCallback<MouseLeaveEvent>(_ => core.style.borderTopColor = core.style.borderBottomColor = core.style.borderLeftColor = core.style.borderRightColor = Gs.WithAlpha(Gs.Text, 0.85f));
                box.Add(dot);
            }

            if (cell.inputs.Count > 0)
            {
                var inputs = Gs.Col();
                inputs.AddToClassList(TweenInputClass);
                inputs.style.position = Position.Absolute;
                inputs.style.left = 12 - left;
                inputs.style.right = 12;
                inputs.style.top = cell.height - cell.inputs.Count * TweenBoard.InputHeight - 8 - top;
                foreach (var input in cell.inputs) inputs.Add(TweenInputRow(cell, input, set));
                box.Add(inputs);
            }
            return box;
        }

        // 노드 안의 입력 칸 한 줄(이름 + 값). 숫자 · 글은 Enter나 칸을 떠날 때 적힌다.
        static readonly List<(string value, string label)> ChoiceScratch = new List<(string, string)>();
        // 값 단추에서 '직접'을 고른 칸(노드 ID/칸 이름 — 값이 정해 둔 값과 같아도 숫자 칸을 열어 둔다).
        static readonly HashSet<string> StepDirect = new HashSet<string>();
        // 이번에 연 장면들이 쓰고 있는 그림(그림 칸 옆의 ▾ 목록).
        static readonly HashSet<Sprite> UsedSprites = new HashSet<Sprite>();

        static void CollectSprites(NodeGraph graph)
        {
            if (graph == null) return;
            foreach (var node in graph.nodes)
            {
                if (node == null) continue;
                foreach (var field in node.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
                    if (field.FieldType == typeof(Sprite) && field.GetValue(node) is Sprite sprite && sprite != null)
                        UsedSprites.Add(sprite);
            }
        }

        // 줄(대상 ID) 칸 옆에 캐릭터 고르기 단추: 고르면 칸에 그 ID가 들어가 칸의 행동(줄 옮기기 · 줄 더하기)이 돈다. 캐릭터가 없으면 칸만.
        static VisualElement WithCharacterPick(TitledField field)
        {
            var row = Gs.Row();
            row.style.width = ValueWidth;
            row.style.marginTop = 6;
            row.style.alignItems = Align.Center;
            field.style.flexGrow = 1;
            field.style.flexShrink = 1;
            row.Add(field);
            if (!StoryFieldChoices.TryList(StoryChoices.Actor, null, ChoiceScratch)) return row;
            var pick = new GsButton("캐릭터 ▾", () =>
            {
                var menu = new GenericMenu();
                if (StoryFieldChoices.TryList(StoryChoices.Actor, null, ChoiceScratch))
                    foreach (var (value, label) in ChoiceScratch)
                    {
                        var id = value;
                        menu.AddItem(new GUIContent(label), field.Input.value == id, () => field.Input.value = id);
                    }
                menu.ShowAsContext();
            });
            pick.name = "pick-character";
            pick.tooltip = "DB › 캐릭터에서 고릅니다(인물 ID = 캐릭터 ID).";
            pick.style.marginLeft = 6;
            pick.style.flexShrink = 0;
            row.Add(pick);
            return row;
        }

        // 고르는 칸의 목록(없으면 null — 글 칸으로). 비움('' — 표정이면 기본 표정)을 맨 앞에, 목록에 없는 지금 값을 맨 뒤에 둔다.
        static (List<string> values, Dictionary<string, string> labels)? ChoicesOf(TweenCell cell, TweenInput input, string current)
        {
            if (string.IsNullOrEmpty(input.choices)) return null;
            if (input.choices == StoryChoices.OnStage)
            {
                // 대상: 그 노드가 시작할 때 무대에 있는 것 먼저, 그 밖의 줄은 표시를 붙여 뒤에. 비우면 지금 화자.
                var ids = new List<string> { "" };
                var names = new Dictionary<string, string>(StringComparer.Ordinal) { [""] = "(화자)" };
                foreach (var id in cell.onStage)
                {
                    if (names.ContainsKey(id)) continue;
                    ids.Add(id);
                    names[id] = id;
                }
                foreach (var id in cell.offStage)
                {
                    if (names.ContainsKey(id)) continue;
                    ids.Add(id);
                    names[id] = id + " (지금 무대에 없음)";
                }
                if (!names.ContainsKey(current))
                {
                    ids.Add(current);
                    names[current] = current + " (줄 없음)";
                }
                return (ids, names);
            }
            var owner = input.choices == StoryChoices.Expression ? StoryFieldChoices.OwnerOf(cell.node, cell.lane) : null;
            if (input.choices == StoryChoices.Expression && owner == null) return null;
            if (!StoryFieldChoices.TryList(input.choices, owner, ChoiceScratch)) return null;
            var values = new List<string> { "" };
            var labels = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [""] = input.choices == StoryChoices.Expression ? "(기본 표정)" : "(비움)",
            };
            foreach (var (value, label) in ChoiceScratch)
            {
                if (labels.ContainsKey(value)) continue;
                values.Add(value);
                labels[value] = label;
            }
            if (!labels.ContainsKey(current))
            {
                values.Add(current);
                labels[current] = current + " (목록에 없음)";
            }
            return (values, labels);
        }

        // 칸 이름의 폭('트윈 지속시간'이 잘리지 않는 폭)과 딸린 칸을 들이는 폭.
        const float TweenInputLabelWidth = 72;
        const float TweenInputIndent = 10;

        static VisualElement TweenInputRow(TweenCell cell, TweenInput input, Action<string, FieldInfo, object> set)
        {
            var row = Gs.Row();
            row.style.alignItems = Align.Center;
            row.style.height = TweenBoard.InputHeight;
            var name = Gs.Label(input.label);
            name.style.width = TweenInputLabelWidth;
            name.style.flexShrink = 0;
            name.style.fontSize = 11;
            name.style.color = Gs.WithAlpha(Gs.Text, input.depth > 0 ? 0.42f : 0.55f);
            if (input.depth > 0)
            {
                // 딸린 칸: 부모 칸 아래로 들이고 왼쪽에 가는 줄 하나 — 이어진 딸린 칸끼리는 줄이 이어져 한 가지로 보인다. 상자로 감싸지 않는다.
                row.style.marginLeft = 3 + (input.depth - 1) * TweenInputIndent;
                row.style.paddingLeft = TweenInputIndent - 4;
                row.style.borderLeftWidth = 1;
                row.style.borderLeftColor = Gs.WithAlpha(Gs.Text, 0.16f);
            }
            name.style.overflow = Overflow.Hidden;
            name.style.whiteSpace = WhiteSpace.NoWrap;
            row.Add(name);

            var id = cell.Id;
            var field = input.field;
            var type = field.FieldType;
            var value = field.GetValue(cell.node);
            void Commit(object next) => set?.Invoke(id, field, next);
            VisualElement control;
            if (type == typeof(float) && input.steps != null)
            {
                // 값 단추: 정해 둔 값의 이름으로 고르고, '직접'일 때만 숫자 칸이 열린다.
                const string direct = "직접";
                var steps = input.steps;
                var now = (float)value;
                var key = id + "/" + field.Name;
                var match = steps.FindIndex(step => Mathf.Abs(step.value - now) <= 0.0001f);
                var open = match < 0 || StepDirect.Contains(key);
                var names = steps.Select(step => step.name).ToList();
                names.Add(direct);
                var both = Gs.Row();
                both.style.alignItems = Align.Center;
                var pick = new PopupField<string>(names, open ? direct : steps[match].name);
                pick.name = "step-pick";
                pick.style.flexGrow = 1;
                pick.style.flexShrink = 1;
                pick.style.flexBasis = 0;
                pick.style.marginLeft = pick.style.marginRight = 0;
                var number = new FloatField { value = now, isDelayed = true };
                number.style.width = 52;
                number.style.flexShrink = 0;
                number.style.marginLeft = 4;
                number.style.marginRight = 0;
                number.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
                number.RegisterValueChangedCallback(e => Commit(e.newValue));
                pick.RegisterValueChangedCallback(e =>
                {
                    if (e.newValue == direct)
                    {
                        StepDirect.Add(key);
                        number.style.display = DisplayStyle.Flex;
                        return;
                    }
                    StepDirect.Remove(key);
                    var chosen = steps.FindIndex(step => step.name == e.newValue);
                    if (chosen >= 0) Commit(steps[chosen].value);
                });
                both.Add(pick);
                both.Add(number);
                control = both;
            }
            else if (type == typeof(float))
            {
                var box = new FloatField { value = (float)value, isDelayed = true };
                box.RegisterValueChangedCallback(e => Commit(e.newValue));
                control = box;
            }
            else if (type == typeof(int))
            {
                var box = new IntegerField { value = (int)value, isDelayed = true };
                box.RegisterValueChangedCallback(e => Commit(e.newValue));
                control = box;
            }
            else if (type == typeof(bool))
            {
                var box = new Toggle { value = (bool)value != input.invert };
                box.RegisterValueChangedCallback(e => Commit(e.newValue != input.invert));
                control = box;
            }
            else if (type == typeof(string) && ChoicesOf(cell, input, value as string ?? "") is { } choices)
            {
                // 고르는 칸(인물 · 표정): 목록 + 지금 값(목록에 없어도) + 비움.
                var labels = choices.labels;
                var box = new PopupField<string>(choices.values, value as string ?? "", v => labels.TryGetValue(v ?? "", out var l) ? l : v, v => labels.TryGetValue(v ?? "", out var l) ? l : v);
                box.RegisterValueChangedCallback(e => Commit(e.newValue));
                control = box;
            }
            else if (type == typeof(string))
            {
                var box = new TextField { value = value as string ?? "", isDelayed = true };
                box.RegisterValueChangedCallback(e => Commit(e.newValue));
                control = box;
            }
            else if (StoryEnums.HasExtra(type))
            {
                // 열린 목록(프로젝트가 값을 더한 enum): 기본 값 + 더한 값을 이름으로 고른다.
                var entries = StoryEnums.All(type);
                var values = entries.Select(e => e.Value).ToList();
                var current = Convert.ToInt32(value);
                if (!values.Contains(current)) values.Add(current);
                var box = new PopupField<int>(values, current, v => StoryEnums.NameOf(type, v), v => StoryEnums.NameOf(type, v));
                box.RegisterValueChangedCallback(e => Commit(Enum.ToObject(type, e.newValue)));
                box.userData = type;
                control = box;
            }
            else if (type.IsEnum && type.IsDefined(typeof(FlagsAttribute), false))
            {
                // 여러 개를 켜는 칸(연출 프리셋의 부가 효과): 누르면 목록이 뜨고 원하는 만큼 켠다. 켠 것의 이름이 칸에 적힌다.
                control = new FlagsPick((Enum)value, next => Commit(next));
            }
            else if (type.IsEnum)
            {
                var box = new EnumField((Enum)value);
                box.RegisterValueChangedCallback(e => Commit(e.newValue));
                control = box;
            }
            else if (type == typeof(Color))
            {
                var box = new ColorField { value = (Color)value };
                box.RegisterValueChangedCallback(e => Commit(e.newValue));
                control = box;
            }
            else if (type == typeof(Vector2))
            {
                // 글자마다 다시 그리지 않게, 칸을 떠날 때 적는다.
                var box = new Vector2Field { value = (Vector2)value };
                var first = (Vector2)value;
                box.RegisterCallback<FocusOutEvent>(_ =>
                {
                    if (box.value != first) Commit(box.value);
                });
                control = box;
            }
            else if (type == typeof(Vector3))
            {
                var box = new Vector3Field { value = (Vector3)value };
                var first = (Vector3)value;
                box.RegisterCallback<FocusOutEvent>(_ =>
                {
                    if (box.value != first) Commit(box.value);
                });
                control = box;
            }
            else if (typeof(UnityEngine.Object).IsAssignableFrom(type))
            {
                var box = new ObjectField { objectType = type, allowSceneObjects = false, value = value as UnityEngine.Object };
                box.RegisterValueChangedCallback(e => Commit(e.newValue));
                control = box;
                if (type == typeof(Sprite) && UsedSprites.Count > 0)
                {
                    // 쓴 그림에서 고르기: 이번에 연 장면들이 쓰고 있는 그림을 이름으로 바로 고른다. 그 밖의 그림은 옆 칸(동그라미)에서.
                    var both = Gs.Row();
                    both.style.alignItems = Align.Center;
                    box.style.flexGrow = 1;
                    box.style.flexShrink = 1;
                    box.style.flexBasis = 0;
                    box.style.marginLeft = box.style.marginRight = 0;
                    var used = new GsButton("▾", () =>
                    {
                        var menu = new GenericMenu();
                        foreach (var sprite in UsedSprites.Where(x => x != null).OrderBy(x => x.name))
                        {
                            var chosen = sprite;
                            menu.AddItem(new GUIContent(chosen.name), box.value == chosen, () => box.value = chosen);
                        }
                        menu.ShowAsContext();
                    });
                    used.name = "used-sprites";
                    used.tooltip = "이번에 연 장면들이 쓰고 있는 그림에서 고릅니다.";
                    used.style.marginLeft = 3;
                    used.style.flexShrink = 0;
                    used.style.width = 20;
                    used.style.minWidth = 0;
                    used.style.height = 18;
                    used.style.paddingLeft = used.style.paddingRight = used.style.paddingTop = used.style.paddingBottom = 0;
                    used.style.fontSize = 10;
                    both.Add(box);
                    both.Add(used);
                    control = both;
                }
            }
            else
            {
                var text = Gs.Label(value != null ? value.ToString() : "");
                text.style.fontSize = 11;
                control = text;
            }
            control.name = "input:" + input.label;
            control.style.flexGrow = 1;
            control.style.flexShrink = 1;
            control.style.flexBasis = 0;
            control.style.minWidth = 0;
            control.style.marginLeft = control.style.marginRight = control.style.marginTop = control.style.marginBottom = 0;
            control.style.height = 20;
            control.style.fontSize = 12;
            row.Add(control);
            return row;
        }

        // ── 미리보기 무대(게임의 무대 그대로) ─────────────────────

        // 무대 하나. draw에 그 순간의 결과를 주면 그 모습으로 바뀐다 — 게임 화면의 무대(StoryStage)를 미리보기 씬에 두고
        // 렌더 텍스처로 찍어 보인다(게임과 1대1 — 그림 · 색 상자 · 이름표 · 카툰 컷 마스크 · 초점 흐림 · 자리용 이펙트까지 같다).
        // 소리 · 이펙트 프리팹은 내지 않는다. 글상자 · 선택지는 게임에서 대화 화면이 맡으므로 여기에는 없다.
        public static VisualElement RenderTweenStage(float width, out Action<TweenFrame> draw)
        {
            var height = Mathf.Round(width * 9f / 16f);
            var frame = new VisualElement { pickingMode = PickingMode.Ignore };
            frame.style.width = width;
            frame.style.height = height;
            frame.style.overflow = Overflow.Hidden;
            frame.style.backgroundColor = Color.black;
            Outline(frame, Gs.WithAlpha(Gs.Text, 0.3f), 6);
            var image = new Image { pickingMode = PickingMode.Ignore, scaleMode = ScaleMode.StretchToFill };
            image.style.position = Position.Absolute;
            image.style.left = image.style.top = 0;
            image.style.width = width;
            image.style.height = height;
            frame.Add(image);
            var caption = Gs.Label("");
            caption.pickingMode = PickingMode.Ignore;
            caption.style.position = Position.Absolute;
            caption.style.left = 8;
            caption.style.bottom = 5;
            caption.style.fontSize = 10;
            caption.style.color = new Color(1f, 1f, 1f, 0.75f);
            frame.Add(caption);

            RenderTexture texture = null;
            frame.RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                if (texture == null) return;
                texture.Release();
                DestroyImmediate(texture);
                texture = null;
            });

            draw = result =>
            {
                var state = result.State;
                var text = state.speaker.Length > 0 ? "화자 " + state.speaker : "";
                if (!Mathf.Approximately(state.cameraZoom, 1f)) text += (text.Length > 0 ? " · " : "") + $"확대 {state.cameraZoom:0.##}";
                if (caption.text != text) caption.text = text;
                if (texture == null)
                {
                    // 두 배 해상도로 찍어 작은 칸에서도 글 · 선이 뭉개지지 않게.
                    texture = new RenderTexture(Mathf.RoundToInt(width * 2f), Mathf.RoundToInt(height * 2f), 24) { name = "연출 미리보기", hideFlags = HideFlags.HideAndDontSave, antiAliasing = 4 };
                    texture.Create();
                    image.image = texture;
                }
                if (PreviewStage.Draw(result, texture)) image.MarkDirtyRepaint();
            };
            return frame;
        }

        // ── 창 쪽 ────────────────────────────────────────────────

        readonly Dictionary<string, TweenSession> _tweens = new Dictionary<string, TweenSession>();
        readonly Dictionary<FlowPane, TweenPaneView> _tweenViews = new Dictionary<FlowPane, TweenPaneView>();
        double _tweenClock;

        // 트랙 보기(등장 ~ 퇴장 구간 · 가변 이름 · 줄 접기). 끄면 전의 그림 그대로다 — 재생 막대의 스위치 · 요청 파일의 ttracks.
        const string TweenTracksKey = "MomoiProject.SceneMonitor.TweenTracks";
        const string TweenFoldKey = "MomoiProject.SceneMonitor.TweenFold:";
        public static bool TweenTracks
        {
            get => EditorPrefs.GetBool(TweenTracksKey, true);
            set => EditorPrefs.SetBool(TweenTracksKey, value);
        }

        void TweenToggleFold(TweenSession session, string lane, bool? to = null)
        {
            var fold = to ?? !session.folded.Contains(lane);
            if (fold) session.folded.Add(lane);
            else session.folded.Remove(lane);
            SessionState.SetString(TweenFoldKey + session.scope, string.Join("\n", session.folded));
        }

        // 앞 장면의 무대 이어받기 한 줄: 스위치(지도의 이 장면 노드를 고친다) + 이어받은 것 + 들어오는 길이 여럿이면 볼 길.
        VisualElement CarryRow(TweenSession session)
        {
            var node = session.mapNode;
            var row = Gs.Row();
            row.name = "tween-carry";
            row.style.alignItems = Align.Center;
            row.style.flexWrap = Wrap.Wrap;
            row.style.marginTop = 10;
            var toggle = Gs.Row();
            toggle.style.alignItems = Align.Center;
            toggle.tooltip = "켜면 지도에서 바로 앞에 끝난 장면의 끝 모습(퇴장하지 않은 대상)에서 이 장면이 시작합니다. 끄면 빈 무대에서 시작합니다. 지도의 이 장면 노드에 적힙니다.";
            toggle.Add(new GsSwitch(node.inheritStage));
            var caption = Gs.Label("앞 장면의 무대 이어받기");
            caption.style.fontSize = 12;
            caption.style.marginLeft = 8;
            toggle.Add(caption);
            toggle.RegisterCallback<ClickEvent>(_ => Report(TweenInherit(!node.inheritStage)));
            row.Add(toggle);
            if (!node.inheritStage) return row;
            var seen = session.sources.FirstOrDefault(s => s.guid == session.from) ?? session.sources.FirstOrDefault();
            var what = Faint(seen == null ? "앞 장면 없음" : session.carriedTargets.Count > 0 ? $"'{StageCarry.Name(seen)}'에서: {string.Join(" · ", session.carriedTargets)}" : $"'{StageCarry.Name(seen)}'에서: 남은 대상 없음");
            what.style.marginLeft = 12;
            row.Add(what);
            // 들어오는 길이 여럿이면 어느 앞 장면에서 오는 모습을 볼지 고른다.
            if (session.sources.Count > 1)
                foreach (var source in session.sources)
                {
                    var id = source.guid;
                    var on = source == seen;
                    var pick = Gs.Label(StageCarry.Name(source));
                    pick.style.fontSize = 12;
                    pick.style.marginLeft = 10;
                    pick.style.paddingLeft = pick.style.paddingRight = 8;
                    pick.style.paddingTop = pick.style.paddingBottom = 2;
                    pick.style.borderTopLeftRadius = pick.style.borderTopRightRadius = pick.style.borderBottomLeftRadius = pick.style.borderBottomRightRadius = 6;
                    pick.style.color = Gs.WithAlpha(Gs.Text, on ? 1f : 0.55f);
                    pick.style.backgroundColor = on ? Gs.WithAlpha(Gs.Text, 0.14f) : new Color(0, 0, 0, 0);
                    pick.tooltip = "이 장면에서 오는 길의 무대를 봅니다.";
                    pick.RegisterCallback<ClickEvent>(_ =>
                    {
                        session.from = id;
                        Refresh(true);
                    });
                    row.Add(pick);
                }
            return row;
        }

        // 이 장면의 지도 노드에 '앞 장면의 무대 이어받기'를 켜고 끈다(재생 탭의 스위치 · 요청 파일의 tinherit).
        public string TweenInherit(bool on)
        {
            var session = ActiveTween;
            if (session == null) return "연출 탭이 아닙니다.";
            if (session.mapNode == null) return "지도의 장면 노드가 아닙니다(이 시험 장면에는 앞 장면이 없습니다 — @after로 보세요).";
            if (FlowPane.IsLoose(session.scope))
            {
                session.mapNode.inheritStage = on;
                return null;
            }
            var id = session.mapNode.guid;
            return EditMap("무대 이어받기", graph =>
            {
                if (!(graph.Find(id) is SceneMapNode target)) return "없는 노드입니다.";
                target.inheritStage = on;
                return null;
            });
        }

        // 지금 탭이 이어받은 것(요청 파일의 tstate가 함께 적는다).
        public string TweenCarryReport()
        {
            var session = ActiveTween;
            if (session?.mapNode == null) return "";
            if (!session.mapNode.inheritStage) return "이어받기 꺼짐";
            return $"이어받기 켬 · 앞 장면 {string.Join(", ", session.sources.Select(StageCarry.Name))} · 이어받은 것 {string.Join(", ", session.carriedTargets)}" + (session.gaps.Count > 0 ? " · 구멍: " + string.Join(" / ", session.gaps) : "");
        }

        // 트랙 보기를 켜고 끈다 · 줄을 접고 편다(요청 파일).
        public string TweenTracksSet(bool on)
        {
            TweenTracks = on;
            return null;
        }

        public string TweenFold(string lane, bool? to)
        {
            var session = ActiveTween;
            if (session == null) return "연출 탭이 아닙니다.";
            if (session.board?.Lane(lane) == null) return $"'{lane}' 줄이 없습니다. 있는 줄: {string.Join(" · ", session.board.lanes.Select(l => l.name))}";
            TweenToggleFold(session, lane, to);
            return null;
        }

        TweenSession ActiveTween => FlowPane.IsScene(ActivePane.Scope) && _tweens.TryGetValue(ActivePane.Scope, out var session) ? session : null;
        public bool TweenOpen => ActiveTween?.board != null;

        // 그 탭의 장면을 다시 편다(그릴 때마다). 장면이 없으면 null.
        TweenSession TweenOf(MonitorMap map, string scope)
        {
            SceneGraphAsset scene;
            var entry = EntryNode.DefaultId;
            if (FlowPane.IsLoose(scope))
            {
                scene = StageDemos.SceneFor(FlowPane.LooseName(scope));
                if (scene == null) return null;
            }
            else
            {
                var source = (map?.asset as StoryMapAsset)?.graph.Find(FlowPane.SceneNode(scope)) as SceneMapNode;
                if (source == null || source.scene == null) return null;
                scene = source.scene;
                if (!string.IsNullOrEmpty(source.entryId)) entry = source.entryId;
            }
            if (!_tweens.TryGetValue(scope, out var session))
            {
                _tweens[scope] = session = new TweenSession { scope = scope };
                foreach (var lane in SessionState.GetString(TweenFoldKey + scope, "").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries)) session.folded.Add(lane);
            }
            session.scene = scene;
            session.entry = entry;
            // 이어받는 장면이면 앞 장면의 끝 모습(기본 길)을 깔고 시작한다 — 들어오는 길이 여럿이면 session.from이 고른 길.
            var graph = (map?.asset as StoryMapAsset)?.graph;
            CollectSprites(session.scene != null ? session.scene.graph : null);
            session.mapNode = FlowPane.IsLoose(scope) ? null : graph?.Find(FlowPane.SceneNode(scope)) as SceneMapNode;
            // 시험 장면 가운데 메모리의 지도에 놓인 것(@after)은 그 지도로 이어받기를 보인다.
            if (FlowPane.IsLoose(scope)) graph = StageDemos.MapFor(FlowPane.LooseName(scope), out session.mapNode);
            session.sources = StageCarry.Sources(graph, session.mapNode, out _);
            session.carried = StageCarry.Inherited(graph, session.mapNode, session.sources.FirstOrDefault(s => s.guid == session.from));
            session.carriedTargets = StageCarry.Targets(session.carried);
            session.gaps = StageCarry.Gaps(graph, session.mapNode);
            session.board = TweenBoard.Build(session.scene, session.entry, node => session.follow.TryGetValue(node.guid, out var port) ? port : null, TweenTracks, session.folded, session.carriedTargets);
            if (session.playback == null) session.playback = new TweenPlayback(session.board.track);
            else session.playback.Rebind(session.board.track);
            if (session.board.Cell(session.picked) == null && session.board.Trigger(session.picked) == null) session.picked = "";
            return session;
        }

        // 재생 중인 탭의 시계를 돌리고, 그려진 화면에 그 시각을 보인다(다시 그리지 않는다).
        void TweenTick()
        {
            var now = EditorApplication.timeSinceStartup;
            var delta = Mathf.Clamp((float)(now - _tweenClock), 0f, 0.1f);
            _tweenClock = now;
            if (_tweenViews.Count == 0) return;
            foreach (var view in _tweenViews.Values)
            {
                var session = view.session;
                if (session.playback == null || (!session.playback.Playing && session.playback.Blocked <= 0f)) continue;
                session.playback.Tick(delta);
                session.dirty = true;
            }
            foreach (var view in _tweenViews.Values)
                if (view.session.dirty)
                    ShowTween(view);
            foreach (var view in _tweenViews.Values) view.session.dirty = false;
        }

        void ShowTween(TweenPaneView view)
        {
            var session = view.session;
            var playback = session.playback;
            if (playback == null || view.board == null) return;
            view.board.show(playback);
            var length = playback.Track.Length;
            view.time.text = $"{playback.Time:0.00} / {length:0.00}초";
            view.slider.SetValueWithoutNotify(playback.Time);
            view.play.Text = playback.Playing ? "정지" : "▶ 재생";
            var barrier = playback.Barrier;
            var trigger = barrier != null ? session.board.triggers.FirstOrDefault(t => t.node == barrier.Trigger) : null;
            var locker = session.clicked == TweenClick.Locked ? playback.Locker : null;
            if (locker != null && playback.Time >= locker.End) locker = null;
            view.status.text = playback.Blocked > 0f ? $"건너뜀 — {playback.Blocked:0.0}초 동안 클릭을 받지 않습니다"
                : locker != null ? $"'{TweenBoard.KindOf(locker.Node)}'은(는) 넘길 수 없는 트윈 — 끝날 때까지 클릭을 받지 않습니다"
                : barrier != null ? $"바리게이트 — {trigger?.kind ?? "트리거"}: 클릭을 기다립니다"
                : playback.Playing ? (playback.Speed < 0f ? "되감는 중" : "재생 중") + $" · {Mathf.Abs(playback.Speed):0.##}배"
                : playback.Ended && length > 0f ? "끝" : "정지";
            view.status.style.color = barrier != null || playback.Blocked > 0f || locker != null ? Gs.Accent : Gs.WithAlpha(Gs.Text, 0.6f);
            view.stage?.Invoke(playback.Frame(session.carried));
        }

        void ShowTweens(TweenSession session)
        {
            foreach (var view in _tweenViews.Values)
                if (view.session == session)
                    ShowTween(view);
        }

        // 장면 에셋을 고친다(Unity의 되돌리기에 남는다). 안 되면 까닭.
        // 새 소품 · 새 컷: 그림을 고르면 그 이름의 줄과 그 그림의 '등장' 노드가 생긴다(ID를 손으로 적지 않는다).
        VisualElement NewTargetRow(TweenSession session)
        {
            var row = Gs.Row();
            row.style.alignItems = Align.Center;
            row.style.marginTop = 6;
            void Pick(string label, EnterWhat what)
            {
                var name = Faint(label);
                name.style.marginRight = 6;
                row.Add(name);
                var box = new ObjectField { objectType = typeof(Sprite), allowSceneObjects = false };
                box.name = what == EnterWhat.Cut ? "new-cut" : "new-prop";
                box.tooltip = "그림을 고르면 그 이름의 줄과 그 그림의 '등장' 노드가 생깁니다. 트리거의 점을 끌어 그 노드에 이으세요.";
                box.style.width = 150;
                box.style.marginRight = 14;
                box.RegisterValueChangedCallback(e =>
                {
                    if (!(e.newValue is Sprite picture)) return;
                    Report(TweenNewTarget(picture, what));
                });
                row.Add(box);
            }
            Pick("새 소품", EnterWhat.Prop);
            Pick("새 컷", EnterWhat.Cut);
            return row;
        }

        public string TweenNewTarget(Sprite picture, EnterWhat what)
        {
            var session = ActiveTween;
            if (session?.scene == null) return "열린 연출 탭이 없습니다.";
            Undo.RecordObject(session.scene, "연출 · 새 대상");
            var error = TweenEdit.AddTarget(session.scene, picture, what, out var made);
            EditorUtility.SetDirty(session.scene);
            _signature = null;
            if (error == null && made.Length > 0) session.picked = made;
            return error;
        }

        // 미리보기에서 끌어 옮기기: 고른 노드의 자리 · 크기 칸을 끈 만큼 고친다.
        public string TweenNudge(Vector2 delta, int wheel)
        {
            var session = ActiveTween;
            if (session == null || session.picked.Length == 0) return "고른 노드가 없습니다.";
            var id = session.picked;
            return EditScene(session, "미리보기에서 옮기기", graph => TweenEdit.Nudge(graph, id, delta, wheel));
        }

        // 미리보기에서 찍어 정하기: 고른 노드에 그 자리(배경 위의 화면 자리)를 적는다 — 바닥 자리 · 지평선. 적은 값은 note로.
        public string TweenPoint(Vector2 point, out string note)
        {
            note = "";
            var session = ActiveTween;
            if (session == null || session.picked.Length == 0) return "고른 노드가 없습니다.";
            var id = session.picked;
            var said = "";
            var error = EditScene(session, "미리보기에서 찍기", graph => TweenEdit.Point(graph, id, point, out said));
            note = said;
            return error;
        }

        // 요청 파일의 tpoint: 미리보기 화면의 그 점(0~1, 아래가 0)을 누른 것처럼 — 지금 카메라에서 배경 위의 자리로 고쳐 적는다.
        public string TweenPointAt(Vector2 view)
        {
            if (!PreviewStage.ViewToBackground(view, out var point)) return "✗ 미리보기 무대가 아직 그려지지 않았습니다";
            var error = TweenPoint(point, out var note);
            return error ?? note;
        }

        // 지금 연 연출 탭의 장면을 영상으로 굽는다(요청 파일의 trecord) — Logs/MomoiProject/Captures/<이름>.mp4.
        public string TweenRecord(string name, int height)
        {
            var session = ActiveTween;
            if (session?.scene == null) return "✗ 열린 연출 탭이 없습니다";
            var path = System.IO.Path.Combine("Logs", "MomoiProject", "Captures", (string.IsNullOrEmpty(name) ? session.scene.name : name) + ".mp4");
            return StageRecorder.Record(session.scene, path, height <= 0 ? 720 : height);
        }

        // 무대에 없는 대상을 가리키는 노드들(요청 파일의 twarn).
        public string TweenWarnings()
        {
            var session = ActiveTween;
            if (session?.board == null) return "열린 연출 탭이 없습니다.";
            var lines = session.board.cells.Where(c => c.missing.Count > 0).Select(c => $"{c.key}({string.Join(" · ", c.missing)})").ToList();
            return lines.Count == 0 ? "경고 없음" : "무대에 없음 — " + string.Join(" / ", lines);
        }

        string EditScene(TweenSession session, string label, Func<NodeGraph, string> edit)
        {
            if (session?.scene == null) return "고칠 장면 에셋이 없습니다.";
            Undo.RecordObject(session.scene, "연출 · " + label);
            var error = edit(session.scene.graph);
            EditorUtility.SetDirty(session.scene);
            _signature = null;
            return error;
        }

        // 플로우 창의 탭 하나로 그린다: 재생 막대 + 그래프 + 미리보기.
        void RenderTweenPane(int index, MonitorMap map, VisualElement root)
        {
            var pane = _panes[index];
            var session = TweenOf(map, pane.Scope);
            if (session == null)
            {
                var none = Faint("이 노드에 장면 그래프가 없습니다 — 메인 플로우에서 노드를 골라 '장면 그래프'를 넣으세요.");
                none.style.marginTop = 12;
                root.Add(none);
                _tweenViews.Remove(pane);
                return;
            }
            var view = new TweenPaneView { session = session };
            root.Add(TweenBar(session, view));
            var board = RenderTweenBoard(session.board, new TweenBoardOptions
            {
                picked = session.picked, zoom = pane.Zoom, pan = pane.Pan, fill = true,
                pick = id =>
                {
                    _pane = index;
                    if (session.picked == id) return;
                    session.picked = id;
                    Refresh(true);
                },
                panned = at => pane.Pan = at,
                zoomBy = (delta, anchor) => ZoomAt(index, pane.Zoom + delta, anchor),
                link = (from, port, to) => Report(EditScene(session, "선 잇기", graph => TweenEdit.Link(graph, from, port, to))),
                addAt = (world, lane, from, port) => OpenTweenAdd(session, world, lane, from, port),
                cutAt = (world, from, port, to) => OpenMenuAt(world, null,
                    ("선 끊기", to.Length > 0 ? "이 선을 끊습니다. 되돌리기는 Ctrl/Cmd + Z." : "이 점에서 나가는 선을 모두 끊습니다. 되돌리기는 Ctrl/Cmd + Z.", () => EditScene(session, "선 끊기", graph => TweenEdit.Cut(graph, from, port, to)))),
                triggerMenu = (world, id) => OpenTriggerMenu(session, world, id),
                nodeMenu = (world, id) => OpenMenuAt(world, null,
                    ("여기서부터 재생", "이 노드가 신호를 받는 때로 가서 재생합니다(앞의 것은 끝 모습으로 깔립니다).", () => TweenPlayFrom(session, id)),
                    ("커스텀으로 저장 …", "이 노드와 여기서 이어진 노드들을 연출 묶음으로 저장합니다 — 노드 메뉴의 '커스텀'에 이름으로 뜹니다.", () => SaveAsCustomPreset(session, id)),
                    ("들어오는 선 끊기", "이 노드를 부르는 선을 모두 끊습니다. 노드는 '이어지지 않은 노드'로 남습니다.", () => EditScene(session, "선 끊기", graph => TweenEdit.Detach(graph, id))),
                    ("지우기", "이 노드를 지웁니다. 되돌리기는 Ctrl/Cmd + Z.", () => TweenDelete(session, id))),
                toLane = (id, lane) => Report(EditScene(session, "줄 옮기기", graph => TweenEdit.SetLane(graph, id, lane))),
                set = (id, field, value) => Report(EditScene(session, "값 고치기", graph => TweenEdit.SetField(graph, id, field, value))),
                follow = (id, port) =>
                {
                    session.follow[id] = port;
                    Refresh(true);
                },
                playFrom = id => Report(TweenPlayFrom(session, id)),
                tracks = TweenTracks,
                fold = lane =>
                {
                    TweenToggleFold(session, lane);
                    Refresh(true);
                },
            });
            view.board = board;
            root.Add(board.root);

            // 미리보기: 오른쪽 아래에 떠 있다.
            if (session.preview)
            {
                var holder = Gs.Col();
                holder.pickingMode = PickingMode.Ignore;
                holder.style.position = Position.Absolute;
                holder.style.right = 12;
                holder.style.bottom = 12;
                holder.style.paddingLeft = holder.style.paddingRight = holder.style.paddingBottom = 8;
                holder.style.paddingTop = 5;
                holder.style.backgroundColor = Gs.Surface2;
                Outline(holder, Gs.WithAlpha(Gs.Text, 0.22f), 8);
                var title = Faint("미리보기 — 이 시각의 게임 무대");
                title.pickingMode = PickingMode.Ignore;
                title.style.marginBottom = 4;
                holder.Add(title);
                const float wide = 384f;
                var high = Mathf.Round(wide * 9f / 16f);
                var picture = RenderTweenStage(wide, out view.stage);
                holder.Add(picture);
                board.root.Add(holder);
                // 고른 노드에 자리 · 크기 칸이 있으면 미리보기를 끌어 옮긴다(놓을 때 한 번 적는다). 휠 = 크기 · 확대.
                var held = session.board.Cell(session.picked);
                if (held != null && TweenEdit.CanPoint(held.node))
                {
                    // 찍어 정하기: 모션의 '바닥 자리로'는 바닥의 점을, 배경은 지평선을 — 미리보기를 누르거나 끌어 맞추고, 놓을 때 한 번 적는다.
                    // 지평선은 선으로, 바닥 자리는 점으로 미리보기 위에 뜬다(카메라가 움직인 시각에도 배경을 따라간다).
                    var floor = held.node as MotionPreset;
                    var back = held.node as BackgroundEffect;
                    var hint = floor != null ? "미리보기 — 바닥을 찍어 갈 자리를 정합니다" : "미리보기 — 선을 끌어 지평선을 맞춥니다";
                    title.text = hint;
                    holder.pickingMode = PickingMode.Position;
                    picture.pickingMode = PickingMode.Position;
                    var line = new VisualElement { name = "horizon-line", pickingMode = PickingMode.Ignore };
                    line.style.position = Position.Absolute;
                    line.style.left = 0;
                    line.style.right = 0;
                    line.style.height = 1;
                    line.style.backgroundColor = Gs.Accent;
                    picture.Add(line);
                    var dot = new VisualElement { name = "floor-dot", pickingMode = PickingMode.Ignore };
                    dot.style.position = Position.Absolute;
                    dot.style.width = dot.style.height = 9;
                    dot.style.backgroundColor = Gs.WithAlpha(Gs.Accent, 0.35f);
                    Outline(dot, Gs.Accent, 5);
                    dot.style.display = floor != null ? DisplayStyle.Flex : DisplayStyle.None;
                    picture.Add(dot);
                    StageState shown = null;
                    var live = false;
                    var at = Vector2.zero;
                    void Mark()
                    {
                        var horizon = back != null ? (live ? at.y : back.horizon >= 0f ? back.horizon : StoryStage.HorizonOf(back.sprite, wide / high)) : StoryStage.HorizonOf(shown, wide / high);
                        var seen = PreviewStage.BackgroundToView(new Vector2(0.5f, horizon), out var where);
                        line.style.display = seen ? DisplayStyle.Flex : DisplayStyle.None;
                        if (seen) line.style.top = (1f - where.y) * high - 0.5f;
                        if (floor == null) return;
                        if (!PreviewStage.BackgroundToView(live ? at : floor.floorPoint, out where)) return;
                        dot.style.left = where.x * wide - 4.5f;
                        dot.style.top = (1f - where.y) * high - 4.5f;
                    }
                    var draw = view.stage;
                    view.stage = frame =>
                    {
                        draw?.Invoke(frame);
                        shown = frame.State;
                        Mark();
                    };
                    bool Read(Vector2 local)
                    {
                        var view01 = new Vector2(local.x / wide, 1f - local.y / high);
                        if (!PreviewStage.ViewToBackground(view01, out at)) return false;
                        live = true;
                        title.text = floor != null ? $"바닥 자리 {at.x:0.00}, {at.y:0.00}" : $"지평선 {at.y:0.00}";
                        Mark();
                        return true;
                    }
                    var pressing = false;
                    picture.RegisterCallback<PointerDownEvent>(e =>
                    {
                        if (e.button != 0) return;
                        pressing = true;
                        picture.CapturePointer(e.pointerId);
                        e.StopPropagation();
                        Read(e.localPosition);
                    });
                    picture.RegisterCallback<PointerMoveEvent>(e =>
                    {
                        if (!pressing) return;
                        e.StopPropagation();
                        Read(e.localPosition);
                    });
                    picture.RegisterCallback<PointerUpEvent>(e =>
                    {
                        if (!pressing) return;
                        pressing = false;
                        picture.ReleasePointer(e.pointerId);
                        e.StopPropagation();
                        title.text = hint;
                        if (Read(e.localPosition)) Report(TweenPoint(at, out _));
                        live = false;
                    });
                }
                else if (held != null && TweenEdit.CanNudge(held.node))
                {
                    const string hint = "미리보기 — 끌어서 고른 노드를 옮깁니다(휠 = 크기)";
                    title.text = hint;
                    holder.pickingMode = PickingMode.Position;
                    picture.pickingMode = PickingMode.Position;
                    var from = Vector2.zero;
                    var dragging = false;
                    Vector2 Moved(Vector2 at) => new Vector2((at.x - from.x) / Mathf.Max(1f, picture.resolvedStyle.width), -(at.y - from.y) / Mathf.Max(1f, picture.resolvedStyle.height));
                    picture.RegisterCallback<PointerDownEvent>(e =>
                    {
                        if (e.button != 0) return;
                        from = e.localPosition;
                        dragging = true;
                        picture.CapturePointer(e.pointerId);
                        e.StopPropagation();
                    });
                    picture.RegisterCallback<PointerMoveEvent>(e =>
                    {
                        if (!dragging) return;
                        var moved = Moved(e.localPosition);
                        title.text = $"가로 {moved.x:+0.00;-0.00} · 세로 {moved.y:+0.00;-0.00}";
                        e.StopPropagation();
                    });
                    picture.RegisterCallback<PointerUpEvent>(e =>
                    {
                        if (!dragging) return;
                        dragging = false;
                        picture.ReleasePointer(e.pointerId);
                        e.StopPropagation();
                        title.text = hint;
                        var moved = Moved(e.localPosition);
                        if (Mathf.Abs(moved.x) + Mathf.Abs(moved.y) < 0.004f) return;
                        Report(TweenNudge(moved, 0));
                    });
                    picture.RegisterCallback<WheelEvent>(e =>
                    {
                        e.StopPropagation();
                        Report(TweenNudge(Vector2.zero, e.delta.y < 0f ? 1 : -1));
                    });
                }
            }
            _canvas[pane] = board.root;
            _tweenViews[pane] = view;
            ShowTween(view);
        }

        // 재생 막대: 처음 · 이전/다음 트리거 · 되감기 · 정지/재생 · 넘기기 · 고른 노드부터 · 배속 · 시각 · 끌어서 옮기는 막대.
        VisualElement TweenBar(TweenSession session, TweenPaneView view)
        {
            var playback = session.playback;
            var bar = Gs.Row();
            bar.style.alignItems = Align.Center;
            bar.style.flexShrink = 0;
            bar.style.marginTop = 6;
            bar.style.marginBottom = 6;

            GsButton Button(string label, string tooltip, Action run, GsButtonKind kind = GsButtonKind.Ghost)
            {
                var button = new GsButton(label, run, kind);
                button.tooltip = tooltip;
                button.style.marginRight = 4;
                bar.Add(button);
                return button;
            }
            void Jump(int direction)
            {
                // 이전 · 다음 트리거가 시작하는 때로.
                var starts = session.board.triggers.Where(t => t.moments.Count > 0 && t.moments[0].segment != null).Select(t => t.moments[0].segment.Start).Distinct().OrderBy(v => v).ToList();
                var time = playback.Time;
                var target = direction > 0 ? starts.Where(v => v > time + 0.001f).DefaultIfEmpty(playback.Track.Length).First() : starts.Where(v => v < time - 0.001f).DefaultIfEmpty(0f).Last();
                playback.Pause();
                playback.Seek(target);
                ShowTweens(session);
            }
            Button("처음", "처음(0초)으로 돌아가 멈춥니다.", () =>
            {
                playback.Pause();
                playback.Seek(0f);
                ShowTweens(session);
            });
            Button("◀ 이전", "앞 트리거가 시작하는 때로 갑니다.", () => Jump(-1));
            Button("되감기", "지금 자리에서 거꾸로 재생합니다(같은 배속으로).", () =>
            {
                playback.Speed = -Mathf.Abs(playback.Speed);
                playback.Play();
                ShowTweens(session);
            });
            view.play = Button(playback.Playing ? "정지" : "▶ 재생", "재생 · 정지. 바리게이트에 서 있으면 넘기고 이어 갑니다. 끝에 있으면 처음부터 다시 갑니다.", () =>
            {
                if (playback.Playing) playback.Pause();
                else
                {
                    playback.Speed = Mathf.Abs(playback.Speed);
                    playback.Play();
                }
                ShowTweens(session);
            }, GsButtonKind.Primary);
            Button("다음 ▶", "다음 트리거가 시작하는 때로 갑니다.", () => Jump(1));
            view.pass = Button("클릭", "플레이어의 클릭 한 번: 바리게이트에서는 넘기고, 넘길 수 있는 트윈이 도는 중이면 그 넘기기 단위의 끝으로 건너뜁니다(그 뒤 잠깐 클릭을 받지 않습니다). 넘길 수 없는 트윈이 도는 중이면 받지 않습니다.", () =>
            {
                TweenClickOnce(session);
                ShowTweens(session);
            }, GsButtonKind.Default);
            if (session.picked.Length > 0)
                Button("고른 노드부터", "고른 노드가 신호를 받는 때(트리거면 그 첫 순간)로 가서 재생합니다.", () => Report(TweenPlayFrom(session, session.picked)), GsButtonKind.Default);
            bar.Add(Gs.HSpace(8));

            // 배속.
            var speeds = Gs.Row();
            speeds.style.alignItems = Align.Center;
            Outline(speeds, Gs.WithAlpha(Gs.Text, 0.18f), 9);
            speeds.style.overflow = Overflow.Hidden;
            speeds.tooltip = "재생 배속(되감기에도 같이 걸립니다).";
            foreach (var speed in TweenSpeeds)
            {
                var on = Mathf.Approximately(Mathf.Abs(playback.Speed), speed);
                var text = Gs.Label($"{speed:0.##}배");
                text.style.fontSize = 12;
                text.style.paddingLeft = text.style.paddingRight = 9;
                text.style.paddingTop = text.style.paddingBottom = 3;
                text.style.color = Gs.WithAlpha(Gs.Text, on ? 1f : 0.55f);
                text.style.unityFontStyleAndWeight = on ? FontStyle.Bold : FontStyle.Normal;
                text.style.backgroundColor = on ? Gs.WithAlpha(Gs.Text, 0.14f) : new Color(0, 0, 0, 0);
                var value = speed;
                text.RegisterCallback<ClickEvent>(e =>
                {
                    e.StopPropagation();
                    playback.Speed = playback.Speed < 0f ? -value : value;
                    Refresh(true);
                });
                speeds.Add(text);
            }
            bar.Add(speeds);
            bar.Add(Gs.HSpace(12));

            view.time = Gs.Label("");
            view.time.style.fontSize = 12;
            view.time.style.width = 104;
            view.time.style.flexShrink = 0;
            bar.Add(view.time);

            view.slider = new Slider(0f, Mathf.Max(0.01f, playback.Track.Length)) { name = "tween-time" };
            view.slider.style.flexGrow = 1;
            view.slider.style.flexShrink = 1;
            view.slider.style.minWidth = 80;
            view.slider.style.marginRight = 12;
            view.slider.tooltip = "끌어서 아무 시각으로 갑니다 — 그 순간의 모습이 계산되어 나옵니다.";
            view.slider.RegisterValueChangedCallback(e =>
            {
                playback.Pause();
                playback.Seek(e.newValue);
                ShowTweens(session);
            });
            bar.Add(view.slider);

            view.status = Gs.Label("");
            view.status.style.fontSize = 12;
            view.status.style.marginRight = 12;
            view.status.style.flexShrink = 0;
            bar.Add(view.status);

            var tracks = Gs.Row();
            tracks.name = "tween-tracks";
            tracks.style.alignItems = Align.Center;
            tracks.style.flexShrink = 0;
            tracks.style.marginRight = 14;
            tracks.tooltip = "트랙 보기: 대상의 줄을 등장 ~ 퇴장 구간으로 그리고, 줄을 접을 수 있습니다. 끄면 전의 그림으로 돌아갑니다.";
            tracks.Add(new GsSwitch(TweenTracks));
            var tracksCaption = Faint("트랙 보기");
            tracksCaption.style.marginLeft = 6;
            tracks.Add(tracksCaption);
            tracks.RegisterCallback<ClickEvent>(_ =>
            {
                TweenTracks = !TweenTracks;
                Refresh(true);
            });
            bar.Add(tracks);

            var preview = Gs.Row();
            preview.style.alignItems = Align.Center;
            preview.style.flexShrink = 0;
            preview.tooltip = "오른쪽 아래의 미리보기 무대를 켜고 끕니다.";
            preview.Add(new GsSwitch(session.preview));
            var caption = Faint("미리보기");
            caption.style.marginLeft = 6;
            preview.Add(caption);
            preview.RegisterCallback<ClickEvent>(_ =>
            {
                session.preview = !session.preview;
                Refresh(true);
            });
            bar.Add(preview);
            return bar;
        }

        string TweenPlayFrom(TweenSession session, string id)
        {
            var node = session.board.Cell(id)?.node ?? session.board.Trigger(id)?.node;
            if (node == null) return "없는 노드입니다.";
            session.playback.Speed = Mathf.Abs(session.playback.Speed);
            if (!session.playback.PlayFrom(node)) return "이 노드는 지금 따라가는 길에서 재생되지 않습니다(이어지지 않았습니다).";
            ShowTweens(session);
            return null;
        }

        string TweenDelete(TweenSession session, string id)
        {
            var error = EditScene(session, "지우기", graph => TweenEdit.Delete(graph, id));
            if (error == null && session.picked == id) session.picked = "";
            return error;
        }

        string TweenAdd(TweenSession session, Type type, string lane, string from, string port)
        {
            var made = "";
            var error = EditScene(session, "새 노드", graph => TweenEdit.Add(graph, type, lane, from, port, out made));
            if (made.Length > 0) session.picked = made;
            return error;
        }

        // 더할 노드의 종류를 고르는 메뉴(한 겹). 그 줄에 둘 수 있는 것만 뜬다 — 연출 프리셋(등장 · 퇴장 · 모션 · 모션 풀기)이 맨 위,
        // 그 밑에 저장해 둔 커스텀, 이어서 프리셋이 다루지 않는 것(이벤트 · 화면 · 소리 …). 트윈 노드(커스텀의 재료)는 뜨지 않는다.
        void OpenTweenAdd(TweenSession session, Vector2 world, string lane, string from, string port)
        {
            var kinds = TweenEdit.KindsFor(lane);
            // 이벤트 받기는 선으로 잇지 않는다 — 점에서 만들 때는 뺀다.
            if (!string.IsNullOrEmpty(from)) kinds = kinds.Where(k => k.type != typeof(TweenListenNode)).ToList();
            // 연출 묶음 노드는 '커스텀 › 이름'으로 고른다(빈 묶음 노드는 놓지 않는다).
            var bundles = kinds.Any(k => k.type == typeof(PresetEffect));
            kinds = kinds.Where(k => k.type != typeof(PresetEffect)).ToList();
            var joins = string.IsNullOrEmpty(from) ? "(선은 잇지 않습니다)." : " — 이 점에 이어집니다.";
            (string, string, Func<string>) Item(TweenKind kind) =>
                (kind.name, $"'{kind.name}' 노드를 더합니다" + joins, () => TweenAdd(session, kind.type, lane, from, port));
            var items = kinds.Where(k => k.category == PresetNode.Category).Select(Item).ToList();
            if (bundles)
                items.AddRange(CustomPresets().Select(asset =>
                    ($"커스텀 › {asset.name}", $"저장해 둔 커스텀 '{asset.name}'을(를) 노드 하나로 더합니다" + joins, (Func<string>)(() => TweenAddPreset(session, asset, lane, from, port)))));
            items.AddRange(kinds.Where(k => k.category != PresetNode.Category).Select(Item));
            if (items.Count == 0)
            {
                Report("이 줄에 둘 수 있는 노드가 없습니다.");
                return;
            }
            OpenMenuAt(world, null, items.ToArray());
        }

        // 트리거 상자의 오른쪽 누름 메뉴: 여기서부터 재생 · 뒤에 클릭 대기 넣기 · 클릭 대기 지우기.
        void OpenTriggerMenu(TweenSession session, Vector2 world, string id)
        {
            var node = session.scene != null ? session.scene.graph.Find(id) : null;
            if (node == null) return;
            var items = new List<(string, string, Func<string>)>
            {
                ("여기서부터 재생", "이 트리거의 첫 순간으로 가서 재생합니다.", () => TweenPlayFrom(session, id)),
            };
            if (node is EntryNode || node is LineNode)
                items.Add(("뒤에 클릭 대기 넣기", "이 트리거 바로 뒤에 '클릭 대기'(글 없이 플레이어가 누르기만 기다리는 바리게이트)를 넣습니다. 대사 없이 일러로만 된 연출에 씁니다.",
                    () => EditScene(session, "클릭 대기 넣기", graph => TweenEdit.InsertClick(graph, id, out _))));
            if (node is ClickNode)
                items.Add(("클릭 대기 지우기", "이 클릭 대기를 지우고 앞뒤 흐름을 다시 잇습니다. 여기에 걸린 트윈은 '이어지지 않은 노드'로 남습니다.",
                    () => EditScene(session, "클릭 대기 지우기", graph => TweenEdit.RemoveClick(graph, id))));
            OpenMenuAt(world, null, items.ToArray());
        }

        // 장면 · 이벤트 노드의 연출을 탭으로 연다.
        public void OpenTween(string nodeId, bool newPane = false)
        {
            if (string.IsNullOrEmpty(nodeId)) return;
            OpenScope(FlowPane.ScenePrefix + nodeId, newPane);
        }

        // 원점(연출 화면): 지금 재생 위치의 트리거(멈춰 있으면 고른 것, 없으면 처음)가 왼쪽에 오게 돌아간다.
        string TweenHome(int index)
        {
            var pane = _panes[index];
            if (!_tweens.TryGetValue(pane.Scope, out var session) || session.board == null) return "연출 화면이 없습니다.";
            var board = session.board;
            var at = 0f;
            var cell = board.Cell(session.picked);
            var trigger = board.Trigger(session.picked);
            if (session.playback != null && (session.playback.Playing || session.playback.Time > 0f))
            {
                var segment = session.playback.Barrier ?? board.track.SegmentAt(session.playback.Time);
                trigger = board.triggers.FirstOrDefault(t => segment != null && t.node == segment.Trigger) ?? trigger;
                cell = null;
            }
            if (cell != null) at = cell.position.x - TweenBoard.LabelWidth - 40;
            else if (trigger != null) at = trigger.x - TweenBoard.LabelWidth - 18;
            pane.Pan = new Vector2(-at * pane.Zoom, 0);
            Refresh(true);
            return null;
        }

        // 아래: 고른 노드 · 장면의 요약.
        VisualElement TweenInspector(MonitorPage page)
        {
            var session = ActiveTween;
            if (session?.board == null) return Gs.Col();
            var board = session.board;
            var track = board.track;
            var cell = board.Cell(session.picked);
            var trigger = board.Trigger(session.picked);
            VisualElement panel;
            var buttons = WrapRow();
            buttons.style.marginTop = 10;
            void Add(string label, string tooltip, Action run)
            {
                var button = new GsButton(label, run);
                button.tooltip = tooltip;
                button.style.marginRight = 6;
                button.style.marginTop = 6;
                buttons.Add(button);
            }
            if (cell != null)
            {
                var clip = track.ClipsOf(cell.node).FirstOrDefault();
                var when = clip == null ? "지금 따라가는 길에서는 재생되지 않습니다(이어지지 않았습니다)."
                    : $"신호 {Seconds(clip.Signaled)}초 · 시작 {Seconds(clip.Start)}초 · 끝 {Seconds(clip.End)}초 — '{clip.Segment.Label}' 토막";
                panel = Gs.Panel(cell.kind, $"{cell.lane} 줄 · {when}", out _, out var body);
                panel.style.marginBottom = 16;
                if (cell.movable)
                {
                    var id = cell.Id;
                    var lane = new TitledField("줄(대상 ID — 화자 = 지금 말하는 인물)", cell.lane, text => Report(EditScene(session, "줄 옮기기", graph => TweenEdit.SetLane(graph, id, text))));
                    body.Add(WithCharacterPick(lane));
                }
                var picked = cell.Id;
                Add("여기서부터 재생", "이 노드가 신호를 받는 때로 가서 재생합니다(앞의 것은 끝 모습으로 깔립니다).", () => Report(TweenPlayFrom(session, picked)));
                Add("들어오는 선 끊기", "이 노드를 부르는 선을 모두 끊습니다.", () => Report(EditScene(session, "선 끊기", graph => TweenEdit.Detach(graph, picked))));
                Add("지우기", "이 노드를 지웁니다. 되돌리기는 Ctrl/Cmd + Z.", () => Report(TweenDelete(session, picked)));
            }
            else if (trigger != null)
            {
                var first = trigger.moments.Count > 0 ? trigger.moments[0].segment : null;
                panel = Gs.Panel(trigger.kind, trigger.name + (first != null ? $" · {Seconds(first.Start)}초에 시작" : ""), out _, out _);
                panel.style.marginBottom = 16;
                var picked = trigger.Id;
                if (first != null) Add("여기서부터 재생", "이 트리거의 첫 순간으로 가서 재생합니다.", () => Report(TweenPlayFrom(session, picked)));
            }
            else
            {
                var waits = track.Segments.Count(s => s.Waits);
                panel = Gs.Panel("연출 · " + session.scene.SceneId, $"트리거 {board.triggers.Count(t => t.moments.Count > 0)}개(바리게이트 {waits}) · 트윈 노드 {board.cells.Count}개 · 길이 {Seconds(track.Length)}초(기다림 빼고)", out _, out var body);
                panel.style.marginBottom = 16;
                var lane = new TitledField("줄 더하기(대상 ID)", "", text =>
                {
                    if (string.IsNullOrWhiteSpace(text)) return;
                    string error = null;
                    Undo.RecordObject(session.scene, "연출 · 줄 더하기");
                    error = TweenEdit.AddLane(session.scene, text);
                    EditorUtility.SetDirty(session.scene);
                    Report(error);
                });
                lane.tooltip = "인물 · 소품의 ID를 적고 Enter — 빈 줄이 생깁니다. 대사에 나오는 인물의 줄은 저절로 있습니다. 옆 단추로 캐릭터(DB › 캐릭터)를 고를 수도 있습니다.";
                body.Add(WithCharacterPick(lane));
                body.Add(NewTargetRow(session));
                if (session.mapNode != null) body.Add(CarryRow(session));
                foreach (var gap in session.gaps)
                {
                    var line = Gs.Label("· " + gap);
                    line.style.fontSize = 12;
                    line.style.color = Gs.Accent;
                    line.style.whiteSpace = WhiteSpace.Normal;
                    line.style.marginTop = 6;
                    body.Add(line);
                }
                foreach (var note in track.Notes)
                {
                    var line = Faint("· " + note);
                    line.style.whiteSpace = WhiteSpace.Normal;
                    line.style.marginTop = 6;
                    body.Add(line);
                }
            }
            if (session.picked.Length > 0)
                Add("고르기 풀기", "", () =>
                {
                    session.picked = "";
                    Refresh(true);
                });
            if (buttons.childCount > 0) panel.Add(buttons);
            var hint = Faint("연출 — 트리거 아래의 점(뜰 때 · 글이 다 나오면 · 넘긴 뒤)이나 노드의 오른쪽 점(시작 · 완료)을 누르면 거기에 이어질 노드를 더합니다. 점을 끌어 다른 노드에 놓으면 선이 이어지고, 노드를 다른 줄로 끌면 대상이 바뀝니다. "
                + "선 · 점 · 노드를 오른쪽으로 누르면 끊기 · 지우기. 값은 노드 안의 칸에서 고칩니다(Enter). 두 번 누르면 거기서부터 재생합니다. 되돌리기는 Ctrl/Cmd + Z.");
            hint.style.whiteSpace = WhiteSpace.Normal;
            hint.style.marginTop = 10;
            panel.Add(hint);
            return panel;
        }

        // ── 밖에서 부르기(요청 파일) ─────────────────────────────
        // 노드의 이름 = 종류('위치' · 같은 종류가 여럿이면 '위치 2' …), 트리거 = 'T1' · 'T2' …(윗줄의 차례).

        // 지금 창에 보이는 그 칸(장면 · 이벤트 노드)의 연출 탭을 연다.
        public string OpenTweenOf(string key)
        {
            // '@이름' = 지도에 없는 시험 장면(StageDemos.SceneFor).
            if (key.StartsWith(FlowPane.LoosePrefix, StringComparison.Ordinal))
            {
                if (StageDemos.SceneFor(key.Substring(FlowPane.LoosePrefix.Length)) == null) return $"없는 시험 장면 '{key}'(@demo · @extras · @cast · @after · @click · @screen · @floor · @backs)";
                OpenScope(FlowPane.ScenePrefix + key, false);
                return null;
            }
            var view = ActiveView;
            var node = view?.nodes.FirstOrDefault(n => n.key == key);
            if (node == null) return $"없는 칸 '{key}'";
            var source = (_page.map.asset as StoryMapAsset)?.graph.Find(node.id) as SceneMapNode;
            if (source == null || source.scene == null) return $"'{key}'에는 장면 그래프가 없습니다.";
            OpenTween(node.id);
            return null;
        }

        string TweenId(TweenSession session, string name, out string error)
        {
            error = null;
            var cell = session.board.Named(name);
            if (cell != null) return cell.Id;
            for (int i = 0; i < session.board.triggers.Count; i++)
                if (TriggerKey(i) == name)
                    return session.board.triggers[i].Id;
            error = $"없는 노드 '{name}'({string.Join(" | ", session.board.cells.Select(c => c.key))})";
            return null;
        }

        // '이름/점'(점을 비우면 첫 나가는 점)을 노드 · 점 ID로.
        bool TweenSource(TweenSession session, string name, string label, out string from, out string port, out string lane, out string error)
        {
            from = port = error = "";
            lane = null;
            var cell = session.board.Named(name);
            if (cell != null)
            {
                var found = string.IsNullOrEmpty(label) ? cell.outs.LastOrDefault() : cell.outs.FirstOrDefault(o => o.label == label);
                if (found == null)
                {
                    error = $"'{name}'에 그 점이 없습니다({string.Join(" | ", cell.outs.Select(o => o.label))}).";
                    return false;
                }
                from = cell.Id;
                port = found.port;
                lane = cell.lane;
                return true;
            }
            for (int i = 0; i < session.board.triggers.Count; i++)
            {
                if (TriggerKey(i) != name) continue;
                var trigger = session.board.triggers[i];
                var moment = string.IsNullOrEmpty(label) ? trigger.moments.FirstOrDefault() : trigger.moments.FirstOrDefault(m => m.label == label);
                if (moment == null)
                {
                    error = $"'{name}'에 그 순간이 없습니다({string.Join(" | ", trigger.moments.Select(m => m.label))}).";
                    return false;
                }
                from = trigger.Id;
                port = moment.port;
                return true;
            }
            error = $"없는 노드 '{name}'";
            return false;
        }

        // 노드를 더한다: 종류 · 줄(비우면 종류가 정한다) · 이을 곳('이름/점' — 비우면 잇지 않는다).
        public string TweenAddNode(string kind, string lane, string from, string label)
        {
            var session = ActiveTween;
            if (session == null) return "연출 탭이 아닙니다.";
            var found = TweenEdit.Kind(kind);
            if (found == null) return $"없는 종류 '{kind}'({string.Join(" | ", TweenEdit.Kinds().Select(k => k.name))})";
            string node = "", port = "";
            if (!string.IsNullOrEmpty(from))
            {
                if (!TweenSource(session, from, label, out node, out port, out var own, out var error)) return error;
                if (string.IsNullOrEmpty(lane)) lane = own;
            }
            return TweenAdd(session, found.type, lane, node, port);
        }

        // 노드를 더하는 메뉴를 그 줄의 것으로 띄운다(창의 그 자리에 — 찍어 보려고 둔다). 줄을 비우면 줄을 가리지 않는다.
        public string TweenOpenAddMenu(string lane, Vector2 at)
        {
            var session = ActiveTween;
            if (session == null) return "연출 탭이 아닙니다.";
            OpenTweenAdd(session, _root.worldBound.position + at, lane, "", "");
            return null;
        }

        // 미리보기 무대를 켜고 끈다(재생 막대의 스위치와 같다).
        public string TweenPreview(bool on)
        {
            var session = ActiveTween;
            if (session == null) return "연출 탭이 아닙니다.";
            session.preview = on;
            return null;
        }

        public string TweenLink(string from, string label, string to)
        {
            var session = ActiveTween;
            if (session == null) return "연출 탭이 아닙니다.";
            if (!TweenSource(session, from, label, out var node, out var port, out _, out var error)) return error;
            var target = TweenId(session, to, out error);
            return target == null ? error : EditScene(session, "선 잇기", graph => TweenEdit.Link(graph, node, port, target));
        }

        public string TweenSet(string name, string label, string text)
        {
            var session = ActiveTween;
            if (session == null) return "연출 탭이 아닙니다.";
            var id = TweenId(session, name, out var error);
            return id == null ? error : EditScene(session, "값 고치기", graph => TweenEdit.SetFieldText(graph, id, label, text));
        }

        // 노드 안의 입력 칸에 값을 넣는다(화면의 칸을 거쳐 — 칸의 연결이 도는지 본다).
        public string TweenType(string name, string label, string text)
        {
            var session = ActiveTween;
            if (session == null) return "연출 탭이 아닙니다.";
            var pane = ActivePaneIndex < _flow.childCount ? _flow[ActivePaneIndex] : null;
            var control = pane?.Q(TweenCellName(name))?.Q("input:" + label);
            if (control == null) return $"'{name}'에 '{label}' 칸이 없습니다.";
            try
            {
                switch (control)
                {
                    case FloatField number: number.value = float.Parse(text, System.Globalization.CultureInfo.InvariantCulture); break;
                    case IntegerField count: count.value = int.Parse(text, System.Globalization.CultureInfo.InvariantCulture); break;
                    case TextField words: words.value = text; break;
                    case PopupField<string> pick when pick.choices.Contains(text): pick.value = text; break;
                    case PopupField<string> _: return $"'{text}'은(는) '{label}' 목록에 없습니다.";
                    case Toggle toggle: toggle.value = text == "1" || text == "true" || text == "켬"; break;
                    case FlagsPick flags when flags.TrySet(text): break;
                    case FlagsPick _: return $"'{text}'은(는) '{label}' 목록에 없습니다(여럿이면 쉼표로, 다 끄려면 '없음').";
                    case EnumField choice: choice.value = (Enum)Enum.Parse(choice.value.GetType(), text, true); break;
                    case PopupField<int> open when open.userData is Type list && StoryEnums.TryParse(list, text, out var picked): open.value = picked; break;
                    // 값 단추: 이름으로 고르거나, 숫자를 적으면 '직접' 칸으로.
                    case VisualElement row when row.Q<PopupField<string>>("step-pick") is { } step:
                        if (step.choices.Contains(text)) step.value = text;
                        else
                        {
                            step.value = "직접";
                            row.Q<FloatField>().value = float.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
                        }
                        break;
                    default: return $"'{label}' 칸에는 글자로 넣을 수 없습니다.";
                }
            }
            catch (Exception)
            {
                return $"'{text}'은(는) '{label}' 칸에 맞지 않습니다.";
            }
            return null;
        }

        public string TweenMoveLane(string name, string lane)
        {
            var session = ActiveTween;
            if (session == null) return "연출 탭이 아닙니다.";
            var id = TweenId(session, name, out var error);
            return id == null ? error : EditScene(session, "줄 옮기기", graph => TweenEdit.SetLane(graph, id, lane));
        }

        public string TweenRemove(string name)
        {
            var session = ActiveTween;
            if (session == null) return "연출 탭이 아닙니다.";
            var id = TweenId(session, name, out var error);
            return id == null ? error : TweenDelete(session, id);
        }

        // 클릭 대기 넣기(add: 그 트리거 뒤) · 지우기(del: 그 클릭 대기) — 트리거 메뉴와 같은 일.
        public string TweenClickWait(string verb, string name)
        {
            var session = ActiveTween;
            if (session == null) return "연출 탭이 아닙니다.";
            var id = TweenId(session, name, out var error);
            if (id == null) return error;
            switch (verb)
            {
                case "add": return EditScene(session, "클릭 대기 넣기", graph => TweenEdit.InsertClick(graph, id, out _));
                case "del": return EditScene(session, "클릭 대기 지우기", graph => TweenEdit.RemoveClick(graph, id));
                default: return "tclick add|del <트리거>";
            }
        }

        public string TweenPick(string name)
        {
            var session = ActiveTween;
            if (session == null) return "연출 탭이 아닙니다.";
            if (string.IsNullOrEmpty(name))
            {
                session.picked = "";
                return null;
            }
            var id = TweenId(session, name, out var error);
            if (id != null) session.picked = id;
            return error;
        }

        // 재생 막대: play · back(되감기) · pause · pass · home(처음) · seek <초> · speed <배> · from <이름>.
        public string TweenControl(string verb, string value)
        {
            var session = ActiveTween;
            if (session?.playback == null) return "연출 탭이 아닙니다.";
            var playback = session.playback;
            float number = 0f;
            var numeric = float.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out number);
            switch (verb)
            {
                case "play":
                    playback.Speed = Mathf.Abs(playback.Speed);
                    playback.Play();
                    break;
                case "back":
                    playback.Speed = -Mathf.Abs(playback.Speed);
                    playback.Play();
                    break;
                case "pause":
                    playback.Pause();
                    break;
                case "pass":
                    playback.Speed = Mathf.Abs(playback.Speed);
                    playback.Pass();
                    break;
                case "click":
                    TweenClickOnce(session);
                    break;
                case "home":
                    playback.Pause();
                    playback.Seek(0f);
                    break;
                case "seek":
                    if (!numeric) return "seek <초>";
                    playback.Pause();
                    playback.Seek(number);
                    break;
                case "speed":
                    if (!numeric || number <= 0f) return "speed <배>";
                    playback.Speed = playback.Speed < 0f ? -number : number;
                    break;
                case "from":
                {
                    var id = TweenId(session, value, out var error);
                    if (id == null) return error;
                    var failed = TweenPlayFrom(session, id);
                    if (failed != null) return failed;
                    break;
                }
                default:
                    return "play | back | pause | pass | home | seek <초> | speed <배> | from <이름>";
            }
            ShowTweens(session);
            return null;
        }

        public string TweenFollow(string name, string label)
        {
            var session = ActiveTween;
            if (session == null) return "연출 탭이 아닙니다.";
            for (int i = 0; i < session.board.triggers.Count; i++)
            {
                if (TriggerKey(i) != name) continue;
                var option = session.board.triggers[i].options.FirstOrDefault(o => o.label == label);
                if (option == null) return $"'{name}'에 그 길이 없습니다({string.Join(" | ", session.board.triggers[i].options.Select(o => o.label))}).";
                session.follow[session.board.triggers[i].Id] = option.port;
                return null;
            }
            return $"없는 트리거 '{name}'";
        }

        public string TweenAddLane(string name)
        {
            var session = ActiveTween;
            if (session == null) return "연출 탭이 아닙니다.";
            Undo.RecordObject(session.scene, "연출 · 줄 더하기");
            var error = TweenEdit.AddLane(session.scene, name);
            EditorUtility.SetDirty(session.scene);
            _signature = null;
            return error;
        }

        // 지금 상태를 글로(요청 파일의 결과에 적는다).
        // 플레이어의 클릭 한 번. 바리게이트를 넘기면 앞으로 재생한다.
        static void TweenClickOnce(TweenSession session)
        {
            var playback = session.playback;
            if (playback == null) return;
            if (playback.Barrier != null) playback.Speed = Mathf.Abs(playback.Speed);
            session.clicked = playback.Click();
        }

        public string TweenReport()
        {
            var session = ActiveTween;
            if (session?.playback == null) return "연출 탭이 아닙니다.";
            var playback = session.playback;
            var state = playback.Frame(session.carried).State;
            var actors = string.Join(", ", state.actors.Select(a => $"{a.id}(x {a.x:0.###} y {a.y:0.###} 크기 {a.scale:0.###} 회전 {a.rotation:0.#} 투명도 {a.alpha:0.###}{(string.IsNullOrEmpty(a.expression) ? "" : " 표정 " + a.expression)})"));
            var cuts = string.Join(", ", state.frames.Select(f => $"컷 {f.id}(크기 {f.scale:0.###} 투명도 {f.alpha:0.###}" + string.Concat(f.contents.Select(c => $" · {c.id} x {c.x:0.###} y {c.y:0.###} 크기 {c.scale:0.###} 투명도 {c.alpha:0.###}")) + ")"));
            return $"{playback.Time:0.###}/{playback.Track.Length:0.###}초 · {(playback.Playing ? "재생" : "정지")} · {playback.Speed:0.##}배" + (playback.Barrier != null ? $" · 바리게이트 {playback.Barrier.Label}" : "")
                + $" · 클릭 {ClickName(session.clicked)}" + (playback.Blocked > 0f ? $"(막힘 {playback.Blocked:0.##}초)" : "")
                + (actors.Length > 0 ? " · " + actors : "") + (cuts.Length > 0 ? " · " + cuts : "");
        }

        static string ClickName(TweenClick click)
        {
            switch (click)
            {
                case TweenClick.Cooldown: return "막힘";
                case TweenClick.Locked: return "받지 않음(넘길 수 없는 트윈)";
                case TweenClick.Skipped: return "건너뜀";
                case TweenClick.Passed: return "넘김";
                default: return "-";
            }
        }
    }
}
