using UnityEngine;

namespace GBible.Dialogue
{
    // 스토리 지도: 게임 전체의 흐름을 담는 그래프 하나. 노드는 시작 · 장면 · 이벤트 · 전투 · 분기 · 엔딩(과 프로젝트가 더한 종류).
    [CreateAssetMenu(menuName = "MomoiProject/다이얼로그 시스템/스토리 지도", fileName = "StoryMap")]
    public sealed class StoryMapAsset : ScriptableObject
    {
        // 진행 기록에 남는 지도 ID(비우면 에셋 이름).
        public string id = "";
        public NodeGraph graph = new NodeGraph();

        public string MapId => string.IsNullOrEmpty(id) ? name : id;

        public MapStartNode StartNode(string startId)
        {
            foreach (var start in graph.OfType<MapStartNode>())
                if (start.startId == startId)
                    return start;
            return null;
        }
    }
}
