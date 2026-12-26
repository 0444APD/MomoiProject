// 통합 모니터 › DB: 만들어져 값이 채워진 것(캐릭터 · 몹 · 아이템 · 스테이지 · 밸런싱 값 · 프리팹 …)을 갈래마다 늘어놓는다. 누르면 상세 창이 뜬다(HubSheetWindow.cs).
// 보고 값을 고치기만 한다 — 항목을 만들고 지우는 것은 요청을 받아 AI가 한다. 클래스 · 키워드 · 이벤트처럼 값이 없는 것은 나오지 않는다.
// 프로젝트는 HubProject.Entries에 갈래를 적는다. 적지 않은 종류도 저절로 나온다. 무엇을 먼저 보이나의 기준은 문서 `Modules/Hub-Board.md`.
//   Group  큰 묶음의 제목. 이 뒤에 적은 갈래가 그 아래에 놓인다
//   Of     갈래 하나 — 부르는 말, 줄 끝에 보일 값 하나둘, 상세 창(HubSheet.cs), when = 그 갈래에 드는 항목, order = 줄의 차례
//   Parts  항목이 많은 갈래를 제목으로 나눈다(밸런싱 값)
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GBible.Data;
using GBible.EditorTools.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace GBible.EditorTools
{
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed class HubDb
    {
        internal sealed class Kind
        {
            public string Group = "", Name = "";
            public Type Type;
            public Func<object, bool> When;
            public Func<object, string> Summary;
            public Func<object, IComparable> Order;
            public HubSheet Sheet;
            public string One;                       // 값이 이 칸 하나뿐인 항목은 창을 열지 않고 줄에서 고친다
            public Func<object, bool> Alone;         //   그런 항목인가
            public Func<object, string> Note;        //   이름 옆의 한마디(단위 등)
            public (string title, string[] ids)[] Parts = Array.Empty<(string, string[])>();
        }

        internal readonly List<Kind> Kinds = new List<Kind>();
        string _group = "";

        static HubDb _known, _shared;
        internal static HubDb Known
        {
            get
            {
                if (_known != null) return _known;
                _known = new HubDb();
                HubProject.Current.Entries(_known);
                // 묶음과 나누기만 적고 나머지는 두었으면 어느 게임에나 있는 것을 쓴다.
                foreach (var kind in _known.Kinds)
                    if (Shared.Kinds.Find(k => k.Type == kind.Type) is Kind basis)
                        (kind.Summary, kind.Sheet, kind.One, kind.Alone, kind.Note) = (kind.Summary ?? basis.Summary, kind.Sheet ?? basis.Sheet, basis.One, basis.Alone, basis.Note);
                return _known;
            }
        }

        public HubDb Group(string title)
        {
            _group = title;
            return this;
        }

        public HubDb Of<T>(string name, Func<T, string> summary = null, Action<HubSheet<T>> sheet = null, Func<T, bool> when = null, Func<T, IComparable> order = null) where T : class
        {
            var kind = new Kind { Group = _group, Name = name, Type = typeof(T) };
            if (summary != null) kind.Summary = x => summary((T)x);
            if (when != null) kind.When = x => when((T)x);
            if (order != null) kind.Order = x => order((T)x);
            if (sheet != null)
            {
                var made = new HubSheet<T>(name, _ => name);
                sheet(made);
                kind.Sheet = made;
            }
            Kinds.Add(kind);
            return this;
        }

        // 방금 적은 갈래를 나눈다. 적은 차례대로 놓이고, 어디에도 없는 항목은 그 아래에 그대로 나온다.
        public HubDb Parts(params (string title, string[] ids)[] parts)
        {
            Kinds[Kinds.Count - 1].Parts = parts;
            return this;
        }

        // ── 어느 게임에나 있는 갈래 ───────────────────────────

        const string Numbers = "수치", Screens = "화면 · 설정", Logs = "로그 · 도전과제", Things = "객체";

        static HubDb Shared
        {
            get
            {
                if (_shared != null) return _shared;
                _shared = new HubDb();
                _shared.Group(Numbers)
                    .Of<BalanceData>("밸런싱 값", b => b.ActiveCurve == null ? HubValues.Text(b.value) : Steps(b, 3), sheet => sheet
                        .Show(nameof(BalanceData.value))
                        .Line("단위", b => b.hint, nameof(BalanceData.hint))
                        .Line("단계 1 · 2 · 3 …", b => b.ActiveCurve == null ? "" : Steps(b, 6))
                        .Group("곡선", "curve.kind", "curve.startX", "curve.step", "curve.rate", "curve.power", "curve.rounding"));
                var balance = _shared.Kinds[0];
                balance.One = nameof(BalanceData.value);
                balance.Alone = x => ((BalanceData)x).ActiveCurve == null;
                balance.Note = x => ((BalanceData)x).hint;
                _shared
                    .Of<WeightTableData>("가중치 표", t => $"{t.entries.Count}가지", sheet => sheet
                        .Line("든 것", t => $"{t.entries.Count}가지")
                        .Show(nameof(WeightTableData.emptyMode), nameof(WeightTableData.emptyWeight), nameof(WeightTableData.emptyPercent))
                        .Values("무엇이 얼마나 나오나", Weights))
                    .Group(Screens).Of<ScreenData>("화면", s => HubValues.EnumWord(s.layer)).Of<ScreenSettingsData>("화면 설정").Of<SettingData>("설정")
                    .Group(Logs).Of<StatData>("로그").Of<AchievementData>("도전과제");
                return _shared;
            }
        }

        static string Steps(BalanceData b, int count) => string.Join(" · ", Enumerable.Range(0, count).Select(i => HubValues.Text(Math.Round(b.ActiveCurve.Evaluate(b.value, b.ActiveCurve.startX + i), 2)))) + " …";

        // 줄마다 무게와 그것이 나올 확률.
        static IEnumerable<(string name, string at, string note)> Weights(WeightTableData table)
        {
            var values = table.entries.Select(e => (string.IsNullOrEmpty(e.weightBalance) ? e.Value : (HubSources.Entry(e.weightBalance) as BalanceData)?.value ?? 0, e.mode == WeightMode.Percent)).ToList();
            values.Add((table.emptyMode == WeightMode.Percent ? table.emptyPercent : table.emptyWeight, table.emptyMode == WeightMode.Percent));
            var shares = WeightTableSystem.Shares(values, out var total);
            return table.entries.Select((e, i) => (e.source == WeightEntrySource.List ? "목록 " + e.listKey : HubSources.NameOf(e.item), $"entries[{i}].{(e.mode == WeightMode.Percent ? "percent" : "weight")}", total <= 0 ? "" : $"{shares[i] / total * 100:0.#}%"));
        }

        // ── 항목을 갈래에 넣기 ────────────────────────────────

        // 값을 채운 것이 아니라 코드의 모양을 적어 둔 종류. 개발 명령은 '명령' 칸에, 프리팹은 프리팹의 줄에 나온다.
        static readonly Type[] Never = { typeof(PlayerDataEntry), typeof(SaveMigrationData), typeof(DebugCommandData), typeof(PrefabData) };

        readonly Dictionary<Type, Kind> _made = new Dictionary<Type, Kind>();

        internal static bool Holds(GameData entry) => entry != null && !string.IsNullOrEmpty(entry.Id) && Array.IndexOf(Never, entry.GetType()) < 0 && DataTypes.Find(entry.GetType()) is { Hidden: false } && HubSources.Body(entry) != null;

        // 그 항목의 갈래. 프로젝트가 적은 것 → 어느 게임에나 있는 것 → 저절로 만든 것.
        internal Kind KindOf(GameData entry)
        {
            var body = HubSources.Body(entry);
            if (body == null) return null;
            bool Fits(Kind k) => k.Type.IsInstanceOfType(body) && (k.When == null || HubArea.Safe(() => k.When(body), false));
            if ((Kinds.Find(Fits) ?? Shared.Kinds.Find(Fits)) is Kind written) return written;
            if (_made.TryGetValue(body.GetType(), out var made)) return made;
            return _made[body.GetType()] = new Kind { Name = HubSources.KindOf(entry), Type = body.GetType(), Group = entry is InstanceData ? Things : DataTypes.Find(entry.GetType())?.Group is { Length: > 0 } group ? group : "데이터" };
        }

        // 상세 창에 보일 것. 적어 두지 않은 갈래는 그 항목에 든 값에서 고른다.
        internal HubSheet SheetOf(GameData entry) => KindOf(entry) is Kind kind ? kind.Sheet ?? HubSheet.Stored(kind.Name, HubSources.Body(entry)) : null;

        internal static string Summary(Kind kind, GameData entry)
        {
            var body = HubSources.Body(entry);
            return kind.Summary != null ? HubArea.Safe(() => kind.Summary(body), "—") : HubValues.Brief(body, null, 2);
        }

        // 묶음 → 갈래 → 항목. 항목이 없는 갈래는 빠진다.
        internal List<(Kind kind, List<GameData> entries)> Sorted()
        {
            var found = new Dictionary<Kind, List<GameData>>();
            foreach (var entry in EditorDatabase.Instance.Committed.Where(Holds))
            {
                var kind = KindOf(entry);
                if (kind == null) continue;
                if (!found.TryGetValue(kind, out var list)) found[kind] = list = new List<GameData>();
                list.Add(entry);
            }
            var groups = Kinds.Select(k => k.Group).Append(Things).Concat(_made.Values.Select(k => k.Group)).Concat(Shared.Kinds.Select(k => k.Group)).Distinct().ToList();
            var kinds = Kinds.Concat(_made.Values.OrderBy(k => k.Name, StringComparer.CurrentCulture)).Concat(Shared.Kinds).ToList();
            return found.OrderBy(f => groups.IndexOf(f.Key.Group)).ThenBy(f => kinds.IndexOf(f.Key)).Select(f => (f.Key, Order(f.Key, f.Value))).ToList();
        }

        static List<GameData> Order(Kind kind, List<GameData> entries)
        {
            var named = entries.OrderBy(HubSources.NameOf, StringComparer.CurrentCulture);
            return (kind.Order == null ? named : named.OrderBy(e => HubArea.Safe(() => kind.Order(HubSources.Body(e)), null))).ToList();
        }

        // 한계를 넘은 것과 없는 칸. 창을 열 때 콘솔에 한 번 알린다.
        internal IEnumerable<string> Problems()
        {
            foreach (var same in Kinds.GroupBy(k => k.Name).Where(g => g.Count() > 1)) yield return $"DB의 갈래 '{same.Key}'을(를) 두 번 적었습니다.";
            foreach (var kind in Kinds.Concat(Shared.Kinds))
            {
                if (kind.Sheet != null) foreach (var problem in kind.Sheet.Problems()) yield return "DB: " + problem;
                if (kind.Sheet?.Acts.Count > 0) yield return $"DB의 갈래 '{kind.Name}'에 시킬 일(Do)이 있습니다. DB에서는 값만 고칩니다.";
                foreach (var id in kind.Parts.SelectMany(p => p.ids).Where(id => HubSources.Entry(id) == null)) yield return $"DB의 갈래 '{kind.Name}'에 없는 항목입니다: '{id}'.";
            }
        }
    }

    // ── 'DB' 칸 ───────────────────────────────────────────────
    public sealed class HubDbPanel : HubPanel
    {
        const int Most = 20;
        public override string Name => "DB";
        public override int Badge => HubChecks.Errors;

        IHubHost _host;
        TextField _search;
        VisualElement _list, _found;
        Label _none, _checked;
        Button _checks;
        HubObjects<GameData> _hits;
        HubObjects<HubPrefab> _prefabs;
        readonly List<Action> _ticks = new List<Action>();
        readonly Dictionary<HubDb.Kind, List<GameData>> _entries = new Dictionary<HubDb.Kind, List<GameData>>();
        bool _stale = true;
        string _drawn, _read;
        double _next;

        public override void Build(VisualElement root, HubWindow window) => Build(root, (IHubHost)window);

        internal void Build(VisualElement root, IHubHost host)
        {
            _host = host;
            foreach (var problem in HubDb.Known.Problems()) Debug.LogWarning("[통합 모니터] " + problem);
            _search = new TextField { name = "hub-db-search" };
            _search.AddToClassList("hub-field");
            _search.textEdition.placeholder = "항목 찾기 — 이름 · 갈래 · 번호";
            _search.RegisterValueChangedCallback(_ => Tick());
            _list = HubUi.Box("hub-db");
            _none = HubUi.Text("", "hub-dim hub-side__empty");
            _hits = Rows(Hits, e => HubDb.Known.KindOf(e)?.Name ?? "");
            _prefabs = Prefabs(PrefabHits);
            _found = HubUi.Box("hub-db__found", _hits, _prefabs);
            _checks = HubUi.Button("", () => HubChecks.Open(_checks), "hub-row hub-check__row", "오류와 경고를 하나씩 봅니다. 거기서 대화에 붙일 수 있습니다.");
            _checks.name = "hub-db-checks";
            _checks.Add(HubUi.Text("검증", "hub-object__name"));
            _checks.Add(_checked = HubUi.Text("", "hub-object__summary"));
            root.Add(_search);
            root.Add(_checks);
            root.Add(_none);
            root.Add(_found);
            root.Add(_list);
            EditorDatabase.Changed += Stale;
            EditorApplication.projectChanged += Stale;
            root.RegisterCallback<DetachFromPanelEvent>(_ => { EditorDatabase.Changed -= Stale; EditorApplication.projectChanged -= Stale; });
        }

        void Stale() => _stale = true;

        string[] Words => _search.value.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

        static bool Has(string text, string[] words) => words.All(w => text.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0);

        IEnumerable<HubPrefab> PrefabHits()
        {
            var words = Words;
            return HubPrefabs.All.Where(p => Has("프리팹 " + p.Name, words));
        }

        IEnumerable<GameData> Hits()
        {
            var words = Words;
            return _entries.SelectMany(k => k.Value.Select(e => (entry: e, text: k.Key.Name + " " + HubSources.NameOf(e) + " " + e.Id))).Where(e => Has(e.text, words)).Select(e => e.entry);
        }

        // 항목은 천천히 바뀌므로 1초에 한 번 다시 읽는다. 고치면 DB가 알리고, 찾는 글이 바뀌면 바로 읽는다.
        public override void Tick()
        {
            if (!_stale && _search.value == _read && EditorApplication.timeSinceStartup < _next) return;
            _read = _search.value;
            _next = EditorApplication.timeSinceStartup + 1;
            if (_stale) Draw();
            _checked.text = HubChecks.Brief(HubChecks.All);
            _checked.EnableInClassList("hub-bad", HubChecks.Errors > 0);
            _checked.EnableInClassList("hub-warn", HubChecks.Errors == 0);
            _checks.Show(_checked.text.Length > 0);
            var finding = Words.Length > 0;
            _found.Show(finding);
            _list.Show(!finding);
            if (finding) { _hits.Tick(); _prefabs.Tick(); } else foreach (var tick in _ticks) tick();
            _none.Show(finding ? !Hits().Any() && !PrefabHits().Any() : _entries.Count == 0 && HubPrefabs.All.Count == 0);
            _none.text = finding ? "맞는 항목이 없습니다. 낱말을 줄이거나 다른 이름으로 찾아 주세요." : "아직 만든 항목이 없습니다. 만들 것을 대화로 말하면 AI가 만들어 여기에 나옵니다.";
        }

        // 갈래가 그대로면 줄만 다시 읽는다(펼쳐 둔 것과 스크롤이 남게).
        void Draw()
        {
            _stale = false;
            var sorted = HubDb.Known.Sorted();
            _entries.Clear();
            foreach (var (kind, entries) in sorted) _entries[kind] = entries;
            var stamp = string.Join("|", sorted.Select(s => s.kind.Group + "/" + s.kind.Name + (Single(s.kind, s.entries) ? "." : ""))) + (HubPrefabs.All.Count > 0 ? "|P" : "");
            if (stamp == _drawn) return;
            _drawn = stamp;
            _list.Clear();
            _ticks.Clear();
            string group = null;
            foreach (var (kind, entries) in sorted)
            {
                if (kind.Group != group && kind.Group.Length > 0) _list.Add(HubUi.Text(kind.Group, "hub-side__label"));
                group = kind.Group;
                if (Single(kind, entries)) { var one = Rows(() => Of(kind), _ => "", _ => kind.Name); _list.Add(HubUi.Box("hub-area hub-db__one", one)); _ticks.Add(one.Tick); }
                else Shelf(kind);
            }
            if (HubPrefabs.All.Count == 0) return;
            var prefabs = Prefabs(() => HubPrefabs.All);
            Fold("프리팹", () => HubPrefabs.All.Count, prefabs, prefabs.Tick);
            _list[_list.childCount - 1].AddToClassList("hub-db__apart");
        }

        static bool Single(HubDb.Kind kind, List<GameData> entries) => entries.Count == 1 && DataTypes.Find(entries[0].GetType())?.Single == true;
        List<GameData> Of(HubDb.Kind kind) => _entries.TryGetValue(kind, out var entries) ? entries : new List<GameData>();

        HubObjects<GameData> Rows(Func<IEnumerable<GameData>> entries, Func<GameData, string> summary, Func<GameData, string> name = null) => new HubObjects<GameData>(_host, "", entries, summary, Most, name ?? HubSources.NameOf, each: true);

        // 줄 끝은 그 프리팹을 쓰는 항목.
        HubObjects<HubPrefab> Prefabs(Func<IEnumerable<HubPrefab>> all) => new HubObjects<HubPrefab>(_host, "", all, p => string.Join(", ", HubPrefabs.UsersOf(p.Guid).Select(HubSources.NameOf)), Most, p => p.Name, each: true);

        void Fold(string name, Func<int> count, VisualElement body, Action tick)
        {
            var fold = new HubFold("DB/" + name, name, false, () => count() + "개", tick, "hub-area__head");
            fold.Body.Add(body);
            _list.Add(HubUi.Box("hub-area", fold));
            _ticks.Add(fold.Tick);
        }

        void Shelf(HubDb.Kind kind)
        {
            if (kind.Parts.Length == 0) { var (all, tick) = Entries(kind, () => Of(kind)); Fold(kind.Name, () => Of(kind).Count, all, tick); return; }
            var box = new VisualElement();
            var ticks = new List<Action>();
            foreach (var (title, ids) in kind.Parts)
            {
                List<GameData> Mine() => ids.Select(id => Of(kind).Find(e => e.Id == id)).Where(e => e != null).ToList();
                var (view, tick) = Entries(kind, Mine);
                var fold = new HubFold($"DB/{kind.Name}/{title}", title, false, () => Mine().Count + "개", tick);
                fold.Body.Add(view);
                box.Add(fold);
                ticks.Add(fold.Tick);
            }
            var (rest, last) = Entries(kind, () => Of(kind).Where(e => !kind.Parts.Any(p => Array.IndexOf(p.ids, e.Id) >= 0)).ToList());
            box.Add(rest);
            ticks.Add(last);
            Fold(kind.Name, () => Of(kind).Count, box, () => { foreach (var tick in ticks) tick(); });
        }

        // 값이 하나뿐인 것은 줄에서 바로 고치고, 나머지는 이름을 누르면 상세 창.
        (VisualElement view, Action tick) Entries(HubDb.Kind kind, Func<List<GameData>> entries)
        {
            var rows = Rows(() => entries().Where(e => !Alone(kind, e)), e => HubDb.Summary(kind, e));
            if (kind.One == null) return (rows, rows.Tick);
            var values = new HubValueList(_host, () => entries().Where(e => Alone(kind, e)).Select(e => (HubSources.NameOf(e), "@" + e.Id + ":." + kind.One, kind.Note?.Invoke(HubSources.Body(e)) ?? "")), false);
            return (HubUi.Box("", values, rows), () => { values.Tick(); rows.Tick(); });
        }

        static bool Alone(HubDb.Kind kind, GameData entry) => kind.One != null && (kind.Alone == null || kind.Alone(HubSources.Body(entry)));
    }
}
