// 연출 탭의 커스텀 프리셋: 직접 놓은 트윈 시퀀스를 연출 묶음(EffectPresetAsset)으로 저장하고, 저장해 둔 묶음을 노드 메뉴의 '커스텀'에서 이름으로 고른다.
//   저장 = 고른 노드와 거기서 신호로 이어진 노드들을 묶음 그래프로 옮겨 적는다. 고른 노드와 같은 줄(대상)에 선 노드는 대상을 비운다 —
//   묶음을 쓰는 쪽에서 묶음 노드의 줄(대상)을 따라가게. 다른 줄에 선 노드는 그 대상을 그대로 지닌다.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace GBible.Dialogue
{
    // 여러 개를 켜는 칸([Flags] enum — 연출 프리셋의 부가 효과). 칸에는 켠 것의 이름이 적히고, 누르면 목록이 떠서 하나씩 켜고 끈다.
    public sealed class FlagsPick : Button
    {
        public const string None = "없음";

        readonly Type _type;
        readonly Action<Enum> _commit;
        readonly List<(int bit, string id, string label)> _options = new List<(int, string, string)>();
        int _value;

        public FlagsPick(Enum value, Action<Enum> commit)
        {
            _type = value.GetType();
            _commit = commit;
            _value = Convert.ToInt32(value);
            foreach (var field in _type.GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
            {
                var bit = Convert.ToInt32(field.GetValue(null));
                if (bit == 0) continue;
                var shown = (InspectorNameAttribute)Attribute.GetCustomAttribute(field, typeof(InspectorNameAttribute));
                _options.Add((bit, field.Name, shown != null ? shown.displayName : field.Name));
            }
            style.unityTextAlign = TextAnchor.MiddleLeft;
            style.overflow = Overflow.Hidden;
            style.paddingLeft = 4;
            clicked += Open;
            Show();
        }

        public Enum Value => (Enum)Enum.ToObject(_type, _value);

        void Show()
        {
            var on = _options.Where(o => (_value & o.bit) == o.bit).Select(o => o.label).ToList();
            text = on.Count > 0 ? string.Join(" · ", on) : None;
            tooltip = text;
        }

        void Open()
        {
            var menu = new GenericDropdownMenu();
            foreach (var option in _options)
            {
                var bit = option.bit;
                menu.AddItem(option.label, (_value & bit) == bit, () => Set(_value ^ bit));
            }
#if UNITY_6000_7_OR_NEWER
            menu.DropDown(worldBound, this, DropdownMenuSizeMode.Content);
#else
            menu.DropDown(worldBound, this, false);
#endif
        }

        void Set(int next)
        {
            if (next == _value) return;
            _value = next;
            Show();
            _commit?.Invoke(Value);
        }

        // 글자로 넣는다(원격 조작): 이름을 쉼표로 — 보이는 이름이나 코드 이름. '없음'이나 빈 글자면 다 끈다.
        public bool TrySet(string words)
        {
            var next = 0;
            foreach (var part in (words ?? "").Split(',', '·'))
            {
                var word = part.Trim();
                if (word.Length == 0 || word == None) continue;
                var found = _options.FindIndex(o => o.label == word || string.Equals(o.id, word, StringComparison.OrdinalIgnoreCase));
                if (found < 0) return false;
                next |= _options[found].bit;
            }
            Set(next);
            return true;
        }
    }

    public sealed partial class SceneMonitorWindow
    {
        const string CustomPresetFolder = "Assets/MomoiProject/Data/Story/Presets";

        // 프로젝트에 저장해 둔 연출 묶음(이름순).
        static List<EffectPresetAsset> CustomPresets() =>
            AssetDatabase.FindAssets("t:" + nameof(EffectPresetAsset))
                .Select(guid => AssetDatabase.LoadAssetAtPath<EffectPresetAsset>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(asset => asset != null)
                .OrderBy(asset => asset.name, StringComparer.Ordinal)
                .ToList();

        // 그 묶음이 꽂힌 '연출 묶음' 노드를 더한다.
        string TweenAddPreset(TweenSession session, EffectPresetAsset asset, string lane, string from, string port)
        {
            var made = "";
            var error = EditScene(session, "새 노드", graph =>
            {
                var result = TweenEdit.Add(graph, typeof(PresetEffect), lane, from, port, out made);
                if (graph.Find(made) is PresetEffect node) node.preset = asset;
                return result;
            });
            if (made.Length > 0) session.picked = made;
            return error;
        }

        // 고른 노드와 거기서 이어진 노드들을 연출 묶음 에셋으로 저장한다. 장면의 노드는 그대로 둔다.
        string SaveAsCustomPreset(TweenSession session, string id)
        {
            var graph = session?.scene != null ? session.scene.graph : null;
            if (!(graph?.Find(id) is EffectNode root)) return "연출 노드에서만 저장할 수 있습니다.";

            // 신호로 이어진 연출 노드(효과 · 이벤트 보내기)만 따라간다 — 대사 같은 흐름 노드로 가는 선은 두고 간다.
            var picked = new List<GraphNode> { root };
            for (var i = 0; i < picked.Count; i++)
                foreach (var edge in graph.edges)
                {
                    if (edge == null || edge.fromNode != picked[i].guid) continue;
                    var next = graph.Find(edge.toNode);
                    if ((next is EffectNode || next is TweenEventNode) && !picked.Contains(next)) picked.Add(next);
                }

            if (!AssetDatabase.IsValidFolder(CustomPresetFolder))
            {
                Directory.CreateDirectory(CustomPresetFolder);
                AssetDatabase.Refresh();
            }
            var path = EditorUtility.SaveFilePanelInProject("커스텀 프리셋으로 저장", "NewPreset", "asset",
                $"노드 {picked.Count}개를 연출 묶음으로 저장합니다. 파일 이름이 노드 메뉴의 '커스텀'에 뜨는 이름입니다.", CustomPresetFolder);
            if (string.IsNullOrEmpty(path)) return null;

            var preset = ScriptableObject.CreateInstance<EffectPresetAsset>();
            var lane = TweenLanes.Of(root);
            var copies = new Dictionary<string, GraphNode>(StringComparer.Ordinal);
            foreach (var node in picked)
            {
                var copy = (GraphNode)Activator.CreateInstance(node.GetType());
                EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(node), copy);
                copy.guid = StoryIds.NewId();
                copy.folder = "";
                // 같은 줄(대상)에 선 것은 묶음 노드의 대상을 따라가게 비운다.
                if (TweenLanes.Of(node) == lane && TweenLanes.Movable(copy)) TweenLanes.Set(copy, TweenLanes.Speaker);
                copies[node.guid] = copy;
                preset.graph.Add(copy);
            }
            foreach (var edge in graph.edges)
                if (edge != null && copies.TryGetValue(edge.fromNode, out var from) && copies.TryGetValue(edge.toNode, out var to))
                    preset.graph.Connect(from.guid, edge.fromPort, to.guid, edge.toPort);
            var entry = new PresetEntryNode { position = root.position - new Vector2(260f, 0f) };
            preset.graph.Add(entry);
            preset.graph.Connect(entry.guid, PresetEntryNode.StartPort, copies[root.guid].guid, EffectNode.PlayPort);

            AssetDatabase.CreateAsset(preset, AssetDatabase.GenerateUniqueAssetPath(path));
            AssetDatabase.SaveAssets();
            // 메뉴가 돌려받은 글을 알림 줄에 띄운다.
            return $"'{preset.name}' 저장 — 노드 메뉴의 '커스텀 › {preset.name}'으로 더할 수 있습니다.";
        }
    }
}
