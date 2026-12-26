// 통합 모니터 › 값: 판과 DB에 든 값을 자리(경로)로 찾아 읽고 고친다. 그리는 것은 HubFields.cs, 원래 값과 참조는 HubSources.cs.
//   판의 값  "run.mobs[#mob3].hp" — 고치면 행동 하나로 기록되고 되돌릴 수 있다
//   DB의 값  "@bigDummy:.stats.maxHp" — 고치면 에셋에 저장된다
//   프리팹   "%guid/0:.speed" — 프리팹의 스크립트 하나. 고치면 프리팹에 저장된다
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using GBible.Data;
using GBible.EditorTools.UI;
using UnityEditor;
using UnityEngine;

namespace GBible.EditorTools
{
    // 값 하나: 어디에 있고(경로) 어떻게 읽고 고치나.
    public sealed class HubValue
    {
        public string Path = "";     // 별을 단 값은 이 경로로 기억한다
        public string Label = "";    // "런 › 몹 › 큰 더미 mob3 › 체력"
        public Type Type;
        public FieldInfo Field;      // 그 값이 든 칸(목록의 것이면 그 목록의 칸)
        public bool InList;
        public bool Stored;          // DB나 프리팹의 값
        public Func<object> Owner;   // 그 칸을 가진 객체(지금 판에서). 없으면 null
        public Func<(bool there, object value)> Now;   // there = 그 자리가 아직 있나
        public object Get() => Now().value;
        public Action<object> Set;   // 없으면 보기만
        public string Name => Label.Substring(Label.LastIndexOf(" › ", StringComparison.Ordinal) is var at && at >= 0 ? at + 3 : 0);
    }

    // 한 자리의 안쪽 하나. 값이면 Value가 있고, 아니면 펼칠 묶음이다.
    public sealed class HubNode
    {
        public string Path = "", Name = "";
        public HubValue Value;
        public object Item;
        public Type Type;
        public FieldInfo Field;
        public int Count = -1;       // 목록 · 사전이면 든 수
        public bool InList;
    }

    // 이 창에서 고친 값의 고치기 전 값.
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    static class HubEdits
    {
        static readonly Dictionary<string, object> Before = new Dictionary<string, object>();
        static GameSession _session;

        public static void Note(GameSession session, string path, object before, object after)
        {
            Fresh(session);
            if (!Before.ContainsKey(path)) Before[path] = before;
            if (Equals(Before[path], after)) Before.Remove(path);
        }

        public static bool Find(GameSession session, string path, out object before)
        {
            Fresh(session);
            return Before.TryGetValue(path, out before);
        }

        // 판이 바뀌면 판의 것만 잊는다.
        static void Fresh(GameSession session)
        {
            if (session == null || session == _session) return;
            _session = session;
            foreach (var path in Before.Keys.Where(p => p[0] != '@' && p[0] != '%').ToList()) Before.Remove(path);
        }
    }

#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class HubValues
    {
        const int Deep = 7;
        const int Many = 40000;   // 너무 큰 판에서 멈춘 것처럼 보이지 않게

        public static string Text(double value) => value.ToString(Math.Abs(value - Math.Round(value)) < 1e-6 ? "0" : "0.##", CultureInfo.InvariantCulture);

        // field를 주면 DB 항목을 가리키는 칸은 그 항목의 이름으로 보인다.
        public static string Show(object value, FieldInfo field = null) => value switch
        {
            null => "비어 있음",
            bool b => b ? "켜짐" : "꺼짐",
            string s => s.Length == 0 ? "비어 있음" : HubSources.WordOf(field, s),
            Enum e => EnumWord(e),
            Vector2 v => $"{Text(v.x)}, {Text(v.y)}",
            Vector3 v => $"{Text(v.x)}, {Text(v.y)}, {Text(v.z)}",
            Vector2Int v => $"{v.x}, {v.y}",
            Vector3Int v => $"{v.x}, {v.y}, {v.z}",
            Color c => "#" + ColorUtility.ToHtmlStringRGBA(c),
            UnityEngine.Object o => o == null ? "비어 있음" : o is GameData data ? HubSources.NameOf(data) : o.name,
            long or ulong => value.ToString(),
            IConvertible n when IsNumber(value.GetType()) => Text(n.ToDouble(CultureInfo.InvariantCulture)),
            _ => value.ToString(),
        };

        // 정해진 것 가운데 하나를 부르는 말: 코드에 붙인 이름 → 프로젝트의 낱말("MobMind.Chase") → 코드 이름.
        public static string EnumWord(Enum value)
        {
            var type = value.GetType();
            var member = type.GetField(value.ToString());
            var label = member?.GetCustomAttribute<InspectorNameAttribute>()?.displayName ?? member?.GetCustomAttribute<FieldLabelAttribute>()?.Text;
            return label ?? (HubProject.Current.Words.TryGetValue(type.Name + "." + value, out var word) ? word : value.ToString());
        }

        public static bool IsNumber(Type type) => type == typeof(int) || type == typeof(double) || type == typeof(float) || type == typeof(long) || type == typeof(ulong) || type == typeof(uint) || type == typeof(short) || type == typeof(byte);
        static bool IsPlain(Type type) => type.IsEnum || type == typeof(bool) || type == typeof(string) || IsNumber(type) || type == typeof(Vector2) || type == typeof(Vector3) || type == typeof(Vector2Int) || type == typeof(Vector3Int) || type == typeof(Color);
        static bool IsLeaf(Type type) => IsPlain(type) || typeof(UnityEngine.Object).IsAssignableFrom(type);
        public static bool CanEdit(Type type) => IsPlain(type);

        // 글 → 그 형식의 값. 맞지 않으면 까닭을 던진다.
        public static object Parse(string text, Type type)
        {
            if (type == typeof(string)) return text;
            if (type == typeof(bool)) return text == "켜짐" || text == "1" || string.Equals(text, "true", StringComparison.OrdinalIgnoreCase);
            if (type.IsEnum) return Enum.Parse(type, text, true);
            if (type == typeof(Color)) return ColorUtility.TryParseHtmlString(text.StartsWith("#", StringComparison.Ordinal) ? text : "#" + text, out var color) ? color : throw new FormatException($"색은 #RRGGBB로 적어 주세요: '{text}'");
            if (type == typeof(Vector2)) { var v = Numbers(text, 2); return new Vector2((float)v[0], (float)v[1]); }
            if (type == typeof(Vector3)) { var v = Numbers(text, 3); return new Vector3((float)v[0], (float)v[1], (float)v[2]); }
            if (type == typeof(Vector2Int)) { var v = Numbers(text, 2); return new Vector2Int((int)v[0], (int)v[1]); }
            if (type == typeof(Vector3Int)) { var v = Numbers(text, 3); return new Vector3Int((int)v[0], (int)v[1], (int)v[2]); }
            if (Listing(type) is var element && element != null)
            {
                var list = (IList)Activator.CreateInstance(type);
                foreach (var one in text.Split(',').Select(t => t.Trim()).Where(t => t.Length > 0)) list.Add(Parse(one, element));
                return list;
            }
            // 큰 정수(시드)는 소수로 거치면 끝자리가 깎인다.
            if (type == typeof(ulong)) return ulong.TryParse(text, out var big) ? big : throw new FormatException($"0 이상의 정수를 적어 주세요: '{text}'");
            if (type == typeof(long)) return long.TryParse(text, out var whole) ? whole : throw new FormatException($"정수를 적어 주세요: '{text}'");
            return Convert.ChangeType(Number(text), type, CultureInfo.InvariantCulture);
        }

        static double Number(string text) => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : throw new FormatException($"숫자를 적어 주세요: '{text}'");

        static double[] Numbers(string text, int count)
        {
            var parts = text.Trim('(', ')', ' ').Split(',');
            return parts.Length == count ? parts.Select(p => Number(p.Trim())).ToArray() : throw new FormatException($"숫자 {count}개를 쉼표로 나눠 적어 주세요: '{text}'");
        }

        // 쉼표로 적을 수 있는 목록(글 · 수의 목록)이면 그 안의 형식.
        public static Type Listing(Type type) => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>) && (type.GetGenericArguments()[0] == typeof(string) || IsNumber(type.GetGenericArguments()[0])) ? type.GetGenericArguments()[0] : null;

        // 고치려고 폈을 때의 글(반올림하지 않는다).
        public static string Raw(object value) => value is string text ? text : value is long or ulong ? value.ToString() : value != null && IsNumber(value.GetType()) ? Convert.ToDouble(value, CultureInfo.InvariantCulture).ToString("0.######", CultureInfo.InvariantCulture) : value == null ? "" : Show(value);

        // ── 뿌리: 판의 데이터 하나, 또는 DB 항목 하나 ─────────

        sealed class Root
        {
            public string Key, Label;
            public bool Stored;
            public Type Type;
            public Func<(bool there, object value)> Now;
            public Action<string, List<string>, Action<object, Action<object>>> Edit;   // (무엇, 걸음, 그 자리의 값과 새 값을 넣는 길)
        }

        static Root Data(GameSession session, string key) => new Root
        {
            Key = key, Label = KeyWord(session, key), Type = session.Data.TypeOf(key),
            Now = () => session.Data.IsDefined(key) ? (true, session.Data.Get(key)) : (false, null),
            Edit = (what, steps, edit) => HubSession.Edit(what, _ =>
            {
                var data = HubSession.Authority.Data;   // 참가자가 받은 값을 보고 있어도 고치는 것은 판정하는 쪽
                if (steps.Count == 0) { edit(data.Get(key), v => data.Set(key, v)); return; }
                var (there, value) = Read(data.Get(key), steps, out var put);
                if (!there) throw new InvalidOperationException("그 값은 이제 없습니다.");
                data.Modify<object>(key, __ => edit(value, put));   // 그 데이터의 변경으로 기록되게
            }),
        };

        static Root Stored(GameData entry) => new Root
        {
            Key = "@" + entry.Id + ":", Label = HubSources.KindOf(entry) + " › " + HubSources.NameOf(entry), Stored = true, Type = HubSources.Body(entry)?.GetType(),
            Now = () => entry != null && HubSources.Body(entry) is var body && body != null ? (true, body) : (false, null),
            Edit = (what, steps, edit) => HubSources.Write(entry, body =>
            {
                var (there, value) = Read(body, steps, out var put);
                if (!there) throw new InvalidOperationException("그 값은 이제 없습니다.");
                edit(value, put);
            }),
        };

        // 프리팹의 스크립트 하나.
        static Root Part(MonoBehaviour part, string key) => new Root
        {
            Key = key, Label = part.transform.root.name + " › " + HubPrefabs.CallOf(part), Stored = true, Type = part.GetType(),
            Now = () => part != null ? (true, part) : (false, null),
            Edit = (what, steps, edit) => HubPrefabs.Write(part, body =>
            {
                var (there, value) = Read(body, steps, out var put);
                if (!there) throw new InvalidOperationException("그 값은 이제 없습니다.");
                edit(value, put);
            }),
        };

        // GBible이 두는 값("$…") 가운데 판을 굴리는 것. 번호표 · 되돌리기 지점은 안쪽 값이라 빼고, 기다리는 선택은 '명령' 칸이 보인다.
        static readonly Dictionary<string, string> Kept = new Dictionary<string, string>
        {
            [StatusSystem.Key] = "상태 효과", [AttributeSystem.SessionKey] = "보정", [AttributeSystem.MetaKey] = "영구 보정", [WorldStateSystem.SessionKey] = "월드 상태", [WorldStateSystem.MetaKey] = "영구 월드 상태",
            [ScheduleSystem.SessionKey] = "예약", [ScheduleSystem.MetaKey] = "영구 예약",
        };
        static bool Listed(string key) => Kept.ContainsKey(key) || !key.StartsWith("$", StringComparison.Ordinal);

        // 목록 하나만 담은 껍데기면 그 칸.
        static FieldInfo Shell(object owner) => owner is StatusList || owner is ModifierList || owner is ScheduleList || owner is WorldStateTable ? FieldsOf(owner.GetType())[0] : null;

        static IEnumerable<string> Keys(GameSession session) => session.Data.Keys.Where(Listed).OrderBy(k => k, StringComparer.Ordinal).ToList();

        static (Root root, List<string> steps) Find(GameSession session, string path, bool _)
        {
            if (path.StartsWith("@", StringComparison.Ordinal))
            {
                var end = path.IndexOf(':');
                var entry = end < 0 ? null : HubSources.Entry(path.Substring(1, end - 1));
                return entry == null ? (null, null) : (Stored(entry), Steps(path.Substring(end + 1)));
            }
            if (path.StartsWith("%", StringComparison.Ordinal))
            {
                var end = path.IndexOf(':');
                var part = end < 0 ? null : HubPrefabs.Part(path.Substring(1, end - 1));
                return part == null ? (null, null) : (Part(part, path.Substring(0, end + 1)), Steps(path.Substring(end + 1)));
            }
            var key = session?.Data.Keys.Where(k => path == k || path.StartsWith(k, StringComparison.Ordinal) && (path[k.Length] == '.' || path[k.Length] == '[')).OrderByDescending(k => k.Length).FirstOrDefault();
            return key == null ? (null, null) : (Data(session, key), Steps(path.Substring(key.Length)));
        }

        // ── 찾기 ──────────────────────────────────────────────

        // 그 판의 모든 값.
        public static IEnumerable<HubValue> All(GameSession session)
        {
            var left = Many;
            foreach (var key in Keys(session))
                foreach (var found in Walk(session, Data(session, key)))
                {
                    if (--left < 0) yield break;
                    yield return found;
                }
        }

        // DB 항목 하나의 모든 값.
        public static IEnumerable<HubValue> Of(GameData entry) => Walk(null, Stored(entry));

        static IEnumerable<HubValue> Walk(GameSession session, Root root)
        {
            var (there, value) = HubArea.Safe(root.Now, (false, null));
            return there ? Walk(session, root, new Spot { Path = root.Key, Label = root.Label, Type = value?.GetType() ?? root.Type, Value = value }, 0, new HashSet<object>(Same.One)) : Enumerable.Empty<HubValue>();
        }

        // 경로로 하나 찾기. 없으면 null.
        // 값은 언제나 이 길로 읽는다 — 처음 찾은 객체를 쥐고 있으면 그 객체가 사라지거나 바뀐 뒤에도 옛 값을 보이게 된다.
        public static HubValue Find(GameSession session, string path)
        {
            var (root, steps) = Find(session, path, true);
            if (root == null) return null;
            var (there, value) = root.Now();
            if (!there) return null;
            var spot = new Spot { Path = root.Key, Label = root.Label, Type = value?.GetType() ?? root.Type, Value = value };
            foreach (var step in steps)
                if ((spot = Inside(spot, spot.Path == root.Key).FirstOrDefault(s => s.Path.Length == spot.Path.Length + step.Length && s.Path.EndsWith(step, StringComparison.Ordinal))) == null) return null;
            return spot.Type != null && IsLeaf(spot.Type) ? Leaf(session, root, spot) : null;
        }

        // 객체의 한 칸(수치 옆에서 바로 고칠 때).
        public static HubValue At(object owner, string field) => PathOf(HubSession.View, owner) is string path ? Find(HubSession.View, path + "." + field) : null;

        // 판의 데이터가 아닌 수(시험 지연 등).
        public static HubValue Of(string name, Func<double> get, Action<double> set) => new HubValue { Path = name, Label = name, Type = typeof(double), Now = () => (true, get()), Set = v => set((double)v) };

        // 맨 위의 묶음들(런 · 영웅 1 · 계정 1 …).
        public static List<HubNode> Tops(GameSession session, Func<string, bool> pick = null) =>
            Keys(session).Where(k => pick == null || pick(k)).Select(k =>
            {
                var root = Data(session, k);
                var value = session.Data.Get(k);
                return Node(session, root, Shell(value) is FieldInfo only
                    ? new Spot { Path = k + "." + only.Name, Label = root.Label, Value = only.GetValue(value), Type = only.FieldType, Field = only }
                    : new Spot { Path = k, Label = root.Label, Value = value, Type = value?.GetType() ?? session.Data.TypeOf(k) });
            }).ToList();

        // 그 자리의 한 단계 안. 사라진 자리면 null.
        public static List<HubNode> Under(GameSession session, string path)
        {
            var (root, steps) = Find(session, path, true);
            if (root == null) return null;
            var (there, body) = root.Now();
            if (!there) return null;
            var (still, value) = Read(body, steps, out _);
            if (!still) return null;
            var field = steps.Count == 0 ? null : FieldAt(body, steps);
            return Inside(new Spot { Path = path, Label = "", Type = value?.GetType(), Value = value, Field = field }, steps.Count == 0).Where(s => s.InList || ShowIfRules.Visible(value, s.Field)).Select(s => Node(session, root, s)).ToList();
        }

        static HubNode Node(GameSession session, Root root, Spot spot) => new HubNode
        {
            Path = spot.Path, Name = spot.Label.StartsWith(" › ", StringComparison.Ordinal) ? spot.Label.Substring(3) : spot.Label, Item = spot.Value, Type = spot.Type, Field = spot.Field, InList = spot.InList,
            Value = spot.Type != null && IsLeaf(spot.Type) ? Leaf(session, root, spot) : null,
            Count = spot.Value is ICollection many ? many.Count : -1,
        };

        // 그 자리의 객체. 없으면 null.
        public static object ItemAt(GameSession session, string path)
        {
            var (root, steps) = Find(session, path, true);
            return root != null && root.Now() is var (there, body) && there && Read(body, steps, out _) is var (still, item) && still ? item : null;
        }

        // 판에 있는 모든 객체의 id.
        public static HashSet<string> Ids(GameSession session)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            Search(session, x => { if (IdOf(x) is string id) ids.Add(id); return false; });
            return ids;
        }

        // 그 객체가 있는 자리. 판에 없는 객체면 null.
        public static string PathOf(GameSession session, object of) => of == null ? null : Search(session, x => ReferenceEquals(x, of));
        // 그 id를 가진 객체의 자리.
        public static string PathById(GameSession session, string id) => string.IsNullOrEmpty(id) ? null : Search(session, x => IdOf(x) == id);

        static string Search(GameSession session, Func<object, bool> match)
        {
            var seen = new HashSet<object>(Same.One);
            var left = Many;
            var next = new Queue<(Spot spot, int depth)>();
            foreach (var key in Keys(session)) next.Enqueue((new Spot { Path = key, Label = "", Value = HubArea.Safe(() => session.Data.Get(key), null) }, 0));
            while (next.Count > 0 && --left > 0)
            {
                var (spot, depth) = next.Dequeue();
                if (spot.Value == null || IsLeaf(spot.Value.GetType())) continue;
                if (match(spot.Value)) return spot.Path;
                if (depth > Deep || !spot.Value.GetType().IsValueType && !seen.Add(spot.Value)) continue;
                foreach (var inside in Inside(spot, depth == 0, false)) next.Enqueue((inside, depth + 1));
            }
            return null;
        }

        // ── 고치기 ────────────────────────────────────────────

        // 목록 · 사전에 더하고 빼기.
        public static void Change(GameSession session, string path, string what, Action<object> change)
        {
            var (root, steps) = Find(session, path, true);
            if (root == null) throw new InvalidOperationException("그 값은 이제 없습니다.");
            root.Edit(what, steps, (value, _) => change(value ?? throw new InvalidOperationException("비어 있어서 바꿀 수 없습니다.")));
        }

        // 목록 · 사전에서 그 자리의 것 하나를 뺀다. name = 기록에 적을 이름.
        public static void Drop(GameSession session, string path, string name)
        {
            var at = path.LastIndexOf('[');
            var step = path.Substring(at + 1, path.Length - at - 2);
            Change(session, path.Substring(0, at), name + " 목록에서 빼기", owner =>
            {
                if (owner is IDictionary map) { map.Remove(map.Keys.Cast<object>().First(k => k.ToString() == step)); return; }
                var list = (IList)owner;
                list.RemoveAt(step[0] == '#' ? list.Cast<object>().ToList().FindIndex(x => IdOf(x) == step.Substring(1)) : int.Parse(step, CultureInfo.InvariantCulture));
            });
        }

        // 데이터 하나를 처음 값으로.
        public static void Reset(GameSession session, string key) => HubSession.Edit(KeyWord(session, key) + " 처음 값으로", _ => HubSession.Authority.Data.ResetKey(key));

        // 판 안의 한 자리.
        sealed class Spot
        {
            public string Path, Label;
            public Type Type;
            public object Value;
            public FieldInfo Field;
            public bool InList;
            public bool Fixed;   // 고칠 수 없는 자리
        }

        static HubValue Leaf(GameSession session, Root root, Spot spot)
        {
            var steps = Steps(spot.Path.Substring(root.Key.Length));
            var outer = steps.Take(Math.Max(0, steps.Count - 1)).ToList();
            (bool there, object value) Now()
            {
                var (there, body) = root.Now();
                return there ? Read(body, steps, out _) : (false, null);
            }
            return new HubValue
            {
                Path = spot.Path, Label = spot.Label.StartsWith(" › ", StringComparison.Ordinal) ? root.Label + spot.Label : spot.Label, Type = spot.Type, Field = spot.Field, InList = spot.InList, Stored = root.Stored, Now = Now,
                Owner = () => steps.Count > 0 && root.Now() is var (there, body) && there ? Read(body, outer, out _).value : null,
                Set = !CanEdit(spot.Type) || spot.Fixed ? (Action<object>)null : v =>
                {
                    var before = Now().value;
                    root.Edit(spot.Label.Split(new[] { " › " }, StringSplitOptions.None).Last() + " 고치기", steps, (_, put) => (put ?? throw new InvalidOperationException("고칠 수 없는 값입니다."))(v));
                    HubEdits.Note(session, spot.Path, before, v);
                },
            };
        }

        // 경로의 걸음: 이름은 ".hp", 목록의 것은 "[#id]"(id가 없으면 차례 "[3]"), 사전은 "[열쇠]".
        static List<string> Steps(string rest)
        {
            var steps = new List<string>();
            for (int at = 0; at < rest.Length;)
            {
                var end = at + 1;
                if (rest[at] == '[') { while (end < rest.Length && !(rest[end] == ']' && (end + 1 == rest.Length || rest[end + 1] == '.' || rest[end + 1] == '['))) end++; end++; }
                else while (end < rest.Length && rest[end] != '.' && rest[end] != '[') end++;
                end = Math.Min(end, rest.Length);
                steps.Add(rest.Substring(at, end - at));
                at = end;
            }
            return steps;
        }

        // 지금 그 자리까지 바로 따라간다(1초에 네 번 불린다 — 이름을 만들거나 옆의 것을 훑지 않는다).
        static (bool there, object value) Read(object value, List<string> steps, out Action<object> put)
        {
            put = null;
            foreach (var step in steps)
            {
                var owner = value;
                if (owner == null) return (false, null);
                if (step[0] == '.')
                {
                    var field = FieldOf(owner.GetType(), step);
                    if (field == null) return (false, null);
                    value = field.GetValue(owner);
                    put = field.IsInitOnly || owner.GetType().IsValueType ? (Action<object>)null : x => field.SetValue(owner, x);
                    continue;
                }
                var name = step.Substring(1, step.Length - 2);
                if (owner is IDictionary map)
                {
                    var at = map.Contains(name) ? name : map.Keys.Cast<object>().FirstOrDefault(k => k.ToString() == name);
                    if (at == null) return (false, null);
                    value = map[at];
                    put = x => map[at] = x;
                }
                else if (owner is IList list)
                {
                    var at = -1;
                    if (name.Length > 1 && name[0] == '#') { for (int i = 0; i < list.Count && at < 0; i++) if (string.CompareOrdinal(IdOf(list[i]), 0, name, 1, int.MaxValue) == 0) at = i; }
                    else if (!int.TryParse(name, out at)) at = -1;
                    if (at < 0 || at >= list.Count) return (false, null);
                    value = list[at];
                    put = x => list[at] = x;
                }
                else return (false, null);
            }
            return (true, value);
        }

        // 걸음의 마지막 칸(목록의 것이면 그 목록의 칸).
        static FieldInfo FieldAt(object body, List<string> steps)
        {
            var last = steps.FindLastIndex(s => s[0] == '.');
            return last < 0 ? null : Read(body, steps.Take(last).ToList(), out _).value is var owner && owner != null ? FieldOf(owner.GetType(), steps[last]) : null;
        }

        static readonly Dictionary<(Type, string), FieldInfo> Fields = new Dictionary<(Type, string), FieldInfo>();
        static FieldInfo FieldOf(Type type, string step)
        {
            if (Fields.TryGetValue((type, step), out var field)) return field;
            var name = step[0] == '.' ? step.Substring(1) : step;
            return Fields[(type, step)] = typeof(Component).IsAssignableFrom(type) ? FieldsOf(type).FirstOrDefault(f => f.Name == name) : type.GetField(name, BindingFlags.Instance | BindingFlags.Public);
        }

        static readonly Dictionary<Type, FieldInfo[]> Shown = new Dictionary<Type, FieldInfo[]>();
        public static FieldInfo[] FieldsOf(Type type)
        {
            if (!Shown.TryGetValue(type, out var fields))
                Shown[type] = fields = typeof(Component).IsAssignableFrom(type) ? Serialized(type) : type.GetFields(BindingFlags.Instance | BindingFlags.Public).Where(f => !f.IsDefined(typeof(NonSerializedAttribute)) && !f.IsDefined(typeof(HideAttribute))).OrderBy(f => f.DeclaringType == type ? 1 : 0).ToArray();
            return fields;
        }

        // 스크립트가 저장하는 칸: public과 [SerializeField]. 이어받은 것부터.
        static FieldInfo[] Serialized(Type type)
        {
            var fields = new List<FieldInfo>();
            for (; type != null && type != typeof(MonoBehaviour); type = type.BaseType)
                fields.InsertRange(0, type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly).Where(f =>
                    !f.IsInitOnly && (f.IsPublic || f.IsDefined(typeof(SerializeField))) && !f.IsDefined(typeof(NonSerializedAttribute)) && !f.IsDefined(typeof(HideInInspector)) && !f.IsDefined(typeof(HideAttribute))));
            return fields.ToArray();
        }

        static IEnumerable<HubValue> Walk(GameSession session, Root root, Spot spot, int depth, HashSet<object> seen)
        {
            if (spot.Type == null) yield break;
            if (IsLeaf(spot.Type) && depth > 0 || IsPlain(spot.Type))
            {
                yield return Leaf(session, root, spot);
                yield break;
            }
            if (spot.Value == null || depth > Deep || !spot.Type.IsValueType && !seen.Add(spot.Value)) yield break;
            foreach (var next in Inside(spot, depth == 0).ToList())
                foreach (var found in Walk(session, root, next, depth + 1, seen)) yield return found;
        }

        // 그 자리의 한 단계 안. top = 뿌리(DB 항목은 그 자신이 Unity 객체라, 뿌리일 때만 안을 본다). named가 거짓이면 이름을 만들지 않는다.
        static IEnumerable<Spot> Inside(Spot spot, bool top, bool named = true)
        {
            var owner = spot.Value;
            if (owner == null || IsPlain(owner.GetType()) || owner is UnityEngine.Object && !top || owner is Delegate || owner is Type) yield break;
            if (owner is IDictionary map)
            {
                foreach (var key in map.Keys.Cast<object>().ToList())
                    yield return new Spot { Path = $"{spot.Path}[{key}]", Label = $"{spot.Label} › {key}", Type = map[key]?.GetType(), Value = map[key], Field = spot.Field, InList = true };
                yield break;
            }
            if (owner is IList list)
            {
                var element = list.GetType().IsGenericType ? list.GetType().GetGenericArguments()[0] : null;
                for (int i = 0; i < list.Count; i++)
                {
                    var item = list[i];
                    var id = IdOf(item);
                    yield return new Spot { Path = id != null ? $"{spot.Path}[#{id}]" : $"{spot.Path}[{i}]", Label = named ? $"{spot.Label} › {NameOf(item) ?? (i + 1).ToString()}" : "", Type = item?.GetType() ?? element, Value = item, Field = spot.Field, InList = true };
                }
                yield break;
            }
            if (owner is IEnumerable) yield break;
            foreach (var field in FieldsOf(owner.GetType()))
            {
                var value = field.GetValue(owner);
                yield return new Spot { Path = $"{spot.Path}.{field.Name}", Label = named ? spot.Label + (Shell(owner) != null ? "" : " › " + WordOf(owner, field)) : "", Type = IsLeaf(field.FieldType) ? field.FieldType : value?.GetType() ?? field.FieldType,
                    Value = value, Field = field, Fixed = field.IsInitOnly || field.Name == "id" || owner.GetType().IsValueType };   // id를 바꾸면 그 객체를 가리키던 것이 모두 끊긴다
            }
        }

        // ── 부르는 말 ─────────────────────────────────────────

        // GBible이 두는 값의 칸.
        static readonly Dictionary<string, string> Inner = new Dictionary<string, string>
        {
            ["id"] = "번호", ["target"] = "가진 쪽", ["source"] = "어디서",
            ["ActiveStatus.status"] = "효과", ["ActiveStatus.stacks"] = "중첩", ["ActiveStatus.remaining"] = "끝나는 때(횟수면 남은 수)", ["ActiveStatus.nextPulse"] = "다음에 도는 때", ["ActiveStatus.pulse"] = "주기",
            ["ActiveStatus.maxStacks"] = "최대 중첩", ["ActiveStatus.by"] = "건 쪽",
            ["Modifier.attribute"] = "바꾸는 칸", ["Modifier.kind"] = "더하기 · 곱하기", ["Modifier.value"] = "얼마나",
            ["ScheduledAction.at"] = "실행할 때(-1이면 이벤트를 기다림)", ["ScheduledAction.eventType"] = "기다리는 이벤트", ["ScheduledAction.remaining"] = "남은 횟수", ["ScheduledAction.action"] = "할 행동",
        };

        static string WordOf(object owner, FieldInfo field) => (owner is ActiveStatus || owner is Modifier || owner is ScheduledAction) && (Inner.TryGetValue(owner.GetType().Name + "." + field.Name, out var word) || Inner.TryGetValue(field.Name, out word)) ? word : Word(field);
        // 이름이 같아도 뜻이 다르면 프로젝트가 "형식.칸"으로 따로 적는다("InventorySlot.item").
        public static string Word(FieldInfo field) => HubProject.Current.Words.TryGetValue(field.DeclaringType?.Name + "." + field.Name, out var own) ? own : Word(field.Name, field.GetCustomAttribute<FieldLabelAttribute>()?.Text ?? field.Name);

        // [FieldLabel] → 프로젝트의 낱말 → 코드 이름. 코드 이름은 경로에 남아 있어 그것으로도 찾는다.
        public static string Word(string code, string label) => label != code ? label : HubProject.Current.Words.TryGetValue(code, out var word) ? word : code;

        // "hero:0" → "영웅 1": 플레이어마다 따로 있는 값은 번호를 붙인다.
        // 플레이어마다 따로 있는 데이터("hero:0")는 둘 이상일 때만 번호를 붙인다.
        static string KeyWord(GameSession session, string key)
        {
            if (Kept.TryGetValue(key, out var kept)) return kept;
            var label = HubArea.Safe(() => session.Data.LabelOf(key), key);
            var at = key.LastIndexOf(':');
            if (at < 0 || !int.TryParse(key.Substring(at + 1), out var number)) return Word(key, label);
            if (!HubProject.Current.Words.TryGetValue(key.Substring(0, at), out var word)) return label;
            return session.Data.Keys.Count(k => k.StartsWith(key.Substring(0, at + 1), StringComparison.Ordinal)) > 1 ? word + " " + number : word;
        }

        // 트리거 · 조건 · 결과 · 효과 · 대상은 문장으로 읽는다("출혈 걸기"). 그 밖의 것이면 null.
        public static string Sentence(object item)
        {
            var names = EditorDatabase.Instance;
            var text = HubArea.Safe(() => item switch
            {
                Trigger t => t.Natural(names), Condition c => c.Natural(names), Outcome o => o.Natural(names), Effect e => e.Describe(), TargetSelector s => s.Describe(), _ => null,
            }, null);
            // 문장에 든 항목의 번호와 정해진 값은 이름으로. " › "는 경로를 나누는 글자라 바꾼다.
            return text == null ? null : System.Text.RegularExpressions.Regex.Replace(text, "[A-Za-z][A-Za-z0-9_]*", m => HubSources.Entry(m.Value) != null ? HubSources.NameOf(m.Value) : HubSources.WordOf(m.Value)).Replace(" › ", " · ");
        }

        // 펼치지 않았을 때의 한 줄: 문장 → 든 것의 이름 → 앞의 값 몇 개.
        public static string Brief(object item, FieldInfo field = null, int most = 3)
        {
            if (item == null) return "없음";
            if (IsPlain(item.GetType()) || item is UnityEngine.Object asset && !(asset is GameData || asset is MonoBehaviour)) return Show(item, field);
            if (Sentence(item) is string sentence) return sentence;
            if (item is IDictionary map) return map.Count == 0 ? "없음" : map.Count + "개";
            if (item is IList list)
            {
                if (list.Count == 0) return "없음";
                var names = list.Cast<object>().Take(8).Select(x => x is string || x != null && IsNumber(x.GetType()) ? Show(x, field) : NameOf(x)).ToList();
                return names.Contains(null) ? list.Count + "개" : string.Join(", ", names);
            }
            // 이름이 된 칸과 비어 있거나 0인 값은 빼고.
            var first = item is GameData ? null : TitleOf(item, 0);
            return string.Join(" · ", FieldsOf(item.GetType()).Where(f => (IsNumber(f.FieldType) || f.FieldType.IsEnum || f.FieldType == typeof(bool) || HubSources.Picks(f) && f.FieldType == typeof(string)) && ShowIfRules.Visible(item, f))
                .Select(f => (f, value: f.GetValue(item))).Where(v => v.value is Enum || v.value is true || v.value is string s && s.Length > 0 && HubSources.NameOf(s) != first || IsNumber(v.f.FieldType) && Convert.ToDouble(v.value, CultureInfo.InvariantCulture) != 0)
                .Take(most).Select(v => v.value is bool ? Word(v.f) : v.value is string ? Show(v.value, v.f) : Word(v.f) + " " + Show(v.value, v.f)));
        }

        // 목록 안의 것을 부르는 이름: 원본의 이름과 id. 둘 다 없으면 name 칸.
        static string NameOf(object item)
        {
            if (item == null || IsLeaf(item.GetType())) return null;
            if (item is ActiveStatus status) return $"{HubStatuses.NameOf(status)}({status.target})";
            if (item is Modifier modifier) return $"{Word(modifier.attribute, modifier.attribute)}({modifier.target})";
            if (item is ScheduledAction scheduled) return scheduled.action?.Describe() ?? scheduled.id;
            if (Sentence(item) is string sentence) return sentence;
            var id = IdOf(item);
            var title = TitleOf(item);
            return title.Length == 0 ? id ?? TextOf(item, "name") : id == null ? title : title + " " + id;
        }

        // 원본의 이름: DB 항목을 가리키는 첫 칸("큰 더미"). 없으면 안에 든 것의 이름까지 본다.
        public static string TitleOf(object item, int depth = 1)
        {
            if (item == null || IsLeaf(item.GetType()) || item is IEnumerable) return "";
            foreach (var field in FieldsOf(item.GetType()))
                if (field.FieldType == typeof(string) && HubSources.Refers(field) && field.GetValue(item) is string id && id.Length > 0) return HubSources.NameOf(id);
            if (depth > 0)
                foreach (var field in FieldsOf(item.GetType()))
                    if (!IsLeaf(field.FieldType) && !typeof(IEnumerable).IsAssignableFrom(field.FieldType) && TitleOf(field.GetValue(item), depth - 1) is var inside && inside.Length > 0) return inside;
            return "";
        }

        // 목록이 밀려도 그 객체를 다시 찾는 표.
        public static string IdOf(object item) => item == null || IsLeaf(item.GetType()) ? null : TextOf(item, "id");
        static string TextOf(object item, string field) => FieldOf(item.GetType(), field)?.GetValue(item) is string text && text.Length > 0 && text.IndexOf(']') < 0 ? text : null;

        sealed class Same : IEqualityComparer<object>
        {
            public static readonly Same One = new Same();
            bool IEqualityComparer<object>.Equals(object a, object b) => ReferenceEquals(a, b);
            int IEqualityComparer<object>.GetHashCode(object o) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o);
        }
    }
}
