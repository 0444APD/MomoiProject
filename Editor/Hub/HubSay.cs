// 통합 모니터 › 말 넣기: 이 대화를 켜 둔 Claude Code(Claude 앱 · 터미널)에 개발자의 말을 넣는다. Unity는 Claude를 돌리지 않는다 —
// 한 대화를 두 프로그램이 돌리면 대화가 갈라져 한쪽 말이 빠지기 때문이다.
//   · 바로 이어진 길(HubLine): 그 안의 모드(Tools~/hub-link)가 앱에서 친 말처럼 넣는다. 앱 · 휴대폰 · 브라우저에도 개발자의 말로 보인다.
//     같은 이름으로 다시 시켜도 모드는 한 번만 넣는다. 그래서 소식이 끊기면 그 이름으로 다시 시켜 이어 간다.
//   · 훅에 맡기는 길: 모드가 없으면(앱이 꺼짐 · 옛 모드) 말을 파일로 적고(say/<세션>/), 훅(Tools~/hub-say.sh)이 가져가 넣는다. 앱의 화면에는 답만 보인다.
//     적어 둔 것을 가져가기 전에 모드가 켜지면 거둬서 바로 이어진 길로 옮긴다. '/'로 시작하는 말은 앱이 명령으로 여겨 모드에게서 받지 않으므로 이 길로 보낸다.
//   · 들어갔는지는 세션 파일에서 확인한다. 받아 간 Claude Code가 읽기 전에 꺼졌으면 다시 보낸다.
//   · 꺼지지 않았는데 들어간 흔적이 없으면 스스로 다시 보내지 않는다(두 번 들어갈 수 있다) — 개발자가 정한다.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace GBible.EditorTools
{
    // 시각을 읽는 곳. 시험에서 바꿔 끼운다.
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class HubClock
    {
        public static Func<double> Seconds = () => EditorApplication.timeSinceStartup;
    }

    // Waiting = 아직 가져가지 않음 · Taken = 가져갔고 기록에는 아직 없음 · Queued = 받았고 곧 읽음 · Stuck = 받았지만 개발자가 앱에서 말해야 읽음 · Refused = 앱이 받지 않음.
    public enum HubWordState { Waiting, Taken, Queued, Stuck, Refused }

    // 아직 대화에 들어가지 않은 말.
    [Serializable]
    public sealed class HubWord
    {
        public string id = "";
        public string text = "";
        public List<HubAttachment> attached = new List<HubAttachment>();
        public string file = "";     // 훅에 맡긴 말의 파일("" = 바로 이어진 길로 보낸 말)
        public string order = "";    // 바로 이어진 길로 시킨 이름
        public List<int> hosts = new List<int>();   // 바로 이어진 길로 보낼 때 이 대화를 켜 두었던 프로그램들
        public long at;              // 보낸 때(보낸 차례)
        public long held;            // 앱에서 멈춘 대화라 돌려받았다: 그때까지 그 대화를 마지막으로 쓴 때(0 = 아니다). 이 값이 바뀌면 다시 보낸다
        public long from;            // 보낼 때 세션 파일의 끝 — 들어갔는지는 이 뒤에서 찾는다
        [NonSerialized] public HubOrder Order;    // 시킨 것. 코드를 다시 읽거나 소식이 끊기면 null이 되고, 같은 이름으로 다시 시킨다
        [NonSerialized] public double Entered = -1;
        [NonSerialized] public HubWordState State;
        [NonSerialized] public double Since;      // 지금 상태가 된 때

        public string Key => HubSay.Prefix + id;  // 대화 줄의 이름
        public double For => HubClock.Seconds() - Since;
    }

    public sealed class HubSay
    {
        public const string Prefix = "say-";
        static readonly Regex Marked = new Regex(@"\[통합 모니터 #([0-9a-f]{8})\][^\n]*\n(.*?)\n\[끝 #\1\]", RegexOptions.Singleline);
        static readonly Regex Named = new Regex(@"\[통합 모니터 #([0-9a-f]{8})\]");
        static readonly Regex Attached = new Regex(@"(?:^|\n\n)\[붙임: ([^\n]*)\]\n");

        readonly string _session, _box;
        long _at = -1;
        readonly Dictionary<string, HubWordState> _seen = new Dictionary<string, HubWordState>();
        readonly HashSet<string> _said = new HashSet<string>();

        public readonly List<HubWord> Words = new List<HubWord>();

        static string Folder(string session) => Path.Combine(HubLink.Root, "say", session);
        string Taken => Path.Combine(_box, "taken");
        string Kept(HubWord word) => Path.Combine(_box, "words", word.id + ".json");

        // 창을 새로 불러와도 아직 들어가지 않은 말은 남는다.
        public HubSay(string session)
        {
            (_session, _box) = (session, Folder(session));
            var words = Path.Combine(_box, "words");
            if (session.Length == 0 || !Directory.Exists(words)) return;
            foreach (var file in Directory.GetFiles(words, "*.json")) Words.Add(JsonUtility.FromJson<HubWord>(File.ReadAllText(file)));
            Words.Sort((a, b) => a.at.CompareTo(b.at));
            foreach (var word in Words) word.Since = HubClock.Seconds();
        }

        // ── 보내기 · 거두기 ───────────────────────────────────

        public HubWord Say(string text, List<HubAttachment> attached)
        {
            var word = new HubWord { id = Guid.NewGuid().ToString("N").Substring(0, 8), text = text, attached = attached.ToList() };
            HubThumb.Make(word.attached);
            Shift();   // 먼저 보낸 말이 먼저 들어가게
            Put(word);
            Words.Add(word);
            return word;
        }

        bool Straight(HubWord word) => HubLine.Of(_session)?.Can.Contains("say") == true && !Body(word).StartsWith("/", StringComparison.Ordinal);

        void Put(HubWord word)
        {
            Directory.CreateDirectory(Path.Combine(_box, "words"));
            var file = HubOrigins.FileOf(_session);
            foreach (var old in TakenAs(word)) File.Delete(old);
            word.at = DateTime.UtcNow.Ticks;
            word.from = File.Exists(file) ? new FileInfo(file).Length : 0;
            (word.State, word.Since, word.Entered, word.Order) = (HubWordState.Waiting, HubClock.Seconds(), -1, null);
            _seen.Remove(word.id);
            var straight = Straight(word);
            word.file = straight ? "" : $"{word.at:D19}-{word.id}.txt";
            word.held = 0;
            word.order = straight ? Guid.NewGuid().ToString("N").Substring(0, 8) : "";
            word.hosts = straight ? HubHolders.All().Where(h => h.Session == _session).Select(h => h.Pid).ToList() : new List<int>();
            Keep(word);
            if (straight) { Give(word); return; }
            // 다 쓴 뒤에 이름을 바꿔 놓는다 — 훅이 반쯤 쓰인 것을 가져가지 않는다.
            var path = Path.Combine(_box, word.file);
            File.WriteAllText(path + ".tmp", Compose(word), new UTF8Encoding(false));
            File.Move(path + ".tmp", path);
        }

        void Keep(HubWord word) => File.WriteAllText(Kept(word), JsonUtility.ToJson(word));
        void Give(HubWord word) => word.Order = HubLine.Order(_session, "say", Body(word), word.order);

        // 다시 보낼 때가 된 말을 보낸다. 보낸 것이 있으면 true.
        //   · 모드가 켜졌다: 훅이 아직 가져가지 않은 말을 바로 이어진 길로 옮긴다.
        //   · 앱에서 멈춘 대화에 사람이 다시 말했다: 그동안 쥐고 있던 말을 보낸다.
        bool Shift()
        {
            var moved = Words.Where(w => Straight(w) && (w.held != 0 ? HubLine.Of(_session).Used != w.held : w.file.Length > 0 && Withdraw(w))).ToList();
            foreach (var word in moved) Put(word);
            return moved.Count > 0;
        }

        // 훅에 맡긴 것을 도로 가져온다. 이미 가져갔으면 false.
        bool Withdraw(HubWord word)
        {
            var path = Path.Combine(_box, word.file);
            try { File.Move(path, path + ".tmp"); File.Delete(path + ".tmp"); return true; }
            catch (IOException) { return false; }
        }

        string[] TakenAs(HubWord word) => word.file.Length > 0 && Directory.Exists(Taken) ? Directory.GetFiles(Taken, "*-" + word.file) : Array.Empty<string>();

        // 거둔다. 이미 가져갔으면 false(들어간 흔적이 없어 개발자가 지우는 것은 sure).
        public bool Take(HubWord word, bool sure = false)
        {
            var back = word.held != 0 || (word.file.Length > 0 ? Withdraw(word) : word.Order != null && HubLine.Recall(word.Order));
            if (!back && !sure) return false;
            Forget(word);
            return true;
        }

        // 들어간 흔적이 없는 말을 개발자가 다시 보낸다.
        public void Again(HubWord word) => Put(word);

        void Forget(HubWord word)
        {
            Words.Remove(word);
            File.Delete(Kept(word));
            foreach (var old in TakenAs(word)) File.Delete(old);
        }

        // ── 어디까지 갔나 ─────────────────────────────────────

        // 달라진 말이 있으면 true.
        public bool Look()
        {
            if (Words.Count == 0) return false;
            Scan();
            var changed = Shift();
            foreach (var word in Words.ToList())
            {
                if (_said.Contains(word.id)) { Forget(word); changed = true; }
                else changed |= word.file.Length > 0 ? ByHook(word) : ByLine(word);
            }
            return changed;
        }

        bool ByHook(HubWord word)
        {
            var state = File.Exists(Path.Combine(_box, word.file)) ? HubWordState.Waiting : _seen.TryGetValue(word.id, out var seen) ? seen : HubWordState.Taken;
            return state != HubWordState.Waiting && Gone(word) ? Resend(word) : Turn(word, state);
        }

        // 사람이 앱에서 대화를 멈추면, Claude Code는 사람이 앱에서 다시 말할 때까지 모드의 말을 받지 않는다(멈춘 일이 저절로 다시 돌지 않게). 돌아가지 않고 기다린다.
        static bool Halted(string why) => why.Contains("nobody has sent input since") || why.Contains("waiting for auto mode");

        bool ByLine(HubWord word)
        {
            if (word.held != 0) return Turn(word, HubWordState.Stuck);
            var order = word.Order;
            if (order != null && order.Done)
            {
                if (order.Ok)
                {
                    // 들어갔다. 기록에 적힌 줄을 볼 때까지 잠깐 기다린다 — 같은 글을 잇달아 보냈을 때 다른 말의 줄로 알지 않게.
                    if (word.Entered < 0) word.Entered = HubClock.Seconds();
                    if (HubClock.Seconds() - word.Entered < 10) return Turn(word, HubWordState.Queued);
                    Forget(word);
                    return true;
                }
                word.Order = null;
                if (Halted(order.Why))
                {
                    word.held = Math.Max(1, HubLine.Of(_session)?.Used ?? 1);
                    Keep(word);
                    return Turn(word, HubWordState.Stuck);
                }
                if (order.Why.Length > 0)
                {
                    Debug.Log("통합 모니터: 앱이 보낸 말을 받지 않았습니다.\n" + order.Why);
                    return Turn(word, HubWordState.Refused);
                }
                if (!order.Lost) { Put(word); return true; }   // 아무도 받아 가지 않았다
            }
            if (word.State == HubWordState.Refused) return false;
            if (word.Order == null)
            {
                if (Straight(word)) Give(word);
                else return word.hosts.Count > 0 && !word.hosts.Any(HubHolders.Alive) ? Resend(word) : Turn(word, HubWordState.Taken);
            }
            return Turn(word, word.Order.Sent ? HubWordState.Queued : HubWordState.Waiting);
        }

        static bool Turn(HubWord word, HubWordState state)
        {
            if (state == word.State) return false;
            (word.State, word.Since) = (state, HubClock.Seconds());
            return true;
        }

        // 받아 간 프로그램이 꺼졌다. 꺼지기 직전에 읽었으면 다시 보내지 않는다.
        bool Resend(HubWord word)
        {
            Scan();
            if (_said.Contains(word.id)) Forget(word); else Put(word);
            return true;
        }

        // 이 말을 가져간 Claude Code가 꺼졌나. 번호를 모르면(윈도우) 꺼졌다고 보지 않는다.
        bool Gone(HubWord word)
        {
            var taken = TakenAs(word).FirstOrDefault();
            return taken != null && int.TryParse(Path.GetFileName(taken).Split('-')[0], out var host) && host > 1 && !HubHolders.Alive(host);
        }

        void Scan()
        {
            var file = HubOrigins.FileOf(_session);
            if (!File.Exists(file)) return;
            if (_at < 0) _at = Words.Min(w => w.from);
            try
            {
                var length = new FileInfo(file).Length;
                if (length < _at) _at = 0;
                if (length == _at) return;
                foreach (var one in HubOrigins.Read(file, _at, length, out _, out _at))
                {
                    if (one.TryGetValue("here", out var here)) { Heard((string)here, (long)HubChat.Num(one, "at")); continue; }
                    var id = HubChat.Str(one, "id");
                    if (!id.StartsWith(Prefix, StringComparison.Ordinal)) continue;
                    id = id.Substring(Prefix.Length);
                    if (HubChat.Str(one, "kind") == "user") _said.Add(id);
                    else if (HubChat.Str(one, "kind") == "got") _seen[id] = HubChat.Flag(one, "stuck") ? HubWordState.Stuck : HubWordState.Queued;
                }
            }
            catch (IOException) { }   // 다음에 다시 읽는다
        }

        // 바로 이어진 길로 들어간 말에는 이름이 없다. 보낸 차례대로, 글이 같은 것으로 찾는다. 한 줄은 한 말의 것이다.
        void Heard(string whole, long at)
        {
            var same = Words.Where(w => w.file.Length == 0 && !_said.Contains(w.id) && w.from <= at && Same(w.text, w.attached, whole)).ToList();
            if (same.Count > 0) _said.Add(same[0].id);
            foreach (var later in same.Skip(1)) { later.from = at + 1; Keep(later); }
        }

        public static bool Same(string text, List<HubAttachment> attached, string whole) => Body(text, attached).Trim() == whole.Trim();

        // 지금 이 대화에서 훅이 기다리고 있나 — 적으면 바로 가져간다.
        public static bool Listening(string session)
        {
            var ear = Path.Combine(Folder(session), "ear");
            if (session.Length == 0 || !File.Exists(ear)) return false;
            try { return File.ReadAllText(ear).Trim().Split(' ') is var who && who.Length == 2 && int.TryParse(who[1], out var host) && (host <= 1 || HubHolders.Alive(host)); }
            catch (IOException) { return false; }
        }

        // ── 말의 모양 ─────────────────────────────────────────

        static string Body(HubWord word) => Body(word.text, word.attached);

        static string Compose(HubWord word)
        {
            return $"[통합 모니터 #{word.id}] 개발자가 Unity의 통합 모니터에서 보낸 말입니다.\n{Body(word)}\n[끝 #{word.id}]\n";
        }

        // 붙인 것까지 한 글로. 이 모양을 모드(Tools~/hub-link)도 읽어 앱에 그린다.
        public static string Body(string text, List<HubAttachment> attached)
        {
            var body = new StringBuilder(text);
            foreach (var a in attached) body.Append(body.Length > 0 ? "\n\n" : "").Append($"[붙임: {a.title.Replace('\n', ' ')}]\n").Append(a.image.Length > 0 ? HubChat.Relative(a.image) : a.text);
            return body.ToString();
        }

        // 새 대화의 첫말에 앱이 함께 적는 설명. 되읽을 때 이것이 있으면 개발자의 말만 꺼내 보인다.
        public const string Opening = "개발자가 Unity의 통합 모니터에서 '새 대화'를 누르고 직접 쓴 첫말이다. 이 대화를 연 앞 대화와 이어지지 않는 별개의 대화다. 앞 대화에 보고하지 말고 개발자에게 바로 답하고, 이 프로젝트의 CLAUDE.md를 따른다.";

        // 앱에 시킬 새 대화의 모양(앱의 세션 시작 도구가 받는 이름 그대로).
        public static Dictionary<string, object> First(string text, List<HubAttachment> attached)
        {
            var title = (text.Length > 0 ? text : attached.Select(a => a.title).FirstOrDefault() ?? "새 대화").Split('\n')[0].Trim();
            var word = new HubWord { id = Guid.NewGuid().ToString("N").Substring(0, 8), text = text, attached = attached };
            HubThumb.Make(attached);
            return HubChat.Obj("title", title.Length > 50 ? title.Substring(0, 50) + "…" : title, "prompt", Compose(word).Trim(), "background", Opening);
        }

        // 첫말이 제목으로 쓰일 때: 덧붙은 것을 떼고 개발자의 말만.
        public static string Bare(string prompt)
        {
            var found = Named.Match(prompt);
            var line = found.Success ? prompt.IndexOf('\n', found.Index) : -1;
            return line < 0 ? prompt : prompt.Substring(line + 1).Split(new[] { "\n[끝 #" }, StringSplitOptions.None)[0];
        }

        public static IEnumerable<string> Ids(string from) => Named.Matches(from).Cast<Match>().Select(m => Prefix + m.Groups[1].Value);

        // 세션 파일에 적힌 글에서 이 창이 보낸 말들을 되찾는다.
        public static IEnumerable<(string id, string text, List<HubAttachment> attached)> Parse(string from)
        {
            foreach (Match one in Marked.Matches(from))
            {
                var (text, attached) = Split(one.Groups[2].Value);
                yield return (one.Groups[1].Value, text, attached);
            }
        }

        // ── 인용 ──────────────────────────────────────────────

        const string QuoteMark = "인용 · ";
        const int Longest = 3000;   // 이보다 긴 글은 가운데를 줄인다(원문의 자리를 함께 적으므로 AI가 찾아 읽을 수 있다)

        public static bool IsQuote(HubAttachment a) => a.title.StartsWith(QuoteMark, StringComparison.Ordinal);

        // 대화에서 고른 글. 누가 언제 한 말인지와 기록의 자리를 함께 적는다.
        public static HubAttachment Quote(IEnumerable<(HubItem item, string text)> pieces, string session)
        {
            var parts = pieces.Select(p => (p.item, text: p.text.Trim('\n', ' '))).Where(p => p.text.Length > 0).ToList();
            var body = string.Join("\n\n", parts.Select(p => Whose(p.item) + "\n" + string.Join("\n", Shorten(p.text).Split('\n').Select(l => l.Length > 0 ? "> " + l : ">"))));
            var file = HubOrigins.FileOf(session);
            if (session.Length > 0 && File.Exists(file)) body += $"\n\n원문과 앞뒤: {file} 에서 위의 기록 번호로 찾는다.";
            var first = parts.Count > 0 ? parts[0].text.Split('\n')[0] : "";
            return new HubAttachment { title = QuoteMark + (first.Length > 30 ? first.Substring(0, 30) + "…" : first), text = body };
        }

        // 인용한 글만(화면에 보일 때).
        public static string Quoted(HubAttachment a) => string.Join("\n", a.text.Split('\n').Where(l => l.StartsWith(">", StringComparison.Ordinal)).Select(l => l.Length > 2 ? l.Substring(2) : ""));

        static string Shorten(string text) => text.Length <= Longest ? text : text.Substring(0, Longest * 2 / 3) + $"\n… (가운데 {text.Length - Longest}자 줄임) …\n" + text.Substring(text.Length - Longest / 3);

        static string Whose(HubItem item)
        {
            if (item == null) return "대화에서";
            var who = item.Kind switch
            {
                HubItemKind.User => "개발자의 말",
                HubItemKind.Text => "AI의 말",
                HubItemKind.Tool => $"AI가 한 일({HubWords.Kind(item.Tool)}{(HubWords.Target(item) is { Length: > 0 } target ? " · " + target : "")})",
                HubItemKind.Ask or HubItemKind.Card => "AI의 물음",
                _ => "대화의 알림",
            };
            return who + (item.When > DateTime.MinValue ? $" · {item.When:yyyy-MM-dd HH:mm}" : "") + (item.Record.Length > 0 ? $" · 기록 번호 {item.Record}" : " · 아직 기록에 적히지 않음");
        }

        // Body의 반대: 한 글을 말과 붙인 것으로 가른다.
        public static (string text, List<HubAttachment> attached) Split(string body)
        {
            var marks = Attached.Matches(body);
            var attached = new List<HubAttachment>();
            for (int i = 0; i < marks.Count; i++)
            {
                var start = marks[i].Index + marks[i].Length;
                var text = body.Substring(start, (i + 1 < marks.Count ? marks[i + 1].Index : body.Length) - start);
                var picture = text.IndexOf('\n') < 0 && IsPicture(text) ? Path.IsPathRooted(text) ? text : Path.Combine(HubLink.Project, text) : "";
                attached.Add(new HubAttachment { title = marks[i].Groups[1].Value, text = picture.Length > 0 ? "" : text, image = picture });
            }
            return (marks.Count > 0 ? body.Substring(0, marks[0].Index) : body, attached);
        }

        public const string FileMark = "파일: ";
        public static bool IsVideo(string path) => Path.GetExtension(path).ToLowerInvariant() is ".mp4" or ".mov" or ".webm";

        // 붙인 것이 가리키는 파일의 경로. 글(오류 · 기록 · 객체)이면 "".
        static string PathOf(HubAttachment a)
        {
            if (a.image.Length > 0) return a.image;
            var text = a.text.Trim();
            if (!text.StartsWith(FileMark, StringComparison.Ordinal) || text.IndexOf('\n') >= 0) return "";
            var path = text.Substring(FileMark.Length);
            return Path.IsPathRooted(path) ? path : Path.Combine(HubLink.Project, path);
        }

        // 붙인 뒤에 파일(폴더)이 사라졌나.
        public static bool Gone(HubAttachment a) { var path = PathOf(a); return path.Length > 0 && !File.Exists(path) && !Directory.Exists(path); }

        // 붙인 것이 이 컴퓨터에 있는 영상이면 그 경로, 아니면 "".
        public static string VideoOf(HubAttachment a) { var path = PathOf(a); return IsVideo(path) && File.Exists(path) ? path : ""; }

        public static bool IsPicture(string path) => Path.GetExtension(path).ToLowerInvariant() is ".png" or ".jpg" or ".jpeg";
    }
}
