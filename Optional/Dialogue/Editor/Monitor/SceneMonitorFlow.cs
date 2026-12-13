// 플로우 줄의 자료 — 스토리 지도를 '고른 길 한 줄 + 갈림길'로 편다.
// 규칙 하나: 갈림길(나가는 선이 둘 이상인 노드)마다, 나가는 길 하나하나가 펴짐 아니면 접힘이다.
//   한 길만 펴짐 = 한 갈래(같은 줄로 이어진다) · 둘 이상 펴짐 = 트리(첫 길은 같은 줄, 나머지는 갈림길 아래의 새 줄) · 접힌 길 = 칩에 남은 노드 수.
// 플레이 중의 표시(지나온 길 · 지금 노드 · 지금 값이면 갈 길)는 펴짐 · 접힘과 따로 겹친다.
// 창(SceneMonitorWindow)은 FlowLayout.Rows가 낸 줄을 그리기만 한다. 펴짐 상태(FlowFolds)는 창이 들고 있다.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace GBible.Dialogue
{
    // 노드에서 나가는 길 하나.
    public sealed class FlowBranch
    {
        public string port = "";
        // 칩에 적는 이름(승 · 패 · 참 · 거짓 · 결과 이름).
        public string label = "";
        // 닿는 노드(선이 없으면 빈 글자).
        public string to = "";
        // 이 길로 닿을 수 있는 노드 수(접힌 칩에 적는다).
        public int count;
        // 지나온 길 · 지금 값이면 갈 길(분기 노드).
        public bool taken;
        public bool likely;
        // 이 길이 실제로 나가는 노드 · 점(그룹 칸의 길이면 그 안의 노드다).
        public string from = "";
        public string fromPort = "";
        // 보는 범위(연 그룹) 밖의 노드로 가는 길이면 그 노드의 이름.
        public string outside = "";

        public bool Wired => to.Length > 0;
    }

    // 그룹(폴더) 하나 — 지도 에셋의 GraphFolder를 옮긴 것.
    public sealed class FlowFolder
    {
        public string id = "";
        public string name = "";
        public string parent = "";
        // 그래프식에서 폴더 노드가 선 자리.
        public Vector2 position;
    }

    public sealed class FlowNode
    {
        public string id = "";
        // 창이 이 노드를 고를 때 쓰는 이름('플로우' 표의 줄 이름).
        public string key = "";
        public string kind = "";
        public string name = "";
        public bool current;
        public bool visited;
        // 그래프식에서 선 자리(0, 0이면 아직 자리가 없다 — 자동으로 놓인다).
        public Vector2 position;
        // 이 노드가 든 그룹(비면 맨 바깥). 그룹 칸이면 그 그룹이 든 그룹.
        public string folder = "";
        // 접힌 그룹 칸이다(안의 노드를 한 칸으로 보인다). groupId = 그 그룹.
        public bool group;
        // 보는 범위 안에서 이 노드를 감싼 펴진 그룹(가장 안쪽 것의 ID · 바깥부터 이은 이름). 그룹 칸이면 groupId는 자기 그룹.
        public string groupId = "";
        public string groupPath = "";
        // 빈 노드(아직 종류를 정하지 않았다). holder = 빈 그룹의 자리를 지키는 빈 노드.
        public bool blank;
        public bool holder;
        // 그룹 칸인데 안에 든 것이 없다(자리를 지키는 빈 노드뿐).
        public bool empty;
        // 그룹 칸에 든 노드 수(자리를 지키는 빈 노드는 세지 않는다).
        public int filled;
        // 이 칸이 나타내는 실제 노드(그룹 칸이면 안의 노드 전부).
        public readonly List<string> members = new List<string>();
        public readonly List<FlowBranch> outs = new List<FlowBranch>();

        // 갈 수 있는 길: 선이 이어진 것을 닿는 노드마다 하나로 묶는다(결과가 달라도 같은 노드로 가면 갈림길이 아니다 — 이름은 "함께 · 혼자"처럼 잇는다).
        public readonly List<FlowBranch> paths = new List<FlowBranch>();

        public List<FlowBranch> Wired => paths;
        public bool IsFork => paths.Count >= 2;

        internal void Group()
        {
            paths.Clear();
            foreach (var group in outs.Where(o => o.Wired).GroupBy(o => o.to))
            {
                var first = group.First();
                paths.Add(group.Count() == 1 ? first : new FlowBranch
                {
                    port = first.port, to = first.to, label = string.Join(" · ", group.Select(o => o.label).Distinct()),
                    taken = group.Any(o => o.taken), likely = group.Any(o => o.likely), from = first.from, fromPort = first.fromPort,
                });
            }
        }
    }

    public sealed class MonitorMap
    {
        public string id = "";
        // 첫 노드(시작 노드 다음).
        public string start = "";
        // 플레이 중인 판의 지도다(지나온 길 · 지금 노드가 뜻이 있다).
        public bool playing;
        public UnityEngine.Object asset;
        public readonly List<FlowNode> nodes = new List<FlowNode>();
        public readonly List<FlowFolder> folders = new List<FlowFolder>();
        // 보는 범위(연 그룹의 ID — 비면 지도 전체). FlowMaps.View가 채운다.
        public string scope = "";
        // 줄이 시작하는 노드들(첫째가 start). 시작에서 닿지 않는 떨어진 조각의 첫 노드도 든다(loose).
        public readonly List<string> starts = new List<string>();
        public readonly HashSet<string> loose = new HashSet<string>();
        // 시작 노드(그래프식에서 '시작' 상자로 선다 — 보는 범위에 없으면 빈 글자) · 그 자리 · 시작에서 이어지는 칸.
        public string startId = "";
        public Vector2 startPosition;
        public string first = "";

        public FlowNode Find(string id) => string.IsNullOrEmpty(id) ? null : nodes.FirstOrDefault(n => n.id == id);
        public FlowFolder Folder(string id) => string.IsNullOrEmpty(id) ? null : folders.FirstOrDefault(f => f.id == id);

        // 그 그룹이 inside 안에 있거나 같은 그룹인지(inside가 비면 늘 참).
        public bool Within(string folder, string inside)
        {
            if (string.IsNullOrEmpty(inside)) return true;
            for (int guard = 0; guard < 100 && !string.IsNullOrEmpty(folder); guard++)
            {
                if (folder == inside) return true;
                folder = Folder(folder)?.parent;
            }
            return false;
        }

        // inside 바로 아래부터 그 그룹까지(바깥 → 안).
        public List<FlowFolder> Chain(string folder, string inside)
        {
            var chain = new List<FlowFolder>();
            for (int guard = 0; guard < 100 && !string.IsNullOrEmpty(folder) && folder != (inside ?? ""); guard++)
            {
                var found = Folder(folder);
                if (found == null) break;
                chain.Insert(0, found);
                folder = found.parent;
            }
            return chain;
        }

        // 맨 바깥부터 그 그룹까지의 이름("A › B").
        public string PathOf(string folder) => string.Join(" › ", Chain(folder, "").Select(f => f.name));

        public string Signature()
        {
            var text = new System.Text.StringBuilder(id).Append('@').Append(start).Append(startId).Append(startPosition);
            foreach (var folder in folders) text.Append('{').Append(folder.id).Append(folder.name).Append('<').Append(folder.parent).Append(folder.position);
            foreach (var node in nodes)
            {
                text.Append('[').Append(node.key).Append(node.current ? 'c' : ' ').Append(node.visited ? 'v' : ' ').Append(node.folder).Append(node.position);
                foreach (var branch in node.outs) text.Append(branch.label).Append('>').Append(branch.to).Append(branch.taken ? 't' : ' ').Append(branch.likely ? 'l' : ' ');
            }
            return text.ToString();
        }
    }

    // 갈림길마다 펴 둔 길(창이 들고 있다). 손대지 않은 갈림길은 기본: 따라가기가 켜져 있으면 지나온 길 → 지금 값이면 갈 길 → 첫 길.
    public sealed class FlowFolds
    {
        public bool follow = true;
        readonly Dictionary<string, HashSet<string>> _open = new Dictionary<string, HashSet<string>>();
        // 펴 둔 그룹(손대지 않은 그룹은 접혀 있다 — 한 칸으로 보인다).
        readonly HashSet<string> _unfolded = new HashSet<string>();

        public bool IsFolded(string folder) => !_unfolded.Contains(folder);

        public void SetFolded(string folder, bool folded)
        {
            if (folded) _unfolded.Remove(folder);
            else _unfolded.Add(folder);
        }

        public List<FlowBranch> OpenOf(MonitorMap map, FlowNode fork)
        {
            var wired = fork.Wired;
            if (_open.TryGetValue(fork.id, out var ports)) return wired.Where(b => ports.Contains(b.port)).ToList();
            FlowBranch pick = null;
            if (follow && map.playing) pick = wired.FirstOrDefault(b => b.taken) ?? wired.FirstOrDefault(b => b.likely);
            return new List<FlowBranch> { pick ?? wired[0] };
        }

        public bool IsOpen(MonitorMap map, FlowNode fork, FlowBranch branch) => OpenOf(map, fork).Contains(branch);

        // 그 길만 편다(한 갈래로 고름).
        public void Solo(FlowNode fork, string port) => _open[fork.id] = new HashSet<string> { port };

        // 그 길을 함께 편다(트리).
        public void Add(MonitorMap map, FlowNode fork, string port)
        {
            var ports = new HashSet<string>(OpenOf(map, fork).Select(b => b.port)) { port };
            _open[fork.id] = ports;
        }

        public void Fold(MonitorMap map, FlowNode fork, string port)
        {
            var ports = new HashSet<string>(OpenOf(map, fork).Select(b => b.port));
            ports.Remove(port);
            _open[fork.id] = ports;
        }

        // 한 줄로: 모든 갈림길을 기본으로 되돌린다.
        public void Reset() => _open.Clear();

        public void ExpandAll(MonitorMap map)
        {
            foreach (var fork in map.nodes.Where(n => n.IsFork)) _open[fork.id] = new HashSet<string>(fork.Wired.Select(b => b.port));
        }

        // 보기 상태를 적고 읽는다.
        public void Export(FlowTabState state)
        {
            state.follow = follow;
            state.unfolded = _unfolded.OrderBy(v => v, StringComparer.Ordinal).ToList();
            state.open = _open.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => new FlowOpenState { fork = p.Key, ports = p.Value.OrderBy(v => v, StringComparer.Ordinal).ToList() }).ToList();
        }

        public void Import(FlowTabState state)
        {
            follow = state.follow;
            _unfolded.Clear();
            _unfolded.UnionWith(state.unfolded ?? new List<string>());
            _open.Clear();
            foreach (var open in state.open ?? new List<FlowOpenState>())
                if (!string.IsNullOrEmpty(open.fork))
                    _open[open.fork] = new HashSet<string>(open.ports ?? new List<string>());
        }

        public string Signature() => (follow ? "f" : "-") + string.Join(",", _unfolded.OrderBy(v => v, StringComparer.Ordinal)) + "/" + string.Join(";", _open.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => p.Key + ":" + string.Join(",", p.Value.OrderBy(v => v, StringComparer.Ordinal))));
    }

    // 그릴 줄 하나: 칸 자리(indent)에서 시작해 노드가 왼쪽에서 오른쪽으로 이어진다.
    public sealed class FlowRow
    {
        // 줄이 시작하는 칸(갈림길 아래의 줄이면 그 갈림길의 칸).
        public int indent;
        // 줄 머리의 이름표(갈림길 아래의 줄: 그 길의 이름). 맨 윗줄은 비어 있다.
        public string lead = "";
        public readonly List<FlowNode> nodes = new List<FlowNode>();
        // 이미 그려진 노드로 돌아오는 길이면 "→ 노드 이름으로". 보는 범위 밖으로 나가면 "→ 밖 · 노드 이름".
        public string tail = "";
        // 노드 사이의 선(links[i] = nodes[i]에서 nodes[i + 1]로 가는 길).
        public readonly List<FlowBranch> links = new List<FlowBranch>();
        // 시작에서 닿지 않는 떨어진 조각의 줄이다.
        public bool loose;
        // 갈림길 아래의 줄이면 그 갈림길에서 이 줄로 들어오는 길.
        public FlowBranch entry;
        // 갈림길 아래의 줄이면 그 갈림길이 선 줄과 그 줄에서의 자리.
        public FlowRow parent;
        public int parentIndex = -1;
        // 줄 끝에서 이미 그려진 노드 · 범위 밖으로 가는 선(tail이 적힌 줄).
        public FlowBranch tailLink;
    }

    // 플로우 화면의 창 하나: 탭(첫 탭 = 지도 전체, 나머지 = 연 그룹)마다 펴짐 상태를 따로 든다.
    public sealed class FlowPane
    {
        public readonly List<string> tabs = new List<string> { "" };
        public int active;
        public float zoom = 1f;
        // 그래프식으로 본다(아니면 타임라인식). 그래프식의 화면 자리(탭마다).
        public bool graph;
        readonly Dictionary<string, Vector2> _pans = new Dictionary<string, Vector2>();
        readonly Dictionary<string, float> _zooms = new Dictionary<string, float>();
        readonly Dictionary<string, FlowFolds> _folds = new Dictionary<string, FlowFolds>();

        // 연출 탭(장면 · 이벤트 노드의 트윈 화면): 탭 이름이 'scene:' + 그 지도 노드의 ID다.
        public const string ScenePrefix = "scene:";
        public static bool IsScene(string scope) => !string.IsNullOrEmpty(scope) && scope.StartsWith(ScenePrefix, StringComparison.Ordinal);
        public static string SceneNode(string scope) => IsScene(scope) ? scope.Substring(ScenePrefix.Length) : "";
        // 지도에 없는 시험 장면(StageDemos — 'scene:@이름'): AI가 확장 출구를 연출 탭에서 볼 때 쓴다. 지도를 바꾸지 않는다.
        public const string LoosePrefix = "@";
        public static bool IsLoose(string scope) => SceneNode(scope).StartsWith(LoosePrefix, StringComparison.Ordinal);
        public static string LooseName(string scope) => IsLoose(scope) ? SceneNode(scope).Substring(LoosePrefix.Length) : "";
        // 화면 자리 · 배율을 탭마다 따로 드는 탭(그래프식 · 연출 탭).
        bool Free => graph || IsScene(Scope);

        public Vector2 Pan
        {
            get => _pans.TryGetValue(Scope, out var pan) ? pan : Vector2.zero;
            set => _pans[Scope] = value;
        }

        // 지금 탭의 배율: 그래프식은 탭마다 따로 든다(전체 보기가 배율을 바꿔도 타임라인식의 배율은 그대로다).
        public float Zoom
        {
            get => !Free ? zoom : _zooms.TryGetValue(Scope, out var found) ? found : 1f;
            set
            {
                if (Free) _zooms[Scope] = value;
                else zoom = value;
            }
        }

        // 지금 탭의 그래프식 화면 자리를 한 번이라도 잡았다(아니면 처음 볼 때 전체가 보이게 맞춘다).
        public bool Framed => _pans.ContainsKey(Scope);

        // 잡아 둔 화면 자리 · 배율을 잊는다(다음에 그릴 때 전체가 보이게 다시 맞춘다).
        public void Unframe()
        {
            _pans.Remove(Scope);
            _zooms.Remove(Scope);
        }

        // 지금 탭을 볼 때의 펴짐 상태: 그래프식에서는 폴더가 늘 노드 하나다(접힘). 타임라인식의 펴짐 상태는 건드리지 않는다(토글해도 그대로 남는다).
        public FlowFolds Shown => graph ? new FlowFolds() : Current;

        // 보기 상태를 적고 읽는다: 탭 · 배율 · 어느 식인지 · 탭마다의 화면 자리와 펴짐 상태.
        public FlowPaneState Export()
        {
            var state = new FlowPaneState { tabs = tabs.ToList(), active = active, zoom = zoom, graph = graph };
            foreach (var scope in _folds.Keys.Concat(_pans.Keys).Concat(_zooms.Keys).Distinct().OrderBy(v => v, StringComparer.Ordinal).ToList())
            {
                var tab = new FlowTabState { scope = scope, framed = _pans.ContainsKey(scope), pan = _pans.TryGetValue(scope, out var pan) ? pan : Vector2.zero, zoom = _zooms.TryGetValue(scope, out var zoomed) ? zoomed : 1f };
                Folds(scope).Export(tab);
                state.views.Add(tab);
            }
            return state;
        }

        public static FlowPane Import(FlowPaneState state)
        {
            var pane = new FlowPane { zoom = state.zoom > 0 ? state.zoom : 1f, graph = state.graph };
            foreach (var tab in state.tabs ?? new List<string>())
                if (!string.IsNullOrEmpty(tab) && !pane.tabs.Contains(tab))
                    pane.tabs.Add(tab);
            pane.active = Math.Max(0, Math.Min(state.active, pane.tabs.Count - 1));
            foreach (var tab in state.views ?? new List<FlowTabState>())
            {
                var scope = tab.scope ?? "";
                if (tab.framed || tab.pan != Vector2.zero) pane._pans[scope] = tab.pan;
                if (tab.zoom > 0 && !Mathf.Approximately(tab.zoom, 1f)) pane._zooms[scope] = tab.zoom;
                pane.Folds(scope).Import(tab);
            }
            return pane;
        }

        public string Scope => tabs[Math.Max(0, Math.Min(active, tabs.Count - 1))];
        public FlowFolds Current => Folds(Scope);

        public FlowFolds Folds(string scope)
        {
            if (!_folds.TryGetValue(scope, out var folds)) _folds[scope] = folds = new FlowFolds();
            return folds;
        }

        // 그 그룹을 탭으로 연다(이미 열려 있으면 그 탭으로 간다).
        public void Open(string scope)
        {
            var at = tabs.IndexOf(scope);
            if (at < 0)
            {
                tabs.Add(scope);
                at = tabs.Count - 1;
            }
            active = at;
        }

        public void Close(int index)
        {
            if (index <= 0 || index >= tabs.Count) return;
            tabs.RemoveAt(index);
            if (active >= index) active = Math.Max(0, active - 1);
        }

        // 없어진 그룹의 탭을 닫는다.
        public void Prune(MonitorMap map)
        {
            for (int i = tabs.Count - 1; i > 0; i--)
                if (IsLoose(tabs[i]) ? StageDemos.SceneFor(LooseName(tabs[i])) == null : IsScene(tabs[i]) ? map.Find(SceneNode(tabs[i])) == null : map.Folder(tabs[i]) == null)
                    Close(i);
        }
    }

    // 보기 상태 파일(UserSettings/MomoiProject/FlowView.json — 사람마다 다르다, 지도마다 하나씩).
    [Serializable]
    public sealed class FlowViewFile
    {
        public List<FlowMapState> maps = new List<FlowMapState>();
    }

    [Serializable]
    public sealed class FlowMapState
    {
        public string map = "";
        public int pane;
        public List<FlowPaneState> panes = new List<FlowPaneState>();
    }

    [Serializable]
    public sealed class FlowPaneState
    {
        public List<string> tabs = new List<string>();
        public int active;
        public float zoom = 1f;
        public bool graph;
        public List<FlowTabState> views = new List<FlowTabState>();
    }

    [Serializable]
    public sealed class FlowTabState
    {
        public string scope = "";
        // 그래프식의 화면 자리 · 배율(framed = 자리를 잡은 적이 있다).
        public bool framed;
        public Vector2 pan;
        public float zoom = 1f;
        public bool follow = true;
        public List<string> unfolded = new List<string>();
        public List<FlowOpenState> open = new List<FlowOpenState>();
    }

    [Serializable]
    public sealed class FlowOpenState
    {
        public string fork = "";
        public List<string> ports = new List<string>();
    }

    public static class FlowLayout
    {
        public static List<FlowRow> Rows(MonitorMap map, FlowFolds folds)
        {
            var rows = new List<FlowRow>();
            if (map == null) return rows;
            var starts = map.starts.Count > 0 ? map.starts : new List<string> { map.start };
            var placed = new HashSet<string>();
            foreach (var start in starts)
                if (map.Find(start) != null && !placed.Contains(start))
                    Walk(map, folds ?? new FlowFolds(), rows, placed, start, 0, "", map.loose.Contains(start), null, null, -1);
            return rows;
        }

        static void Walk(MonitorMap map, FlowFolds folds, List<FlowRow> rows, HashSet<string> placed, string from, int indent, string lead, bool loose, FlowBranch entry, FlowRow parent, int parentIndex)
        {
            var row = new FlowRow { indent = indent, lead = lead, loose = loose, entry = entry, parent = parent, parentIndex = parentIndex };
            rows.Add(row);
            var pending = new List<(int column, FlowBranch branch, int index)>();
            // 이름표가 한 칸을 차지한다.
            var column = indent + (lead.Length > 0 ? 1 : 0);
            var id = from;
            FlowBranch step = null;
            for (int guard = 0; guard < 1000; guard++)
            {
                var node = map.Find(id);
                if (node == null) break;
                if (!placed.Add(id))
                {
                    row.tail = $"{node.name}(으)로";
                    row.tailLink = step ?? entry;
                    break;
                }
                if (row.nodes.Count > 0 && step != null) row.links.Add(step);
                row.nodes.Add(node);
                var wired = node.Wired;
                if (wired.Count == 0)
                {
                    var exit = node.outs.FirstOrDefault(o => o.outside.Length > 0);
                    if (exit != null)
                    {
                        row.tail = $"밖 · {exit.outside}";
                        row.tailLink = exit;
                    }
                    break;
                }
                if (wired.Count == 1)
                {
                    step = wired[0];
                    id = step.to;
                    column++;
                    continue;
                }
                var open = folds.OpenOf(map, node);
                if (open.Count == 0) break;
                foreach (var extra in open.Skip(1)) pending.Add((column, extra, row.nodes.Count - 1));
                step = open[0];
                id = step.to;
                column++;
            }
            // 오른쪽 갈림길의 줄부터 놓는다(왼쪽 갈림길 아래가 비어, 어느 갈림길의 줄인지 자리로 보인다).
            for (int i = pending.Count - 1; i >= 0; i--) Walk(map, folds, rows, placed, pending[i].branch.to, pending[i].column, pending[i].branch.label, loose, pending[i].branch, row, pending[i].index);
        }
    }

    public static class FlowMaps
    {
        public static string ResultLabel(string result)
        {
            switch (result)
            {
                case BattleMapNode.Win: return "승";
                case BattleMapNode.Lose: return "패";
                case MapBranchNode.TruePort: return "참";
                case MapBranchNode.FalsePort: return "거짓";
                default: return string.IsNullOrEmpty(result) ? "다음" : result;
            }
        }

        public static string KindOf(MapNode node)
        {
            switch (node)
            {
                case EventMapNode _: return "이벤트";
                case SceneMapNode _: return "장면";
                case BattleMapNode _: return "전투";
                case MapBranchNode _: return "분기";
                case EndingMapNode _: return "엔딩";
                case MapStartNode _: return "시작";
                case BlankMapNode blank: return blank.holder ? "빈 자리" : "빈 노드";
                default: return string.IsNullOrEmpty(node?.title) ? "노드" : node.title;
            }
        }

        // 지도 에셋을 플로우 자료로. story가 있으면(그 지도를 플레이 중) 지나온 길 · 지금 노드를, values가 있으면 분기 노드가 지금 값으로 갈 길을 표시한다.
        public static MonitorMap Build(StoryMapAsset asset, StoryState story = null, IStoryValueReader values = null, string startId = null)
        {
            if (asset == null) return null;
            var map = new MonitorMap { id = asset.MapId, asset = asset };
            var graph = asset.graph;
            foreach (var folder in graph.folders)
                if (folder != null)
                    map.folders.Add(new FlowFolder { id = folder.id, name = folder.name, parent = folder.parent ?? "", position = folder.position });
            var start = asset.StartNode(string.IsNullOrEmpty(startId) ? MapStartNode.DefaultId : startId) ?? graph.OfType<MapStartNode>().FirstOrDefault();
            map.start = start != null ? (graph.Next(start, MapStartNode.NextPort) as MapNode)?.guid ?? "" : "";
            if (start != null)
            {
                map.startId = start.guid;
                map.startPosition = start.position;
                map.first = map.start;
            }
            map.playing = story != null && story.map == asset.MapId;

            var taken = new Dictionary<string, string>();
            if (map.playing)
                foreach (var step in story.trail)
                    taken[step.node] = graph.Find(step.node) is MapBranchNode ? step.result : MapRequestNode.ResultPort(string.IsNullOrEmpty(step.result) ? StoryResults.Default : step.result);

            var used = new HashSet<string>();
            foreach (var node in graph.OfType<MapNode>())
            {
                if (node is MapStartNode) continue;
                var empty = node is BlankMapNode none ? none.holder ? "여기에 놓기" : "새 노드" : "(비어 있음)";
                var flow = new FlowNode { id = node.guid, kind = KindOf(node), name = string.IsNullOrEmpty(node.Summary) ? empty : node.Summary, position = node.position };
                flow.blank = node is BlankMapNode;
                flow.holder = node is BlankMapNode place && place.holder;
                flow.folder = map.Folder(node.folder) != null ? node.folder : "";
                flow.members.Add(node.guid);
                flow.key = $"{flow.kind} · {flow.name}";
                for (int n = 2; !used.Add(flow.key); n++) flow.key = $"{flow.kind} · {flow.name} #{n}";
                flow.current = map.playing && story.node == node.guid;
                flow.visited = flow.current || taken.ContainsKey(node.guid);
                string likely = null;
                if (node is MapBranchNode branch && values != null && !taken.ContainsKey(node.guid))
                    likely = branch.condition == null || branch.condition.Evaluate(values) ? MapBranchNode.TruePort : MapBranchNode.FalsePort;
                foreach (var port in node.Ports.Where(p => p.Side == PortSide.Out && p.Kind == PortKind.Flow))
                {
                    var label = node is MapBranchNode ? port.Id : port.Label;
                    flow.outs.Add(new FlowBranch
                    {
                        port = port.Id, label = ResultLabel(label), to = (graph.Next(node, port.Id) as MapNode)?.guid ?? "",
                        taken = taken.TryGetValue(node.guid, out var went) && went == port.Id, likely = likely == port.Id,
                        from = node.guid, fromPort = port.Id,
                    });
                }
                map.nodes.Add(flow);
            }
            if (map.start.Length > 0) map.starts.Add(map.start);
            Finish(map);
            return map;
        }

        static void Finish(MonitorMap map)
        {
            foreach (var node in map.nodes) node.Group();
            foreach (var node in map.nodes)
                foreach (var branch in node.outs.Where(o => o.Wired).Concat(node.paths))
                    branch.count = Reach(map, branch.to);
        }

        public const string GroupPrefix = "group:";
        public static bool IsGroup(string id) => id != null && id.StartsWith(GroupPrefix, StringComparison.Ordinal);
        public static string FolderId(string id) => IsGroup(id) ? id.Substring(GroupPrefix.Length) : "";

        // 지도를 한 범위(scope = 연 그룹, 비면 지도 전체)로 본 모습. 접힌 그룹은 안의 노드가 한 칸(그룹 칸)이 되고, 펴진 그룹의 노드는 그대로 줄에 선다.
        // 시작에서 닿지 않는 노드(떨어진 조각)도 줄로 선다(loose). 그룹을 열어 보면 밖에서 들어오는 노드가 첫 줄이다.
        public static MonitorMap View(MonitorMap full, string scope = "", FlowFolds folds = null)
        {
            if (full == null) return null;
            folds = folds ?? new FlowFolds();
            scope = full.Folder(scope) != null ? scope : "";
            var view = new MonitorMap { id = full.id, asset = full.asset, playing = full.playing, scope = scope };
            view.folders.AddRange(full.folders);

            // 노드마다 보일 칸: 접힌 그룹 안이면(가장 바깥의 접힌 그룹) 그 그룹 칸, 아니면 자기 자신. 범위 밖이면 없다.
            var shown = new Dictionary<string, FlowNode>();
            var cells = new Dictionary<string, FlowNode>();
            var keys = new HashSet<string>(full.nodes.Select(n => n.key));
            foreach (var node in full.nodes)
            {
                if (!full.Within(node.folder, scope)) continue;
                var chain = full.Chain(node.folder, scope);
                var at = chain.FindIndex(f => folds.IsFolded(f.id));
                if (at < 0)
                {
                    var copy = new FlowNode
                    {
                        id = node.id, key = node.key, kind = node.kind, name = node.name, current = node.current, visited = node.visited, folder = node.folder,
                        blank = node.blank, holder = node.holder, position = node.position,
                        groupId = chain.Count > 0 ? chain[chain.Count - 1].id : "", groupPath = string.Join(" › ", chain.Select(f => f.name)),
                    };
                    copy.members.Add(node.id);
                    shown[node.id] = copy;
                    view.nodes.Add(copy);
                    continue;
                }
                var folded = chain[at];
                if (!cells.TryGetValue(folded.id, out var cell))
                {
                    cell = new FlowNode
                    {
                        id = GroupPrefix + folded.id, kind = "폴더", name = folded.name, group = true, empty = true, folder = folded.parent, groupId = folded.id, position = folded.position,
                        groupPath = string.Join(" › ", chain.Take(at).Select(f => f.name)),
                    };
                    cell.key = $"폴더 · {folded.name}";
                    for (int n = 2; !keys.Add(cell.key); n++) cell.key = $"폴더 · {folded.name} #{n}";
                    cells[folded.id] = cell;
                    view.nodes.Add(cell);
                }
                cell.members.Add(node.id);
                cell.empty &= node.holder;
                if (!node.holder) cell.filled++;
                cell.current |= node.current;
                cell.visited |= node.visited;
                shown[node.id] = cell;
            }

            // 그룹 칸은 안의 마지막 노드(안에서 더 이어지지 않는 노드)의 나가는 길을 그대로 든다 — 선이 빈 점까지. 그래서 그 노드와 같은 갈림길 모양이 된다.
            // 그 앞의 노드에서 그룹 밖으로 나가는 선은 그 뒤에 붙는다.
            var early = new Dictionary<FlowNode, List<FlowBranch>>();
            foreach (var node in full.nodes)
            {
                if (!shown.TryGetValue(node.id, out var owner)) continue;
                var last = !owner.group || !node.outs.Any(b => b.Wired && shown.TryGetValue(b.to, out var inner) && inner == owner);
                foreach (var branch in node.outs)
                {
                    var port = owner.group ? node.id + ":" + branch.port : branch.port;
                    var next = new FlowBranch { port = port, label = branch.label, taken = branch.taken, likely = branch.likely, from = node.id, fromPort = branch.port };
                    if (branch.Wired)
                    {
                        if (shown.TryGetValue(branch.to, out var target))
                        {
                            // 그룹 안에서 도는 선은 그룹 칸에 보이지 않는다.
                            if (target == owner) continue;
                            next.to = target.id;
                        }
                        else next.outside = full.Find(branch.to)?.name ?? "";
                    }
                    else if (!last) continue;
                    if (last) owner.outs.Add(next);
                    else
                    {
                        if (!early.TryGetValue(owner, out var list)) early[owner] = list = new List<FlowBranch>();
                        list.Add(next);
                    }
                }
            }
            foreach (var pair in early) pair.Key.outs.AddRange(pair.Value);

            // 줄이 시작하는 곳: 지도 전체면 시작 노드 다음, 그룹을 열었으면 밖에서 들어오는 노드. 닿지 않는 것은 떨어진 조각.
            if (scope.Length == 0)
            {
                if (shown.TryGetValue(full.start, out var first)) view.starts.Add(first.id);
                view.startId = full.startId;
                view.startPosition = full.startPosition;
                view.first = first?.id ?? "";
            }
            else
                foreach (var node in full.nodes)
                {
                    if (shown.ContainsKey(node.id)) continue;
                    foreach (var branch in node.outs)
                        if (branch.Wired && shown.TryGetValue(branch.to, out var entry) && !view.starts.Contains(entry.id))
                            view.starts.Add(entry.id);
                }
            foreach (var node in view.nodes) node.Group();
            var seen = new HashSet<string>();
            foreach (var start in view.starts) Spread(view, start, seen);
            while (true)
            {
                var rest = view.nodes.Where(n => !seen.Contains(n.id)).ToList();
                if (rest.Count == 0) break;
                var head = rest.FirstOrDefault(n => !rest.Any(o => o != n && o.paths.Any(b => b.to == n.id))) ?? rest[0];
                view.starts.Add(head.id);
                view.loose.Add(head.id);
                Spread(view, head.id, seen);
            }
            view.start = view.starts.FirstOrDefault() ?? "";
            Finish(view);
            return view;
        }

        static void Spread(MonitorMap map, string from, HashSet<string> seen, ICollection<string> stop = null)
        {
            var queue = new Queue<string>();
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                var node = map.Find(queue.Dequeue());
                if (node == null || (stop != null && stop.Contains(node.id)) || !seen.Add(node.id)) continue;
                foreach (var branch in node.paths) queue.Enqueue(branch.to);
            }
        }

        // 고른 칸에 딸린 곁가지: 고른 갈림길에서 줄을 따라가는 길(펴 둔 첫 길, 없으면 첫 길) 말고 다른 길로만 닿는 칸들.
        // 옮기기 · 묶기는 이것까지 함께 든다(부모를 옮기면 자식도 따라온다). 다른 데서도 들어오는 칸은 두고 간다.
        public static List<string> Sides(MonitorMap view, FlowFolds folds, ICollection<string> picked)
        {
            var carried = new List<string>();
            if (view == null || picked == null || picked.Count == 0) return carried;
            folds = folds ?? new FlowFolds();
            var set = new HashSet<string>(picked);
            var main = new HashSet<string>();
            var sides = new List<string>();
            foreach (var id in picked)
            {
                var node = view.Find(id);
                if (node == null || node.paths.Count == 0) continue;
                var open = node.IsFork ? folds.OpenOf(view, node) : node.paths;
                var keep = open.Count > 0 ? open[0] : node.paths[0];
                foreach (var path in node.paths)
                {
                    if (path == keep) Spread(view, path.to, main, set);
                    else sides.Add(path.to);
                }
            }
            var found = new HashSet<string>();
            var stop = new HashSet<string>(set);
            stop.UnionWith(main);
            foreach (var side in sides) Spread(view, side, found, stop);
            // 고른 것 · 곁가지 밖에서 들어오는 선이 있는 칸은 뺀다(빼면 그 뒤의 칸도 다시 본다).
            for (var changed = true; changed;)
            {
                changed = false;
                foreach (var node in view.nodes)
                {
                    if (set.Contains(node.id) || found.Contains(node.id)) continue;
                    foreach (var path in node.paths)
                        changed |= found.Remove(path.to);
                }
            }
            foreach (var node in view.nodes)
                if (found.Contains(node.id))
                    carried.Add(node.id);
            return carried;
        }

        // 그 노드부터 닿을 수 있는 노드 수.
        static int Reach(MonitorMap map, string from)
        {
            var seen = new HashSet<string>();
            var queue = new Queue<string>();
            queue.Enqueue(from);
            while (queue.Count > 0 && seen.Count < 99)
            {
                var id = queue.Dequeue();
                var node = map.Find(id);
                if (node == null || !seen.Add(id)) continue;
                foreach (var branch in node.paths) queue.Enqueue(branch.to);
            }
            return seen.Count;
        }
    }

    // 그래프식의 자리. 적어 둔 자리가 있으면 그대로, 없으면(0, 0) 타임라인 모양(모든 갈림길을 편 줄)으로 놓는다.
    // 상자의 크기는 여기서 정한다(그리는 쪽과 선을 그리는 쪽이 같은 셈을 쓴다): 머리(종류 · 이름) + 나가는 점이 둘 이상이면 점마다 한 줄.
    public static class FlowGraphLayout
    {
        public const float NodeWidth = 180;
        public const float HeadHeight = 46;
        public const float PortHeight = 20;
        public const float PitchX = 250;
        public const float RowGap = 50;
        public const float Margin = 40;

        public static float HeightOf(FlowNode node) => HeadHeight + (node != null && node.outs.Count > 1 ? node.outs.Count * PortHeight + 6 : 0);

        // 들어오는 점 · 나가는 점의 한가운데(상자의 왼쪽 위 = at).
        public static Vector2 InPoint(Vector2 at) => at + new Vector2(0, HeadHeight / 2);

        public static Vector2 OutPoint(Vector2 at, FlowNode node, int index) =>
            node == null || node.outs.Count <= 1 ? at + new Vector2(NodeWidth, HeadHeight / 2) : at + new Vector2(NodeWidth, HeadHeight + index * PortHeight + PortHeight / 2);

        // 타임라인 모양으로 놓은 자리(시작 상자가 맨 앞 칸).
        public static Dictionary<string, Vector2> Auto(MonitorMap view)
        {
            var result = new Dictionary<string, Vector2>();
            if (view == null) return result;
            var folds = new FlowFolds();
            folds.ExpandAll(view);
            var shift = view.startId.Length > 0 ? 1 : 0;
            var y = Margin;
            foreach (var row in FlowLayout.Rows(view, folds))
            {
                var column = row.indent + (row.lead.Length > 0 ? 1 : 0) + shift;
                var tall = 0f;
                for (int i = 0; i < row.nodes.Count; i++)
                {
                    if (result.ContainsKey(row.nodes[i].id)) continue;
                    result[row.nodes[i].id] = new Vector2(Margin + (column + i) * PitchX, y);
                    tall = Mathf.Max(tall, HeightOf(row.nodes[i]));
                }
                if (tall > 0) y += tall + RowGap;
            }
            foreach (var node in view.nodes)
            {
                if (result.ContainsKey(node.id)) continue;
                result[node.id] = new Vector2(Margin, y);
                y += HeightOf(node) + RowGap;
            }
            if (view.startId.Length > 0) result[view.startId] = new Vector2(Margin, Margin);
            return result;
        }

        // 칸마다 설 자리(시작 상자도 든다). unplaced = 적어 둔 자리가 없어 자동으로 놓은 칸 — 그래프식에서 무엇을 고치면 그 자리도 함께 적어 둔다(뒤에 저절로 움직이지 않게).
        public static Dictionary<string, Vector2> Positions(MonitorMap view, out Dictionary<string, Vector2> unplaced)
        {
            var positions = new Dictionary<string, Vector2>();
            var loose = new Dictionary<string, Vector2>();
            unplaced = loose;
            if (view == null) return positions;
            var auto = Auto(view);
            // 자리가 있는 칸이 있으면 그 아래에 놓는다(겹치지 않게).
            var below = 0f;
            foreach (var node in view.nodes)
                if (node.position != Vector2.zero)
                    below = Mathf.Max(below, node.position.y + HeightOf(node) + RowGap - Margin);
            if (view.startId.Length > 0 && view.startPosition != Vector2.zero) below = Mathf.Max(below, view.startPosition.y + HeadHeight + RowGap - Margin);
            void Put(string id, Vector2 stored)
            {
                if (stored != Vector2.zero)
                {
                    positions[id] = stored;
                    return;
                }
                var at = (auto.TryGetValue(id, out var found) ? found : new Vector2(Margin, Margin)) + new Vector2(0, below);
                positions[id] = at;
                loose[id] = at;
            }
            foreach (var node in view.nodes) Put(node.id, node.position);
            if (view.startId.Length > 0) Put(view.startId, view.startPosition);
            return positions;
        }
    }

    // 옮겨 놓을 자리: 그 노드의 그 점 뒤(after · port — 그 선에 끼운다), after가 비면 선 없이 그 그룹(folder)에 떼어 둔다.
    public sealed class FlowSlot
    {
        public string after = "";
        public string port = "";
        public string folder = "";
    }

    // 지도 에셋의 배치를 고친다(그룹 · 옮기기 · 선 끊기). 고른 것은 노드 ID나 그룹 칸("group:폴더 ID")이다. 안 되면 까닭, 되면 null.
    public static class FlowEdit
    {
        public static string ParentOf(NodeGraph graph, string id) =>
            FlowMaps.IsGroup(id) ? graph.Folder(FlowMaps.FolderId(id))?.parent ?? "" : graph.Find(id)?.folder ?? "";

        static void Place(NodeGraph graph, string id, string folder)
        {
            if (FlowMaps.IsGroup(id))
            {
                var moved = graph.Folder(FlowMaps.FolderId(id));
                if (moved != null) moved.parent = folder ?? "";
            }
            else
            {
                var node = graph.Find(id);
                if (node != null) node.folder = folder ?? "";
            }
        }

        // 고른 것을 실제 노드로 편다(그룹 칸은 그 안의 노드 전부 — 안쪽 그룹의 것까지). 고른 차례 그대로.
        public static List<GraphNode> Nodes(NodeGraph graph, IEnumerable<string> picked)
        {
            var nodes = new List<GraphNode>();
            foreach (var id in picked)
            {
                if (FlowMaps.IsGroup(id))
                {
                    var folder = FlowMaps.FolderId(id);
                    if (graph.Folder(folder) == null) continue;
                    foreach (var node in graph.nodes)
                        if (node != null && !string.IsNullOrEmpty(node.folder) && graph.FolderWithin(node.folder, folder) && !nodes.Contains(node))
                            nodes.Add(node);
                }
                else
                {
                    var node = graph.Find(id);
                    if (node != null && !nodes.Contains(node)) nodes.Add(node);
                }
            }
            return nodes;
        }

        // 고른 것을 새 그룹으로 묶는다. 새 그룹은 고른 것이 든 그룹 안에 생긴다(그룹 안의 그룹).
        public static string Group(NodeGraph graph, IList<string> picked, string name, out string folderId)
        {
            folderId = "";
            if (picked == null || picked.Count == 0) return "묶을 노드를 먼저 고르세요.";
            var parent = ParentOf(graph, picked[0]);
            if (picked.Any(p => ParentOf(graph, p) != parent)) return "같은 폴더 안에 있는 것끼리만 묶을 수 있습니다.";
            if (string.IsNullOrWhiteSpace(name)) name = NewName(graph);
            var folder = new GraphFolder { name = name.Trim(), parent = parent };
            // 그래프식의 자리: 묶은 것들의 한가운데(자리가 있는 것만 센다).
            var spots = picked.Select(id => PositionOf(graph, id)).Where(p => p != Vector2.zero).ToList();
            if (spots.Count > 0) folder.position = new Vector2(spots.Average(p => p.x), spots.Average(p => p.y));
            graph.folders.Add(folder);
            foreach (var id in picked) Place(graph, id, folder.id);
            folderId = folder.id;
            Tidy(graph);
            return null;
        }

        // 그룹을 푼다: 안의 노드 · 그룹이 한 단계 밖으로 나온다.
        public static string Ungroup(NodeGraph graph, string folderId)
        {
            var folder = graph.Folder(folderId);
            if (folder == null) return "없는 폴더입니다.";
            foreach (var node in graph.nodes)
                if (node != null && node.folder == folderId)
                    node.folder = folder.parent ?? "";
            foreach (var child in graph.folders)
                if (child.parent == folderId)
                    child.parent = folder.parent ?? "";
            graph.folders.Remove(folder);
            Tidy(graph);
            return null;
        }

        public static string Rename(NodeGraph graph, string folderId, string name)
        {
            var folder = graph.Folder(folderId);
            if (folder == null) return "없는 폴더입니다.";
            if (string.IsNullOrWhiteSpace(name)) return "이름을 적어 주세요.";
            folder.name = name.Trim();
            return null;
        }

        // 선 하나를 끊는다(뒤쪽은 떨어진 조각이 된다).
        public static string Cut(NodeGraph graph, string from, string port)
        {
            return graph.edges.RemoveAll(e => e.fromNode == from && e.fromPort == port) > 0 ? null : "끊을 선이 없습니다.";
        }

        static bool FlowOut(PortInfo port) => port.Side == PortSide.Out && port.Kind == PortKind.Flow;

        // 들어내기: 그 노드들과 밖을 잇던 선을 뗀다. 나가던 곳이 한 곳이면 들어오던 선을 그곳으로 이어 빠진 자리를 메운다.
        static void Lift(NodeGraph graph, HashSet<string> set)
        {
            var entries = graph.edges.Where(e => !set.Contains(e.fromNode) && set.Contains(e.toNode)).ToList();
            var exits = graph.edges.Where(e => set.Contains(e.fromNode) && !set.Contains(e.toNode)).ToList();
            var targets = exits.Select(e => e.toNode).Distinct().ToList();
            foreach (var edge in entries)
            {
                if (targets.Count == 1 && edge.fromNode != targets[0])
                {
                    edge.toNode = targets[0];
                    edge.toPort = GraphNode.FlowInPort;
                }
                else graph.edges.Remove(edge);
            }
            foreach (var edge in exits) graph.edges.Remove(edge);
        }

        // 고른 것을 그 자리로 옮긴다.
        //   들어내기: 고른 것과 밖을 잇던 선을 뗀다. 나가던 곳이 한 곳이면 들어오던 선을 그곳으로 이어 빠진 자리를 메운다.
        //   놓기: 자리의 선(after · port → 다음)에 끼운다 — after → 고른 것의 머리, 고른 것의 끝(선이 빈 나가는 점) → 다음. after가 비면 선 없이 둔다.
        //   그룹: 고른 것은 자리의 그룹(slot.folder)에 든다. 고른 그룹 안의 것은 그 그룹 안에 그대로 있다.
        //   곁가지(sides): 고른 것에 딸려 함께 가는 것. 선은 그대로 붙어 가고, 머리 · 끝은 고른 것에서만 찾는다.
        public static string Move(NodeGraph graph, IList<string> picked, FlowSlot slot, IList<string> sides = null)
        {
            var error = Insert(graph, picked, slot, sides);
            if (error == null) Tidy(graph);
            return error;
        }

        static string Insert(NodeGraph graph, IList<string> picked, FlowSlot slot, IList<string> sides = null)
        {
            var nodes = Nodes(graph, picked ?? new List<string>());
            if (nodes.Count == 0) return "옮길 노드를 먼저 고르세요.";
            slot = slot ?? new FlowSlot();
            sides = sides ?? new List<string>();
            var set = new HashSet<string>(nodes.Select(n => n.guid));
            set.UnionWith(Nodes(graph, sides).Select(n => n.guid));
            var home = ParentOf(graph, picked[0]);
            if (slot.after.Length > 0 && set.Contains(slot.after)) return "고른 노드의 바로 뒤로는 옮길 수 없습니다.";
            if (picked.Any(p => FlowMaps.IsGroup(p) && slot.folder.Length > 0 && graph.FolderWithin(slot.folder, FlowMaps.FolderId(p)))) return "폴더를 자기 안으로는 옮길 수 없습니다.";
            GraphNode after = null;
            if (slot.after.Length > 0)
            {
                after = graph.Find(slot.after);
                var port = after?.Port(slot.port);
                if (port == null || !FlowOut(port.Value)) return "놓을 자리를 찾을 수 없습니다.";
            }
            var head = nodes.FirstOrDefault(n => !graph.edges.Any(e => e.toNode == n.guid && set.Contains(e.fromNode))) ?? nodes[0];
            if (after != null && head.Port(GraphNode.FlowInPort) == null) return "시작 노드는 선 뒤에 놓을 수 없습니다.";

            Lift(graph, set);
            if (after != null)
            {
                var next = graph.Next(after, slot.port);
                graph.Connect(after.guid, slot.port, head.guid, GraphNode.FlowInPort);
                if (next != null && !set.Contains(next.guid))
                    for (int i = nodes.Count - 1; i >= 0; i--)
                    {
                        var free = nodes[i].Ports.Where(FlowOut).Where(p => !graph.HasWireFrom(nodes[i].guid, p.Id)).ToList();
                        if (free.Count == 0) continue;
                        graph.Connect(nodes[i].guid, free[0].Id, next.guid, GraphNode.FlowInPort);
                        break;
                    }
            }
            foreach (var id in picked) Place(graph, id, slot.folder);
            // 곁가지는 고른 것과 같은 폴더에 있던 것만 따라 들어간다(다른 폴더에 든 것은 그 폴더에 그대로).
            foreach (var id in sides)
                if (!picked.Contains(id) && ParentOf(graph, id) == home)
                    Place(graph, id, slot.folder);
            return null;
        }

        // 그 자리로 옮겨도 달라지는 것이 없는지(제자리): 고른 것의 바로 뒤, 그리고 한 덩이로 이어진 고른 것의 바로 앞.
        // 고른 것이 같을 때 자리마다 물어보는 함수를 돌려준다.
        public static Func<FlowSlot, bool> InPlace(NodeGraph graph, IEnumerable<string> picked)
        {
            var set = new HashSet<string>(Nodes(graph, picked ?? new List<string>()).Select(n => n.guid));
            if (set.Count == 0) return _ => false;
            var entries = graph.edges.Count(e => !set.Contains(e.fromNode) && set.Contains(e.toNode));
            return slot =>
            {
                if (slot == null || slot.after.Length == 0) return false;
                if (set.Contains(slot.after)) return true;
                var next = graph.Next(graph.Find(slot.after), slot.port);
                return next != null && set.Contains(next.guid) && entries == 1;
            };
        }

        // 그 자리에 빈 노드를 하나 만든다(종류는 뒤에 SetKind로 정한다).
        public static string AddNode(NodeGraph graph, FlowSlot slot, out string id)
        {
            var node = graph.Add(new BlankMapNode());
            id = node.guid;
            Beside(graph, node, slot);
            var error = Insert(graph, new List<string> { node.guid }, slot);
            if (error != null) graph.Remove(node);
            else Tidy(graph);
            return error;
        }

        // 그 자리에 빈 그룹을 하나 만든다. 빈 그룹은 자리를 지키는 빈 노드(holder) 하나를 품는다 — 노드를 담으면 그 노드가 그 자리에 선다.
        public static string AddFolder(NodeGraph graph, FlowSlot slot, out string folderId, string name = "")
        {
            folderId = "";
            slot = slot ?? new FlowSlot();
            var holder = graph.Add(new BlankMapNode { holder = true });
            Beside(graph, holder, slot);
            var error = Insert(graph, new List<string> { holder.guid }, slot);
            if (error != null)
            {
                graph.Remove(holder);
                return error;
            }
            var folder = new GraphFolder { name = string.IsNullOrWhiteSpace(name) ? NewName(graph) : name.Trim(), parent = slot.folder ?? "" };
            graph.folders.Add(folder);
            holder.folder = folder.id;
            folderId = folder.id;
            Tidy(graph);
            return null;
        }

        static string NewName(NodeGraph graph)
        {
            var n = graph.folders.Count + 1;
            while (graph.folders.Any(f => f.name == "폴더 " + n)) n++;
            return "폴더 " + n;
        }

        // 스토리 그래프 창에서도 볼 만한 자리(놓는 자리의 노드 옆)에 둔다.
        static void Beside(NodeGraph graph, GraphNode node, FlowSlot slot)
        {
            var after = slot != null ? graph.Find(slot.after) : null;
            // 앞 노드에 자리가 있을 때만(없으면 그래프식이 자동으로 놓는다).
            if (after != null && after.position != Vector2.zero) node.position = after.position + new Vector2(260, 60);
        }

        // ── 그래프식(자리 · 선 잇기) ─────────────────────────────

        public static Vector2 PositionOf(NodeGraph graph, string id) =>
            FlowMaps.IsGroup(id) ? graph.Folder(FlowMaps.FolderId(id))?.position ?? Vector2.zero : graph.Find(id)?.position ?? Vector2.zero;

        // 칸들의 자리를 적는다(칸 = 노드 ID · 폴더 칸 · 시작 노드의 ID).
        public static string SetPositions(NodeGraph graph, IDictionary<string, Vector2> positions)
        {
            if (positions == null) return null;
            foreach (var pair in positions)
            {
                if (FlowMaps.IsGroup(pair.Key))
                {
                    var folder = graph.Folder(FlowMaps.FolderId(pair.Key));
                    if (folder != null) folder.position = pair.Value;
                }
                else
                {
                    var node = graph.Find(pair.Key);
                    if (node != null) node.position = pair.Value;
                }
            }
            return null;
        }

        // 폴더로 들어오는 선이 닿을 노드: 밖에서 선이 들어오는 노드 → 안에서 들어오는 선이 없는 노드(머리) → 첫 노드.
        public static GraphNode EntryOf(NodeGraph graph, string folderId)
        {
            var members = graph.nodes.Where(n => n != null && !string.IsNullOrEmpty(n.folder) && graph.FolderWithin(n.folder, folderId) && n.Port(GraphNode.FlowInPort) != null).ToList();
            var inside = new HashSet<string>(members.Select(n => n.guid));
            return members.FirstOrDefault(n => graph.edges.Any(e => e.toNode == n.guid && !inside.Contains(e.fromNode)))
                ?? members.FirstOrDefault(n => !graph.edges.Any(e => e.toNode == n.guid && inside.Contains(e.fromNode)))
                ?? members.FirstOrDefault();
        }

        // 선을 잇는다: 그 노드의 그 나가는 점 → 그 칸(폴더 칸이면 폴더의 들어오는 노드). 나가는 점 하나에 선은 하나다(전의 선은 떨어진다).
        public static string Link(NodeGraph graph, string fromNode, string fromPort, string toCell)
        {
            var target = FlowMaps.IsGroup(toCell) ? EntryOf(graph, FlowMaps.FolderId(toCell)) : graph.Find(toCell);
            if (target == null) return "이을 노드를 찾을 수 없습니다.";
            if (target.Port(GraphNode.FlowInPort) == null) return "시작 노드로는 선을 이을 수 없습니다.";
            if (!graph.CanConnect(fromNode, fromPort, target.guid, GraphNode.FlowInPort, out var reason)) return reason;
            graph.Connect(fromNode, fromPort, target.guid, GraphNode.FlowInPort);
            return null;
        }

        // 그 자리에 빈 노드(folder면 빈 폴더)를 만든다 — 선 사이에 끼우지 않고 그 자리에 둔다. from이 있으면 그 나가는 점에서 선을 잇는다.
        public static string AddAt(NodeGraph graph, bool folder, Vector2 position, string scope, string fromNode, string fromPort, out string cell)
        {
            cell = "";
            scope = graph.Folder(scope) != null ? scope : "";
            GraphNode made;
            if (folder)
            {
                var group = new GraphFolder { name = NewName(graph), parent = scope, position = position };
                graph.folders.Add(group);
                made = graph.Add(new BlankMapNode { holder = true, folder = group.id });
                cell = FlowMaps.GroupPrefix + group.id;
            }
            else
            {
                made = graph.Add(new BlankMapNode { position = position, folder = scope });
                cell = made.guid;
            }
            if (!string.IsNullOrEmpty(fromNode)) graph.Connect(fromNode, fromPort, made.guid, GraphNode.FlowInPort);
            Tidy(graph);
            return null;
        }

        // 고른 것을 그 그룹에 담는다. 빈 그룹이면 그룹이 선 자리에 그대로 서고, 아니면 그룹의 끝(마지막 노드 뒤)에 붙는다. 붙일 점이 없으면 선 없이 담는다.
        public static string Into(NodeGraph graph, IList<string> picked, string folderId, IList<string> sides = null)
        {
            if (graph.Folder(folderId) == null) return "없는 폴더입니다.";
            var nodes = Nodes(graph, picked ?? new List<string>());
            if (nodes.Count == 0) return "담을 노드를 먼저 고르세요.";
            if (picked.Any(p => FlowMaps.IsGroup(p) && graph.FolderWithin(folderId, FlowMaps.FolderId(p)))) return "폴더를 자기 안으로는 옮길 수 없습니다.";
            var set = new HashSet<string>(nodes.Select(n => n.guid));
            set.UnionWith(Nodes(graph, sides ?? new List<string>()).Select(n => n.guid));
            var slot = new FlowSlot { folder = folderId };
            var holder = graph.OfType<BlankMapNode>().FirstOrDefault(b => b.holder && b.folder == folderId && !set.Contains(b.guid));
            if (holder != null)
            {
                slot.after = holder.guid;
                slot.port = BlankMapNode.NextPort;
            }
            else
            {
                var members = graph.nodes.Where(n => n != null && !set.Contains(n.guid) && !string.IsNullOrEmpty(n.folder) && graph.FolderWithin(n.folder, folderId)).ToList();
                var inside = new HashSet<string>(members.Select(n => n.guid));
                // 마지막 노드: 그룹 안에서 더 이어지지 않는 노드. 그 첫 나가는 점 뒤에 붙인다.
                foreach (var member in members)
                {
                    if (graph.edges.Any(e => e.fromNode == member.guid && inside.Contains(e.toNode))) continue;
                    var outs = member.Ports.Where(FlowOut).ToList();
                    if (outs.Count == 0) continue;
                    slot.after = member.guid;
                    slot.port = outs[0].Id;
                }
            }
            return Move(graph, picked, slot, sides);
        }

        // 고른 것을 지운다. 빠진 자리는 앞뒤가 이어진다(나가던 곳이 한 곳일 때). 그룹 칸이면 그룹과 안의 것을 모두 지운다.
        public static string Delete(NodeGraph graph, IList<string> picked)
        {
            var nodes = Nodes(graph, picked ?? new List<string>());
            if (nodes.Count == 0 && !picked.Any(FlowMaps.IsGroup)) return "지울 노드를 먼저 고르세요.";
            if (nodes.Any(n => n is MapStartNode)) return "시작 노드는 지울 수 없습니다.";
            Lift(graph, new HashSet<string>(nodes.Select(n => n.guid)));
            foreach (var node in nodes) graph.Remove(node);
            foreach (var id in picked.Where(FlowMaps.IsGroup).Select(FlowMaps.FolderId).ToList())
                graph.folders.RemoveAll(f => graph.FolderWithin(f.id, id));
            Tidy(graph);
            return null;
        }

        // 고를 수 있는 지도 노드 종류(시작 · 빈 노드 말고). 프로젝트가 더한 노드 종류도 나온다.
        public static List<KeyValuePair<Type, string>> Kinds()
        {
            return TypeCache.GetTypesDerivedFrom<MapNode>()
                .Where(t => !t.IsAbstract && t != typeof(MapStartNode) && t != typeof(BlankMapNode))
                .Select(t => new { type = t, info = t.GetCustomAttribute<StoryNodeAttribute>(false) })
                .Where(p => p.info != null && (p.info.Graphs & GraphKinds.Map) != 0)
                .OrderBy(p => p.info.Order).ThenBy(p => p.info.Name, StringComparer.Ordinal)
                .Select(p => new KeyValuePair<Type, string>(p.type, p.info.Name)).ToList();
        }

        // 노드의 종류를 바꾼다(빈 노드를 전투 · 장면 … 으로). 자리 · 들어오는 선은 그대로, 나가는 선은 차례대로 새 종류의 점에 옮긴다(남는 선은 떨어진다).
        public static string SetKind(NodeGraph graph, string id, Type type)
        {
            var old = graph.Find(id) as MapNode;
            if (old == null || old is MapStartNode) return "종류를 바꿀 노드가 없습니다.";
            if (type == null || type.IsAbstract || !typeof(MapNode).IsAssignableFrom(type) || type == typeof(MapStartNode)) return "고를 수 없는 종류입니다.";
            if (old.GetType() == type) return null;
            var node = (MapNode)Activator.CreateInstance(type);
            if (!(old is BlankMapNode)) node.title = old.title;
            var before = old.Ports.Where(FlowOut).Select(p => p.Id).ToList();
            graph.Replace(old, node);
            var after = node.Ports.Where(FlowOut).Select(p => p.Id).ToList();
            foreach (var edge in graph.edges.Where(e => e.fromNode == id))
            {
                var at = before.IndexOf(edge.fromPort);
                edge.fromPort = at >= 0 && at < after.Count ? after[at] : "";
            }
            graph.Prune();
            Tidy(graph);
            return null;
        }

        // 빈 그룹의 자리 지킴이를 맞춘다: 노드가 든 그룹의 자리 지킴이는 치우고(앞뒤를 잇는다), 든 것이 없는 그룹에는 하나 둔다.
        public static void Tidy(NodeGraph graph)
        {
            var kept = new HashSet<string>();
            foreach (var holder in graph.OfType<BlankMapNode>().Where(b => b.holder).ToList())
            {
                var folder = graph.Folder(holder.folder);
                var filled = folder != null && graph.nodes.Any(n => n != null && n != holder && !(n is BlankMapNode other && other.holder) && !string.IsNullOrEmpty(n.folder) && graph.FolderWithin(n.folder, folder.id));
                if (folder != null && !filled && kept.Add(folder.id)) continue;
                Lift(graph, new HashSet<string> { holder.guid });
                graph.Remove(holder);
            }
            foreach (var folder in graph.folders)
                if (!graph.nodes.Any(n => n != null && !string.IsNullOrEmpty(n.folder) && graph.FolderWithin(n.folder, folder.id)))
                    graph.Add(new BlankMapNode { holder = true, folder = folder.id });
        }
    }
}
