// 통합 모니터 › 상세 창: 객체 하나(또는 DB 항목 하나)의 속성을 따로 뜨는 작은 창에 보인다. 무엇을 보이나는 HubSheet.cs.
//   '지금' 칸에서 누르면 한 창이 그 객체로 바뀐다. 고정해 두면 그 창은 남고 다음 것은 새 창으로 뜬다
//   창 안에서 이어진 것(↗)을 누르면 옆에 새 창이 뜬다
//   DB 항목과 프리팹도 같은 창이다. 고치면 저장된다
//   Esc = 닫기
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using GBible.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace GBible.EditorTools
{
    // 상세 창이 보이는 것 하나. 열쇠만 기억하고 객체는 볼 때마다 다시 찾는다(판이 새것으로 바뀌어도, 코드를 다시 읽어도 이어진다).
    //   "run.mobs[#mob3]"  판의 객체      "@bigDummy"   DB 항목
    //   "%guid"            프리팹          "!DB"          DB의 검증 오류와 경고
    //   "one:런"           하나뿐인 것     "list:도전과제\nid"   판의 데이터에 없는 목록의 것
    sealed class HubSubject
    {
        public const string One = "one:", Listed = "list:", Checks = "!DB";

        public readonly string Key;
        public object Item;
        public string Path;          // 값을 고치는 자리. 판에도 DB에도 없으면 null
        public string Title = "", Kind = "";
        public HubSheet Sheet;
        public GameData Entry;       // DB 항목이면 그것
        public GameObject Prefab;    // 프리팹이면 그것(DB의 프리팹 항목이면 그 프리팹)
        public Action Again;         // 창을 다시 그리게 한다
        double _next;

        public HubSubject(string key) => Key = key;
        public bool Stored => Saved(Key);
        public static bool Saved(string key) => key.Length > 0 && (key[0] == '@' || key[0] == '%' || key == Checks);   // 판이 아니라 파일에 있는 것

        public static string KeyOf(object item)
        {
            if (item is GameData entry) return "@" + entry.Id;
            if (item is HubPrefab listed) return "%" + listed.Guid;
            if (item is GameObject prefab) return HubPrefabs.KeyOf(prefab);
            if (item is string id) return id.Length == 0 ? null : HubSources.Entry(id) != null ? "@" + id : HubValues.PathById(HubSession.View, id);
            return item == null ? null : HubValues.PathOf(HubSession.View, item);
        }

        // 다시 찾는다. 다른 갈래의 것이 되었으면(처음 · 사라짐 · 다시 나타남) 참 — 창을 새로 그린다.
        public bool Look()
        {
            var was = Item;
            var at = Path;
            Item = HubArea.Safe(Find, null);
            if (Item == null) { Path = null; return was != null; }
            if (Key == Checks) return !ReferenceEquals(Item, was);
            if (Item.GetType() == was?.GetType() && at == Path) { Name(); return false; }
            if (Stored) Sheet = Prefab == null && Entry != null ? HubDb.Known.SheetOf(Entry) : null;
            else if (!Key.StartsWith(One, StringComparison.Ordinal)) Sheet = HubBoard.Known.SheetOf(Item.GetType()) ?? HubSheet.Auto(Item.GetType());
            Name();
            return true;
        }

        void Name()
        {
            if (Stored || Key.StartsWith(One, StringComparison.Ordinal)) return;
            Title = HubArea.Safe(() => Sheet.Name(Item), "—");
            Kind = Sheet.Kind;
        }

        object Find()
        {
            if (Key == Checks)
            {
                Title = "DB " + HubChecks.Brief(HubChecks.All);
                return HubChecks.All.Count > 0 ? HubChecks.All : null;
            }
            if (Key[0] == '%')
            {
                Prefab = HubPrefabs.Find(Key.Substring(1));
                if (Prefab == null) return null;
                Path = Key;
                Title = HubPrefabs.All.Find(p => p.Guid == Key.Substring(1))?.Name ?? Prefab.name;
                Kind = "프리팹";
                return Prefab;
            }
            if (Stored)
            {
                Entry = HubSources.Entry(Key.Substring(1));
                if (Entry == null) return null;
                Path = Key + ":";
                Title = HubSources.NameOf(Entry);
                Kind = HubDb.Known.KindOf(Entry)?.Name ?? HubSources.KindOf(Entry);
                Prefab = (Entry as PrefabData)?.prefab;
                return HubSources.Body(Entry);
            }
            var session = HubSession.View;
            if (session == null) return null;
            if (Key.StartsWith(One, StringComparison.Ordinal))
            {
                var one = HubBoard.Known.Ones.FirstOrDefault(o => o.Name == Key.Substring(One.Length));
                var item = one?.Of();
                if (item == null) return null;
                Title = one.Name;
                Sheet = one.Sheet ?? HubBoard.Known.SheetOf(item.GetType()) ?? HubSheet.Auto(item.GetType());
                if (!ReferenceEquals(item, Item)) Path = item is GameData home ? "@" + home.Id + ":" : HubValues.PathOf(session, item);
                return item;
            }
            if (Key.StartsWith(Listed, StringComparison.Ordinal))
            {
                var parts = Key.Substring(Listed.Length).Split('\n');
                return HubBoard.Known.Areas.Where(a => a.Title == parts[0]).SelectMany(a => a.Lists).Select(l => l.Find(parts[1])).FirstOrDefault(x => x != null);
            }
            // 다른 목록으로 옮겨 갔으면(바닥 → 가방) id로 다시 찾는다. 모두 훑는 일이라 1초에 한 번만.
            if (HubValues.ItemAt(session, Path ?? Key) is object found) { Path ??= Key; return found; }
            if (EditorApplication.timeSinceStartup < _next) return null;
            _next = EditorApplication.timeSinceStartup + 1;
            var last = Key.LastIndexOf("[#", StringComparison.Ordinal);
            var end = last < 0 ? -1 : Key.IndexOf(']', last);
            if (end != Key.Length - 1) return null;
            Path = HubValues.PathById(session, Key.Substring(last + 2, end - last - 2));
            return Path == null ? null : HubValues.ItemAt(session, Path);
        }

        // ── 개발자가 고친 '먼저 보임' ─────────────────────────
        // 갈래마다 기억한다: "+Mob.armor" = 먼저 보이게 함, "-Mob.mind" = 먼저 보임에서 뺌.

        const string Firsts = "First";
        string Sign(string field) => (Item?.GetType().Name ?? "") + "." + field;
        static string[] Changed => HubStore.List(Firsts, Array.Empty<string>());
        public bool Raised(string field) => Array.IndexOf(Changed, "+" + Sign(field)) >= 0;
        public bool Lowered(string field) => Array.IndexOf(Changed, "-" + Sign(field)) >= 0;
        public IEnumerable<string> AllRaised() => Changed.Where(c => c.StartsWith("+" + Sign(""), StringComparison.Ordinal)).Select(c => c.Substring(1 + Sign("").Length));

        // 그 칸을 먼저 보이게 하거나 빼는 단추.
        public (string name, Action run)? First(string field)
        {
            if (Sheet == null || Again == null) return null;
            var written = Sheet.Top.Parts.Any(p => p.Field == field);
            var first = written ? !Lowered(field) : Raised(field);
            return (first ? "먼저 보임에서 빼기" : "먼저 보이기", () =>
            {
                var rest = Changed.Where(c => c.Substring(1) != Sign(field)).ToList();
                if (first && written) rest.Add("-" + Sign(field));
                if (!first && !written) rest.Add("+" + Sign(field));
                HubStore.Save(Firsts, rest.ToArray());
                Again();
            });
        }
    }

    // 상세 창의 안. 맨 왼쪽 = 늘 보이는 것(먼저 보임 → 시킬 일), 나머지 = 상세 정보(묶음 → 목록 → 저절로 접히는 것).
    // 상세 정보만 스크롤한다. 묶음의 이름은 전체 너비로, 안의 줄은 좌우 두 줄로 놓는다(HubRows).
    // 창이 좁으면 늘 보이는 것이 위, 상세 정보가 아래로 이어지고 함께 스크롤한다.
    sealed class HubSheetView : VisualElement
    {
        const int MostActs = 8;
        const float Slim = 348, Pair = 560, Wide = 820, Split = 600, Again = 1;   // 한 줄 · 상세 정보만 두 줄 · 세 줄의 너비, 이보다 좁으면 위아래로. 접힌 목록을 다시 훑는 사이(초)
        readonly List<Action> _ticks = new List<Action>();
        readonly VisualElement _main = HubUi.Box("hub-sheet__main"), _more = HubUi.Box("hub-sheet__more");
        readonly ScrollView _side = new ScrollView(ScrollViewMode.Vertical), _body = new ScrollView(ScrollViewMode.Vertical);
        bool? _apart;
        public Action Sized;

        public HubSheetView(IHubHost host, HubSubject s)
        {
            AddToClassList("hub-sheet__view");
            _side.AddToClassList("hub-sheet__scroll");
            _side.AddToClassList("hub-sheet__scroll--main");
            _body.AddToClassList("hub-sheet__scroll");
            Make(host, s);
            Add(_side);
            Add(_body);
            _body.Add(_more);
            _main.EnableInClassList("hub-sheet__main--only", !More);
            Arrange(Width);
            RegisterCallback<GeometryChangedEvent>(e => Arrange(e.newRect.width));
            foreach (var part in new[] { _main, _more }) part.RegisterCallback<GeometryChangedEvent>(_ => Sized?.Invoke());
        }

        bool Main => _main.childCount > 0;
        bool More => _more.childCount > 0;

        // 다 보이는 데 드는 크기.
        public float Width => Main && More ? Wide : Main ? Slim : Pair;
        public float Height => _apart == true ? Mathf.Max(_main.layout.height, _more.layout.height) : (Main ? _main.layout.height : 0) + (More ? _more.layout.height : 0);

        // 상세 정보를 어디까지 내려 보았나. 창을 다시 그려도 그 자리에 있게 한다.
        public float At
        {
            get => _body.scrollOffset.y;
            set { if (value > 0) _more.RegisterCallbackOnce<GeometryChangedEvent>(_ => _body.schedule.Execute(() => _body.scrollOffset = new Vector2(0, value))); }
        }

        void Arrange(float wide)
        {
            var apart = Main && More && wide >= Split;
            if (_apart == apart) return;
            _apart = apart;
            if (apart) _side.Add(_main); else _body.Insert(0, _main);
            _side.Show(apart);
            _main.Show(Main);
            _more.Show(More);
            EnableInClassList("hub-sheet__view--apart", apart);
        }

        void Make(IHubHost host, HubSubject s)
        {
            var sheet = s.Sheet;
            if (s.Item is IReadOnlyList<DbIssue> issues) { Checks(host, issues); return; }
            if (s.Entry != null)
            {
                var notes = new HubCheckNotes(s.Entry.Id);
                Put(new HubPiece { View = notes, Line = notes, Tick = notes.Tick });
            }
            if (s.Prefab != null) { Prefab(host, s); return; }
            var type = s.Item.GetType();
            var claims = new HashSet<string>(sheet.Claims);
            foreach (var part in sheet.Top.Parts)
                if (part.Field != null && s.Lowered(part.Field)) claims.Remove(part.Field); else Put(part.Make(host, s));
            foreach (var field in s.AllRaised().Where(f => HubSheet.FieldOf(s.Item, f) != null)) { claims.Add(field); Put(HubSheet.Row(field).Make(host, s)); }
            if (s.Stored) _main.Add(HubUi.Text("고치면 DB에 저장됩니다.", "hub-dim hub-sheet__note")); else Acts(host, s);

            var open = true;
            foreach (var group in sheet.Groups)
            {
                var parts = group.Parts.Where(p => p.Field == null || !s.Raised(p.Field)).ToList();
                if (parts.Count == 0) continue;
                var ticks = new List<Action>();
                var rows = new HubRows(true);
                var fold = Fold(s, group.Name, open, () => string.Join(" · ", parts.Take(3).Select(p => HubArea.Safe(() => p.Tell(s.Item), "—"))), () => { foreach (var tick in ticks) tick(); rows.Lay(); });
                var pieces = parts.Select(p => p.Make(host, s)).ToList();
                ticks.AddRange(pieces.Select(p => p.Tick));
                rows.Set(pieces.Select(p => p.View));
                fold.Body.Add(rows);
                open = false;
            }
            foreach (var section in sheet.Sections)
            {
                var (view, tick) = section.Make(host, s);
                Fold(s, section.Name, open && s.Stored, () => section.Brief(s.Item), tick).Body.Add(view);
                if (s.Stored) open = false;
            }
            if (s.Stored) Inside(host, s, claims, type, open); else Rest(host, s, claims, type);
        }

        public void Tick() { foreach (var tick in _ticks) tick(); }

        void Put(HubPiece piece)
        {
            _main.Add(piece.View);
            _ticks.Add(piece.Tick);
        }

        // some = 보일 것이 있나(1초에 한 번 본다). 없으면 단원째 숨는다.
        HubFold Fold(HubSubject s, string name, bool open, Func<string> brief, Action tick, Func<bool> some = null)
        {
            var fold = new HubFold((s.Kind.Length > 0 ? s.Kind : s.Title) + "/" + name, name, open, brief, tick);
            _more.Add(fold);
            if (some == null) { _ticks.Add(fold.Tick); return fold; }
            var next = 0.0;
            _ticks.Add(() =>
            {
                if (EditorApplication.timeSinceStartup >= next) { next = EditorApplication.timeSinceStartup + Again; fold.Show(HubArea.Safe(some, false)); }
                if (fold.style.display != DisplayStyle.None) fold.Tick();
            });
            return fold;
        }

        // 적지 않은 칸. 한 데이터를 여러 창으로 나눠 적었으면 먼저 적은 창에만 나온다.
        void Rest(IHubHost host, HubSubject s, HashSet<string> claims, Type type)
        {
            if (s.Path == null) return;
            if (s.Key.StartsWith(HubSubject.One, StringComparison.Ordinal))
            {
                var same = HubBoard.Known.Ones.Where(o => o.Type == type).ToList();
                if (same.Count > 0 && HubSubject.One + same[0].Name != s.Key) return;
                foreach (var one in same.Where(o => o.Sheet != null)) claims.UnionWith(one.Sheet.Claims);
            }
            bool Free(HubNode n) => !claims.Contains(Inner(s, n));
            var left = (HubValues.Under(HubSession.View, s.Path) ?? new List<HubNode>()).Where(n => n.Field != null && Free(n)).ToList();
            void Part(string name, Func<HubNode, bool> pick)
            {
                var names = left.Where(pick).Select(n => n.Field.Name).ToHashSet();
                if (names.Count == 0) return;
                var tree = new HubTree(host, () => HubValues.Under(HubSession.View, s.Path)?.Where(n => names.Contains(n.Field.Name)).ToList(), true) { Front = n => First(s, n), Pick = Free };
                Fold(s, name, false, () => names.Count + "개", () => tree.Tick()).Body.Add(tree);
            }
            bool Points(HubNode n) => n.Value != null && n.Field.Name != "id" && HubLinks.Points(n.Field, n.Item);
            Part("딸린 것", n => n.Value == null);
            Part("가리키는 것", Points);
            Part("안에서 쓰는 값", n => n.Value != null && !Points(n));
        }

        // 그 칸이 이 객체의 어디인가("stats.maxHp").
        static string Inner(HubSubject s, HubNode n) => n.Path.Length > s.Path.Length ? n.Path.Substring(s.Path.Length + 1) : "";
        static (string name, Action run)? First(HubSubject s, HubNode n) => n.InList || Inner(s, n) is var at && at.Contains('[') ? null : s.First(at);

        // DB 항목에서 적지 않은 칸. 코드의 [Header]가 있으면 그 제목으로 묶고, 없으면 안에 값이 여럿인 것과 목록이 저마다 한 단원이다. 태그와 바로 가진 나머지 값은 끝에.
        void Inside(IHubHost host, HubSubject s, HashSet<string> claims, Type type, bool open)
        {
            const string Plain = "그 밖의 값";
            bool Free(HubNode n) => !claims.Contains(Inner(s, n));
            var titles = new List<(int at, string title)>();
            var under = new Dictionary<string, HashSet<string>>();
            string head = null;
            foreach (var field in HubValues.FieldsOf(type))
            {
                if (field.GetCustomAttribute<HeaderAttribute>() is HeaderAttribute header) head = Regex.Replace(header.header, @"\s*\(.*$", "");
                if (claims.Contains(field.Name)) continue;
                var alone = head == null && !HubValues.CanEdit(field.FieldType) && !typeof(UnityEngine.Object).IsAssignableFrom(field.FieldType);
                var title = head ?? (alone ? HubValues.Word(field) : Plain);
                if (!under.TryGetValue(title, out var names)) { under[title] = names = new HashSet<string>(); titles.Add((title == Plain ? 2 : alone && Keywords.GroupOf(field) != null ? 1 : 0, title)); }
                names.Add(field.Name);
            }
            foreach (var (_, title) in titles.OrderBy(t => t.at))
            {
                var names = under[title];
                List<HubNode> Read() => HubValues.Under(HubSession.View, s.Path)?.Where(n => names.Contains(n.Field.Name) && Free(n)).ToList() ?? new List<HubNode>();
                // 비어 있는 기능(장비가 아닌 아이템의 장비)과 다른 자리에 다 나온 것은 단원째 숨는다.
                bool Some(HubNode n) => n.Value != null || n.Item != null && (n.Count >= 0 || HubValues.Under(HubSession.View, n.Path)?.Any(Free) == true);
                // 앞에 이미 나온 칸은 접힌 한 줄에서도 되풀이하지 않는다.
                string Say(HubNode n) => claims.Any(c => c.StartsWith(n.Field.Name + ".", StringComparison.Ordinal))
                    ? string.Join(" · ", HubValues.Under(HubSession.View, n.Path).Where(x => Free(x) && x.Item != null && x.Count != 0).Take(3).Select(x => x.Value != null ? x.Name + " " + HubValues.Show(x.Item, x.Field) : x.Count > 0 ? $"{x.Name} {x.Count}개" : x.Name))
                    : HubValues.Brief(n.Item, n.Field);
                var tree = new HubTree(host, () => Read().Where(Some).ToList(), true) { Front = n => First(s, n), Pick = Free };
                Action inside = null;
                HubFold fold = null;
                var one = names.Count == 1 && title != Plain;
                fold = Fold(s, title, open, () => string.Join(" · ", Read().Where(Some).OrderBy(n => n.Item is null or false or "" || n.Item is UnityEngine.Object gone && gone == null).Take(3).Select(n => one ? Say(n) : n.Value != null ? n.Name + " " + HubValues.Show(n.Item, n.Field) : n.Name)), () =>
                {
                    if (!one) { tree.Tick(); return; }
                    // 한 단원에 하나뿐이면 그 안을 바로 보인다.
                    if (inside == null && Read().FirstOrDefault(Some) is HubNode only) { if (only.Value == null) inside = tree.Inside(fold.Body, only); else { fold.Body.Add(tree); inside = () => tree.Tick(); } }
                    inside?.Invoke();
                }, () => Read().Any(Some));
                if (!one) fold.Body.Add(tree);
                open = false;
            }
        }

        // DB의 검증 결과: 빌드를 막는 오류 → 알려 두는 경고.
        void Checks(IHubHost host, IReadOnlyList<DbIssue> issues)
        {
            var later = HubUi.Text("게임을 끄면 다시 검사합니다.", "hub-dim hub-sheet__note");
            _more.Add(later);
            _ticks.Add(() => later.Show(DbStatusReport.Waiting));
            var open = true;
            foreach (var error in new[] { true, false })
            {
                var some = issues.Where(i => i.error == error).ToList();
                if (some.Count == 0) continue;
                var fold = new HubFold("DB 검증/" + (error ? "오류" : "경고"), HubChecks.Brief(some), open, null, null);
                fold.Body.Add(new HubCheckList(host, error ? "모두 고칠 때까지 빌드가 막힙니다." : "빌드는 됩니다. 일부러 비워 둔 것이면 그대로 두어도 됩니다.", some));
                _more.Add(fold);
                _ticks.Add(fold.Tick);
                open = false;
            }
        }

        // 프리팹: 무엇으로 이루어졌나 → 그것을 쓰는 항목 → 스크립트마다 한 단원.
        void Prefab(IHubHost host, HubSubject s)
        {
            Put(HubPiece.Fact(host, "오브젝트", () => s.Prefab.GetComponentsInChildren<Transform>(true).Length + "개", null));
            Put(HubPiece.Fact(host, "컴포넌트", () => HubPrefabs.Others(s.Prefab), null));
            var parts = HubPrefabs.Parts(s.Prefab);
            if (parts.Count > 0) _main.Add(HubUi.Text("고치면 프리팹에 저장됩니다.", "hub-dim hub-sheet__note"));
            var open = true;
            foreach (var (name, path) in parts)
            {
                var tree = new HubTree(host, () => HubValues.Under(HubSession.View, path), true);
                Fold(s, name, open, () => HubValues.Brief(HubValues.ItemAt(null, path)), () => tree.Tick()).Body.Add(tree);
                open = false;
            }
            var guid = HubPrefabs.KeyOf(s.Prefab)?.Substring(1) ?? "";
            if (HubPrefabs.UsersOf(guid).Count == 0) return;
            var users = new HubObjects<GameData>(host, "", () => HubPrefabs.UsersOf(guid), e => HubDb.Known.KindOf(e)?.Name ?? "", 8, HubSources.NameOf, two: true, each: true);
            Fold(s, "이 프리팹을 쓰는 항목", open, () => string.Join(", ", HubPrefabs.UsersOf(guid).Select(HubSources.NameOf)), users.Tick).Body.Add(users);
        }

        void Acts(IHubHost host, HubSubject s)
        {
            if (s.Sheet.Acts.Count == 0) return;
            var acts = s.Sheet.Acts.Select(act =>
            {
                void Run(string[] values) => HubSession.Edit($"{act.Name}: {s.Title}", game => act.Run(game, s.Item ?? throw new InvalidOperationException("그 객체는 이제 없습니다."), values));
                return (act, command: new HubCommand { Group = "객체", Name = act.Name, Inputs = act.Inputs, Run = act.Inputs == null ? () => Run(null) : (Action)null, RunWith = Run });
            }).ToList();
            var view = new HubButtons(host, () => acts.Where(a => a.act.When == null || HubArea.Safe(() => a.act.When(s.Item), false)).Select(a => a.command)) { Most = MostActs, Each = "hub-act" };
            view.AddToClassList("hub-sheet__acts");
            _main.Add(view);
            _ticks.Add(view.Tick);
        }

        // 대화에 붙일 글.
        public static string Describe(HubSubject s)
        {
            var b = new StringBuilder($"{s.Kind} {s.Title}".Trim()).Append('\n').Append(s.Path ?? s.Key.Replace('\n', ' ')).Append('\n');
            if (s.Entry != null) foreach (var issue in HubChecks.Of(s.Entry.Id)) b.Append(issue.error ? "DB 오류: " : "DB 경고: ").Append(issue.message).Append('\n');
            if (s.Sheet == null) return b.ToString();
            foreach (var group in s.Sheet.Groups.Prepend(s.Sheet.Top))
                if (group.Parts.Count > 0) b.Append(group.Name.Length > 0 ? group.Name + ": " : "").Append(string.Join(" · ", group.Parts.Select(p => HubArea.Safe(() => p.Tell(s.Item), "—")))).Append('\n');
            foreach (var section in s.Sheet.Sections) b.Append(section.Name).Append(": ").Append(HubArea.Safe(() => section.Brief(s.Item), "—")).Append('\n');
            return b.ToString();
        }
    }

#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed class HubSheetWindow : EditorWindow, IHubHost
    {
        const float Slim = 348, Tall = 760, Least = 130, Gap = 10;   // 처음 너비, 가장 큰 높이

        [SerializeField] string _key = "";
        [SerializeField] bool _main;       // '지금' 칸에서 연 창 — 고정하지 않았으면 다음 것으로 바뀐다
        [SerializeField] bool _pinned;
        [SerializeField] bool _sized;      // 개발자가 크기를 바꿨다 — 더는 맞추지 않는다
        [SerializeField] float _fit, _fitWide;
        [SerializeField] string _name = "";   // 게임이 꺼져 있어도 무엇의 창이었는지 보인다
        string _linked;

        static readonly List<HubSheetWindow> Opened = new List<HubSheetWindow>();
        HubSubject _subject;
        HubSheetView _view;
        VisualElement _root, _head, _links, _content;
        Label _title, _kind, _gone;
        Button _pin, _closeAll;
        HubTold _told;

        // 고정하지 않은, '지금' 칸에서 연 창.
        internal static HubSheetWindow Loose => Opened.FirstOrDefault(w => w._main && !w._pinned);
        internal static bool Shows(string key) => Opened.Any(w => w._key == key);
        internal static bool Shows(object item) => item is GameData or HubPrefab ? Shows(HubSubject.KeyOf(item)) : item is string id ? Shows("@" + id) : Opened.Any(w => ReferenceEquals(w._subject?.Item, item));

        // by = 누른 창, from = 누른 자리. main = '지금' 칸에서 눌렀다.
        internal static void Open(EditorWindow by, string key, VisualElement from, bool main)
        {
            var there = Opened.FirstOrDefault(w => w._key == key);
            if (there != null) { there.Focus(); return; }
            var subject = new HubSubject(key);
            subject.Look();
            if (subject.Item == null) { (by as IHubHost)?.Tell("그것은 지금 없습니다.", true); return; }
            if (main && Loose is HubSheetWindow loose) { loose.Turn(key); loose.Focus(); return; }
            var window = CreateInstance<HubSheetWindow>();
            window._key = key;
            window._main = main;
            window.titleContent = new GUIContent(subject.Title);
            window.minSize = new Vector2(280, Least);
            var wide = new HubSheetView(window, subject).Width;
            var at = Place(by, from, wide);
            window.position = at;
            window.ShowUtility();
            window.position = at;
        }

        // 누른 줄의 왼쪽에, 자리가 없으면 오른쪽에. 이미 뜬 창과 똑같은 자리면 조금 내린다.
        static Rect Place(EditorWindow by, VisualElement from, float wide)
        {
            var desk = EditorGUIUtility.GetMainWindowPosition();
            var host = by != null ? by.position : desk;
            var bounds = Rect.MinMaxRect(Mathf.Min(desk.xMin, host.xMin), Mathf.Min(desk.yMin, host.yMin), Mathf.Max(desk.xMax, host.xMax), Mathf.Max(desk.yMax, host.yMax));
            var row = new Rect(host.x, host.y + 60, host.width, 30);
            if (from?.panel != null)
            {
                var root = by.rootVisualElement.worldBound;
                row = new Rect(host.x + from.worldBound.x - root.x, host.y + from.worldBound.y - root.y, from.worldBound.width, from.worldBound.height);
            }
            if (by is HubSheetWindow) row = new Rect(host.x, row.y, host.width, row.height);
            var x = row.xMin - wide - Gap - 8;
            // 왼쪽이 모자라면 오른쪽에. 양쪽 다 모자라면 누른 줄을 덜 가리는 쪽에.
            if (x < bounds.xMin && (row.xMax + Gap + wide <= bounds.xMax || row.xMax - bounds.xMax < bounds.xMin - row.xMin)) x = row.xMax + Gap;
            x = Mathf.Clamp(x, bounds.xMin, Mathf.Max(bounds.xMin, bounds.xMax - wide));
            var y = Mathf.Clamp(row.y - 30, bounds.yMin, Mathf.Max(bounds.yMin, bounds.yMax - 320));
            while (Opened.Any(w => Mathf.Abs(w.position.x - x) < 8 && Mathf.Abs(w.position.y - y) < 8)) y += 28;
            return new Rect(x, y, wide, 320);
        }

        void OnEnable()
        {
            Opened.Add(this);
            EditorApplication.playModeStateChanged += OnPlayMode;
        }

        void OnDisable()
        {
            Opened.Remove(this);
            EditorApplication.playModeStateChanged -= OnPlayMode;
            HubScene.Point(null);
        }

        // 판의 객체를 보던 창은 게임을 끄면 닫힌다. 고정한 창은 남아서 다시 켜면 이어 보인다.
        void OnPlayMode(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredEditMode && !_pinned && _key.Length > 0 && !HubSubject.Saved(_key)) Close();
        }

        void CreateGUI()
        {
            if (_key.Length == 0) { EditorApplication.delayCall += Close; return; }   // Unity를 다시 켜서 빈 채로 되살아난 창
            rootVisualElement.Clear();
            _linked = null;
            _root = HubUi.Box("hub hub-sheet");
            HubWindow.Dress(_root);
            rootVisualElement.Add(_root);
            _title = HubUi.Text("", "hub-sheet__title hub-one");
            _title.name = "hub-sheet-title";
            _kind = HubUi.Text("", "hub-dim hub-sheet__kind");
            _pin = HubUi.Button("", () => { _pinned = !_pinned; Pinned(); }, "hub-button--quiet", "고정하면 다른 것을 눌러도 이 창이 남습니다.");
            _pin.name = "hub-sheet-pin";
            _closeAll = HubUi.Button("모두 닫기", () => { foreach (var w in Opened.ToList()) w.Close(); }, "hub-button--quiet", "열린 상세 창을 모두 닫습니다.");
            _links = HubUi.Box("hub-sheet__links");
            _head = HubUi.Box("hub-sheet__head", HubUi.Box("hub-line", _title, _kind, HubUi.Box("hub-grow"), _closeAll, _pin), _links);
            _head.RegisterCallback<PointerEnterEvent>(_ => HubScene.Point(HubValues.IdOf(_subject?.Item)));
            _head.RegisterCallback<PointerLeaveEvent>(_ => HubScene.Point(null));
            _gone = HubUi.Text("", "hub-dim hub-sheet__note");
            _content = HubUi.Box("hub-sheet__content");
            _told = new HubTold();
            _root.Add(_head);
            _root.Add(_gone);
            _root.Add(_content);
            _root.Add(_told);
            _root.focusable = true;
            _root.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode == KeyCode.Escape) { e.StopPropagation(); Close(); } });
            Turn(_key);
            _root.schedule.Execute(() => { if (HubScreen.Visible()) Tick(); }).Every(250);
            _root.schedule.Execute(() => { if (_root.focusController?.focusedElement == null) _root.Focus(); });
        }

        // 다른 것을 보인다.
        void Turn(string key)
        {
            _key = key;
            _subject = new HubSubject(key) { Again = Draw };
            if (_root == null) return;
            _view = null;
            _subject.Look();
            Draw();
            Tick();
        }

        void Draw()
        {
            var at = _view?.At ?? 0;
            _content.Clear();
            _view = null;
            if (_subject.Item == null) return;
            _content.Add(_view = new HubSheetView(this, _subject) { At = at, Sized = () => _root.schedule.Execute(Fit) });   // 배치하는 도중에 창을 바꾸면 자리가 처음으로 돌아간다
            _view.Tick();
        }

        // 이름 아래의 링크. 같은 자리의 객체가 새것으로 바뀌면 원본도 바뀌므로 달라졌을 때 다시 만든다.
        void Links()
        {
            var source = _subject.Stored || _key.StartsWith(HubSubject.One, StringComparison.Ordinal) ? null : HubSources.SourceOf(_subject.Item);   // 하나뿐인 것(런 · 맵)은 따온 항목이 없다
            var id = HubValues.IdOf(_subject.Item);
            var seen = id != null && GameView.Find(id) != null;
            var now = _subject.Item == null ? "" : _subject.Key + "|" + source?.Id + "|" + seen;
            if (now == _linked) return;
            _linked = now;
            _links.Clear();
            if (_subject.Item == null) return;
            void Link(string text, Action run, string tip = null) { var b = HubUi.Button(text, run, "hub-button--quiet hub-button--small", tip); b.name = "hub-sheet-link"; _links.Add(b); }
            if (source != null) Link("원본 " + HubSources.NameOf(source) + " ↗", () => OpenSheet("@" + source.Id, _links), "이 객체가 따온 DB 항목입니다.");
            if (seen)
                Link("씬에서 보기", () => { if (GameView.Find(id) is GameObject view && view != null) HubSources.Open(view); else Tell("화면에 그 오브젝트가 없습니다.", true); });
            if (_subject.Item is IReadOnlyList<DbIssue>) { Link("모두 대화에 붙이기", () => Attach(HubChecks.Attachment("DB " + HubChecks.Brief(HubChecks.All), HubChecks.All)), "통합 모니터의 대화에 오류와 경고를 모두 붙입니다. 보내면 AI가 고칩니다."); return; }
            Link("대화에 붙이기", () => Attach(new HubAttachment { title = _subject.Title, text = HubSheetView.Describe(_subject) }), "통합 모니터의 대화에 이 객체의 속성을 붙입니다.");
            if (_subject.Entry != null) HubLinks.Entry(this, _links, _subject.Entry);
            else if (_subject.Prefab != null) Link("프리팹 열기", () => { if (_subject.Prefab != null) HubSources.Open(_subject.Prefab); }, AssetDatabase.GetAssetPath(_subject.Prefab));
        }

        void Pinned()
        {
            _pin.text = _pinned ? "고정됨" : "고정";
            _pin.EnableInClassList("hub-sheet__pinned", _pinned);
        }

        void Tick()
        {
            if (_subject.Look()) Draw();
            var gone = _subject.Item == null;
            _gone.Show(gone);
            if (gone) _gone.text = _key == HubSubject.Checks ? "DB에 오류와 경고가 없습니다." : _subject.Stored ? _key[0] == '%' ? "지워진 프리팹입니다." : "DB에서 지워진 항목입니다." : HubSession.View == null ? "게임이 꺼져 있습니다. 켜면 이어서 보입니다." : "이제 없습니다. 사라졌거나 판이 바뀌었습니다.";
            if (_subject.Title.Length > 0) _name = _subject.Title;
            if (_title.text != _name) { _title.text = _name; titleContent = new GUIContent(_name); }
            _kind.text = _subject.Kind == _subject.Title ? "" : _subject.Kind;
            _closeAll.Show(Opened.Count > 1);
            Pinned();
            Links();
            _view?.Tick();
            _told.Tick();
            if (_fit > 0 && (Mathf.Abs(position.height - _fit) > 6 || Mathf.Abs(position.width - _fitWide) > 6)) _sized = true;
        }

        // 안의 것에 높이를 맞춘다. 개발자가 크기를 바꾼 뒤에는 그대로 둔다.
        void Fit()
        {
            if (_sized || _view == null || !(_view.Height > 0)) return;
            var desk = EditorGUIUtility.GetMainWindowPosition();
            var at = position;
            // 좁게 뜬 창이 더 넓은 것으로 바뀌면 왼쪽으로 넓어진다. 좁아지지는 않는다 — 누를 때마다 폭이 바뀌면 읽던 자리를 잃는다.
            var wide = Mathf.Max(at.width, _view.Width);
            if (wide - at.width > 2)
            {
                at.x = Mathf.Max(desk.xMin, at.xMax - wide);
                at.width = _fitWide = wide;
                position = at;
                return;   // 넓어진 뒤의 높이로 다시 맞춘다
            }
            var want = Mathf.Clamp(_head.layout.height + _view.Height + 8, Least, Mathf.Clamp(desk.height - 60, Least, Tall));
            _fitWide = at.width;
            if (Mathf.Abs(at.height - want) < 2) { _fit = at.height; return; }
            var bottom = Mathf.Max(desk.yMax, at.y + Least);
            at.height = _fit = want;
            if (at.yMax > bottom) at.y = Mathf.Max(desk.y, bottom - want);
            position = at;
        }

        public bool Run(HubCommand command) => _told.Run(command);
        public void Tell(string text, bool bad = false) => _told.Tell(text, bad);
        public void OpenSheet(string key, VisualElement from) => Open(this, key, from, false);

        public void Attach(HubAttachment attachment)
        {
            if (HubWindow.Any == null) HubWindow.Open();
            EditorApplication.delayCall += () => HubWindow.Any?.Attach(attachment);
            Tell("대화에 붙였습니다.");
        }
    }
}
