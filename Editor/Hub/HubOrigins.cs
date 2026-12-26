// 통합 모니터 › 세션: 이 프로젝트 폴더의 세션(Claude 앱 · 터미널)을 찾고 읽는다. 누가 켜 두고 무엇을 하고 있는지도 안다.
// 세션은 파일 하나이고 어느 곳이나 말과 한 일을 하는 대로 거기에 이어 적는다. 이 창의 화면은 그 파일이다(HubChat):
//   · 열면 끝의 한 덩어리를 읽고(Back), 그 뒤로는 새로 적힌 만큼만 이어 읽는다(Read). 위로 올리면 앞의 것을 짧은 덩어리로 더 읽는다(Back).
// 파일은 읽기만 한다. 수백 MB가 되기도 해서 필요한 만큼만 읽는다. 적힌 모양은 공개된 약속이 아니다 — Claude Code가 바뀌어 읽지 못하는 줄은 건너뛴다.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace GBible.EditorTools
{
    [Serializable]
    public sealed class HubOrigin
    {
        public string id = "";
        public string title = "";
        public string place = "";     // 마지막으로 쓴 곳: Claude 앱 · 터미널 · 통합 모니터 …
        [NonSerialized] public DateTime At;
        [NonSerialized] public string File = "";
    }

#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class HubOrigins
    {
        public const string Here = "통합 모니터";
        public const int Glance = 256 * 1024, Deep = 8 * 1024 * 1024;   // 목록은 끝 256KB, 못 찾았거나 내용을 읽을 때는 8MB까지

        // Claude Code가 세션을 쌓는 곳: 폴더 경로의 글자 · 숫자가 아닌 것을 '-'로 바꾼 이름(시험에서 바꿔 끼운다).
        public static string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude/projects", Regex.Replace(HubLink.Project, "[^a-zA-Z0-9]", "-"));

        static readonly Regex Entry = new Regex("\"entrypoint\":\"([^\"]+)\"", RegexOptions.RightToLeft);
        static readonly Regex Reminder = new Regex("<system-reminder>.*?</system-reminder>", RegexOptions.Singleline), Pasted = new Regex("</?pasted_content[^>]*>");

        public static string FileOf(string id) => Path.Combine(Folder, id + ".jsonl");

        // 최근에 쓴 것부터. 창 없이 돌린 것(sdk-…)은 자동 작업이라 뺀다(개발자가 이름을 붙인 것은 둔다).
        public static List<HubOrigin> List(int most = 10)
        {
            var found = new List<HubOrigin>();
            if (!Directory.Exists(Folder)) return found;
            foreach (var file in new DirectoryInfo(Folder).GetFiles("*.jsonl").OrderByDescending(f => f.LastWriteTimeUtc))
            {
                if (found.Count >= most) break;
                try
                {
                    var origin = Read(file, Glance) ?? (file.Length > Glance ? Read(file, Deep) : null);
                    if (origin != null && origin.place.Length > 0) found.Add(origin);
                }
                catch (IOException) { }   // 지금 지워졌거나 잠긴 것은 건너뛴다
            }
            return found;
        }

        public static string TitleOf(string id)
        {
            var file = new FileInfo(FileOf(id));
            if (id.Length == 0 || !file.Exists) return "";
            try { return (Read(file, Glance) ?? Read(file, Deep))?.title ?? ""; }
            catch (IOException) { return ""; }
        }

        // 제목을 못 찾으면 null, 자동 작업이면 place가 빈다.
        static HubOrigin Read(FileInfo file, int most)
        {
            var id = Path.GetFileNameWithoutExtension(file.Name);
            var lines = Tail(file.FullName, most);
            string title = null, made = null, said = null, entry = "";
            for (int i = lines.Count - 1; i >= 0 && (title == null || entry.Length == 0); i--)
            {
                var line = lines[i];
                if (entry.Length == 0) { var match = Entry.Match(line); if (match.Success) entry = match.Groups[1].Value; }
                if (line.Length > 4000) continue;
                if (title == null && line.StartsWith("{\"type\":\"custom-title\"", StringComparison.Ordinal)) title = Field(line, "customTitle");
                else if (made == null && line.StartsWith("{\"type\":\"ai-title\"", StringComparison.Ordinal)) made = Field(line, "aiTitle");
                else if (said == null && line.StartsWith("{\"type\":\"last-prompt\"", StringComparison.Ordinal)) said = Field(line, "lastPrompt") is string prompt ? HubSay.Bare(prompt) : null;
            }
            var name = title ?? made ?? said;
            if (name == null && entry.Length == 0) return null;
            var place = IsHere(entry) && title == null ? "" : PlaceOf(entry);
            if (string.IsNullOrWhiteSpace(name)) return place.Length == 0 ? new HubOrigin() : null;
            name = name.Replace('\n', ' ').Trim();
            return new HubOrigin { id = id, title = name.Length > 60 ? name.Substring(0, 60) + "…" : name, place = place, At = file.LastWriteTime, File = file.FullName };
        }

        static string Field(string line, string name)
        {
            try { return MiniJson.Deserialize(line) is Dictionary<string, object> d && HubChat.Str(d, name).Trim().Length > 0 ? HubChat.Str(d, name) : null; }
            catch (FormatException) { return null; }
        }

        public static string PlaceOf(string entry) => entry == "claude-desktop" ? "Claude 앱" : entry == "cli" ? "터미널" : entry == "claude-vscode" ? "VS Code" : IsHere(entry) ? Here : "다른 곳";
        static bool IsHere(string entry) => entry.StartsWith("sdk", StringComparison.Ordinal);

        // ── 오간 것 읽기 ──────────────────────────────────────

        // [from, before)에 다 적힌 줄에서 화면에 보일 것만 추린다(HubChat.Hear가 읽는 모양. at = 그 줄이 시작하는 자리).
        // first · to = 읽은 온전한 줄들의 처음과 끝. 줄 한가운데서 시작하면 그 줄은 버린다.
        public static List<Dictionary<string, object>> Read(string file, long from, long before, out long first, out long to)
        {
            var heard = new List<Dictionary<string, object>>();
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            before = Math.Min(before, stream.Length);
            first = to = Math.Min(from, before);
            if (from >= before) return heard;
            var head = from > 0 ? 1 : 0;   // 앞의 한 글자가 줄 끝이면 온전한 줄에서 시작한 것이다
            stream.Seek(from - head, SeekOrigin.Begin);
            var bytes = new byte[before - from + head];
            var got = 0;
            for (int n; got < bytes.Length && (n = stream.Read(bytes, got, bytes.Length - got)) > 0; ) got += n;
            var start = head == 0 ? 0 : Array.IndexOf(bytes, (byte)'\n', 0, got) + 1;
            if (head == 1 && start == 0) { first = to = before; return heard; }
            first = to = from - head + start;
            for (int end; start < got && (end = Array.IndexOf(bytes, (byte)'\n', start, got - start)) >= 0; start = end + 1)
            {
                to = from - head + end + 1;
                if (!Telling(bytes, start, end)) continue;
                var line = Encoding.UTF8.GetString(bytes, start, end - start);
                if (line.StartsWith(Queue, StringComparison.Ordinal))
                {
                    if (line.IndexOf("\"enqueue\"", StringComparison.Ordinal) >= 0)
                        foreach (var word in HubSay.Ids(line)) heard.Add(One("got", word, "stuck", line.IndexOf("started no turn", StringComparison.Ordinal) >= 0, "at", (double)(from - head + start)));
                    continue;
                }
                if (!Entry.IsMatch(line)) continue;
                Dictionary<string, object> d;
                try { d = MiniJson.Deserialize(line) as Dictionary<string, object>; }
                catch (FormatException) { continue; }
                if (d == null || HubChat.Flag(d, "isSidechain") || HubChat.Flag(d, "isMeta") || HubChat.Flag(d, "isCompactSummary")) continue;
                var was = heard.Count;
                Pick(d, heard);
                for (int k = was; k < heard.Count; k++) (heard[k]["at"], heard[k]["time"]) = ((double)(from - head + start), HubChat.Str(d, "timestamp"));
            }
            return heard;
        }

        // before 앞의 want개쯤. 도구 일의 한가운데서 자르지 않는다(말이나 글에서 시작한다). most바이트까지만 거슬러 읽는다.
        // top = 읽은 것이 시작하는 자리(0 = 세션의 처음), to = 다 적힌 데까지.
        public static List<Dictionary<string, object>> Back(string file, long before, int want, long most, out long top, out long to)
        {
            var all = new List<Dictionary<string, object>>();
            to = -1;
            before = Math.Min(before, new FileInfo(file).Length);
            long at = before, block = 512 * 1024;
            while (true)
            {
                var from = Math.Max(0, at - block);
                var part = Read(file, from, at, out var first, out var end);
                if (first >= at && from > 0) { block *= 4; if (before - from < most) continue; first = from; }   // 한 줄이 이보다 길다
                if (to < 0) to = end;
                all.InsertRange(0, part);
                at = first;
                var start = all.Count;
                for (int left = want; start > 0 && left > 0; ) if (HubChat.Str(all[--start], "kind") is not ("done" or "got")) left--;   // 도구의 결과는 그 도구에 붙는다
                while (start > 0 && (!Opens(all[start]) || HubChat.Num(all[start - 1], "at") == HubChat.Num(all[start], "at"))) start--;
                var enough = start > 0;
                if (!enough && from > 0 && before - at < most) continue;
                if (!enough && from > 0) start = Math.Max(0, all.FindIndex(Opens));
                top = start == 0 && from == 0 ? 0 : all.Count == 0 ? at : (long)HubChat.Num(all[start], "at");
                return all.GetRange(start, all.Count - start);
            }
        }

        static bool Opens(Dictionary<string, object> heard) => HubChat.Str(heard, "kind") == "user" || HubChat.Str(heard, "kind") == "text";

        // 대화가 아닌 줄(기록용으로 크게 적힌 것들)을 글자로 바꾸기 전에 거른다.
        const string Queue = "{\"type\":\"queue-operation\"";
        static readonly byte[] Kind = Encoding.ASCII.GetBytes("{\"type\":\"");
        static readonly byte[][] Kinds = new[] { "user\"", "assistant\"", "system\"", "attachment\"", "queue-operation\"" }.Select(Encoding.ASCII.GetBytes).ToArray();
        static bool Telling(byte[] bytes, int start, int end)
        {
            bool At(byte[] word, int at)
            {
                if (at + word.Length > end) return false;
                for (int i = 0; i < word.Length; i++) if (bytes[at + i] != word[i]) return false;
                return true;
            }
            return end - start > 20 && (!At(Kind, start) || Kinds.Any(k => At(k, start + Kind.Length)));
        }

        static Dictionary<string, object> One(string kind, string id, params object[] more)
        {
            var one = HubChat.Obj("type", "heard", "kind", kind, "id", id);
            foreach (var pair in HubChat.Obj(more)) one[pair.Key] = pair.Value;
            return one;
        }

        static void Pick(Dictionary<string, object> d, List<Dictionary<string, object>> to)
        {
            var id = HubChat.Str(d, "uuid");
            var type = HubChat.Str(d, "type");
            if (type == "system") { if (HubChat.Str(d, "subtype") == "compact_boundary") to.Add(One("compact", id)); return; }
            if (type == "attachment")
            {
                // 일하는 도중에 한 말은 이렇게 적힌다.
                var queued = HubChat.Map(d, "attachment");
                if (HubChat.Str(queued, "type") == "queued_command")
                    Said(queued, "prompt", HubChat.Str(queued, "source_uuid").Length > 0 ? HubChat.Str(queued, "source_uuid") : id, to);
                return;
            }
            var message = HubChat.Map(d, "message");
            if (type == "assistant")
            {
                if (HubChat.Str(message, "model") == "<synthetic>" && !HubChat.Flag(d, "isApiErrorMessage")) return;   // 끊긴 자리를 메우려고 Claude Code가 적은 것
                var texts = 0;
                foreach (var block in Blocks(message, "content"))
                {
                    var text = HubChat.Str(block, "type") == "text" ? HubChat.Str(block, "text") : Narrates(block) ? HubChat.Str(block, "thinking") : "";
                    if (text.Trim().Length > 0) to.Add(One("text", texts++ == 0 ? id : id + "#" + texts, "text", text.Trim()));
                    else if (HubChat.Str(block, "type") == "tool_use") to.Add(One("tool", HubChat.Str(block, "id"), "name", HubChat.Str(block, "name"), "input", HubChat.Map(block, "input")));
                }
                return;
            }
            if (type != "user") return;
            var results = Blocks(message, "content").Where(b => HubChat.Str(b, "type") == "tool_result").ToList();
            foreach (var result in results)
            {
                result.TryGetValue("content", out var content);
                var text = HubChat.Flatten(content);
                to.Add(One("done", HubChat.Str(result, "tool_use_id"), "bad", HubChat.Flag(result, "is_error"), "text", text.Length > 6000 ? text.Substring(0, 6000) + "…" : text,
                    "answers", HubChat.Map(HubChat.Map(d, "toolUseResult"), "answers")));
            }
            if (results.Count == 0) Said(d, message, "content", id, to);
        }

        // 일하는 사이의 설명 문장은 '생각' 칸에 적히기도 한다. 앱처럼 서명 앞머리에 적힌 갈래로 가린다: narration은 보이고, thinking(속생각)은 앱도 보이지 않는다.
        static bool Narrates(Dictionary<string, object> block)
        {
            var signature = HubChat.Str(block, "signature");
            if (HubChat.Str(block, "thinking").Trim().Length == 0) return false;
            try { return Encoding.ASCII.GetString(Convert.FromBase64String(signature.Substring(0, Math.Min(88, signature.Length / 4 * 4)))).Contains("B\tnarration"); }
            catch (FormatException) { return false; }
        }

        static void Said(Dictionary<string, object> from, string key, string id, List<Dictionary<string, object>> to) => Said(from, from, key, id, to);

        // 사람이 한 말만(알림 · 명령의 출력은 뺀다). 통합 모니터에서 보낸 말은 모드의 이름(hub-link)으로 오거나 알림에 담겨 온다 — 꺼내어 개발자의 말로 보인다(here = 보낸 글 그대로). 앱이 몰래 덧붙인 글은 떼고 그림은 그대로 둔다.
        static void Said(Dictionary<string, object> about, Dictionary<string, object> from, string key, string id, List<Dictionary<string, object>> to)
        {
            var origin = HubChat.Map(about, "origin");
            var by = HubChat.Str(origin, "kind");
            from.TryGetValue(key, out var content);
            var whole = content as string ?? HubChat.Flatten(content);
            if (Ran(whole)) return;   // 이 창에서 모델 · 노력을 바꾼 것도 모드의 이름으로 적힌다
            if (by == "plugin" && HubChat.Str(origin, "name") == "hub-link")
            {
                var (text, attached) = HubSay.Split(whole);
                to.Add(One("user", id, "content", text, "attached", attached, "here", whole));
                return;
            }
            if (by.Length > 0 && by != "human" || whole.Contains(HubSay.Opening))
            {
                foreach (var word in HubSay.Parse(whole)) to.Add(One("user", HubSay.Prefix + word.id, "content", word.text, "attached", word.attached));
                return;
            }
            var blocks = content is string plain ? new List<Dictionary<string, object>> { HubChat.Obj("type", "text", "text", plain) } : Blocks(from, key);
            var said = new List<object>();
            foreach (var block in blocks)
            {
                if (HubChat.Str(block, "type") == "image") { said.Add(block); continue; }
                var text = Pasted.Replace(Reminder.Replace(HubChat.Str(block, "text"), ""), "").Trim();
                if (text.StartsWith("[Request interrupted by user", StringComparison.Ordinal)) { to.Add(One("stopped", id)); return; }
                if (text.Length == 0 || Ran(text) || by.Length == 0 && text[0] == '<') continue;
                said.Add(HubChat.Obj("type", "text", "text", text));
            }
            if (said.Count > 0) to.Add(One("user", id, "content", said));
        }

        // 빗금 명령을 돌린 흔적(말이 아니다).
        static bool Ran(string text) => text.StartsWith("<command-", StringComparison.Ordinal) || text.StartsWith("<local-command", StringComparison.Ordinal);

        static List<Dictionary<string, object>> Blocks(Dictionary<string, object> from, string key) => HubChat.List(from, key).OfType<Dictionary<string, object>>().ToList();

        // 파일 끝의 온전한 줄들.
        static List<string> Tail(string file, int most) => Lines(file, Math.Max(0, new FileInfo(file).Length - most), most, out _, out _);

        // from부터 다 적힌 줄까지. most보다 길면 앞을 건너뛴다(skipped). 줄 한가운데서 시작하면 그 줄은 버린다.
        public static List<string> Lines(string file, long from, int most, out long to, out bool skipped)
        {
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            var length = stream.Length;
            skipped = length - from > most;
            if (skipped) from = length - most;
            to = Math.Min(from, length);
            if (from >= length) return new List<string>();
            var head = from > 0 ? 1 : 0;   // 앞의 한 글자가 줄 끝이면 온전한 줄에서 시작한 것이다
            stream.Seek(from - head, SeekOrigin.Begin);
            var bytes = new byte[length - from + head];
            var got = 0;
            for (int n; got < bytes.Length && (n = stream.Read(bytes, got, bytes.Length - got)) > 0; ) got += n;
            var start = 0;
            if (head == 1) { start = Array.IndexOf(bytes, (byte)'\n', 0, got) + 1; if (start == 0) return new List<string>(); }
            var end = Array.LastIndexOf(bytes, (byte)'\n', got - 1);
            if (end < start) return new List<string>();
            to = from - head + end + 1;
            return Encoding.UTF8.GetString(bytes, start, end - start).Split('\n').ToList();
        }
    }

    // 세션을 지금 켜 두고 있는 Claude Code(Claude 앱 · 터미널). 프로그램마다 적어 두는 표(~/.claude/sessions)를 읽는다.
    public sealed class HubHolder
    {
        public int Pid;
        public string Session = "";
        public string Place = "";
        public bool Busy;            // 일하는 중(답을 기다리는 것도)
        public bool Waits;           // 그 가운데 개발자의 답(허락 · 선택지)을 기다리는 중
        public DateTime Since;       // 켜진 때
        public DateTime Turned;      // 지금 상태(일하는 중 · 쉬는 중)가 된 때
    }

#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class HubHolders
    {
        public static string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude/sessions");
        public static Func<int, bool> Alive = pid =>
        {
            try { using var process = System.Diagnostics.Process.GetProcessById(pid); return !process.HasExited && process.ProcessName.StartsWith("claude", StringComparison.Ordinal); }
            catch (Exception) { return false; }
        };

        // 이 프로젝트의 대화를 켜 둔 것 모두. 창 없이 한 번 돌리는 자동 작업(sdk-…)은 뺀다.
        public static List<HubHolder> All()
        {
            var found = new List<HubHolder>();
            if (!Directory.Exists(Folder)) return found;
            foreach (var file in Directory.GetFiles(Folder, "*.json"))
            {
                Dictionary<string, object> d;
                try { d = MiniJson.Deserialize(File.ReadAllText(file)) as Dictionary<string, object>; }
                catch (Exception e) when (e is IOException || e is FormatException) { continue; }   // 막 쓰는 중 — 다음에 본다
                if (d == null || !Here(HubChat.Str(d, "cwd")) || HubChat.Str(d, "entrypoint").StartsWith("sdk", StringComparison.Ordinal)) continue;
                var pid = (int)HubChat.Num(d, "pid");
                if (pid == 0 || !Alive(pid)) continue;
                var status = HubChat.Str(d, "status");
                found.Add(new HubHolder
                {
                    Pid = pid, Session = HubChat.Str(d, "sessionId"), Place = HubOrigins.PlaceOf(HubChat.Str(d, "entrypoint")), Busy = status != "idle", Waits = status == "waiting",
                    Since = Time(d, "startedAt"), Turned = Time(d, "statusUpdatedAt"),
                });
            }
            return found;
        }

        static bool Here(string folder) => string.Equals(folder.Replace('\\', '/').TrimEnd('/'), HubLink.Project.Replace('\\', '/'), StringComparison.OrdinalIgnoreCase);
        static DateTime Time(Dictionary<string, object> d, string key) => DateTimeOffset.FromUnixTimeMilliseconds((long)HubChat.Num(d, key)).UtcDateTime;
    }
}
