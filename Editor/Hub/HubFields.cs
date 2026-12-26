// 통합 모니터 › 값의 줄과 속성 나무. 데이터의 모양을 코드에서 읽어 그리므로, 시스템이 새 칸을 만들면 저절로 나온다.
//   HubValueBox  값을 보이는 단추 — 누르면 그 자리에서 고친다
//   HubValueRow  값 한 줄 — 이름을 누르면 원래 값(DB) · 보정 · 가리키는 항목과 프리팹
//   HubTree      한 자리의 안쪽을 한 단계씩 펼친다
//   HubLinks     이어진 것(DB 항목 · 판의 객체)의 이름과 그것으로 가는 단추(↗)
//   HubValueSearch 늘 보는 값 · 찾기 · 판의 모든 값
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using GBible.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace GBible.EditorTools
{
    // 글처럼 보이다가 마우스를 올리면 밑줄이 드러난다. 켜짐은 누르면 바뀌고, 정해진 것 가운데 고르는 값은 아래에 펼치고, 나머지는 적고 Enter.
    sealed class HubValueBox : VisualElement
    {
        readonly IHubHost _host;
        readonly Func<HubValue> _of;
        readonly Func<string> _text;
        readonly Button _show;
        TextField _field;
        public readonly VisualElement Below = new VisualElement();   // 고를 것이 펼쳐지는 자리. 줄의 아래에 둔다

        public HubValueBox(IHubHost host, Func<HubValue> of, Func<string> text, string look = "hub-value__now hub-edit", bool can = true)
        {
            _host = host;
            _of = of;
            _text = text;
            AddToClassList("hub-value__box");
            _show = HubUi.Button("", Edit, look, can ? "누르면 고칩니다." : null);
            _show.name = "hub-value-now";
            _show.SetEnabled(can);
            Add(_show);
        }

        public string Tick()
        {
            var text = HubArea.Safe(_text, "지금 없음") ?? "";
            if (_field == null) _show.text = text;
            return text;
        }

        void Edit()
        {
            if (Below.childCount > 0) { Below.Clear(); return; }
            var value = HubArea.Safe(_of, null);
            if (value?.Set == null) { _host.Tell("지금은 고칠 수 없는 값입니다.", true); return; }
            var now = HubArea.Safe(value.Get, null);
            if (value.Type == typeof(bool)) { Commit(value, !(now is true)); return; }
            var choices = Choices(value);
            if (choices != null)
            {
                Below.Add(HubPick.Rows(choices, now?.ToString() ?? "", id => { Below.Clear(); Commit(value, id); }));
                return;
            }
            var was = HubValues.Raw(now);
            _field = new TextField { value = was };
            _field.AddToClassList("hub-field");
            _field.AddToClassList("hub-value__edit");
            _show.Show(false);
            Add(_field);
            _field.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode == KeyCode.Escape) Close();
                else if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) { var text = _field.value.Trim(); Close(); if (text != was) Commit(value, text); }
                else return;
                e.StopPropagation();
            }, TrickleDown.TrickleDown);
            _field.RegisterCallback<FocusOutEvent>(_ => Close());   // 밖을 누르면 고치지 않고 닫는다(잘못 고치지 않게 Enter로만)
            _field.schedule.Execute(() => { _field?.Focus(); _field?.SelectAll(); });
        }

        static List<(string id, string name)> Choices(HubValue value)
        {
            if (value.Type.IsEnum) return Enum.GetValues(value.Type).Cast<Enum>().Select(e => (e.ToString(), HubValues.EnumWord(e))).ToList();
            if (value.Type != typeof(string) || !HubSources.Picks(value.Field)) return null;
            var all = HubSources.Choices(value.Field).ToList();
            if ((Attribute.GetCustomAttribute(value.Field, typeof(DataRefAttribute)) as DataRefAttribute)?.Optional != false && !value.InList) all.Insert(0, ("", "비우기"));
            return all;
        }

        void Close()
        {
            var field = _field;
            _field = null;
            if (field == null) return;
            field.RemoveFromHierarchy();
            _show.Show(true);
        }

        void Commit(HubValue value, object to)
        {
            _host.Run(new HubCommand { Group = "값", Name = value.Name + (!value.Stored ? " 고침" : value.Path[0] == '%' ? " 고침 · 프리팹에 저장" : " 고침 · DB에 저장"), Warning = () => "", Run = () => value.Set(to is string text && value.Type != typeof(string) ? HubValues.Parse(text, value.Type) : to) });
            Tick();
        }
    }

    sealed class HubValueRow : VisualElement
    {
        const string Pins = "Values";
        public static string[] Pinned => HubStore.List(Pins, Array.Empty<string>());
        public static void Pin(string path) => HubStore.Toggle(Pins, Array.Empty<string>(), path);

        readonly IHubHost _host;
        readonly HubValue _value;
        readonly HubValueBox _box;
        readonly Button _hint, _star;
        readonly VisualElement _arrow;
        readonly Label _note = HubUi.Text("", "hub-dim hub-one hub-value__note");
        public string Note { set { _note.text = value ?? ""; _note.Show(_note.text.Length > 0); } }   // 값 앞의 한마디(단위 · 확률)
        readonly (string name, Action run)? _first;
        readonly VisualElement _detail = HubUi.Box("hub-value__detail");
        HubValueRow _origin;

        // where = 어디의 값인지 함께 보인다(찾은 것 · 별을 단 것). plain = 펼치는 세부와 별이 없는 줄. drop = 목록에서 빼기. first = 상세 창에서 먼저 보이게 하거나 빼는 단추. listed = 별을 이름 옆에 둔다(값이 위아래 줄과 오른쪽 끝을 맞추게).
        public HubValueRow(IHubHost host, HubValue value, bool where = false, bool plain = false, Action drop = null, string name = null, (string name, Action run)? first = null, bool listed = false)
        {
            _first = first;
            _host = host;
            _value = value;
            var title = HubUi.Button("", plain ? null : (Action)Toggle, "hub-value__name", value.Label + "\n" + value.Path);
            title.name = "hub-value-name";
            title.Add(HubUi.Text(name ?? value.Name, "hub-one"));
            var end = value.Label.LastIndexOf(" › ", StringComparison.Ordinal);
            if (where) title.Add(HubUi.Text(name != null ? value.Label : end < 0 ? "" : value.Label.Substring(0, end), "hub-dim hub-one hub-value__where"));
            _hint = HubUi.Button("", Restore, "hub-value__hint", "누르면 고치기 전 값으로 되돌립니다.");
            _box = new HubValueBox(host, () => value, () => value.Now() is var (there, now) && there ? HubValues.Show(now, value.Field) : "지금 없음", can: value.Set != null);
            var line = HubUi.Box("hub-value", title, _note, _hint, _box);
            Note = "";
            if (value.Type == typeof(string) || typeof(GameData).IsAssignableFrom(value.Type)) line.Add(_arrow = HubLinks.Arrow(host, () => value.Get() is var now && HubLinks.Points(value.Field, now) ? HubSubject.KeyOf(now) : null, this));
            if (drop != null) line.Add(HubUi.Button("×", drop, "hub-star", "목록에서 빼기"));
            if (!plain && !(host is HubSheetWindow))   // 상세 창에서는 줄이 깨끗하게, 이름을 눌렀을 때 나온다
            {
                _star = HubUi.Button("", () => { Pin(value.Path); Star(); }, "hub-star");
                line.Insert(listed ? 1 : line.childCount, _star);
                Star();
            }
            Add(line);
            Add(_box.Below);
            Add(_detail);
            Tick();
        }

        void Star()
        {
            var on = Array.IndexOf(Pinned, _value.Path) >= 0;
            _star.text = on ? "★" : "☆";
            _star.EnableInClassList("hub-star--on", on);
            _star.tooltip = on ? "늘 보는 값에서 빼기" : "늘 보는 값에 두기";
        }

        public void Tick()
        {
            _box.Tick();
            var edited = HubEdits.Find(HubSession.View, _value.Path, out var before);
            _hint.text = edited ? "원래 " + HubValues.Show(before, _value.Field) : HubArea.Safe(Final, "");
            _hint.Show(_hint.text.Length > 0);
            _hint.SetEnabled(edited);
            _arrow?.Show(HubArea.Safe(() => HubLinks.Points(_value.Field, _value.Get()), false));
            _origin?.Tick();
        }

        // 보정이 붙은 뒤의 값(버프 · 장비). 보정이 없으면 빈 글.
        string Final()
        {
            var game = HubSession.View?.Game;
            if (game == null || Owner() is not object owner || !game.Modifiers(owner, _value.Field.Name).Any()) return "";
            return "→ " + HubValues.Text(game.Attribute(owner, _value.Field.Name));
        }

        // 보정이 붙을 수 있는 칸이면 그 객체.
        object Owner() => _value.Stored || _value.InList || _value.Field == null || !HubValues.IsNumber(_value.Type) || _value.Owner() is not object owner || HubValues.IdOf(owner) == null ? null : owner;

        void Restore()
        {
            if (HubEdits.Find(HubSession.View, _value.Path, out var before)) Set("고치기 전 값으로", before);
        }

        void Set(string what, object to) => _host.Run(new HubCommand { Name = _value.Name + " " + what, Warning = () => "", Run = () => _value.Set(HubValues.IsNumber(_value.Type) ? Convert.ChangeType(to, _value.Type, CultureInfo.InvariantCulture) : to) });

        void Toggle()
        {
            _origin = null;
            if (_detail.childCount > 0) { _detail.Clear(); return; }
            var now = HubArea.Safe(_value.Get, null);
            var owner = HubArea.Safe(() => _value.Owner(), null);
            if (HubArea.Safe(Owner, null) is object unit)
                foreach (var m in HubSession.View.Game.Modifiers(unit, _value.Field.Name))
                    _detail.Add(HubUi.Box("hub-fact", HubUi.Text("보정", "hub-dim hub-fact__name"), HubUi.Text($"{HubValues.EnumWord(m.kind)} {HubValues.Text(m.value)} · {(string.IsNullOrEmpty(m.source) ? "출처 없음" : Texts.NameOf(m.source))}", "hub-fact__value")));
            var origin = _value.Stored || _value.InList ? null : HubArea.Safe(() => HubSources.Original(owner, _value.Field), null);
            if (origin != null) _detail.Add(_origin = new HubValueRow(_host, origin, true, true, name: "원래 값(DB)"));

            var buttons = new HubGrid();
            void Button(string text, Action click, string tip = null) => buttons.Add(HubUi.Button(text, click, "hub-button--small", tip));
            if (_value.Set != null && origin != null) Button("원래 값으로", () => Set("원래 값으로", origin.Get()));
            else if (_value.Set != null && !_value.Stored && !_value.InList && HubSources.First(owner, _value.Field, out var first) && !Equals(first, now)) Button($"처음 값으로({HubValues.Show(first, _value.Field)})", () => Set("처음 값으로", first));
            if (now is UnityEngine.Object asset && asset != null && !(asset is GameData)) Button("열기", () => HubSources.Open(asset));
            // 그 값이 든 DB 항목(원래 값이 있으면 원래 값의 항목).
            var from = _value.Stored ? _value.Path : origin?.Path;
            if (from != null && HubSources.Entry(from.Substring(1, from.IndexOf(':') - 1)) is GameData home && !HubSheetWindow.Shows("@" + home.Id)) Button(HubSources.NameOf(home) + " ↗", () => _host.OpenSheet("@" + home.Id, this), "그 DB 항목의 창을 엽니다.");
            if (_first is var (called, run)) Button(called, run, "이 갈래의 상세 창 모두에 적용됩니다.");
            if (_star == null && _host is HubSheetWindow) Button(Array.IndexOf(Pinned, _value.Path) >= 0 ? "늘 보는 값에서 빼기" : "늘 보는 값에 두기", () => { Pin(_value.Path); _detail.Clear(); Toggle(); }, "통합 모니터의 '지금' 칸 위쪽에 늘 보입니다.");
            buttons.Add(HubUi.Button("대화에 붙이기", () => _host.Attach(new HubAttachment { title = _value.Name, text = $"{_value.Label} = {HubValues.Show(_value.Get(), _value.Field)}\n{_value.Path}" }), "hub-button--quiet hub-button--small"));
            _detail.Add(buttons);
        }
    }

    // 이어진 것: 부르는 이름, 그것의 창을 여는 단추(↗), DB 항목이 쓰는 프리팹과 에셋.
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    static class HubLinks
    {
        const int Most = 6;

        // 그 값이 DB 항목이나 판의 객체를 가리키나.
        public static bool Points(FieldInfo field, object value) => value is GameData data ? data != null : value is string id && id.Length > 0 && field?.Name != "id" && (HubSources.Refers(field) ? HubSources.Entry(id) != null : Known(id));

        static HashSet<string> _ids;
        static GameSession _session;
        static double _next;

        // 판에 그 id의 객체가 있나. 모두 훑는 일이라 몇 초에 한 번만 다시 본다.
        static bool Known(string id)
        {
            var session = HubSession.View;
            if (session == null) return false;
            if (_ids == null || session != _session || EditorApplication.timeSinceStartup > _next)
            {
                _session = session;
                _ids = HubValues.Ids(session);
                _next = EditorApplication.timeSinceStartup + 5;
            }
            return _ids.Contains(id);
        }

        // 그것을 부르는 이름: 갈래에 적은 이름 → 원본의 이름 → id.
        public static string NameOf(object item)
        {
            if (item == null) return "";
            if (item is GameData entry) return HubSources.NameOf(entry);
            if (item is string id)
            {
                if (id.Length == 0) return "";
                if (HubSources.Entry(id) != null) return HubSources.NameOf(id);
                return HubValues.PathById(HubSession.View, id) is string path && HubValues.ItemAt(HubSession.View, path) is object found ? NameOf(found) : id;
            }
            var title = HubBoard.Known.SheetOf(item.GetType())?.Name(item) ?? HubValues.TitleOf(item);
            return title.Length > 0 ? title : HubValues.IdOf(item) ?? "이름 없음";
        }

        public static VisualElement Arrow(IHubHost host, Func<string> key, VisualElement from)
        {
            var button = HubUi.Button("↗", () => { if (HubArea.Safe(key, null) is string to) host.OpenSheet(to, from); else host.Tell("그것은 지금 없습니다.", true); }, "hub-star hub-arrow", "이어진 것의 창을 엽니다.");
            button.name = "hub-arrow";
            return button;
        }

        public static void Entry(IHubHost host, VisualElement to, GameData entry)
        {
            if (entry == null) return;
            // 결과를 코드로 쓴 항목은 창에 보이는 결과가 돌지 않으므로 알린다.
            foreach (var code in BoundOutcomes.For(entry.Id).Where(c => c.IsOutcome))
            {
                var bound = HubUi.Button("코드로 쓴 결과 · " + code.Name, () => HubSources.OpenCode(code.Type), "hub-button--small", "이 항목은 결과 칸 대신 이 코드가 돕니다. 누르면 파일을 엽니다.");
                bound.name = "hub-bound";
                to.Add(bound);
            }
            foreach (var (name, asset) in HubSources.Assets(HubSources.Body(entry)).Concat(HubArea.Safe(() => HubProject.Current.Assets(entry).ToList(), new List<(string, UnityEngine.Object)>())).Where(a => a.Item2 != null).GroupBy(a => a.Item2).Select(g => g.First()).Take(Most))
            {
                // 이 프로젝트의 프리팹은 같은 모양의 상세 창으로, 나머지 에셋은 Unity가 여는 대로.
                Button link = null;
                link = HubUi.Button(name, () =>
                {
                    if (asset is GameObject prefab && HubPrefabs.KeyOf(prefab) is string key && HubPrefabs.All.Any(p => "%" + p.Guid == key)) host.OpenSheet(key, link);
                    else HubSources.Open(asset);
                }, "hub-button--small", AssetDatabase.GetAssetPath(asset));
                to.Add(link);
            }
        }
    }

    sealed class HubTree : VisualElement
    {
        const int First = 12;   // 목록은 처음에 이만큼만
        static readonly HashSet<string> Opened = new HashSet<string>();   // 펼쳐 둔 자리
        public Func<HubNode, (string name, Action run)?> Front;            // 상세 창에서 먼저 보이게 하는 단추
        public Func<HubNode, bool> Pick;                                   // 보일 것(다른 자리에 이미 나온 칸을 뺀다). 안쪽까지 이어진다

        sealed class Twig
        {
            public VisualElement View;
            public Action Tick;
            public Action<HubNode> Set;
            public bool Leaf;
        }

        readonly IHubHost _host;
        readonly Func<List<HubNode>> _read;
        readonly HubRows _box, _under;   // 두 줄로 놓을 때: 값은 _box에 좌우 두 줄, 펼치는 것은 _under에 전체 너비로(그 안이 다시 두 줄)
        readonly Button _rest;
        readonly Dictionary<string, Twig> _twigs = new Dictionary<string, Twig>();
        bool _all;
        double _next;

        public HubTree(IHubHost host, Func<List<HubNode>> read, bool two = false)
        {
            _host = host;
            _read = read;
            _box = new HubRows(two);
            if (two) _under = new HubRows();
            _rest = HubUi.Button("", () => { _all = !_all; Tick(true); }, "hub-button--quiet hub-commands__more");
            Add(_box);
            if (two) Add(_under);
            Add(_rest);
        }

        // 값은 부를 때마다, 무엇이 있나는 1초마다 다시 읽는다.
        public void Tick(bool now = false)
        {
            if (now || EditorApplication.timeSinceStartup >= _next) Read();
            foreach (var twig in _twigs.Values) twig.Tick();
        }

        void Read()
        {
            _next = EditorApplication.timeSinceStartup + 1;
            var nodes = HubArea.Safe(_read, null) ?? new List<HubNode>();
            if (Pick != null) nodes = nodes.Where(Pick).ToList();
            var cut = !_all && nodes.Count > First && nodes[0].InList;
            var shown = cut ? nodes.Where((n, i) => i < First || Opened.Contains(n.Path)).ToList() : nodes;
            var paths = shown.Select(n => n.Path).ToHashSet();
            foreach (var gone in _twigs.Keys.Where(k => !paths.Contains(k)).ToList()) { _twigs[gone].View.RemoveFromHierarchy(); _twigs.Remove(gone); }
            foreach (var node in shown)
            {
                if (_twigs.TryGetValue(node.Path, out var twig) && twig.Leaf != (node.Value != null)) { twig.View.RemoveFromHierarchy(); twig = null; }
                if (twig == null) _twigs[node.Path] = twig = node.Value != null ? Leaf(node) : Branch(node);
                twig.Set?.Invoke(node);
            }
            _rest.Show(_all || shown.Count < nodes.Count);
            _rest.text = _all ? "접기" : $"모두 보기 ({nodes.Count})";
            var twigs = shown.Select(n => _twigs[n.Path]).ToList();
            _box.Set(twigs.Where(t => _under == null || t.Leaf).Select(t => t.View));
            if (_under == null) return;
            _under.Set(twigs.Where(t => !t.Leaf).Select(t => t.View));
            _box.Show(twigs.Any(t => t.Leaf));
            _under.EnableInClassList("hub-tree__under", twigs.Any(t => t.Leaf) && twigs.Any(t => !t.Leaf));
        }

        Twig Leaf(HubNode node)
        {
            var row = new HubValueRow(_host, node.Value, drop: node.InList ? () => Drop(node) : (Action)null, first: Front?.Invoke(node));
            row.userData = node.Path;
            return new Twig { Leaf = true, View = row, Tick = row.Tick };
        }

        void Drop(HubNode node)
        {
            _host.Run(new HubCommand { Name = node.Name + " 빼기", Warning = () => "", Run = () => HubValues.Drop(HubSession.View, node.Path, node.Name) });
            Tick(true);
        }

        Twig Branch(HubNode node)
        {
            var path = node.Path;
            Label arrow = HubUi.Text("", "hub-dim hub-tree__arrow"), name = HubUi.Text("", "hub-one"), note = HubUi.Text("", "hub-dim hub-one hub-fold__brief");
            var head = HubUi.Button("", () => { if (!Opened.Remove(path)) Opened.Add(path); Tick(true); }, "hub-row hub-tree__head", path);
            head.name = "hub-tree-head";
            head.Add(arrow);
            head.Add(name);
            head.Add(note);
            var body = HubUi.Box("hub-tree__body");
            var view = HubUi.Box("", head, body);
            view.userData = path;
            Action inside = null;
            var now = node;
            return new Twig
            {
                View = view,
                Set = n =>
                {
                    now = n;
                    name.text = n.Name;
                    // 문장이 이름인 것(결과 · 조건)은 되풀이하지 않는다.
                    note.text = n.Item == null ? "비어 있음" : n.InList && HubValues.Sentence(n.Item) != null ? "" : n.Count >= 0 && !HubSubject.Saved(path) ? n.Count + "개" : HubArea.Safe(() => HubValues.Brief(n.Item, n.Field), "");
                    note.Show(note.text.Length > 0);
                    name.EnableInClassList("hub-grow", note.text.Length == 0);
                    name.EnableInClassList("hub-object__name", note.text.Length > 0);
                    head.tooltip = name.text + (note.text.Length > 0 ? "\n" + note.text : "") + "\n" + path;
                },
                Tick = () =>
                {
                    var open = Opened.Contains(path);
                    arrow.text = open ? "▾" : "▸";
                    body.Show(open);
                    if (!open) return;
                    inside ??= Inside(body, now);
                    inside();
                },
            };
        }

        // 펼친 안쪽을 to에 채운다. 돌려주는 것 = 보이는 동안 다시 읽기.
        public Action Inside(VisualElement to, HubNode node)
        {
            var path = node.Path;
            var stored = path[0] == '@' || path[0] == '%';   // DB와 프리팹은 값만 고친다. 객체를 더하고 빼는 것은 AI가 한다
            var links = new HubGrid();
            // 객체면 따로 볼 수 있다(목록 · 사전은 여기서 펼친다).
            if (!stored && node.Item != null && node.Count < 0 && !(node.Item is GameData)) links.Add(HubUi.Button("창으로 보기", () => _host.OpenSheet(path, links), "hub-button--small"));
            // 걸린 상태 효과 · 보정은 거는 쪽이 거둔다(목록에서 빼면 끝날 때의 일이 빠진다).
            if (!stored && node.InList && path[0] != '$') links.Add(HubUi.Button("목록에서 빼기", () => Drop(node), "hub-button--small"));
            var session = HubSession.View;
            if (session != null && session.Data.IsDefined(path) && path[0] != '$')
                links.Add(HubUi.Button("처음 값으로", () => _host.Run(new HubCommand { Name = node.Name + " 처음 값으로", Warning = () => $"'{node.Name}'의 모든 값이 처음으로 돌아갑니다", Run = () => HubValues.Reset(session, path) }), "hub-button--small"));
            if (links.Any) to.Add(links);
            var tree = new HubTree(_host, () => HubValues.Under(HubSession.View, path), _under != null) { Pick = Pick, Front = Front };
            to.Add(tree);
            if (Adder(node) is VisualElement add) to.Add(add);
            return () => tree.Tick();
        }

        // 글 · 수의 목록과 사전에는 더할 수 있다. 객체의 목록은 규칙대로 만들어야 하므로 명령이 맡는다.
        VisualElement Adder(HubNode node)
        {
            var type = node.Type;
            if (type == null) return null;
            HubInput[] inputs;
            Action<object, string[]> add;
            if (HubValues.Listing(type) is Type element)
            {
                inputs = new[] { new HubInput { Name = "더할 것", Choices = HubSources.Picks(node.Field) ? () => HubSources.Choices(node.Field) : (Func<IEnumerable<(string, string)>>)null } };
                add = (list, v) => ((IList)list).Add(HubValues.Parse(v[0], element));
            }
            else if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Dictionary<,>) && type.GetGenericArguments() is var pair && pair[0] == typeof(string) && HubValues.CanEdit(pair[1]))
            {
                inputs = new[] { new HubInput { Name = "이름" }, new HubInput { Name = "값" } };
                add = (map, v) => ((IDictionary)map)[v[0]] = HubValues.Parse(v[1], pair[1]);
            }
            else return null;
            var form = new VisualElement();
            var button = HubUi.Button("더하기", () =>
            {
                if (form.childCount > 0) { form.Clear(); return; }
                form.Add(HubCommands.Form(_host, new HubCommand { Name = node.Name + " 더하기", Inputs = inputs, RunWith = v => { HubValues.Change(HubSession.View, node.Path, node.Name + " 더하기", x => add(x, v)); form.schedule.Execute(() => Tick(true)); } }));
            }, "hub-button--quiet hub-button--small hub-tree__add");
            return HubUi.Box("", button, form);
        }
    }

    // 이름이 저마다 다른 값 여럿을 한 줄씩 — 그 자리에서 고친다(밸런싱 값 · 가중치 표의 무게).
    sealed class HubValueList : VisualElement
    {
        readonly IHubHost _host;
        readonly Func<IEnumerable<(string name, string at, string note)>> _read;
        readonly HubRows _box;
        readonly Dictionary<string, HubValueRow> _rows = new Dictionary<string, HubValueRow>();

        public HubValueList(IHubHost host, Func<IEnumerable<(string name, string at, string note)>> read, bool two)
        {
            _host = host;
            _read = read;
            Add(_box = new HubRows(two));
        }

        public void Tick()
        {
            var shown = new List<VisualElement>();
            var kept = new HashSet<string>();
            foreach (var (name, at, note) in HubArea.Safe(() => _read().ToList(), new List<(string name, string at, string note)>()))
            {
                var key = name + "\n" + at;
                if (!kept.Add(key)) continue;
                if (!_rows.TryGetValue(key, out var row))
                {
                    var value = HubArea.Safe(() => HubValues.Find(HubSession.View, at), null);
                    if (value == null) continue;
                    _rows[key] = row = new HubValueRow(_host, value, name: name, listed: true);
                }
                row.Note = note;
                row.Tick();
                shown.Add(row);
            }
            foreach (var gone in _rows.Keys.Where(k => !kept.Contains(k)).ToList()) _rows.Remove(gone);
            _box.Set(shown);
        }
    }

    // 늘 보는 값 · 찾기(판과 DB) · 판의 모든 값.
    sealed class HubValueSearch : VisualElement
    {
        const int Most = 30;

        readonly IHubHost _host;
        readonly TextField _search = new TextField();
        readonly VisualElement _found = new VisualElement();
        public readonly VisualElement Pinned = new VisualElement();   // '지금' 칸의 맨 위에 둔다
        readonly Label _note = HubUi.Text("", "hub-dim hub-side__empty");
        readonly HubFold _all;
        readonly List<HubValueRow> _pins = new List<HubValueRow>(), _rows = new List<HubValueRow>();
        GameSession _session;
        string _seen;

        public HubValueSearch(IHubHost host)
        {
            _host = host;
            var tree = new HubTree(host, () => HubSession.View == null ? null : HubValues.Tops(HubSession.View));
            _all = new HubFold("모든 값", "모든 값", false, () => "판의 데이터를 자리대로", () => tree.Tick(), "hub-area__head");
            _all.Body.Add(tree);
            _search.AddToClassList("hub-field");
            _search.name = "hub-value-search";
            _search.textEdition.placeholder = "값 찾기 — 판과 DB의 모든 값";
            _search.RegisterValueChangedCallback(_ => Search());
            Add(_search);
            Add(_note);
            Add(_found);
            Add(_all);
        }

        public void Tick()
        {
            var session = HubSession.View;
            var seen = string.Join("|", HubValueRow.Pinned);
            if (session != _session || seen != _seen)
            {
                _session = session;
                _seen = seen;
                DrawPinned();
                Search();
            }
            foreach (var row in _pins) row.Tick();
            foreach (var row in _rows) row.Tick();
            var all = _session != null && _search.value.Trim().Length == 0;
            _all.Show(all);
            if (all) _all.Tick();
        }

        void DrawPinned()
        {
            Pinned.Clear();
            _pins.Clear();
            var paths = HubValueRow.Pinned;
            if (paths.Length == 0) return;
            Pinned.Add(HubUi.Text("늘 보는 값", "hub-side__label"));
            foreach (var path in paths)
            {
                var value = HubArea.Safe(() => HubValues.Find(_session, path), null);
                if (value != null)
                {
                    var row = new HubValueRow(_host, value, true);
                    _pins.Add(row);
                    Pinned.Add(row);
                }
                // 지금 판에 없는 값(그 객체가 사라짐 등): 자리만 지키고 뺄 수 있게 한다.
                else Pinned.Add(HubUi.Box("hub-value", HubUi.Text(path, "hub-dim hub-grow hub-one"), HubUi.Text("지금 없음", "hub-dim"), HubUi.Button("★", () => { HubValueRow.Pin(path); Tick(); }, "hub-star hub-star--on")));
            }
        }

        void Search()
        {
            _found.Clear();
            _rows.Clear();
            _note.Show(false);
            var query = _search.value.Trim().ToLowerInvariant();
            if (query.Length == 0) return;
            var words = query.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            bool Fits(string text) => words.All(w => text.Contains(w));
            var live = _session == null ? new List<HubValue>() : HubValues.All(_session).Where(v => Fits((v.Label + " " + v.Path).ToLowerInvariant())).Take(Most + 1).ToList();
            var stored = query.Length < 2 ? new List<HubValue>() : Stored().Where(s => Fits(s.text)).Select(s => s.value).Take(Most + 1).ToList();
            void Draw(string title, List<HubValue> values)
            {
                if (values.Count == 0) return;
                _found.Add(HubUi.Text(title + (values.Count > Most ? $" · 앞의 {Most}개" : ""), "hub-side__label"));
                foreach (var value in values.Take(Most))
                {
                    var row = new HubValueRow(_host, value, true);
                    _rows.Add(row);
                    _found.Add(row);
                }
            }
            Draw("지금 판", live);
            Draw("DB — 고치면 저장됩니다", stored);
            _note.Show(live.Count + stored.Count == 0);
            _note.text = "맞는 값이 없습니다. 낱말을 줄이거나 다른 이름으로 찾아 주세요.";
        }

        // DB의 수 · 켜짐 · 고르는 값. 한 번 훑어 두고 DB가 바뀌면 버린다.
        static List<(HubValue value, string text)> _stored;
        static List<(HubValue value, string text)> Stored()
        {
            if (_stored != null) return _stored;
            EditorDatabase.Changed -= Forget;
            EditorDatabase.Changed += Forget;
            return _stored = EditorDatabase.Instance.Committed.Where(d => d != null && !string.IsNullOrEmpty(d.Id) && DataTypes.Find(d.GetType()) is var info && info != null)
                .SelectMany(d => HubArea.Safe(() => HubValues.Of(d).Where(v => v.Set != null && (v.Type != typeof(string) || HubSources.Refers(v.Field))).ToList(), new List<HubValue>()))
                .Select(v => (v, (v.Label + " " + v.Path).ToLowerInvariant())).ToList();
        }

        static void Forget() => _stored = null;
    }
}
