using System;
using System.Collections.Generic;
using UnityEngine;

namespace GBible.Dialogue
{
    public enum MapPhase
    {
        Idle,
        // 요청을 내고 게임 쪽의 Complete(결과 이름)를 기다린다.
        Waiting,
        // 엔딩에 닿았다.
        Ended,
        // 시작 · 분기에서 나가는 선이 끊겨 더 갈 수 없다(Current가 끊긴 노드).
        Broken,
    }

    public enum MapCompleteResult
    {
        // 다음 노드로 갔다(새 요청이 나갔다).
        Moved,
        // 엔딩에 닿았다.
        Ended,
        // 그 결과 이름에서 나가는 선이 없다. 지도는 그 노드에서 계속 기다린다 — 게임 쪽이 정한다(다시 하기 = Retry, 다른 결과로 Complete).
        NoWire,
        // 기다리는 요청이 없다.
        NotWaiting,
        // 선은 있었지만 그 뒤의 시작 · 분기에서 끊겼다.
        Broken,
    }

    // 지나온 길 한 칸: 어느 노드가 어떤 결과를 냈나.
    [Serializable]
    public sealed class MapTrailStep
    {
        public string node = "";
        public string result = "";
    }

    // 스토리 지도 진행 기록(저장용): 지금 있는 노드와 지나온 길.
    [Serializable]
    public sealed class StoryMapProgress
    {
        public string map = "";
        public string node = "";
        public List<MapTrailStep> trail = new List<MapTrailStep>();

        public StoryMapProgress Clone()
        {
            var copy = new StoryMapProgress { map = map, node = node };
            foreach (var step in trail) copy.trail.Add(new MapTrailStep { node = step.node, result = step.result });
            return copy;
        }
    }

    // 스토리 지도 실행기. 노드에 들어가면 게임 쪽에 요청을 내고(장면 재생 · 전투 시작 · 엔딩 · 프로젝트 요청) 기다린다.
    // 게임 쪽이 Complete(결과 이름)를 부르면 그 결과의 선을 따라 다음 노드로 간다. 장면 · 전투를 직접 돌리지 않는다.
    public sealed class StoryMapRunner
    {
        const int MaxSteps = 1000;

        readonly List<MapTrailStep> _trail = new List<MapTrailStep>();

        // 분기가 읽는 이야기 값. 비우면 분기는 늘 참.
        public IStoryValues Values { get; set; }
        public Action<string> Warn { get; set; } = message => Debug.LogWarning(message);

        public StoryMapAsset Map { get; private set; }
        public MapPhase Phase { get; private set; }
        // 지금 있는 노드(기다리는 노드 · 닿은 엔딩 · 끊긴 노드).
        public MapNode Current { get; private set; }
        // 기다리는 요청(기다리는 중이 아니면 null).
        public StoryRequest Request { get; private set; }
        // 닿은 엔딩의 ID(엔딩 전이면 null).
        public string EndingId { get; private set; }
        public IReadOnlyList<MapTrailStep> Trail => _trail;

        // 요청이 나갔다(장면 재생 · 전투 시작 · 엔딩 · 프로젝트 요청). 엔딩 요청은 기다리지 않는다.
        public event Action<StoryRequest> Requested;
        // 결과 이름(또는 시작 · 분기의 점)에서 나가는 선이 없다: 노드와 그 이름.
        public event Action<MapNode, string> ResultUnwired;
        public event Action<EndingMapNode> Ended;
        // 지금 노드가 바뀌었다(자동 저장할 때).
        public event Action ProgressChanged;

        public bool Start(StoryMapAsset map, string startId = MapStartNode.DefaultId)
        {
            var start = map != null ? map.StartNode(startId) : null;
            if (start == null)
            {
                Warn?.Invoke($"[다이얼로그] 스토리 지도 '{(map != null ? map.MapId : "없음")}'에 시작 ID '{startId}'가 없습니다.");
                return false;
            }
            Reset();
            Map = map;
            Follow(start, MapStartNode.NextPort);
            return true;
        }

        // 기다리던 노드가 결과를 냈다. 그 결과의 선을 따라간다. 선이 없으면 NoWire를 돌려주고 그 노드에서 계속 기다린다.
        public MapCompleteResult Complete(string result)
        {
            if (Phase != MapPhase.Waiting || !(Current is MapRequestNode node)) return MapCompleteResult.NotWaiting;
            if (string.IsNullOrEmpty(result)) result = StoryResults.Default;
            var port = MapRequestNode.ResultPort(result);
            if (Map.graph.Next(node, port) == null)
            {
                ResultUnwired?.Invoke(node, result);
                return MapCompleteResult.NoWire;
            }
            _trail.Add(new MapTrailStep { node = node.guid, result = result });
            Request = null;
            Follow(node, port);
            switch (Phase)
            {
                case MapPhase.Ended: return MapCompleteResult.Ended;
                case MapPhase.Broken: return MapCompleteResult.Broken;
                default: return MapCompleteResult.Moved;
            }
        }

        // 지금 기다리는 노드에서 그 결과 이름으로 나가는 선이 있는지(예: '패' 선이 없으면 전투를 다시 한다).
        public bool HasWire(string result) =>
            Phase == MapPhase.Waiting && Current is MapRequestNode node && Map.graph.Next(node, MapRequestNode.ResultPort(result)) != null;

        // 지금 기다리는 노드의 결과 이름 가운데 선이 이어진 것.
        public List<string> WiredResults()
        {
            var wired = new List<string>();
            if (Phase == MapPhase.Waiting && Current is MapRequestNode node)
                foreach (var result in node.Results)
                    if (Map.graph.Next(node, MapRequestNode.ResultPort(result)) != null)
                        wired.Add(result);
            return wired;
        }

        // 지금 기다리는 노드의 요청을 다시 낸다(전투 다시 하기 등).
        public bool Retry()
        {
            if (Phase != MapPhase.Waiting || !(Current is MapRequestNode node)) return false;
            Raise(node, false);
            return true;
        }

        public void Stop() => Reset();

        // 지금까지의 진행 기록(저장용 사본). 시작 전이면 null.
        public StoryMapProgress Snapshot()
        {
            if (Map == null || Current == null) return null;
            var progress = new StoryMapProgress { map = Map.MapId, node = Current.guid };
            foreach (var step in _trail) progress.trail.Add(new MapTrailStep { node = step.node, result = step.result });
            return progress;
        }

        // 저장한 진행에서 이어 간다: 그 노드로 바로 가서 요청을 다시 낸다(Resumed가 참 — 장면이면 장면의 진행 기록으로 이어 한다).
        // 그 노드가 지도에 없으면 거짓.
        public bool Restore(StoryMapAsset map, StoryMapProgress progress)
        {
            if (map == null || progress == null) return false;
            var node = map.graph.Find(progress.node) as MapNode;
            if (!(node is MapRequestNode) && !(node is EndingMapNode)) return false;
            Reset();
            Map = map;
            if (progress.trail != null)
                foreach (var step in progress.trail)
                    _trail.Add(new MapTrailStep { node = step.node, result = step.result });
            Enter(node, true);
            return true;
        }

        // 그 노드로 바로 간다(개발 도구의 '여기서부터' — 지나온 길은 비운다). 분기 노드면 지금 값으로 지나가 기다리는 노드까지 간다.
        // 그 노드가 지도에 없거나 시작 노드면 거짓(시작은 Start로).
        public bool Jump(StoryMapAsset map, string nodeId)
        {
            var node = map != null ? map.graph.Find(nodeId) as MapNode : null;
            if (node == null || node is MapStartNode) return false;
            Reset();
            Map = map;
            if (node is MapBranchNode branch)
            {
                var pass = branch.condition == null || Values == null || branch.condition.Evaluate(Values);
                var port = pass ? MapBranchNode.TruePort : MapBranchNode.FalsePort;
                _trail.Add(new MapTrailStep { node = branch.guid, result = port });
                Follow(branch, port);
            }
            else if (node is BlankMapNode) Follow(node, BlankMapNode.NextPort);
            else Enter(node, false);
            return true;
        }

        void Reset()
        {
            Map = null;
            Current = null;
            Request = null;
            EndingId = null;
            Phase = MapPhase.Idle;
            _trail.Clear();
        }

        // from의 port에서 이어지는 선을 따라, 기다리는 노드나 엔딩에 닿을 때까지 간다(분기는 바로 지나간다).
        void Follow(MapNode from, string port)
        {
            for (var steps = 0; steps < MaxSteps; steps++)
            {
                var node = Map.graph.Next(from, port) as MapNode;
                if (node == null)
                {
                    Break(from, port);
                    return;
                }
                if (node is MapBranchNode branch)
                {
                    var pass = branch.condition == null || Values == null || branch.condition.Evaluate(Values);
                    _trail.Add(new MapTrailStep { node = branch.guid, result = pass ? MapBranchNode.TruePort : MapBranchNode.FalsePort });
                    from = branch;
                    port = pass ? MapBranchNode.TruePort : MapBranchNode.FalsePort;
                    continue;
                }
                // 빈 노드(아직 종류를 정하지 않은 자리)는 그냥 지나간다.
                if (node is BlankMapNode)
                {
                    from = node;
                    port = BlankMapNode.NextPort;
                    continue;
                }
                Enter(node, false);
                return;
            }
            Warn?.Invoke($"[다이얼로그] 스토리 지도 '{Map.MapId}'의 분기가 끝없이 이어집니다(분기끼리 도는 고리가 있는지 확인하세요).");
            Break(from, port);
        }

        void Enter(MapNode node, bool resumed)
        {
            Current = node;
            switch (node)
            {
                case EndingMapNode ending:
                    Phase = MapPhase.Ended;
                    EndingId = ending.endingId;
                    Request = null;
                    ProgressChanged?.Invoke();
                    Requested?.Invoke(new EndingRequest(ending.endingId) { Node = ending, Resumed = resumed });
                    Ended?.Invoke(ending);
                    break;
                case MapRequestNode request:
                    Phase = MapPhase.Waiting;
                    ProgressChanged?.Invoke();
                    Raise(request, resumed);
                    break;
                default:
                    Warn?.Invoke($"[다이얼로그] 스토리 지도에서 들어갈 수 없는 노드: {node.GetType().Name}");
                    Break(node, null);
                    break;
            }
        }

        void Raise(MapRequestNode node, bool resumed)
        {
            var request = node.CreateRequest();
            if (request == null)
            {
                Warn?.Invoke($"[다이얼로그] 노드 '{node.GetType().Name}'가 요청을 만들지 않았습니다.");
                request = new CustomRequest(node.GetType().Name);
            }
            request.Node = node;
            request.Resumed = resumed;
            Request = request;
            Requested?.Invoke(request);
        }

        void Break(MapNode node, string port)
        {
            Current = node;
            Request = null;
            Phase = MapPhase.Broken;
            ResultUnwired?.Invoke(node, port);
        }
    }
}
