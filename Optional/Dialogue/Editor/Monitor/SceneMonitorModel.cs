// 씬 모니터의 자료 — 지금 플레이 중인 씬 하나(이야기 · 선택지 · 프로젝트가 더한 씬)를 한 쪽으로 낸다. 선택지는 종류(방향 고르기 · 확률 · 자원 소모)와 상관없이 한 쪽이다.
// 쪽 = 표(이름 · 원본(DB · 그래프) · 지금 값) + 조작: 지금 값 고치기(칸) · 기능 부르기(줄 · 쪽의 버튼) · 흐름 지점으로 되감기 · 이벤트 쏘기 · 방금 일어난 일.
// 조작은 게임과 같은 길로 간다: 기능은 행동 · 규칙 함수로(이벤트 · 트리거 · 승패 판정이 그대로 돈다), 값 고치기는 개발 행동 하나로(규칙을 거치지 않고 덮어쓴다). 모두 기록되고 Undo된다.
// 창(SceneMonitorWindow)은 이것을 그리기만 한다. 테스트가 이 자료와 조작을 그대로 부른다.
// 프로젝트의 씬(전투 …)은 확장(SceneMonitorExtension)으로 쪽을 더한다(창은 고치지 않는다).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GBible;
using GBible.Data;
using UnityEditor;
using UnityEngine;

namespace GBible.Dialogue
{
    public enum MonitorCellKind
    {
        Name,
        Origin,   // DB 항목 · 그래프에 적힌 값(플레이 중에 바뀌지 않는다)
        Live,     // 플레이 중인 지금 값
    }

    public sealed class MonitorCell
    {
        public string text = "";
        public MonitorCellKind kind;
        // 지금 값이 원본과 다르다(창이 강조한다).
        public bool changed;
        // 고칠 수 있는 칸이면 그 입력(없으면 보기만).
        public MonitorEdit edit;
    }

    public enum MonitorEditKind
    {
        Number,
        Flag,
    }

    // 고칠 수 있는 값 하나. 창이 number · flag에 새 값을 넣고 SceneMonitor.Apply로 넘긴다.
    public sealed class MonitorEdit
    {
        public MonitorEditKind kind;
        public string label = "";
        public string tooltip = "";
        public double number;
        public bool flag;
        // 보기만 하는 칸(지금은 고칠 수 없는 원본 값을 칸 모양으로 보인다).
        public bool locked;
        public Action<MonitorEdit> apply;
    }

    // 버튼 하나(기능 부르기). SceneMonitor.Run으로 누른다.
    public sealed class MonitorAct
    {
        public string label = "";
        public string tooltip = "";
        // 쪽의 버튼을 묶는 이름(진행 · 대상에게 · 전투).
        public string group = "";
        public bool enabled = true;
        public bool primary;
        // 쪽의 입력 '양'을 쓰는 버튼.
        public bool amount;
        // 묶음 안에서 보이는 글(비우면 label).
        public string caption = "";
        public Action run;
    }

    // 목록에서 하나를 골라 부르는 버튼(도감에서 꺼내기 · 드로우 · 버리기 · 소멸). SceneMonitor.Pick으로 고른다.
    public sealed class MonitorPick
    {
        public string label = "";
        public string tooltip = "";
        public bool enabled = true;
        // 고르는 팝업의 머리 줄에 적는 한 줄(어디에서 어디로).
        public string hint = "";
        // 고를 것이 그 표의 줄일 때: 그 줄들이 든 곳(줄의 section — 핸드 · 덱). options는 그 줄의 이름(첫 칸)이다. 비면 options는 도감 ID.
        public string section = "";
        public readonly List<string> options = new List<string>();
        // 도감에서 고를 때 카드에 적는 한 줄(ID → 글).
        public readonly Dictionary<string, string> notes = new Dictionary<string, string>();
        public Action<string> run;
    }

    // 판에서 표를 그리는 모양.
    public enum MonitorTableStyle
    {
        Cards,    // 줄마다 카드
        Hand,     // 카드 한 줄 + 양옆의 더미 단추(덱 · 버려진 덱 · 소멸 덱 — 누르면 팝업에 그 더미의 카드)
        Values,   // 고치는 값은 입력 칸으로, 나머지는 옅은 한 줄로 + 그 아래에 행동 버튼
    }

    // 되감을 수 있는 흐름 지점 한 줄(새것부터).
    public sealed class MonitorFlowLine
    {
        public string label = "";
        public string kind = "";
        // 지금 자리(되감을 것이 없다).
        public bool current;
        public MonitorAct rewind;
    }

    // 창이 들고 있는 입력(쪽을 다시 만들어도 남는다).
    public sealed class MonitorOptions
    {
        // 기능 버튼이 쓰는 양(피해 · 회복 · 막기 · 마나).
        public double amount = 5;
        // 기능 버튼 · 스킬 쓰기의 대상(전투 유닛의 id). 비었거나 줄에 없으면 맨 앞 적.
        public string targetId = "";
    }

    public sealed class MonitorColumn
    {
        public string name = "";
        public MonitorCellKind kind;
        // 0이면 남는 폭을 나눠 가진다.
        public float width;
    }

    public sealed class MonitorLine
    {
        public readonly List<MonitorCell> cells = new List<MonitorCell>();
        // 흐리게(쓰러진 유닛 · 빈 칸).
        public bool dim;
        // 줄을 누르면 DB 창에서 여는 항목 ID.
        public string dataId = "";
        // 줄을 누르면 Project 창에서 가리키는 에셋(지도 · 장면 그래프).
        public UnityEngine.Object asset;
        // 고른 줄(기능 버튼의 대상). 창이 이름 앞에 표시를 붙인다.
        public bool marked;
        // 줄 끝의 버튼.
        public readonly List<MonitorAct> acts = new List<MonitorAct>();
        // 카드 판에서: 카드의 제목(비우면 첫 칸) · 카드에 적는 한 줄(비우면 첫 지금 값) · 묶음 안의 작은 묶음(비우면 표 이름).
        public string title = "";
        public string summary = "";
        public string section = "";
        // 값 판에서: 입력 칸 위에 옅게 적는 정보 글(보는 조건 · 원본과 다른 점).
        public string note = "";

        public string CardTitle => title.Length > 0 ? title : Text(0);
        public string CardSummary => summary.Length > 0 ? summary : cells.FirstOrDefault(c => c.kind == MonitorCellKind.Live && c.text.Length > 0)?.text
            ?? cells.Skip(1).FirstOrDefault(c => c.text.Length > 0)?.text ?? "";
        // 카드의 한 줄을 강조할지(지금 값 가운데 원본과 달라진 것이 있다).
        public bool CardChanged => cells.Any(c => c.kind == MonitorCellKind.Live && c.changed);

        public MonitorLine Card(string cardTitle, string cardSummary = "", string cardSection = "")
        {
            title = cardTitle ?? "";
            summary = cardSummary ?? "";
            section = cardSection ?? "";
            return this;
        }

        // 값 판의 묶음(같은 종류끼리 — 묶음 사이는 여백으로 나뉜다).
        public MonitorLine Group(string name)
        {
            section = name ?? "";
            return this;
        }

        public MonitorLine Note(string text)
        {
            note = text ?? "";
            return this;
        }

        public MonitorLine Name(string text) => Add(text, MonitorCellKind.Name, false);
        public MonitorLine Origin(string text) => Add(text, MonitorCellKind.Origin, false);
        public MonitorLine Live(string text, bool changed = false) => Add(text, MonitorCellKind.Live, changed);

        public MonitorLine Opens(string id)
        {
            dataId = id ?? "";
            return this;
        }

        public MonitorLine Opens(UnityEngine.Object target)
        {
            asset = target;
            return this;
        }

        public string Text(int column) => column >= 0 && column < cells.Count ? cells[column].text : "";

        // 방금 더한 칸을 고칠 수 있게 한다.
        public MonitorLine Edit(MonitorEdit edit)
        {
            if (cells.Count > 0) cells[cells.Count - 1].edit = edit;
            return this;
        }

        public MonitorLine Act(string label, string tooltip, Action run, bool enabled = true, bool primary = false)
        {
            acts.Add(new MonitorAct { label = label, tooltip = tooltip, run = run, enabled = enabled, primary = primary });
            return this;
        }

        public MonitorAct FindAct(string label) => acts.FirstOrDefault(a => a.label == label);

        // 그 칸의 입력(없으면 null).
        public MonitorEdit EditOf(int column) => column >= 0 && column < cells.Count ? cells[column].edit : null;

        MonitorLine Add(string text, MonitorCellKind kind, bool changed)
        {
            cells.Add(new MonitorCell { text = text ?? "", kind = kind, changed = changed });
            return this;
        }
    }

    public sealed class MonitorTable
    {
        public string title = "";
        public string caption = "";
        // 줄이 없을 때 보일 글.
        public string empty = "";
        // 판에서: 그리는 모양 · 옅게 적는 이름(null이면 표 이름, 빈 글자면 적지 않는다) · 놓는 순서(작은 것부터) · 판에 그리지 않음(플로우 줄 · 인스펙터만 쓰는 표).
        public MonitorTableStyle style;
        public string label;
        public int order;
        public bool hidden;
        // Hand 모양: 카드 줄의 왼쪽 · 오른쪽에 단추로 두는 더미 이름(줄의 section이 이 이름이면 그 더미에 든 카드다).
        public readonly List<string> pilesBefore = new List<string>();
        public readonly List<string> pilesAfter = new List<string>();
        // 줄 끝의 '도감에서 꺼내기' 단추(없으면 null). Hand 모양에서는 picks의 '생성'과 같은 것이다.
        public MonitorPick pick;
        // Hand 모양: 더미 줄 아래의 고르는 버튼들(드로우 · 생성 · 버리기 · 소멸 — 누르면 고르는 팝업이 뜬다).
        public readonly List<MonitorPick> picks = new List<MonitorPick>();
        public MonitorPick FindPick(string label) => picks.FirstOrDefault(p => p.label == label);
        // 이 표 아래에 둘 쪽 버튼 묶음 · 이 표의 카드를 골랐을 때 인스펙터에 보일 쪽 버튼 묶음.
        public readonly List<string> pageActs = new List<string>();
        public string actGroup = "";

        public string Label => label ?? title;

        public MonitorTable In(string boardLabel, int boardOrder)
        {
            label = boardLabel;
            order = boardOrder;
            return this;
        }

        public bool InPile(MonitorLine line) => pilesBefore.Contains(line.section) || pilesAfter.Contains(line.section);

        // 판에 카드로 보이는 줄(더미에 든 것은 팝업에서 보인다).
        public IEnumerable<MonitorLine> OnBoard => hidden ? Enumerable.Empty<MonitorLine>() : lines.Where(l => !InPile(l));
        public readonly List<MonitorColumn> columns = new List<MonitorColumn>();
        public readonly List<MonitorLine> lines = new List<MonitorLine>();

        public MonitorTable Column(string name, MonitorCellKind kind, float width = 0)
        {
            columns.Add(new MonitorColumn { name = name, kind = kind, width = width });
            return this;
        }

        public MonitorLine Line()
        {
            var line = new MonitorLine();
            lines.Add(line);
            return line;
        }

        // 첫 칸(이름)으로 줄을 찾는다.
        public MonitorLine Find(string name) => lines.FirstOrDefault(l => l.Text(0) == name);
    }

    public sealed class MonitorPage
    {
        public string key = "";
        public string title = "";
        // 머리 줄 한 줄(지금 어디인지).
        public string status = "";
        // 지금 이 씬이 돌고 있다.
        public bool active;
        public readonly List<MonitorTable> tables = new List<MonitorTable>();
        // 쪽의 기능 버튼 · 그 버튼이 쓰는 입력 · 되감을 흐름 지점 · 방금 일어난 일(새것부터).
        public readonly List<MonitorAct> acts = new List<MonitorAct>();
        public readonly List<MonitorEdit> inputs = new List<MonitorEdit>();
        public readonly List<MonitorFlowLine> flow = new List<MonitorFlowLine>();
        public readonly List<string> log = new List<string>();
        // 기능 버튼 위에 보일 한 줄(대상 등).
        public string note = "";
        // 플로우 줄(스토리 지도 — 없으면 null). 노드의 자세한 것은 숨은 표 '플로우'의 줄이다.
        public MonitorMap map;

        // 그 표의 고르는 버튼(label을 비우면 '도감에서 꺼내기').
        public MonitorPick FindPick(string tableTitle, string label = "") =>
            string.IsNullOrEmpty(label) ? Table(tableTitle)?.pick : Table(tableTitle)?.FindPick(label);

        public MonitorTable Table(string title) => tables.FirstOrDefault(t => t.title == title);

        public MonitorAct Act(string group, string label, string tooltip, Action run, bool enabled = true, bool primary = false)
        {
            var act = new MonitorAct { group = group, label = label, tooltip = tooltip, run = run, enabled = enabled, primary = primary };
            acts.Add(act);
            return act;
        }

        public MonitorAct FindAct(string label) => acts.FirstOrDefault(a => a.label == label);

        public MonitorTable Add(string title, string caption = "")
        {
            var table = new MonitorTable { title = title, caption = caption };
            tables.Add(table);
            return table;
        }

        // 보이는 것이 바뀌었는지 견주는 글자(창은 이것이 바뀔 때만 다시 그린다).
        public string Signature()
        {
            var text = new System.Text.StringBuilder();
            text.Append(key).Append('|').Append(status).Append('|').Append(note).Append('|').Append(active ? '1' : '0');
            foreach (var act in acts) text.Append('!').Append(act.group).Append(act.label).Append(act.enabled ? '1' : '0').Append(act.amount ? 'a' : ' ');
            foreach (var input in inputs) text.Append('?').Append(input.label);
            foreach (var table in tables)
            {
                text.Append('#').Append(table.title).Append('|').Append(table.caption);
                foreach (var line in table.lines)
                {
                    text.Append('\n').Append(line.dim ? 'd' : ' ').Append(line.marked ? 'm' : ' ');
                    text.Append(line.title).Append('^').Append(line.summary).Append('^').Append(line.note).Append('^').Append(line.section).Append('^');
                    foreach (var cell in line.cells) text.Append(cell.text).Append(cell.changed ? '*' : '|').Append(cell.edit != null ? cell.edit.locked ? 'l' : 'e' : ' ');
                    foreach (var act in line.acts) text.Append('!').Append(act.label).Append(act.enabled ? '1' : '0');
                }
            }
            foreach (var table in tables.Where(t => t.pick != null)) text.Append('+').Append(table.title).Append(table.pick.options.Count).Append(table.pick.enabled ? '1' : '0');
            foreach (var table in tables)
                foreach (var pick in table.picks) text.Append('+').Append(pick.label).Append(pick.options.Count).Append(pick.enabled ? '1' : '0');
            if (map != null) text.Append('%').Append(map.Signature());
            foreach (var point in flow) text.Append('~').Append(point.label).Append(point.current ? '1' : '0');
            foreach (var line in log) text.Append('>').Append(line);
            return text.ToString();
        }
    }

    public static class SceneMonitor
    {
        public const string IdleKey = "";
        public const string StoryKey = "story";
        public const string ChoiceKey = "choice";

        // 쪽의 버튼 묶음 이름.
        public const string GroupFlow = "진행";
        public const string GroupTarget = "대상에게";
        // 줄의 버튼 가운데 '기능 버튼의 대상으로 고르기'(창은 카드를 고를 때 이것을 누른다).
        public const string ActTarget = "대상";
        public const string ActDraw = "드로우";
        public const string ActCreate = "생성";
        public const string ActDiscard = "버리기";
        public const string ActExhaust = "소멸";
        public const string GroupEnd = "끝내기";
        // 씬 종류: 플레이 전(지도만 보인다).
        public const string DesignKey = "design";
        // 표 이름.
        public const string FlowTable = "플로우";
        public const string MapTable = "지도";
        public const string ResultTable = "결과";
        public const string SkillTable = "스킬";
        // 줄의 버튼: 플로우 노드의 처음으로 바로 가기.
        public const string ActJump = "여기서부터 시작";
        // 지금 노드를 그 결과로 끝내는 버튼 이름의 머리("결과 승").
        public const string ActResult = "결과 ";
        public const string ActRestart = "처음부터 다시";
        // 스킬이 있는 곳.
        public const string PileHand = "핸드";
        public const string PileDeck = "덱";
        public const string PileDiscard = "버려진 덱";
        public const string PileExhaust = "소멸 덱";

        const string None = "—";
        const int LogLines = 14;

        // 지금 플레이 중인 씬의 쪽 하나. host는 재생 중인 장면 · 흐름 지점을 읽을 창구(없으면 판 데이터에 적힌 것만 보이고 되감기 지점이 없다).
        public static MonitorPage Current(GameSession session, StoryHost host = null, MonitorOptions options = null) =>
            Page(session, host, ActiveKey(session, host), options);

        // 씬 종류를 정해 그 쪽을 만든다(테스트 · 지금 씬이 아닌 쪽을 볼 때).
        public static MonitorPage Page(GameSession session, StoryHost host, string key, MonitorOptions options = null)
        {
            options = options ?? new MonitorOptions();
            MonitorPage page;
            var extension = SceneMonitorExtensions.For(key);
            if (extension != null) page = extension.Page(session, host, options);
            else switch (key)
            {
                case ChoiceKey: page = ChoicePage(session, host); break;
                case StoryKey: page = StoryPage(session, host); break;
                default: page = IdlePage(session); break;
            }
            page.active = key == ActiveKey(session, host);
            AddFlowMap(page, session);
            AddFlow(page, session, host);
            AddLog(page, session);
            return page;
        }

        // 지금 돌고 있는 씬 종류(없으면 빈 글자). 장면이 선택을 기다리는 동안은 선택지다(host가 있어야 안다).
        public static string ActiveKey(GameSession session, StoryHost host = null)
        {
            var story = StoryOf(session);
            if (story == null) return IdleKey;
            foreach (var extension in SceneMonitorExtensions.All)
                if (extension.IsActive(session)) return extension.Key;
            if (!story.IsActive) return IdleKey;
            return host != null && host.Scene.IsActive && host.Scene.Phase == ScenePhase.Choosing ? ChoiceKey : StoryKey;
        }

        public static string Title(string key)
        {
            switch (key)
            {
                case StoryKey: return "이야기";
                case ChoiceKey: return "선택지";
                case IdleKey: return "씬 없음";
                default: return SceneMonitorExtensions.For(key)?.Title ?? key;
            }
        }

        // 이 화면 플레이어의 이야기 진행(이야기를 쓰지 않는 세션이면 null).
        public static StoryState StoryOf(GameSession session) => StoryKeys.Has(session) ? StoryKeys.State(session.Game) : null;

        // ── 조작 ─────────────────────────────────────────────────

        // 버튼을 누른다. 안 되면 까닭을 돌려주고(플레이어용 실패 · 예외) 아무것도 바뀌지 않는다. 되면 null.
        public static string Run(StoryHost host, MonitorAct act)
        {
            if (act == null || act.run == null) return "할 수 있는 일이 없습니다.";
            if (!act.enabled) return string.IsNullOrEmpty(act.tooltip) ? "지금은 할 수 없습니다." : act.tooltip;
            return Guarded(host, act.run);
        }

        // 칸의 값을 고친다(edit.number · edit.flag에 새 값을 넣고 부른다).
        public static string Apply(StoryHost host, MonitorEdit edit)
        {
            if (edit == null || edit.apply == null) return "고칠 수 없는 값입니다.";
            return Guarded(host, () => edit.apply(edit));
        }

        // 목록에서 하나를 골라 부른다(도감에서 꺼내기).
        public static string Pick(StoryHost host, MonitorPick pick, string option)
        {
            if (pick == null || pick.run == null) return "고를 수 있는 것이 없습니다.";
            if (!pick.enabled) return string.IsNullOrEmpty(pick.tooltip) ? "지금은 할 수 없습니다." : pick.tooltip;
            if (!pick.options.Contains(option)) return pick.section.Length > 0 ? $"{pick.section}에 '{option}'이(가) 없습니다." : $"도감에 '{option}'이(가) 없습니다.";
            return Guarded(host, () => pick.run(option));
        }

        // 마지막 행동 하나를 되돌린다(되돌릴 것이 없으면 까닭).
        public static string Undo(GameSession session, StoryHost host)
        {
            if (session == null || session.UndoCount == 0) return "되돌릴 행동이 없습니다.";
            return Guarded(host, () => session.Undo());
        }

        static string Guarded(StoryHost host, Action run)
        {
            try
            {
                run();
                return null;
            }
            catch (GameFailure failure)
            {
                return string.IsNullOrEmpty(failure.Fallback) ? failure.Message : failure.Fallback;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return exception.Message;
            }
            finally
            {
                // 되돌렸으면 장면을 판 데이터에 맞추고, 새로 멈춘 곳이면 흐름 지점을 남긴다.
                host?.Tick(0);
            }
        }

        // 규칙 함수를 개발 행동 하나로 부른다(기록 · Undo가 게임 행동과 같다).
        public static void Do(GameApi game, string label, Action edit) =>
            game.Do(new DeveloperEditAction { label = "씬 모니터 · " + label, Edit = edit });

        // ── 이벤트 쏘기 ──────────────────────────────────────────

        // 프로젝트 · GBible의 이벤트([GameEvent]) 전부, 에디터 이름순. 트리거 · 기믹 · 상태 효과가 받는 것과 같은 이벤트다.
        public static List<Type> EventTypes() =>
            TypeCache.GetTypesWithAttribute<GameEventAttribute>()
                .Where(t => t.GetCustomAttribute<GameEventAttribute>() != null && !t.IsAbstract && (t.IsValueType || t.GetConstructor(Type.EmptyTypes) != null))
                .OrderBy(EventName, StringComparer.Ordinal).ToList();

        public static string EventName(Type type)
        {
            var name = type.GetCustomAttribute<GameEventAttribute>()?.DisplayName;
            return string.IsNullOrEmpty(name) ? type.Name : name;
        }

        // 값을 채울 수 있는 필드(글자 · 숫자 · 참거짓 · 고르는 값).
        public static List<FieldInfo> EventFields(Type type) =>
            type.GetFields(BindingFlags.Public | BindingFlags.Instance)
                .Where(f => !f.IsInitOnly && (f.FieldType == typeof(string) || f.FieldType == typeof(bool) || f.FieldType.IsEnum || IsNumber(f.FieldType))).ToList();

        // 이벤트를 값을 채워 count번 쏜다(행동 하나 — 값을 덮어쓰지 않고, 그 이벤트를 받는 트리거 · 기믹이 게임처럼 반응한다). 안 되면 까닭.
        public static string Fire(GameSession session, StoryHost host, Type type, IDictionary<string, string> values, int count = 1)
        {
            if (session == null || type == null) return "쏠 이벤트가 없습니다.";
            return Guarded(host, () =>
            {
                var events = new List<object>();
                for (int i = 0; i < Math.Max(1, Math.Min(count, 1000)); i++) events.Add(Fill(type, values));
                session.SimulateEvents(events, "씬 모니터");
            });
        }

        static object Fill(Type type, IDictionary<string, string> values)
        {
            var instance = Activator.CreateInstance(type);
            if (values == null) return instance;
            foreach (var field in EventFields(type))
            {
                if (!values.TryGetValue(field.Name, out var text) || text == null) continue;
                object value;
                if (field.FieldType == typeof(string)) value = text;
                else if (field.FieldType == typeof(bool)) value = text == "true" || text == "True" || text == "1";
                else if (field.FieldType.IsEnum) value = text.Length == 0 ? Activator.CreateInstance(field.FieldType) : Enum.Parse(field.FieldType, text);
                else value = Convert.ChangeType(text.Length == 0 ? 0 : double.Parse(text, System.Globalization.CultureInfo.InvariantCulture), field.FieldType, System.Globalization.CultureInfo.InvariantCulture);
                field.SetValue(instance, value);
            }
            return instance;
        }

        static bool IsNumber(Type type)
        {
            switch (Type.GetTypeCode(type))
            {
                case TypeCode.Int32:
                case TypeCode.Int64:
                case TypeCode.Single:
                case TypeCode.Double:
                    return !type.IsEnum;
                default:
                    return false;
            }
        }

        // ── 플로우 줄(모든 쪽) ───────────────────────────────────

        // 플레이 전: 지도만 보인다(노드를 눌러 원본을 본다).
        public static MonitorPage Design(StoryMapAsset asset)
        {
            var page = new MonitorPage { key = DesignKey, title = "플레이 전" };
            page.status = asset != null ? $"지도 {asset.MapId} · 플레이 전" : "스토리 지도가 없습니다";
            page.map = FlowMaps.Build(asset);
            AddFlowTable(page, asset, null);
            return page;
        }

        // 지금 판의 지도를 플로우 줄로 붙이고, 판에 있던 '지도' · '결과' 표는 숨긴다(플로우 줄과 버튼이 대신한다).
        static void AddFlowMap(MonitorPage page, GameSession session)
        {
            var story = StoryOf(session);
            if (story == null) return;
            var game = session.Game;
            var asset = StoryRules.FindMap(game, story.map);
            var settings = StoryRules.Settings(game);
            page.map = FlowMaps.Build(asset, story, new GameStoryValues(game), story.map.Length == 0 ? settings?.startId : null);
            foreach (var table in page.tables.Where(t => t.title == MapTable || t.title == ResultTable)) table.hidden = true;
            AddFlowTable(page, asset, game);
        }

        // 숨은 표 '플로우': 노드마다 한 줄(창이 노드를 고르면 인스펙터에 이 줄이 뜬다). game이 있으면 '여기서부터'와 지금 노드를 결과로 넘기는 버튼이 붙는다.
        static void AddFlowTable(MonitorPage page, StoryMapAsset asset, GameApi game)
        {
            var map = page.map;
            if (map == null || asset == null) return;
            var table = page.Add(FlowTable).In(FlowTable, 99);
            table.hidden = true;
            table.Column("노드", MonitorCellKind.Name).Column("대상", MonitorCellKind.Origin).Column("다음 노드", MonitorCellKind.Origin);
            var results = page.Table(MapTable);
            foreach (var node in map.nodes)
            {
                var source = asset.graph.Find(node.id) as MapNode;
                var outs = node.outs.Select(o => $"{o.label} → {(o.Wired ? map.Find(o.to)?.name ?? "?" : NoWire(source, o.label, "선 없음({0})"))}").ToList();
                // 지금 노드인지 · 지나온 길 · 갈 길은 그래프가 보인다(노드의 색 · 칩의 ✓ ▶) — 여기에는 적지 않는다.
                var line = table.Line().Name(node.key).Origin(Target(source)).Origin(outs.Count == 0 ? None : string.Join("\n", outs));
                line.Card(node.name, node.kind);
                if (source is SceneMapNode scene) line.Opens(scene.scene);
                else if (source is BattleMapNode battle) line.Opens(battle.battleId);
                if (game == null) continue;
                var id = node.id;
                if (node.current) line.Act(ActRestart, "이 노드를 처음부터 다시 합니다(장면은 첫 대사부터 · 전투는 처음 판부터 — 프로젝트의 이음이 다시 연다). 이야기 값은 그대로 둡니다(되돌릴 수 있습니다).", () => game.Do(new JumpToStoryNode { node = id }));
                else line.Act(ActJump, "이 노드의 처음으로 바로 건너뜁니다. 이야기 값은 그대로 두고, 지나온 길 표시는 비웁니다(되돌릴 수 있습니다).", () => game.Do(new JumpToStoryNode { node = id }), true, true);
                if (!node.current || results == null) continue;
                foreach (var result in results.lines.Where(l => l.Text(0).StartsWith("결과 '", StringComparison.Ordinal) && l.acts.Count > 0))
                {
                    var act = result.acts[0];
                    var name = FlowMaps.ResultLabel(result.Text(0).Substring(4).TrimEnd('\''));
                    line.Act(ActResult + name, act.tooltip, act.run, act.enabled);
                    var way = node.outs.FirstOrDefault(o => o.label == name);
                    line.acts[line.acts.Count - 1].caption = way == null ? name : $"{name} → {(way.Wired ? map.Find(way.to)?.name ?? "?" : "선 없음")}";
                }
            }
        }

        static string Target(MapNode node)
        {
            switch (node)
            {
                case SceneMapNode scene: return scene.scene != null ? $"장면 그래프 {scene.scene.SceneId}" : "장면 그래프 없음";
                case BattleMapNode battle: return $"전투 {Show(battle.battleId)}";
                case MapBranchNode branch: return $"조건 {Show(branch.Summary)}";
                case EndingMapNode ending: return $"엔딩 {Show(ending.endingId)}";
                default: return None;
            }
        }

        // 판에 있던 결과 줄의 버튼을 쪽 버튼(끝내기 묶음)으로도 낸다.
        public static void AddEndActs(MonitorPage page)
        {
            foreach (var table in page.tables.Where(t => t.title == MapTable || t.title == ResultTable))
                foreach (var line in table.lines.Where(l => l.Text(0).StartsWith("결과 '", StringComparison.Ordinal) && l.acts.Count > 0))
                {
                    var act = line.acts[0];
                    page.Act(GroupEnd, FlowMaps.ResultLabel(line.Text(0).Substring(4).TrimEnd('\'')), act.tooltip, act.run, act.enabled);
                }
        }

        // ── 흐름 지점 · 방금 일어난 일(모든 쪽) ──────────────────

        static void AddFlow(MonitorPage page, GameSession session, StoryHost host)
        {
            if (session == null || host == null) return;
            var points = host.Flow.Points;
            var now = session.HistoryMark;
            for (int i = points.Count - 1; i >= 0; i--)
            {
                var point = points[i];
                var current = point.mark >= now;
                page.flow.Add(new MonitorFlowLine
                {
                    label = point.label, kind = point.kind, current = current,
                    rewind = new MonitorAct
                    {
                        label = "여기로", enabled = !current,
                        tooltip = current ? "지금 자리입니다." : "이 지점 뒤에 일어난 일을 모두 되돌립니다(값 · 난수 · 지도 자리 · 그 뒤의 모든 행동).",
                        run = () => host.Flow.RewindTo(point),
                    },
                });
            }
        }

        static void AddLog(MonitorPage page, GameSession session)
        {
            if (session == null) return;
            var recent = new List<JournalEntry>();
            foreach (var entry in session.Journal.Entries)
            {
                if (entry.Kind != JournalKind.Action && entry.Kind != JournalKind.Event && entry.Kind != JournalKind.Undo
                    && entry.Kind != JournalKind.Warning && entry.Kind != JournalKind.Error) continue;
                recent.Add(entry);
            }
            for (int i = recent.Count - 1; i >= 0 && page.log.Count < LogLines; i--)
                page.log.Add($"{LogKind(recent[i].Kind)} {recent[i].Message}");
        }

        static string LogKind(JournalKind kind)
        {
            switch (kind)
            {
                case JournalKind.Action: return "행동";
                case JournalKind.Event: return "이벤트";
                case JournalKind.Undo: return "되돌림";
                case JournalKind.Warning: return "경고";
                default: return "오류";
            }
        }

        // ── 씬 없음(판을 시작하지 않았거나 엔딩에 닿았다) ────────

        static MonitorPage IdlePage(GameSession session)
        {
            var page = new MonitorPage { key = IdleKey, title = Title(IdleKey) };
            var story = StoryOf(session);
            if (story == null)
            {
                page.status = "판 데이터가 없습니다";
                return page;
            }
            page.status = story.ended ? $"이야기가 끝났습니다 — 엔딩 {Show(story.ending)}" : "이야기를 시작하지 않았습니다";
            page.Act(GroupFlow, "새 판 시작", "판을 새로 시작합니다(DB › 시작 파일의 새 판 행동이 돕니다 — 보통 '이야기 시작').", () => GBibleRuntime.StartNewRun(session), GBibleRuntime.Session == session, true);
            AddRecord(page, session.Game);
            return page;
        }

        // ── 이야기(지도 · 장면 · 이야기 값) ───────────────────────

        static MonitorPage StoryPage(GameSession session, StoryHost host)
        {
            var page = new MonitorPage { key = StoryKey, title = Title(StoryKey) };
            var story = StoryOf(session);
            if (story == null)
            {
                page.status = "판 데이터가 없습니다";
                return page;
            }
            var game = session.Game;
            var node = story.IsActive ? StoryRules.CurrentNode(game) : null;
            var scene = host != null && host.Scene.IsActive ? host.Scene : null;
            page.status = story.ended ? $"끝남 — 엔딩 {Show(story.ending)}"
                : story.IsActive ? $"지도 {story.map} · {Describe(node)}"
                : "이야기를 시작하지 않았습니다";

            if (scene != null)
            {
                page.Act(GroupFlow, "대사 넘기기", "글자를 다 보이고 다음으로 넘깁니다(클릭 한 번과 같습니다).", () => NextLine(scene), scene.Line != null, true);
                page.Act(GroupFlow, "다음 선택까지", "다음 선택(또는 장면 끝)까지 건너뜁니다. 값 바꾸기 · 신호는 그대로 일어납니다.", () => scene.SkipToChoice(), scene.Phase != ScenePhase.Choosing);
            }
            else
                foreach (var extension in SceneMonitorExtensions.All) extension.StoryPage(page, session, node);

            AddScene(page, session, host);
            AddMap(page, session, host);
            AddValues(page, session, host);
            AddChoices(page, session, host, false);
            AddRecord(page, game);
            return page;
        }

        // 클릭 한 번: 글자가 나오는 중이면 다 보이고, 다 나왔으면 다음으로.
        static void NextLine(SceneRunner scene)
        {
            scene.FastForward();
            var cooldown = scene.ClickCooldown;
            scene.ClickCooldown = 0f;
            try
            {
                scene.Tick(cooldown + 0.01f);
                scene.FastForward();
                scene.Advance();
            }
            finally
            {
                scene.ClickCooldown = cooldown;
            }
        }

        static void AddScene(MonitorPage page, GameSession session, StoryHost host)
        {
            var story = StoryOf(session);
            var scene = host != null && host.Scene.IsActive ? host.Scene : null;
            var playing = page.Add("장면", "재생 중인 장면과 지금 대사");
            playing.pageActs.Add(GroupFlow);
            playing.Column("항목", MonitorCellKind.Name, 110).Column("그래프(원본)", MonitorCellKind.Origin).Column("지금", MonitorCellKind.Live);
            playing.empty = "지금 재생 중인 장면이 없습니다.";
            if (scene != null)
            {
                var graph = scene.Scene.graph;
                playing.Line().Name("장면").Origin($"{scene.Scene.SceneId} · 대사 {graph.OfType<LineNode>().Count(l => !(l is ClickNode))}개 · 선택 {graph.OfType<ChoiceNode>().Count()}개")
                    .Live(PhaseName(scene.Phase)).Opens(scene.Scene);
                if (scene.Line != null)
                    playing.Line().Name("대사").Origin($"{scene.Line.Summary}: {OneLine(scene.Line.text)}")
                        .Live($"글자 {scene.VisibleCharacters}/{scene.TextLength}" + (scene.LineWasRead ? " · 읽은 대사" : ""))
                        .Act("넘기기", "글자를 다 보이고 다음으로 넘깁니다.", () => NextLine(scene));
                if (scene.Choice != null)
                    playing.Line().Name("선택").Origin($"선택지 {scene.Choice.options.Count}개").Live($"고를 수 있는 것 {scene.Choices.Count(c => c.Enabled)}개", true);
            }
            else if (story.scene != null)
            {
                playing.Line().Name("장면").Origin(story.scene.scene).Live("저장된 진행(화면이 아직 열지 않음)").Opens(StoryRules.CurrentSceneNode(session.Game)?.scene);
            }
        }

        // 지도: 지금 노드와, 결과마다 어디로 가는지. 줄의 버튼은 그 결과로 노드를 끝내 다음 씬으로 넘어간다(승패 · 선택에 따른 씬 전환).
        public static void AddMap(MonitorPage page, GameSession session, StoryHost host)
        {
            var game = session.Game;
            var story = StoryOf(session);
            if (story == null) return;
            var map = story.map.Length > 0 ? StoryRules.FindMap(game, story.map) : null;
            var node = map?.graph.Find(story.node) as MapNode;
            var where = page.Add(MapTable, "지금 노드와, 결과마다 넘어갈 다음 노드");
            where.order = 9;
            where.Column("항목", MonitorCellKind.Name, 110).Column("그래프(원본)", MonitorCellKind.Origin).Column("지금", MonitorCellKind.Live);
            where.empty = "이야기를 시작하면 보입니다.";
            if (map == null) return;

            where.Line().Name("지도").Origin($"{map.MapId} · 노드 {map.graph.nodes.Count}개").Live(story.ended ? "끝남" : "진행 중").Opens(map);
            where.Line().Name("지금 노드").Origin(Describe(node)).Live($"{story.trail.Count + 1}번째 노드").Opens((node as SceneMapNode)?.scene);
            if (node is MapRequestNode request && !story.ended)
                foreach (var result in request.Results)
                {
                    var next = map.graph.Next(request, MapRequestNode.ResultPort(result)) as MapNode;
                    var to = next != null ? "→ " + Describe(next) : NoWire(request, result, "선 없음 → {0}");
                    // 분기 노드로 이어지면 지금 값으로 어디에 닿는지까지 보인다.
                    var lands = next is MapBranchNode ? "지금 값이면 → " + Describe(Through(game, map, next)) : "";
                    var line = where.Line().Name($"결과 '{result}'").Origin(to).Live(lands);
                    var name = result;
                    if (!SceneMonitorExtensions.All.Any(e => e.MapResult(line, game, request, result, next)))
                        line.Act("이 결과로", next != null ? "지금 노드를 이 결과로 끝내고 다음 노드로 갑니다(장면이 남았어도 끊습니다)." : "이 결과에서 나가는 선이 없습니다.",
                            () => game.Do(new CompleteStoryNode { result = name }), next != null);
                }
            where.Line().Name("지나온 길").Origin("").Live(story.trail.Count == 0 ? None : string.Join(" → ", story.trail.Select(s => Show(s.result))));
        }

        // 이야기 값: 지금 값은 칸에서 바로 고친다(행동 '이야기 값 바꾸기' — 장면의 값 바꾸기 노드와 같은 길).
        static void AddValues(MonitorPage page, GameSession session, StoryHost host)
        {
            var game = session.Game;
            var story = StoryOf(session);
            if (story == null) return;
            var map = story.map.Length > 0 ? StoryRules.FindMap(game, story.map) : null;
            var node = map?.graph.Find(story.node) as MapNode;
            var scene = host != null && host.Scene.IsActive ? host.Scene.Scene : (node as SceneMapNode)?.scene;
            var table = page.Add("이야기 값", "숫자 · 플래그와 그 값을 보는 조건");
            table.style = MonitorTableStyle.Values;
            table.Column("값", MonitorCellKind.Name, 110).Column("보는 조건(원본)", MonitorCellKind.Origin).Column("지금", MonitorCellKind.Live, 120);
            table.empty = "아직 이야기 값이 없습니다.";
            var reads = Reads(game, map, scene, node);
            var reader = new GameStoryValues(game);
            foreach (var name in story.numbers.Keys.Concat(reads.Where(r => !r.flag).Select(r => r.name)).Distinct().OrderBy(n => n, StringComparer.Ordinal))
            {
                var key = name;
                table.Line().Name(name).Origin(Conditions(reads, name, false)).Live(reader.GetNumber(name).ToString("0.##"), story.numbers.ContainsKey(name)).Note(reads.Any(r => r.name == name && !r.flag) ? Conditions(reads, name, false) : "")
                    .Edit(new MonitorEdit
                    {
                        kind = MonitorEditKind.Number, label = name, number = reader.GetNumber(name), tooltip = "이야기 값(숫자)을 이 값으로 정합니다.",
                        apply = e => game.Do(new ChangeStoryValues { scene = "씬 모니터", Changes = new List<StoryChange> { new SetNumber { value = key, amount = e.number } } }),
                    });
            }
            foreach (var name in story.flags.Keys.Concat(reads.Where(r => r.flag).Select(r => r.name)).Distinct().OrderBy(n => n, StringComparer.Ordinal))
            {
                var key = name;
                table.Line().Name(name).Origin(Conditions(reads, name, true)).Live(reader.GetFlag(name) ? "켜짐" : "꺼짐", reader.GetFlag(name)).Note(reads.Any(r => r.name == name && r.flag) ? Conditions(reads, name, true) : "")
                    .Edit(new MonitorEdit
                    {
                        kind = MonitorEditKind.Flag, label = name, flag = reader.GetFlag(name), tooltip = "이야기 값(플래그)을 켜거나 끕니다.",
                        apply = e => game.Do(new ChangeStoryValues { scene = "씬 모니터", Changes = new List<StoryChange> { new SetFlag { flag = key, on = e.flag } } }),
                    });
            }
        }

        static void AddRecord(MonitorPage page, GameApi game)
        {
            var saved = StoryRules.Record(game);
            var record = page.Add("기록", "판이 끝나도 남는 것(프로필)");
            record.Column("항목", MonitorCellKind.Name, 110).Column("지금", MonitorCellKind.Live);
            record.Line().Name("읽은 대사").Live($"{saved.readLines.Count}개");
            record.Line().Name("본 엔딩").Live(saved.endings.Count == 0 ? None : string.Join(", ", saved.endings));
            foreach (var extension in SceneMonitorExtensions.All) extension.Record(record, game);
        }

        // 분기 노드는 지금 값으로 어느 쪽으로 갈지 따라가 실제로 닿을 노드를 돌려준다(보기용 — 값은 바꾸지 않는다).
        static MapNode Through(GameApi game, StoryMapAsset map, MapNode node)
        {
            var values = new GameStoryValues(game);
            for (int guard = 0; guard < 32 && node is MapBranchNode branch; guard++)
            {
                var port = branch.condition == null || branch.condition.Evaluate(values) ? MapBranchNode.TruePort : MapBranchNode.FalsePort;
                if (!(map.graph.Next(branch, port) is MapNode next)) break;
                node = next;
            }
            return node;
        }

        public static string Describe(MapNode node)
        {
            switch (node)
            {
                case null: return "없음";
                case EventMapNode e: return $"이벤트 · {e.Summary}";
                case SceneMapNode s: return $"장면 · {s.Summary}";
                case BattleMapNode b: return $"전투 · {b.Summary}";
                case MapBranchNode branch: return $"분기 · {Show(branch.Summary)}";
                case EndingMapNode end: return $"엔딩 · {Show(end.endingId)}";
                case MapStartNode start: return $"시작 · {start.startId}";
                default: return string.IsNullOrEmpty(node.title) ? node.GetType().Name : node.title;
            }
        }

        static string PhaseName(ScenePhase phase)
        {
            switch (phase)
            {
                case ScenePhase.Staging: return "연출 중(대사 시작을 기다림)";
                case ScenePhase.Typing: return "글자가 나오는 중";
                case ScenePhase.Shown: return "넘기기를 기다림";
                case ScenePhase.Choosing: return "선택을 기다림";
                case ScenePhase.Playing: return "연출 중(넘긴 뒤 · 고른 뒤 — 끝나면 다음으로)";
                case ScenePhase.Ended: return "끝남";
                default: return "쉬는 중";
            }
        }

        // 프로젝트 노드가 이음 없이 '선 없음'일 때의 설명(확장이 정한다 — 전투의 '다시 함'). format의 {0}에 넣는다.
        static string NoWire(MapNode node, string result, string format)
        {
            foreach (var extension in SceneMonitorExtensions.All)
            {
                var text = extension.NoWire(node, result);
                if (!string.IsNullOrEmpty(text)) return string.Format(format, text);
            }
            return "선 없음";
        }

        static List<MonitorRead> Reads(GameApi game, StoryMapAsset map, SceneGraphAsset scene, MapNode node)
        {
            var reads = new List<MonitorRead>();
            var values = new GameStoryValues(game);
            if (scene != null)
            {
                foreach (var choice in scene.graph.OfType<ChoiceNode>())
                    foreach (var option in choice.options)
                    {
                        Collect(reads, option.condition, values, "선택지");
                        foreach (var cost in option.costs)
                            if (!string.IsNullOrEmpty(cost.value))
                                reads.Add(new MonitorRead { name = cost.value, text = $"선택지 비용 {cost.amount:0.##}", met = values.GetNumber(cost.value) >= cost.amount });
                    }
                foreach (var branch in scene.graph.OfType<BranchNode>()) Collect(reads, branch.condition, values, "장면 분기");
            }
            if (map != null)
                foreach (var branch in map.graph.OfType<MapBranchNode>()) Collect(reads, branch.condition, values, "지도 분기");
            if (node != null)
                foreach (var extension in SceneMonitorExtensions.All) extension.CollectReads(game, node, reads);
            return reads;
        }

        static void Collect(List<MonitorRead> reads, StoryCondition condition, IStoryValueReader values, string from)
        {
            switch (condition)
            {
                case GBible.Dialogue.NumberCondition number when !string.IsNullOrEmpty(number.value):
                    reads.Add(new MonitorRead { name = number.value, text = $"{from} {number.Summary}", met = number.Evaluate(values) });
                    break;
                case GBible.Dialogue.FlagCondition flag when !string.IsNullOrEmpty(flag.flag):
                    reads.Add(new MonitorRead { name = flag.flag, flag = true, text = $"{from} {flag.Summary}", met = flag.Evaluate(values) });
                    break;
                case GBible.Dialogue.AllCondition all:
                    foreach (var child in all.conditions) Collect(reads, child, values, from);
                    break;
                case GBible.Dialogue.AnyCondition any:
                    foreach (var child in any.conditions) Collect(reads, child, values, from + " 하나라도");
                    break;
                case GBible.Dialogue.NotCondition not:
                    Collect(reads, not.condition, values, from + " 아님");
                    break;
            }
        }

        // DB Block 조건(다른 규칙의 '넣을 조건' …) 가운데 이야기 값을 보는 것. from = 어디의 조건인가(보이는 글).
        public static void Collect(List<MonitorRead> reads, Condition when, string from, GameApi game)
        {
            switch (when)
            {
                case StoryFlagIs flag when !string.IsNullOrEmpty(flag.flag):
                    reads.Add(new MonitorRead { name = flag.flag, flag = true, text = $"{from}: {(flag.on ? "켜짐" : "꺼짐")}", met = when.Evaluate(game.Session) });
                    break;
                case StoryNumberIs number when !string.IsNullOrEmpty(number.value):
                    reads.Add(new MonitorRead { name = number.value, text = $"{from}: {Label(number.op)} {number.amount:0.##}", met = when.Evaluate(game.Session) });
                    break;
            }
        }

        static string Conditions(List<MonitorRead> reads, string name, bool flag)
        {
            var texts = reads.Where(r => r.name == name && r.flag == flag).Select(r => $"{r.text} {(r.met ? "✓" : "✗")}").Distinct().ToList();
            return texts.Count == 0 ? None : string.Join("   ", texts);
        }

        // ── 선택지(지금 장면의 선택 노드 전부 — 방향 고르기 · 확률 · 자원 소모를 한 쪽에) ──

        static MonitorPage ChoicePage(GameSession session, StoryHost host)
        {
            var page = new MonitorPage { key = ChoiceKey, title = Title(ChoiceKey) };
            var story = StoryOf(session);
            if (story == null)
            {
                page.status = "판 데이터가 없습니다";
                return page;
            }
            var scene = host != null && host.Scene.IsActive ? host.Scene : null;
            var asset = scene?.Scene ?? (story.IsActive ? StoryRules.CurrentSceneNode(session.Game)?.scene : null);
            if (asset == null)
            {
                page.status = "지금 장면이 없습니다";
                return page;
            }
            var count = asset.graph.OfType<ChoiceNode>().Count();
            page.status = scene?.Choice != null ? $"{asset.SceneId} · 지금 고르는 중" : count > 0 ? $"{asset.SceneId} · 선택 {count}개" : $"{asset.SceneId} · 이 장면에는 선택이 없습니다";
            AddChoices(page, session, host, true);
            AddValues(page, session, host);
            AddMap(page, session, host);
            return page;
        }

        // 지금 장면의 선택 노드마다 표 하나. 지금 고르는 선택은 줄의 버튼으로 고른다(고르면 비용 · 확률 · 값 바꾸기가 게임처럼 돌고 그 선으로 넘어간다).
        // all이 거짓이면 아직 오지 않은 선택만 미리 보인다(이야기 쪽).
        static void AddChoices(MonitorPage page, GameSession session, StoryHost host, bool all)
        {
            var game = session.Game;
            var story = StoryOf(session);
            if (story == null) return;
            var scene = host != null && host.Scene.IsActive ? host.Scene : null;
            var asset = scene?.Scene ?? (story.IsActive ? StoryRules.CurrentSceneNode(game)?.scene : null);
            if (asset == null) return;
            var nodes = asset.graph.OfType<ChoiceNode>().ToList();
            var now = scene?.Choice;
            var values = new GameStoryValues(game);
            // 지금 고르는 선택을 맨 위에.
            foreach (var choice in nodes.OrderBy(n => ReferenceEquals(n, now) ? 0 : 1))
            {
                var current = ReferenceEquals(choice, now);
                if (current && !all) continue;
                var table = page.Add(current ? "지금 고르는 선택" : $"이 장면의 선택 {nodes.IndexOf(choice) + 1}", OneLine(choice.prompt));
                table.Column("선택지", MonitorCellKind.Name, 60).Column("문구(원본)", MonitorCellKind.Origin).Column("조건 · 비용(원본)", MonitorCellKind.Origin)
                    .Column("확률 결과(원본)", MonitorCellKind.Origin).Column(current ? "지금" : "지금 값이면", MonitorCellKind.Live);
                table.empty = "선택지가 없습니다.";
                for (int i = 0; i < choice.options.Count; i++)
                {
                    var option = choice.options[i];
                    var needs = new List<string>();
                    if (option.condition != null) needs.Add($"조건 {option.condition.Summary}" + (option.showWhenLocked ? "(안 맞으면 잠긴 채 보임)" : "(안 맞으면 숨김)"));
                    foreach (var cost in option.costs) needs.Add($"비용 {cost.value} {cost.amount:0.##}");
                    var total = option.outcomes.Sum(o => o.weight);
                    var odds = option.outcomes.Count == 0 || total <= 0 ? None
                        : string.Join(" · ", option.outcomes.Select(o => $"{Show(o.name)} {o.weight / total * 100:0.#}%"));

                    // 지금 값으로 본 상태(지금 고르는 선택은 장면 실행기가 낸 것 그대로).
                    var lockedBy = ChoiceLock.None;
                    var hidden = false;
                    var shownAt = -1;
                    if (current)
                    {
                        for (int c = 0; c < scene.Choices.Count; c++)
                            if (scene.Choices[c].Index == i)
                                shownAt = c;
                        hidden = shownAt < 0;
                        if (!hidden) lockedBy = scene.Choices[shownAt].Lock;
                    }
                    else
                    {
                        if (option.condition != null && !option.condition.Evaluate(values)) lockedBy = ChoiceLock.Condition;
                        else if (option.costs.Any(c => values.GetNumber(c.value) < c.amount)) lockedBy = ChoiceLock.Cost;
                        hidden = lockedBy == ChoiceLock.Condition && !option.showWhenLocked;
                    }
                    var live = hidden ? "숨김(조건이 안 맞음)"
                        : lockedBy == ChoiceLock.Condition ? "잠김(조건이 안 맞음)"
                        : lockedBy == ChoiceLock.Cost ? "잠김(비용이 모자람)"
                        : "고를 수 있음";
                    // 이 선택지가 보는 값의 지금 값.
                    var reads = new List<MonitorRead>();
                    Collect(reads, option.condition, values, "");
                    var seen = reads.Select(r => r.flag ? $"{r.name} {(values.GetFlag(r.name) ? "켜짐" : "꺼짐")}" : $"{r.name} {values.GetNumber(r.name):0.##}")
                        .Concat(option.costs.Where(c => !string.IsNullOrEmpty(c.value)).Select(c => $"{c.value} {values.GetNumber(c.value):0.##}")).Distinct().ToList();
                    if (seen.Count > 0) live += " — " + string.Join(", ", seen);

                    var locked = hidden || lockedBy != ChoiceLock.None;
                    var line = table.Line().Name($"{i + 1}").Origin(OneLine(option.text)).Origin(needs.Count == 0 ? None : string.Join(" · ", needs)).Origin(odds).Live(live, locked);
                    line.dim = locked;
                    line.Card($"{i + 1}. {OneLine(option.text)}", hidden ? "숨김" : lockedBy != ChoiceLock.None ? "잠김" : "고를 수 있음");
                    if (current)
                    {
                        var index = shownAt;
                        line.Act("고르기", locked ? "지금 값으로는 고를 수 없습니다(이야기 값을 고치면 풀립니다)." : "이 선택지를 고릅니다(비용 · 확률 · 값 바꾸기가 게임처럼 돕니다).",
                            () => Pick(scene, index), !locked, true);
                    }
                }
            }
        }

        static void Pick(SceneRunner scene, int index)
        {
            var cooldown = scene.ClickCooldown;
            scene.ClickCooldown = 0f;
            try
            {
                scene.Tick(cooldown + 0.01f);
                if (!scene.Choose(index)) throw new InvalidOperationException("고르지 못했습니다(연출이 입력을 막고 있거나 비용 · 값 바꾸기가 되지 않습니다).");
            }
            finally
            {
                scene.ClickCooldown = cooldown;
            }
        }

        // ── 도우미 ───────────────────────────────────────────────

        public static string Show(string text) => string.IsNullOrEmpty(text) ? None : text;

        public static string OneLine(string text)
        {
            var line = (text ?? "").Replace("\r", "").Replace("\n", " ");
            return line.Length > 60 ? line.Substring(0, 60) + "…" : line;
        }

        // 열거형 값의 에디터 이름([InspectorName]).
        public static string Label(Enum value)
        {
            var field = value.GetType().GetField(value.ToString());
            return field?.GetCustomAttribute<InspectorNameAttribute>()?.displayName ?? value.ToString();
        }
    }

    // 이야기 값을 보는 조건 한 줄(이야기 값 표의 '보는 조건').
    public sealed class MonitorRead
    {
        public string name;
        public bool flag;
        public string text;
        public bool met;
    }

    // 프로젝트가 씬 모니터에 더하는 씬(전투 · 미니게임 …). 편집기 코드에서 [InitializeOnLoadMethod]로 SceneMonitorExtensions.Register(new 내것()).
    // 쪽을 만들 때 SceneMonitor의 공개 도우미(Do · AddMap · AddEndActs · Collect · Show · Label)와 표 · 줄 · 버튼(MonitorPage)을 그대로 쓴다.
    public abstract class SceneMonitorExtension
    {
        // 쪽의 키(창 · 원격 명령이 부르는 이름)와 보이는 이름.
        public abstract string Key { get; }
        public abstract string Title { get; }

        // 지금 이 씬이 돌고 있나(이야기보다 먼저 본다 — 참이면 이 쪽이 지금 쪽이다).
        public abstract bool IsActive(GameSession session);

        public abstract MonitorPage Page(GameSession session, StoryHost host, MonitorOptions options);

        // 지도의 프로젝트 노드가 그 결과에서 나가는 선이 없을 때 일어나는 일(예: "지면 바로 다시 시작"). null이면 '선 없음'.
        public virtual string NoWire(MapNode node, string result) => null;

        // 이야기 쪽에서 장면이 없을 때(지도가 프로젝트 노드에 있다) 상태 글 · 버튼을 더한다.
        public virtual void StoryPage(MonitorPage page, GameSession session, MapNode node) { }

        // 지도 표의 '결과' 줄에 버튼을 단다. 참이면 맡았다(기본 버튼 '이 결과로'를 달지 않는다).
        public virtual bool MapResult(MonitorLine line, GameApi game, MapRequestNode node, string result, MapNode next) => false;

        // 지금 지도 노드가 보는 이야기 값(전투 설정의 '넣을 조건' …)을 더한다 — SceneMonitor.Collect로.
        public virtual void CollectReads(GameApi game, MapNode node, List<MonitorRead> reads) { }

        // '기록' 표에 줄을 더한다(본 그림 …).
        public virtual void Record(MonitorTable table, GameApi game) { }
    }

#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class SceneMonitorExtensions
    {
        static readonly List<SceneMonitorExtension> List = new List<SceneMonitorExtension>();

        public static IReadOnlyList<SceneMonitorExtension> All => List;

        // 같은 키는 바꾼다(도메인 리로드 없이 다시 등록돼도 하나).
        public static void Register(SceneMonitorExtension extension)
        {
            if (extension == null) return;
            List.RemoveAll(e => e.Key == extension.Key);
            List.Add(extension);
        }

        public static SceneMonitorExtension For(string key) => string.IsNullOrEmpty(key) ? null : List.FirstOrDefault(e => e.Key == key);
    }
}
