// 통합 모니터 › 원래 값과 참조: 판의 값이 어느 DB 항목 · 프리팹 · 씬 오브젝트에서 왔나. 그것을 열고, DB의 숫자는 그 자리에서 고쳐 저장한다.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GBible.Data;
using UnityEditor;
using UnityEngine;

namespace GBible.EditorTools
{
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class HubSources
    {
        // ── DB 항목 ───────────────────────────────────────────

        static Dictionary<string, GameData> _entries;
        internal static GameData Given;   // 자동 시험이 쓰는, 저장하지 않은 항목

        // 적용된 항목(아직 저장하지 않은 변경은 보지 않는다 — 게임이 읽는 것이 이것이다).
        public static GameData Entry(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (Given != null && Given.Id == id) return Given;
            if (_entries == null)
            {
                _entries = new Dictionary<string, GameData>(StringComparer.Ordinal);
                foreach (var entry in EditorDatabase.Instance.Committed) if (entry != null && !string.IsNullOrEmpty(entry.Id)) _entries[entry.Id] = entry;
                EditorDatabase.Changed -= Forget;
                EditorDatabase.Changed += Forget;
            }
            return _entries.TryGetValue(id, out var found) && found != null ? found : null;
        }

        static void Forget() => _entries = null;

        // 항목을 부르는 이름: 게임 화면의 이름 → 그 항목에 적은 이름(밸런싱 값) → 프로젝트의 낱말("형식.번호") → 번호.
        public static string NameOf(GameData entry)
        {
            GameLanguage.EnsureReady();   // 이름 표는 게임을 켤 때 준비된다 — 켜기 전에도 이름으로 보이게
            return entry is BalanceData { label: { Length: > 0 } label } ? label : Texts.Catalog.NameOf(entry.Id) ?? (HubProject.Current.Words.TryGetValue(entry.GetType().Name + "." + entry.Id, out var word) ? word : entry.Id);
        }
        public static string NameOf(string id) => Entry(id) is GameData entry ? NameOf(entry) : Texts.NameOf(id);

        // 게임이 읽는 몸: 인스턴스면 그 안의 값.
        public static object Body(GameData entry) => entry is InstanceData instance ? instance.value : entry;
        public static string KindOf(GameData entry) => entry is InstanceData instance && instance.InstanceType != null ? HubProject.Current.Words.TryGetValue(instance.InstanceType.Name, out var word) ? word : DataModel.FriendlyName(instance.InstanceType) : DataTypes.Label(entry.GetType());

        static readonly Dictionary<FieldInfo, bool> Known = new Dictionary<FieldInfo, bool>();
        // DB 항목을 가리키는 칸인가.
        public static bool Refers(FieldInfo field)
        {
            if (field == null) return false;
            if (!Known.TryGetValue(field, out var refers)) Known[field] = refers = EditorDatabase.RefTypeOf(field) != null;
            return refers;
        }

        // 그 값이 가리키는 DB 항목. 없으면 null.
        public static GameData Reference(FieldInfo field, object value) => value as GameData ?? (value is string id && Refers(field) ? Entry(id) : null);

        // 그 객체가 따온 DB 항목(큰 더미 mob3 → 큰 더미).
        public static GameData SourceOf(object item)
        {
            if (item is AchievementDefinition || item is StatDefinition) return Entry(item is StatDefinition stat ? stat.Id : ((AchievementDefinition)item).Id);
            if (item == null || item is System.Collections.IEnumerable || HubValues.CanEdit(item.GetType())) return null;
            foreach (var field in HubValues.FieldsOf(item.GetType()))
                if (field.FieldType == typeof(string) && Refers(field) && Entry(field.GetValue(item) as string) is GameData entry) return entry;
            return null;
        }

        // 정해진 것 가운데 고르는 칸인가: DB 항목을 가리키거나 키워드(태그 · 종류)나 이벤트를 고른다.
        public static bool Picks(FieldInfo field) => Refers(field) || Keywords.GroupOf(field) != null || NamesFrom(field) != null || EventsOf(field) != null;

        // 이벤트의 이름을 적는 칸([EventTypeRef] · [IntentTypeRef])에서 고를 수 있는 것.
        static IEnumerable<(string id, string name)> EventsOf(FieldInfo field) => field == null ? null
            : field.IsDefined(typeof(EventTypeRefAttribute), false) ? ProjectCode.Events().Select(t => (t.FullName, EventBus.DisplayNameOf(t)))
            : field.IsDefined(typeof(IntentTypeRefAttribute), false) ? ProjectCode.Intents().Select(t => (t.FullName, Intents.DisplayNameOf(t))) : null;

        // 그 칸에 적힌 것을 부르는 말. 키워드는 프로젝트의 낱말("Tag.melee")에서 찾는다.
        public static string WordOf(FieldInfo field, string id) => Refers(field) ? NameOf(id) : Keywords.GroupOf(field) != null ? WordOf(id)
            : NamesFrom(field) is Type names && HubValues.FieldsOf(names).FirstOrDefault(f => f.Name == id) is FieldInfo named ? HubValues.Word(named)
            : EventsOf(field)?.Where(e => e.id == id).Select(e => e.name).FirstOrDefault() ?? id;
        static Type NamesFrom(FieldInfo field) => field == null ? null : HubProject.Current.NamesFrom(field);
        internal static string WordOf(string keyword) => Keywords.Find(keyword) is KeywordInfo info && HubProject.Current.Words.TryGetValue(info.Group.Name + "." + keyword, out var word) ? word : keyword;

        // 그 칸에서 고를 수 있는 것.
        public static IEnumerable<(string id, string name)> Choices(FieldInfo field) => !Refers(field) && Keywords.GroupOf(field) is KeywordGroupInfo group
            ? group.Keywords.Concat(group.Children.SelectMany(c => c.Keywords)).Select(k => (k.Id, WordOf(k.Id)))
            : NamesFrom(field) is Type names ? HubValues.FieldsOf(names).Where(f => HubValues.IsNumber(f.FieldType)).Select(f => (f.Name, HubValues.Word(f)))
            : EventsOf(field) is IEnumerable<(string id, string name)> events ? events.OrderBy(e => e.name, StringComparer.CurrentCulture)
            : EditorDatabase.Instance.RefCandidates(field).Select(d => (d.Id, NameOf(d))).OrderBy(d => d.Item2, StringComparer.CurrentCulture);

        // ── 원래 값 ───────────────────────────────────────────

        // 그 객체가 따온 DB 항목에서 같은 칸을 찾는다(몹의 최대 체력 → 큰 더미의 기본 스탯 › 최대 체력). 이름이 다른 칸은 프로젝트의 Originals("hp" → "maxHp").
        public static HubValue Original(object owner, FieldInfo field)
        {
            if (owner == null || field == null || field.FieldType == typeof(string) || !HubValues.CanEdit(field.FieldType)) return null;
            var name = HubProject.Current.Originals.TryGetValue(field.Name, out var other) ? other : field.Name;
            foreach (var from in HubValues.FieldsOf(owner.GetType()))
            {
                if (from.FieldType != typeof(string) || !Refers(from) || Entry(from.GetValue(owner) as string) is not GameData entry) continue;
                var steps = Same(Body(entry), name, field.FieldType, 2);
                if (steps != null) return HubValues.Find(null, "@" + entry.Id + ":" + steps);
            }
            return null;
        }

        static string Same(object body, string name, Type type, int depth)
        {
            if (body == null) return null;
            var fields = HubValues.FieldsOf(body.GetType());
            foreach (var field in fields)
                if (field.Name == name && (field.FieldType == type || HubValues.IsNumber(field.FieldType) && HubValues.IsNumber(type))) return "." + name;
            if (depth > 1)
                foreach (var field in fields)
                    if (!HubValues.CanEdit(field.FieldType) && !typeof(UnityEngine.Object).IsAssignableFrom(field.FieldType) && !typeof(System.Collections.IEnumerable).IsAssignableFrom(field.FieldType) && Same(field.GetValue(body), name, type, depth - 1) is string inside)
                        return "." + field.Name + inside;
            return null;
        }

        static readonly Dictionary<Type, object> New = new Dictionary<Type, object>();
        // 처음 값: 그 데이터를 새로 만들었을 때의 값(DB에서 오지 않는 재화 · 레벨 등).
        public static bool First(object owner, FieldInfo field, out object value)
        {
            value = null;
            if (owner == null || field == null) return false;
            var type = owner.GetType();
            if (!New.TryGetValue(type, out var made)) New[type] = made = type.GetConstructor(Type.EmptyTypes) == null || owner is UnityEngine.Object ? null : HubArea.Safe(() => Activator.CreateInstance(type), null);
            if (made == null) return false;
            value = field.GetValue(made);
            return true;
        }

        // DB 항목을 고쳐 저장한다. 저장하지 않은 사본이 있으면 그것도 함께 고친다(나중에 옛 값으로 덮지 않게).
        public static void Write(GameData entry, Action<object> edit)
        {
            if (EditorDatabase.Staging.HasPending(entry)) throw new InvalidOperationException("이 항목에 저장하지 않은 변경이 있습니다. 'DB 변경 저장해 줘'라고 보내 저장한 뒤 다시 고칩니다.");
            var copy = EditorDatabase.Staging.WorkingCopyOf(entry);
            edit(Body(entry));
            if (copy != null) edit(Body(copy));
            EditorUtility.SetDirty(entry);
            AssetDatabase.SaveAssetIfDirty(entry);
            EditorDatabase.StagingChanged();
        }

        // ── 열기 ──────────────────────────────────────────────

        // 항목이 쓰는 에셋(프리팹 · 그림 · 소리 …).
        public static IEnumerable<(string name, UnityEngine.Object asset)> Assets(object body, int depth = 2)
        {
            if (body == null || body is System.Collections.IEnumerable) yield break;
            foreach (var field in HubValues.FieldsOf(body.GetType()))
            {
                if (typeof(UnityEngine.Object).IsAssignableFrom(field.FieldType))
                {
                    if (field.GetValue(body) is UnityEngine.Object asset && asset != null && !(asset is GameData)) yield return (HubValues.Word(field), asset);
                }
                else if (depth > 0 && !HubValues.CanEdit(field.FieldType))
                    foreach (var inside in Assets(field.GetValue(body), depth - 1)) yield return inside;
            }
        }

        // 그 클래스의 코드 파일. 파일 이름이 클래스 이름과 같아야 찾는다.
        public static void OpenCode(Type type)
        {
            var path = AssetDatabase.FindAssets(type.Name + " t:MonoScript").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => System.IO.Path.GetFileNameWithoutExtension(p) == type.Name);
            if (path != null) AssetDatabase.OpenAsset(AssetDatabase.LoadMainAssetAtPath(path));
            else HubWindow.TellAll(type.Name + ".cs 파일을 찾지 못했습니다.", true);
        }

        // 하이어라키와 인스펙터를 숨긴 배치에서도 보이게: DB 항목은 상세 창, 프리팹은 Scene 창, 나머지는 떠 있는 속성 창으로 연다.
        public static void Open(UnityEngine.Object what)
        {
            if (what is GameData entry) { HubSheetWindow.Open(EditorWindow.focusedWindow, HubSubject.KeyOf(entry), null, false); return; }
            Selection.activeObject = what;
            EditorGUIUtility.PingObject(what);
            if (what is GameObject go && PrefabUtility.IsPartOfPrefabAsset(go)) AssetDatabase.OpenAsset(go);
            else if (what is GameObject placed && placed.scene.IsValid())
            {
                var scene = SceneView.lastActiveSceneView;
                if (scene == null) { EditorUtility.OpenPropertyEditor(what); return; }
                scene.FrameSelected();
                scene.Focus();
            }
            else EditorUtility.OpenPropertyEditor(what);
        }
    }
}
