// 앞 장면의 무대 이어받기를 그래프만 보고 미리 센다 — 편집 화면(연출 탭의 이어받은 트랙 · 미리보기)과 지도 검사가 쓴다.
// 게임은 실제로 지나온 길의 기록대로 끝 모습을 세운다(SceneRunner.EndLook). 여기는 앞 장면의 '기본 길'(갈림길마다 선이 이어진 첫 점)을 따라간 끝 모습이다 —
// 앞 장면 안의 선택 · 분기에 따라 달라지는 것은 미리 알 수 없다.
using System.Collections.Generic;
using System.Linq;

namespace GBible.Dialogue
{
    public static class StageCarry
    {
        const int MaxDepth = 8;

        // 그 노드가 대상을 무대에 놓는가 · 빼는가. 커스텀(연출 묶음)은 안에 든 등장 · 퇴장(대상을 비운 것)을 본다.
        public static bool Enters(GraphNode node) =>
            node is EnterPreset enter ? enter.what != EnterWhat.Placed
            : node is PresetEffect bundle && bundle.preset != null && bundle.preset.graph.OfType<EnterPreset>().Any(e => e.what != EnterWhat.Placed && string.IsNullOrEmpty(e.target));

        public static bool Exits(GraphNode node) =>
            node is ExitPreset || (node is PresetEffect bundle && bundle.preset != null && bundle.preset.graph.OfType<ExitPreset>().Any(e => string.IsNullOrEmpty(e.target)));

        // 그 장면 노드로 들어오는 길에서 바로 앞에 끝나는 장면 노드들(분기 · 전투 · 프로젝트 노드는 거슬러 지나간다).
        // fromStart = 앞에 장면 없이 지도의 시작에서 바로 닿는 길이 있다(그 길로 오면 빈 무대다).
        public static List<SceneMapNode> Sources(NodeGraph map, SceneMapNode node, out bool fromStart)
        {
            fromStart = false;
            var found = new List<SceneMapNode>();
            if (map == null || node == null) return found;
            var seen = new HashSet<string> { node.guid };
            var queue = new Queue<string>();
            queue.Enqueue(node.guid);
            while (queue.Count > 0)
            {
                var at = queue.Dequeue();
                foreach (var edge in map.edges)
                {
                    if (edge == null || edge.toNode != at) continue;
                    var from = map.Find(edge.fromNode);
                    if (from == null) continue;
                    if (from is MapStartNode)
                    {
                        fromStart = true;
                        continue;
                    }
                    if (from is SceneMapNode scene)
                    {
                        if (!found.Contains(scene)) found.Add(scene);
                        continue;
                    }
                    if (seen.Add(from.guid)) queue.Enqueue(from.guid);
                }
            }
            return found;
        }

        // 그 장면 노드가 끝났을 때 무대에 남는 모습(기본 길). 무대를 이어받는 장면이면 그 앞 장면(들어오는 첫 장면)의 것 위에서 센다.
        public static StageState EndLook(NodeGraph map, SceneMapNode node, int depth = 0)
        {
            var state = (depth < MaxDepth ? Inherited(map, node, null, depth + 1) : null) ?? new StageState();
            if (node?.scene == null) return state;
            var track = TweenTrack.Build(node.scene, string.IsNullOrEmpty(node.entryId) ? EntryNode.DefaultId : node.entryId);
            foreach (var segment in track.Segments) TweenTrack.ApplyStarted(state, segment, float.PositiveInfinity);
            return state;
        }

        // 이어받을 무대: from = 어느 앞 장면에서 오는 길인가(null이거나 들어오는 장면이 아니면 첫 번째). 이어받지 않는 장면 · 앞 장면이 없으면 null(빈 무대).
        public static StageState Inherited(NodeGraph map, SceneMapNode node, SceneMapNode from = null, int depth = 0)
        {
            if (map == null || node == null || !node.inheritStage) return null;
            var sources = Sources(map, node, out _);
            var source = from != null && sources.Contains(from) ? from : sources.FirstOrDefault();
            return source == null ? null : EndLook(map, source, depth);
        }

        // 무대에 있는 대상의 이름(연출 탭의 줄 이름과 같다): 보이는 스탠딩 · 소품 · 컷 · 컷 안의 것("컷/이름").
        public static List<string> Targets(StageState state)
        {
            var names = new List<string>();
            if (state == null) return names;
            foreach (var actor in state.actors)
                if (actor != null && actor.Visible && !string.IsNullOrEmpty(actor.id))
                    names.Add(actor.id);
            foreach (var prop in state.props)
                if (prop != null && prop.Visible && !string.IsNullOrEmpty(prop.id))
                    names.Add(prop.id);
            foreach (var frame in state.frames)
            {
                if (frame == null || frame.alpha <= 0f) continue;
                names.Add(frame.id);
                foreach (var content in frame.contents)
                    if (content != null && content.alpha > 0f)
                        names.Add(StageState.CutPath(frame.id, content.id));
            }
            return names;
        }

        // 그 장면이 등장 없이 쓰는 대상(줄 이름): 그 대상의 노드는 있는데 등장 노드가 장면 어디에도 없다 — 이어받아야 무대에 있는 것들.
        public static List<string> Needs(SceneGraphAsset scene)
        {
            var needs = new List<string>();
            if (scene == null) return needs;
            var entered = new HashSet<string>();
            var used = new List<string>();
            foreach (var node in scene.graph.nodes)
            {
                if (!(node is EffectNode)) continue;
                var lane = TweenLanes.Of(node);
                if (string.IsNullOrEmpty(lane) || lane == TweenLanes.Screen || lane == TweenLanes.Speaker || lane == TweenLanes.Sound) continue;
                if (Enters(node)) entered.Add(lane);
                else if (!used.Contains(lane)) used.Add(lane);
            }
            foreach (var lane in used)
                if (!entered.Contains(lane))
                    needs.Add(lane);
            return needs;
        }

        // 이어받기의 구멍: 무대를 이어받는 장면이 등장 없이 쓰는 대상을 남기지 않는 길을 글로 적는다(없으면 빈 목록).
        public static List<string> Gaps(NodeGraph map, SceneMapNode node)
        {
            var gaps = new List<string>();
            if (map == null || node == null || !node.inheritStage || node.scene == null) return gaps;
            var sources = Sources(map, node, out var fromStart);
            if (sources.Count == 0)
            {
                gaps.Add("무대를 이어받게 했지만 앞에 장면이 없습니다(빈 무대에서 시작합니다).");
                return gaps;
            }
            var needs = Needs(node.scene);
            if (needs.Count == 0) return gaps;
            foreach (var source in sources)
            {
                var left = Targets(EndLook(map, source, 1));
                var missing = needs.Where(need => !left.Contains(need)).ToList();
                if (missing.Count > 0) gaps.Add($"앞 장면 '{Name(source)}'에서 오면 {string.Join(" · ", missing)}이(가) 무대에 없습니다(그 장면에서 퇴장했거나 등장한 적이 없습니다).");
            }
            if (fromStart) gaps.Add($"지도의 시작에서 바로 오면 빈 무대라 {string.Join(" · ", needs)}이(가) 없습니다.");
            return gaps;
        }

        public static string Name(SceneMapNode node) =>
            node == null ? "" : !string.IsNullOrEmpty(node.title) ? node.title : node.scene != null ? node.scene.SceneId : "장면";
    }
}
