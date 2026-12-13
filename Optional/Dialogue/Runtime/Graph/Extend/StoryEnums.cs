// 열린 목록(API 문서 '열린 목록'): 노드의 칸이 고르는 목록(enum) 가운데 프로젝트가 늘릴 수 있는 것 — 곡선(Ease) · 선택지 보이는 방식 · 버튼 모양.
// enum 파일을 고치지 않는다. 그 목록의 일을 하는 클래스에 [StoryEnumValue(typeof(목록), 번호, "보이는 이름")]를 붙이면,
// 그 번호가 목록의 새 값이 되고(칸에 저장되는 것은 번호), 편집 화면의 고르기 칸에 이름이 뜨며, 실행할 때 그 클래스가 불린다.
// 번호는 100부터(앞은 기본 값 자리). 같은 목록에 같은 번호가 둘이면 먼저 찾은 것만 쓰고 경고한다.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace GBible.Dialogue
{
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    public sealed class StoryEnumValueAttribute : Attribute
    {
        // 늘릴 목록(enum 형식) · 번호(100부터) · 편집 화면에 보일 이름.
        public Type List { get; }
        public int Value { get; }
        public string Name { get; }

        public StoryEnumValueAttribute(Type list, int value, string name)
        {
            List = list;
            Value = value;
            Name = name;
        }
    }

    // 곡선 하나(Ease 목록에 더한다): 진행 0~1을 받아 움직임의 진행을 돌려준다(0에서 시작해 1에서 끝나야 한다 — 사이에서는 넘쳐도 된다).
    public interface IStoryEase
    {
        float Evaluate(float t);
    }

    public struct StoryEnumEntry
    {
        public int Value;
        public string Name;
        // 프로젝트가 더한 값이면 그 클래스(기본 값이면 null).
        public Type Type;
    }

#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class StoryEnums
    {
        public const int FirstProjectValue = 100;

        static Dictionary<Type, List<StoryEnumEntry>> _extra;
        static readonly Dictionary<(Type, int), object> _instances = new Dictionary<(Type, int), object>();

        // 프로젝트가 더한 값들(번호 순).
        public static IReadOnlyList<StoryEnumEntry> Extra(Type list)
        {
            Scan();
            return _extra.TryGetValue(list, out var found) ? found : (IReadOnlyList<StoryEnumEntry>)Array.Empty<StoryEnumEntry>();
        }

        public static bool HasExtra(Type list) => list != null && list.IsEnum && Extra(list).Count > 0;

        // 기본 값(보이는 이름은 [InspectorName], 없으면 코드 이름) + 프로젝트가 더한 값.
        public static List<StoryEnumEntry> All(Type list)
        {
            var all = new List<StoryEnumEntry>();
            foreach (var field in list.GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                var shown = field.GetCustomAttribute<InspectorNameAttribute>()?.displayName ?? field.Name;
                all.Add(new StoryEnumEntry { Value = Convert.ToInt32(field.GetValue(null)), Name = shown });
            }
            all.AddRange(Extra(list));
            return all;
        }

        public static string NameOf(Type list, int value)
        {
            foreach (var entry in All(list))
                if (entry.Value == value)
                    return entry.Name;
            return value.ToString();
        }

        // 글자(코드 이름 · 보이는 이름 · 번호)로 값을 찾는다.
        public static bool TryParse(Type list, string text, out int value)
        {
            value = 0;
            text = (text ?? "").Trim();
            if (int.TryParse(text, out value)) return true;
            foreach (var field in list.GetFields(BindingFlags.Public | BindingFlags.Static))
                if (string.Equals(field.Name, text, StringComparison.OrdinalIgnoreCase))
                {
                    value = Convert.ToInt32(field.GetValue(null));
                    return true;
                }
            foreach (var entry in All(list))
                if (entry.Name == text)
                {
                    value = entry.Value;
                    return true;
                }
            return false;
        }

        // 그 값의 일을 하는 클래스의 인스턴스(하나를 만들어 둔다). 프로젝트가 더한 값이 아니거나 T가 아니면 null.
        public static T Instance<T>(Type list, int value) where T : class
        {
            var key = (list, value);
            if (_instances.TryGetValue(key, out var made)) return made as T;
            Type type = null;
            foreach (var entry in Extra(list))
                if (entry.Value == value)
                    type = entry.Type;
            object instance = null;
            if (type != null && typeof(T).IsAssignableFrom(type))
            {
                try { instance = Activator.CreateInstance(type); }
                catch (Exception e) { Debug.LogWarning($"[스토리 그래프] {type.Name}을(를) 만들 수 없습니다: {e.Message}"); }
            }
            _instances[key] = instance;
            return instance as T;
        }

        static void Scan()
        {
            if (_extra != null) return;
            _extra = new Dictionary<Type, List<StoryEnumEntry>>();
            foreach (var type in StoryTypes.All())
            {
                if (type.IsAbstract) continue;
                var info = type.GetCustomAttribute<StoryEnumValueAttribute>(false);
                if (info == null || info.List == null || !info.List.IsEnum) continue;
                if (Enum.IsDefined(info.List, Enum.ToObject(info.List, info.Value)))
                {
                    Debug.LogWarning($"[스토리 그래프] {type.Name}: {info.List.Name}의 {info.Value}번은 기본 값 자리입니다({FirstProjectValue}부터 쓰세요).");
                    continue;
                }
                if (!_extra.TryGetValue(info.List, out var list)) _extra[info.List] = list = new List<StoryEnumEntry>();
                if (list.Any(e => e.Value == info.Value))
                {
                    Debug.LogWarning($"[스토리 그래프] {type.Name}: {info.List.Name}의 {info.Value}번이 이미 있습니다 — 쓰지 않습니다.");
                    continue;
                }
                list.Add(new StoryEnumEntry { Value = info.Value, Name = string.IsNullOrEmpty(info.Name) ? type.Name : info.Name, Type = type });
            }
            foreach (var list in _extra.Values) list.Sort((a, b) => a.Value.CompareTo(b.Value));
        }
    }

    // 스토리 그래프를 쓰는 어셈블리의 형식들(출구를 찾을 때 — 한 번만 훑는다). 시험 어셈블리는 뺀다.
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class StoryTypes
    {
        static List<Type> _all;

        public static IReadOnlyList<Type> All()
        {
            if (_all != null) return _all;
            _all = new List<Type>();
            var core = typeof(GraphNode).Assembly;
            var name = core.GetName().Name;
            foreach (var assembly in GameAssemblies.All())
            {
                var references = assembly.GetReferencedAssemblies();
                if (assembly != core && references.All(r => r.Name != name)) continue;
                // 시험 어셈블리(NUnit을 쓰는 것)의 형식은 게임 · 편집 화면에 끼지 않게 찾지 않는다.
                if (references.Any(r => r.Name == "nunit.framework")) continue;
                _all.AddRange(GameAssemblies.TypesOf(assembly));
            }
            return _all;
        }

        // 그 형식을 구현한, 만들 수 있는(추상이 아니고 빈 생성자가 있는) 클래스들. 이름 순.
        public static List<Type> Implementing(Type contract) =>
            All().Where(t => !t.IsAbstract && !t.IsInterface && contract.IsAssignableFrom(t) && t.GetConstructor(Type.EmptyTypes) != null)
                .OrderBy(t => t.FullName, StringComparer.Ordinal).ToList();
    }
}
