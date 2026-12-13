// 씬 모니터 — 플로우 화면. 노드 배치를 고치는 곳.
// 창: 플로우 화면을 위아래로 나눠 여러 개 띄운다(그래프가 좌우로 뻗으므로). 창마다 탭(첫 탭 = 메인 플로우, 나머지 = 연 폴더) · 확대 축소 · 펴짐 상태를 따로 든다.
// 폴더: 노드를 묶어 정리한다. 접힌 폴더는 한 칸(폴더 칸)으로 보이고, 펴면 안의 노드가 줄에 그대로 선다(위에 폴더 이름 띠). 폴더 안에 폴더를 얼마든지 둔다.
// 만들기: 노드(와 그 바로 뒤의 선)에 올리면 그 선이 ＋가 된다 — ＋에 올리면 '새 요소 추가' 칸이 미리 보이고, 누르면 '새 노드' · '새 폴더'를 고른다.
// 옮기기: 고른 것을 끌어다 놓는다(선 = 그 사이에 끼움 · 폴더 칸 = 그 폴더에 담음). 고른 채로 선에 올려 ＋를 눌러도 된다(놓일 모습이 미리 보인다).
//   고른 갈림길의 곁가지(줄을 따라가지 않는 다른 길로만 닿는 노드)는 고르지 않아도 함께 간다. 제자리(고른 것의 바로 앞뒤)는 반응하지 않는다.
// 지도 에셋을 고치는 일은 SceneMonitorFlow.cs의 FlowEdit이 한다(이 파일은 그리기와 누르기만).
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
    // 그래프 하나를 그릴 때 창이 넘기는 것(없는 것은 그 조작이 없다 — 테스트 · 보기만 하는 곳).
    public sealed class FlowGraphOptions
    {
        // 고른 칸(노드 ID · 폴더 칸 ID).
        public ICollection<string> picked = new List<string>();
        // 고른 것에 딸려 가는 곁가지 칸.
        public ICollection<string> carried = new List<string>();
        // 옮길 때 미리 보일 칸들(종류 · 이름).
        public List<KeyValuePair<string, string>> ghosts;
        // 칸을 눌렀다: 칸 · 그 줄 · 두 번 누름 · 더하기(Ctrl/Cmd) · 범위(Shift).
        public Action<FlowNode, FlowRow, bool, bool, bool> pick;
        // 칸에서 마우스를 눌렀다(끌기의 시작일 수 있다): 칸 · 누른 곳.
        public Action<FlowNode, Vector2> grab;
        // 펴짐 · 접힘이 바뀌었다.
        public Action changed;
        // 고른 것을 그 자리에 놓는다(고른 것이 있을 때만 준다).
        public Action<FlowSlot> slot;
        // 그 자리가 제자리인지(반응하지 않는다).
        public Func<FlowSlot, bool> blocked;
        // 고른 것을 그 폴더에 담는다.
        public Action<string> into;
        // 고른 것 없이 ＋를 눌렀다: 자리 · ＋(메뉴가 뜰 곳) · 메뉴가 닫히면 부를 것.
        public Action<FlowSlot, VisualElement, Action> add;
        // 선을 끊는다.
        public Action<FlowBranch> cut;
        // 빈 곳을 눌렀다(고르기 풀기).
        public Action clear;
        // Ctrl/Cmd + 휠.
        public Action<float> zoomBy;
        public float zoom = 1f;
        public bool fill;
        public bool enters;
    }

    // 그린 선 하나(맨 밑 겹이 그린다). down = 갈림길에서 아랫줄로 내려가는 선(from의 6시에서 출발).
    public sealed class FlowWire
    {
        public VisualElement from;
        public VisualElement to;
        public bool down;
        public bool strong;
        public bool hidden;
        public bool ghost;
    }

    // 놓을 수 있는 곳 하나(요소의 userData에 든다): 올렸을 때 · 떠났을 때 · 눌렀을 때(놓았을 때). drop = 끌어다 놓을 수 있다.
    public sealed class FlowSpot
    {
        public Action show;
        public Action hide;
        public Action press;
        public bool drop;
    }

#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed partial class SceneMonitorWindow
    {
        const int MaxPanes = 4;
        public const float ZoomMin = 0.4f;
        public const float ZoomMax = 1.6f;
        public const string FlowPaneClass = "sm-flow-pane";
        public const string FlowTabClass = "sm-flow-tab";
        public const string FlowSlotClass = "sm-flow-slot";
        public const string FlowGroupClass = "sm-flow-group";
        public const string FlowGhostClass = "sm-flow-ghost";
        public const string FlowMenuClass = "sm-flow-menu";
        const string MainTab = "메인 플로우";
        const float DragStartDistance = 6;

        readonly List<FlowPane> _panes = new List<FlowPane> { new FlowPane() };
        int _pane;
        // 플로우 화면에서 고른 칸(고른 차례). 창 사이에 함께 쓴다 — 한 창에서 고르고 다른 창의 자리에 놓는다.
        readonly List<string> _picked = new List<string>();
        // 고른 창(곁가지는 그 창에 보이는 모습으로 정한다) · 고른 것에 딸린 곁가지 · 제자리인지 · 미리 보일 칸.
        int _pickPane;
        readonly List<string> _carried = new List<string>();
        Func<FlowSlot, bool> _blocked;
        List<KeyValuePair<string, string>> _ghosts;

        FlowPane ActivePane => _panes[Mathf.Clamp(_pane, 0, _panes.Count - 1)];
        public FlowFolds Folds => ActivePane.Current;
        public IReadOnlyList<FlowPane> Panes => _panes;
        public IReadOnlyList<string> Picked => _picked;
        public IReadOnlyList<string> Carried => _carried;
        bool Designing => _page != null && _page.key == SceneMonitor.DesignKey;

        // ── 그리기 ───────────────────────────────────────────────

        void DrawFlow(MonitorPage page)
        {
            CloseMenu();
            var map = page.map;
            if (map == null)
            {
                _flow.Add(Faint(page.status));
                _bottom.Add(RenderInspector(page, null, null));
                return;
            }
            LoadFlowView(map);
            _tweenViews.Clear();
            foreach (var pane in _panes) pane.Prune(map);
            _picked.RemoveAll(id => FlowMaps.IsGroup(id) ? map.Folder(FlowMaps.FolderId(id)) == null : map.Find(id) == null);
            Carry(map);
            for (int i = 0; i < _panes.Count; i++) _flow.Add(RenderFlowPane(page, i));
            _bottom.Add(FlowPane.IsScene(ActivePane.Scope) ? TweenInspector(page) : FlowInspector(page));
            SaveFlowView();
        }

        // 고른 것에 딸린 것을 다시 센다: 곁가지 · 제자리 · 미리 보일 칸.
        void Carry(MonitorMap map)
        {
            _carried.Clear();
            _blocked = null;
            _ghosts = null;
            if (_picked.Count == 0) return;
            var from = _panes[Mathf.Clamp(_pickPane, 0, _panes.Count - 1)];
            var shown = from.Shown;
            _carried.AddRange(FlowMaps.Sides(FlowMaps.View(map, from.Scope, shown), shown, _picked));
            var graph = (map.asset as StoryMapAsset)?.graph;
            if (graph != null) _blocked = FlowEdit.InPlace(graph, _picked.Concat(_carried));
            _ghosts = new List<KeyValuePair<string, string>>();
            const int Shown = 3;
            foreach (var id in _picked.Take(_picked.Count > Shown ? Shown - 1 : Shown))
            {
                var folder = map.Folder(FlowMaps.FolderId(id));
                var node = map.Find(id);
                _ghosts.Add(folder != null ? new KeyValuePair<string, string>("폴더", folder.name) : new KeyValuePair<string, string>(node?.kind ?? "노드", node?.name ?? ""));
            }
            if (_picked.Count > Shown) _ghosts.Add(new KeyValuePair<string, string>("", $"… 외 {_picked.Count - Shown + 1}개"));
            if (_carried.Count > 0)
            {
                var last = _ghosts[_ghosts.Count - 1];
                _ghosts[_ghosts.Count - 1] = new KeyValuePair<string, string>((last.Key.Length > 0 ? last.Key + " · " : "") + $"곁가지 {_carried.Count}개 함께", last.Value);
            }
        }

        VisualElement RenderFlowPane(MonitorPage page, int index)
        {
            var pane = _panes[index];
            var map = page.map;
            var folds = pane.Shown;
            var view = FlowMaps.View(map, pane.Scope, folds);

            var root = Gs.Col();
            root.AddToClassList(FlowPaneClass);
            root.style.flexGrow = 1;
            root.style.flexBasis = 0;
            root.style.minHeight = 0;
            if (index > 0)
            {
                root.style.marginTop = 8;
                root.style.paddingTop = 8;
                root.style.borderTopWidth = 1;
                root.style.borderTopColor = Gs.WithAlpha(Gs.Text, 0.14f);
            }
            root.RegisterCallback<PointerDownEvent>(_ => _pane = index, TrickleDown.TrickleDown);

            var head = Gs.Row();
            head.style.alignItems = Align.Center;
            head.style.flexShrink = 0;
            for (int t = 0; t < pane.tabs.Count; t++) head.Add(TabView(map, index, t));
            head.Add(Gs.Spacer());
            // 연출 탭: 트윈 화면(타임라인 · 그래프 토글과 지도의 버튼은 없다).
            var tween = FlowPane.IsScene(pane.Scope);
            if (tween)
            {
                var origin = new GsButton("원점", () => { var why = TweenHome(index); if (why != null) Report(why); }, GsButtonKind.Ghost);
                origin.tooltip = "지금 재생 위치의 트리거(멈춰 있으면 고른 노드, 없으면 처음)가 왼쪽에 오게 돌아갑니다.";
                head.Add(origin);
                head.Add(Gs.HSpace(10));
            }
            else
            {
                head.Add(ModeToggle(index));
                head.Add(Gs.HSpace(10));
            }
            if (pane.graph && !tween)
            {
                var arrange = new GsButton("자동 정렬", () => Report(ArrangePane(index)), GsButtonKind.Ghost);
                arrange.tooltip = "이 탭의 노드를 타임라인 모양으로 다시 놓고 전체가 보이게 맞춥니다. 되돌리기는 Ctrl/Cmd + Z.";
                head.Add(arrange);
                var home = new GsButton("전체 보기", () => FitPane(index, ZoomMin), GsButtonKind.Ghost);
                home.tooltip = "이 탭의 노드가 모두 보이게 화면 자리와 배율을 맞춥니다(휠 · 가운데 버튼 끌기 · Alt + 끌기 = 옮기기, Ctrl/Cmd + 휠 = 확대 축소).";
                head.Add(home);
                var origin = new GsButton("원점", () => { var why = HomePane(index); if (why != null) Report(why); }, GsButtonKind.Ghost);
                origin.tooltip = "지금 노드(없으면 처음 노드)가 화면 한가운데에 오게 돌아갑니다. 화면을 멀리 옮겨 길을 잃었을 때 씁니다.";
                head.Add(origin);
                head.Add(Gs.HSpace(10));
            }
            if (map.playing && !pane.graph && !tween)
            {
                var follow = Gs.Row();
                follow.style.alignItems = Align.Center;
                follow.tooltip = "켜 두면 손대지 않은 갈림길이 지나온 길 · 지금 값으로 갈 길을 따라 펴집니다.";
                follow.Add(new GsSwitch(folds.follow));
                var text = Faint("지금 길 따라가기");
                text.style.marginLeft = 6;
                follow.Add(text);
                follow.RegisterCallback<ClickEvent>(_ =>
                {
                    folds.follow = !folds.follow;
                    Refresh(true);
                });
                head.Add(follow);
                head.Add(Gs.HSpace(10));
            }
            if (!pane.graph && !tween)
            {
                var single = new GsButton("한 줄로", () =>
                {
                    folds.Reset();
                    Refresh(true);
                }, GsButtonKind.Ghost);
                single.tooltip = "모든 갈림길을 한 갈래로 되돌립니다.";
                head.Add(single);
                var all = new GsButton("모두 펼치기", () =>
                {
                    folds.ExpandAll(view);
                    Refresh(true);
                }, GsButtonKind.Ghost);
                all.tooltip = "모든 갈림길의 모든 길을 폅니다.";
                head.Add(all);
                head.Add(Gs.HSpace(10));
            }

            var smaller = new GsButton("−", () => SetZoom(index, pane.Zoom - 0.1f), GsButtonKind.Ghost);
            smaller.tooltip = "축소(Ctrl/Cmd + 휠).";
            head.Add(smaller);
            var size = new GsButton(Mathf.RoundToInt(pane.Zoom * 100) + "%", () => SetZoom(index, 1f), GsButtonKind.Ghost);
            size.tooltip = "누르면 100%로 되돌립니다.";
            head.Add(size);
            var bigger = new GsButton("+", () => SetZoom(index, pane.Zoom + 0.1f), GsButtonKind.Ghost);
            bigger.tooltip = "확대(Ctrl/Cmd + 휠).";
            head.Add(bigger);
            head.Add(Gs.HSpace(10));
            if (_panes.Count < MaxPanes)
            {
                var split = new GsButton("창 나누기", () => SplitPane(index), GsButtonKind.Ghost);
                split.tooltip = "지금 보는 것을 아래에 창 하나 더 띄웁니다. 한 창에서 고른 노드를 다른 창의 자리에 놓을 수 있습니다.";
                head.Add(split);
            }
            if (_panes.Count > 1)
            {
                var close = new GsButton("창 닫기", () => ClosePane(index), GsButtonKind.Ghost);
                head.Add(close);
            }
            root.Add(head);
            if (tween)
            {
                RenderTweenPane(index, map, root);
                return root;
            }
            if (pane.graph)
            {
                root.Add(RenderGraphPane(index, view));
                return root;
            }

            root.Add(RenderFlowGraph(view, folds, new FlowGraphOptions
            {
                picked = _picked, carried = _carried, ghosts = _ghosts, blocked = _blocked, zoom = pane.zoom, fill = true, enters = !Designing,
                pick = (node, row, twice, add, range) => PickNode(index, node, row, twice, add, range),
                grab = (node, at) => Grab(index, node, at),
                changed = () => Refresh(true),
                slot = _picked.Count > 0 ? s => Report(MovePicked(s)) : (Action<FlowSlot>)null,
                into = folder => Report(IntoPicked(folder)),
                add = OpenAddMenu,
                cut = branch => Report(EditMap("선 끊기", graph => FlowEdit.Cut(graph, branch.from, branch.fromPort))),
                clear = () =>
                {
                    if (_picked.Count == 0) return;
                    _picked.Clear();
                    Refresh(true);
                },
                zoomBy = delta => SetZoom(index, pane.zoom + delta),
            }));
            return root;
        }

        // 탭 하나: 첫 탭은 지도 전체(닫지 못한다), 나머지는 연 폴더.
        VisualElement TabView(MonitorMap map, int paneIndex, int tabIndex)
        {
            var pane = _panes[paneIndex];
            var scope = pane.tabs[tabIndex];
            var active = pane.active == tabIndex;
            var tab = Gs.Row();
            tab.AddToClassList(FlowTabClass);
            tab.style.alignItems = Align.Center;
            tab.style.paddingLeft = 10;
            tab.style.paddingRight = scope.Length > 0 ? 4 : 10;
            tab.style.paddingTop = tab.style.paddingBottom = 4;
            tab.style.marginRight = 4;
            tab.style.borderBottomWidth = 2;
            tab.style.borderBottomColor = active ? Gs.Accent : new Color(0, 0, 0, 0);
            var scene = FlowPane.IsScene(scope) ? map.Find(FlowPane.SceneNode(scope)) : null;
            tab.tooltip = scene != null ? "연출 — '" + scene.name + "'의 트리거와 트윈" : scope.Length > 0 ? "폴더 " + map.PathOf(scope) : "지도 " + map.id + " 전체";
            if (FlowPane.IsLoose(scope)) tab.tooltip = "연출 — 지도에 없는 시험 장면 '" + FlowPane.LooseName(scope) + "'";
            var text = Gs.Label(FlowPane.IsLoose(scope) ? "연출 · 시험 " + FlowPane.LooseName(scope) : scene != null ? "연출 · " + scene.name : scope.Length > 0 ? map.Folder(scope)?.name ?? "" : MainTab);
            text.style.fontSize = 12;
            text.style.unityFontStyleAndWeight = active ? FontStyle.Bold : FontStyle.Normal;
            text.style.color = Gs.WithAlpha(Gs.Text, active ? 1f : 0.55f);
            tab.Add(text);
            tab.RegisterCallback<ClickEvent>(e =>
            {
                e.StopPropagation();
                _pane = paneIndex;
                pane.active = tabIndex;
                Refresh(true);
            });
            if (scope.Length > 0)
            {
                var close = Gs.Label("×");
                close.style.fontSize = 13;
                close.style.marginLeft = 6;
                close.style.paddingLeft = close.style.paddingRight = 4;
                close.style.color = Gs.WithAlpha(Gs.Text, 0.5f);
                close.tooltip = "탭을 닫습니다.";
                close.RegisterCallback<ClickEvent>(e =>
                {
                    e.StopPropagation();
                    pane.Close(tabIndex);
                    Refresh(true);
                });
                tab.Add(close);
            }
            return tab;
        }

        // 그래프: 줄마다 노드가 왼쪽에서 오른쪽으로. 떨어진 조각은 아래에 따로 선다. 테스트가 돌려 보려고 밖에 열어 둔다.
        //   선: 맨 밑 겹(FlowWire)에 그림으로 그린다 — 줄 안의 선은 상자 옆에서 옆으로, 갈림길의 선은 갈림길 상자의 6시에서 내려와 아랫줄의 첫 칸으로 꺾인다.
        //   자리: 노드 + 그 바로 뒤의 선이 한 덩이다. 올리면 그 선이 ＋가 되고, ＋에 올리면 놓일 것이 미리 보인다(뒤의 칸이 밀린다).
        public static VisualElement RenderFlowGraph(MonitorMap view, FlowFolds folds, FlowGraphOptions o = null)
        {
            o = o ?? new FlowGraphOptions();
            var scroll = new ScrollView(ScrollViewMode.VerticalAndHorizontal);
            if (o.fill)
            {
                scroll.style.flexGrow = 1;
                scroll.style.minHeight = 0;
            }
            else scroll.style.maxHeight = 250;
            if (o.clear != null) scroll.RegisterCallback<ClickEvent>(_ => o.clear());
            if (o.zoomBy != null)
                scroll.RegisterCallback<WheelEvent>(e =>
                {
                    if (!e.ctrlKey && !e.commandKey) return;
                    o.zoomBy(e.delta.y < 0 ? 0.1f : -0.1f);
                    e.StopPropagation();
                }, TrickleDown.TrickleDown);

            var canvas = Gs.Col();
            var wires = new List<FlowWire>();
            var layer = new VisualElement { pickingMode = PickingMode.Ignore };
            layer.style.position = Position.Absolute;
            layer.style.left = layer.style.top = layer.style.right = layer.style.bottom = 0;
            layer.generateVisualContent += context => PaintWires(context, layer, wires);
            canvas.Add(layer);
            canvas.RegisterCallback<GeometryChangedEvent>(_ => layer.MarkDirtyRepaint());

            var rows = FlowLayout.Rows(view, folds);
            var picked = o.picked ?? new List<string>();
            var moving = o.slot != null && picked.Count > 0;
            var adding = !moving && o.add != null;
            // 칸마다 위에 띠 한 줄(폴더의 선 표시 자리)을 늘 둔다 — 폴더가 생기거나 펴져도 줄이 내려가지 않는다.
            var strips = true;
            var top = strips ? StripHeight : 0f;
            var lines = new Dictionary<FlowRow, VisualElement>();
            var boxes = new Dictionary<FlowRow, List<VisualElement>>();
            var firsts = new Dictionary<FlowRow, VisualElement>();
            var entries = new Dictionary<FlowRow, FlowWire>();

            // 그 줄의 그 칸(from) 뒤에 선 것 — 같은 줄의 뒤 칸과, 그 칸들에서 갈라진 아랫줄 — 을 옆으로 민다.
            void Shift(FlowRow row, VisualElement from, int index, float by)
            {
                var line = lines[row];
                for (int c = line.IndexOf(from) + 1; c < line.childCount; c++)
                    if (!line[c].ClassListContains(FlowGhostClass))
                        line[c].style.translate = new Translate(by, 0);
                foreach (var other in rows)
                    for (var r = other; r.parent != null; r = r.parent)
                        if (r.parent == row && r.parentIndex > index)
                        {
                            lines[other].style.translate = new Translate(by, 0);
                            break;
                        }
                layer.MarkDirtyRepaint();
            }

            // 자리 하나: holder(＋가 설 칸)에 ＋를 숨겨 두고, areas에 올리면 보인다. ＋에 올리면 놓일 것을 미리 보인다.
            //   wire = 그 자리의 선(hide면 ＋가 보이는 동안 감춘다 · 아니면 미리보기가 뜬 동안 미리보기로 이어 둔다). next = 뒤에 오는 것(미리보기에서 선을 이을 곳).
            void Spot(FlowRow row, int index, VisualElement holder, float plusLeft, FlowSlot slot, FlowWire wire, bool hide, VisualElement next, string where, params VisualElement[] areas)
            {
                if (slot == null || (!moving && !adding)) return;
                // 제자리(고른 것의 바로 앞뒤)는 반응하지 않는다.
                if (moving && o.blocked != null && o.blocked(slot)) return;
                var line = lines[row];
                var plus = PlusMark();
                plus.style.position = Position.Absolute;
                plus.style.left = plusLeft;
                plus.style.top = top + (FlowBoxHeight - PlusSize) / 2;
                plus.style.visibility = Visibility.Hidden;
                plus.tooltip = (moving ? "고른 것을 여기로 옮깁니다 — " : "여기에 새 노드 · 새 폴더를 만듭니다 — ") + where;
                holder.Add(plus);

                var ghosts = new List<VisualElement>();
                var ghostWires = new List<FlowWire>();
                VisualElement target = null;
                var hover = 0;
                var held = false;
                var shown = false;

                void ShowPlus()
                {
                    plus.style.visibility = Visibility.Visible;
                    if (wire != null && hide) wire.hidden = true;
                    layer.MarkDirtyRepaint();
                }

                void HidePlus()
                {
                    if (held || shown || hover > 0) return;
                    plus.style.visibility = Visibility.Hidden;
                    if (wire != null && hide) wire.hidden = false;
                    layer.MarkDirtyRepaint();
                }

                void ShowGhost()
                {
                    if (shown) return;
                    shown = true;
                    var texts = moving && o.ghosts != null && o.ghosts.Count > 0 ? o.ghosts : new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("", NewElement) };
                    var x = holder.layout.xMax;
                    VisualElement before = null;
                    for (int k = 0; k < texts.Count; k++)
                    {
                        var ghost = Ghost(texts[k].Key, texts[k].Value, moving, top);
                        ghost.style.left = x + k * FlowPitch;
                        line.Add(ghost);
                        ghosts.Add(ghost);
                        if (before != null) ghostWires.Add(new FlowWire { from = before, to = ghost.ElementAt(0), ghost = true });
                        before = ghost.ElementAt(0);
                    }
                    if (next != null) ghostWires.Add(new FlowWire { from = before, to = next, ghost = true });
                    wires.AddRange(ghostWires);
                    if (wire != null && !hide)
                    {
                        target = wire.to;
                        wire.to = ghosts[0].ElementAt(0);
                    }
                    Shift(row, holder, index, ghosts.Count * FlowPitch);
                }

                void HideGhost()
                {
                    if (!shown || held) return;
                    shown = false;
                    foreach (var ghost in ghosts) ghost.RemoveFromHierarchy();
                    foreach (var ghostWire in ghostWires) wires.Remove(ghostWire);
                    ghosts.Clear();
                    ghostWires.Clear();
                    if (target != null) wire.to = target;
                    target = null;
                    Shift(row, holder, index, 0);
                    HidePlus();
                }

                void Press()
                {
                    if (moving)
                    {
                        o.slot(slot);
                        return;
                    }
                    ShowPlus();
                    ShowGhost();
                    held = true;
                    o.add(slot, plus, () =>
                    {
                        held = false;
                        HideGhost();
                        HidePlus();
                    });
                }

                foreach (var area in areas)
                {
                    area.RegisterCallback<MouseEnterEvent>(_ =>
                    {
                        hover++;
                        ShowPlus();
                    });
                    area.RegisterCallback<MouseLeaveEvent>(_ =>
                    {
                        hover = Mathf.Max(0, hover - 1);
                        HidePlus();
                    });
                }
                plus.RegisterCallback<MouseEnterEvent>(_ => ShowGhost());
                plus.RegisterCallback<MouseLeaveEvent>(_ => HideGhost());
                plus.RegisterCallback<ClickEvent>(e =>
                {
                    e.StopPropagation();
                    Press();
                });
                var spot = new FlowSpot
                {
                    drop = moving, press = Press,
                    show = () =>
                    {
                        ShowPlus();
                        ShowGhost();
                    },
                    hide = () =>
                    {
                        HideGhost();
                        HidePlus();
                    },
                };
                holder.name = SlotName(slot);
                foreach (var area in areas)
                    if (area.userData == null)
                        area.userData = spot;
            }

            // 선 위에서 오른쪽을 누르면 끊는다.
            void Cuttable(VisualElement holder, FlowBranch link)
            {
                if (o.cut == null || link == null || link.from.Length == 0) return;
                holder.RegisterCallback<ContextClickEvent>(e =>
                {
                    e.StopPropagation();
                    var menu = new GenericMenu();
                    menu.AddItem(new GUIContent("선 끊기"), false, () => o.cut(link));
                    menu.ShowAsContext();
                });
            }

            FlowSlot SlotOf(FlowBranch link, string folder) => link == null || link.from.Length == 0 ? null : new FlowSlot { after = link.from, port = link.fromPort, folder = folder ?? "" };

            if (rows.Count == 0)
            {
                var none = Faint(view.scope.Length > 0 ? "이 폴더는 비어 있습니다." : "이 지도에는 시작 노드에서 이어진 노드가 없습니다.");
                none.style.marginTop = 10;
                canvas.Add(none);
            }
            var looseShown = false;
            foreach (var row in rows)
            {
                if (row.loose && !looseShown)
                {
                    looseShown = true;
                    var caption = Faint("떨어진 조각 — 시작에서 이어지지 않은 노드");
                    caption.style.marginTop = rows[0] == row ? 8 : 20;
                    canvas.Add(caption);
                }
                var line = Gs.Row();
                line.style.alignItems = Align.FlexStart;
                line.style.marginLeft = row.indent * FlowPitch;
                line.style.marginTop = 10;
                line.style.flexShrink = 0;
                line.RegisterCallback<GeometryChangedEvent>(_ => layer.MarkDirtyRepaint());
                lines[row] = line;
                var rowBoxes = boxes[row] = new List<VisualElement>();
                var cells = new List<VisualElement>();
                canvas.Add(line);

                // 갈림길 아래의 줄: 머리 칸(갈림길에서 내려온 선이 꺾여 들어오는 자리 — 길 이름이 선 위에 적힌다).
                VisualElement lead = null;
                if (row.entry != null)
                {
                    lead = new VisualElement();
                    lead.style.width = FlowPitch;
                    lead.style.height = top + FlowBoxHeight;
                    lead.style.flexShrink = 0;
                    var name = Gs.Label((row.entry.taken ? "✓ " : row.entry.likely ? "▶ " : "") + row.lead);
                    name.pickingMode = PickingMode.Ignore;
                    name.style.position = Position.Absolute;
                    name.style.left = FlowCell / 2 + 10;
                    name.style.top = top + FlowBoxHeight / 2 - 18;
                    name.style.fontSize = 11;
                    name.style.color = row.entry.taken || row.entry.likely ? Gs.Accent : Gs.WithAlpha(Gs.Text, 0.7f);
                    lead.Add(name);
                    line.Add(lead);
                }

                for (int i = 0; i < row.nodes.Count; i++)
                {
                    var node = row.nodes[i];
                    var before = i > 0 ? row.nodes[i - 1] : null;
                    var runStart = before == null || before.group || before.groupId != node.groupId;
                    var state = picked.Contains(node.id) ? 2 : o.carried != null && o.carried.Contains(node.id) ? 1 : 0;
                    var cell = FlowNodeView(view, node, row, folds, state, strips, runStart, o, out var box);
                    // 폴더 칸 · 빈 자리에 끌어다 놓으면 그 폴더에 담긴다.
                    if (moving && o.into != null && (node.group || node.holder) && state == 0)
                    {
                        var folder = node.group ? node.groupId : node.folder;
                        var frame = box;
                        cell.name = IntoName(folder);
                        cell.userData = new FlowSpot
                        {
                            drop = true, press = () => o.into(folder),
                            show = () => Outline(frame, Gs.Accent, 8, 2),
                            hide = () => Outline(frame, Gs.WithAlpha(Gs.Text, 0.3f), 8, 1),
                        };
                    }
                    line.Add(cell);
                    cells.Add(cell);
                    rowBoxes.Add(box);
                    if (i + 1 < row.nodes.Count) line.Add(LinkCell(node, row.nodes[i + 1], strips));
                }
                // 줄 끝: 이미 그려진 노드 · 범위 밖으로 가는 선이면 그 이름, 아니면 선이 빈 점 뒤의 자리.
                Label tail = null;
                VisualElement tailCell = null;
                if (row.tail.Length > 0)
                {
                    if (row.nodes.Count > 0)
                    {
                        tailCell = LinkCell(null, null, strips);
                        line.Add(tailCell);
                    }
                    tail = Gs.Label(row.tail);
                    tail.style.flexShrink = 0;
                    tail.style.marginTop = top + FlowBoxHeight / 2 - 9;
                    tail.style.marginLeft = 2;
                    tail.style.fontSize = 12;
                    tail.style.color = Gs.WithAlpha(Gs.Text, 0.5f);
                    tail.tooltip = "이 길은 이미 그려진 노드(또는 이 폴더 밖의 노드)로 이어집니다.";
                    line.Add(tail);
                }
                else if (row.nodes.Count > 0)
                {
                    tailCell = LinkCell(null, null, strips);
                    line.Add(tailCell);
                }
                firsts[row] = rowBoxes.Count > 0 ? rowBoxes[0] : tail;

                // 선과 자리.
                var children = line.Children().ToList();
                for (int i = 0; i + 1 < row.nodes.Count; i++)
                {
                    var link = i < row.links.Count ? row.links[i] : null;
                    var wire = new FlowWire { from = rowBoxes[i], to = rowBoxes[i + 1], strong = link != null && link.taken };
                    wires.Add(wire);
                    var holder = children[children.IndexOf(cells[i]) + 1];
                    Cuttable(holder, link);
                    Spot(row, i, holder, (FlowGap - PlusSize) / 2, SlotOf(link, row.nodes[i].folder), wire, true, rowBoxes[i + 1],
                        $"'{row.nodes[i].name}'와(과) '{row.nodes[i + 1].name}' 사이", cells[i], holder);
                }
                if (row.nodes.Count > 0 && tailCell != null)
                {
                    var last = row.nodes[row.nodes.Count - 1];
                    var at = row.nodes.Count - 1;
                    if (tail != null)
                    {
                        var wire = new FlowWire { from = rowBoxes[at], to = tail, strong = row.tailLink != null && row.tailLink.taken };
                        wires.Add(wire);
                        Cuttable(tailCell, row.tailLink);
                        Spot(row, at, tailCell, (FlowGap - PlusSize) / 2, SlotOf(row.tailLink, last.folder), wire, true, tail, $"'{last.name}' 뒤", cells[at], tailCell);
                    }
                    else
                    {
                        // 끝 노드에 선이 빈 나가는 점이 있으면 그 뒤에 붙인다.
                        var free = last.Wired.Count > 0 ? null : last.outs.FirstOrDefault(b => !b.Wired && b.outside.Length == 0);
                        Spot(row, at, tailCell, (FlowGap - PlusSize) / 2, SlotOf(free, last.folder), null, true, null, $"'{last.name}' 뒤", cells[at], tailCell);
                    }
                }
                if (lead != null && firsts[row] != null && row.parent != null && boxes.TryGetValue(row.parent, out var above) && row.parentIndex >= 0 && row.parentIndex < above.Count)
                {
                    var wire = new FlowWire { from = above[row.parentIndex], to = firsts[row], down = true, strong = row.entry.taken };
                    wires.Add(wire);
                    entries[row] = wire;
                    Cuttable(lead, row.entry);
                    var fork = row.parent.nodes[row.parentIndex];
                    Spot(row, -1, lead, FlowPitch - PlusSize - 24, SlotOf(row.entry, fork.folder), wire, false, firsts[row], $"'{fork.name}'의 '{row.lead}' 길 맨 앞", lead);
                }
            }
            if (moving)
            {
                var loose = Gs.Label("＋ 여기에 떼어 두기");
                loose.AddToClassList(FlowSlotClass);
                loose.name = SlotName(new FlowSlot());
                loose.style.alignSelf = Align.FlexStart;
                loose.style.marginTop = 18;
                loose.style.fontSize = 12;
                loose.style.paddingLeft = loose.style.paddingRight = 10;
                loose.style.paddingTop = loose.style.paddingBottom = 4;
                loose.style.color = Gs.Accent;
                Outline(loose, Gs.WithAlpha(Gs.Accent, 0.6f), 9);
                loose.tooltip = view.scope.Length > 0 ? "고른 것을 선 없이 이 폴더에 둡니다(떨어진 조각). 끌어다 놓아도 됩니다." : "고른 것을 선 없이 맨 바깥에 둡니다(떨어진 조각). 끌어다 놓아도 됩니다.";
                Action detach = () => o.slot(new FlowSlot { folder = view.scope });
                loose.userData = new FlowSpot
                {
                    drop = true, press = detach,
                    show = () => loose.style.backgroundColor = Gs.WithAlpha(Gs.Accent, 0.18f),
                    hide = () => loose.style.backgroundColor = new Color(0, 0, 0, 0),
                };
                loose.RegisterCallback<ClickEvent>(e =>
                {
                    e.StopPropagation();
                    detach();
                });
                canvas.Add(loose);
            }
            canvas.Add(Gs.Space(6));

            if (Mathf.Approximately(o.zoom, 1f))
            {
                scroll.Add(canvas);
                return scroll;
            }
            // 확대 축소: 그린 것을 통째로 늘리고, 스크롤이 맞게 자리만 그 크기로 잡아 둔다.
            var zoom = o.zoom;
            var holderBox = new VisualElement();
            holderBox.style.flexShrink = 0;
            canvas.style.position = Position.Absolute;
            canvas.style.left = 0;
            canvas.style.top = 0;
            canvas.style.transformOrigin = new TransformOrigin(Length.Percent(0), Length.Percent(0));
            canvas.style.scale = new Scale(new Vector3(zoom, zoom, 1));
            canvas.RegisterCallback<GeometryChangedEvent>(e =>
            {
                holderBox.style.width = e.newRect.width * zoom;
                holderBox.style.height = e.newRect.height * zoom;
            });
            holderBox.Add(canvas);
            scroll.Add(holderBox);
            return scroll;
        }

        const float StripHeight = 16;
        const float PlusSize = 22;
        const float ArrowLength = 8;
        const float ArrowHalf = 4.5f;
        const string NewElement = "새 요소 추가";

        public static string SlotName(FlowSlot slot) => "slot:" + slot.after + ":" + slot.port;
        public static string IntoName(string folder) => "into:" + folder;
        public static string CellName(string id) => "cell:" + id;

        // 선을 그린다. 줄 안의 선: 상자 옆 → 다음 상자 옆(화살촉). 갈림길의 선: 상자의 6시 → 아래로 → 아랫줄 첫 칸의 옆으로 꺾임(화살촉).
        static void PaintWires(MeshGenerationContext context, VisualElement layer, List<FlowWire> wires)
        {
            var painter = context.painter2D;
            painter.lineJoin = LineJoin.Round;
            painter.lineCap = LineCap.Round;
            foreach (var wire in wires)
            {
                if (wire.hidden || wire.from == null || wire.to == null || wire.from.panel == null || wire.to.panel == null) continue;
                var a = layer.WorldToLocal(wire.from.worldBound);
                var b = layer.WorldToLocal(wire.to.worldBound);
                var color = Gs.WithAlpha(Gs.Text, wire.ghost ? 0.3f : wire.strong ? 0.9f : 0.5f);
                painter.strokeColor = color;
                painter.fillColor = color;
                painter.lineWidth = wire.strong ? 2f : 1.5f;
                Vector2 end;
                painter.BeginPath();
                if (wire.down)
                {
                    var x = a.center.x;
                    var y = b.center.y;
                    end = new Vector2(b.xMin - 2, y);
                    var radius = Mathf.Min(10f, y - a.yMax, end.x - ArrowLength - x);
                    painter.MoveTo(new Vector2(x, a.yMax));
                    if (radius >= 1f)
                    {
                        painter.LineTo(new Vector2(x, y - radius));
                        painter.ArcTo(new Vector2(x, y), new Vector2(x + radius, y), radius);
                    }
                    else painter.LineTo(new Vector2(x, y));
                    painter.LineTo(new Vector2(end.x - ArrowLength + 1, y));
                }
                else
                {
                    var y = a.center.y;
                    end = new Vector2(b.xMin - 2, y);
                    if (end.x - ArrowLength <= a.xMax + 2) continue;
                    painter.MoveTo(new Vector2(a.xMax + 2, y));
                    painter.LineTo(new Vector2(end.x - ArrowLength + 1, y));
                }
                painter.Stroke();
                painter.BeginPath();
                painter.MoveTo(end);
                painter.LineTo(new Vector2(end.x - ArrowLength, end.y - ArrowHalf));
                painter.LineTo(new Vector2(end.x - ArrowLength, end.y + ArrowHalf));
                painter.ClosePath();
                painter.Fill();
            }
        }

        // 칸 위의 띠(폴더의 선 표시): 펴진 폴더 안의 노드면 선 한 줄, 그 폴더의 첫 칸이면 '▾ 이름'(누르면 접는다). 접힌 폴더 칸이면 '▸ 이름'(누르면 편다).
        static VisualElement Strip(string groupId, string caption, Action toggle, bool folded = false)
        {
            var strip = new VisualElement();
            strip.style.height = StripHeight;
            strip.style.flexShrink = 0;
            if (groupId.Length == 0) return strip;
            strip.style.borderTopWidth = 2;
            strip.style.borderTopColor = Gs.WithAlpha(Gs.Text, 0.32f);
            if (caption.Length == 0) return strip;
            var name = Gs.Label((folded ? "▸ " : "▾ ") + caption);
            name.AddToClassList(FlowGroupClass);
            name.style.fontSize = 10;
            name.style.color = Gs.WithAlpha(Gs.Text, 0.7f);
            name.style.overflow = Overflow.Hidden;
            name.style.textOverflow = TextOverflow.Ellipsis;
            name.style.whiteSpace = WhiteSpace.NoWrap;
            strip.Add(name);
            if (toggle == null) return strip;
            // 띠 어디를 눌러도 된다(글자만 누르기에는 작다).
            strip.tooltip = folded ? "접힌 폴더 — 누르면 안의 노드를 이 줄에 펼칩니다." : "펴진 폴더 — 누르면 접습니다(한 칸으로).";
            strip.RegisterCallback<ClickEvent>(e =>
            {
                e.StopPropagation();
                toggle();
            });
            strip.RegisterCallback<MouseEnterEvent>(_ => name.style.color = Gs.Text);
            strip.RegisterCallback<MouseLeaveEvent>(_ => name.style.color = Gs.WithAlpha(Gs.Text, 0.7f));
            return strip;
        }

        // 노드 뒤의 선이 지나는 칸(선은 맨 밑 겹에 그린다 — 여기는 ＋가 설 자리다). 같은 펴진 폴더 안의 두 노드 사이면 띠가 이어진다.
        static VisualElement LinkCell(FlowNode before, FlowNode after, bool strips)
        {
            var cell = new VisualElement();
            cell.style.width = FlowGap;
            cell.style.height = (strips ? StripHeight : 0) + FlowBoxHeight;
            cell.style.flexShrink = 0;
            if (strips && before != null && after != null && !before.group && !after.group && before.groupId == after.groupId && before.groupId.Length > 0)
            {
                var strip = Strip(before.groupId, "", null);
                cell.Add(strip);
            }
            return cell;
        }

        // 자리 표시(＋): 올린 선에만 뜬다.
        static Label PlusMark()
        {
            var mark = Gs.Label("＋");
            mark.AddToClassList(FlowSlotClass);
            mark.style.width = PlusSize;
            mark.style.height = PlusSize;
            mark.style.flexShrink = 0;
            mark.style.fontSize = 12;
            mark.style.unityTextAlign = TextAnchor.MiddleCenter;
            mark.style.unityFontStyleAndWeight = FontStyle.Bold;
            mark.style.color = Gs.Accent;
            mark.style.backgroundColor = Gs.Blend(Gs.Background, Gs.Accent, 0.2f);
            Outline(mark, Gs.WithAlpha(Gs.Accent, 0.8f), PlusSize / 2);
            return mark;
        }

        // 미리보기 칸: 놓일 것을 반투명하게 보인다(새로 만들 때는 '새 요소 추가').
        static VisualElement Ghost(string kind, string name, bool moving, float top)
        {
            var cell = new VisualElement { pickingMode = PickingMode.Ignore };
            cell.AddToClassList(FlowGhostClass);
            cell.style.position = Position.Absolute;
            cell.style.top = top;
            cell.style.width = FlowCell;
            var box = new VisualElement { pickingMode = PickingMode.Ignore };
            box.style.height = FlowBoxHeight;
            box.style.justifyContent = Justify.Center;
            box.style.paddingLeft = box.style.paddingRight = 10;
            Outline(box, Gs.WithAlpha(Gs.Accent, moving ? 0.55f : 0.7f), 8);
            box.style.backgroundColor = Gs.WithAlpha(Gs.Accent, 0.08f);
            if (kind.Length > 0)
            {
                var head = Gs.Label(kind);
                head.pickingMode = PickingMode.Ignore;
                head.style.fontSize = 11;
                head.style.color = Gs.WithAlpha(Gs.Text, 0.4f);
                box.Add(head);
            }
            var text = Gs.Label(name);
            text.pickingMode = PickingMode.Ignore;
            text.style.unityFontStyleAndWeight = FontStyle.Bold;
            text.style.overflow = Overflow.Hidden;
            text.style.textOverflow = TextOverflow.Ellipsis;
            text.style.whiteSpace = WhiteSpace.NoWrap;
            text.style.color = moving ? Gs.WithAlpha(Gs.Text, 0.55f) : Gs.Accent;
            if (kind.Length == 0) text.style.unityTextAlign = TextAnchor.MiddleCenter;
            box.Add(text);
            cell.Add(box);
            return cell;
        }

        // 칸 하나: 노드 또는 접힌 폴더(폴더 칸 — 왼쪽 테두리가 굵고 위에 선 표시 '▸ 이름'). 갈림길이면 밑에 길 칩. state: 2 = 고름 · 1 = 고른 것에 딸려 감(곁가지).
        static VisualElement FlowNodeView(MonitorMap map, FlowNode node, FlowRow row, FlowFolds folds, int state, bool strips, bool runStart, FlowGraphOptions o, out VisualElement box)
        {
            var selected = state == 2;
            var cell = Gs.Col();
            cell.style.width = FlowCell;
            cell.style.flexShrink = 0;
            if (strips)
                cell.Add(Strip(node.groupId, node.group ? node.name : runStart ? node.groupPath : "", () =>
                {
                    folds.SetFolded(node.groupId, !node.group);
                    o.changed?.Invoke();
                }, node.group));

            box = new VisualElement { name = CellName(node.id) };
            box.AddToClassList(FlowNodeClass);
            box.style.height = FlowBoxHeight;
            box.style.justifyContent = Justify.Center;
            box.style.paddingLeft = box.style.paddingRight = 10;
            var fork = node.IsFork;
            var hollow = node.blank || node.empty;
            Outline(box, node.current ? Gs.Accent : Gs.WithAlpha(Gs.Text, selected ? 0.85f : state == 1 ? 0.55f : fork ? 0.5f : hollow ? 0.3f : 0.16f), 8, fork || node.current || selected ? 2 : 1);
            box.style.backgroundColor = node.current ? Gs.WithAlpha(Gs.Accent, 0.16f) : Gs.WithAlpha(Gs.Text, selected ? 0.12f : state == 1 ? 0.08f : hollow ? 0f : node.group ? 0.07f : 0.03f);
            if (node.group)
            {
                box.style.borderLeftWidth = 5;
                if (!node.current) box.style.borderLeftColor = Gs.WithAlpha(Gs.Text, selected ? 0.85f : 0.45f);
            }
            if (map.playing && !node.visited) box.style.opacity = 0.55f;
            box.tooltip = node.group ? "폴더 — 누르면 고르고, 두 번 누르면 새 탭에서 엽니다. 위의 선 표시(▸ 이름)를 누르면 이 줄에 펼칩니다. 고른 노드를 끌어다 놓으면 이 폴더에 담깁니다."
                : node.holder ? "빈 폴더의 자리 — 고른 노드를 끌어다 놓으면 이 폴더에 담깁니다."
                : node.blank ? "빈 노드 — 누르면 아래에서 종류(전투 · 장면 …)를 정합니다."
                : node.current && o.enters ? "지금 노드 — 두 번 누르면 모니터링으로 들어갑니다."
                : fork ? "갈림길 — 밑의 칩으로 길을 펴고 접습니다. 누르면 아래에 자세한 것이 뜹니다. 끌면 옮깁니다(곁가지도 함께)."
                : "누르면 아래에 자세한 것이 뜹니다. 끌면 옮깁니다. Ctrl/Cmd = 여럿 고르기 · Shift = 줄에서 범위 고르기.";
            if (state == 1) box.tooltip = "고른 노드에 딸린 곁가지 — 옮기거나 묶을 때 함께 갑니다.";

            var mark = node.current ? "지금 · " : node.visited && map.playing ? "✓ " : "";
            var kind = Gs.Label(mark + (node.group ? node.empty ? "폴더 · 비어 있음" : $"폴더 · 노드 {node.filled}" : node.kind));
            kind.style.fontSize = 11;
            kind.style.color = node.current ? Gs.Accent : Gs.WithAlpha(Gs.Text, 0.5f);
            box.Add(kind);
            var name = Gs.Label(node.name);
            name.style.unityFontStyleAndWeight = FontStyle.Bold;
            name.style.overflow = Overflow.Hidden;
            name.style.textOverflow = TextOverflow.Ellipsis;
            name.style.whiteSpace = WhiteSpace.NoWrap;
            if (node.blank) name.style.color = Gs.WithAlpha(Gs.Text, 0.55f);
            box.Add(name);
            box.RegisterCallback<ClickEvent>(e =>
            {
                e.StopPropagation();
                o.pick?.Invoke(node, row, e.clickCount == 2, e.ctrlKey || e.commandKey, e.shiftKey);
            });
            if (o.grab != null)
                box.RegisterCallback<PointerDownEvent>(e =>
                {
                    if (e.button == 0 && !e.shiftKey) o.grab(node, e.position);
                });
            cell.Add(box);

            // 보는 범위 밖으로 나가는 길(폴더를 열어 볼 때): 줄 가운데의 노드면 옅은 칩으로 적는다(줄 끝의 것은 줄 끝에 적힌다).
            var outside = node.outs.Where(b => b.outside.Length > 0).ToList();
            if (node.Wired.Count == 0 && outside.Count <= 1) outside.Clear();
            if (!fork && outside.Count == 0) return cell;
            var chips = Gs.Row();
            chips.style.flexWrap = Wrap.Wrap;
            chips.style.marginTop = 2;
            if (fork)
                foreach (var branch in node.Wired)
                {
                    var current = branch;
                    var open = folds.IsOpen(map, node, branch);
                    var chip = Chip("", open);
                    chip.AddToClassList(FlowChipClass);
                    chip.style.paddingRight = open ? 8 : 4;
                    chip.tooltip = open ? $"펴짐 — 누르면 접습니다({branch.count}개)." : $"접힘(노드 {branch.count}개) — 누르면 이 길만 폅니다. +는 함께 폅니다.";
                    var sign = branch.taken ? "✓ " : branch.likely ? "▶ " : "";
                    var text = chip.Q<Label>();
                    text.text = sign + branch.label + (open ? "" : $" · {branch.count}");
                    text.style.color = branch.taken || branch.likely ? Gs.Accent : Gs.WithAlpha(Gs.Text, open ? 0.95f : 0.6f);
                    chip.RegisterCallback<ClickEvent>(e =>
                    {
                        e.StopPropagation();
                        if (open) folds.Fold(map, node, current.port);
                        else folds.Solo(node, current.port);
                        o.changed?.Invoke();
                    });
                    if (!open)
                    {
                        var plus = Gs.Label("+");
                        plus.style.fontSize = 12;
                        plus.style.marginLeft = 4;
                        plus.style.paddingLeft = plus.style.paddingRight = 4;
                        plus.style.color = Gs.WithAlpha(Gs.Text, 0.75f);
                        plus.tooltip = "이 길을 함께 폅니다(트리).";
                        plus.RegisterCallback<ClickEvent>(e =>
                        {
                            e.StopPropagation();
                            folds.Add(map, node, current.port);
                            o.changed?.Invoke();
                        });
                        chip.Add(plus);
                    }
                    chips.Add(chip);
                }
            foreach (var exit in outside)
            {
                var chip = Chip($"{exit.label} → 밖 · {exit.outside}", false);
                chip.Q<Label>().style.color = Gs.WithAlpha(Gs.Text, 0.4f);
                chip.tooltip = "이 폴더 밖의 노드로 나가는 길입니다.";
                chips.Add(chip);
            }
            cell.Add(chips);
            return cell;
        }

        // 칩의 바탕은 비치지 않는다(갈림길에서 내려가는 선이 칩 뒤로 지나간다).
        static VisualElement Chip(string label, bool filled)
        {
            var chip = Gs.Row();
            chip.style.alignItems = Align.Center;
            chip.style.marginTop = 4;
            chip.style.marginRight = 4;
            chip.style.paddingLeft = chip.style.paddingRight = 8;
            chip.style.paddingTop = chip.style.paddingBottom = 1;
            Outline(chip, Gs.Blend(Gs.Background, Gs.Text, filled ? 0.2f : 0.3f), 9);
            chip.style.backgroundColor = Gs.Blend(Gs.Background, Gs.Text, filled ? 0.2f : 0f);
            var text = Gs.Label(label);
            text.style.fontSize = 11;
            text.style.color = Gs.WithAlpha(Gs.Text, filled ? 0.95f : 0.6f);
            chip.Add(text);
            return chip;
        }

        // ── 아래: 고른 것의 인스펙터 ─────────────────────────────

        VisualElement FlowInspector(MonitorPage page)
        {
            var map = page.map;
            var table = page.Table(SceneMonitor.FlowTable);
            if (_picked.Count == 0)
            {
                // 고른 것이 없으면 지금 노드.
                var now = map.nodes.FirstOrDefault(n => n.current);
                var line = now != null ? table?.Find(now.key) : null;
                return RenderInspector(page, line != null ? table : null, line, Press, Commit);
            }

            VisualElement panel;
            var folder = _picked.Count == 1 ? map.Folder(FlowMaps.FolderId(_picked[0])) : null;
            if (_picked.Count == 1 && folder == null)
            {
                var node = map.Find(_picked[0]);
                var line = node != null ? table?.Find(node.key) : null;
                panel = RenderInspector(page, line != null ? table : null, line, Press, Commit);
                var settings = NodeSettings(map, node);
                if (settings != null) panel.Add(settings);
            }
            else if (folder != null)
            {
                var inside = map.nodes.Where(n => !n.holder && map.Within(n.folder, folder.id)).ToList();
                var path = map.PathOf(folder.parent);
                panel = Gs.Panel(folder.name, (inside.Count > 0 ? $"폴더 · 노드 {inside.Count}개" : "폴더 · 비어 있음") + (path.Length > 0 ? " · " + path + " 안" : ""), out _, out var body);
                panel.style.marginBottom = 16;
                var id = folder.id;
                var rename = new TitledField("폴더 이름", folder.name, text => Report(EditMap("폴더 이름", graph => FlowEdit.Rename(graph, id, text))));
                rename.style.width = ValueWidth;
                rename.style.marginTop = 6;
                body.Add(rename);
                var list = Faint(inside.Count > 0 ? string.Join(" · ", inside.Take(12).Select(n => n.name)) + (inside.Count > 12 ? " …" : "") : "비어 있습니다 — 노드를 골라 이 폴더 칸에 끌어다 놓으면 담깁니다.");
                list.style.whiteSpace = WhiteSpace.Normal;
                list.style.marginTop = 8;
                body.Add(list);
            }
            else
            {
                var names = _picked.Select(id => FlowMaps.IsGroup(id) ? "폴더 " + map.Folder(FlowMaps.FolderId(id))?.name : map.Find(id)?.name).ToList();
                panel = Gs.Panel($"{_picked.Count}개 고름", string.Join(" · ", names), out _, out _);
                panel.style.marginBottom = 16;
            }

            // 고른 것으로 하는 일(버튼 한 줄) + 옮기는 법(글 한 줄).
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
            Add("폴더로 묶기", "고른 것을 새 폴더로 묶습니다(폴더 안의 것끼리 묶으면 폴더 안의 폴더). 고른 갈림길의 곁가지도 함께 묶입니다.", () => Report(GroupPicked()));
            if (folder != null)
            {
                var id = folder.id;
                var folded = Folds.IsFolded(id);
                // 그래프식에서는 폴더가 늘 노드 하나다(탭으로 연다).
                if (!ActivePane.graph)
                    Add(folded ? "펼치기" : "접기", "이 창의 줄에서 폴더를 펴거나 접습니다.", () =>
                    {
                        Folds.SetFolded(id, !folded);
                        Refresh(true);
                    });
                Add("새 탭에서 열기", "이 창의 새 탭에서 폴더 안만 봅니다.", () => OpenScope(id, false));
                Add("아래 창에서 열기", "창을 하나 더 띄워 폴더 안을 나란히 봅니다.", () => OpenScope(id, true));
                Add("폴더 풀기", "폴더만 없앱니다 — 안의 노드는 한 단계 밖으로 나옵니다.", () => Report(UngroupPicked()));
            }
            Add("지우기", folder != null ? "폴더와 그 안의 노드를 모두 지웁니다. 되돌리기는 Ctrl/Cmd + Z." : "고른 노드를 지웁니다. 빠진 자리는 앞뒤가 이어지고, 곁가지는 떨어진 조각으로 남습니다. 되돌리기는 Ctrl/Cmd + Z.", () => Report(DeletePicked()));
            Add("고르기 풀기", "", () =>
            {
                _picked.Clear();
                Refresh(true);
            });
            panel.Add(buttons);
            var carried = _carried.Count > 0 ? $" 곁가지 {_carried.Count}개가 함께 갑니다(옅게 표시된 칸)." : "";
            var hint = Faint(ActivePane.graph
                ? "그래프식 — 노드를 끌면 자리가 바뀌고, 오른쪽 점을 끌어 다른 노드에 놓으면 선이 이어집니다. 폴더 노드에 끌어다 놓으면 담깁니다. 선 · 점을 오른쪽으로 누르면 선 끊기, 빈 곳을 오른쪽으로 누르면 새 노드 · 새 폴더. 되돌리기는 Ctrl/Cmd + Z."
                : "옮기기 — 끌어다 놓거나, 놓을 자리의 화살표에 올리면 뜨는 ＋를 누릅니다(놓일 모습이 미리 보입니다). 폴더 칸에 놓으면 그 폴더에 담깁니다." + carried + " 되돌리기는 Ctrl/Cmd + Z.");
            hint.style.whiteSpace = WhiteSpace.Normal;
            hint.style.marginTop = 10;
            panel.Add(hint);
            return panel;
        }

        static readonly Dictionary<string, string> FieldNames = new Dictionary<string, string>
        {
            { "scene", "장면 그래프" }, { "entryId", "시작 ID" }, { "battleId", "전투 ID" }, { "config", "전투 설정 에셋" }, { "endingId", "엔딩 ID" },
            { "inheritStage", "앞 장면의 무대 이어받기" },
        };

        static readonly Dictionary<string, string> FieldTips = new Dictionary<string, string>
        {
            { "inheritStage", "켜면 지도에서 바로 앞에 끝난 장면의 끝 모습(퇴장하지 않은 대상)에서 이 장면이 시작합니다. 끄면 빈 무대에서 시작합니다." },
        };

        // 고른 노드의 설정: 빈 노드면 종류를 고르는 버튼, 아니면 그 종류의 값(글 · 에셋).
        VisualElement NodeSettings(MonitorMap map, FlowNode node)
        {
            var source = node != null ? (map.asset as StoryMapAsset)?.graph.Find(node.id) as MapNode : null;
            if (source == null) return null;
            var id = source.guid;
            var root = Gs.Col();
            root.style.marginTop = 10;
            if (source is BlankMapNode)
            {
                root.Add(Faint("종류 정하기 — 이 노드를 무엇으로 쓸지 고릅니다"));
                var kinds = WrapRow();
                foreach (var kind in FlowEdit.Kinds())
                {
                    var type = kind.Key;
                    var button = new GsButton(kind.Value, () => Report(SetKind(id, type)));
                    button.tooltip = $"이 노드를 '{kind.Value}' 노드로 정합니다. 이어진 선은 그대로 둡니다.";
                    button.style.marginRight = 6;
                    button.style.marginTop = 6;
                    kinds.Add(button);
                }
                root.Add(kinds);
                return root;
            }
            if (source is SceneMapNode staged && staged.scene != null)
            {
                var open = new GsButton("연출 열기", () => OpenTween(id));
                open.tooltip = "이 장면의 트리거와 트윈을 새 탭에서 봅니다(노드를 두 번 눌러도 열립니다).";
                open.style.alignSelf = Align.FlexStart;
                open.style.marginBottom = 8;
                root.Add(open);
            }
            var fields = WrapRow();
            fields.style.alignItems = Align.FlexStart;
            foreach (var field in source.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public))
            {
                if (field.DeclaringType == typeof(GraphNode) || field.Name == "title" || field.IsDefined(typeof(HideInInspector), true)) continue;
                var current = field;
                var label = FieldNames.TryGetValue(field.Name, out var known) ? known : field.Name;
                void Set(object value) => Report(EditMap(label, graph =>
                {
                    var target = graph.Find(id);
                    if (target == null) return "없는 노드입니다.";
                    current.SetValue(target, value);
                    return null;
                }));
                if (field.FieldType == typeof(string))
                {
                    var input = new TitledField(label, field.GetValue(source) as string ?? "", text => Set(text));
                    input.style.width = ValueWidth;
                    input.style.marginRight = 8;
                    input.style.marginTop = 6;
                    fields.Add(input);
                }
                else if (field.FieldType == typeof(bool))
                {
                    var on = (bool)field.GetValue(source);
                    var toggle = Gs.Row();
                    toggle.name = "flow-field:" + field.Name;
                    toggle.style.alignItems = Align.Center;
                    toggle.style.marginRight = 8;
                    toggle.style.marginTop = 6;
                    toggle.style.height = 40;
                    if (FieldTips.TryGetValue(field.Name, out var tip)) toggle.tooltip = tip;
                    toggle.Add(new GsSwitch(on));
                    var caption = Gs.Label(label);
                    caption.style.fontSize = 12;
                    caption.style.marginLeft = 8;
                    toggle.Add(caption);
                    toggle.RegisterCallback<ClickEvent>(_ => Set(!on));
                    fields.Add(toggle);
                }
                else if (typeof(UnityEngine.Object).IsAssignableFrom(field.FieldType))
                {
                    var holder = Gs.Col();
                    holder.style.width = ValueWidth;
                    holder.style.marginRight = 8;
                    holder.style.marginTop = 6;
                    holder.Add(Faint(label));
                    var input = new ObjectField { objectType = field.FieldType, allowSceneObjects = false, value = field.GetValue(source) as UnityEngine.Object };
                    input.style.marginLeft = 0;
                    input.style.marginTop = 2;
                    input.RegisterValueChangedCallback(e => Set(e.newValue));
                    holder.Add(input);
                    fields.Add(holder);
                }
            }
            if (fields.childCount == 0) return null;
            root.Add(Faint("이 노드의 값"));
            root.Add(fields);
            return root;
        }

        // ── 조작 ─────────────────────────────────────────────────

        void PickNode(int paneIndex, FlowNode node, FlowRow row, bool twice, bool add, bool range)
        {
            _pane = paneIndex;
            // 끌어다 놓은 뒤에 따라오는 누름은 버린다.
            if (_dragged)
            {
                _dragged = false;
                return;
            }
            if (twice && node.group)
            {
                OpenScope(node.groupId, false);
                return;
            }
            if (twice && node.current && !Designing)
            {
                ShowView(true);
                return;
            }
            // 장면 · 이벤트 노드를 두 번 누르면 그 연출(트윈 화면)을 탭으로 연다.
            if (twice && (_page?.map?.asset as StoryMapAsset)?.graph.Find(node.id) is SceneMapNode staged && staged.scene != null)
            {
                OpenTween(node.id);
                return;
            }
            _pickPane = paneIndex;
            var from = range && row != null && _picked.Count > 0 ? row.nodes.FindIndex(n => n.id == _picked[_picked.Count - 1]) : -1;
            var to = row != null ? row.nodes.IndexOf(node) : -1;
            if (from >= 0 && to >= 0)
            {
                // 범위: 마지막으로 고른 칸부터 이 칸까지(줄의 차례대로 다시 놓는다).
                for (int i = Math.Min(from, to); i <= Math.Max(from, to); i++)
                    if (!_picked.Contains(row.nodes[i].id))
                        _picked.Add(row.nodes[i].id);
                var order = row.nodes.Select(n => n.id).ToList();
                var inRow = _picked.Where(id => order.Contains(id)).OrderBy(id => order.IndexOf(id)).ToList();
                _picked.RemoveAll(id => order.Contains(id));
                _picked.AddRange(inRow);
            }
            else if (add)
            {
                if (!_picked.Remove(node.id)) _picked.Add(node.id);
            }
            else
            {
                _picked.Clear();
                _picked.Add(node.id);
            }
            Refresh(true);
        }

        // 지도 에셋을 고친다(Unity의 되돌리기에 남는다). 안 되면 까닭.
        string EditMap(string label, Func<NodeGraph, string> edit)
        {
            var asset = _page?.map?.asset as StoryMapAsset;
            if (asset == null) return "고칠 지도 에셋이 없습니다.";
            Undo.RecordObject(asset, "씬 모니터 · " + label);
            var error = edit(asset.graph);
            EditorUtility.SetDirty(asset);
            _signature = null;
            return error;
        }

        public string GroupPicked(string name = "")
        {
            var made = "";
            var error = EditMap("폴더로 묶기", graph =>
            {
                if (_picked.Count == 0) return "묶을 노드를 먼저 고르세요.";
                // 곁가지도 함께 묶는다(고른 것과 같은 폴더에 있는 것만).
                var parent = FlowEdit.ParentOf(graph, _picked[0]);
                var all = _picked.Concat(_carried.Where(id => FlowEdit.ParentOf(graph, id) == parent)).ToList();
                return FlowEdit.Group(graph, all, name, out made);
            });
            if (error != null) return error;
            _picked.Clear();
            _picked.Add(FlowMaps.GroupPrefix + made);
            return null;
        }

        public string UngroupPicked()
        {
            if (_picked.Count != 1 || !FlowMaps.IsGroup(_picked[0])) return "풀 폴더 하나를 고르세요.";
            var id = FlowMaps.FolderId(_picked[0]);
            var error = EditMap("폴더 풀기", graph => FlowEdit.Ungroup(graph, id));
            if (error == null) _picked.Clear();
            return error;
        }

        public string MovePicked(FlowSlot slot)
        {
            var error = EditMap("옮기기", graph => FlowEdit.Move(graph, _picked, slot, _carried));
            if (error == null) _picked.Clear();
            return error;
        }

        public string IntoPicked(string folderId)
        {
            var error = EditMap("폴더에 담기", graph => FlowEdit.Into(graph, _picked, folderId, _carried));
            if (error == null) _picked.Clear();
            return error;
        }

        public string DeletePicked()
        {
            var error = EditMap("지우기", graph => FlowEdit.Delete(graph, _picked));
            if (error == null) _picked.Clear();
            return error;
        }

        public string AddNode(FlowSlot slot) => EditMap("새 노드", graph => FlowEdit.AddNode(graph, slot, out _));

        public string AddFolder(FlowSlot slot) => EditMap("새 폴더", graph => FlowEdit.AddFolder(graph, slot, out _));

        public string SetKind(string nodeId, Type type) => EditMap("종류 정하기", graph => FlowEdit.SetKind(graph, nodeId, type));

        void OpenScope(string folderId, bool newPane)
        {
            if (newPane && _panes.Count < MaxPanes)
            {
                _panes.Insert(_pane + 1, new FlowPane());
                _pane++;
            }
            ActivePane.Open(folderId);
            Refresh(true);
        }

        public void SplitPane(int from)
        {
            if (_panes.Count >= MaxPanes || from < 0 || from >= _panes.Count) return;
            var pane = new FlowPane { zoom = _panes[from].zoom };
            if (_panes[from].Scope.Length > 0) pane.Open(_panes[from].Scope);
            _panes.Insert(from + 1, pane);
            _pane = from + 1;
            Refresh(true);
        }

        public void ClosePane(int index)
        {
            if (_panes.Count <= 1 || index < 0 || index >= _panes.Count) return;
            _panes.RemoveAt(index);
            _pane = Mathf.Clamp(_pane, 0, _panes.Count - 1);
            _pickPane = Mathf.Clamp(_pickPane, 0, _panes.Count - 1);
            Refresh(true);
        }

        public void SetZoom(int paneIndex, float zoom)
        {
            if (paneIndex < 0 || paneIndex >= _panes.Count) return;
            if (_panes[paneIndex].graph || FlowPane.IsScene(_panes[paneIndex].Scope))
            {
                // 그래프식 · 연출 탭: 화면 한가운데를 그대로 두고 확대 축소한다.
                ZoomAt(paneIndex, zoom, _canvas.TryGetValue(_panes[paneIndex], out var canvas) && canvas.layout.width > 0 ? canvas.layout.size / 2 : Vector2.zero);
                return;
            }
            _panes[paneIndex].zoom = Mathf.Clamp(Mathf.Round(zoom * 10) / 10f, ZoomMin, ZoomMax);
            Refresh(true);
        }

        // ── '새 노드 · 새 폴더' 메뉴(＋ 밑에 뜨는 작은 패널) ─────

        VisualElement _menu;
        Action _menuClosed;
        public bool MenuOpen => _menu != null;

        void OpenAddMenu(FlowSlot slot, VisualElement anchor, Action closed)
        {
            OpenMenuAt(new Vector2(anchor.worldBound.xMin - 6, anchor.worldBound.yMax + 6), closed,
                ("새 노드", "빈 노드를 이 자리에 만듭니다. 만든 뒤 눌러서 종류(전투 · 장면 …)를 정합니다.", () => AddNode(slot)),
                ("새 폴더", "빈 폴더를 이 자리에 만듭니다. 노드를 골라 폴더 칸에 끌어다 놓으면 담깁니다.", () => AddFolder(slot)));
        }

        // 작은 메뉴 패널을 그 자리(창 좌표)에 띄운다. 고르면 닫고 그 일을 한다(안 되면 까닭을 알린다).
        void OpenMenuAt(Vector2 world, Action closed, params (string label, string tooltip, Func<string> run)[] items)
        {
            CloseMenu();
            var menu = Gs.Col();
            menu.AddToClassList(FlowMenuClass);
            menu.style.position = Position.Absolute;
            var at = _root.WorldToLocal(world);
            menu.style.left = at.x;
            menu.style.top = at.y;
            menu.style.minWidth = 132;
            menu.style.paddingTop = menu.style.paddingBottom = 4;
            menu.style.backgroundColor = Gs.Surface2;
            Outline(menu, Gs.WithAlpha(Gs.Text, 0.22f), 8);
            void Item(string label, string tooltip, Func<string> run)
            {
                var item = Gs.Label(label);
                item.style.paddingLeft = item.style.paddingRight = 12;
                item.style.paddingTop = item.style.paddingBottom = 6;
                item.style.fontSize = 12;
                item.tooltip = tooltip;
                item.RegisterCallback<MouseEnterEvent>(_ => item.style.backgroundColor = Gs.WithAlpha(Gs.Text, 0.1f));
                item.RegisterCallback<MouseLeaveEvent>(_ => item.style.backgroundColor = new Color(0, 0, 0, 0));
                item.RegisterCallback<ClickEvent>(e =>
                {
                    e.StopPropagation();
                    CloseMenu();
                    Report(run());
                });
                menu.Add(item);
            }
            foreach (var item in items) Item(item.label, item.tooltip, item.run);
            _root.Add(menu);
            _menu = menu;
            _menuClosed = closed;
            _menuItems = items;
        }

        (string label, string tooltip, Func<string> run)[] _menuItems;

        // 열린 메뉴의 그 줄을 누른다(요청 파일).
        public string PressMenu(string label)
        {
            if (_menu == null || _menuItems == null) return "열린 메뉴가 없습니다.";
            var item = _menuItems.FirstOrDefault(i => i.label == label);
            if (item.run == null) return $"메뉴에 '{label}'이(가) 없습니다({string.Join(" | ", _menuItems.Select(i => i.label))}).";
            CloseMenu();
            Report(item.run());
            return null;
        }

        public void CloseMenu()
        {
            if (_menu == null) return;
            _menu.RemoveFromHierarchy();
            _menu = null;
            var closed = _menuClosed;
            _menuClosed = null;
            closed?.Invoke();
        }

        // ── 끌어 놓기 ────────────────────────────────────────────
        // 칸에서 누른 채 조금 움직이면 끌기가 시작된다(고르지 않은 칸이면 그 칸만 고른다). 마우스 밑의 놓을 곳(FlowSpot)에 미리보기가 뜨고, 놓으면 옮겨진다.

        string _grabId;
        int _grabPane;
        Vector2 _grabAt;
        bool _dragging;
        bool _dragged;
        VisualElement _dragChip;
        FlowSpot _dropAt;
        public bool Dragging => _dragging;

        // 창을 지을 때 한 번: 끌기 · 메뉴 닫기는 창 전체에서 본다(그래프를 다시 그려도 끊기지 않는다).
        void HookFlow()
        {
            _root.RegisterCallback<PointerDownEvent>(e =>
            {
                if (_menu != null && !(e.target is VisualElement target && (target == _menu || _menu.Contains(target)))) CloseMenu();
            }, TrickleDown.TrickleDown);
            _root.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (_grabId == null) return;
                if ((e.pressedButtons & 1) == 0)
                {
                    DragCancel();
                    return;
                }
                if (!_dragging)
                {
                    if (((Vector2)e.position - _grabAt).magnitude < DragStartDistance) return;
                    DragStart(_grabId, _grabPane);
                    _root.CapturePointer(e.pointerId);
                }
                DragMove(e.position);
                e.StopPropagation();
            }, TrickleDown.TrickleDown);
            _root.RegisterCallback<PointerUpEvent>(e =>
            {
                if (_grabId == null) return;
                if (_dragging)
                {
                    DragMove(e.position);
                    if (_root.HasPointerCapture(e.pointerId)) _root.ReleasePointer(e.pointerId);
                    DragEnd();
                    e.StopPropagation();
                }
                _grabId = null;
            }, TrickleDown.TrickleDown);
            _root.RegisterCallback<PointerCaptureOutEvent>(_ =>
            {
                if (_dragging) DragCancel();
            });
        }

        void Grab(int pane, FlowNode node, Vector2 at)
        {
            _grabId = node.id;
            _grabPane = pane;
            _grabAt = at;
            _dragged = false;
        }

        public void DragStart(string id, int pane)
        {
            _pane = pane;
            if (!_picked.Contains(id))
            {
                _picked.Clear();
                _picked.Add(id);
                _pickPane = pane;
            }
            _grabId = id;
            _dragging = true;
            _dragged = true;
            _dropAt = null;
            Refresh(true);
            var names = _ghosts != null && _ghosts.Count > 0 ? _ghosts[0].Value : "";
            var more = _picked.Count + _carried.Count - 1;
            _dragChip = Gs.Label(names + (more > 0 ? $" 외 {more}개" : ""));
            _dragChip.pickingMode = PickingMode.Ignore;
            _dragChip.style.position = Position.Absolute;
            _dragChip.style.fontSize = 12;
            _dragChip.style.paddingLeft = _dragChip.style.paddingRight = 10;
            _dragChip.style.paddingTop = _dragChip.style.paddingBottom = 4;
            _dragChip.style.backgroundColor = Gs.Blend(Gs.Background, Gs.Accent, 0.25f);
            Outline(_dragChip, Gs.WithAlpha(Gs.Accent, 0.8f), 9);
            _dragChip.style.display = DisplayStyle.None;
            _root.Add(_dragChip);
        }

        // 마우스가 그 자리(창 좌표)에 있다: 밑의 놓을 곳을 찾아 미리보기를 띄운다.
        public void DragMove(Vector2 position)
        {
            if (!_dragging) return;
            PlaceChip(position);
            FlowSpot found = null;
            for (var element = _root.panel?.Pick(position); element != null && found == null; element = element.parent)
                if (element.userData is FlowSpot spot && spot.drop)
                    found = spot;
            DragOver(found);
        }

        void PlaceChip(Vector2 position)
        {
            if (_dragChip == null) return;
            var local = _root.WorldToLocal(position);
            _dragChip.style.left = local.x + 14;
            _dragChip.style.top = local.y + 12;
            _dragChip.style.display = DisplayStyle.Flex;
        }

        void DragOver(FlowSpot spot)
        {
            if (spot == _dropAt) return;
            _dropAt?.hide?.Invoke();
            _dropAt = spot;
            _dropAt?.show?.Invoke();
        }

        public void DragEnd()
        {
            if (!_dragging) return;
            var spot = _dropAt;
            DragCancel();
            spot?.press?.Invoke();
        }

        public void DragCancel()
        {
            _dropAt?.hide?.Invoke();
            _dropAt = null;
            _dragChip?.RemoveFromHierarchy();
            _dragChip = null;
            _dragging = false;
            _grabId = null;
        }

        // ── 밖에서 부르기(요청 파일 — SceneMonitorRemote.cs). 이름은 지금 창(누른 창)에 보이는 칸의 이름('종류 · 대상' · '폴더 · 이름')이다 ──

        MonitorMap ActiveView => _page?.map != null ? FlowMaps.View(_page.map, ActivePane.Scope, ActivePane.Shown) : null;

        // 지금 창을 첫 탭(메인 플로우)으로.
        public void ShowMainTab()
        {
            ActivePane.active = 0;
            Refresh(true);
        }

        public int ActivePaneIndex => Mathf.Clamp(_pane, 0, _panes.Count - 1);

        public bool ActivatePane(int index)
        {
            if (index < 0 || index >= _panes.Count) return false;
            _pane = index;
            return true;
        }

        // 칸들을 고른다(비우면 고르기 풀기). 없는 이름이 있으면 거짓.
        public bool PickFlow(IEnumerable<string> keys)
        {
            var view = ActiveView;
            if (view == null) return false;
            var ids = new List<string>();
            foreach (var key in keys)
            {
                var node = view.nodes.FirstOrDefault(n => n.key == key);
                if (node == null) return false;
                ids.Add(node.id);
            }
            _picked.Clear();
            _picked.AddRange(ids);
            _pickPane = ActivePaneIndex;
            Refresh(true);
            return true;
        }

        public bool FoldGroup(string name, bool folded)
        {
            var folder = _page?.map?.folders.FirstOrDefault(f => f.name == name);
            if (folder == null) return false;
            Folds.SetFolded(folder.id, folded);
            Refresh(true);
            return true;
        }

        public bool OpenGroup(string name, bool newPane)
        {
            var folder = _page?.map?.folders.FirstOrDefault(f => f.name == name);
            if (folder == null) return false;
            OpenScope(folder.id, newPane);
            return true;
        }

        // 그 칸의 그 길 뒤의 자리(길 이름을 비우면 줄을 따라가는 길 — 없으면 선이 빈 첫 점). 못 찾으면 null과 까닭.
        FlowSlot SlotAfter(string key, string label, out string error)
        {
            error = null;
            var view = ActiveView;
            var node = view?.nodes.FirstOrDefault(n => n.key == key);
            if (node == null)
            {
                error = $"없는 칸 '{key}'";
                return null;
            }
            FlowBranch branch;
            if (!string.IsNullOrEmpty(label)) branch = node.outs.FirstOrDefault(b => b.label == label);
            else
            {
                var open = node.IsFork ? ActivePane.Current.OpenOf(view, node) : node.paths;
                branch = open.FirstOrDefault() ?? node.outs.FirstOrDefault(b => !b.Wired && b.outside.Length == 0) ?? node.outs.FirstOrDefault();
            }
            if (branch == null)
            {
                error = $"'{key}'에 그 길이 없습니다.";
                return null;
            }
            return new FlowSlot { after = branch.from, port = branch.fromPort, folder = node.folder };
        }

        // 고른 것을 그 칸의 그 길 뒤로 옮긴다. key를 비우면 선 없이 지금 창의 범위에 둔다.
        public string MovePickedAfter(string key, string label)
        {
            var view = ActiveView;
            if (view == null) return "지도가 없습니다.";
            if (string.IsNullOrEmpty(key)) return MovePicked(new FlowSlot { folder = view.scope });
            var node = view.nodes.FirstOrDefault(n => n.key == key);
            if (node == null) return $"없는 칸 '{key}'";
            var branch = string.IsNullOrEmpty(label) ? node.outs.FirstOrDefault(b => !b.Wired && b.outside.Length == 0) ?? node.outs.FirstOrDefault() : node.outs.FirstOrDefault(b => b.label == label);
            if (branch == null) return $"'{key}'에 그 길이 없습니다.";
            return MovePicked(new FlowSlot { after = branch.from, port = branch.fromPort, folder = node.folder });
        }

        public string CutAfter(string key, string label)
        {
            var node = ActiveView?.nodes.FirstOrDefault(n => n.key == key);
            var branch = node?.outs.FirstOrDefault(b => b.label == label && b.Wired);
            if (branch == null) return "끊을 선이 없습니다.";
            return EditMap("선 끊기", graph => FlowEdit.Cut(graph, branch.from, branch.fromPort));
        }

        // 그 자리에 새 노드 · 새 폴더를 만든다.
        public string AddAfter(string key, string label, bool folder)
        {
            var slot = SlotAfter(key, label, out var error);
            if (slot == null) return error;
            return folder ? AddFolder(slot) : AddNode(slot);
        }

        public string SetKindOf(string key, string kind)
        {
            var node = ActiveView?.nodes.FirstOrDefault(n => n.key == key);
            if (node == null || node.group) return $"없는 노드 '{key}'";
            var found = FlowEdit.Kinds().FirstOrDefault(k => k.Value == kind);
            if (found.Key == null) return $"없는 종류 '{kind}'";
            return SetKind(node.id, found.Key);
        }

        public string IntoGroup(string name)
        {
            var folder = _page?.map?.folders.FirstOrDefault(f => f.name == name);
            return folder == null ? $"없는 폴더 '{name}'" : IntoPicked(folder.id);
        }

        // 지금 창에서 그 자리(＋가 서는 칸) · 그 폴더 칸의 요소를 찾는다.
        VisualElement SpotElement(string key, string label, out string error)
        {
            error = null;
            var pane = ActivePaneIndex < _flow.childCount ? _flow[ActivePaneIndex] : null;
            if (pane == null)
            {
                error = "플로우 화면이 아닙니다.";
                return null;
            }
            var view = ActiveView;
            var node = view?.nodes.FirstOrDefault(n => n.key == key);
            VisualElement element = null;
            // 폴더 칸(길 이름 없이)이면 그 폴더에 담는 곳, 아니면 그 칸 뒤의 자리.
            if (node != null && (node.group || node.holder) && string.IsNullOrEmpty(label)) element = pane.Q(IntoName(node.group ? node.groupId : node.folder));
            if (element == null)
            {
                var slot = SlotAfter(key, label, out error);
                if (slot == null) return null;
                element = pane.Q(SlotName(slot));
            }
            if (element == null || !(element.userData is FlowSpot)) error = "그 자리는 지금 반응하지 않습니다(제자리이거나 놓을 수 없는 곳).";
            return element;
        }

        // 그 자리에 마우스를 올린 것처럼 보인다(＋ · 미리보기). on이 거짓이면 거둔다.
        public string HoverSpot(string key, string label, bool on)
        {
            var element = SpotElement(key, label, out var error);
            if (error != null) return error;
            var spot = (FlowSpot)element.userData;
            if (on) spot.show?.Invoke();
            else spot.hide?.Invoke();
            return null;
        }

        // 그 자리의 ＋를 누른다(고른 것이 없으면 메뉴가 뜨고, 있으면 옮긴다).
        public string PressSpot(string key, string label)
        {
            var element = SpotElement(key, label, out var error);
            if (error != null) return error;
            ((FlowSpot)element.userData).press?.Invoke();
            return null;
        }

        // 지금 창에서 그 칸의 상자(slot이 거짓) · 그 칸 뒤의 자리(slot이 참)의 한가운데(창 좌표). 없으면 null.
        public Vector2? PointOf(string key, string label, bool slot)
        {
            var pane = ActivePaneIndex < _flow.childCount ? _flow[ActivePaneIndex] : null;
            if (pane != null && FlowPane.IsScene(ActivePane.Scope))
            {
                // 연출 탭: 노드 · 트리거의 상자, '이름/점'이면 그 나가는 점(순간의 점).
                var found = pane.Q(slot ? TweenPortName(key, label) : TweenCellName(key));
                if (found == null) return null;
                // 상자는 머리 줄을 누른다 — 한가운데는 입력 칸이라 누르면 칸이 잡힌다.
                var bound = found.worldBound;
                return slot ? bound.center : new Vector2(bound.center.x, bound.yMin + Mathf.Min(12f, bound.height / 2f));
            }
            var shown = ActiveView;
            if (pane != null && shown != null && ActivePane.graph)
            {
                // 그래프식: 칸의 상자, '칸/길'이면 그 나가는 점('칸/'만 적으면 첫 점). '시작'은 시작 상자.
                var cell = key == StartKey ? null : shown.nodes.FirstOrDefault(n => n.key == key);
                if (key != StartKey && cell == null) return null;
                VisualElement found;
                if (!slot) found = pane.Q(CellName(key == StartKey ? shown.startId : cell.id));
                else if (key == StartKey) found = pane.Q(PortName(shown.startId, MapStartNode.NextPort));
                else
                {
                    var branch = string.IsNullOrEmpty(label) ? cell.outs.FirstOrDefault() : cell.outs.FirstOrDefault(b => b.label == label);
                    found = branch != null ? pane.Q(PortName(branch.from, branch.fromPort)) : null;
                }
                return found != null ? found.worldBound.center : (Vector2?)null;
            }
            var node = shown?.nodes.FirstOrDefault(n => n.key == key);
            if (pane == null || node == null) return null;
            VisualElement element;
            if (!slot) element = pane.Q(CellName(node.id));
            // '칸/^' = 그 칸 위의 선 표시(폴더 접기 · 펼치기).
            else if (label == "^") element = pane.Q(CellName(node.id))?.parent?.ElementAt(0);
            else
            {
                var found = SlotAfter(key, label, out _);
                element = found != null ? pane.Q(SlotName(found)) : null;
            }
            return element != null ? element.worldBound.center : (Vector2?)null;
        }

        // 끌기를 흉내 낸다: 그 칸을 집는다 → 그 자리 위로 가져간다 → 놓는다(DragEnd).
        public string DragFrom(string key)
        {
            var node = ActiveView?.nodes.FirstOrDefault(n => n.key == key);
            if (node == null) return $"없는 칸 '{key}'";
            DragStart(node.id, ActivePaneIndex);
            return null;
        }

        public string DragTo(string key, string label)
        {
            if (!_dragging) return "끌고 있는 것이 없습니다.";
            var element = SpotElement(key, label, out var error);
            if (error != null) return error;
            PlaceChip(element.worldBound.center);
            DragOver((FlowSpot)element.userData);
            return null;
        }
    }
}
