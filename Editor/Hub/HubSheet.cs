// 통합 모니터 › 상세 창에 무엇을 보이나: 객체의 갈래마다 하나씩 적는다(HubBoard.Of · HubArea.Sheet). 창은 HubSheetWindow.cs.
// 어느 칸을 어디에 두나의 기준은 문서 `Modules/Hub-Board.md`.
// 먼저 보임 — 적은 차례대로, 다섯 줄까지
//   Show     칸의 이름만 적는다("stats.maxHp"처럼 안쪽 칸도). 이름 · 고치기 · 원래 값 · 보정 · 가리키는 것으로 가기는 저절로
//   Gauge    끝(최대)이 있는 값
//   Line     만들어 보이는 글(남은 시간 · 합친 상태 · 센 수). 빈 글이면 숨는다
//   Link     칸에 없는 이어진 것(그것의 창이 뜬다)
// 접어 두는 것
//   Group    함께 셈하는 값의 묶음 — 다섯 묶음, 묶음마다 여덟 줄까지. 첫 묶음만 펼친다. 이 뒤에 적은 Show · Gauge · Line · Link는 그 묶음에 든다
//   List     딸린 여럿(스킬 · 장비 · 부위 …) — 누르면 그것의 창이 뜬다
//   Statuses 걸린 상태 효과와 걸기
//   Switches 하나씩 켜고 끄는 것(해금 · 가진 치장)
//   Values   이름이 저마다 다른 값 여럿(가중치 표의 무게)
// 시킬 일
//   Do       이 객체에게 시킬 일. 고를 것이 있으면 inputs
// 적지 않은 칸은 '가리키는 것' · '딸린 것' · '안에서 쓰는 값'에 저절로 접혀 나온다.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using GBible.Data;
using GBible.EditorTools.UI;
using UnityEngine.UIElements;

namespace GBible.EditorTools
{
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public abstract class HubSheet
    {
        internal const int MostTop = 5, MostGroups = 5, MostInGroup = 8;

        // 한 줄.
        internal sealed class Part
        {
            public string Name = "";
            public string Field;                                       // 칸의 이름만 적은 줄이면 그 칸
            public Func<IHubHost, HubSubject, HubPiece> Make;
            public Func<object, string> Tell;                          // 접었을 때와 대화에 붙일 때의 글
        }

        internal sealed class Bundle
        {
            public string Name = "";
            public readonly List<Part> Parts = new List<Part>();
        }

        // 접어 두는 목록.
        internal sealed class Section
        {
            public string Name = "";
            public Func<IHubHost, HubSubject, (VisualElement view, Action tick)> Make;
            public Func<object, string> Brief;
        }

        internal sealed class Act
        {
            public string Name;
            public HubInput[] Inputs;
            public Func<object, bool> When;
            public Action<GameApi, object, string[]> Run;
        }

        internal readonly string Kind;
        internal readonly Type Type;
        internal readonly Bundle Top = new Bundle();
        internal readonly List<Bundle> Groups = new List<Bundle>();
        internal readonly List<Section> Sections = new List<Section>();
        internal readonly List<Act> Acts = new List<Act>();
        internal readonly HashSet<string> Claims = new HashSet<string>();   // 어딘가에 적은 칸

        private protected HubSheet(string kind, Type type) { Kind = kind; Type = type; }

        internal abstract string Name(object item);

        internal IEnumerable<string> Problems()
        {
            if (Top.Parts.Count == 0 && Sections.Count == 0) yield return $"'{Kind}'의 상세 창에 먼저 보일 것이 없습니다.";
            if (Top.Parts.Count > MostTop) yield return $"'{Kind}'의 상세 창에 먼저 보이는 것이 {Top.Parts.Count}줄입니다({MostTop}줄까지).";
            if (Groups.Count > MostGroups) yield return $"'{Kind}'의 상세 창에 묶음이 {Groups.Count}개입니다({MostGroups}개까지).";
            foreach (var group in Groups.Where(g => g.Parts.Count > MostInGroup)) yield return $"'{Kind}' › '{group.Name}'이 {group.Parts.Count}줄입니다({MostInGroup}줄까지).";
            foreach (var field in Claims.Where(f => !Has(Type, f))) yield return $"'{Kind}'({Type.Name})에 '{field}' 칸이 없습니다.";
            foreach (var name in Groups.Select(g => g.Name).Concat(Sections.Select(s => s.Name)).GroupBy(n => n).Where(g => g.Count() > 1)) yield return $"'{Kind}'의 상세 창에 이름이 같은 묶음이 있습니다: '{name.Key}'.";
        }

        // 칸의 이름만으로 만드는 줄.
        internal static Part Row(string field) => new Part
        {
            Field = field,
            Make = (host, s) =>
            {
                var value = s.Path == null ? null : HubValues.Find(HubSession.View, s.Path + "." + field);
                if (value == null)
                {
                    // 안쪽 칸을 가진 것이 비어 있으면(장비가 아닌 아이템의 내구도) 줄이 숨는다.
                    var known = FieldOf(s.Item, field);
                    return HubPiece.Fact(host, known == null ? field : HubValues.Word(known), () => known == null ? field.Contains('.') ? "" : "—" : HubValues.Show(ValueOf(s.Item, field), known), null);
                }
                var row = new HubValueRow(host, value, first: s.First(field));
                return new HubPiece { View = row, Line = row, Tick = () => { row.Show(Spot(s.Item, field) is var (owner, at) && ShowIfRules.Visible(owner, at)); row.Tick(); } };
            },
            Tell = x => FieldOf(x, field) is FieldInfo f ? HubValues.Word(f) + " " + HubValues.Show(ValueOf(x, field), f) : field,
        };

        // 칸과 그 칸을 가진 객체. "stats.maxHp"면 stats 안의 maxHp.
        static (object owner, FieldInfo field) Spot(object item, string path)
        {
            FieldInfo field = null;
            foreach (var step in path.Split('.'))
            {
                if (field != null) item = field.GetValue(item);
                field = item == null ? null : HubValues.FieldsOf(item.GetType()).FirstOrDefault(f => f.Name == step);
                if (field == null) return (null, null);
            }
            return (item, field);
        }

        internal static FieldInfo FieldOf(object item, string field) => Spot(item, field).field;
        static object ValueOf(object item, string field) => Spot(item, field) is var (owner, at) && at != null ? at.GetValue(owner) : null;

        static bool Has(Type type, string path)
        {
            foreach (var step in path.Split('.'))
            {
                var field = HubValues.FieldsOf(type).FirstOrDefault(f => f.Name == step);
                if (field == null) return false;
                type = field.FieldType;
            }
            return true;
        }

        // DB 항목의 갈래를 적어 두지 않았을 때: 바로 가진 값 가운데 앞의 것, 모자라면 안쪽의 값까지.
        internal static HubSheet Stored(string kind, object body)
        {
            var made = new HubSheet<object>(kind, _ => kind, body.GetType());
            bool Counts(FieldInfo f) => HubValues.IsNumber(f.FieldType) || f.FieldType.IsEnum || f.FieldType == typeof(bool) || f.FieldType == typeof(string) && HubSources.Picks(f);
            void Take(object owner, string at)
            {
                foreach (var field in HubValues.FieldsOf(owner.GetType()))
                    if (made.Top.Parts.Count < MostTop && Counts(field) && ShowIfRules.Visible(owner, field)) made.Show(at + field.Name);
            }
            Take(body, "");
            foreach (var field in HubValues.FieldsOf(body.GetType()))
                if (!HubValues.CanEdit(field.FieldType) && !typeof(UnityEngine.Object).IsAssignableFrom(field.FieldType) && !typeof(System.Collections.IEnumerable).IsAssignableFrom(field.FieldType)
                    && field.GetValue(body) is object inside && HubValues.Sentence(inside) == null) Take(inside, field.Name + ".");
            return made;
        }

        // 수 칸 하나. final = 보정이 붙은 뒤의 값.
        internal static double Number(object item, string field, bool final)
        {
            if (final && HubValues.IdOf(item) != null && !(item is GameData) && HubSession.View?.Game is GameApi game) return HubArea.Safe(() => game.Attribute(item, field), 0);
            return Convert.ToDouble(ValueOf(item, field) ?? 0, CultureInfo.InvariantCulture);
        }

        // 적어 두지 않은 갈래: 끝이 있는 값과 앞의 칸 몇 개를 먼저 보인다.
        static readonly Dictionary<Type, HubSheet> Made = new Dictionary<Type, HubSheet>();
        internal static HubSheet Auto(Type type)
        {
            if (Made.TryGetValue(type, out var sheet)) return sheet;
            var made = new HubSheet<object>(HubProject.Current.Words.TryGetValue(type.Name, out var word) ? word : DataModel.FriendlyName(type), null, type);
            var fields = HubValues.FieldsOf(type).Where(f => HubValues.CanEdit(f.FieldType) && f.Name != "id" && !HubSources.Refers(f)).ToList();
            string Max(FieldInfo f) => !HubValues.IsNumber(f.FieldType) ? null : fields.FirstOrDefault(m => m != f && HubValues.IsNumber(m.FieldType) && (HubProject.Current.Originals.TryGetValue(f.Name, out var most) && m.Name == most || string.Equals(m.Name, "max" + f.Name, StringComparison.OrdinalIgnoreCase)))?.Name;
            foreach (var field in fields)
            {
                if (made.Top.Parts.Count >= MostTop) break;
                if (made.Claims.Contains(field.Name) || fields.Any(f => Max(f) == field.Name)) continue;
                if (Max(field) is string max) made.Gauge(field.Name, max); else made.Show(field.Name);
            }
            return Made[type] = made;
        }
    }

    public sealed class HubSheet<T> : HubSheet where T : class
    {
        readonly Func<T, string> _name;
        Bundle _into;

        internal HubSheet(string kind, Func<T, string> name, Type type = null) : base(kind, type ?? typeof(T))
        {
            _name = name;
            _into = Top;
        }

        internal override string Name(object item) => _name != null ? _name((T)item) : HubValues.TitleOf(item) is var title && title.Length > 0 ? title : HubValues.IdOf(item) ?? Kind;

        public HubSheet<T> Show(params string[] fields)
        {
            foreach (var field in fields) { Claims.Add(field); _into.Parts.Add(Row(field)); }
            return this;
        }

        // max = 끝의 칸. 보정(버프 · 장비)이 붙은 뒤의 끝으로 그린다.
        public HubSheet<T> Gauge(string field, string max, bool warn = true) =>
            Gauge(null, x => Number(x, field, false), x => Number(x, max, true), warn, field, max);

        // fields = 이 줄에 쓴 칸. 첫 칸이 누르면 고쳐지는 값이다. warn = 거의 바닥나면 경고 색으로.
        public HubSheet<T> Gauge(string name, Func<T, double> now, Func<T, double> max, bool warn = true, params string[] fields)
        {
            string Called(object x) => name ?? (FieldOf(x, fields[0]) is FieldInfo f ? HubValues.Word(f) : fields[0]);
            return Add(name, x => Called(x) + " " + HubPiece.GaugeText(now((T)x), max((T)x)),
                (host, s) => HubPiece.Gauge(host, Called(s.Item), () => now((T)s.Item), () => max((T)s.Item), Edit(s, fields), warn), fields);
        }

        // fields = 이 글에 쓴 칸. 첫 칸이 누르면 고쳐지는 값이다. 적지 않으면 보기만 한다.
        public HubSheet<T> Line(string name, Func<T, string> value, params string[] fields) => Line(name, value, null, fields);

        // edit = 칸이 아닌 것을 고칠 때(남은 시간 …).
        public HubSheet<T> Line(string name, Func<T, string> value, Func<T, HubValue> edit, params string[] fields) =>
            Add(name, x => name + " " + value((T)x), (host, s) => HubPiece.Fact(host, name, () => value((T)s.Item), edit != null ? () => edit((T)s.Item) : Edit(s, fields)), fields);

        // to = DB 항목(또는 그 id)이나 판의 객체. 없으면 줄이 숨는다.
        public HubSheet<T> Link(string name, Func<T, object> to) => Add(name, x => name + " " + HubLinks.NameOf(to((T)x)), (host, s) =>
        {
            var piece = HubPiece.Fact(host, name, () => HubLinks.NameOf(to((T)s.Item)), null);
            piece.Line.Add(HubLinks.Arrow(host, () => HubSubject.KeyOf(to((T)s.Item)), piece.View));
            return piece;
        });

        public HubSheet<T> Group(string name, params string[] fields)
        {
            Groups.Add(_into = new Bundle { Name = name });
            return Show(fields);
        }

        // field = 그 목록이 든 칸. summary = 줄 끝의 값 하나둘.
        public HubSheet<T> List<TItem>(string name, Func<T, IEnumerable<TItem>> items, Func<TItem, string> summary = null, string field = null, Func<TItem, string> itemName = null, int most = 8) where TItem : class
        {
            if (field != null) Claims.Add(field);
            string Called(TItem i) => itemName != null ? itemName(i) : HubLinks.NameOf(i);
            Sections.Add(new Section
            {
                Name = name,
                Brief = x => items((T)x).GroupBy(Called).Select(g => g.Key + (g.Count() > 1 ? " × " + g.Count() : "")).ToList() is var all && all.Count == 0 ? "없음" : string.Join(", ", all),
                Make = (host, s) =>
                {
                    var rows = new HubObjects<TItem>(host, "", () => items((T)s.Item), summary, most, itemName, two: true);
                    var none = HubUi.Text("없음", "hub-dim");
                    return (HubUi.Box("", none, rows), () => { none.Show(!HubArea.Safe(() => items((T)s.Item).Any(), false)); rows.Tick(); });
                },
            });
            return this;
        }

        public HubSheet<T> Statuses(string name = "상태 효과") =>
            List(name, x => HubSession.View.Statuses.Of(x), HubStatuses.Left).Do(name + " 걸기", HubStatuses.Inputs(), HubStatuses.Apply);

        public HubSheet<T> Switches(string name, Func<T, IEnumerable<(string id, string name)>> all, Func<T, string, bool> on, Action<GameApi, T, string, bool> set, string field = null)
        {
            if (field != null) Claims.Add(field);
            Sections.Add(new Section
            {
                Name = name,
                Brief = x => $"{all((T)x).Count(i => on((T)x, i.id))} / {all((T)x).Count()}",
                Make = (host, s) =>
                {
                    var view = new HubSwitches(host, name, () => all((T)s.Item), id => on((T)s.Item, id), (game, id, to) => set(game, (T)s.Item, id, to));
                    return (view, view.Tick);
                },
            });
            return this;
        }

        // 이름이 저마다 다른 값 여럿을 한 줄씩. at = 값이 든 자리("entries[0].weight"), note = 값 앞의 한마디(확률 · 단위).
        public HubSheet<T> Values(string name, Func<T, IEnumerable<(string name, string at, string note)>> rows)
        {
            Sections.Add(new Section
            {
                Name = name,
                Brief = x => rows((T)x).Select(r => r.name + (r.note.Length > 0 ? " " + r.note : "")).ToList() is var all && all.Count == 0 ? "없음" : string.Join(" · ", all),
                Make = (host, s) =>
                {
                    var view = new HubValueList(host, () => rows((T)s.Item).Select(r => (r.name, s.Path + "." + r.at, r.note)), true);
                    return (view, view.Tick);
                },
            });
            return this;
        }

        // 게임 규칙으로는 못 하는 일만. 행동 하나로 돌아 기록에 남고 되돌릴 수 있다. when = 이 객체에게 쓸 수 있을 때만 보인다.
        public HubSheet<T> Do(string name, Action<GameApi, T> run, Func<T, bool> when = null) => Do(name, null, (game, x, _) => run(game, x), when);

        // 고를 것이 있는 일: 누르면 고르는 칸이 펼쳐지고, 고른 값이 차례대로 온다.
        public HubSheet<T> Do(string name, HubInput[] inputs, Action<GameApi, T, string[]> run, Func<T, bool> when = null)
        {
            Acts.Add(new Act { Name = name, Inputs = inputs, Run = (game, x, v) => run(game, (T)x, v), When = when == null ? (Func<object, bool>)null : x => when((T)x) });
            return this;
        }

        static Func<HubValue> Edit(HubSubject s, string[] fields) => fields.Length == 0 || s.Path == null ? (Func<HubValue>)null : () => HubValues.Find(HubSession.View, s.Path + "." + fields[0]);

        HubSheet<T> Add(string name, Func<object, string> tell, Func<IHubHost, HubSubject, HubPiece> make, params string[] fields)
        {
            Claims.UnionWith(fields);
            _into.Parts.Add(new Part { Name = name, Make = make, Tell = x => HubArea.Safe(() => tell(x), name + " —") });
            return this;
        }
    }

    // 상태 효과를 읽는 말과 거는 칸. 프로젝트가 상태 효과에 무엇을 더 넣었든 걸린 것의 모양(중첩 · 지속)은 GBible이 정하므로 여기 한 곳에서 본다.
    static class HubStatuses
    {
        public static string NameOf(ActiveStatus s) => NameOf(s.status);
        static string NameOf(string id) => Texts.NameOf(id);   // 게임 화면과 같은 이름

        static StatusDuration KindOf(ActiveStatus s) => HubSession.View?.Statuses.Find(s.status)?.Duration ?? StatusDuration.Permanent;
        public static string Left(ActiveStatus s) => Left(s, true);
        public static string Left(ActiveStatus s, bool stacks) => Left(s, KindOf(s), HubSession.View?.Clock.Time ?? 0, stacks);

        public static string Left(ActiveStatus s, StatusDuration kind, double now, bool stacks = true)
        {
            var left = kind == StatusDuration.Permanent ? "풀 때까지" : kind == StatusDuration.Events ? $"{HubValues.Text(s.remaining)}번 남음" : $"{Math.Max(0, s.remaining - now):0.0}초";
            return stacks && s.stacks > 1 ? $"{s.stacks}중첩 · {left}" : left;
        }

        public static void Sheet(HubSheet<ActiveStatus> sheet) => sheet
            .Line("남은 것", s => Left(s, false), EditLeft, nameof(ActiveStatus.remaining))
            .Show(nameof(ActiveStatus.stacks))
            .Link("걸린 쪽", s => s.target)
            .Link("건 쪽", s => s.by)
            .Do("풀기", (game, s) => game.RemoveStatus(s.target, s.status));

        // 남은 초(횟수면 남은 수)를 바로 적는다. 풀 때까지 걸리는 것은 고칠 것이 없다.
        static HubValue EditLeft(ActiveStatus s)
        {
            var kind = KindOf(s);
            if (kind == StatusDuration.Permanent) return null;
            var session = HubSession.View;
            var from = kind == StatusDuration.Events ? 0 : session.Clock.Time;
            return HubValues.Of(NameOf(s) + " 남은 것", () => Math.Round(Math.Max(0, s.remaining - from), 2), v => HubValues.Change(session, HubValues.PathOf(session, s), NameOf(s) + " 남은 것 고치기", x => ((ActiveStatus)x).remaining = from + Math.Max(0, v)));
        }

        public static HubInput[] Inputs() => new[]
        {
            new HubInput { Name = "효과", Choices = () => HubSession.View.Statuses.Definitions.Select(d => (d.Id, NameOf(d.Id))).OrderBy(d => d.Item2, StringComparer.CurrentCulture) },
            new HubInput { Name = "중첩", Value = "1" },
            new HubInput { Name = "길이", Empty = "정해진 대로" },
        };

        public static void Apply(GameApi game, object target, string[] v)
        {
            var length = v[2].Length == 0 ? (double?)null : (double)HubValues.Parse(v[2], typeof(double));
            if (game.ApplyStatus(target, v[0], (int)HubValues.Parse(v[1], typeof(int)), "통합 모니터", length) == null)
                throw new InvalidOperationException("다른 효과가 막아서 걸리지 않았습니다.");
        }
    }

    // 켜고 끄는 것 여럿.
    sealed class HubSwitches : VisualElement
    {
        const int Search = 12;
        readonly IHubHost _host;
        readonly string _name;
        readonly Func<IEnumerable<(string id, string name)>> _all;
        readonly Func<string, bool> _on;
        readonly Action<GameApi, string, bool> _set;
        readonly HubRows _rows = new HubRows(true);
        readonly TextField _search = new TextField();
        string _seen;

        public HubSwitches(IHubHost host, string name, Func<IEnumerable<(string id, string name)>> all, Func<string, bool> on, Action<GameApi, string, bool> set)
        {
            _host = host;
            _name = name;
            _all = all;
            _on = on;
            _set = set;
            _search.AddToClassList("hub-field");
            _search.textEdition.placeholder = "찾기";
            _search.RegisterValueChangedCallback(_ => { _seen = null; Tick(); });
            Add(_search);
            Add(_rows);
            var both = new HubGrid();
            both.Fill(new[] { HubUi.Button("모두 켜기", () => Turn(null, true)), HubUi.Button("모두 끄기", () => Turn(null, false)) });
            Add(both);
        }

        public void Tick()
        {
            var all = HubArea.Safe(() => _all().ToList(), new List<(string id, string name)>());
            _search.Show(all.Count > Search);
            var query = _search.value.Trim();
            var seen = query + "|" + string.Join("|", all.Select(i => i.id + (_on(i.id) ? "+" : "")));
            if (seen == _seen) return;
            _seen = seen;
            var rows = new List<VisualElement>();
            foreach (var (id, name) in all.Where(i => query.Length == 0 || (i.name + " " + i.id).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0))
            {
                var on = _on(id);
                var row = HubUi.Button("", () => Turn(id, !on), "hub-row", "누르면 켜고 끕니다.");
                row.Add(HubUi.Text(name, "hub-grow hub-one"));
                row.Add(HubUi.Text(on ? "켜짐" : "꺼짐", on ? "hub-command__on" : "hub-dim"));
                rows.Add(row);
            }
            if (all.Count == 0) rows.Add(HubUi.Text("DB에 아직 없습니다.", "hub-dim"));
            _rows.Set(rows);
        }

        // id가 null이면 모두.
        void Turn(string id, bool to)
        {
            var what = id == null ? $"{_name} 모두 {(to ? "켜기" : "끄기")}" : $"{_name}: {_all().First(i => i.id == id).name} {(to ? "켜기" : "끄기")}";
            var ids = id != null ? new List<string> { id } : _all().Where(i => _on(i.id) != to).Select(i => i.id).ToList();
            _host.Run(new HubCommand { Name = what, Warning = () => "", Run = () => HubSession.Edit(what, game => { foreach (var one in ids) _set(game, one, to); }) });
            Tick();
        }
    }
}
