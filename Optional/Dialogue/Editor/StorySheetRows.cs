// 텍스트 시트(MomoiProject › 다국어 › 시트 내보내기)에 장면 그래프의 글을 더한다: 장면마다 흐름 순서대로 대사 · 다른 화자 이름 · 선택의 물음 · 고를 것.
// 문맥 열은 장면(dialogue) · 화자(speaker). 대사의 '메모'가 메모 칸으로 나간다. 원문은 그래프가 기준이라 시트를 가져올 때 원문 표에 넣지 않는다.
using System;
using System.Collections.Generic;
using System.Linq;
using GBible.EditorTools;
using UnityEditor;

namespace GBible.Dialogue
{
    public sealed class StorySheetRows : ITextSheetSource
    {
        public const string SceneColumn = "dialogue";
        public const string SpeakerColumn = "speaker";

        public IEnumerable<TextSheetRow> Rows(Func<string, string> sourceText)
        {
            var scenes = AssetDatabase.FindAssets("t:" + nameof(SceneGraphAsset))
                .Select(guid => AssetDatabase.LoadAssetAtPath<SceneGraphAsset>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(scene => scene != null)
                .OrderBy(scene => scene.SceneId, StringComparer.Ordinal);
            foreach (var scene in scenes)
            foreach (var row in RowsOf(scene, sourceText))
                yield return row;
        }

        // 장면 하나의 행. sourceText: 원문 표에서 키 찾기(화자 이름 '<ID>.name' — 없으면 ID).
        public static IEnumerable<TextSheetRow> RowsOf(SceneGraphAsset scene, Func<string, string> sourceText)
        {
            string Name(string id) => string.IsNullOrEmpty(id) ? "" : sourceText(id + ".name") ?? id;
            foreach (var node in InFlowOrder(scene.graph))
            {
                if (node is LineNode line)
                {
                    if (string.IsNullOrEmpty(line.text)) continue;
                    var who = !string.IsNullOrEmpty(line.speakerName) ? line.speakerName : string.IsNullOrEmpty(line.speaker) ? "해설" : Name(line.speaker);
                    yield return Row(scene, line.key, line.text, line.thought ? who + " (생각)" : who, line.comment);
                    if (!string.IsNullOrEmpty(line.speakerName))
                        yield return Row(scene, line.key + ".speaker", line.speakerName, "(화자 이름)", "");
                }
                else if (node is ChoiceNode choice)
                {
                    if (!string.IsNullOrEmpty(choice.prompt)) yield return Row(scene, choice.promptKey, choice.prompt, "▶ 물음", "");
                    foreach (var option in choice.options)
                        if (!string.IsNullOrEmpty(option.text))
                            yield return Row(scene, option.key, option.text, "▶ 고를 것", "");
                }
            }
        }

        static TextSheetRow Row(SceneGraphAsset scene, string key, string source, string speaker, string note) => new TextSheetRow
        {
            Key = key,
            Source = source,
            Context = new Dictionary<string, string> { [SceneColumn] = scene.SceneId, [SpeakerColumn] = speaker },
            Note = note ?? "",
        };

        // 시작 노드들에서 흐름 선을 따라간 순서, 그 뒤에 닿지 않는 노드(그래프에 둔 순서).
        static IEnumerable<GraphNode> InFlowOrder(NodeGraph graph)
        {
            var seen = new HashSet<string>();
            var queue = new Queue<GraphNode>(graph.nodes.OfType<EntryNode>()
                .OrderBy(entry => entry.entryId == EntryNode.DefaultId ? 0 : 1).ThenBy(entry => entry.entryId, StringComparer.Ordinal));
            while (queue.Count > 0)
            {
                var node = queue.Dequeue();
                if (node == null || !seen.Add(node.guid)) continue;
                yield return node;
                foreach (var port in node.Ports)
                {
                    if (port.Kind != PortKind.Flow || port.Side != PortSide.Out) continue;
                    foreach (var edge in graph.From(node.guid, port.Id))
                        queue.Enqueue(graph.Find(edge.toNode));
                }
            }
            foreach (var node in graph.nodes)
                if (node != null && !seen.Contains(node.guid))
                    yield return node;
        }
    }
}
