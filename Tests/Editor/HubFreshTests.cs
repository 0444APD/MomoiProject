// 통합 모니터의 새 대화: 앱에 시키기 · 시작된 대화로 옮겨 가기 · 시작하지 못했을 때. 앱이 하는 일은 여기서 손으로 흉내 낸다.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GBible.EditorTools;
using NUnit.Framework;

namespace GBible.Tests
{
    public sealed class HubFreshTests
    {
        const string Name = "local_0a1b2c3d-1111-4222-8333-444455556666";
        string _old, _folder, _app;
        List<string> _given;
        Dictionary<string, string> _names;
        HubFresh _fresh;

        [SetUp]
        public void SetUp()
        {
            _old = HubOrigins.Folder;
            _folder = HubOrigins.Folder = Path.Combine(Path.GetTempPath(), "hub-fresh-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
            _app = "app-" + Guid.NewGuid().ToString("N");
            _given = new List<string>();
            _names = new Dictionary<string, string>();
            _fresh = new HubFresh { ToApp = _given.Add, NameOf = s => _names.TryGetValue(s, out var name) ? name : "" };
        }

        [TearDown]
        public void TearDown()
        {
            HubOrigins.Folder = _old;
            Directory.Delete(_folder, true);
        }

        // 대화 하나가 켜졌다(after = 지금부터 몇 초 뒤에 켜진 것으로).
        HubHolder On(string session, double after = 1, string name = "")
        {
            File.WriteAllText(HubOrigins.FileOf(session), "");
            if (name.Length > 0) _names[session] = name;
            return new HubHolder { Session = session, Since = DateTime.UtcNow.AddSeconds(after) };
        }

        void Report(params object[] done) => Report(_app, true, done);
        static void Report(string session, bool can, params object[] done) =>
            HubLine.Reported(HubChat.Obj("session", session, "model", "claude-opus-5-6", "can", can ? new List<object> { "stop", "new" } : new List<object>(), "limits", new List<object>(), "limitsAt", 0.0, "done", done.ToList()));

        HubOrder Begin(string text = "안녕", List<HubAttachment> attached = null)
        {
            Report();
            _fresh.Show(_app);
            _fresh.Begin(text, attached ?? new List<HubAttachment>(), new List<HubHolder> { On(_app, -60) });
            return HubLine.Ordered(_app, "new");
        }

        [Test]
        public void 앞에_보던_대화에_시키고_앱이_알려_준_이름의_대화로_간다()
        {
            var order = Begin("첫 줄\n둘째 줄");
            var first = (Dictionary<string, object>)MiniJson.Deserialize(order.To);
            Assert.AreEqual("첫 줄", HubChat.Str(first, "title"));
            Assert.GreaterOrEqual(HubChat.Str(first, "background").Length, 80, "앱은 80자가 안 되는 설명을 받지 않는다");
            Assert.AreEqual("첫 줄\n둘째 줄", HubSay.Parse(HubChat.Str(first, "prompt")).Single().text);

            var (wrong, right) = (On("딴것", 1, "local_ffffffff"), On("새것", 2, Name));
            Assert.AreEqual("", _fresh.Look(new List<HubHolder> { wrong, right }, out _), "앱의 답이 오기 전에는 옮기지 않는다");
            Report(HubChat.Obj("id", order.Id, "made", Name));
            Assert.AreEqual("", _fresh.Look(new List<HubHolder> { wrong }, out _));
            Assert.IsTrue(_fresh.Starting);
            Assert.AreEqual("새것", _fresh.Look(new List<HubHolder> { wrong, right }, out var told));
            Assert.AreEqual("", told);
            Assert.AreEqual(0, _given.Count, "앱의 화면을 열지 않는다");
        }

        [TestCase("Not started: The user is working over Remote Control, and this turn didn't begin with a message from them.", "휴대폰이나 브라우저")]
        [TestCase("Something else", "Console")]
        public void 앱이_받지_않으면_까닭을_보이고_쓴_글로_앱의_화면을_연다(string why, string shown)
        {
            var order = Begin("안녕", new List<HubAttachment> { new HubAttachment { title = "글", text = "붙인 글" } });
            Report(HubChat.Obj("id", order.Id, "why", why));
            Assert.AreEqual("", _fresh.Look(new List<HubHolder>(), out var told));
            Assert.Greater(told.Length, 0);
            StringAssert.Contains(shown, _fresh.Note);
            StringAssert.DoesNotContain(why, _fresh.Note, "앱의 영어 문구는 그대로 보이지 않는다");
            Assert.AreEqual("안녕\n\n[붙임: 글]\n붙인 글", _given.Single());
            Assert.IsFalse(_fresh.Starting, "다시 보낼 수 있다");
            Assert.AreEqual("새것", _fresh.Look(new List<HubHolder> { On("새것") }, out _), "앱에서 보내면 그 대화로 간다");
        }

        [Test]
        public void 새_대화를_모르는_옛_모드에는_시키지_않고_보내기_전에_알린다()
        {
            Report(_app, false);
            var all = new List<HubHolder> { On(_app, -60) };
            _fresh.Show(_app);
            _fresh.Look(all, out _);
            StringAssert.Contains("껐다 켜야", _fresh.Note);
            _fresh.Begin("안녕", new List<HubAttachment>(), all);
            Assert.IsNull(HubLine.Ordered(_app, "new"));
            Assert.AreEqual("안녕", _given.Single());
            StringAssert.Contains("껐다 켜야", _fresh.Note);

            var other = "other-" + Guid.NewGuid().ToString("N");
            Report(other, true);
            all.Add(On(other, -30));
            _fresh.Show(_app);
            _fresh.Look(all, out _);
            StringAssert.DoesNotContain("껐다 켜야", _fresh.Note, "할 수 있는 다른 대화가 켜져 있으면 그 대화에 시킨다");
            _fresh.Begin("안녕", new List<HubAttachment>(), all);
            Assert.IsNotNull(HubLine.Ordered(other, "new"));
        }

        [Test]
        public void 켜_둔_대화가_없으면_바로_앱의_화면을_연다()
        {
            _fresh.Show("");
            _fresh.Begin("안녕", new List<HubAttachment>(), new List<HubHolder>());
            Assert.AreEqual("안녕", _given.Single());
            Assert.AreEqual("", _fresh.Look(new List<HubHolder> { On("옛것", -5) }, out _), "전부터 켜져 있던 대화로는 가지 않는다");
        }

        [Test]
        public void 받아_간_뒤_끊기면_앱의_화면을_열지_않고_알린다()
        {
            var order = Begin();
            (order.Done, order.Lost) = (true, true);
            Assert.AreEqual("", _fresh.Look(new List<HubHolder>(), out var told));
            Assert.Greater(told.Length, 0);
            Assert.AreEqual(0, _given.Count, "이미 시작됐을 수 있어, 같은 말을 두 번 보내게 하지 않는다");
        }

        [Test]
        public void 시작하는_동안에는_다시_보내지지_않고_다른_대화로_가도_끝을_본다()
        {
            var order = Begin();
            _fresh.Begin("또", new List<HubAttachment>(), new List<HubHolder>());
            Assert.AreEqual(0, _given.Count);
            _fresh.Leave();
            Assert.IsFalse(_fresh.Showing);
            Report(HubChat.Obj("id", order.Id, "made", Name));
            Assert.AreEqual("새것", _fresh.Look(new List<HubHolder> { On("새것", 1, Name) }, out _));
            _fresh.Settle();
            Assert.IsFalse(_fresh.Starting);
        }

        [Test]
        public void 첫말은_개발자의_말만_보인다()
        {
            var first = HubSay.First("안녕", new List<HubAttachment> { new HubAttachment { title = "글", text = "붙인 글" } });
            var whole = "Background:\n" + HubChat.Str(first, "background") + "\n\nTask:\n" + HubChat.Str(first, "prompt");
            foreach (var by in new[] { "human", "peer", "" })
            {
                var file = HubOrigins.FileOf("새것");
                var line = HubChat.Obj("type", "user", "uuid", "u1", "entrypoint", "claude-desktop", "message", HubChat.Obj("role", "user", "content", whole));
                if (by.Length > 0) line["origin"] = HubChat.Obj("kind", by);
                File.WriteAllText(file, MiniJson.Serialize(line) + "\n");
                var said = HubOrigins.Read(file, 0, long.MaxValue, out _, out _).Single(d => HubChat.Str(d, "kind") == "user");
                Assert.AreEqual("안녕", HubChat.Str(said, "content"), by);
                Assert.AreEqual("붙인 글", ((List<HubAttachment>)said["attached"]).Single().text);
            }
            StringAssert.StartsWith("안녕", HubSay.Bare(whole));
            Assert.AreEqual("그냥 한 말", HubSay.Bare("그냥 한 말"));
        }
    }
}
