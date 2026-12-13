using System.Collections.Generic;
using UnityEngine;

namespace GBible.Dialogue
{
    // 장면 하나 = 파일 하나. 대사 · 선택 · 연출이 든 장면 그래프.
    [CreateAssetMenu(menuName = "MomoiProject/다이얼로그 시스템/장면 그래프", fileName = "Scene")]
    public sealed class SceneGraphAsset : ScriptableObject
    {
        // 진행 기록에 남는 장면 ID(비우면 에셋 이름).
        public string id = "";
        public NodeGraph graph = new NodeGraph();
        // 연출 화면의 줄 차례(대상 ID). 노드가 없는 빈 줄도 여기에 적혀 있으면 보인다. 실행에는 영향이 없다.
        public List<string> lanes = new List<string>();

        public string SceneId => string.IsNullOrEmpty(id) ? name : id;

        public EntryNode Entry(string entryId)
        {
            foreach (var entry in graph.OfType<EntryNode>())
                if (entry.entryId == entryId)
                    return entry;
            return null;
        }

        // 이 장면이 내놓는 결과 이름(스토리 지도의 장면 노드에 점으로 생긴다). 결과 노드가 없으면 기본 이름 하나.
        public List<string> ResultNames()
        {
            var names = new List<string>();
            foreach (var result in graph.OfType<ResultNode>())
            {
                var name = string.IsNullOrEmpty(result.result) ? StoryResults.Default : result.result;
                if (!names.Contains(name)) names.Add(name);
            }
            if (names.Count == 0) names.Add(StoryResults.Default);
            return names;
        }
    }
}
