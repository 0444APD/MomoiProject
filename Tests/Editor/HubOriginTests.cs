// 세션 파일 읽기 · 대화 이어 보이기 · 누가 켜 두었나.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GBible.EditorTools;
using NUnit.Framework;

namespace GBible.Tests
{
    public sealed class HubOriginTests
    {
        string _folder, _old;

        [SetUp]
        public void SetUp()
        {
            _old = HubOrigins.Folder;
            _folder = HubOrigins.Folder = Path.Combine(Path.GetTempPath(), "hub-origins-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
        }

        [TearDown]
        public void TearDown()
        {
            HubOrigins.Folder = _old;
            Directory.Delete(_folder, true);
        }

        string Write(string id, int minutesAgo, params string[] lines)
        {
            var file = Path.Combine(_folder, id + ".jsonl");
            File.WriteAllText(file, string.Join("\n", lines) + "\n");
            File.SetLastWriteTime(file, DateTime.Now.AddMinutes(-minutesAgo));
            return file;
        }

        static string Mine(string text, string more = "") => $"{{\"type\":\"user\",\"message\":{{\"role\":\"user\",\"content\":[{{\"type\":\"text\",\"text\":\"{text}\"}}]}}{more},\"entrypoint\":\"claude-desktop\"}}";
        static string Answer(string text, string more = "") => $"{{\"type\":\"assistant\",\"message\":{{\"role\":\"assistant\",\"content\":[{{\"type\":\"text\",\"text\":\"{text}\"}}]}}{more},\"entrypoint\":\"claude-desktop\"}}";
        static string Title(string kind, string field, string text) => $"{{\"type\":\"{kind}\",\"{field}\":\"{text}\",\"sessionId\":\"x\"}}";

        [Test]
        public void 최근_것부터_찾고_창_없이_돌린_자동_작업은_뺀다()
        {
            Write("app", 30, Mine("안녕"), Title("ai-title", "aiTitle", "지은 제목"), Title("custom-title", "customTitle", "내가 붙인 제목"));
            Write("terminal", 5, Mine("안녕").Replace("claude-desktop", "cli"), Title("last-prompt", "lastPrompt", "마지막 말"));
            Write("robot", 1, Mine("자동 작업").Replace("claude-desktop", "sdk-cli"), Title("last-prompt", "lastPrompt", "자동 작업"));
            Write("empty", 0, "{\"type\":\"mode\"}");
            var list = HubOrigins.List();
            CollectionAssert.AreEqual(new[] { "terminal", "app" }, list.Select(o => o.id));
            Assert.AreEqual("마지막 말", list[0].title);
            Assert.AreEqual("터미널", list[0].place);
            Assert.AreEqual("내가 붙인 제목", list[1].title);
            Assert.AreEqual("Claude 앱", list[1].place);
        }

        [Test]
        public void 끝에_아주_긴_줄이_있어도_제목을_찾는다()
        {
            Write("big", 0, Mine("안녕"), Title("custom-title", "customTitle", "제목"), Mine(new string('가', 400000)));
            Assert.AreEqual("제목", HubOrigins.List().Single().title);
            Assert.AreEqual(("제목", ""), (HubOrigins.TitleOf("big"), HubOrigins.TitleOf("없는 것")));
        }

        static string Tool(string id, string name, string input = "{}") => Answer("x").Replace("{\"type\":\"text\",\"text\":\"x\"}", $"{{\"type\":\"tool_use\",\"id\":\"{id}\",\"name\":\"{name}\",\"input\":{input}}}");
        static string Done(string id, string text, string more = "") => Mine("x", more).Replace("{\"type\":\"text\",\"text\":\"x\"}", $"{{\"type\":\"tool_result\",\"tool_use_id\":\"{id}\",\"content\":\"{text}\"}}");
        static string Text(Dictionary<string, object> heard) => HubChat.Str(heard, "kind") == "user" ? HubChat.Str((Dictionary<string, object>)HubChat.List(heard, "content")[0], "text") : HubChat.Str(heard, "text");

        static List<Dictionary<string, object>> All(string file) => HubOrigins.Read(file, 0, long.MaxValue, out _, out _);

        [Test]
        public void 질문을_문서에_가장_먼저_적은_대화를_찾는다()
        {
            const string path = "Docs/OpenQuestions.md";
            string Edit(string text, string time) => Tool("t", "Bash", "{\"command\":" + MiniJson.Serialize($"cat >> {path} <<E\n{text}\nE") + "}").Replace("\"entrypoint\"", $"\"timestamp\":\"2026-12-24T{time}.000Z\",\"entrypoint\"");
            Dictionary<string, string> Find(params string[] titles) => HubAskers.Find(_folder, path, titles);
            var asker = Write("asker", 30, Mine("안녕"), Mine(new string('가', 3000000)), Edit("## 1. \"따옴표\"가 있는 물음", "01:00:00"), Edit("## 2. 둘째 물음", "01:05:00"));
            Write("other", 0,
                Done("t", $"{path} 1. 따옴표가 있는 물음 3. 셋째 물음"),                       // 읽기만 했다
                Edit("답을 옮기고 2. 둘째 물음을 지움", "02:00:00"),                              // 나중에 고쳤다
                Tool("t", "Bash", "{\"command\":\"echo 셋째 물음\"}"));                          // 질문 문서가 아니다
            var found = Find("\"따옴표\"가 있는 물음", "둘째 물음", "셋째 물음");
            Assert.AreEqual(("asker", "asker", false), (found["\"따옴표\"가 있는 물음"], found["둘째 물음"], found.ContainsKey("셋째 물음")));

            // 그 뒤에 적힌 것은 이어서 읽는다. 다 적히지 않은 줄은 다음에 읽는다.
            var line = Edit("## 3. 셋째 물음", "03:00:00") + "\n";
            File.AppendAllText(asker, line.Substring(0, line.Length - 5));
            Assert.AreEqual(0, Find("셋째 물음").Count);
            File.AppendAllText(asker, line.Substring(line.Length - 5));
            Assert.AreEqual("asker", Find("셋째 물음")["셋째 물음"]);

            // 대화를 복사해 이어 가면 나중에 쓴 쪽이 받고, 그것을 지우면 앞의 것이 받는다.
            var copy = Path.Combine(_folder, "copy.jsonl");
            File.Copy(asker, copy);
            File.SetLastWriteTime(asker, DateTime.Now.AddMinutes(-20));
            File.SetLastWriteTime(copy, DateTime.Now);
            Assert.AreEqual("copy", Find("둘째 물음")["둘째 물음"]);
            File.Delete(copy);
            Assert.AreEqual("asker", Find("둘째 물음")["둘째 물음"]);
        }

        [Test]
        public void 사람의_말과_한_일만_추린다()
        {
            var file = Write("app", 0,
                Mine("둘째 말"), Answer("찾아보겠습니다"), Tool("t1", "Read"), Done("t1", "결과"), Answer("둘째 답"),
                Mine("도우미의 말", ",\"isSidechain\":true"), Mine("알림", ",\"origin\":{\"kind\":\"task-notification\"}"), Mine("<command-name>/x</command-name>"), Mine("<command-name>/effort</command-name>", ",\"origin\":{\"kind\":\"plugin\",\"name\":\"hub-link\"}"),
                "{\"type\":\"api-request-blob\",\"entrypoint\":\"claude-desktop\"}",
                "{\"type\":\"attachment\",\"attachment\":{\"type\":\"queued_command\",\"commandMode\":\"prompt\",\"prompt\":\"도중에 한 말\",\"source_uuid\":\"u1\",\"origin\":{\"kind\":\"human\"}},\"uuid\":\"u2\",\"entrypoint\":\"claude-desktop\"}",
                Mine("[Request interrupted by user]"), "{ 깨진 줄");
            var all = All(file);
            CollectionAssert.AreEqual(new[] { "user", "text", "tool", "done", "text", "user", "stopped" }, all.Select(h => HubChat.Str(h, "kind")));
            Assert.AreEqual("도중에 한 말", Text(all[5]));
            Assert.AreEqual("u1", HubChat.Str(all[5], "id"), "보낼 때의 이름으로 안다");
        }

        [Test]
        public void 뒤에서부터_덩어리로_읽어_처음까지_빠짐없이_잇는다()
        {
            var lines = new List<string>();
            for (int i = 0; i < 40; i++) lines.AddRange(new[] { Mine("말 " + i), Tool("t" + i, "Read"), Done("t" + i, new string('가', i % 7 == 0 ? 90000 : 10)), Answer("답 " + i) });
            var file = Write("app", 0, lines.ToArray());
            var said = new List<string>();
            long before = long.MaxValue, top;
            var turns = 0;
            do
            {
                var part = HubOrigins.Back(file, before, 11, 1 << 23, out top, out var to);
                if (turns++ == 0) Assert.AreEqual(new FileInfo(file).Length, to);
                Assert.That(part.Count(h => HubChat.Str(h, "kind") != "done"), Is.InRange(1, 13));
                Assert.That(HubChat.Str(part[0], "kind"), Is.EqualTo("user").Or.EqualTo("text"), "도구 일의 한가운데서 자르지 않는다");
                said.InsertRange(0, part.Where(h => HubChat.Str(h, "kind") != "done").Select(h => HubChat.Str(h, "kind") + Text(h)));
                before = top;
            } while (top > 0 && turns < 100);
            CollectionAssert.AreEqual(All(file).Where(h => HubChat.Str(h, "kind") != "done").Select(h => HubChat.Str(h, "kind") + Text(h)), said);
        }

        [Test]
        public void 덩어리보다_긴_줄이_있어도_멈추지_않는다()
        {
            var file = Write("app", 0, Mine("앞"), Answer(new string('나', 700000)), Tool("t", "Read"), "{\"type\":\"api-request-blob\",\"x\":\"" + new string('x', 3000000) + "\"}", Answer("뒤"));
            var all = HubOrigins.Back(file, long.MaxValue, 80, 1 << 24, out var top, out _);
            CollectionAssert.AreEqual(new[] { "user", "text", "tool", "text" }, all.Select(h => HubChat.Str(h, "kind")));
            Assert.AreEqual(0, top);
            Assert.AreEqual("뒤", Text(HubOrigins.Back(file, long.MaxValue, 80, 1 << 20, out top, out _).Single()), "거슬러 읽는 끝이 있다");
            Assert.Greater(top, 0);
        }

        [Test]
        public void 사람의_말에서_몰래_덧붙은_글은_떼고_붙여_넣은_글은_보인다()
        {
            var file = Write("app", 0, Mine("셋째 말<system-reminder>몰래</system-reminder>", ",\"origin\":{\"kind\":\"human\"}"), Mine("<pasted_content id=1>붙인 글</pasted_content id=1>", ",\"origin\":{\"kind\":\"human\"}"));
            CollectionAssert.AreEqual(new[] { "셋째 말", "붙인 글" }, All(file).Select(Text));
        }

        [Test]
        public void 일하는_사이의_진행_설명은_보이고_그_밖의_생각은_보이지_않는다()
        {
            // 앞의 둘은 실제 서명의 앞머리, 셋째는 앱이 줄여 적은 서명.
            const string narration = "CAQSiQcKEQgkGAI4AUIJbmFycmF0aW9uEgzPODy9wKZKBm3/5AcaDMoMJ82B", thinking = "CAQSxxsKEAgkGAI4AUIIdGhpbmtpbmcSDJaflGX7tG3ogtcKsRoMAmwbJatF", cut = "Eg0KC0IJbmFycmF0aW9u";
            string Thought(string text, string signature, string shown = "summarized") => Answer("x", $",\"thinkingDisplay\":\"{shown}\"")
                .Replace("{\"type\":\"text\",\"text\":\"x\"}", $"{{\"type\":\"thinking\",\"thinking\":\"{text}\",\"signature\":\"{signature}\"}}");
            var file = Write("app", 0, Thought("", narration), Thought("하나", narration), Thought("속생각", thinking), Thought("둘", narration, "updates"), Thought("셋", cut), Thought("서명 없음", ""), Thought("깨진 서명", "%%%%"));
            CollectionAssert.AreEqual(new[] { "하나", "둘", "셋" }, All(file).Select(Text));
        }

        [Test]
        public void 새로_적힌_다_적힌_줄만_이어_읽는다()
        {
            var file = Write("app", 0, Mine("첫 말"));
            Assert.AreEqual(1, HubOrigins.Read(file, 0, long.MaxValue, out _, out var at).Count);
            Assert.AreEqual(0, HubOrigins.Read(file, at, long.MaxValue, out _, out var same).Count);
            Assert.AreEqual(at, same);
            var half = Answer("한글로 쓴 답");
            File.AppendAllText(file, half.Substring(0, 60));
            Assert.AreEqual(0, HubOrigins.Read(file, at, long.MaxValue, out _, out at).Count, "아직 다 적히지 않은 줄은 기다린다");
            File.AppendAllText(file, half.Substring(60) + "\n");
            Assert.AreEqual("한글로 쓴 답", Text(HubOrigins.Read(file, at, long.MaxValue, out _, out at).Single()));
            Assert.AreEqual(new FileInfo(file).Length, at);
        }

        static string At(string line, string entry, string uuid, string time) => line.Replace("claude-desktop\"}", $"{entry}\",\"uuid\":\"{uuid}\",\"timestamp\":\"{time}\"}}");
        const string A = "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa", B = "bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb";

        [Test]
        public void 이_프로젝트의_대화를_켜_둔_곳을_안다()
        {
            var (oldFolder, oldAlive) = (HubHolders.Folder, HubHolders.Alive);
            HubHolders.Folder = _folder;
            HubHolders.Alive = pid => pid != 5;
            try
            {
                void Row(int pid, string entry, string status, string folder) => File.WriteAllText(Path.Combine(_folder, pid + ".json"),
                    $"{{\"pid\":{pid},\"sessionId\":\"s{pid}\",\"cwd\":{MiniJson.Serialize(folder)},\"entrypoint\":\"{entry}\",\"status\":\"{status}\",\"startedAt\":1797979814493}}");
                Row(1, "sdk-cli", "busy", HubLink.Project);            // 자동 작업
                Row(2, "claude-desktop", "waiting", HubLink.Project);
                Row(3, "cli", "idle", HubLink.Project + "/");
                Row(4, "claude-desktop", "busy", "/다른 프로젝트");
                Row(5, "claude-desktop", "busy", HubLink.Project);     // 이미 꺼짐
                File.WriteAllText(Path.Combine(_folder, "6.json"), "{ 쓰는 중");
                var found = HubHolders.All().OrderBy(h => h.Pid).ToList();
                CollectionAssert.AreEqual(new[] { ("s2", "Claude 앱", true, true), ("s3", "터미널", false, false) }, found.Select(h => (h.Session, h.Place, h.Busy, h.Waits)));
            }
            finally { (HubHolders.Folder, HubHolders.Alive) = (oldFolder, oldAlive); }
        }

        void InRoot(Action go)
        {
            var old = HubLink.Root;
            HubLink.Root = Path.Combine(_folder, "Hub");
            try { go(); } finally { HubLink.Root = old; }
        }

        static List<HubHolder> Host(bool busy = false, bool waits = false) => new List<HubHolder> { new HubHolder { Pid = 7, Place = "Claude 앱", Busy = busy, Waits = waits } };

        [Test]
        public void 앱에서_오가는_것이_열어_둔_대화에_그대로_이어진다() => InRoot(() =>
        {
            string C = A.Replace('a', 'c'), D = A.Replace('a', 'd');
            var file = Write("s", 0, At(Mine("내 말"), "claude-desktop", A, "2026-12-23T01:00:00Z"), At(Answer("답"), "claude-desktop", B, "2026-12-23T01:00:01Z"), Title("ai-title", "aiTitle", "제목"));
            Assert.AreEqual("s", HubLink.Session, "고른 적이 없으면 가장 최근 것");
            HubLink.Session = "s";
            var chat = new HubChat(HubLink.Session);
            CollectionAssert.AreEqual(new[] { HubItemKind.User, HubItemKind.Text }, chat.Items.Select(i => i.Kind));
            var finished = 0;
            chat.Finished += () => finished++;
            chat.See(Host(true), true);

            File.AppendAllText(file, At(Mine("앱에서 더 한 말"), "claude-desktop", C, "2026-12-23T02:00:00Z") + "\n" + Tool("t1", "Edit", "{\"file_path\":\"/a/b.cs\"}") + "\n");
            Assert.IsTrue(chat.Follow());
            Assert.IsTrue(chat.Pull());
            Assert.AreEqual("앱에서 더 한 말", chat.Items[2].Text);
            Assert.IsFalse(chat.Items[3].Done);
            Assert.AreEqual((true, "b.cs 고치는 중"), (chat.Working, chat.Doing));
            File.AppendAllText(file, Done("t1", "고쳤다") + "\n" + Tool("t2", "AskUserQuestion", "{\"questions\":[{\"question\":\"어느 쪽?\"}]}") + "\n" + At(Mine("앱에서 더 한 말"), "claude-desktop", C, "2026-12-23T02:00:00Z") + "\n");
            chat.Follow();
            chat.See(Host(true, true), true);
            Assert.IsTrue(chat.Items[3].Done);
            Assert.AreEqual(5, chat.Items.Count, "같은 줄이 다시 적혀도 한 번만 보인다");
            Assert.AreEqual((HubItemKind.Ask, HubAnswer.Waiting, false), (chat.Items[4].Kind, chat.Items[4].Answer, chat.Working));
            File.AppendAllText(file, Done("t2", "…", ",\"toolUseResult\":{\"answers\":{\"어느 쪽?\":\"왼쪽\"}}") + "\n" + At(Answer("끝"), "claude-desktop", D, "2026-12-23T02:00:09Z") + "\n");
            chat.Follow();
            chat.Follow();
            Assert.AreEqual((HubAnswer.Answered, "왼쪽", 6), (chat.Items[4].Answer, chat.Items[4].Text, chat.Items.Count));
            Assert.AreEqual(0, finished);
            chat.See(Host(), true);
            chat.See(Host(), false);
            Assert.AreEqual(1, finished, "고친 것이 있는 일이 끝나면 한 번 알린다");

            var again = new HubChat("s");
            CollectionAssert.AreEqual(chat.Items.Select(i => i.Kind + i.Text), again.Items.Select(i => i.Kind + i.Text), "창을 새로 불러와도 같다");
            Assert.AreEqual(1, chat.Items.GroupBy(i => i.Id).Max(g => g.Count()), "줄마다 이름이 다르다");
        });

        [Test]
        public void 답을_받지_못하고_끝난_선택지는_기다린다고_보이지_않는다() => InRoot(() =>
        {
            Write("s", 0, Mine("말"), Tool("t", "AskUserQuestion", "{\"questions\":[{\"question\":\"어느 쪽?\"}]}"));
            var chat = new HubChat("s");
            Assert.AreEqual(HubAnswer.Waiting, chat.Items[1].Answer);
            chat.See(new List<HubHolder>(), false);
            Assert.AreEqual(HubAnswer.Gone, chat.Items[1].Answer);
        });

        [Test]
        public void 앱에서_붙인_그림도_보인다() => InRoot(() =>
        {
            Write("s", 0, Mine("이 그림").Replace("[{\"type\":\"text\"", "[{\"type\":\"image\",\"source\":{\"type\":\"base64\",\"data\":\"AAAA\"}},{\"type\":\"text\""));
            var said = new HubChat("s").Items.Single(i => i.Kind == HubItemKind.User);
            Assert.AreEqual(("이 그림", 1), (said.Text, said.Attached.Count));
        });

        [Test]
        public void 위로_올리면_앞의_것이_붙고_내려놓으면_다시_읽는다() => InRoot(() =>
        {
            var lines = new List<string>();
            string Id(int i) => $"aaaaaaaa-aaaa-4aaa-8aaa-{i:D12}";
            for (int i = 0; i < 90; i++) { lines.Add(At(Mine("말 " + i), "claude-desktop", Id(i * 2), "2026-12-23T01:00:00Z")); lines.Add(At(Answer("답 " + i), "claude-desktop", Id(i * 2 + 1), "2026-12-23T01:00:00Z")); }
            var file = Write("s", 0, lines.ToArray());
            var chat = new HubChat("s");
            Assert.AreEqual(80, chat.Items.Count);
            Assert.AreEqual("답 89", chat.Items.Last().Text);
            void Up()
            {
                var had = chat.Items.Count;
                chat.Older();
                for (int i = 0; i < 200 && chat.Items.Count == had; i++) { System.Threading.Thread.Sleep(5); chat.Pull(); }
            }
            Up();
            Assert.AreEqual(104, chat.Items.Count, "짧은 덩어리로 붙는다");
            Assert.AreEqual("말 38", chat.Items[0].Text);
            Assert.IsFalse(chat.Trim(new HubItem { Kind = HubItemKind.User, At = 5 }), "없는 줄로는 내려놓지 않는다");
            Assert.IsTrue(chat.Trim(chat.Items.First(i => i.Text == "말 80")));
            Assert.AreEqual(20, chat.Items.Count);
            File.AppendAllText(file, lines[100] + "\n");
            chat.Follow();
            Assert.AreEqual(20, chat.Items.Count, "내려놓은 줄이 다시 적혀도 새 말로 보지 않는다");
            for (int i = 0; i < 12 && chat.Top > 0; i++) Up();
            Assert.AreEqual(0, chat.Top);
            CollectionAssert.AreEqual(Enumerable.Range(0, 90).SelectMany(i => new[] { "말 " + i, "답 " + i }), chat.Items.Select(i => i.Text));
        });

        [Test]
        public void 오래_숨겨_둔_사이_많이_밀렸으면_새로_연다() => InRoot(() =>
        {
            var file = Write("s", 0, Mine("말", ",\"uuid\":\"" + A + "\""));
            var chat = new HubChat("s");
            File.AppendAllText(file, Answer(new string('가', 700000), ",\"uuid\":\"" + B + "\"") + "\n");
            Assert.IsFalse(chat.Follow(true));
            Assert.IsTrue(chat.Follow(), "보고 있을 때는 이어 읽는다");
            Read(chat);
            Assert.AreEqual(2, chat.Items.Count, "큰 것은 뒤에서 읽고, 다 읽으면 붙는다");
        });

        // 뒤에서 읽는 것이 다 붙을 때까지.
        static void Read(HubChat chat)
        {
            for (int i = 0; i < 400 && chat.Reading; i++) { System.Threading.Thread.Sleep(5); chat.Pull(); }
            Assert.IsFalse(chat.Reading);
        }

        [Test]
        public void 뒤에서_열어도_그_자리에서_연_것과_같다() => InRoot(() =>
        {
            var file = Write("s", 0, Enumerable.Range(0, 60).SelectMany(i => new[] { Mine("말 " + i, $",\"uuid\":\"{i:00000000}-0000-0000-0000-000000000001\""), Answer("답 " + i, $",\"uuid\":\"{i:00000000}-0000-0000-0000-000000000002\"") }).ToArray());
            var here = new HubChat("s");
            var later = new HubChat("s", true);
            Assert.IsTrue(later.Opening);
            Assert.IsEmpty(later.Items);
            File.AppendAllText(file, Answer("여는 사이에 온 말", ",\"uuid\":\"" + B + "\"") + "\n");
            Assert.IsTrue(later.Follow(), "여는 중에는 기다린다");
            Read(later);
            Assert.IsTrue(later.Follow());
            Assert.IsTrue(here.Follow());
            Assert.IsNotEmpty(later.Items);
            Assert.AreEqual("여는 사이에 온 말", later.Items.Last().Text);
            CollectionAssert.AreEqual(here.Items.Select(i => i.Kind + i.Text), later.Items.Select(i => i.Kind + i.Text), "빠지거나 두 번 들어가지 않는다");
        });
    }
}
