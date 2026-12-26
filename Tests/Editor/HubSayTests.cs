// 통합 모니터에서 보낸 말: 모드가 넣는 길과 훅에 맡기는 길. 모드(Tools~/hub-link)와 훅(Tools~/hub-say.sh)이 하는 일을 여기서는 손으로 흉내 낸다.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GBible.EditorTools;
using NUnit.Framework;
using UnityEngine;

namespace GBible.Tests
{
    public sealed class HubSayTests
    {
        string _id, _folder, _root, _origins, _holders;
        Func<int, bool> _alive;
        Func<double> _seconds;
        double _now;
        readonly HashSet<int> _dead = new HashSet<int>();

        string Box => Path.Combine(HubLink.Root, "say", _id);
        string Session => HubOrigins.FileOf(_id);

        [SetUp]
        public void SetUp()
        {
            (_root, _origins, _holders, _alive, _seconds) = (HubLink.Root, HubOrigins.Folder, HubHolders.Folder, HubHolders.Alive, HubClock.Seconds);
            _id = "s-" + Guid.NewGuid().ToString("N");
            _folder = Path.Combine(Path.GetTempPath(), "hub-say-" + Guid.NewGuid().ToString("N"));
            (HubLink.Root, HubOrigins.Folder, HubHolders.Folder) = (Path.Combine(_folder, "Hub"), Path.Combine(_folder, "sessions"), Path.Combine(_folder, "holders"));
            Directory.CreateDirectory(HubOrigins.Folder);
            _dead.Clear();
            _now = 100;
            HubHolders.Alive = pid => !_dead.Contains(pid);
            HubClock.Seconds = () => _now;
            File.WriteAllText(Session, "{\"type\":\"user\",\"uuid\":\"u0\",\"message\":{\"role\":\"user\",\"content\":\"앱에서 한 말\"},\"entrypoint\":\"claude-desktop\"}\n");
        }

        [TearDown]
        public void TearDown()
        {
            (HubLink.Root, HubOrigins.Folder, HubHolders.Folder, HubHolders.Alive, HubClock.Seconds) = (_root, _origins, _holders, _alive, _seconds);
            Directory.Delete(_folder, true);
        }

        // 훅이 가져간다. 가져간 글을 돌려준다.
        string Fetch(int host = 7)
        {
            Directory.CreateDirectory(Path.Combine(Box, "taken"));
            var all = "";
            foreach (var file in Directory.GetFiles(Box, "*.txt").OrderBy(f => f))
            {
                all += File.ReadAllText(file) + "\n";
                File.Move(file, Path.Combine(Box, "taken", host + "-" + Path.GetFileName(file)));
            }
            return all;
        }

        static string Notice(string text, string summary = "Stop hook feedback") => $"<task-notification>\n<summary>{summary}</summary>\n</task-notification>\n<system-reminder>\nStop hook blocking error from command \"Stop\": {text}</system-reminder>";
        void Log(string line) => File.AppendAllText(Session, line + "\n");
        void Queue(string text, string summary = "Stop hook feedback") => Log($"{{\"type\":\"queue-operation\",\"operation\":\"enqueue\",\"content\":{MiniJson.Serialize(Notice(text, summary))}}}");
        void Idle(string text) => Log($"{{\"type\":\"user\",\"uuid\":\"{Guid.NewGuid()}\",\"origin\":{{\"kind\":\"task-notification\"}},\"message\":{{\"role\":\"user\",\"content\":{MiniJson.Serialize(Notice(text))}}},\"entrypoint\":\"claude-desktop\"}}");
        void Midway(string text) => Log($"{{\"type\":\"attachment\",\"uuid\":\"{Guid.NewGuid()}\",\"attachment\":{{\"type\":\"queued_command\",\"commandMode\":\"task-notification\",\"origin\":{{\"kind\":\"task-notification\"}},\"prompt\":{MiniJson.Serialize(Notice(text))}}},\"entrypoint\":\"claude-desktop\"}}");

        static readonly List<HubAttachment> Nothing = new List<HubAttachment>();

        [Test]
        public void 보낸_말이_대화에_들어가면_내_말로_보인다()
        {
            var chat = new HubChat(_id);
            var picture = Path.Combine(HubLink.Project, "Logs/그림.png");
            chat.Say("이것 봐 주세요 <b>&\n둘째 줄", new List<HubAttachment> { new HubAttachment { title = "오류 1개", text = "널\n\n둘째 문단" }, new HubAttachment { title = "게임 화면", image = picture } });
            Assert.AreEqual((2, HubWordState.Waiting), (chat.Items.Count, chat.Items[1].Word.State));
            Assert.IsFalse(chat.Watch());

            var text = Fetch();
            StringAssert.Contains("Logs/그림.png", text);
            Assert.IsTrue(chat.Watch());
            Assert.AreEqual(HubWordState.Taken, chat.Items[1].Word.State);
            Queue(text);
            chat.Watch();
            Assert.AreEqual(HubWordState.Queued, chat.Items[1].Word.State);

            Log("{\"type\":\"assistant\",\"uuid\":\"u1\",\"message\":{\"role\":\"assistant\",\"content\":[{\"type\":\"text\",\"text\":\"하던 일\"}]},\"entrypoint\":\"claude-desktop\"}");
            chat.Follow();
            CollectionAssert.AreEqual(new[] { "앱에서 한 말", "하던 일", "이것 봐 주세요 <b>&\n둘째 줄" }, chat.Items.Select(i => i.Text), "기다리는 말은 맨 아래에 있다");
            Midway(text);
            chat.Follow();
            chat.Watch();
            Assert.IsFalse(chat.Holding);
            Assert.IsNull(chat.Items[2].Word);
            Assert.IsEmpty(Directory.GetFiles(Box, "*", SearchOption.AllDirectories), "다 들어간 말은 남기지 않는다");

            var said = new HubChat(_id).Items[2];
            Assert.AreEqual("이것 봐 주세요 <b>&\n둘째 줄", said.Text);
            CollectionAssert.AreEqual(new[] { ("오류 1개", "널\n\n둘째 문단", ""), ("게임 화면", "", picture) }, said.Attached.Select(a => (a.title, a.text, a.image)));
        }

        [Test]
        public void 여러_말이_한꺼번에_들어가도_저마다_보인다()
        {
            var chat = new HubChat(_id);
            chat.Say("하나", Nothing);
            chat.Say("", new List<HubAttachment> { new HubAttachment { title = "기록", text = "둘" } });
            Idle(Fetch());
            chat.Follow();
            chat.Watch();
            Assert.IsFalse(chat.Holding);
            CollectionAssert.AreEqual(new[] { "앱에서 한 말", "하나", "" }, chat.Items.Select(i => i.Text));
            Assert.AreEqual("둘", chat.Items[2].Attached.Single().text);
        }

        [Test]
        public void 가져가지_않은_말은_창을_새로_불러와도_남고_거둘_수_있다()
        {
            new HubChat(_id).Say("기다리는 말", Nothing);
            var chat = new HubChat(_id);
            Assert.AreEqual("기다리는 말", chat.Items.Last().Text);
            Assert.IsTrue(chat.Take(chat.Items.Last()));
            Assert.IsEmpty(Directory.GetFiles(Box, "*", SearchOption.AllDirectories));
            chat.Say("가져간 말", Nothing);
            Fetch();
            Assert.IsFalse(chat.Take(chat.Items.Last()), "이미 가져간 것은 거두지 못한다");
            Assert.IsTrue(chat.Holding);
        }

        [Test]
        public void 읽기_전에_앱이_꺼지면_다시_넣고_읽은_것은_다시_넣지_않는다()
        {
            var chat = new HubChat(_id);
            chat.Say("하나", Nothing);
            var text = Fetch(7);
            chat.Watch();
            _dead.Add(7);
            chat.Watch();
            Assert.AreEqual(HubWordState.Waiting, chat.Items.Last().Word.State);
            Assert.AreEqual(text, Fetch(8), "같은 말을 다시 적었다");
            Idle(text);
            _dead.Add(8);
            chat.Watch();
            Assert.IsFalse(chat.Holding);
            Assert.IsEmpty(Directory.GetFiles(Box, "*.txt"));
        }

        [Test]
        public void 들어간_흔적이_없으면_스스로_다시_보내지_않고_개발자가_정한다()
        {
            var chat = new HubChat(_id);
            chat.Say("하나", Nothing);
            Fetch();
            chat.Watch();
            _now += 60;
            chat.Watch();
            var item = chat.Items.Last();
            Assert.AreEqual((HubWordState.Taken, 60.0), (item.Word.State, item.Word.For));
            Assert.IsEmpty(Directory.GetFiles(Box, "*.txt"));
            chat.Again(item);
            Assert.AreEqual((HubWordState.Waiting, 1), (item.Word.State, Directory.GetFiles(Box, "*.txt").Length));
            Fetch();
            Assert.IsTrue(chat.Take(item, true));
            Assert.IsFalse(chat.Holding);
        }

        [Test]
        public void 깨우지_못한_말은_앱에서_말해야_읽힌다고_안다()
        {
            var chat = new HubChat(_id);
            chat.Say("하나", Nothing);
            var text = Fetch();
            Queue(text, "Stop hook feedback (started no turn: hook wake limit reached)");
            chat.Watch();
            Assert.AreEqual(HubWordState.Stuck, chat.Items.Last().Word.State);
            Idle(text);
            chat.Watch();
            Assert.IsFalse(chat.Holding);
        }

        [Test]
        public void 훅이_기다리고_있는지_안다()
        {
            Assert.IsFalse(HubSay.Listening(_id));
            Directory.CreateDirectory(Box);
            File.WriteAllText(Path.Combine(Box, "ear"), "123 7\n");
            Assert.IsTrue(HubSay.Listening(_id));
            _dead.Add(7);
            Assert.IsFalse(HubSay.Listening(_id));
            File.WriteAllText(Path.Combine(Box, "ear"), "123 1\n");
            Assert.IsTrue(HubSay.Listening(_id), "윈도우에서는 누구의 것인지 모른다");
        }

        // ── 모드가 넣는 길 ────────────────────────────────────

        long _used = 100;

        // 모드가 알려 온다. 받아 간 시킨 것들을 돌려준다.
        List<(string id, string text)> Mod(params object[] done) =>
            HubChat.List((Dictionary<string, object>)MiniJson.Deserialize(HubLine.Reported(HubChat.Obj("session", _id, "model", "claude-opus-5-6", "can", new List<object> { "stop", "say" }, "me", 1.0, "used", (double)_used, "limits", new List<object>(), "limitsAt", 0.0, "done", done.ToList()))), "orders")
                .OfType<Dictionary<string, object>>().Where(o => HubChat.Str(o, "do") == "say").Select(o => (HubChat.Str(o, "id"), HubChat.Str(o, "to"))).ToList();
        static object Ended(string id, string why = "") => HubChat.Obj("id", id, "why", why);
        const string Mine = "\"origin\":{\"kind\":\"plugin\",\"name\":\"hub-link\",\"asUser\":true}";
        void Entered(string text) => Log($"{{\"type\":\"user\",\"uuid\":\"{Guid.NewGuid()}\",{Mine},\"message\":{{\"role\":\"user\",\"content\":{MiniJson.Serialize(text)}}},\"entrypoint\":\"claude-desktop\"}}");
        void EnteredMidway(string text) => Log($"{{\"type\":\"attachment\",\"uuid\":\"{Guid.NewGuid()}\",\"attachment\":{{\"type\":\"queued_command\",\"commandMode\":\"prompt\",\"source_uuid\":\"{Guid.NewGuid()}\",{Mine},\"prompt\":{MiniJson.Serialize(text)}}},\"entrypoint\":\"claude-desktop\"}}");
        int Files => Directory.Exists(Box) ? Directory.GetFiles(Box, "*.txt").Length : 0;
        void Silent()   // 앱의 소식이 끊긴 지 6초
        {
            if (HubLine.Of(_id) != null) HubLine.Of(_id).At = DateTime.UtcNow.AddSeconds(-6);
            if (HubLine.Ordered(_id, "say") != null) HubLine.Ordered(_id, "say").At = DateTime.UtcNow.AddSeconds(-6);
            HubLine.Look(new List<HubHolder>());
        }

        [Test]
        public void 모드가_있으면_앱에서_친_말처럼_넣고_한_번만_보인다([Values] bool midway, [Values] bool watchFirst)
        {
            Mod();
            var chat = new HubChat(_id);
            var picture = Path.Combine(HubLink.Project, "Logs/그림.png");
            chat.Say("이것 봐 주세요\n둘째 줄", new List<HubAttachment> { new HubAttachment { title = "오류 1개", text = "널\n\n둘째 문단" }, new HubAttachment { title = "게임 화면", image = picture } });
            Assert.AreEqual((0, HubWordState.Waiting), (Files, chat.Items[1].Word.State));
            var order = Mod().Single();
            Assert.AreEqual("이것 봐 주세요\n둘째 줄\n\n[붙임: 오류 1개]\n널\n\n둘째 문단\n\n[붙임: 게임 화면]\nLogs/그림.png", order.text, "앱에는 개발자가 쓴 글이 그대로 간다");
            chat.Watch();
            Assert.AreEqual(HubWordState.Queued, chat.Items[1].Word.State);
            Assert.IsFalse(chat.Take(chat.Items[1]), "이미 가져간 것은 거두지 못한다");
            Assert.AreEqual(order.id, Mod().Single().id, "했다는 말이 올 때까지 같은 이름으로 다시 싣는다");
            Assert.AreEqual(0, Mod(Ended(order.id)).Count);
            chat.Watch();
            Assert.IsTrue(chat.Holding, "기록에 적힌 줄을 볼 때까지 기다린다");

            if (midway) EnteredMidway(order.text); else Entered(order.text);
            if (watchFirst) chat.Watch();
            chat.Follow();
            chat.Watch();
            Assert.IsFalse(chat.Holding);
            foreach (var seen in new[] { chat, new HubChat(_id) })
            {
                Assert.AreEqual(2, seen.Items.Count);
                Assert.IsNull(seen.Items[1].Word);
                Assert.AreEqual("이것 봐 주세요\n둘째 줄", seen.Items[1].Text);
                CollectionAssert.AreEqual(new[] { ("오류 1개", "널\n\n둘째 문단", ""), ("게임 화면", "", picture) }, seen.Items[1].Attached.Select(a => (a.title, a.text, a.image)));
            }
            Assert.IsEmpty(Directory.GetFiles(Box, "*", SearchOption.AllDirectories));
        }

        [Test]
        public void 같은_글을_잇달아_보내도_한_줄이_한_말이다()
        {
            Entered("응");
            Mod();
            var chat = new HubChat(_id);
            chat.Say("응", Nothing);
            chat.Say("응", Nothing);
            chat.Watch();
            Assert.AreEqual(2, chat.Items.Count(i => i.Word != null), "전에 한 같은 말을 지금 것으로 알지 않는다");
            var orders = Mod();
            Assert.AreEqual(2, orders.Select(o => o.id).Distinct().Count());
            Entered("응");
            chat.Watch();
            chat.Follow();
            Assert.AreEqual((4, 1), (chat.Items.Count, chat.Items.Count(i => i.Word != null)));
            chat = new HubChat(_id);
            Assert.AreEqual((4, 1), (chat.Items.Count, chat.Items.Count(i => i.Word != null)), "창을 새로 불러와도 남은 하나는 아직 들어가지 않은 것이다");
            Entered("응");
            chat.Follow();
            chat.Watch();
            Assert.AreEqual((4, false), (chat.Items.Count, chat.Holding));
        }

        [Test]
        public void 소식이_끊기면_같은_이름으로_다시_시켜_두_번_들어가지_않게_한다()
        {
            Mod();
            var chat = new HubChat(_id);
            chat.Say("하나", Nothing);
            var first = Mod().Single();
            chat.Watch();
            Silent();
            chat = new HubChat(_id);
            Assert.AreEqual(HubWordState.Taken, chat.Items.Last().Word.State);
            Assert.AreEqual(0, Files, "받아 간 앱이 켜져 있는 동안은 다른 길로 보내지 않는다");
            Mod();
            chat.Watch();
            Assert.AreEqual(first, Mod().Single());
        }

        [Test]
        public void 받아_간_앱이_꺼졌으면_다시_보낸다()
        {
            Directory.CreateDirectory(HubHolders.Folder);
            File.WriteAllText(Path.Combine(HubHolders.Folder, "7.json"), MiniJson.Serialize(HubChat.Obj("pid", 7.0, "sessionId", _id, "cwd", HubLink.Project, "entrypoint", "claude-desktop", "status", "busy")));
            Mod();
            var chat = new HubChat(_id);
            chat.Say("하나", Nothing);
            chat.Say("둘", Nothing);
            var orders = Mod();
            chat.Watch();
            Entered("하나");
            _dead.Add(7);
            foreach (var _ in orders) Silent();
            chat.Watch();
            chat.Watch();
            CollectionAssert.AreEqual(new[] { "둘" }, chat.Items.Where(i => i.Word != null).Select(i => i.Text), "꺼지기 직전에 들어간 말은 다시 보내지 않는다");
            Assert.AreEqual(1, Files, "모드가 없으니 훅에 맡긴다");
        }

        [Test]
        public void 받아_가지_않으면_훅에_맡기고_모드가_켜지면_도로_옮긴다()
        {
            Mod();
            var chat = new HubChat(_id);
            chat.Say("하나", Nothing);
            Silent();
            chat.Watch();
            Assert.AreEqual(1, Files);
            chat.Say("둘", Nothing);
            Assert.AreEqual(2, Files);
            Mod();
            chat.Watch();
            Assert.AreEqual(0, Files);
            CollectionAssert.AreEqual(new[] { "하나", "둘" }, Mod().Select(o => o.text), "보낸 차례대로");
        }

        [Test]
        public void 앱이_받지_않은_말은_스스로_다시_보내지_않는다()
        {
            Mod();
            var chat = new HubChat(_id);
            chat.Say("하나", Nothing);
            var first = Mod().Single();
            Mod(Ended(first.id, "거절"));
            chat.Watch();
            chat.Watch();
            Assert.AreEqual((HubWordState.Refused, 0, 0), (chat.Items.Last().Word.State, Files, Mod().Count));
            chat.Again(chat.Items.Last());
            Assert.AreNotEqual(first.id, Mod().Single().id, "다시 보내는 것은 새 이름이라야 모드가 넣는다");
        }

        [Test]
        public void 앱에서_멈춘_대화면_쥐고_있다가_사람이_말하면_차례대로_보낸다()
        {
            _used = 100;
            Mod();
            var chat = new HubChat(_id);
            chat.Say("하나", Nothing);
            const string Why = "Error: the session was stopped and nobody has sent input since";
            var first = Mod().Single();
            Mod(Ended(first.id, Why));
            chat.Watch();
            chat.Say("둘", Nothing);
            Mod(Ended(Mod().Single().id, Why));
            chat.Watch();
            chat.Watch();
            Assert.IsTrue(chat.Items.Where(i => i.Word != null).All(i => i.Word.State == HubWordState.Stuck));
            Assert.AreEqual((0, 0), (Files, Mod().Count), "사람이 말하기 전에는 다시 보내지 않는다");
            chat = new HubChat(_id);
            chat.Watch();
            Assert.AreEqual((0, 0), (Files, Mod().Count), "창을 새로 불러와도 같다");
            chat.Say("셋", Nothing);
            Mod(Ended(Mod().Single().id, Why));
            chat.Watch();
            Assert.IsTrue(chat.Take(chat.Items.Last()), "쥐고 있는 말은 거둘 수 있다");
            _used = 200;   // 사람이 앱에서 말해 새 답이 시작됐다
            Mod();
            chat.Watch();
            var again = Mod();
            CollectionAssert.AreEqual(new[] { "하나", "둘" }, again.Select(o => o.text));
            CollectionAssert.DoesNotContain(again.Select(o => o.id), first.id, "새 이름이라야 모드가 다시 넣는다");
        }

        [Test]
        public void 빗금으로_시작하는_말과_가져가기_전에_거둔_말()
        {
            Mod();
            var chat = new HubChat(_id);
            chat.Say("/usr/bin은 어디인가요", Nothing);
            Assert.AreEqual(1, Files, "앱은 모드가 보낸 '/'를 명령으로 여겨 받지 않는다");
            Assert.IsTrue(chat.Take(chat.Items.Last()));
            chat.Say("하나", Nothing);
            Assert.IsTrue(chat.Take(chat.Items.Last()));
            Assert.AreEqual((0, 0, false), (Mod().Count, Files, chat.Holding));
        }

        [Test]
        public void 인용은_누가_언제_한_말인지와_기록의_자리를_함께_보낸다()
        {
            var time = new DateTime(2026, 12, 24, 3, 4, 5, DateTimeKind.Utc);
            Log($"{{\"type\":\"assistant\",\"uuid\":\"a1\",\"timestamp\":\"{time:yyyy-MM-ddTHH:mm:ss.fffZ}\",\"message\":{{\"role\":\"assistant\",\"content\":[{{\"type\":\"text\",\"text\":\"답입니다\"}}]}},\"entrypoint\":\"claude-desktop\"}}");
            var chat = new HubChat(_id);
            var answer = chat.Items.Last();
            Assert.AreEqual(("a1", time.ToLocalTime()), (answer.Record, answer.When));

            var quote = HubSay.Quote(new[] { (answer, "답입니다\n둘째 [줄]"), (new HubItem { Kind = HubItemKind.User }, "아직 적히지 않은 말") }, _id);
            Assert.AreEqual((true, "인용 · 답입니다"), (HubSay.IsQuote(quote), quote.title));
            StringAssert.StartsWith($"AI의 말 · {time.ToLocalTime():yyyy-MM-dd HH:mm} · 기록 번호 a1\n> 답입니다\n> 둘째 [줄]\n\n개발자의 말 · 아직 기록에 적히지 않음\n> 아직 적히지 않은 말", quote.text);
            StringAssert.Contains(HubOrigins.FileOf(_id), quote.text);
            Assert.AreEqual("답입니다\n둘째 [줄]\n아직 적히지 않은 말", HubSay.Quoted(quote), "화면에는 고른 글만 보인다");

            var (text, attached) = HubSay.Split(HubSay.Body("왜 이런가요?", new List<HubAttachment> { quote }));
            Assert.AreEqual(("왜 이런가요?", 1, true), (text.Trim(), attached.Count, HubSay.IsQuote(attached[0])));
            Assert.AreEqual(quote.text, attached[0].text.Trim());
        }

        [Test]
        public void 인용에_든_대괄호와_붙임_표시도_그대로_오간다()
        {
            var quote = HubSay.Quote(new[] { ((HubItem)null, "[파일](Logs/a.txt)을 [붙임: 그림]\n[붙임: 둘째]\n처럼") }, "");
            var (_, attached) = HubSay.Split(HubSay.Body("", new List<HubAttachment> { quote }));
            Assert.AreEqual((1, quote.title), (attached.Count, attached[0].title));
            StringAssert.StartsWith("대화에서", quote.text);
        }

        [Test]
        public void 아주_긴_인용은_가운데를_줄인다()
        {
            var quote = HubSay.Quote(new[] { ((HubItem)null, new string('가', 9000) + "끝") }, "");
            Assert.Less(quote.text.Length, 3200);
            StringAssert.Contains("줄임", quote.text);
            StringAssert.Contains("끝", quote.text);
        }

        [Test]
        public void 붙인_그림은_작게_줄여_모드가_찾을_이름으로_둔다()
        {
            Assert.AreEqual("b06a63d6.png", Path.GetFileName(HubThumb.PathOf(Path.Combine(HubLink.Project, "Logs/그림.png"))), "모드의 셈(Tools~/hub-link/register.test.ts)과 같다");
            var big = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            big.SetPixels32(Enumerable.Repeat(new Color32(200, 40, 90, 255), 1600 * 900).ToArray());
            var path = Path.Combine(_folder, "큰 그림.png");
            File.WriteAllBytes(path, big.EncodeToPNG());
            HubThumb.Make(new List<HubAttachment> { new HubAttachment { title = "큰 그림", image = path }, new HubAttachment { title = "없는 그림", image = path + ".png" }, new HubAttachment { title = "글", text = "글" } });
            Assert.IsTrue(big.LoadImage(File.ReadAllBytes(HubThumb.PathOf(path))));
            Assert.LessOrEqual(big.width * big.height, 150000);
            Assert.AreEqual(1600f / 900, (float)big.width / big.height, 0.02f);
            var color = big.GetPixels32()[big.width * big.height / 2];
            Assert.IsTrue(Math.Abs(color.r - 200) < 4 && Math.Abs(color.g - 40) < 4 && Math.Abs(color.b - 90) < 4, color.ToString());
            UnityEngine.Object.DestroyImmediate(big);
        }
    }
}
