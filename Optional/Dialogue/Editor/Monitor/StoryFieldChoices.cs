// 연출 탭의 고르는 칸(StoryField.Choices): 이름마다 목록을 프로젝트가 준다. 목록이 비면 그냥 글 칸으로 남는다.
//   StoryChoices.Actor      = 캐릭터 ID(DB › 캐릭터) — 인물 칸 · 줄(대상 ID) 칸 옆의 고르기 단추.
//   StoryChoices.Expression = 그 인물(같은 노드의 '인물' 칸, 비었으면 줄)의 표정 ID. 줄이 '화자'면 누구인지 몰라 글 칸.
// 새 목록: StoryFieldChoices.Register("이름", (owner, into) => …)를 [InitializeOnLoad] 정적 생성자에서 부르고, 칸에 [StoryField("…", Choices = "이름")].
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GBible.EditorTools;
using UnityEditor;
using UnityEngine;

namespace GBible.Dialogue
{
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class StoryFieldChoices
    {
        // owner = 표정처럼 다른 칸에 딸린 목록이면 그 칸의 값(인물 ID). into에 (값, 보일 이름)을 채운다.
        public delegate void Fill(string owner, List<(string value, string label)> into);

        static readonly Dictionary<string, Fill> Providers = new Dictionary<string, Fill>(StringComparer.Ordinal);

        public static void Register(string choices, Fill fill)
        {
            if (!string.IsNullOrEmpty(choices) && fill != null) Providers[choices] = fill;
        }

        // 목록이 있으면 참(비었으면 거짓 — 글 칸으로).
        public static bool TryList(string choices, string owner, List<(string value, string label)> into)
        {
            into.Clear();
            if (string.IsNullOrEmpty(choices) || !Providers.TryGetValue(choices, out var fill)) return false;
            try { fill(owner, into); }
            catch (Exception e) { Debug.LogException(e); into.Clear(); }
            return into.Count > 0;
        }

        // 딸린 목록(표정)의 주인: 같은 노드에서 '인물' 목록을 쓰는 글 칸의 값(비어 있지 않으면), 아니면 줄. '화자' 줄이면 null(누구인지 모름).
        public static string OwnerOf(GraphNode node, string lane)
        {
            if (node != null)
                foreach (var field in node.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
                {
                    var info = field.GetCustomAttribute<StoryFieldAttribute>();
                    if (info == null || info.Lane || (info.Choices != StoryChoices.Actor && info.Choices != StoryChoices.OnStage) || field.FieldType != typeof(string)) continue;
                    var value = field.GetValue(node) as string;
                    if (!string.IsNullOrEmpty(value)) return value;
                }
            return string.IsNullOrEmpty(lane) || lane == TweenLanes.Speaker || lane == TweenLanes.Screen ? null : lane;
        }
    }

    // 인물 · 표정 목록: IStoryCharacter를 구현한 DB 종류(보통 '캐릭터'). 이름은 원문 표의 '<ID>.name'(없으면 ID만).
    [InitializeOnLoad]
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    static class CharacterChoices
    {
        static Dictionary<string, string> _names;
        static double _namesAt = -10;

        static CharacterChoices()
        {
            StoryFieldChoices.Register(StoryChoices.Actor, (owner, into) =>
            {
                foreach (var character in EditorDatabase.Instance.All.OfType<IStoryCharacter>())
                    if (character != null && !string.IsNullOrEmpty(character.Id))
                        into.Add((character.Id, Label(character.Id)));
                into.Sort((a, b) => string.CompareOrdinal(a.value, b.value));
            });
            StoryFieldChoices.Register(StoryChoices.Expression, (owner, into) =>
            {
                if (string.IsNullOrEmpty(owner)) return;
                IStoryCharacter found = null;
                foreach (var character in EditorDatabase.Instance.All.OfType<IStoryCharacter>())
                    if (character != null && character.Id == owner) { found = character; break; }
                if (found == null) return;
                foreach (var id in found.ExpressionIds)
                    if (!string.IsNullOrEmpty(id)) into.Add((id, id));
            });
        }

        static string Label(string id)
        {
            if (_names == null || EditorApplication.timeSinceStartup - _namesAt > 2)
            {
                _namesAt = EditorApplication.timeSinceStartup;
                try { _names = TextSheetTools.EnsureTable(TextSheetTools.EnsureSettings().sourceLanguage).ToDictionary(); }
                catch { _names = new Dictionary<string, string>(); }
            }
            return _names.TryGetValue(id + ".name", out var name) && !string.IsNullOrEmpty(name) && name != id ? $"{id} — {name}" : id;
        }
    }
}
