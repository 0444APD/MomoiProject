// 통합 모니터 › 프리팹: 프로젝트가 만든 프리팹의 목록, 그 스크립트의 값을 읽고 고치는 길. Unity가 주는 컴포넌트의 값은 프리팹을 열어 인스펙터에서 본다.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GBible.Data;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GBible.EditorTools
{
    // 목록에 보일 프리팹 하나. 누르기 전에는 프리팹을 불러오지 않는다.
    sealed class HubPrefab
    {
        public string Guid, Path, Name;
        public GameObject Load() => AssetDatabase.LoadAssetAtPath<GameObject>(Path);
    }

#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    static class HubPrefabs
    {
        // 프로젝트의 것만. 밖에서 들여온 묶음(에셋 스토어 등)의 프리팹은 DB › 프리팹에 넣은 것만 보인다.
        static readonly string[] Roots = { "Assets/MomoiProject", "Assets/Dev" };

        static List<HubPrefab> _all;
        static Dictionary<string, List<GameData>> _users;

        public static List<HubPrefab> All
        {
            get
            {
                if (_all != null) return _all;
                EditorApplication.projectChanged -= Forget;
                EditorApplication.projectChanged += Forget;
                EditorDatabase.Changed -= Forget;
                EditorDatabase.Changed += Forget;
                var named = EditorDatabase.Instance.Committed.OfType<PrefabData>().Where(p => p != null && p.prefab != null).GroupBy(p => p.PrefabGuid).ToDictionary(g => g.Key, g => HubSources.NameOf(g.First()));
                return _all = AssetDatabase.FindAssets("t:Prefab", Roots.Where(AssetDatabase.IsValidFolder).ToArray() is var roots && roots.Length > 0 ? roots : new[] { "Assets/없음" })
                    .Concat(named.Keys).Where(g => g.Length > 0).Distinct().Select(g => (guid: g, path: AssetDatabase.GUIDToAssetPath(g))).Where(p => p.path.Length > 0)
                    .Select(p => new HubPrefab { Guid = p.guid, Path = p.path, Name = named.TryGetValue(p.guid, out var name) ? name : System.IO.Path.GetFileNameWithoutExtension(p.path) })
                    .OrderBy(p => p.Name, StringComparer.CurrentCulture).ToList();
            }
        }

        static void Forget() { _all = null; _users = null; }

        public static string KeyOf(GameObject prefab) => prefab == null || AssetDatabase.GetAssetPath(prefab) is not { Length: > 0 } path ? null : "%" + AssetDatabase.AssetPathToGUID(path);
        public static GameObject Find(string guid) => AssetDatabase.GUIDToAssetPath(guid) is { Length: > 0 } path ? AssetDatabase.LoadAssetAtPath<GameObject>(path) : null;

        // 그 프리팹을 쓰는 DB 항목.
        public static List<GameData> UsersOf(string guid)
        {
            if (_users == null)
            {
                _users = new Dictionary<string, List<GameData>>();
                _ = All;
                foreach (var entry in EditorDatabase.Instance.Committed.Where(e => e != null && !(e is PrefabData)))
                    foreach (var prefab in HubArea.Safe(() => HubSources.Assets(HubSources.Body(entry)).Select(a => a.asset).OfType<GameObject>().Distinct().ToList(), new List<GameObject>()))
                    {
                        var at = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(prefab));
                        if (!_users.TryGetValue(at, out var list)) _users[at] = list = new List<GameData>();
                        list.Add(entry);
                    }
            }
            return _users.TryGetValue(guid, out var users) ? users : new List<GameData>();
        }

        // Unity와 그 패키지가 주는 것이 아닌 스크립트.
        static bool Ours(MonoBehaviour part) => part != null && part.GetType().Assembly.GetName().Name is var name && !name.StartsWith("Unity", StringComparison.Ordinal);
        static List<MonoBehaviour> PartsOf(GameObject prefab) => prefab.GetComponentsInChildren<MonoBehaviour>(true).Where(Ours).ToList();

        // "%guid/2"의 스크립트. at = 프리팹 안에서의 차례.
        public static MonoBehaviour Part(string at)
        {
            var cut = at.IndexOf('/');
            var prefab = cut < 0 ? null : Find(at.Substring(0, cut));
            return prefab != null && int.TryParse(at.Substring(cut + 1), out var index) && PartsOf(prefab) is var parts && index < parts.Count ? parts[index] : null;
        }

        public static List<(string name, string path)> Parts(GameObject prefab)
        {
            var key = KeyOf(prefab);
            return PartsOf(prefab).Select((part, i) => ((part.transform == prefab.transform ? "" : part.name + " › ") + CallOf(part), $"{key}/{i}:")).ToList();
        }

        public static string CallOf(MonoBehaviour part) => HubProject.Current.Words.TryGetValue(part.GetType().Name, out var word) ? word : part.GetType().Name;

        // Unity가 준 컴포넌트를 세어 한 줄로("MeshRenderer 8 · BoxCollider 2").
        public static string Others(GameObject prefab) => string.Join(" · ", prefab.GetComponentsInChildren<Component>(true)
            .Where(c => c != null && !(c is Transform) && !(c is MonoBehaviour own && Ours(own))).GroupBy(c => c.GetType().Name).OrderByDescending(g => g.Count()).Select(g => g.Count() > 1 ? $"{g.Key} {g.Count()}" : g.Key));

        // 스크립트 하나를 고쳐 프리팹에 저장한다. Ctrl+Z로도 되돌린다.
        public static void Write(MonoBehaviour part, Action<object> edit)
        {
            var path = AssetDatabase.GetAssetPath(part);
            if (PrefabStageUtility.GetCurrentPrefabStage() is { } stage && stage.assetPath == path && stage.scene.isDirty) throw new InvalidOperationException("이 프리팹을 열어 고치는 중입니다. 저장하거나 닫은 뒤 다시 고칩니다.");
            Undo.RecordObject(part, "프리팹 고치기");
            edit(part);
            EditorUtility.SetDirty(part);
            AssetDatabase.SaveAssetIfDirty(AssetDatabase.GUIDFromAssetPath(path));
        }
    }
}
