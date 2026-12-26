using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using GBible.Data;
using UnityEditor;

namespace GBible.EditorTools
{
    // 키워드(코드가 원본 — [KeywordGroup] static class + const string)와 스프라이트 틀이 어느 필드에 이어졌는지 읽는다. 검증과 틀 인스펙터가 쓴다.
    public static class KeywordTools
    {
        public sealed class Group
        {
            public string Id;
            public string Name;
            public string Label;
            public readonly List<Keyword> Keywords = new List<Keyword>();
            public string DisplayName => string.IsNullOrEmpty(Label) ? Name : Label;
        }

        public sealed class Keyword
        {
            public string Id;
            public string Name;
            public string Group;
        }

        // 컴파일 뒤에는 코드에서 다시 모은다. 같은 키워드 ID가 두 그룹에 있으면 알린다(막지는 않는다 — 그룹 ID 순으로 앞선 그룹의 것만 쓰인다).
        [InitializeOnLoadMethod]
        static void ResetOnReload()
        {
            Keywords.Reset();
            EditorApplication.delayCall += WarnDuplicateIds;
        }

        static void WarnDuplicateIds()
        {
            foreach (var same in Groups().SelectMany(g => g.Keywords).GroupBy(k => k.Id, StringComparer.Ordinal).Where(s => s.Select(k => k.Group).Distinct().Count() > 1))
                UnityEngine.Debug.LogWarning($"[MomoiProject] 키워드 ID '{same.Key}'가 여러 그룹에 있습니다({string.Join(", ", same.Select(k => k.Group).Distinct())}). " +
                                             $"키워드 ID는 모든 그룹을 통틀어 하나여야 합니다 — 앞선 그룹({same.First().Group})의 것만 쓰입니다. 하나의 값을 바꾸세요.");
        }

        public static List<Group> Groups()
        {
            var result = new List<Group>();
            foreach (var info in Keywords.Groups)
            {
                var group = new Group { Id = info.Id, Name = info.Name, Label = info.Label };
                foreach (var keyword in info.Keywords) group.Keywords.Add(new Keyword { Id = keyword.Id, Name = keyword.Name, Group = info.Id });
                result.Add(group);
            }
            return result.OrderBy(g => g.Id, StringComparer.Ordinal).ToList();
        }

        public static Group FindGroup(string id) => string.IsNullOrEmpty(id) ? null : Groups().FirstOrDefault(g => g.Id == id);

        public static IEnumerable<Keyword> KeywordsOf(string group) => FindGroup(group)?.Keywords ?? Enumerable.Empty<Keyword>();

        // 필드에 연결된 키워드 그룹 ID([Keyword(typeof(그룹))]). 없으면 null.
        public static string GroupOf(FieldInfo field) => field == null ? null : Keywords.GroupOf(field)?.Id;

        // 스프라이트 틀에 연결된 필드.
        public static IEnumerable<(Type type, FieldInfo field)> SpriteFieldsLinkedTo(string frame) =>
            EditorDatabase.Instance.OfType<FieldRuleData>().Where(r => r.spriteFrame == frame && r.TargetType != null && r.Field != null).Select(r => (r.TargetType, r.Field));

    }
}
