// 통합 모니터 › 대화 내용: '화면에 그릴 것'의 목록. 세션 파일을 읽어 만든다 — 대화는 Claude 앱(이나 터미널)이 돌리고, 이 창은 보이고 말을 넣기만 한다.
//   · 열면 최근의 한 덩어리(Recent), 그 뒤로는 새로 적힌 만큼(Follow), 위로 올리면 앞의 것(Older). 맨 아래를 볼 때 오래된 것은 내려놓는다(Trim).
//   · 이 창에서 보냈지만 아직 대화에 들어가지 않은 말은 맨 아래에 둔다(HubSay).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GBible.EditorTools
{
    public enum HubItemKind { User, Text, Tool, Ask, Notice, Card }   // Card = 지금 답을 기다리는 허락 · 선택지(세션 파일이 아니라 HubLine에서 온다)
    public enum HubAnswer { None, Waiting, Answered, Gone }   // AI가 띄운 선택지: 앱에서 답을 기다리는 중 · 답함 · 답하지 않음

    // 대화의 한 토막.
    public sealed class HubItem
    {
        public HubItemKind Kind;
        public string Id = "";
        public string Text = "";
        public bool Bad;             // 실패 · 오류
        public bool Done;            // 도구: 결과가 옴
        public long At = -1;         // 세션 파일의 자리(아직 모르면 -1)
        public string Record = "";   // 세션 파일에 적힌 번호(도구는 그 일의 번호). 아직 적히지 않았으면 빈다
        public DateTime When;        // 적힌 때
        public HubWord Word;         // 내 말: 아직 대화에 들어가지 않음
        public string Tool = "";
        public Dictionary<string, object> Input = new Dictionary<string, object>();
        public HubAnswer Answer;
        public HubAsked Asked;       // Card: 답할 물음
        public long DoneAt = -1;     // 도구: 결과가 적힌 자리
        public List<HubAttachment> Attached = new List<HubAttachment>();
        public int Version;          // 바뀔 때마다 오른다(화면이 다시 그릴지 정한다)

        public string Arg(string key) => Input.TryGetValue(key, out var value) ? value as string ?? "" : "";
    }

    // 말에 붙이는 것: 글(기록 · 오류 · 고른 것 · 인용)이나 그림.
    [Serializable]
    public sealed class HubAttachment
    {
        public string title = "";
        public string text = "";
        public string image = "";   // PNG · JPG 파일 경로
        [NonSerialized] public byte[] Bytes;
        public bool IsImage => image.Length > 0 || Bytes != null;
        public bool Same(HubAttachment other) => title == other.title && text == other.text && image == other.image;
    }

    public sealed class HubChat
    {
        const string AttachMark = "[붙임: ";

        public readonly List<HubItem> Items = new List<HubItem>();
        public readonly string Session;
        public HubHolder Host { get; private set; }      // 이 대화를 켜 둔 Claude Code(없으면 null)
        public int Hosts { get; private set; } = -1;     // 켜 둔 곳의 수(아직 보지 않았으면 -1)
        public bool Listening { get; private set; }      // 말을 적으면 바로 가져가나
        public bool Working => Host != null && Host.Busy && !Host.Waits;
        public bool Holding => _say.Words.Count > 0;
        public event Action Finished;                    // 하던 일이 끝남(고친 파일이 있으면 Unity가 다시 읽게)

        readonly HubSay _say;
        readonly Dictionary<string, HubItem> _byId = new Dictionary<string, HubItem>();
        bool _edited;

        // later = 지난 것을 뒤에서 읽는다(큰 세션은 0.1초쯤 걸려 그동안 게임까지 멈춘다). 다 읽으면 Pull이 붙인다.
        public HubChat(string session, bool later = false)
        {
            Session = session;
            _say = new HubSay(session);
            if (Session.Length > 0 && File.Exists(SessionFile))
            {
                var file = SessionFile;
                (List<Dictionary<string, object>>, long, long) Read() => (HubOrigins.Back(file, long.MaxValue, Long, Deep, out var top, out var to), top, to);
                if (later) { _recent = Task.Run(Read); return; }
                Recent(Read());
            }
            Settled();
        }

        // 지난 것이 다 놓인 뒤.
        void Settled()
        {
            _say.Look();   // 코드를 다시 읽는 사이에 들어간 말은 이미 위에 있다
            Pending();
        }

        // 누가 이 대화를 켜 두었고 무엇을 하고 있나(창이 1초마다 알려 준다). 바뀌었으면 true.
        public bool See(List<HubHolder> hosts, bool listening)
        {
            var was = Host;
            Host = hosts.OrderByDescending(h => h.Busy).ThenByDescending(h => h.Turned).FirstOrDefault();
            var same = Hosts == hosts.Count && was?.Pid == Host?.Pid && was?.Busy == Host?.Busy && was?.Waits == Host?.Waits && listening == Listening;
            (Hosts, Listening) = (hosts.Count, listening);
            if (same) return false;
            var busy = Host != null && Host.Busy;
            if (!busy) foreach (var item in Items.Where(i => i.Answer == HubAnswer.Waiting)) { item.Answer = HubAnswer.Gone; Touch(item); }
            if (was != null && was.Busy && !busy && _edited) { _edited = false; Finished?.Invoke(); }
            return true;
        }

        // 지금 답을 기다리는 물음을 맨 아래에 카드로 둔다. 결과가 이미 적힌 것은 다른 곳에서 답한 것이라 놓아준다. 바뀌었으면 true.
        public bool Ask(List<HubAsked> asks)
        {
            if (Opening) return false;
            foreach (var asked in asks.Where(a => Items.Any(i => i.DoneAt >= a.From && i.Tool == a.Tool && MiniJson.Serialize(i.Input) == MiniJson.Serialize(a.Input))).ToList()) { asks.Remove(asked); HubLine.Drop(asked); }
            var gone = Items.Where(i => i.Kind == HubItemKind.Card && !asks.Contains(i.Asked)).ToList();
            foreach (var item in gone) { Items.Remove(item); _byId.Remove(item.Id); }
            var more = asks.Where(a => !_byId.ContainsKey("ask-" + a.Id)).ToList();
            foreach (var asked in more) Add(new HubItem { Kind = HubItemKind.Card, Id = "ask-" + asked.Id, Tool = asked.Tool, Input = asked.Input, Asked = asked });
            if (gone.Count + more.Count == 0) return false;
            foreach (var item in Items.Where(i => i.Answer == HubAnswer.Waiting)) Touch(item);
            return true;
        }

        // 쓰는 중인 글: 다 써서 세션 파일에 적히면 그 줄이 대신한다. 바뀌었으면 true.
        public bool Live(HubReport now)
        {
            const string id = "live";
            if (Opening) return false;
            var text = now == null || now.Turn.Length == 0 || Items.Skip(Math.Max(0, Items.Count - 40)).Any(i => i.Kind == HubItemKind.Text && i.Id != id && i.Text.StartsWith(now.Saying, StringComparison.Ordinal)) ? "" : now.Saying;
            var known = _byId.TryGetValue(id, out var item);
            if (known ? item.Text == text : text.Length == 0) return false;
            if (known && text.Length > 0) { item.Text = text; Touch(item); return true; }
            if (known) { Items.Remove(item); _byId.Remove(id); }
            else Add(new HubItem { Kind = HubItemKind.Text, Id = id, Text = text });
            return true;
        }

        public bool Asking => Items.Any(i => i.Kind == HubItemKind.Card);

        // 아직 들어가지 않은 말의 안내를 다시 그리게 한다.
        public void Repaint() { foreach (var item in Items.Where(i => i.Word != null)) Touch(item); }

        // 지금 하고 있는 일.
        public string Doing
        {
            get
            {
                var last = Items.LastOrDefault(i => i.Word == null && i.Kind != HubItemKind.Card);
                return last != null && last.Kind == HubItemKind.Tool && !last.Done ? HubWords.Doing(last.Tool, last) : "일하는 중";
            }
        }

        // ── 보내기 ────────────────────────────────────────────

        public void Say(string text, List<HubAttachment> attached) { _say.Say(text, attached); Pending(); }

        // 거둔다. 이미 가져갔으면 false.
        public bool Take(HubItem item, bool sure = false)
        {
            if (item.Word == null || !_say.Take(item.Word, sure)) return false;
            Items.Remove(item);
            _byId.Remove(item.Id);
            return true;
        }

        public void Again(HubItem item) { if (item.Word != null) { _say.Again(item.Word); Touch(item); } }

        // 보낸 말이 어디까지 갔는지 본다. 바뀌었으면 true.
        public bool Watch()
        {
            if (Opening || !_say.Look()) return false;
            Pending();
            return true;
        }

        void Pending()
        {
            foreach (var word in _say.Words)
            {
                if (!_byId.TryGetValue(word.Key, out var item)) Add(new HubItem { Kind = HubItemKind.User, Id = word.Key, Text = word.text, Attached = word.attached, Word = word });
                else Touch(item);
            }
            foreach (var item in Items.Where(i => i.Word != null && !_say.Words.Contains(i.Word)).ToList()) Settle(item);
        }

        // 대화에 들어간 말은 지금 자리로 옮긴다(기다리는 말은 늘 맨 아래에 있다).
        void Settle(HubItem item)
        {
            item.Word = null;
            Touch(item);
            if (Items.Remove(item)) Add(item);
        }

        // ── 세션 파일에서 읽기 ────────────────────────────────

        const int Long = 80, Short = 24;                                  // 열 때 · 위로 올릴 때 읽는 수
        const long Deep = 8 * 1024 * 1024, Far = 1536 * 1024;             // 거슬러 읽는 끝 · 이보다 밀렸으면 이어 읽지 않고 새로 연다
        const long Light = 96 * 1024;                                     // 이만큼까지는 그 자리에서 읽고, 많으면 뒤에서 읽는다

        long _followed;                 // 세션 파일을 어디까지 읽었나
        public long Top { get; private set; }   // 화면의 첫 줄이 시작하는 자리. 0이면 앞에 더 없다
        Task<(List<Dictionary<string, object>> said, long top)> _older;
        Task<(List<Dictionary<string, object>> said, long top, long to)> _recent;
        Task<(List<Dictionary<string, object>> said, long to)> _more;
        public bool Opening => _recent != null;              // 여는 중(아직 아무것도 놓이지 않았다)
        public bool Reading => _recent != null || _more != null || _older != null;
        List<HubItem> _into;            // 앞에 붙일 것을 모으는 중이면 그 목록
        bool _changed;
        readonly HashSet<string> _shown = new HashSet<string>();   // 보인 적이 있는 것(대화를 줄일 때 같은 줄이 다시 적히기도 한다)

        string SessionFile => HubOrigins.FileOf(Session);

        void Recent((List<Dictionary<string, object>> said, long top, long to) read)
        {
            (_, Top, _followed) = read;
            foreach (var d in read.said) Hear(d, true);
        }

        // 새로 적힌 것을 잇는다. 오래 숨겨 두어(back) 너무 밀렸으면 읽지 않고 false — 창이 최근 것부터 새로 연다.
        public bool Follow(bool back = false)
        {
            if (_recent != null || _more != null || Session.Length == 0 || !File.Exists(SessionFile)) return true;
            var length = new FileInfo(SessionFile).Length;
            if (length == _followed) return true;
            if (length < _followed || back && length - _followed > Far) return false;
            if (length - _followed > Light)
            {
                var (file, from) = (SessionFile, _followed);
                _more = Task.Run(() => (HubOrigins.Read(file, from, length, out _, out var to), to));
                return true;
            }
            foreach (var d in HubOrigins.Read(SessionFile, _followed, length, out _, out _followed)) Hear(d, false);
            return true;
        }

        // 뒤에서 읽은 것을 놓는다.
        bool TakeRead()
        {
            if (_recent != null && _recent.IsCompleted)
            {
                var done = _recent;
                _recent = null;
                if (!done.IsFaulted) Recent(done.Result);
                Settled();
                return true;
            }
            if (_more == null || !_more.IsCompleted) return false;
            var more = _more;
            _more = null;
            if (more.IsFaulted) return false;   // 다음에 다시 읽는다
            _followed = more.Result.to;
            foreach (var d in more.Result.said) Hear(d, false);
            return more.Result.said.Count > 0;
        }

        // 바뀐 것이 있으면 true.
        public bool Pull()
        {
            var changed = TakeRead() | _changed | TakeOlder();
            _changed = false;
            return changed;
        }

        // 앞의 것을 뒤에서 읽어 둔다(화면이 멈추지 않게). 다 읽으면 Pull이 붙인다.
        public void Older()
        {
            if (Top <= 0 || _older != null) return;
            var (file, before) = (SessionFile, Top);
            _older = Task.Run(() => (HubOrigins.Back(file, before, Short, Deep, out var top, out _), top));
        }

        bool TakeOlder()
        {
            if (_older == null || !_older.IsCompleted) return false;
            var done = _older;
            _older = null;
            if (done.IsFaulted) { Top = 0; return true; }   // 파일이 사라졌다
            _into = new List<HubItem>();
            foreach (var d in done.Result.said) Hear(d, true);
            foreach (var item in _into) if (item.Kind == HubItemKind.Tool) item.Done = true;
            Items.InsertRange(0, _into);
            _into = null;
            Top = done.Result.top;
            return true;
        }

        // from 앞의 것을 내려놓는다(위로 올리면 다시 읽는다). from은 파일의 자리를 아는 말이나 글이어야 한다.
        public bool Trim(HubItem from)
        {
            var cut = Items.IndexOf(from);
            if (cut <= 0 || _older != null || from.At < 0 || from.Kind != HubItemKind.User && from.Kind != HubItemKind.Text) return false;
            Top = from.At;
            var kept = new HashSet<HubItem>(Items.Skip(cut));
            foreach (var id in _byId.Where(p => !kept.Contains(p.Value)).Select(p => p.Key).ToList()) _byId.Remove(id);
            Items.RemoveRange(0, cut);
            return true;
        }

        // 세션 파일에 적힌 것 하나(HubOrigins.Read가 추린 모양). loading = 지난 것을 읽는 중.
        void Hear(Dictionary<string, object> d, bool loading)
        {
            var (kind, id) = (Str(d, "kind"), Str(d, "id"));
            var known = _byId.TryGetValue(id, out var item);
            if (!known && !loading && d.TryGetValue("here", out var here))
            {
                // 이 창에서 보낸 말이 기록에 적혔다: 기다리던 줄이 그 줄이 된다.
                item = Items.FirstOrDefault(i => i.At < 0 && i.Id.StartsWith(HubSay.Prefix, StringComparison.Ordinal) && HubSay.Same(i.Text, i.Attached, (string)here));
                if (known = item != null) { _byId[id] = item; _shown.Add(id); }
            }
            void Mark()
            {
                item.Record = id.Split('#')[0];
                if (DateTime.TryParse(Str(d, "time"), System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal, out var when)) item.When = when.ToLocalTime();
            }
            if (known && item.At < 0) item.At = (long)Num(d, "at");
            if (known && item.Record.Length == 0) Mark();
            if (kind == "done")
            {
                if (!known) return;
                item.Done = true;
                item.DoneAt = (long)Num(d, "at");
                item.Bad = Flag(d, "bad");
                item.Text = item.Kind == HubItemKind.Ask ? string.Join("\n", Map(d, "answers").Values.OfType<string>()) : Str(d, "text");
                if (item.Kind == HubItemKind.Ask) item.Answer = item.Text.Length > 0 ? HubAnswer.Answered : HubAnswer.Gone;
                Touch(item);
                _changed = true;
                return;
            }
            if (known && kind == "user" && item.Word != null) { Settle(item); _changed = true; return; }
            if (known || !loading && _shown.Contains(id)) return;
            switch (kind)
            {
                case "user":
                    item = Replay(id, d.TryGetValue("content", out var content) ? content : null);
                    if (d.TryGetValue("attached", out var attached)) item.Attached.AddRange((List<HubAttachment>)attached);
                    break;
                case "text":
                    if (_byId.TryGetValue("live", out var live) && Str(d, "text").StartsWith(live.Text, StringComparison.Ordinal)) { Items.Remove(live); _byId.Remove("live"); }
                    item = new HubItem { Kind = HubItemKind.Text, Id = id, Text = Str(d, "text") };
                    break;
                case "tool":
                    var (tool, ask) = (Str(d, "name"), Str(d, "name") == "AskUserQuestion");
                    item = new HubItem { Kind = ask ? HubItemKind.Ask : HubItemKind.Tool, Id = id, Tool = tool, Input = Map(d, "input"), Answer = ask ? HubAnswer.Waiting : HubAnswer.None };
                    if (!loading && HubWords.Kind(tool) is "고침" or "명령") _edited = true;
                    break;
                case "compact": item = new HubItem { Kind = HubItemKind.Notice, Id = id, Text = "대화가 길어져 앞부분을 줄였습니다." }; break;
                case "stopped": item = new HubItem { Kind = HubItemKind.Notice, Id = id, Text = "멈췄습니다." }; break;
                default: return;
            }
            item.At = (long)Num(d, "at");
            Mark();
            Add(item);
            _changed = true;
        }

        static HubItem Replay(string id, object content)
        {
            var item = new HubItem { Kind = HubItemKind.User, Id = id };
            if (content is string plain) { item.Text = plain; return item; }
            byte[] image = null;
            void Loose() { if (image != null) item.Attached.Add(new HubAttachment { title = "그림", Bytes = image }); image = null; }   // 다른 곳에서 붙인 그림에는 이름이 없다
            foreach (var block in (content as List<object> ?? new List<object>()).OfType<Dictionary<string, object>>())
            {
                if (Str(block, "type") == "image")
                {
                    Loose();
                    try { image = Convert.FromBase64String(Str(Map(block, "source"), "data")); } catch (FormatException) { }
                    continue;
                }
                var text = Str(block, "text");
                if (text.StartsWith(AttachMark, StringComparison.Ordinal))
                {
                    var end = text.IndexOf("]\n", StringComparison.Ordinal);
                    if (end < 0) continue;
                    item.Attached.Add(new HubAttachment { title = text.Substring(AttachMark.Length, end - AttachMark.Length), text = text.Substring(end + 2), Bytes = image });
                    image = null;
                }
                else { Loose(); item.Text += (item.Text.Length > 0 ? "\n" : "") + text; }
            }
            Loose();
            return item;
        }

        void Add(HubItem item)
        {
            _byId[item.Id] = item;
            _shown.Add(item.Id);
            if (_into != null) { _into.Add(item); return; }
            var at = Items.Count;
            if (item.Word == null) while (at > 0 && (Items[at - 1].Word != null || item.Kind != HubItemKind.Card && Items[at - 1].Kind == HubItemKind.Card)) at--;   // 기다리는 말은 맨 아래, 답할 것은 그 위에
            Items.Insert(at, item);
        }

        static void Touch(HubItem item) => item.Version++;

        // ── JSON 도우미 ───────────────────────────────────────

        public static Dictionary<string, object> Obj(params object[] pairs)
        {
            var d = new Dictionary<string, object>();
            for (int i = 0; i + 1 < pairs.Length; i += 2) d[(string)pairs[i]] = pairs[i + 1];
            return d;
        }

        public static string Str(Dictionary<string, object> d, string key) => d.TryGetValue(key, out var v) ? v as string ?? "" : "";
        public static double Num(Dictionary<string, object> d, string key) => d.TryGetValue(key, out var v) && v is double n ? n : 0;
        public static bool Flag(Dictionary<string, object> d, string key) => d.TryGetValue(key, out var v) && v is bool b && b;
        public static Dictionary<string, object> Map(Dictionary<string, object> d, string key) => d.TryGetValue(key, out var v) && v is Dictionary<string, object> m ? m : new Dictionary<string, object>();
        public static List<object> List(Dictionary<string, object> d, string key) => d.TryGetValue(key, out var v) && v is List<object> l ? l : new List<object>();

        public static string Flatten(object content)
        {
            if (content is string s) return s;
            var b = new StringBuilder();
            foreach (var block in (content as List<object> ?? new List<object>()).OfType<Dictionary<string, object>>()) b.AppendLine(Str(block, "text"));
            return b.ToString().Trim();
        }

        public static string Relative(string path) =>
            path.StartsWith(HubLink.Project + "/", StringComparison.Ordinal) ? path.Substring(HubLink.Project.Length + 1) : path;
    }

    // 도구가 하는 일을 개발자가 읽는 말로.
    public static class HubWords
    {
        public static string Doing(string tool, HubItem item = null)
        {
            var target = item == null ? "" : Target(item);
            var space = target.Length > 0 ? target + " " : "";
            return Kind(tool) switch
            {
                "읽음" => space + "읽는 중",
                "찾음" => "찾는 중",
                "고침" => space + "고치는 중",
                "명령" => item != null && item.Arg("description").Length > 0 ? item.Arg("description") : "명령 실행 중",
                "도우미" => "도우미가 일하는 중",
                "웹" => "웹에서 찾는 중",
                _ => "일하는 중",
            };
        }

        public static string Kind(string tool) => tool switch
        {
            "Read" => "읽음",
            "Grep" or "Glob" or "LS" or "ToolSearch" => "찾음",
            "Edit" or "Write" or "NotebookEdit" => "고침",
            "Bash" or "PowerShell" => "명령",
            "Task" or "Agent" => "도우미",
            "WebFetch" or "WebSearch" => "웹",
            _ => "그 밖",
        };

        // 한 줄에 보일 대상: 파일 이름 · 찾은 말 · 명령 설명.
        public static string Target(HubItem item)
        {
            var path = item.Arg("file_path");
            if (path.Length > 0) return Path.GetFileName(path);
            foreach (var key in new[] { "description", "pattern", "query", "command", "url", "skill" })
                if (item.Arg(key).Length > 0) return item.Arg(key).Replace('\n', ' ');
            return Kind(item.Tool) == "그 밖" ? item.Tool : "";
        }

        // 고친 줄 수(+ / −).
        public static (int added, int removed) Lines(HubItem item)
        {
            static int Count(string s) => s.Length == 0 ? 0 : s.TrimEnd('\n').Split('\n').Length;
            return item.Tool switch
            {
                "Edit" => (Count(item.Arg("new_string")), Count(item.Arg("old_string"))),
                "Write" => (Count(item.Arg("content")), 0),
                _ => (0, 0),
            };
        }
    }
}
