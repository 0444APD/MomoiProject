using System;
using System.Collections.Generic;
using UnityEngine;

namespace GBible.Dialogue
{
    // 선 종류. 흐름(다음에 어디로 가나)과 신호(연출이 언제 시작하나)는 서로 잇지 않는다.
    public enum PortKind
    {
        Flow,
        Signal,
    }

    public enum PortSide
    {
        In,
        Out,
    }

    public readonly struct PortInfo
    {
        public readonly string Id;
        public readonly string Label;
        public readonly PortKind Kind;
        public readonly PortSide Side;

        public PortInfo(string id, string label, PortKind kind, PortSide side)
        {
            Id = id;
            Label = label;
            Kind = kind;
            Side = side;
        }

        public static PortInfo FlowIn(string label = "") => new PortInfo(GraphNode.FlowInPort, label, PortKind.Flow, PortSide.In);
        public static PortInfo FlowOut(string id, string label) => new PortInfo(id, label, PortKind.Flow, PortSide.Out);
        public static PortInfo SignalIn(string id, string label) => new PortInfo(id, label, PortKind.Signal, PortSide.In);
        public static PortInfo SignalOut(string id, string label) => new PortInfo(id, label, PortKind.Signal, PortSide.Out);
    }

    // 어느 그래프에서 쓰는 노드인지(편집 창의 노드 메뉴가 본다).
    [Flags]
    public enum GraphKinds
    {
        Map = 1,
        Scene = 2,
        Preset = 4,
        SceneAndPreset = Scene | Preset,
    }

    // 노드 메뉴 정보. 프로젝트가 만든 노드도 이것만 붙이면 편집 창의 메뉴에 "분류 › 이름"으로 나온다.
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class StoryNodeAttribute : Attribute
    {
        public string Name { get; }
        public string Category { get; set; } = "";
        public GraphKinds Graphs { get; set; } = GraphKinds.Scene;
        public int Order { get; set; }
        // 노드 머리 색("#RRGGBB"). 비우면 분류의 기본 색.
        public string Color { get; set; } = "";
        // 노드 메뉴에 띄우지 않는다(지난 자료를 읽으려고 남긴 노드 — 새로 놓지는 못한다).
        public bool Hidden { get; set; }

        public StoryNodeAttribute(string name)
        {
            Name = name;
        }
    }

    public static class StoryIds
    {
        public static string NewId() => Guid.NewGuid().ToString("N").Substring(0, 12);

        // 번역 키. 노드를 옮기거나 장면 이름을 바꿔도 그대로인 고정 키.
        public static string NewKey() => "line." + Guid.NewGuid().ToString("N").Substring(0, 10);
    }

    // 결과 이름의 약속.
    public static class StoryResults
    {
        // 결과 노드를 거치지 않고 끝난 장면의 결과 이름(결과 노드의 기본 이름이기도 하다).
        public const string Default = "done";
    }

    [Serializable]
    public abstract class GraphNode
    {
        public const string FlowInPort = "in";

        [HideInInspector] public string guid = StoryIds.NewId();
        [HideInInspector] public Vector2 position;
        // 이 노드가 든 그룹(폴더)의 ID. 비면 맨 바깥. 실행에는 영향이 없다(정리용).
        [HideInInspector] public string folder = "";

        public abstract IEnumerable<PortInfo> Ports { get; }

        // 노드 머리에 덧붙는 짧은 요약(없으면 null).
        public virtual string Summary => null;

        public PortInfo? Port(string id)
        {
            foreach (var port in Ports)
                if (port.Id == id)
                    return port;
            return null;
        }
    }

    [Serializable]
    public sealed class GraphEdge
    {
        public string fromNode;
        public string fromPort;
        public string toNode;
        public string toPort;

        public GraphEdge()
        {
        }

        public GraphEdge(string fromNode, string fromPort, string toNode, string toPort)
        {
            this.fromNode = fromNode;
            this.fromPort = fromPort;
            this.toNode = toNode;
            this.toPort = toPort;
        }
    }

    // 그룹(폴더): 노드를 묶어 정리한다. 폴더 안에 폴더를 얼마든지 둘 수 있다(parent). 실행에는 영향이 없다.
    [Serializable]
    public sealed class GraphFolder
    {
        public string id = StoryIds.NewId();
        public string name = "";
        // 이 폴더가 든 폴더의 ID. 비면 맨 바깥.
        public string parent = "";
        // 그래프식에서 폴더 노드가 선 자리(정리용 — 실행에는 영향이 없다).
        public Vector2 position;
    }

    // 노드와 선. 스토리 지도 · 장면 그래프 · 연출 묶음이 같은 구조를 쓴다.
    [Serializable]
    public sealed class NodeGraph
    {
        [SerializeReference] public List<GraphNode> nodes = new List<GraphNode>();
        public List<GraphEdge> edges = new List<GraphEdge>();
        public List<GraphFolder> folders = new List<GraphFolder>();

        // guid → 목록 위치. 편집 창이 목록을 다시 읽어 인스턴스가 바뀌어도 늘 지금 목록에서 꺼낸다.
        [NonSerialized] Dictionary<string, int> _index;

        public GraphNode Find(string guid)
        {
            if (string.IsNullOrEmpty(guid)) return null;
            if (_index != null && _index.TryGetValue(guid, out var at) && at < nodes.Count && nodes[at] != null && nodes[at].guid == guid) return nodes[at];
            Reindex();
            return _index.TryGetValue(guid, out at) ? nodes[at] : null;
        }

        void Reindex()
        {
            _index = new Dictionary<string, int>(StringComparer.Ordinal);
            for (var i = 0; i < nodes.Count; i++)
                if (nodes[i] != null && !string.IsNullOrEmpty(nodes[i].guid))
                    _index[nodes[i].guid] = i;
        }

        public GraphFolder Folder(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var folder in folders)
                if (folder != null && folder.id == id)
                    return folder;
            return null;
        }

        // 그 폴더가 다른 폴더(inside) 안에 있거나 같은 폴더인지. inside가 비면(맨 바깥) 늘 참.
        public bool FolderWithin(string id, string inside)
        {
            if (string.IsNullOrEmpty(inside)) return true;
            for (int guard = 0; guard < 100 && !string.IsNullOrEmpty(id); guard++)
            {
                if (id == inside) return true;
                id = Folder(id)?.parent;
            }
            return false;
        }

        public IEnumerable<T> OfType<T>() where T : GraphNode
        {
            foreach (var node in nodes)
                if (node is T typed)
                    yield return typed;
        }

        public IEnumerable<GraphEdge> From(string node, string port)
        {
            foreach (var edge in edges)
                if (edge != null && edge.fromNode == node && edge.fromPort == port)
                    yield return edge;
        }

        public IEnumerable<GraphEdge> To(string node, string port)
        {
            foreach (var edge in edges)
                if (edge != null && edge.toNode == node && edge.toPort == port)
                    yield return edge;
        }

        public bool HasWireFrom(string node, string port)
        {
            foreach (var edge in edges)
                if (edge != null && edge.fromNode == node && edge.fromPort == port)
                    return true;
            return false;
        }

        public bool HasWireTo(string node, string port)
        {
            foreach (var edge in edges)
                if (edge != null && edge.toNode == node && edge.toPort == port)
                    return true;
            return false;
        }

        // 그 점에서 나가는 첫 선이 닿는 노드(흐름 점은 선이 하나뿐이다). 없으면 null.
        public GraphNode Next(GraphNode from, string port)
        {
            if (from == null) return null;
            foreach (var edge in edges)
                if (edge != null && edge.fromNode == from.guid && edge.fromPort == port)
                    return Find(edge.toNode);
            return null;
        }

        // 두 점을 이을 수 있는지(종류가 같고, 나가는 쪽 → 들어오는 쪽, 자기 자신 아님).
        public bool CanConnect(string fromNode, string fromPort, string toNode, string toPort, out string reason)
        {
            reason = null;
            var a = Find(fromNode)?.Port(fromPort);
            var b = Find(toNode)?.Port(toPort);
            if (a == null || b == null) reason = "점을 찾을 수 없습니다.";
            else if (fromNode == toNode) reason = "같은 노드끼리는 이을 수 없습니다.";
            else if (a.Value.Side != PortSide.Out || b.Value.Side != PortSide.In) reason = "나가는 점에서 들어오는 점으로 잇습니다.";
            else if (a.Value.Kind != b.Value.Kind) reason = a.Value.Kind == PortKind.Flow ? "흐름 점은 흐름 점과만 잇습니다." : "신호 점은 신호 점과만 잇습니다.";
            else
            {
                foreach (var edge in edges)
                    if (edge.fromNode == fromNode && edge.fromPort == fromPort && edge.toNode == toNode && edge.toPort == toPort)
                        reason = "이미 이어져 있습니다.";
            }
            return reason == null;
        }

        // 흐름 출력은 한 곳으로만 간다(새로 이으면 이전 선을 뗀다). 신호 출력은 여러 곳으로 갈 수 있다.
        public GraphEdge Connect(string fromNode, string fromPort, string toNode, string toPort)
        {
            if (!CanConnect(fromNode, fromPort, toNode, toPort, out _)) return null;
            if (Find(fromNode).Port(fromPort)?.Kind == PortKind.Flow)
                edges.RemoveAll(e => e.fromNode == fromNode && e.fromPort == fromPort);
            var edge = new GraphEdge(fromNode, fromPort, toNode, toPort);
            edges.Add(edge);
            return edge;
        }

        public T Add<T>(T node) where T : GraphNode
        {
            if (string.IsNullOrEmpty(node.guid) || Find(node.guid) != null) node.guid = StoryIds.NewId();
            nodes.Add(node);
            _index = null;
            return node;
        }

        // 노드를 다른 종류의 노드로 바꾼다(자리 · ID · 그룹은 그대로). 선은 그대로 두니, 부른 쪽이 점 이름을 맞추고 Prune을 부른다.
        public bool Replace(GraphNode old, GraphNode node)
        {
            var at = nodes.IndexOf(old);
            if (at < 0 || node == null) return false;
            node.guid = old.guid;
            node.position = old.position;
            node.folder = old.folder;
            nodes[at] = node;
            _index = null;
            return true;
        }

        public void Remove(GraphNode node)
        {
            nodes.Remove(node);
            edges.RemoveAll(e => e.fromNode == node.guid || e.toNode == node.guid);
            _index = null;
        }

        // 없어진 노드 · 점을 가리키는 선을 지운다(선택지 · 결과 이름을 지운 뒤 등). 지운 수를 돌려준다.
        public int Prune()
        {
            _index = null;
            return edges.RemoveAll(e => e == null || IsBroken(e));
        }

        public bool IsBroken(GraphEdge edge)
        {
            var from = Find(edge.fromNode);
            var to = Find(edge.toNode);
            return from == null || to == null || from.Port(edge.fromPort) == null || to.Port(edge.toPort) == null;
        }
    }

    // ── 정리용(실행에 영향 없음) ──────────────────────────────

    [Serializable, StoryNode("메모", Category = "정리", Graphs = GraphKinds.Map | GraphKinds.Scene | GraphKinds.Preset)]
    public sealed class NoteNode : GraphNode
    {
        [TextArea(2, 10)] public string text = "";

        public override IEnumerable<PortInfo> Ports
        {
            get { yield break; }
        }
    }

    [Serializable, StoryNode("그룹 상자", Category = "정리", Graphs = GraphKinds.Map | GraphKinds.Scene | GraphKinds.Preset)]
    public sealed class GroupNode : GraphNode
    {
        public string title = "";
        public Vector2 size = new Vector2(400, 300);
        public Color color = new Color(1f, 1f, 1f, 0.08f);

        public override string Summary => title;

        public override IEnumerable<PortInfo> Ports
        {
            get { yield break; }
        }
    }
}
