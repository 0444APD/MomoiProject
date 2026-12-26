// 통합 모니터 › 앱과 바로 이어진 길: 대화를 켜 둔 Claude Code가 이 창에 알리고, 묻고, 시킨 것을 받아 간다. Unity는 Claude를 돌리지 않는다.
//   · 알림: 모드(Tools~/hub-link)가 0.5초마다 지금 값(모델 · 노력 · 도는 답 · 사용량)을 보낸다. 끊기면(Fresh) 옛 값을 보이지 않는다.
//   · 시킴: 말 넣기 · 멈추기 · 모델 · 노력 · 사용량 확인 · 새 대화. 알림의 대답에 실어 보내고, 했다는 말이 올 때까지 다시 싣는다. 받을 곳이 없으면 5초 뒤에 버린다
//     (한참 뒤에 켜진 대화가 옛 명령을 받아 하지 않게). 멈추기는 누를 때 돌던 답에만 듣는다.
//     한 번 받아 간 것은 그 모드에게만 다시 싣는다. 같은 대화를 여러 곳에 켜 두었으면 마지막에 쓴 곳(연 곳 · 말한 곳)에만 시킨다 — 두 곳이 같은 말을 넣지 않게.
//   · 물음: 허락 · 선택지(Tools~/hub-ask.sh). 연결을 쥐고 있다가 사람이 단추를 누르면 그 연결로 바로 답한다. 앱에서 먼저 답했으면 Elsewhere로 놓아준다.
//     [필수] 답은 파일로 받지 않고, 단추는 도구로 누를 수 없다(HumanOnly) — AI가 제 허락을 스스로 낼 수 없게.
// 이 컴퓨터 안에서만 들리는 주소(127.0.0.1)이고, 주소와 열쇠는 port.txt에 있다. 창이 열려 있을 때만 듣는다.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace GBible.EditorTools
{
    // 요금제 한도 하나.
    public sealed class HubLimit
    {
        public string Name = "";
        public string Scope = "";      // 모델별 한도면 그 모델("Fable")
        public double Percent;
        public DateTime Resets = DateTime.MaxValue;   // 초기화되는 때(이 컴퓨터의 시각)

        public bool Over => DateTime.Now >= Resets;   // 초기화되는 때가 지났다 — 옛 값이다
        public bool Full => Percent >= 100 && !Over;
        public bool For(string model) => Scope.Length == 0 || HubModels.Kind(model) == Scope.ToLowerInvariant();

        // "Weekly · Fable" · "5-hour limit" · "seven_day" → 이름.
        public static HubLimit Read(Dictionary<string, object> d)
        {
            var name = HubChat.Str(d, "name");
            var low = name.ToLowerInvariant();
            var scope = low.StartsWith("weekly", StringComparison.Ordinal) && !low.Contains("all") ? name.Split('·').Last().Trim() : "";
            return new HubLimit
            {
                Name = low.Contains("hour") ? "5시간" : scope.Length > 0 ? scope : low.StartsWith("weekly", StringComparison.Ordinal) || low == "seven_day" ? "이번 주" : name,
                Scope = scope, Percent = HubChat.Num(d, "percent"),
                Resets = DateTime.TryParse(HubChat.Str(d, "resets"), null, System.Globalization.DateTimeStyles.RoundtripKind, out var at) ? at.ToLocalTime() : DateTime.MaxValue,
            };
        }
    }

    // 대화를 켜 둔 Claude Code가 마지막으로 알린 것.
    public sealed class HubReport
    {
        public string Model = "", Effort = "", Turn = "";   // Turn = 지금 도는 답(쉬면 "")
        public string Saying = "";     // 쓰는 중이거나 막 다 쓴 글(대화 기록에 적히기 전부터)
        public List<HubLimit> Limits = new List<HubLimit>();
        public List<string> Can = new List<string>();   // 시킬 수 있는 것(옛 모드는 알리지 않는다)
        public long Me, Used;          // 알려 온 모드(대화를 켠 때로 가린다) · 그곳을 마지막으로 쓴 때
        public DateTime LimitsAt;      // 사용량을 확인한 때
        public DateTime At;            // 알려 온 때
        public bool Fresh => (DateTime.UtcNow - At).TotalSeconds < 5;
        public double LimitsAge => (DateTime.UtcNow - LimitsAt).TotalSeconds;
    }

    // 노력은 앱에서 바꿔도 다음 답이 시작될 때에야 Claude Code가 안다. 앱이 적어 둔 값도 함께 보고, 둘 가운데 나중에 바뀐 쪽을 지금 값으로 본다.
    public sealed class HubEffort
    {
        string _told = "", _app = "", _now = "";

        public string See(string told, string app)
        {
            if (app.Length > 0 && app != _app) _now = _app = app;
            if (told.Length > 0 && told != _told) _now = _told = told;
            return _now;
        }
    }

    // 개발자의 답을 기다리는 물음 하나.
    public sealed class HubAsked
    {
        public string Id = "", Session = "", Tool = "";
        public Dictionary<string, object> Input = new Dictionary<string, object>();
        public List<object> Rules = new List<object>();    // '이 대화 동안 허용'이 더할 규칙
        public DateTime At;
        public long From;              // 물을 때 세션 파일의 끝 — 이 뒤에 결과가 적히면 다른 곳에서 답한 것이다
        internal HttpListenerContext Line;
        internal int Idle;             // 앱이 더는 기다리지 않는 것을 잇달아 본 횟수
    }

    // 앱에 시킨 것 하나.
    public sealed class HubOrder
    {
        public string Id = "", Session = "", Do = "", To = "";
        public DateTime At;            // 시킨 때. 받아 간 뒤로는 받아 간 모드의 마지막 소식
        public volatile bool Sent;     // 앱이 받아 갔다(아직 하지는 않았다)
        public long Taker;             // 받아 간 모드
        public volatile bool Done;     // 끝났다. 듣는 쪽이 따로 도므로, 다른 값을 다 적은 뒤에 맨 끝에 켠다
        public bool Ok, Lost;          // 앱이 했다고 알렸다 · 받아 간 뒤 소식이 끊겨 했는지 알 수 없다
        public string Made = "";       // 새 대화를 시켰을 때, 앱이 그 대화에 붙인 이름(시작하지 못했으면 "")
        public string Why = "";        // 하지 못했을 때, 앱이 댄 까닭
    }

    public static class HubModels
    {
        public static readonly string[] Kinds = { "opus", "fable" };   // 고를 수 있는 것. 이 짧은 이름은 Claude Code가 늘 가장 새것으로 읽는다
        public static readonly (string id, string name)[] Efforts = { ("low", "낮음"), ("medium", "보통"), ("high", "높음"), ("xhigh", "아주 높음"), ("max", "최대") };
        public static string EffortName(string id) => Efforts.Where(e => e.id == id).Select(e => e.name).DefaultIfEmpty(id).First();
        public static string Kind(string model) => Kinds.FirstOrDefault(k => model.ToLowerInvariant().Contains(k)) ?? "";

        // "claude-opus-5-6" → "Opus 5.6"
        public static string NameOf(string id)
        {
            var parts = id.Split('[')[0].Split('-').Where(p => p.Length > 0 && p != "claude").ToList();
            var numbers = parts.Where(p => p.Length <= 2 && p.All(char.IsDigit));
            var words = parts.Where(p => !p.All(char.IsDigit)).Select(p => char.ToUpperInvariant(p[0]) + p.Substring(1));
            return (string.Join(" ", words) + " " + string.Join(".", numbers)).Trim();
        }
    }

#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class HubLine
    {
        const string Elsewhere = "elsewhere";          // 여기서는 정하지 않는다. 연결이 그냥 끊긴 것(빈 답)과 다르다 — 그때는 묻는 쪽이 다시 온다
        public const string HumanOnly = "hub-human";   // 이 이름이 붙은 단추는 도구(clickwindow)로 누를 수 없다

        static readonly object Gate = new object();
        static readonly Dictionary<string, HubReport> Reports = new Dictionary<string, HubReport>();
        static readonly Dictionary<string, HubEffort> Efforts = new Dictionary<string, HubEffort>();
        static readonly List<HubOrder> Orders = new List<HubOrder>();
        static readonly List<HubAsked> Asks = new List<HubAsked>();
        static readonly List<string> Troubles = new List<string>();
        static HttpListener _ear;
        static string _key = "";
        static int _port;

        static string Address => Path.Combine(HubLink.Root, "port.txt");

        // ── 열고 닫기 ─────────────────────────────────────────

        // 듣고 있지 않으면 듣는다. 전에 쓰던 주소와 열쇠를 이어 쓴다 — 코드를 다시 읽는 동안 기다리던 물음이 같은 곳으로 다시 온다.
        public static void Open()
        {
            if (_ear != null && _ear.IsListening) { if (!File.Exists(Address)) Tell(); return; }
            var old = File.Exists(Address) ? File.ReadAllText(Address).Trim().Split(' ') : Array.Empty<string>();
            _key = old.Length == 2 ? old[1] : Guid.NewGuid().ToString("N");
            if (old.Length != 2 || !int.TryParse(old[0], out _port) || !Listen(_port)) for (var i = 0; i < 5 && !Listen(_port = Free()); i++) { }
            if (_ear != null) Tell();
        }

        static void Tell()
        {
            Directory.CreateDirectory(HubLink.Root);
            File.WriteAllText(Address, $"{_port} {_key}\n");
        }

        static int Free()
        {
            var probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            try { return ((IPEndPoint)probe.LocalEndpoint).Port; }
            finally { probe.Stop(); }
        }

        static bool Listen(int port)
        {
            var ear = new HttpListener();
            ear.Prefixes.Add($"http://127.0.0.1:{port}/");
            try { ear.Start(); }
            catch (Exception e) when (e is HttpListenerException || e is SocketException) { return false; }
            _ear = ear;
            _ = Hear(ear);
            return true;
        }

        // 창이 닫히거나 코드를 다시 읽을 때. 기다리던 물음의 연결이 끊기고, 아직 기다리면 묻는 쪽이 다시 온다. gone = 창이 아주 닫혔다.
        public static void Close(bool gone)
        {
            _ear?.Abort();
            _ear = null;
            lock (Gate) { Asks.Clear(); Orders.Clear(); Reports.Clear(); }
            if (gone) File.Delete(Address);
        }

        // ── 듣기(화면과 따로 돈다 — Unity가 가려지거나 바빠도 앱을 붙잡지 않는다) ──

        static async Task Hear(HttpListener ear)
        {
            while (ear.IsListening)
            {
                HttpListenerContext line;
                try { line = await ear.GetContextAsync().ConfigureAwait(false); }
                catch (Exception) { return; }   // 닫혔다
                _ = Task.Run(() => { try { Take(line); } catch (Exception) { try { line.Response.Abort(); } catch (Exception) { } } });
            }
        }

        static void Take(HttpListenerContext line)
        {
            var request = line.Request;
            if (request.HttpMethod != "POST" || request.Headers["x-hub"] != _key) { Answer(line, "", 403); return; }
            string body;
            using (var reader = new StreamReader(request.InputStream, Encoding.UTF8)) body = reader.ReadToEnd();
            if (!(MiniJson.Deserialize(body) is Dictionary<string, object> said)) { Answer(line, "", 400); return; }
            if (request.Url.AbsolutePath == "/app") Answer(line, Reported(said));
            else if (request.Url.AbsolutePath == "/ask") Ask(line, said, request.Headers["x-ask"] ?? "");
            else Answer(line, "", 404);
        }

        static void Answer(HttpListenerContext line, string text, int code = 200)
        {
            try
            {
                var bytes = Encoding.UTF8.GetBytes(text);
                line.Response.StatusCode = code;
                line.Response.ContentType = "application/json";
                line.Response.ContentLength64 = bytes.Length;
                line.Response.OutputStream.Write(bytes, 0, bytes.Length);
                line.Response.Close();
            }
            catch (Exception) { }   // 받는 쪽이 먼저 끝났다
        }

        // 알림 하나를 받고, 그 대화에 시킨 것을 돌려준다.
        internal static string Reported(Dictionary<string, object> said)
        {
            var session = HubChat.Str(said, "session");
            var limitsAt = HubChat.Num(said, "limitsAt");
            var now = DateTime.UtcNow;
            var report = new HubReport
            {
                Model = HubChat.Str(said, "model"), Turn = HubChat.Str(said, "turn"), Saying = HubChat.Str(said, "saying").Trim(), At = now,
                Me = (long)HubChat.Num(said, "me"), Used = (long)HubChat.Num(said, "used"),
                Can = HubChat.List(said, "can").OfType<string>().ToList(),
                Limits = HubChat.List(said, "limits").OfType<Dictionary<string, object>>().Select(HubLimit.Read).ToList(),
                LimitsAt = limitsAt > 0 ? DateTimeOffset.FromUnixTimeMilliseconds((long)limitsAt).UtcDateTime : DateTime.MinValue,
            };
            var inApp = HubLink.EffortInApp(session);
            lock (Gate)
            {
                foreach (var done in HubChat.List(said, "done").OfType<Dictionary<string, object>>())
                {
                    var order = Orders.FirstOrDefault(o => o.Id == HubChat.Str(done, "id"));
                    if (order == null) continue;
                    Orders.Remove(order);
                    (order.Made, order.Why) = (HubChat.Str(done, "made"), HubChat.Str(done, "why"));
                    order.Ok = order.Why.Length == 0;
                    order.Done = true;
                    if (!order.Ok && Tells(order)) Troubles.Add($"{NameOf(order)} 못했습니다. {order.Why}");
                }
                var old = Reports.TryGetValue(session, out var last) && last.Fresh && last.Me != report.Me && last.Used > report.Used;   // 더 나중에 쓴 곳이 따로 있다
                if (!old)
                {
                    if (!Efforts.TryGetValue(session, out var effort)) Efforts[session] = effort = new HubEffort();
                    report.Effort = effort.See(HubChat.Str(said, "effort"), inApp);
                    Reports[session] = report;
                }
                var mine = Orders.Where(o => o.Session == session && (o.Sent ? o.Taker == report.Me : !old)).ToList();
                foreach (var order in mine) (order.Taker, order.At, order.Sent) = (report.Me, now, true);
                return MiniJson.Serialize(HubChat.Obj("orders", mine.Select(o => (object)HubChat.Obj("id", o.Id, "do", o.Do, "to", o.To)).ToList()));
            }
        }

        static void Ask(HttpListenerContext line, Dictionary<string, object> said, string id)
        {
            var file = HubChat.Str(said, "transcript_path");
            var asked = new HubAsked
            {
                Id = id, Session = HubChat.Str(said, "session_id"), Tool = HubChat.Str(said, "tool_name"), Input = HubChat.Map(said, "tool_input"), Line = line, At = DateTime.UtcNow,
                From = File.Exists(file) ? new FileInfo(file).Length : 0, Rules = SessionRules(HubChat.List(said, "permission_suggestions")),
            };
            lock (Gate)
            {
                Asks.RemoveAll(a => a.Id == id);   // 끊겼다가 다시 온 같은 물음
                Asks.Add(asked);
            }
        }

        // 앱이 권한 것 가운데 '이 일을 허용하는 규칙'만, 이 대화 동안만. 프로젝트 밖의 폴더까지 열어야 하는 일은 규칙만으로 다시 묻게 되므로 한 번씩만 허락한다.
        internal static List<object> SessionRules(List<object> advised)
        {
            if (advised.OfType<Dictionary<string, object>>().Any(r => HubChat.Str(r, "type") == "addDirectories")) return new List<object>();
            var rules = advised.OfType<Dictionary<string, object>>().Where(r => HubChat.Str(r, "type") == "addRules" && HubChat.Str(r, "behavior") == "allow").ToList();
            foreach (var rule in rules) rule["destination"] = "session";
            return rules.Cast<object>().ToList();
        }

        // ── 화면이 쓰는 것 ────────────────────────────────────

        // 지금 값. 5초 넘게 소식이 없으면 null — 옛 값을 지금 값처럼 보이지 않는다.
        public static HubReport Of(string session)
        {
            lock (Gate) return Reports.TryGetValue(session, out var report) && report.Fresh ? report : null;
        }

        public static HubOrder Ordered(string session, string what)
        {
            lock (Gate) return Orders.LastOrDefault(o => o.Session == session && o.Do == what);
        }

        public static List<HubAsked> Asked(string session)
        {
            lock (Gate) return Asks.Where(a => a.Session == session).ToList();
        }

        // 시킨다. 같은 종류를 아직 받아 가지 않았으면 새것으로 바꾼다. 이름(id)을 주면 하나하나가 따로다 — 같은 이름은 여러 번 시켜도 하나다.
        public static HubOrder Order(string session, string what, string to = "", string id = "")
        {
            lock (Gate)
            {
                var same = Orders.FirstOrDefault(o => id.Length > 0 ? o.Id == id : o.Session == session && o.Do == what);
                if (same != null && (id.Length > 0 || what == "usage")) return same;
                if (id.Length == 0) Orders.RemoveAll(o => o.Session == session && o.Do == what && !o.Sent);
                var order = new HubOrder { Id = id.Length > 0 ? id : Guid.NewGuid().ToString("N").Substring(0, 8), Session = session, Do = what, To = to, At = DateTime.UtcNow };
                Orders.Add(order);
                return order;
            }
        }

        // 시킨 것을 거둔다. 이미 받아 갔으면 false.
        public static bool Recall(HubOrder order)
        {
            lock (Gate) return !order.Sent && Orders.Remove(order);
        }

        // 사람이 단추를 눌렀을 때만 부른다. 이미 끝난 물음이면 false.
        public static bool Permit(HubAsked asked, bool allow, bool session = false)
        {
            if (!allow) return Decide(asked, HubChat.Obj("behavior", "deny", "message", "개발자가 통합 모니터에서 거절했습니다."));
            var yes = HubChat.Obj("behavior", "allow");
            if (session && asked.Rules.Count > 0) yes["updatedPermissions"] = asked.Rules;
            return Decide(asked, yes);
        }

        public static bool Reply(HubAsked asked, Dictionary<string, string> answers)
        {
            var input = new Dictionary<string, object>(asked.Input) { ["answers"] = answers.ToDictionary(p => p.Key, p => (object)p.Value) };
            return Decide(asked, HubChat.Obj("behavior", "allow", "updatedInput", input));
        }

        static bool Decide(HubAsked asked, Dictionary<string, object> decision)
        {
            lock (Gate) if (!Asks.Remove(asked)) return false;
            var text = MiniJson.Serialize(HubChat.Obj("hookSpecificOutput", HubChat.Obj("hookEventName", "PermissionRequest", "decision", decision)));
            Task.Run(() => Answer(asked.Line, text));
            return true;
        }

        // 다른 곳에서 답했다: 연결을 놓아준다.
        public static void Drop(HubAsked asked)
        {
            lock (Gate) if (!Asks.Remove(asked)) return;
            Task.Run(() => Answer(asked.Line, Elsewhere));
        }

        // 1초에 한 번: 끝난 물음과 전하지 못한 명령을 치운다. 알릴 말이 있으면 돌려준다.
        public static List<string> Look(List<HubHolder> hosts)
        {
            List<HubAsked> asks;
            lock (Gate) asks = Asks.ToList();
            foreach (var asked in asks)
            {
                if ((DateTime.UtcNow - asked.At).TotalSeconds < 3) continue;   // 앱이 '기다리는 중'이라고 적기까지의 틈
                asked.Idle = hosts.Any(h => h.Session == asked.Session && h.Waits) ? 0 : asked.Idle + 1;
                if (asked.Idle >= 2) Drop(asked);
            }
            lock (Gate)
            {
                foreach (var order in Orders.ToList())
                {
                    if ((DateTime.UtcNow - order.At).TotalSeconds <= 5) continue;
                    Orders.Remove(order);
                    order.Lost = order.Sent;
                    order.Done = true;
                    if (Tells(order)) Troubles.Add($"앱에 닿지 않아 {NameOf(order)} 못했습니다.");
                }
                var told = Troubles.ToList();
                Troubles.Clear();
                return told;
            }
        }

        static bool Tells(HubOrder order) => order.Do != "usage" && order.Do != "new" && order.Do != "say";   // 새 대화는 HubFresh가, 말은 HubSay가 알린다
        static string NameOf(HubOrder order) => order.Do switch { "stop" => "멈추지", "model" => "모델을 바꾸지", "effort" => "노력을 바꾸지", _ => "하지" };
    }
}
