// 통합 모니터와 앱이 바로 이어진 길: 지금 값 알림 · 시킨 것 · 허락과 선택지의 답. 앱(모드 · 훅)이 하는 일을 여기서는 손으로 흉내 낸다.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GBible.EditorTools;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace GBible.Tests
{
    public sealed class HubLineTests
    {
        string _folder, _root;
        HttpClient _http;

        [SetUp]
        public void SetUp()
        {
            HubLine.Close(false);
            _root = HubLink.Root;
            _folder = Path.Combine(Path.GetTempPath(), "hub-line-" + Guid.NewGuid().ToString("N"));
            HubLink.Root = _folder;
            _http = new HttpClient();
            HubLine.Open();
        }

        [TearDown]
        public void TearDown()
        {
            HubLine.Close(true);
            HubLink.Root = _root;
            _http.Dispose();
            Directory.Delete(_folder, true);
            if (UnityEngine.Resources.FindObjectsOfTypeAll<HubWindow>().Length > 0) HubLine.Open();
        }

        string[] Address => File.ReadAllText(Path.Combine(_folder, "port.txt")).Trim().Split(' ');

        Task<(int code, string text)> Send(string path, object body, string key = null, string ask = "1")
        {
            var (port, own) = (Address[0], Address[1]);
            return Task.Run(async () =>
            {
                var request = new HttpRequestMessage(HttpMethod.Post, $"http://127.0.0.1:{port}{path}") { Content = new StringContent(MiniJson.Serialize(body), Encoding.UTF8) };
                request.Headers.Add("x-hub", key ?? own);
                request.Headers.Add("x-ask", ask);
                var answer = await _http.SendAsync(request).ConfigureAwait(false);
                return ((int)answer.StatusCode, await answer.Content.ReadAsStringAsync().ConfigureAwait(false));
            });
        }

        List<Dictionary<string, object>> Report(string turn = "", string model = "claude-opus-5-6", List<object> done = null, List<object> limits = null) =>
            HubChat.List((Dictionary<string, object>)MiniJson.Deserialize(Wait(Send("/app", HubChat.Obj("session", "s", "model", model, "effort", "high", "turn", turn, "limits", limits ?? new List<object>(), "limitsAt", 0.0, "done", done ?? new List<object>()))).text), "orders")
                .OfType<Dictionary<string, object>>().ToList();

        static T Wait<T>(Task<T> task) { Assert.IsTrue(task.Wait(5000), "답이 오지 않음"); return task.Result; }

        Dictionary<string, object> Question(string tool = "Bash", params object[] more)
        {
            var question = HubChat.Obj("session_id", "s", "tool_name", tool, "tool_input", HubChat.Obj("command", "ls"), "transcript_path", "");
            foreach (var pair in HubChat.Obj(more)) question[pair.Key] = pair.Value;
            return question;
        }

        HubAsked Arrived()
        {
            Assert.IsTrue(SpinWait.SpinUntil(() => HubLine.Asked("s").Count > 0, 3000), "물음이 오지 않음");
            return HubLine.Asked("s").Single();
        }

        static Dictionary<string, object> Decision(string text) => HubChat.Map(HubChat.Map((Dictionary<string, object>)MiniJson.Deserialize(text), "hookSpecificOutput"), "decision");

        [Test]
        public void 열쇠가_다르면_받지_않는다()
        {
            Assert.AreEqual(403, Wait(Send("/ask", Question(), "딴것".GetHashCode().ToString())).code);
            Assert.AreEqual(0, HubLine.Asked("s").Count);
        }

        [Test]
        public void 다시_열어도_주소와_열쇠가_같다()
        {
            var before = Address;
            HubLine.Close(false);
            HubLine.Open();
            CollectionAssert.AreEqual(before, Address);
        }

        [Test]
        public void 시킨_것은_했다는_말이_올_때까지_다시_싣는다()
        {
            Assert.IsNull(HubLine.Of("s"));
            Report("t1");
            Assert.AreEqual("t1", HubLine.Of("s").Turn);
            HubLine.Order("s", "stop", "t1");
            var first = Report("t1").Single();
            Assert.AreEqual("t1", HubChat.Str(first, "to"), "누를 때 돌던 답을 함께 보낸다");
            Assert.AreEqual(HubChat.Str(first, "id"), HubChat.Str(Report("t1").Single(), "id"));
            Assert.AreEqual(0, Report("", done: new List<object> { HubChat.Obj("id", HubChat.Str(first, "id")) }).Count);
            Assert.IsNull(HubLine.Ordered("s", "stop"));
        }

        [Test]
        public void 같은_종류를_다시_시키면_새것만_남고_닿지_않으면_버리고_알린다()
        {
            HubLine.Order("s", "model", "fable");
            HubLine.Order("s", "model", "opus");
            Assert.AreEqual("opus", HubLine.Ordered("s", "model").To);
            Assert.AreEqual(0, HubLine.Look(new List<HubHolder>()).Count);
            HubLine.Ordered("s", "model").At = DateTime.UtcNow.AddSeconds(-6);
            Assert.AreEqual(1, HubLine.Look(new List<HubHolder>()).Count);
            Assert.AreEqual(0, Report().Count, "나중에 켜진 대화가 옛 명령을 받지 않는다");
        }

        [Test]
        public void 같은_대화를_두_곳에_켜_두면_나중에_쓴_곳에만_시킨다()
        {
            string[] From(long me, long used, params object[] done) =>
                HubChat.List((Dictionary<string, object>)MiniJson.Deserialize(HubLine.Reported(HubChat.Obj("session", "s", "model", "m" + me, "me", (double)me, "used", (double)used, "done", done.ToList()))), "orders").OfType<Dictionary<string, object>>().Select(o => HubChat.Str(o, "to")).ToArray();
            From(1, 10);
            From(2, 20);
            HubLine.Order("s", "say", "하나", "a");
            HubLine.Order("s", "say", "둘", "b");
            HubLine.Order("s", "say", "둘", "b");
            CollectionAssert.IsEmpty(From(1, 10));
            CollectionAssert.AreEqual(new[] { "하나", "둘" }, From(2, 20));
            Assert.AreEqual("m2", HubLine.Of("s").Model, "지금 값도 나중에 쓴 곳의 것이다");
            CollectionAssert.IsEmpty(From(1, 30), "이미 받아 간 것은 다른 곳에 넘기지 않는다");
            CollectionAssert.AreEqual(new[] { "둘" }, From(2, 20, HubChat.Obj("id", "a")));
        }

        [Test]
        public void 허락은_누른_것만_한_번_전한다()
        {
            var answer = Send("/ask", Question());
            var asked = Arrived();
            Assert.IsFalse(answer.Wait(200), "누르기 전에는 답하지 않는다");
            Assert.IsTrue(HubLine.Permit(asked, true));
            Assert.AreEqual("allow", HubChat.Str(Decision(Wait(answer).text), "behavior"));
            Assert.IsFalse(HubLine.Permit(asked, false), "두 번째 누름은 듣지 않는다");
        }

        [Test]
        public void 이_대화_동안_허용은_그_규칙만_이_대화에만()
        {
            var answer = Send("/ask", Question("Bash", "permission_suggestions", new List<object>
            {
                HubChat.Obj("type", "addRules", "behavior", "allow", "destination", "localSettings", "rules", new List<object> { HubChat.Obj("toolName", "Bash", "ruleContent", "ls") }),
                HubChat.Obj("type", "setMode", "mode", "acceptEdits", "destination", "session"),
            }));
            Assert.IsTrue(HubLine.Permit(Arrived(), true, true));
            var rule = HubChat.List(Decision(Wait(answer).text), "updatedPermissions").OfType<Dictionary<string, object>>().Single();
            Assert.AreEqual("addRules", HubChat.Str(rule, "type"));
            Assert.AreEqual("session", HubChat.Str(rule, "destination"));
        }

        [Test]
        public void 노력은_나중에_바뀐_쪽을_보인다()
        {
            var effort = new HubEffort();
            Assert.AreEqual("xhigh", effort.See("", "xhigh"), "아직 답한 적이 없으면 앱이 적어 둔 값");
            Assert.AreEqual("xhigh", effort.See("xhigh", "xhigh"));
            Assert.AreEqual("low", effort.See("xhigh", "low"), "앱에서 바꿨다");
            Assert.AreEqual("low", effort.See("low", "low"));
            Assert.AreEqual("high", effort.See("high", "low"), "통합 모니터에서 바꿨다");
            Assert.AreEqual("high", effort.See("high", "low"));
        }

        [Test]
        public void 폴더를_더_열어야_하는_일은_한_번씩만_허락한다() =>
            Assert.AreEqual(0, HubLine.SessionRules(new List<object> { HubChat.Obj("type", "addRules", "behavior", "allow"), HubChat.Obj("type", "addDirectories", "destination", "session") }).Count);

        [Test]
        public void 선택지의_답은_물음에_얹어_돌려준다()
        {
            var answer = Send("/ask", Question("AskUserQuestion", "tool_input", HubChat.Obj("questions", new List<object> { HubChat.Obj("question", "색?") })));
            Assert.IsTrue(HubLine.Reply(Arrived(), new Dictionary<string, string> { ["색?"] = "초록" }));
            var input = HubChat.Map(Decision(Wait(answer).text), "updatedInput");
            Assert.AreEqual(1, HubChat.List(input, "questions").Count);
            Assert.AreEqual("초록", HubChat.Str(HubChat.Map(input, "answers"), "색?"));
        }

        [Test]
        public void 앱에서_먼저_답하면_정하지_않고_놓아준다()
        {
            var answer = Send("/ask", Question());
            var asked = Arrived();
            asked.At = DateTime.UtcNow.AddSeconds(-10);
            var waiting = new List<HubHolder> { new HubHolder { Session = "s", Busy = true, Waits = true } };
            var busy = new List<HubHolder> { new HubHolder { Session = "s", Busy = true } };
            HubLine.Look(waiting);
            HubLine.Look(busy);
            Assert.AreEqual(1, HubLine.Asked("s").Count, "한 번으로는 치우지 않는다");
            HubLine.Look(busy);
            Assert.AreEqual(0, HubLine.Asked("s").Count);
            Assert.AreEqual("elsewhere", Wait(answer).text);
        }

        [Test]
        public void 끊겼다가_다시_온_물음은_하나로_본다()
        {
            _ = Send("/ask", Question(), ask: "77");
            Arrived();
            var again = Send("/ask", Question(), ask: "77");
            Thread.Sleep(200);
            HubLine.Permit(HubLine.Asked("s").Single(), true);
            Assert.AreEqual("allow", HubChat.Str(Decision(Wait(again).text), "behavior"));
        }

        [Test]
        public void 답하는_단추는_도구로_누를_수_없다()
        {
            var pressed = 0;
            var button = new Button(() => pressed++);
            button.AddToClassList(HubLine.HumanOnly);
            StringAssert.StartsWith("✗", EditorWindowShots.Click(button));
            Assert.AreEqual(0, pressed);
        }

        [Test]
        public void 한도의_이름과_어느_모델의_것인지()
        {
            HubLimit Of(string name, double percent = 10, string resets = "") => HubLimit.Read(HubChat.Obj("name", name, "percent", percent, "resets", resets));
            Assert.AreEqual("5시간", Of("5-hour limit").Name);
            Assert.AreEqual("5시간", Of("five_hour").Name);
            Assert.AreEqual("이번 주", Of("Weekly · all models").Name);
            Assert.AreEqual("이번 주", Of("seven_day").Name);
            var fable = Of("Weekly · Fable", 100, DateTime.UtcNow.AddHours(1).ToString("o"));
            Assert.AreEqual("Fable", fable.Name);
            Assert.IsTrue(fable.Full && fable.For("claude-fable-5-2") && !fable.For("claude-opus-5-6"));
            Assert.IsFalse(Of("Weekly · Fable", 100, DateTime.UtcNow.AddHours(-1).ToString("o")).Full, "초기화되는 때가 지난 값");
            Assert.AreEqual("Opus 5.6", HubModels.NameOf("claude-opus-5-6[1m]"));
        }
    }
}
