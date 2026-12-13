using System.Collections.Generic;
using UnityEngine;

namespace GBible.Dialogue
{
    // 연출 묶음: 효과 노드의 작은 그래프. 장면 그래프에서는 노드 하나로 쓴다.
    [CreateAssetMenu(menuName = "MomoiProject/다이얼로그 시스템/연출 묶음", fileName = "Preset")]
    public sealed class EffectPresetAsset : ScriptableObject
    {
        public NodeGraph graph = new NodeGraph();

        // 밖으로 내보내는 신호 이름(장면 그래프의 묶음 노드에 점으로 생긴다).
        public List<string> Outputs()
        {
            var names = new List<string>();
            foreach (var output in graph.OfType<PresetOutputNode>())
                if (!string.IsNullOrEmpty(output.signal) && !names.Contains(output.signal))
                    names.Add(output.signal);
            return names;
        }
    }
}
