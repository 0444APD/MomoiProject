// 통합 모니터 › 지금: 판의 흐름과 객체의 이름만 늘어놓는다. 속성은 누르면 뜨는 상세 창(HubSheetWindow.cs)에 있다.
// 무엇을 어디에 두나의 기준은 문서 `Modules/Hub-Board.md`. 모양은 여기서만 정한다 — 프로젝트는 값의 성질에 맞는 것을 고르기만 한다.
//   Flow     맨 위의 흐름 — 이 판이 어디쯤인가(대표 수 하나와 줄 다섯까지)
//   Area     구역 하나 — 객체의 갈래 하나
//   Of       그 갈래의 상세 창에 보일 것(HubSheet.cs)
// 구역 안에
//   Main     대표 수 하나
//   Line     글 · 상태 · 이름. 빈 글이면 숨는다
//   Gauge    끝(최대)이 있는 값
//   Count    세는 수 — 나란히 넷까지
//   Trend    시간에 따라 봐야 하는 값(지난 흐름을 선으로)
//   Objects  여럿 있고 저마다 다른 것 — 한 줄씩, 누르면 상세 창
//   Sheet    하나뿐이고 속성이 여럿인 것(런 · 맵 …) — 한 줄, 누르면 상세 창
//   Buttons  이 구역과 함께 쓰는 명령
// 값은 Func로 적는다: 보이는 동안 0.25초마다 다시 읽는다. 읽다 실패하면 그 항목만 '—'로 보인다. edit를 주면 그 자리에서 고친다.
using System;
using System.Collections.Generic;
using System.Linq;
using GBible.Data;
using System.Runtime.CompilerServices;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace GBible.EditorTools
{
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed class HubBoard
    {
        const int MostAreas = 16, MostLines = 5, MostCounts = 4;

        // 하나뿐인 것의 이름과 찾는 길.
        internal sealed class One
        {
            public string Name;
            public Type Type;
            public Func<object> Of;
            public HubSheet Sheet;   // 없으면 그 갈래의 것
        }

        internal readonly List<HubArea> Areas = new List<HubArea>();
        internal readonly Dictionary<Type, HubSheet> Kinds = new Dictionary<Type, HubSheet>();
        internal readonly List<One> Ones = new List<One>();
        internal readonly IHubHost Host;
        internal bool Shared;   // 지금부터 더하는 구역은 공용이다 — 프로젝트가 지킬 한계에 세지 않는다
        internal HubBoard(IHubHost host) => Host = host;

        static HubBoard _known;
        // 상세 창과 목록이 갈래의 정의를 찾는 곳(통합 모니터가 닫혀 있어도 있다).
        internal static HubBoard Known
        {
            get
            {
                if (_known != null) return _known;
                _known = new HubBoard(null);
                HubProject.Current.Board(_known);
                HubShared.Board(_known);
                return _known;
            }
        }

        // 맨 위의 흐름. when = 보일 때(런 중 · 로비 …).
        public HubArea Flow(Func<bool> when = null)
        {
            var area = new HubArea(this, "", when, true, null) { IsFlow = true };
            Areas.Add(area);
            return area;
        }

        // 구역 하나. when = 보일 때. open = 처음에 펼쳐 두나(개발자가 접고 편 것은 기억한다). brief = 접었을 때 제목 옆의 한마디. 제목이 비면 접지 않는 줄들.
        public HubArea Area(string title, Func<bool> when = null, bool open = true, Func<string> brief = null)
        {
            var area = new HubArea(this, title, when, open, brief);
            Areas.Add(area);
            return area;
        }

        // 그 갈래의 상세 창에 보일 것. kind = 부르는 말("몹"). 이어받은 형식에도 쓰인다.
        public HubBoard Of<T>(string kind, Func<T, string> name, Action<HubSheet<T>> sheet = null) where T : class
        {
            var made = new HubSheet<T>(kind, name);
            sheet?.Invoke(made);
            Kinds.TryAdd(typeof(T), made);   // 게임이 먼저 적은 것이 이긴다(공용의 것은 뒤에 온다)
            return this;
        }

        internal HubSheet SheetOf(Type type)
        {
            for (; type != null; type = type.BaseType)
                if (Kinds.TryGetValue(type, out var sheet)) return sheet;
            return null;
        }

        // 양의 한계(문서 `Modules/Hub-Board.md`)를 넘은 것과 빠진 것. 창을 열 때 콘솔에 한 번 알린다.
        internal IEnumerable<string> Problems()
        {
            foreach (var area in Areas)
            {
                var title = area.IsFlow ? "흐름" : area.Title;
                if (area.IsFlow && area.Mains == 0) yield return "흐름에 대표 수(Main)가 없습니다.";
                if (area.Mains > 1) yield return $"'{title}'에 대표 수가 {area.Mains}개입니다(하나까지).";
                if (area.Counts > MostCounts) yield return $"'{title}'에 세는 수가 {area.Counts}개입니다({MostCounts}개까지).";
                if (area.Lines > MostLines) yield return $"'{title}'에 줄이 {area.Lines}개입니다({MostLines}개까지) — 나머지는 상세 창(Sheet)에 둡니다.";
                foreach (var list in area.Lists)
                    if (SheetOf(list.Type) == null && !list.Closed) yield return $"'{title}'의 객체({list.Type.Name})에 상세 창(Of)을 정하지 않았습니다.";
            }
            if (Areas.Count(a => a.Title.Length > 0 && !a.Shared) is var many && many > MostAreas) yield return $"구역이 {many}개입니다({MostAreas}개까지).";
            foreach (var problem in Kinds.Values.Concat(Ones.Select(o => o.Sheet).Where(s => s != null)).SelectMany(s => s.Problems())) yield return problem;
        }
    }

    // 이름으로 다시 찾을 수 있는 목록(판의 데이터에 없는 것 — 도전과제 · 접속한 사람 …).
    interface IHubList
    {
        Type Type { get; }
        bool Closed { get; }   // 누를 것이 없다
        object Find(string id);
    }

    public sealed class HubArea
    {
        readonly HubBoard _board;
        readonly Func<bool> _when;
        readonly List<Action> _ticks = new List<Action>();
        readonly VisualElement _counts = HubUi.Box("hub-stats"), _body;
        readonly HubFold _fold;
        internal readonly VisualElement Root = HubUi.Box("hub-area");
        internal readonly List<IHubList> Lists = new List<IHubList>();
        internal readonly string Title;
        internal int Mains, Counts, Lines;
        internal readonly bool Shared;
        internal bool IsFlow;

        internal HubArea(HubBoard board, string title, Func<bool> when, bool open, Func<string> brief)
        {
            _board = board;
            _when = when;
            Shared = board.Shared;
            Title = title;
            if (title.Length == 0) { Root.Add(_body = HubUi.Box("hub-area__plain")); return; }
            _fold = new HubFold(title, title, open, brief, Read, "hub-area__head");
            _body = _fold.Body;
            Root.Add(_fold);
        }

        internal bool Shown => _when == null || Safe(_when, false);

        internal void Tick()
        {
            var shown = Shown;
            Root.Show(shown);
            if (!shown) return;
            if (_fold != null) _fold.Tick(); else Read();
        }

        void Read() { foreach (var tick in _ticks) tick(); }

        // 이 구역에 보이는 것을 글로(접혀 있어도). 한 줄 = 이름 값 — AI가 플레이하며 읽는다(PlaySight).
        internal List<string> Words()
        {
            Read();
            var lines = new List<string>();
            var loose = new List<string>();
            void Flush() { if (loose.Count > 0) lines.Add(string.Join(" ", loose)); loose.Clear(); }
            void Walk(VisualElement at)
            {
                foreach (var one in at.Children())
                {
                    if (one.style.display == DisplayStyle.None || one is HubButtons) continue;
                    if (one.ClassListContains("hub-row") || one.ClassListContains("hub-fact") || one.ClassListContains("hub-stat") || one.ClassListContains("hub-frame"))
                    {
                        Flush();
                        var words = one.Query<TextElement>().ToList().Select(t => t.text).Where(t => !string.IsNullOrEmpty(t));
                        lines.Add(string.Join(" ", one.ClassListContains("hub-stat") ? words.Reverse() : words));
                    }
                    else if (one is TextElement text && !(one is Button && !one.ClassListContains("hub-edit"))) { if (!string.IsNullOrEmpty(text.text)) loose.Add(text.text); }
                    else Walk(one);
                }
            }
            Walk(_body);
            Flush();
            return lines;
        }

        // 한 항목이 실패해도 나머지는 보인다.
        internal static T Safe<T>(Func<T> read, T otherwise)
        {
            try { return read(); }
            catch (Exception) { return otherwise; }
        }

        void Put(HubPiece piece)
        {
            _body.Add(piece.View);
            _ticks.Add(piece.Tick);
        }

        // 값의 성질로 고르는 것(Line · Gauge …)으로는 보일 수 없는 공용의 그림(소리).
        internal HubArea View(VisualElement view, Action tick)
        {
            _body.Add(view);
            _ticks.Add(tick);
            return this;
        }

        public HubArea Main(string name, Func<string> value, Func<string> note = null, Func<HubValue> edit = null)
        {
            Mains++;
            _body.Add(HubUi.Text(name, "hub-dim"));
            var put = HubPiece.Put(_board.Host, _body, _body, value, edit, "hub-big");
            _ticks.Add(() => put());
            if (note == null) return this;
            var under = HubUi.Text("", "hub-dim hub-main__note");
            _body.Add(under);
            _ticks.Add(() => under.text = Safe(note, ""));
            return this;
        }

        // 센 수라 고칠 수 없다. alarm = 눈에 띄어야 할 때 참(빨강). 늘 띄우지 않는다.
        public HubArea Count(string name, Func<double> value, Func<bool> alarm = null)
        {
            if (Counts++ == 0) _body.Add(_counts);
            var number = HubUi.Text("", "hub-stat__value");
            _counts.Add(HubUi.Box("hub-stat", number, HubUi.Text(name, "hub-dim")));
            _ticks.Add(() =>
            {
                number.text = Safe(() => HubValues.Text(value()), "—");
                number.EnableInClassList("hub-bad", alarm != null && Safe(alarm, false));
            });
            return this;
        }

        // warn = 거의 바닥나면 경고 색으로(얼마나 했는지를 보이는 막대는 끈다).
        public HubArea Gauge(string name, Func<double> now, Func<double> max, Func<HubValue> edit = null, bool warn = true)
        {
            Lines++;
            Put(HubPiece.Gauge(_board.Host, name, now, max, edit, warn));
            return this;
        }

        public HubArea Trend(string name, Func<double> value)
        {
            var text = HubUi.Text("", "hub-frame__value");
            var spark = new HubSpark();
            _body.Add(HubUi.Box("hub-frame", HubUi.Box("", HubUi.Text(name, "hub-dim"), text), spark));
            var next = 0.0;
            _ticks.Add(() =>
            {
                if (EditorApplication.timeSinceStartup < next) return;
                next = EditorApplication.timeSinceStartup + 0.5;
                var now = Safe(value, double.NaN);
                if (double.IsNaN(now)) { text.text = "—"; return; }
                text.text = HubValues.Text(Math.Round(now, now >= 100 ? 0 : 1));
                spark.Push((float)now);
            });
            return this;
        }

        public HubArea Line(string name, Func<string> value, bool copy = false, Func<HubValue> edit = null)
        {
            Lines++;
            if (!copy) { Put(HubPiece.Fact(_board.Host, name, value, edit)); return this; }
            var text = HubUi.Text("", "hub-fact__value");
            var button = HubUi.Button("", () => { EditorGUIUtility.systemCopyBuffer = text.text; _board.Host.Tell($"{name}을(를) 복사했습니다."); }, "hub-row hub-fact", "누르면 복사합니다.");
            button.Add(HubUi.Text(name, "hub-dim hub-fact__name"));
            button.Add(text);
            _body.Add(button);
            _ticks.Add(() => button.Show((text.text = Safe(value, "—")).Length > 0));
            return this;
        }

        // 객체 목록. list는 급한 것 · 가까운 것부터. summary = 어느 것을 열지 고르게 하는 값 하나둘.
        // name = 줄의 이름(없으면 그 갈래의 이름). id = 판의 데이터에 없는 것을 다시 찾을 이름.
        public HubArea Objects<T>(Func<IEnumerable<T>> list, Func<T, string> summary = null, int most = 6, Func<T, string> name = null, Func<T, string> id = null) where T : class
        {
            var view = new HubObjects<T>(_board.Host, Title, list, summary, most, name, id);
            Lists.Add(view);
            _body.Add(view);
            _ticks.Add(view.Tick);
            return this;
        }

        // 하나뿐이고 속성이 여럿인 것. sheet가 없으면 그 갈래(Of)의 것으로 보인다. 없을 때(null)는 줄이 숨는다.
        // 한 데이터를 여러 창으로 나눠 적으면(런 · 맵), 아무 데도 적지 않은 칸은 먼저 적은 창에 접혀 나온다.
        public HubArea Sheet<T>(string name, Func<T> of, Func<string> brief = null, Action<HubSheet<T>> sheet = null) where T : class
        {
            var one = new HubBoard.One { Name = name, Type = typeof(T), Of = of };
            if (sheet != null)
            {
                var made = new HubSheet<T>(name, _ => name);
                sheet(made);
                one.Sheet = made;
            }
            _board.Ones.Add(one);
            var note = HubUi.Text("", "hub-dim hub-object__summary hub-one");
            Button row = null;
            row = HubUi.Button("", () => _board.Host.OpenSheet(HubSubject.One + name, row), "hub-row");
            row.name = "hub-object";
            row.Add(HubUi.Text(name, "hub-object__name hub-one"));
            row.Add(note);
            _body.Add(row);
            _ticks.Add(() =>
            {
                var there = Safe(of, null) != null;
                row.Show(there);
                if (!there) return;
                note.text = brief == null ? "" : Safe(brief, "");
                row.EnableInClassList("hub-row--on", HubSheetWindow.Shows(HubSubject.One + name));
            });
            return this;
        }

        internal HubArea Tree(Func<List<HubNode>> read)
        {
            var view = new HubTree(_board.Host, read);
            _body.Add(view);
            _ticks.Add(() => view.Tick());
            return this;
        }

        // 이 구역을 보며 쓰는 명령(이름으로 가리킨다 — 명령 자체는 HubProject.Commands에 하나만 둔다). 별을 달아 맨 위에 나온 것은 되풀이하지 않는다.
        public HubArea Buttons(params string[] names)
        {
            var view = new HubButtons(_board.Host, () => names.Select(n => HubCommands.All().FirstOrDefault(c => c.Key == n)).Where(c => c != null && !HubCommands.IsPinned(c)));
            _body.Add(view);
            _ticks.Add(view.Tick);
            return this;
        }
    }

    // 객체의 이름을 한 줄씩. 누르면 상세 창이 뜬다. 이름과 요약이 똑같은 것은 한 줄로 묶고("큰 더미 × 18"), 누르면 하나씩 푼다.
    sealed class HubObjects<T> : VisualElement, IHubList where T : class
    {
        sealed class Row
        {
            public Button Head;
            public Label Name, Summary;
            public T Item;
            public string Look;
            public int Many;
        }

        readonly IHubHost _host;
        readonly string _at;
        readonly Func<IEnumerable<T>> _list;
        readonly Func<T, string> _summary, _name, _id;
        readonly int _most;
        readonly bool _each;   // 이름이 같아도 묶지 않는다(DB의 항목은 저마다 다른 것이다)
        readonly Dictionary<string, Row> _rows = new Dictionary<string, Row>();
        readonly HashSet<string> _loose = new HashSet<string>();   // 풀어 놓은 묶음
        readonly HubRows _box;
        readonly Button _rest;
        bool _all;

        public Type Type => typeof(T);
        public bool Closed => _id != null && HubBoard.Known.SheetOf(typeof(T)) == null;
        public object Find(string id) => _list().FirstOrDefault(x => KeyOf(x) == id);

        public HubObjects(IHubHost host, string at, Func<IEnumerable<T>> list, Func<T, string> summary, int most, Func<T, string> name = null, Func<T, string> id = null, bool two = false, bool each = false)
        {
            _each = each;
            _box = new HubRows(two);
            _host = host;
            _at = at;
            _list = list;
            _summary = summary;
            _most = most;
            _name = name;
            _id = id;
            _rest = HubUi.Button("", () => { if (_all || _loose.Count > 0) { _all = false; _loose.Clear(); } else _all = true; Tick(); }, "hub-button--quiet hub-commands__more");
            Add(_box);
            Add(_rest);
        }

        // 그 객체를 다시 알아보는 표(판이 새것으로 바뀌어도 줄이 그대로 남게).
        string KeyOf(T item) => _id != null ? _id(item) : item as string ?? HubValues.IdOf(item) ?? "~" + RuntimeHelpers.GetHashCode(item);
        string NameOf(T item) => _name != null ? _name(item) : HubBoard.Known.SheetOf(item.GetType())?.Name(item) ?? (item is string id ? Texts.NameOf(id) : HubValues.TitleOf(item) is var title && title.Length > 0 ? title : HubValues.IdOf(item) ?? "이름 없음");

        public void Tick()
        {
            var everyone = HubArea.Safe(() => _list().Where(x => x != null).ToList(), new List<T>());
            var looks = everyone.Select(x => (item: x, name: HubArea.Safe(() => NameOf(x), "—"), note: _summary == null ? "" : HubArea.Safe(() => _summary(x), ""))).ToList();
            var many = looks.GroupBy(l => l.name + "\n" + l.note).ToDictionary(g => g.Key, g => g.Count());
            var shown = new List<(string key, T item, string name, string note, string look, int many)>();
            var seen = new HashSet<string>();
            foreach (var (item, name, note) in looks)
            {
                var look = name + "\n" + note;
                var each = _each || _all || _loose.Contains(look);
                if (!each && !seen.Add(look)) continue;
                var alone = each && many[look] > 1 && !(item is string) && (item is GameData entry ? entry.Id : HubValues.IdOf(item)) is string id ? " " + id : "";   // 풀어 놓으면 무엇이 무엇인지 번호로
                shown.Add((KeyOf(item), item, name + alone, note, look, each ? 1 : many[look]));
            }
            var cut = !_all && _loose.Count == 0 && shown.Count > _most;
            if (cut) shown = shown.Take(_most).ToList();
            // 같은 것이 두 번 든 목록(효과 둘 등)도 줄마다 하나씩.
            var keys = new List<string>();
            foreach (var one in shown) { var key = one.key; for (int n = 2; keys.Contains(key); n++) key = one.key + "#" + n; keys.Add(key); }
            foreach (var gone in _rows.Keys.Where(k => !keys.Contains(k)).ToList()) { _rows[gone].Head.RemoveFromHierarchy(); _rows.Remove(gone); }
            for (int i = 0; i < shown.Count; i++)
            {
                if (!_rows.TryGetValue(keys[i], out var row)) _rows[keys[i]] = row = Make(shown[i].key);
                row.Item = shown[i].item;
                row.Look = shown[i].look;
                row.Many = shown[i].many;
                row.Name.text = shown[i].name + (row.Many > 1 ? $" × {row.Many}" : "");
                row.Summary.text = shown[i].note;
                row.Head.EnableInClassList("hub-row--on", HubSheetWindow.Shows(row.Item));
            }
            _box.Set(keys.Select(k => _rows[k].Head));
            _rest.Show(cut || _all && everyone.Count > _most || _loose.Count > 0);
            _rest.text = cut ? $"모두 보기 ({everyone.Count})" : "접기";
        }

        Row Make(string key)
        {
            var row = new Row { Name = HubUi.Text("", "hub-object__name hub-one"), Summary = HubUi.Text("", "hub-dim hub-object__summary hub-one") };
            row.Head = HubUi.Button("", () => Open(row, key), "hub-row");
            row.Head.name = "hub-object";
            row.Head.Add(row.Name);
            row.Head.Add(row.Summary);
            if (Closed) row.Head.AddToClassList("hub-row--still");
            row.Head.RegisterCallback<PointerEnterEvent>(_ => HubScene.Point(HubValues.IdOf(row.Item)));   // 화면의 어느 것인지 테두리로
            row.Head.RegisterCallback<PointerLeaveEvent>(_ => HubScene.Point(null));
            return row;
        }

        void Open(Row row, string key)
        {
            if (Closed) return;
            if (row.Many > 1 && !(row.Item is string)) { _loose.Add(row.Look); Tick(); return; }
            var at = HubSubject.KeyOf(row.Item) ?? (_id != null && _at.Length > 0 ? HubSubject.Listed + _at + "\n" + key : null);
            if (at == null) _host.Tell("따로 볼 속성이 없습니다.", true); else _host.OpenSheet(at, row.Head);
            Tick();
        }
    }

    // ── '지금' 칸 ─────────────────────────────────────────────
    public sealed class HubNowPanel : HubPanel
    {
        public override string Name => "지금";

        HubWindow _window;
        HubBoard _board;
        VisualElement _off, _none, _on;
        Button _pick;
        HubButtons _often;
        HubValueSearch _values;
        GameObject _selected;

        public override void Build(VisualElement root, HubWindow window)
        {
            _window = window;
            var project = HubProject.Current;

            _off = HubUi.Box("hub-off", HubUi.Text("게임이 꺼져 있습니다", "hub-off__title"), HubUi.Text("켜면 이 게임의 흐름과 객체를 여기서 봅니다. DB의 숫자는 꺼져 있어도 아래에서 찾아 고칩니다.", "hub-dim"));
            var starts = HubUi.Box("hub-card__buttons");
            foreach (var command in project.Commands.Where(c => c.WhenOff && c.Inputs == null).Take(2))
                starts.Add(HubUi.Button(command.Name, () => window.Run(command), starts.childCount == 0 ? "hub-button--main" : "", command.Note));
            starts.Add(HubUi.Button("게임 켜기", EditorApplication.EnterPlaymode, starts.childCount == 0 ? "hub-button--main" : ""));
            _off.Add(starts);
            _none = HubUi.Box("hub-off", HubUi.Text("아직 정한 항목이 없습니다", "hub-off__title"), HubUi.Text("보고 싶은 것을 대화로 말하면 AI가 여기에 넣습니다. 그 전에도 아래에서 모든 값을 찾아볼 수 있습니다.", "hub-dim"));

            _pick = HubUi.Button("", Pick, "hub-button--small", "누른 뒤 게임 화면의 몹 · 상자 · 칸을 누르면 그 객체의 상세 창이 뜹니다. Scene 창에서 골라도 됩니다.");
            _pick.name = "hub-pick-scene";
            _often = new HubButtons(window, HubCommands.Pinned) { Tail = _pick };
            _board = new HubBoard(window);
            project.Board(_board);
            if (!project.Empty && !_board.Areas.Any(a => a.IsFlow)) Debug.LogWarning("[통합 모니터] 흐름(Flow)이 없습니다.");
            foreach (var problem in _board.Problems()) Debug.LogWarning("[통합 모니터] " + problem);
            HubShared.Board(_board);
            _values = new HubValueSearch(window);

            // 차례: 흐름 → 자주 쓰는 명령 → 늘 보는 값 → 객체 → 모든 값.
            _on = new VisualElement();
            foreach (var area in _board.Areas.Where(a => a.IsFlow)) _on.Add(area.Root);
            _on.Add(_often);
            _on.Add(_values.Pinned);
            foreach (var area in _board.Areas.Where(a => !a.IsFlow)) _on.Add(area.Root);
            root.Add(_off);
            root.Add(_none);
            root.Add(_on);
            root.Add(_values);
        }

        void Pick()
        {
            if (HubScene.Picking) { HubScene.Stop(); return; }
            _window.Run(new HubCommand { Name = "게임 화면에서 찍기", Run = () => HubScene.Pick(_window.Select) });
        }

        // Scene 창에서 고른 오브젝트를 따라간다: 이 칸을 보고 있거나 상세 창을 띄워 두었을 때만.
        public override void Watch()
        {
            if (Selection.activeGameObject == _selected) return;
            _selected = Selection.activeGameObject;
            if (HubSession.View != null && (_window.Shows(this) || HubSheetWindow.Loose != null) && HubScene.IdOf(_selected) is string id) _window.Select(id);
        }

        public override void Tick()
        {
            var on = HubSession.View != null;
            _off.Show(!on);
            _none.Show(on && HubProject.Current.Empty);
            _on.Show(on);
            _values.Tick();
            if (!on) return;
            _pick.text = HubScene.Picking ? "찍는 중 — 게임 화면에서 누르세요(그만)" : "게임 화면에서 찍기";
            _pick.EnableInClassList("hub-button--on", HubScene.Picking);
            _often.Tick();
            foreach (var area in _board.Areas) area.Tick();
        }
    }
}
