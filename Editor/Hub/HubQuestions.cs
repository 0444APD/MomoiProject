// 통합 모니터 › 질문: `Docs/OpenQuestions.md`(답 기다리는 질문)를 블럭으로 보여 주고, 고르거나 쓴 답을 같은 문서의 '답:' 줄에 적는다.
// 지금 보는 대화가 물은 것만, 그 대화가 켜져 있을 때만 보인다(물은 대화는 HubAskers가 찾는다) — 답이 다른 대화로 가거나 꺼진 대화에 걸려 있지 않게.
// 문서가 원본이다 — 어느 AI 세션이 묻든(단계 0 · 기능 탑재 · 확인 · 인터뷰) 문서에 적으면 블럭이 되고, 창 밖에서 답해도 같다.
// 읽는 양식(GBible `Templates/OpenQuestions.md`):
//   ## Q34 · 질문 한 줄           (번호는 "Q34 ·"나 "34.")
//   설명 …                         첫 문단만 보이고 나머지는 '자세히'
//   - **추천 — 선택지:** 어떻게 되는지. 이유: 한 줄
//   - 선택지: 어떻게 되는지
//   (여럿 고르기)                  이 줄이 있으면 여럿 고른다
//   **추천:** 글                   선택지가 없는 질문이면 이 글이 '추천대로' 하나가 된다
//   **답:**                        비어 있으면 기다리는 질문
// 양식이 어긋나도 질문을 숨기지 않는다: 번호가 있으면 '답:' 줄이 빠졌어도 블럭이 되고, 답할 때 그 줄을 만든다.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace GBible.EditorTools
{
    public sealed class HubQuestion
    {
        public string Number = "";
        public string Title = "";
        public string Lead = "";      // 첫 문단
        public string More = "";      // 나머지 설명
        public bool Many;
        public string Answer = "";
        public List<(string name, string note, bool advised)> Options = new List<(string, string, bool)>();
        public string Key = "";       // 번호(없으면 제목). 같은 번호가 둘이면 뒤의 것은 제목까지 붙인다
        public string Label => Number.Length > 0 ? $"{Number}. {Title}" : Title;
    }

#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class HubQuestions
    {
        public static string FilePath = "Docs/OpenQuestions.md";
        static string Full => Path.Combine(HubLink.Project, FilePath);

        static readonly Regex Heading = new Regex(@"^##\s+(?:Q?(\d+)\s*[.·]\s*)?(.+?)\s*$");
        static readonly Regex Advised = new Regex(@"^-\s+\*\*추천\s*[—–-]\s*(.+?):?\*\*:?\s*(.*)$");
        static readonly Regex Plain = new Regex(@"^-\s+(?:\*\*)?([^:*]{1,60}?)(?:\*\*)?:(?:\*\*)?\s+(.*)$");

        static readonly Regex Mark = new Regex(@"(?m)^(?=##\s|\*\*답:\*\*)");   // 답 속의 이런 줄은 새 질문으로 읽히지 않게 한 칸 들인다

        public static DateTime Stamp => File.Exists(Full) ? File.GetLastWriteTimeUtc(Full) : DateTime.MinValue;

        public static List<HubQuestion> Read()
        {
            return File.Exists(Full) ? Split(Lines()).Select(part => part.question).ToList() : new List<HubQuestion>();
        }

        static List<string> Lines() => File.ReadAllText(Full).Replace("\r", "").Split('\n').ToList();

        // 질문마다: '답:' 줄의 자리(없으면 -1)와 다음 질문이 시작하는 자리.
        static List<(HubQuestion question, int answer, int end)> Split(List<string> lines)
        {
            var parts = new List<(HubQuestion, int, int)>();
            var keys = new HashSet<string>();
            for (int at = lines.FindIndex(l => Heading.IsMatch(l)); at >= 0;)
            {
                var next = lines.FindIndex(at + 1, l => Heading.IsMatch(l));
                var end = next < 0 ? lines.Count : next;
                var heading = Heading.Match(lines[at]);
                var q = new HubQuestion { Number = heading.Groups[1].Value, Title = heading.Groups[2].Value };
                var body = lines.GetRange(at + 1, end - at - 1);
                var answer = body.FindIndex(l => l.StartsWith("**답:**", StringComparison.Ordinal));
                if (answer >= 0 || q.Number.Length > 0)
                {
                    q.Key = q.Number.Length > 0 ? q.Number : q.Title;
                    if (!keys.Add(q.Key)) while (!keys.Add(q.Key += " " + q.Title)) { }
                    Fill(q, body, answer);
                    parts.Add((q, answer < 0 ? -1 : at + 1 + answer, end));
                }
                at = next;
            }
            return parts;
        }

        static void Fill(HubQuestion q, List<string> body, int answer)
        {
            if (answer < 0) answer = body.Count;
            else q.Answer = string.Join("\n", body.Skip(answer)).Substring("**답:**".Length).Trim();
            var lines = body.Take(answer).ToList();

            // 선택지: '추천 —'으로 시작하는 줄이 든 목록.
            var first = lines.FindIndex(l => Advised.IsMatch(l));
            if (first >= 0)
            {
                while (first > 0 && lines[first - 1].StartsWith("- ", StringComparison.Ordinal)) first--;
                var last = first;
                for (; last < lines.Count && (lines[last].StartsWith("- ", StringComparison.Ordinal) || lines[last].StartsWith("  ", StringComparison.Ordinal)); last++)
                {
                    var line = lines[last];
                    if (line.StartsWith("- 다르게", StringComparison.Ordinal)) continue;   // '직접 쓰기' 칸이 대신한다
                    var advised = Advised.Match(line);
                    var plain = Plain.Match(line);
                    if (advised.Success) q.Options.Add((advised.Groups[1].Value.Trim(), advised.Groups[2].Value.Trim(), true));
                    else if (plain.Success) q.Options.Add((plain.Groups[1].Value.Trim(), plain.Groups[2].Value.Trim(), false));
                    else if (line.StartsWith("- ", StringComparison.Ordinal)) q.Options.Add((line.Substring(2).Trim(), "", false));
                    else if (q.Options.Count > 0) { var o = q.Options[q.Options.Count - 1]; q.Options[q.Options.Count - 1] = (o.name, (o.note + " " + line.Trim()).Trim(), o.advised); }
                }
                lines.RemoveRange(first, last - first);
            }
            else
            {
                var at = lines.FindIndex(l => l.StartsWith("**추천:**", StringComparison.Ordinal));
                if (at >= 0)
                {
                    q.Options.Add(("추천대로", lines[at].Substring("**추천:**".Length).Trim(), true));
                    lines.RemoveAt(at);
                }
            }
            q.Many = lines.RemoveAll(l => l.Trim() == "(여럿 고르기)") > 0;

            var text = string.Join("\n", lines).Trim('\n', ' ');
            var cut = text.IndexOf("\n\n", StringComparison.Ordinal);
            q.Lead = cut < 0 ? text : text.Substring(0, cut);
            q.More = cut < 0 ? "" : text.Substring(cut).Trim('\n');
        }

        // 그 질문의 '답:' 줄만 고친다(쓰기 직전에 다시 읽는다 — 그사이 AI가 문서를 고쳤을 수 있다). 적은 것만 돌려준다.
        public static List<(HubQuestion question, string answer)> Write(IReadOnlyDictionary<string, string> answers)
        {
            var written = new List<(HubQuestion, string)>();
            if (!File.Exists(Full)) return written;
            var lines = Lines();
            // 뒤에서부터 적는다 — 앞의 줄 번호가 밀리지 않는다.
            foreach (var (question, answer, end) in Enumerable.Reverse(Split(lines)))
            {
                if (!answers.TryGetValue(question.Key, out var said)) continue;
                var at = answer;
                if (at < 0) for (at = end; lines[at - 1].Trim().Length == 0;) at--;
                lines.RemoveRange(at, end - at);   // 전에 적은 답의 나머지 줄까지
                if (at < lines.Count) lines.Insert(at, "");
                lines.Insert(at, "**답:** " + Mark.Replace(said.Trim(), " "));
                if (answer < 0) lines.Insert(at, "");
                written.Insert(0, (question, said.Trim()));
            }
            File.WriteAllText(Full, string.Join("\n", lines).TrimEnd('\n') + "\n");
            return written;
        }
    }

    public sealed class HubQuestionPanel : HubPanel
    {
        static string DraftFile => Path.Combine(HubLink.Root, "answers.json");   // Unity를 껐다 켜도 고른 것이 남게 파일로
        string _saved = "{}";

        // 고르다 만 답(코드를 다시 읽어도 남는다).
        sealed class Draft
        {
            public readonly List<string> Picked = new List<string>();
            public string Own = "";
            public string Text(HubQuestion q) => string.Join(", ", q.Options.Where(o => Picked.Contains(o.name)).Select(o => o.name).Concat(Own.Trim().Length > 0 ? new[] { Own.Trim() } : Array.Empty<string>()));
        }

        public override string Name => "질문";
        public override int Badge => _mine.Count(q => q.Answer.Length == 0);

        HubWindow _window;
        VisualElement _list, _elsewhere, _bar;
        Label _count;
        Button _send;
        DateTime _stamp = DateTime.MaxValue;
        List<HubQuestion> _questions = new List<HubQuestion>();
        readonly Dictionary<string, Draft> _drafts = new Dictionary<string, Draft>();
        readonly HashSet<string> _open = new HashSet<string>();
        List<HubQuestion> _mine = new List<HubQuestion>();              // 지금 보일 것
        List<(string session, int count)> _others = new List<(string, int)>();
        int _closed, _finding;
        readonly Dictionary<string, string> _askers = new Dictionary<string, string>();   // 질문의 제목 → 물은 대화
        Task<Dictionary<string, string>> _seeking;
        double _nextSeek;
        const int Tries = 3;
        int _sought;
        string _drawn = "", _othersDrawn = "";

        public override void Build(VisualElement root, HubWindow window)
        {
            _window = window;
            _stamp = DateTime.MaxValue;
            Load();
            _list = HubUi.Box("hub-questions");
            root.Add(_list);
            root.Add(_elsewhere = HubUi.Box("hub-questions"));
            (_drawn, _othersDrawn) = ("", "");
            Watch();
        }

        // 아래에 늘 붙어 있는 줄: 몇 개에 답했나 · 한꺼번에 보내기.
        public override VisualElement Footer()
        {
            _count = HubUi.Text("", "hub-dim hub-grow");
            _send = HubUi.Button("답 보내기", Send, "hub-button--main");
            _send.AddToClassList(HubLine.HumanOnly);   // 개발자의 답으로 들어간다
            _send.name = "hub-answer";
            _bar = HubUi.Box("hub-answers", _count, _send);
            Count();
            return _bar;
        }

        public override void Tick() => Watch();

        // 보일 것이 달라졌을 때만 다시 그린다(쓰는 중인 칸을 지우지 않는다).
        public override void Watch()
        {
            var stamp = HubQuestions.Stamp;
            if (stamp != _stamp)
            {
                _stamp = stamp;
                _questions = HubQuestions.Read();
                (_sought, _nextSeek, _drawn) = (0, 0, "");
            }
            Seek();
            (_mine, _closed, _finding, _others) = Sort(_questions, _askers, _window.Session, _window.IsOn(_window.Session), _sought >= Tries);
            var drawn = $"{_window.Session}|{_closed}|{_finding}|{string.Join("|", _mine.Select(q => q.Key))}";
            if (drawn != _drawn) { _drawn = drawn; Draw(); }
            var others = string.Join("|", _others.Select(o => $"{o.session} {o.count} {_window.IsOn(o.session)}"));
            if (others != _othersDrawn) { _othersDrawn = others; DrawOthers(); }
        }

        // 물은 대화를 뒤에서 찾는다. 막 올린 질문은 대화 기록에 조금 늦게 남기도 해서 못 찾으면 몇 번 더 본다.
        void Seek()
        {
            if (_seeking != null)
            {
                if (!_seeking.IsCompleted) return;
                if (_seeking.Status == TaskStatus.RanToCompletion)
                    foreach (var (title, session) in _seeking.Result) _askers[title] = session;
                _seeking = null;
                _sought++;
            }
            if (_sought >= Tries || EditorApplication.timeSinceStartup < _nextSeek) return;
            var titles = _questions.Select(q => q.Title).Where(t => !_askers.ContainsKey(t)).ToList();
            if (titles.Count == 0) return;
            _nextSeek = EditorApplication.timeSinceStartup + 2;
            var (folder, document) = (HubOrigins.Folder, HubQuestions.FilePath);
            _seeking = Task.Run(() => HubAskers.Find(folder, document, titles));
        }

        // 지금 보는 대화(here)가 물은 것만, 그 대화가 켜져 있을 때만 보인다 — 답을 받을 AI가 거기 있다. 다른 대화의 것은 어디에 몇 개인지만 알린다.
        // 누가 물었는지 끝내 찾지 못한 것(다른 컴퓨터에서 온 문서)은 숨기지 않고 켜져 있는 아무 대화에서나 보인다.
        // closed = 이 대화가 꺼져 있어 보이지 않는 수, finding = 아직 누가 물었는지 찾는 중인 수.
        public static (List<HubQuestion> mine, int closed, int finding, List<(string session, int count)> others) Sort(
            IReadOnlyList<HubQuestion> questions, IReadOnlyDictionary<string, string> askers, string here, bool on, bool sought)
        {
            string Asker(HubQuestion q) => askers.TryGetValue(q.Title, out var by) ? by : "";
            var mine = questions.Where(q => Asker(q) is var by && (by.Length > 0 ? by == here : sought)).ToList();
            var waiting = questions.Where(q => q.Answer.Length == 0).ToList();
            return (on ? mine : new List<HubQuestion>(),
                on ? 0 : mine.Count(q => q.Answer.Length == 0),
                sought ? 0 : waiting.Count(q => Asker(q).Length == 0),
                waiting.Where(q => Asker(q) is { Length: > 0 } by && by != here).GroupBy(Asker).Select(g => (g.Key, g.Count())).ToList());
        }

        void Draw()
        {
            _list.Clear();
            var waiting = _mine.Where(q => q.Answer.Length == 0).ToList();
            var answered = _mine.Where(q => q.Answer.Length > 0).ToList();
            if (_closed > 0)
            {
                _list.Add(HubUi.Text(_window.Session.Length > 0 ? "이 대화는 꺼져 있습니다" : "보고 있는 대화가 없습니다", "hub-off__title"));
                _list.Add(HubUi.Text(_window.Session.Length > 0 ? $"대화를 켜면 질문 {_closed}개가 나옵니다." : $"켜져 있는 대화를 고르면 질문 {_closed}개가 나옵니다.", "hub-dim"));
                if (_window.Session.Length > 0) _list.Add(HubUi.Button("앱에서 열기", _window.OpenInApp, "hub-button--main hub-question__open"));
            }
            else if (_mine.Count == 0 && _finding > 0) _list.Add(HubUi.Text("질문을 올린 대화를 찾는 중입니다", "hub-dim"));
            else if (_mine.Count == 0)
            {
                _list.Add(HubUi.Text("답을 기다리는 질문이 없습니다", "hub-off__title"));
                _list.Add(HubUi.Text("이 대화의 AI가 묻는 것이 생기면 여기에 쌓입니다.", "hub-dim"));
            }
            foreach (var q in waiting) _list.Add(Block(q));
            if (answered.Count > 0)
            {
                _list.Add(HubUi.Text("답함 · AI가 반영하기 전", "hub-side__label"));
                foreach (var q in answered)
                    _list.Add(HubUi.Box("hub-asked", HubUi.Text(q.Label, "hub-dim"), HubUi.Text(q.Answer, "hub-asked__answer", true)));
            }
            Count();
        }

        void DrawOthers()
        {
            _elsewhere.Clear();
            if (_others.Count == 0) return;
            _elsewhere.Add(HubUi.Text("다른 대화의 질문", "hub-side__label"));
            foreach (var (session, count) in _others)
            {
                var on = _window.IsOn(session);
                var title = HubOrigins.TitleOf(session);
                var row = HubUi.Box("hub-line hub-question__other", HubUi.Text($"{(title.Length > 0 ? title : "제목 없는 대화")} · {count}개{(on ? "" : " · 꺼짐")}", "hub-dim hub-grow hub-one"));
                row.Add(HubUi.Button("그 대화 보기", () => _window.Open(session), "hub-button--quiet"));
                _elsewhere.Add(row);
            }
        }

        VisualElement Block(HubQuestion q)
        {
            if (!_drafts.TryGetValue(q.Key, out var draft)) _drafts[q.Key] = draft = new Draft();
            var block = HubUi.Box("hub-card hub-question", HubUi.Text(q.Label, "hub-card__title"));
            if (q.Lead.Length > 0) block.Add(new HubMarkdown(q.Lead));
            if (q.More.Length > 0)
            {
                var more = new HubMarkdown(_open.Contains(q.Key) ? q.More : "");
                Button toggle = null;
                toggle = HubUi.Button(_open.Contains(q.Key) ? "접기" : "자세히", () =>
                {
                    if (!_open.Remove(q.Key)) _open.Add(q.Key);
                    more.Set(_open.Contains(q.Key) ? q.More : "");
                    toggle.text = _open.Contains(q.Key) ? "접기" : "자세히";
                }, "hub-button--quiet hub-question__more");
                block.Add(more);
                block.Add(toggle);
            }
            var options = HubUi.Box("hub-options");
            TextField own = null;
            foreach (var (name, note, advised) in q.Options)
            {
                Button row = null;
                row = HubUi.Button("", () =>
                {
                    var on = draft.Picked.Contains(name);
                    if (!q.Many)
                    {
                        draft.Picked.Clear();
                        options.Query<Button>().ForEach(b => b.RemoveFromClassList("hub-option--on"));
                        if (!on) own.value = "";   // 고르면 쓰던 답은 비운다(하나만 답이다)
                    }
                    if (on) draft.Picked.Remove(name); else draft.Picked.Add(name);
                    row.EnableInClassList("hub-option--on", !on);
                    Count();
                }, "hub-option" + (draft.Picked.Contains(name) ? " hub-option--on" : ""));
                var line = HubUi.Box("hub-line", HubUi.Text(name, "hub-option__name"));
                if (advised && name != "추천대로") line.Add(HubUi.Text("추천", "hub-option__advised"));
                row.Add(line);
                if (note.Length > 0) row.Add(HubUi.Text("<line-height=130%>" + HubMarkdown.Inline(note, false), "hub-option__note"));
                options.Add(row);
            }
            block.Add(options);
            own = new TextField { multiline = true, value = draft.Own };
            own.AddToClassList("hub-field");
            own.AddToClassList("hub-field--tall");
            own.textEdition.placeholder = q.Options.Count == 0 ? "답 쓰기" : "직접 쓰기";
            own.RegisterValueChangedCallback(e =>
            {
                draft.Own = e.newValue;
                if (!q.Many && e.newValue.Trim().Length > 0 && draft.Picked.Count > 0)
                {
                    draft.Picked.Clear();
                    options.Query<Button>().ForEach(b => b.RemoveFromClassList("hub-option--on"));
                }
                Count();
            });
            block.Add(own);
            block.Add(HubUi.Button("이 질문을 두고 대화하기", () => _window.Attach(new HubAttachment { title = "질문 " + q.Label, text = $"{HubQuestions.FilePath}의 질문 '{q.Label}'에 대해 이야기합니다. 아직 답이 아닙니다." }), "hub-button--quiet hub-question__talk"));
            return block;
        }

        Dictionary<string, string> Ready() =>
            _mine.Where(q => q.Answer.Length == 0 && _drafts.TryGetValue(q.Key, out var d) && d.Text(q).Length > 0).ToDictionary(q => q.Key, q => _drafts[q.Key].Text(q));

        void Count()
        {
            Save();
            if (_bar == null) return;
            var ready = Ready().Count;
            _bar.Show(Badge > 0);
            _count.text = $"{Badge}개 중 {ready}개에 답함";
            _send.SetEnabled(ready > 0);
        }

        void Send()
        {
            var ready = Ready();
            if (ready.Count == 0) return;
            if (!_window.IsOn(_window.Session)) { _window.Tell("방금 이 대화가 꺼졌습니다. 앱에서 열고 다시 보내 주세요. 고른 답은 그대로 있습니다.", true); return; }
            var written = HubQuestions.Write(ready);
            if (written.Count == 0) { _window.Tell("답을 적지 못했습니다. 질문 문서가 바뀌었는지 봐 주세요.", true); return; }
            foreach (var (question, _) in written) _drafts.Remove(question.Key);
            Save();
            Watch();
            _window.Answered(string.Join("\n", written.Select(w => $"- {w.question.Label} → {w.answer}")), written.Count);
        }

        void Save()
        {
            var text = MiniJson.Serialize(_drafts.Where(d => d.Value.Picked.Count > 0 || d.Value.Own.Length > 0)
            .ToDictionary(d => d.Key, d => (object)HubChat.Obj("picked", d.Value.Picked.Cast<object>().ToList(), "own", d.Value.Own)));
            if (text == _saved) return;
            _saved = text;
            Directory.CreateDirectory(HubLink.Root);
            File.WriteAllText(DraftFile, text);
        }

        void Load()
        {
            _drafts.Clear();
            if (!File.Exists(DraftFile)) return;
            Dictionary<string, object> saved;
            try { saved = MiniJson.Deserialize(File.ReadAllText(DraftFile)) as Dictionary<string, object>; }
            catch (Exception e) when (e is FormatException || e is IOException) { return; }
            if (saved == null) return;
            foreach (var key in saved.Keys)
            {
                var from = HubChat.Map(saved, key);
                var draft = new Draft { Own = HubChat.Str(from, "own") };
                draft.Picked.AddRange(HubChat.List(from, "picked").OfType<string>());
                _drafts[key] = draft;
            }
        }
    }
}
