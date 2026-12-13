using System;
using System.Collections.Generic;

namespace GBible.Dialogue
{
    public enum StoryIssueKind
    {
        // 시작 노드가 없다.
        NoEntry,
        // 시작 ID가 겹친다.
        DuplicateEntryId,
        // 번역 키가 겹친다(노드를 복사한 뒤 키가 바뀌지 않았다).
        DuplicateKey,
        // 어떤 시작에서도 닿지 않는 노드.
        UnreachableNode,
        // 이어지지 않은 흐름 점(장면: 기본 결과로 끝난다 / 지도: 더 갈 수 없다).
        DanglingFlow,
        // 이어지지 않은 결과 점(지도의 장면 · 전투 노드).
        DanglingResult,
        // 글이 빈 대사.
        EmptyLine,
        // 신호가 고리로 이어진 효과(끝없이 반복된다).
        SignalLoop,
        // 없어진 노드 · 점을 가리키는 선.
        BrokenEdge,
        // '다른 시작으로'가 가리키는 시작 ID가 없다 · 지도의 장면 노드가 가리키는 시작 ID가 없다.
        MissingEntry,
        // 장면이 비어 있는 지도 노드 · 묶음이 비어 있는 묶음 노드.
        MissingAsset,
        // 고를 것이 모두 잠길 수 있는데 '고를 것 없음'이 이어지지 않은 선택.
        ChoiceWithoutFallback,
        // 고를 것이 하나도 없는 선택.
        EmptyChoice,
        // 되풀이 모션(떨림 · 둥실 · 흐름)을 푸는 노드가 없다.
        LoopWithoutRelease,
        // 무대를 이어받는 장면이 등장 없이 쓰는 대상을 남기지 않는 길이 있다 · 이어받을 앞 장면이 없다.
        CarryGap,
    }

    public enum StoryIssueSeverity
    {
        Warning,
        Error,
    }

    public sealed class StoryIssue
    {
        public StoryIssueKind Kind;
        public StoryIssueSeverity Severity;
        // 문제가 있는 노드(guid)와 점. 그래프 전체의 문제면 빈 값.
        public string Node = "";
        public string Port = "";
        public string Message = "";

        public override string ToString() => $"[{Severity}] {Kind}: {Message}";
    }

    // 그래프 검사. 편집 창의 경고와 실행기가 함께 쓴다.
    public static class StoryChecks
    {
        // ── 장면 그래프 ───────────────────────────────────────

        public static List<StoryIssue> CheckScene(SceneGraphAsset scene)
        {
            var issues = new List<StoryIssue>();
            if (scene == null) return issues;
            var graph = scene.graph;

            var entries = new List<GraphNode>(graph.OfType<EntryNode>());
            if (entries.Count == 0) Add(issues, StoryIssueKind.NoEntry, StoryIssueSeverity.Error, null, null, "시작 노드가 없습니다.");
            var entryIds = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (EntryNode entry in entries)
            {
                entryIds.TryGetValue(entry.entryId ?? "", out var count);
                entryIds[entry.entryId ?? ""] = count + 1;
                if (count == 1) Add(issues, StoryIssueKind.DuplicateEntryId, StoryIssueSeverity.Error, entry, null, $"시작 ID '{entry.entryId}'가 겹칩니다.");
            }

            CheckBrokenEdges(graph, issues);
            var reached = Reachable(graph, entries);
            CheckUnreachable(graph, reached, issues);
            CheckKeysIn(graph, new Dictionary<string, int>(StringComparer.Ordinal), issues, null);

            foreach (var node in graph.nodes)
            {
                switch (node)
                {
                    case LineNode line:
                        if (!(line is ClickNode) && string.IsNullOrWhiteSpace(line.text)) Add(issues, StoryIssueKind.EmptyLine, StoryIssueSeverity.Warning, line, null, "글이 빈 대사입니다.");
                        break;
                    case ChoiceNode choice:
                        if (choice.options.Count == 0) Add(issues, StoryIssueKind.EmptyChoice, StoryIssueSeverity.Error, choice, null, "고를 것이 하나도 없는 선택입니다.");
                        break;
                    case JumpNode jump:
                        if (!entryIds.ContainsKey(jump.entryId ?? "")) Add(issues, StoryIssueKind.MissingEntry, StoryIssueSeverity.Error, jump, null, $"이동할 시작 ID '{jump.entryId}'가 없습니다.");
                        break;
                    case PresetEffect preset:
                        if (preset.preset == null) Add(issues, StoryIssueKind.MissingAsset, StoryIssueSeverity.Warning, preset, null, "연출 묶음이 비어 있습니다.");
                        break;
                }
                // 이어지지 않은 흐름 점: 닿는 노드만 본다(닿지 않는 노드는 따로 알린다).
                if (node == null || !reached.Contains(node.guid)) continue;
                foreach (var port in node.Ports)
                {
                    if (port.Kind != PortKind.Flow || port.Side != PortSide.Out || graph.HasWireFrom(node.guid, port.Id)) continue;
                    if (node is ChoiceNode fallback && port.Id == ChoiceNode.NoChoicePort)
                    {
                        if (CanAllLock(fallback))
                            Add(issues, StoryIssueKind.ChoiceWithoutFallback, StoryIssueSeverity.Warning, node, port.Id, "고를 것이 모두 잠길 수 있는데 '고를 것 없음'이 이어지지 않았습니다(그때는 기본 결과로 장면이 끝납니다).");
                        continue;
                    }
                    Add(issues, StoryIssueKind.DanglingFlow, StoryIssueSeverity.Warning, node, port.Id, $"'{port.Label}' 점이 이어지지 않았습니다(여기서 기본 결과 '{StoryResults.Default}'로 장면이 끝납니다).");
                }
            }

            foreach (var guid in LoopingEffects(graph))
                Add(issues, StoryIssueKind.SignalLoop, StoryIssueSeverity.Warning, graph.Find(guid), null, "신호가 고리로 이어진 효과입니다(끝없이 반복됩니다).");
            foreach (var motion in UnreleasedLoops(graph))
                Add(issues, StoryIssueKind.LoopWithoutRelease, StoryIssueSeverity.Error, motion, null,
                    "되풀이 모션을 푸는 노드가 없습니다 — 같은 대상의 줄에 '모션 풀기'나 '퇴장'을 두세요(없으면 장면이 끝날 때까지 돕니다).");
            return issues;
        }

        // 되풀이 모션인데 같은 대상을 푸는 '모션 풀기'(그 모션을 고른 것)도 '퇴장'(그 대상 · 그 대상이 든 프레임)도 그래프에 없는 것.
        // 언제 푸는지까지는 보지 않는다 — 푸는 노드가 있는지만 본다. 연출 묶음 안의 것은 묶음을 쓰는 장면이 풀 수 있어 보지 않는다.
        public static List<MotionPreset> UnreleasedLoops(NodeGraph graph)
        {
            var result = new List<MotionPreset>();
            if (graph == null) return result;
            foreach (var motion in new List<MotionPreset>(graph.OfType<MotionPreset>()))
            {
                if (!motion.Loops) continue;
                var lane = TweenLanes.Of(motion);
                var released = false;
                foreach (var node in graph.nodes)
                {
                    if (node is MotionRelease release) released = release.Releases(motion.Loop) && TweenLanes.Of(release) == lane;
                    else if (node is ExitPreset exit) released = TweenLanes.Of(exit) == lane || TweenLanes.Of(exit) == TweenLanes.ParentOf(lane);
                    if (released) break;
                }
                if (!released) result.Add(motion);
            }
            return result;
        }

        // ── 연출 묶음 ─────────────────────────────────────────

        public static List<StoryIssue> CheckPreset(EffectPresetAsset preset)
        {
            var issues = new List<StoryIssue>();
            if (preset == null) return issues;
            var graph = preset.graph;
            var entries = new List<GraphNode>(graph.OfType<PresetEntryNode>());
            if (entries.Count == 0) Add(issues, StoryIssueKind.NoEntry, StoryIssueSeverity.Error, null, null, "'묶음 시작' 노드가 없습니다.");
            CheckBrokenEdges(graph, issues);
            CheckUnreachable(graph, Reachable(graph, entries), issues);
            foreach (var guid in LoopingEffects(graph))
                Add(issues, StoryIssueKind.SignalLoop, StoryIssueSeverity.Warning, graph.Find(guid), null, "신호가 고리로 이어진 효과입니다(끝없이 반복됩니다).");
            return issues;
        }

        // ── 스토리 지도 ───────────────────────────────────────

        public static List<StoryIssue> CheckMap(StoryMapAsset map)
        {
            var issues = new List<StoryIssue>();
            if (map == null) return issues;
            var graph = map.graph;

            var starts = new List<GraphNode>(graph.OfType<MapStartNode>());
            if (starts.Count == 0) Add(issues, StoryIssueKind.NoEntry, StoryIssueSeverity.Error, null, null, "시작 노드가 없습니다.");
            var startIds = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (MapStartNode start in starts)
            {
                startIds.TryGetValue(start.startId ?? "", out var count);
                startIds[start.startId ?? ""] = count + 1;
                if (count == 1) Add(issues, StoryIssueKind.DuplicateEntryId, StoryIssueSeverity.Error, start, null, $"시작 ID '{start.startId}'가 겹칩니다.");
            }

            CheckBrokenEdges(graph, issues);
            var reached = Reachable(graph, starts);
            CheckUnreachable(graph, reached, issues);

            foreach (var node in graph.nodes)
            {
                if (node is SceneMapNode sceneNode)
                {
                    if (sceneNode.scene == null) Add(issues, StoryIssueKind.MissingAsset, StoryIssueSeverity.Error, node, null, "장면이 비어 있습니다.");
                    else if (sceneNode.scene.Entry(sceneNode.entryId) == null)
                        Add(issues, StoryIssueKind.MissingEntry, StoryIssueSeverity.Error, node, null, $"장면 '{sceneNode.scene.SceneId}'에 시작 ID '{sceneNode.entryId}'가 없습니다.");
                    foreach (var gap in StageCarry.Gaps(graph, sceneNode)) Add(issues, StoryIssueKind.CarryGap, StoryIssueSeverity.Warning, node, null, gap);
                }
                if (node == null || !reached.Contains(node.guid)) continue;
                if (node is BlankMapNode blank && !blank.holder)
                    Add(issues, StoryIssueKind.MissingAsset, StoryIssueSeverity.Warning, node, null, "빈 노드입니다(종류를 정하지 않았습니다 — 플레이에서는 그냥 지나갑니다).");
                foreach (var port in node.Ports)
                {
                    if (port.Kind != PortKind.Flow || port.Side != PortSide.Out || graph.HasWireFrom(node.guid, port.Id)) continue;
                    if (node is MapRequestNode)
                        Add(issues, StoryIssueKind.DanglingResult, StoryIssueSeverity.Warning, node, port.Id, $"결과 '{port.Label}'에서 나가는 선이 없습니다(그 결과가 나오면 게임 쪽이 정합니다 — 다시 하기 등).");
                    else
                        Add(issues, StoryIssueKind.DanglingFlow, StoryIssueSeverity.Error, node, port.Id, $"'{port.Label}' 점이 이어지지 않았습니다(여기서 더 갈 수 없습니다).");
                }
            }
            return issues;
        }

        // ── 여러 장면에 걸친 번역 키 ──────────────────────────

        // 장면끼리 겹치는 번역 키(읽은 대사 기록 · 번역 시트가 키 하나에 한 줄을 전제로 한다).
        public static List<StoryIssue> CheckKeys(IEnumerable<SceneGraphAsset> scenes)
        {
            var issues = new List<StoryIssue>();
            var seen = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var scene in scenes)
                if (scene != null)
                    CheckKeysIn(scene.graph, seen, issues, scene.SceneId);
            return issues;
        }

        // ── 부품 ─────────────────────────────────────────────

        // roots에서 선(흐름 · 신호)을 따라 닿는 노드의 guid.
        public static HashSet<string> Reachable(NodeGraph graph, IEnumerable<GraphNode> roots)
        {
            var reached = new HashSet<string>(StringComparer.Ordinal);
            if (graph == null) return reached;
            var next = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var edge in graph.edges)
            {
                if (edge == null || string.IsNullOrEmpty(edge.fromNode)) continue;
                if (!next.TryGetValue(edge.fromNode, out var list)) next[edge.fromNode] = list = new List<string>();
                list.Add(edge.toNode);
            }
            var pending = new List<string>();
            foreach (var root in roots)
                if (root != null && reached.Add(root.guid))
                    pending.Add(root.guid);
            while (pending.Count > 0)
            {
                var guid = pending[pending.Count - 1];
                pending.RemoveAt(pending.Count - 1);
                if (!next.TryGetValue(guid, out var outs)) continue;
                foreach (var to in outs)
                    if (!string.IsNullOrEmpty(to) && reached.Add(to))
                        pending.Add(to);
            }
            return reached;
        }

        // 신호가 고리로 이어진 효과 노드(guid). 예: A 완료 → B 재생, B 완료 → A 재생 — 끝없이 반복된다.
        // 실행기는 고리를 한 바퀴 돌아 다시 시작한 효과로는 클릭을 막지 않고, 빨리 감기 · 넘김에서 한 번만 끝낸다.
        public static HashSet<string> LoopingEffects(NodeGraph graph)
        {
            var result = new HashSet<string>(StringComparer.Ordinal);
            if (graph == null) return result;
            var next = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var edge in graph.edges)
            {
                if (edge == null || edge.toPort != EffectNode.PlayPort) continue;
                if (!(graph.Find(edge.fromNode) is EffectNode) || !(graph.Find(edge.toNode) is EffectNode)) continue;
                if (!next.TryGetValue(edge.fromNode, out var list)) next[edge.fromNode] = list = new List<string>();
                list.Add(edge.toNode);
            }
            if (next.Count == 0) return result;

            // 서로 닿는 묶음 찾기(Tarjan): 둘 이상이 서로 닿거나 자기에게 돌아오면 고리.
            var order = 0;
            var index = new Dictionary<string, int>(StringComparer.Ordinal);
            var low = new Dictionary<string, int>(StringComparer.Ordinal);
            var stack = new List<string>();
            var onStack = new HashSet<string>(StringComparer.Ordinal);

            void Visit(string node)
            {
                index[node] = low[node] = order++;
                stack.Add(node);
                onStack.Add(node);
                if (next.TryGetValue(node, out var outs))
                    foreach (var to in outs)
                    {
                        if (!index.ContainsKey(to))
                        {
                            Visit(to);
                            low[node] = Math.Min(low[node], low[to]);
                        }
                        else if (onStack.Contains(to)) low[node] = Math.Min(low[node], index[to]);
                    }
                if (low[node] != index[node]) return;
                var component = new List<string>();
                string member;
                do
                {
                    member = stack[stack.Count - 1];
                    stack.RemoveAt(stack.Count - 1);
                    onStack.Remove(member);
                    component.Add(member);
                } while (member != node);
                if (component.Count > 1 || (next.TryGetValue(node, out var self) && self.Contains(node))) result.UnionWith(component);
            }

            foreach (var node in new List<string>(next.Keys))
                if (!index.ContainsKey(node))
                    Visit(node);
            return result;
        }

        static void CheckUnreachable(NodeGraph graph, HashSet<string> reached, List<StoryIssue> issues)
        {
            foreach (var node in graph.nodes)
            {
                if (node == null || node is NoteNode || node is GroupNode || reached.Contains(node.guid)) continue;
                Add(issues, StoryIssueKind.UnreachableNode, StoryIssueSeverity.Warning, node, null, "어떤 시작에서도 닿지 않는 노드입니다.");
            }
        }

        static void CheckBrokenEdges(NodeGraph graph, List<StoryIssue> issues)
        {
            foreach (var edge in graph.edges)
            {
                if (edge != null && !graph.IsBroken(edge)) continue;
                Add(issues, StoryIssueKind.BrokenEdge, StoryIssueSeverity.Warning, edge != null ? graph.Find(edge.fromNode) : null, edge?.fromPort,
                    "없어진 노드나 점을 가리키는 선입니다(결과 이름 · 고를 것을 지웠는지 확인하세요).");
            }
        }

        static void CheckKeysIn(NodeGraph graph, Dictionary<string, int> seen, List<StoryIssue> issues, string sceneId)
        {
            void See(string key, GraphNode node)
            {
                if (string.IsNullOrEmpty(key)) return;
                seen.TryGetValue(key, out var count);
                seen[key] = count + 1;
                if (count >= 1)
                    Add(issues, StoryIssueKind.DuplicateKey, StoryIssueSeverity.Error, node, null,
                        sceneId == null ? $"번역 키 '{key}'가 겹칩니다." : $"번역 키 '{key}'가 겹칩니다(장면 '{sceneId}').");
            }

            foreach (var node in graph.nodes)
            {
                if (node is LineNode line) See(line.key, line);
                else if (node is ChoiceNode choice)
                {
                    if (!string.IsNullOrEmpty(choice.prompt)) See(choice.promptKey, choice);
                    foreach (var option in choice.options)
                        if (option != null)
                            See(option.key, choice);
                }
            }
        }

        // 고를 것이 모두 잠길 수 있나(모두 조건이나 비용이 있다).
        static bool CanAllLock(ChoiceNode choice)
        {
            if (choice.options.Count == 0) return true;
            foreach (var option in choice.options)
                if (option != null && option.condition == null && option.costs.Count == 0)
                    return false;
            return true;
        }

        static void Add(List<StoryIssue> issues, StoryIssueKind kind, StoryIssueSeverity severity, GraphNode node, string port, string message) =>
            issues.Add(new StoryIssue { Kind = kind, Severity = severity, Node = node != null ? node.guid : "", Port = port ?? "", Message = message });
    }
}
