// 통합 모니터 › 기록 · 명령 칸과 명령 모음 · Unity 오류 읽기. 어느 프로젝트에나 있는 것만 둔다 — 그 게임의 것은 HubProject를 이어받은 파일에 있다.
//   기록  무슨 일이 왜 일어났나: 행동 · 이벤트의 차례, 원인과 결과, 그때로 되감기
//   명령  시킬 수 있는 거의 모든 일: 분류를 골라 보거나 찾는다. 고를 것이 있는 명령은 펼쳐서 고른다
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace GBible.EditorTools
{
    // 칸 하나. Build는 창을 열 때, Tick은 0.25초마다(보이는 칸만).
    public abstract class HubPanel
    {
        public abstract string Name { get; }
        public abstract void Build(VisualElement root, HubWindow window);
        public abstract void Tick();
        public virtual int Badge => 0;                    // 칸 이름 옆의 수(답을 기다리는 것 · 고칠 것). 0이면 없다
        public virtual void Watch() { }                   // 보이지 않아도 0.25초마다(가벼운 것만 — 문서가 바뀌었나)
        public virtual VisualElement Footer() => null;    // 아래에 늘 붙어 있는 줄
    }

    // 명령에서 고르거나 적을 것 하나.
    public sealed class HubInput
    {
        public string Name = "";
        public string Value = "";                                        // 처음 값
        public Func<IEnumerable<(string id, string name)>> Choices;      // 있으면 고르기, 없으면 적기
        public string Empty = "";                                        // 비웠을 때의 뜻("무작위" 등). 있으면 비워 둘 수 있다
    }

    public sealed class HubCommand
    {
        public string Group = "";
        public string Name = "";
        public string Key { get => _key ?? Name; set => _key = value; }   // 별 · 펼침을 기억하는 이름. 이름이 겹칠 수 있는 것만 따로 준다
        string _key;
        public string Note;
        public Action Run;
        public HubInput[] Inputs;                         // 있으면 눌렀을 때 펼쳐서 고르고, RunWith로 실행한다
        public Action<string[]> RunWith;
        public Func<string, HubInput[]> More;             // 첫 칸을 고르면 더 물을 것(이벤트의 값 등) — 값은 Inputs 뒤에 이어 온다
        public bool WhenOff;                              // 게임이 꺼져 있어도 된다
        public Func<bool> On;                             // 켜고 끄는 것이면 지금 켜져 있나(무적 등) — 줄 끝에 보인다
        public Func<bool> When;                           // 쓸 수 있을 때만 목록에 둔다(런 중 등)
        public Func<string> Warning;                      // 지금 누르면 잃는 것(없으면 빈 글). 있으면 한 번 더 눌러야 한다
        public string Loses => Warning != null ? Warning() : Name.Contains("삭제") || Name.Contains("지우기") || Name.Contains("초기화") ? "되돌릴 수 없습니다" : "";
    }

#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class HubCommands
    {
        const string PinsKey = "Pins";
        // 위 줄에 늘 있는 것은 목록에 다시 두지 않는다.
        static readonly string[] OnTop = { "일시정지 / 재개", "1프레임 진행", "배속 0.25", "배속 1", "배속 2", "Undo (Undo)" };

        static List<HubCommand> _all;
        static double _allAt;
        static GameSession _allFor;

        // 지금 쓸 수 있는 모든 명령. 여러 곳에서 되풀이해 부르므로 잠깐 들고 있는다.
        public static List<HubCommand> All()
        {
            var session = HubSession.View;
            if (_all != null && _allFor == session && EditorApplication.timeSinceStartup - _allAt < 0.2) return _all;
            _allAt = EditorApplication.timeSinceStartup;
            _allFor = session;
            var list = HubProject.Current.Commands.Concat(Always).Concat(More.SelectMany(m => m())).ToList();
            if (session != null)
            {
                list.AddRange(Shared(session).Concat(Logs(session)));
                list.AddRange(HubShared.Commands());
                list.AddRange(session.Debug.All.Where(c => Array.IndexOf(OnTop, c.Name) < 0)
                    .Select(c => new HubCommand { Group = c.Group, Name = c.Name, Note = c.Description, Run = c.Execute }));
                list.AddRange(HubActions.All);
            }
            return _all = list.Where(c => (c.WhenOff || session != null) && (c.When == null || HubArea.Safe(c.When, false))).ToList();
        }

        // 선택 기능이 더하는 명령(다이얼로그의 씬 모니터 등).
        public static readonly List<Func<IEnumerable<HubCommand>>> More = new List<Func<IEnumerable<HubCommand>>>();

        // 게임이 꺼져 있을 때 쓰는, 어느 프로젝트에나 있는 명령.
        static readonly HubCommand[] Always =
        {
            new HubCommand
            {
                Group = "상황", Name = "테스트 씬 열기", Note = "지금 씬 대신 테스트 씬을 엽니다. 저장하지 않은 것이 있으면 먼저 묻습니다.", WhenOff = true,
                When = () => !EditorApplication.isPlaying && TestSceneSetup.Exists, Run = () => TestSceneSetup.Open(),
            },
        };

        // 형식을 모두 훑는 일(0.1초)을 미리 해 둔다 — 게임 중에 처음 보일 때 멈추지 않게.
        internal static void Warm()
        {
            ProjectCode.Events();
            _ = HubActions.All;
        }

        // ── 분류 ──────────────────────────────────────────────

        public const string Often = "자주", Others = "그 밖";
        static readonly (string kind, string[] groups)[] SharedKinds =
        {
            ("시간 · 상황", new[] { "시간", "상황", "세션", "저장" }), ("이벤트", new[] { "이벤트", "로그", "도전과제" }), ("제작 도구", new[] { "제작 도구" }),
            ("멀티 · 리플레이", new[] { "멀티", "리플레이" }), (HubActions.Group, new[] { HubActions.Group }),
        };

        // 프로젝트가 적은 분류 → 어느 게임에나 있는 분류 → 그 밖.
        public static IEnumerable<string> Kinds => HubProject.Current.Kinds.Concat(SharedKinds).Select(k => k.kind).Append(Others).Distinct();
        public static string KindOf(HubCommand command) =>
            HubProject.Current.Kinds.Concat(SharedKinds).SelectMany(k => k.groups.Select(g => (k.kind, group: g))).Where(k => command.Group == k.group || command.Group.StartsWith(k.group + " ", StringComparison.Ordinal))
                .OrderByDescending(k => k.group.Length).Select(k => k.kind).FirstOrDefault() ?? Others;

        // 어느 게임에나 있는 명령.
        static IEnumerable<HubCommand> Shared(GameSession session)
        {
            if (session.Options.History == HistoryMode.Snapshots)
                yield return new HubCommand
                {
                    Group = "시간", Name = "되감기", Note = "게임 시간을 뒤로 돌립니다.", Inputs = new[] { new HubInput { Name = "초", Value = "5" } },
                    RunWith = v => Rewind(session, session.Clock.Time - (double)HubValues.Parse(v[0], typeof(double))),
                };
            yield return new HubCommand
            {
                Group = "상황", Name = "지금 상황 저장", Note = "판 · 프로필 · 난수 · 시각을 이름 붙여 저장해 두고 다시 엽니다.", Inputs = new[] { new HubInput { Name = "이름" } },
                RunWith = v => TestScenarios.Save(Judge(), v[0]),
            };
            if (TestScenarios.Names().Count > 0)
                yield return new HubCommand
                {
                    Group = "상황", Name = "상황 불러오기", Note = "지금 판이 그 상황으로 바뀝니다.", Inputs = new[] { new HubInput { Name = "상황", Choices = () => TestScenarios.Names().Select(n => (n, n)) } },
                    RunWith = v => { if (!TestScenarios.Load(Judge(), v[0])) throw new InvalidOperationException("불러오지 못했습니다. '기록' 칸에 까닭이 있습니다."); },
                };
            var events = ProjectCode.Events().OrderBy(EventBus.DisplayNameOf).ToList();
            if (events.Count > 0)
                yield return new HubCommand
                {
                    Group = "이벤트", Name = "이벤트 일으키기", Note = "그 일이 일어난 것처럼 알립니다. 반응하는 규칙 · 로그 · 도전과제를 시험합니다.",
                    Inputs = new[] { new HubInput { Name = "이벤트", Choices = () => events.Select(e => (e.FullName, EventBus.DisplayNameOf(e))) } },
                    More = name => Fields(events.FirstOrDefault(e => e.FullName == name)).Select(f => HubActions.Input(f.ReflectedType, f, EventSimulator.CreateDefault(f.ReflectedType)))
                        .Append(new HubInput { Name = "몇 번", Value = "1" }).ToArray(),
                    RunWith = v => Fire(session, events.First(e => e.FullName == v[0]), v.Skip(1).ToArray()),
                };
            if (session.Achievements.Definitions.Any())
            {
                HubInput Which() => new HubInput { Name = "도전과제", Choices = () => session.Achievements.Definitions.Select(d => (d.Id, d.DisplayName + (session.Achievements.IsUnlocked(d.Id) ? " (달성함)" : ""))) };
                yield return new HubCommand { Group = "도전과제", Name = "도전과제 달성", Inputs = new[] { Which() }, RunWith = v => session.Achievements.Unlock(v[0], "통합 모니터에서 달성") };
                yield return new HubCommand { Group = "도전과제", Name = "도전과제 조건 채우기", Note = "모자란 만큼 이벤트를 일으켜 게임과 같은 길로 달성합니다.", Inputs = new[] { Which() }, RunWith = v => { if (!session.TrySimulateAchievement(v[0], out var why)) throw new InvalidOperationException(why); } };
                yield return new HubCommand { Group = "도전과제", Name = "도전과제 처음으로", Inputs = new[] { Which() }, RunWith = v => session.Achievements.ResetProgress(v[0]) };
            }
        }

        static IEnumerable<HubCommand> Logs(GameSession session)
        {
            if (session.Stats.Definitions.Any())
                yield return new HubCommand
                {
                    Group = "로그", Name = "로그를 이벤트로 올리기", Note = "그 로그를 올리는 이벤트를 일으킵니다. 같은 이벤트를 받는 다른 로그 · 도전과제도 함께 반응합니다.",
                    Inputs = new[] { new HubInput { Name = "로그", Choices = () => session.Stats.Definitions.Select(d => (d.Id, d.DisplayName ?? d.Id)) }, new HubInput { Name = "얼마나", Value = "1" } },
                    RunWith = v => { if (!session.TrySimulateStat(v[0], (double)HubValues.Parse(v[1], typeof(double)), out _, out var why)) throw new InvalidOperationException(why); },
                };
        }

        static GameSession Judge() => HubSession.Authority ?? throw new InvalidOperationException("참가자 화면에서는 할 수 없습니다. 방장 화면에서 합니다.");

        static IEnumerable<FieldInfo> Fields(Type type) => type == null ? Enumerable.Empty<FieldInfo>()
            : type.GetFields(BindingFlags.Instance | BindingFlags.Public).Where(f => !f.IsInitOnly && (HubValues.CanEdit(f.FieldType) || HubValues.Listing(f.FieldType) != null));

        static void Fire(GameSession session, Type type, string[] values)
        {
            var fields = Fields(type).ToList();
            var count = Math.Max(1, Math.Min(1000, (int)HubValues.Parse(values[values.Length - 1], typeof(int))));
            var many = Enumerable.Range(0, count).Select(_ =>
            {
                var one = EventSimulator.CreateDefault(type);
                for (int i = 0; i < fields.Count; i++) fields[i].SetValue(one, HubValues.Parse(values[i], fields[i].FieldType));
                return one;
            }).ToList();
            session.SimulateEvents(many, "통합 모니터에서 일으킴");
        }

        // 그 시각까지 되감는다(스냅샷 간격만큼 어긋날 수 있다).
        public static void Rewind(GameSession session, double time)
        {
            var from = session.Clock.Time;
            while (session.Clock.Time > time && session.Undo()) { }
            if (session.Clock.Time >= from) throw new InvalidOperationException("되감을 것이 없습니다.");
        }

        public static IEnumerable<HubCommand> Find(string query)
        {
            var words = query.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return All().Where(c => words.All(w => (c.Name + " " + c.Group).IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0)).OrderByDescending(IsPinned);
        }

        // 목록이 달라졌나(게임을 켜고 끔 · 씬이 바뀜 · 별을 누름 · 펼침).
        public static string Stamp() => EditorApplication.isPlaying + "|" + string.Join(",", All().Select(c => c.Key + (c.On != null && HubArea.Safe(c.On, false) ? "+" : ""))) + "|" + string.Join(",", Pins) + "|" + _open;

        static string[] Pins => HubStore.List(PinsKey, HubProject.Current.Pins);
        public static bool IsPinned(HubCommand command) => Array.IndexOf(Pins, command.Key) >= 0;
        public static IEnumerable<HubCommand> Pinned() => All().Where(IsPinned).OrderBy(c => Array.IndexOf(Pins, c.Key));

        // ── 명령 한 줄 ────────────────────────────────────────

        static string _open = "";
        static readonly Dictionary<string, List<string>> Chosen = new Dictionary<string, List<string>>();   // 지난번에 고른 것

        public static void Open(string name) => _open = name;

        // 누르면 실행(고를 것이 있으면 펼친다), 별 = 자주 쓰는 것.
        public static VisualElement Row(IHubHost host, HubCommand command, Action changed, bool showGroup = false)
        {
            var open = command.Inputs != null && _open == command.Key;
            var row = HubUi.Button("", () =>
            {
                if (command.Inputs == null) { host.Run(command); return; }
                _open = open ? "" : command.Key;
                changed();
            }, "hub-row hub-command" + (open ? " hub-row--on" : ""), command.Note);
            row.Add(HubUi.Text(Called(command, open), "hub-grow hub-one"));
            if (command.On != null)
            {
                var on = HubArea.Safe(command.On, false);
                row.Add(HubUi.Text(on ? "켜짐" : "꺼짐", on ? "hub-command__on" : "hub-dim"));
            }
            if (showGroup) row.Add(HubUi.Text(KindOf(command), "hub-dim"));
            var pinned = IsPinned(command);
            row.Add(HubUi.Button(pinned ? "★" : "☆", () => { HubStore.Toggle(PinsKey, HubProject.Current.Pins, command.Key); changed(); }, "hub-star" + (pinned ? " hub-star--on" : ""), pinned ? "자주 쓰는 것에서 빼기" : "자주 쓰는 것에 두기"));
            return open ? HubUi.Box("", row, Form(host, command)) : (VisualElement)row;
        }

        // 단추에 적는 이름. 값을 묻는 명령에는 펼쳐진다는 표(▾)가 붙는다.
        internal static string Called(HubCommand command, bool open) => command.Name + (command.Inputs == null ? "" : open ? "  <color=#9B9BA3>▴</color>" : "  <color=#9B9BA3>▾</color>");

        // 값을 묻는 양식. 물을 것을 두 개씩 나란히 놓고, 마지막 것 옆에(자리가 없으면 아래 오른쪽에) 실행. titled = 단추와 떨어져 있어 무엇의 양식인지 적는다.
        internal static VisualElement Form(IHubHost host, HubCommand command, bool titled = false)
        {
            var form = HubUi.Box("hub-form");
            if (titled) form.Add(HubUi.Text(command.Name, "hub-form__title"));
            if (!string.IsNullOrEmpty(command.Note)) form.Add(HubUi.Text(command.Note, "hub-dim"));
            var key = command.Key + (command.Inputs.Length == 0 ? "|" + command.More("").Length : "");   // 물을 것의 수가 달라지면 지난번 값을 쓰지 않는다
            if (!Chosen.TryGetValue(key, out var values)) Chosen[key] = values = new List<string>();
            var fields = HubUi.Box("hub-form__fields");
            var run = HubUi.Button("실행", null, "hub-button--main hub-button--small");
            run.name = "hub-form-run";
            var end = HubUi.Box("hub-form__end", run);
            HubInput[] inputs = null;

            bool Ready() => inputs.Select((x, i) => values[i].Length > 0 || x.Empty.Length > 0 || i > 0 && command.More != null).All(ok => ok);
            void Draw(bool keep)
            {
                var first = command.Inputs.Length > 0 && values.Count > 0 ? values[0] : command.Inputs.Length > 0 ? command.Inputs[0].Value : "";
                inputs = command.More != null && (first.Length > 0 || command.Inputs.Length == 0) ? command.Inputs.Concat(command.More(first)).ToArray() : command.Inputs;
                if (!keep) while (values.Count > command.Inputs.Length) values.RemoveAt(values.Count - 1);   // 다른 것을 고르면 딸린 값은 처음으로
                while (values.Count < inputs.Length) values.Add(inputs[values.Count].Value);
                fields.Clear();
                for (int i = 0; i < inputs.Length; i++)
                {
                    var at = i;
                    fields.Add(HubUi.Box("hub-form__one", HubUi.Text(inputs[i].Name, "hub-dim hub-form__name"), Entry(inputs[i], values[i], v =>
                    {
                        values[at] = v;
                        if (at == 0 && command.More != null && command.Inputs.Length > 0) Draw(false);
                        run.SetEnabled(Ready());
                    })));
                }
                fields.Add(end);
                run.SetEnabled(Ready());
            }
            run.clicked += () => host.Run(new HubCommand { Group = command.Group, Name = command.Name, Warning = command.Warning, WhenOff = command.WhenOff, Run = () => command.RunWith(values.Take(inputs.Length).ToArray()) });
            Draw(true);
            form.Add(fields);
            return form;
        }

        static VisualElement Entry(HubInput input, string value, Action<string> set)
        {
            if (input.Choices == null)
            {
                var field = new TextField { value = value };
                field.AddToClassList("hub-field");
                field.AddToClassList("hub-form__entry");
                field.textEdition.placeholder = input.Empty;
                field.RegisterValueChangedCallback(e => set(e.newValue.Trim()));
                return field;
            }
            return new HubPick(input, value, set);
        }
    }

    // 고르기: 누르면 아래로 펼친다. 여덟을 넘으면 찾는 칸이 생긴다.
    sealed class HubPick : VisualElement
    {
        readonly HubInput _input;
        readonly Action<string> _set;
        readonly Button _now;
        readonly VisualElement _list = HubUi.Box("hub-pick__list");
        string _value;

        public HubPick(HubInput input, string value, Action<string> set)
        {
            _input = input;
            _set = set;
            _value = value;
            AddToClassList("hub-form__entry");
            _now = HubUi.Button("", () => { var show = _list.childCount == 0; Shut(); if (show) Draw(); }, "hub-pick__now");
            Add(_now);
            Add(_list);
            Title();
        }

        void Title()
        {
            var name = _input.Choices().Where(c => c.id == _value).Select(c => c.name).FirstOrDefault();
            _now.text = (name ?? (_input.Empty.Length > 0 ? _input.Empty : "고르기")) + "  ▾";
        }

        void Draw()
        {
            var all = _input.Choices().ToList();
            if (_input.Empty.Length > 0) all.Insert(0, ("", _input.Empty));
            parent?.AddToClassList("hub-form__one--open");
            _list.Add(Rows(all, _value, id => { _value = id; Shut(); Title(); _set(id); }));
        }

        void Shut()
        {
            _list.Clear();
            parent?.RemoveFromClassList("hub-form__one--open");
        }

        // 고를 것을 늘어놓는다.
        public static VisualElement Rows(List<(string id, string name)> all, string value, Action<string> pick)
        {
            var box = new VisualElement();
            var rows = new ScrollView();
            rows.AddToClassList("hub-pick__rows");
            void Fill(string query)
            {
                rows.Clear();
                foreach (var (id, name) in all.Where(c => query.Length == 0 || (c.name + " " + c.id).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0))
                    rows.Add(HubUi.Button(name, () => pick(id), "hub-row hub-pick__row" + (id == value ? " hub-row--on" : "")));
                if (rows.childCount == 0) rows.Add(HubUi.Text("고를 것이 없습니다.", "hub-dim"));
            }
            if (all.Count > 8)
            {
                var search = new TextField();
                search.AddToClassList("hub-field");
                search.textEdition.placeholder = "찾기";
                search.RegisterValueChangedCallback(e => Fill(e.newValue.Trim()));
                box.Add(search);
                search.schedule.Execute(search.Focus);
            }
            Fill("");
            box.Add(rows);
            return box;
        }
    }

    // 명령 몇 개를 작은 단추로. 값을 묻는 명령은 이름 옆에 ▾가 있고, 누르면 단추들 아래에 양식이 펼쳐진다.
    sealed class HubButtons : VisualElement
    {
        readonly IHubHost _host;
        readonly Func<IEnumerable<HubCommand>> _read;
        readonly HubGrid _grid = new HubGrid();
        readonly VisualElement _form = new VisualElement();
        readonly Button _more;
        string _seen, _open = "";
        bool _all;
        public VisualElement Tail;            // 끝에 늘 있는 단추
        public int Most = int.MaxValue;       // 이보다 많으면 "더 보기"
        public string Each = "hub-quick";     // 단추의 이름(자동 확인이 이것으로 찾는다)

        public HubButtons(IHubHost host, Func<IEnumerable<HubCommand>> read)
        {
            _host = host;
            _read = read;
            _more = HubUi.Button("", () => { _all = !_all; Tick(); }, "hub-button--quiet");
            Add(_grid);
            Add(_form);
        }

        public void Tick()
        {
            var all = HubArea.Safe(() => _read().ToList(), new List<HubCommand>());
            if (_open.Length > 0 && !all.Any(c => c.Key == _open)) Fold();
            var seen = _open + "/" + _all + "/" + string.Join("|", all.Select(c => c.Key + (On(c) ? "+" : "")));
            if (seen == _seen) { _grid.Lay(); return; }
            _seen = seen;
            this.Show(all.Count > 0 || Tail != null);
            var shown = (_all ? all : all.Take(Most)).Select(Make).ToList<VisualElement>();
            _more.text = _all ? "접기" : $"더 보기 ({all.Count - Most})";
            if (all.Count > Most) shown.Add(_more);
            if (Tail != null) shown.Add(Tail);
            _grid.Fill(shown);
        }

        static bool On(HubCommand command) => command.On != null && HubArea.Safe(command.On, false);

        Button Make(HubCommand command)
        {
            var open = _open == command.Key;
            var button = HubUi.Button(HubCommands.Called(command, open), () =>
            {
                if (command.Inputs == null) { _host.Run(command); return; }
                Fold();
                if (!open)
                {
                    _open = command.Key;
                    _form.Add(HubCommands.Form(_host, command, true));
                }
                Tick();
            }, open || On(command) ? "hub-button--on" : "", command.Note);
            button.name = Each;
            return button;
        }

        void Fold()
        {
            _open = "";
            _form.Clear();
        }
    }

    // ── 기록 ──────────────────────────────────────────────────
    // 늘 되풀이되는 것(시간 흐름 등)은 맨 위 한 줄에 수만 모으고, 드문 일만 목록에 둔다. 찾으면 되풀이되는 것까지 찾는다.
    public sealed class HubJournalPanel : HubPanel
    {
        const int Often = 12;
        const int Most = 60;

        public override string Name => "기록";
        HubWindow _window;
        TextField _search;
        Label _often;
        VisualElement _list;
        Label _empty;
        GameSession _session;
        long _last = -1;
        long _open = -1;

        public override void Build(VisualElement root, HubWindow window)
        {
            _window = window;
            _last = -1;
            _empty = HubUi.Text("게임을 켜면 일어난 일이 여기에 쌓입니다.", "hub-dim hub-side__empty");
            _search = new TextField();
            _search.AddToClassList("hub-field");
            _search.name = "hub-journal-search";
            _search.textEdition.placeholder = "기록 찾기";
            _search.RegisterValueChangedCallback(_ => { _last = -1; Tick(); });
            _often = HubUi.Text("", "hub-dim hub-journal__often");
            _list = HubUi.Box("hub-journal");
            root.Add(_empty);
            root.Add(_search);
            root.Add(_often);
            root.Add(_list);
        }

        public override void Tick()
        {
            var session = HubSession.View;
            _empty.Show(session == null);
            _search.Show(session != null);
            if (session == null) { _list.Clear(); _often.Show(false); _last = -1; return; }
            var journal = session.Journal;
            if (journal.LastId == _last && session == _session) return;
            _session = session;
            _last = journal.LastId;

            var failed = session.Actions.Log.Where(a => a.Status == ActionStatus.Failed).GroupBy(a => a.JournalId).ToDictionary(g => g.Key, g => g.First().Error);
            // 실패한 행동은 그 행동의 줄에 까닭을 보인다 — 같은 실패를 알리는 오류 줄은 겹치므로 뺀다.
            var told = new HashSet<long>(session.Actions.Log.Where(a => a.Status == ActionStatus.Failed && a.JournalId != 0).Select(a => a.TransactionId));
            var roots = journal.Entries.Where(e => e.CauseId == 0 && e.Kind != JournalKind.Data && e.Kind != JournalKind.Snapshot && !(e.Kind == JournalKind.Error && told.Contains(e.TransactionId))).ToList();
            var query = _search.value.Trim();
            var often = query.Length > 0 ? new Dictionary<string, int>() : roots.GroupBy(e => e.Message).Where(g => g.Count() > Often).ToDictionary(g => g.Key, g => g.Count());
            _often.Show(often.Count > 0);
            _often.text = "되풀이 · " + string.Join(" · ", often.OrderByDescending(o => o.Value).Take(4).Select(o => $"{Short(o.Key)} {o.Value}"));

            var shown = roots.Where(e => failed.ContainsKey(e.Id) || !often.ContainsKey(e.Message)).Where(e => query.Length == 0 || (e.Message + " " + Said(e) + (failed.TryGetValue(e.Id, out var no) ? " 안 됨 실패 " + no : "")).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0).Reverse().ToList();
            _list.Clear();
            if (shown.Count == 0) _list.Add(HubUi.Text(query.Length > 0 ? "맞는 기록이 없습니다." : "아직 눈여겨볼 일이 없습니다.", "hub-dim hub-side__empty"));
            // 잇달아 난 같은 일은 한 줄로("판 저장 × 3"). 펼친 것과 실패한 것은 따로 둔다.
            for (int i = 0, rows = 0; i < shown.Count && rows < Most; rows++)
            {
                var entry = shown[i];
                var why = failed.TryGetValue(entry.Id, out var error) ? error : null;
                var same = 1;
                if (why == null && entry.Id != _open)
                    while (i + same < shown.Count && shown[i + same].Id != _open && !failed.ContainsKey(shown[i + same].Id) && Kind(shown[i + same]) == Kind(entry)) same++;
                _list.Add(Row(session, entry, why, same));
                i += same;
            }
        }

        // 수만 다른 것은 같은 일로 본다("되감기: 틱 100" · "되감기: 틱 80").
        static string Kind(JournalEntry entry) => new string(Short(entry.Message).Where(c => !char.IsDigit(c)).ToArray());

        VisualElement Row(GameSession session, JournalEntry entry, string failure, int same)
        {
            var box = new VisualElement();
            var row = HubUi.Button("", () => { _open = _open == entry.Id ? -1 : entry.Id; _last = -1; Tick(); }, "hub-row");
            row.Add(HubUi.Text(Time(session, entry), "hub-dim hub-journal__time"));
            row.Add(HubUi.Text(Said(entry) + (same > 1 ? $" × {same}" : ""), "hub-grow hub-one" + (failure != null || entry.Kind == JournalKind.Error ? " hub-bad" : entry.Kind == JournalKind.Warning ? " hub-warn" : "")));
            if (failure != null) row.Add(HubUi.Text("안 됨", "hub-bad hub-pick__note"));
            box.Add(row);
            if (_open != entry.Id) return box;

            var after = session.Journal.Consequences(entry.Id);
            var detail = HubUi.Box("hub-journal__detail");
            if (failure != null) detail.Add(HubUi.Text(failure, "hub-bad hub-journal__after"));
            if (after.Count == 0 && failure == null) detail.Add(HubUi.Text("이 일로 바뀐 것이 없습니다.", "hub-dim"));
            foreach (var e in after.Take(14)) detail.Add(HubUi.Text("→ " + Said(e), "hub-journal__after"));
            if (after.Count > 14) detail.Add(HubUi.Text($"외 {after.Count - 14}개", "hub-dim"));
            var buttons = HubUi.Box("hub-card__buttons", HubUi.Button("대화에 붙이기", () => _window.Attach(new HubAttachment { title = Said(entry), text = Describe(entry, after, failure) }), "hub-button--small"));
            if (session.Options.History == HistoryMode.Snapshots && session.Options.TickRate > 0 && HubSession.Authority == session)
                buttons.Add(HubUi.Button("이때로 되감기", () => _window.Run(new HubCommand { Name = "되감기", Run = () => HubCommands.Rewind(session, (double)entry.Tick / session.Options.TickRate) }), "hub-button--small", "이 일이 일어나기 바로 앞으로 돌아갑니다."));
            detail.Add(buttons);
            box.Add(detail);
            return box;
        }

        static string Describe(JournalEntry entry, List<JournalEntry> after, string failure)
        {
            var b = new StringBuilder($"게임 기록 #{entry.Id} · 틱 {entry.Tick} · {entry.Kind} · {entry.System}\n{entry.Message}\n");
            if (failure != null) b.Append("실패: ").Append(failure).Append('\n');
            foreach (var e in after.Take(60)) b.Append("→ ").Append(e.Kind).Append(' ').Append(e.Message).Append('\n');
            return b.ToString();
        }

        static string Time(GameSession session, JournalEntry entry) =>
            session.Options.TickRate > 0 ? HubUi.Clock((double)entry.Tick / session.Options.TickRate) : "#" + entry.Id;

        // 줄에 보일 말: 이벤트의 칸은 코드 이름이 아니라 읽는 말로. 붙이는 글(Describe)에는 원래 글이 그대로 간다.
        public static string Said(JournalEntry entry) => entry.Payload switch
        {
            SimulatedEventAction made when made.Events.Count > 0 => Short("[테스트] " + Said(made.Events[0]) + (made.Events.Count > 1 ? $" × {made.Events.Count}" : "")),
            object evt when entry.Kind == JournalKind.Event && !(evt is IDescribable) && HubValues.FieldsOf(evt.GetType()).Any() => Short(Said(evt)),
            _ => Short(entry.Message),
        };

        static string Said(object evt)
        {
            var told = HubValues.FieldsOf(evt.GetType()).Select(f => (f, value: f.GetValue(evt)))
                .Where(x => x.value != null && !Equals(x.value, "") && !(x.value is System.Collections.ICollection list && list.Count == 0))
                .Select(x => HubValues.Word(x.f) + " " + (x.value is IEnumerable<string> many ? string.Join(", ", many) : HubValues.Show(x.value, x.f)));
            var text = string.Join(" · ", told);
            return EventBus.DisplayNameOf(evt.GetType()) + (text.Length > 0 ? " — " + text : "");
        }

        static string Short(string text)
        {
            text = (text ?? "").Split('\n')[0];
            var path = text.IndexOf(": /", StringComparison.Ordinal);   // "판 저장: /Users/…" — 경로는 붙일 때만 보낸다
            if (path > 0) text = text.Substring(0, path);
            return text.Length > 90 ? text.Substring(0, 90) + "…" : text;
        }
    }

    // ── 명령 ──────────────────────────────────────────────────
    public sealed class HubCommandPanel : HubPanel
    {
        public override string Name => "명령";
        // 화면이 아직 없어 답을 기다리며 멈춰 있는 고르기.
        public override int Badge => HubSession.View?.Choices.All.Count ?? 0;

        HubWindow _window;
        TextField _search;
        VisualElement _choices, _list;
        HubGrid _kinds;
        string _shown = "", _asked = "";
        static string _kind = HubCommands.Often;

        public override void Build(VisualElement root, HubWindow window)
        {
            _window = window;
            _shown = "";
            _asked = "";
            _choices = new VisualElement();
            _search = new TextField();
            _search.AddToClassList("hub-field");
            _search.name = "hub-command-search";
            _search.textEdition.placeholder = "명령 찾기 — 모든 분류에서";
            _search.RegisterValueChangedCallback(_ => Draw());
            _kinds = new HubGrid();
            _kinds.AddToClassList("hub-kinds");
            _list = HubUi.Box("hub-commands");
            root.Add(_choices);
            root.Add(_search);
            root.Add(_kinds);
            root.Add(_list);
            Draw();
        }

        // 그 명령을 펼쳐 보인다.
        public void Open(HubCommand command)
        {
            HubCommands.Open(command.Key);
            _search.SetValueWithoutNotify("");
            _kind = HubCommands.IsPinned(command) ? HubCommands.Often : HubCommands.KindOf(command);
            Draw();
        }

        public override void Tick()
        {
            if (HubCommands.Stamp() != _shown) Draw();
            var session = HubSession.View;
            var asked = session == null ? "" : string.Join(",", session.Choices.All.Select(c => c.id));
            if (asked == _asked) return;
            _asked = asked;
            _choices.Clear();
            if (session != null) foreach (var choice in session.Choices.All) _choices.Add(Choice(session, choice));
        }

        // 게임이 고르기를 기다릴 때(화면이 아직 없어도) 여기서 대신 고른다.
        VisualElement Choice(GameSession session, PendingChoice choice)
        {
            var card = HubUi.Box("hub-card hub-question", HubUi.Text("게임이 고르기를 기다립니다", "hub-card__label"), HubUi.Text(string.IsNullOrEmpty(choice.prompt) ? choice.id : choice.prompt, "hub-card__title"));
            var picked = new List<string>();
            var options = HubUi.Box("hub-options");
            var send = HubUi.Button("고르기", () => _window.Run(new HubCommand { Name = "고르기", Run = () => session.Game.Answer(choice.id, picked.Cast<object>().ToList()) }), "hub-button--main");
            send.SetEnabled(choice.min == 0);
            foreach (var option in choice.options)
            {
                var id = option.id;
                Button row = null;
                row = HubUi.Button("", () =>
                {
                    var on = picked.Contains(id);
                    if (!on && choice.max == 1) { picked.Clear(); options.Query<Button>().ForEach(b => b.RemoveFromClassList("hub-option--on")); }
                    if (on) picked.Remove(id); else picked.Add(id);
                    row.EnableInClassList("hub-option--on", !on);
                    send.SetEnabled(picked.Count >= choice.min && picked.Count <= choice.max);
                }, "hub-option");
                row.Add(HubUi.Text(option.DisplayText(), "hub-option__name"));
                options.Add(row);
            }
            card.Add(options);
            card.Add(HubUi.Box("hub-card__buttons", send));
            return card;
        }

        void Draw()
        {
            _shown = HubCommands.Stamp();
            _list.Clear();
            var query = _search.value.Trim();
            _kinds.Show(query.Length == 0);
            if (query.Length > 0)
            {
                var found = HubCommands.Find(query).ToList();
                if (found.Count == 0) _list.Add(HubUi.Text("맞는 명령이 없습니다. 대화로 말하면 AI가 해 주거나 명령을 만듭니다.", "hub-dim hub-side__empty"));
                foreach (var command in found) _list.Add(HubCommands.Row(_window, command, Draw, true));
                return;
            }
            var often = HubCommands.Pinned().ToList();
            var kinds = HubCommands.All().GroupBy(HubCommands.KindOf).ToDictionary(g => g.Key, g => g.ToList());
            var names = HubCommands.Kinds.Where(kinds.ContainsKey).ToList();
            if (_kind != HubCommands.Often && !kinds.ContainsKey(_kind)) _kind = HubCommands.Often;
            Button Kind(string name, int count)
            {
                var button = HubUi.Button($"{name}  <color=#9B9BA3>{count}</color>", () => { _kind = name; Draw(); }, name == _kind ? "hub-button--on" : "");
                button.name = "hub-kind";
                return button;
            }
            _kinds.Fill(names.Select(n => Kind(n, kinds[n].Count)).Prepend(Kind(HubCommands.Often, often.Count)));
            if (_kind == HubCommands.Often)
            {
                if (often.Count == 0) _list.Add(HubUi.Text("명령 옆의 ☆를 누르면 여기에 모입니다.", "hub-dim hub-side__empty"));
                foreach (var command in often) _list.Add(HubCommands.Row(_window, command, Draw));
            }
            else
                foreach (var group in kinds[_kind].GroupBy(c => c.Group))
                {
                    var title = group.Key.Substring(group.Key.LastIndexOf(" › ", StringComparison.Ordinal) is var at && at >= 0 ? at + 3 : 0);
                    if (title != _kind) _list.Add(HubUi.Text(title, "hub-side__label"));
                    foreach (var command in group) _list.Add(HubCommands.Row(_window, command, Draw));
                }
            if (!EditorApplication.isPlaying) _list.Add(HubUi.Text("나머지 명령은 게임을 켜면 보입니다.", "hub-dim hub-side__empty"));
        }
    }

    // Unity 콘솔의 오류(컴파일 오류까지). 공개된 길이 없어 안쪽 기능을 빌린다 — 없으면 0으로 본다.
    public static class HubConsole
    {
        const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        const int ErrorBits = 1 | 2 | 16 | 64 | 256 | 2048 | 131072 | 1048576 | 2097152;   // Error · Assert · Fatal · AssetImportError · ScriptingError · ScriptCompileError · ScriptingException · GraphCompileError · ScriptingAssertion
        static Type Entries => Type.GetType("UnityEditor.LogEntries,UnityEditor.CoreModule");
        static Type Entry => Type.GetType("UnityEditor.LogEntry,UnityEditor.CoreModule");

        public static int Errors()
        {
            var method = Entries?.GetMethod("GetCountsByType", Any);
            if (method == null) return 0;
            var counts = new object[] { 0, 0, 0 };
            method.Invoke(null, counts);
            return (int)counts[0];
        }

        // 마지막 오류 몇 개(같은 글은 한 번).
        public static List<string> Latest(int most)
        {
            var found = new List<string>();
            var start = Entries?.GetMethod("StartGettingEntries", Any);
            var get = Entries?.GetMethod("GetEntryInternal", Any);
            var end = Entries?.GetMethod("EndGettingEntries", Any);
            var mode = Entry?.GetField("mode", Any);
            var message = Entry?.GetField("message", Any);
            if (start == null || get == null || end == null || mode == null || message == null) return found;
            var count = (int)start.Invoke(null, null);
            try
            {
                var entry = Activator.CreateInstance(Entry);
                for (int i = count - 1; i >= 0 && found.Count < most; i--)
                {
                    get.Invoke(null, new[] { i, entry });
                    if (((int)mode.GetValue(entry) & ErrorBits) == 0) continue;
                    var text = ((string)message.GetValue(entry) ?? "").Trim();
                    if (text.Length > 1200) text = text.Substring(0, 1200) + "…";
                    if (!found.Contains(text)) found.Add(text);
                }
            }
            finally { end.Invoke(null, null); }
            return found;
        }
    }
}
