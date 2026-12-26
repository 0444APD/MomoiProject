using System.Collections.Generic;
using GBible.EditorTools;
using NUnit.Framework;

namespace GBible.Tests
{
    // 시작 설정이 .claude/settings.json의 Stop 훅을 맞추는 규칙: 없으면 더하고, 예전 한 줄은 바꾸고, 손으로 둔 줄은 그대로.
    public class ClaudeFilesTests
    {
        static List<object> Stop(params string[] commands)
        {
            var hooks = new List<object>();
            foreach (var command in commands) hooks.Add(new Dictionary<string, object> { ["type"] = "command", ["command"] = command });
            return new List<object> { new Dictionary<string, object> { ["hooks"] = hooks } };
        }

        static string FirstCommand(List<object> stop) =>
            (string)((Dictionary<string, object>)((List<object>)((Dictionary<string, object>)stop[0])["hooks"])[0])["command"];

        [Test]
        public void 훅이_없으면_더한다()
        {
            var stop = new List<object>();
            Assert.IsTrue(ClaudeFiles.WithHook(stop));
            Assert.AreEqual(ClaudeFiles.HookCommand, FirstCommand(stop));
            Assert.IsFalse(ClaudeFiles.WithHook(stop), "두 번째는 그대로");
        }

        [Test]
        public void 예전_PowerShell_한_줄은_새_줄로_바꾼다()
        {
            var stop = Stop("powershell -NoProfile -ExecutionPolicy Bypass -File .claude/hooks/compile-check.ps1");
            Assert.IsTrue(ClaudeFiles.WithHook(stop));
            Assert.AreEqual(1, stop.Count, "더하지 않고 바꾼다");
            Assert.AreEqual(ClaudeFiles.HookCommand, FirstCommand(stop));
        }

        [Test]
        public void 손으로_고친_줄은_그대로_둔다()
        {
            var stop = Stop("bash ./tools/compile-check.sh --quiet");
            Assert.IsFalse(ClaudeFiles.WithHook(stop));
            Assert.AreEqual("bash ./tools/compile-check.sh --quiet", FirstCommand(stop));
        }

        [Test]
        public void 통합_모니터의_말을_받는_훅을_더하고_다른_설정은_그대로_둔다()
        {
            var root = (Dictionary<string, object>)MiniJson.Deserialize("{\"permissions\":{\"allow\":[\"Read\"]},\"hooks\":{\"Stop\":[{\"hooks\":[{\"type\":\"command\",\"command\":\"sh mine.sh\"}]}],\"PreToolUse\":[]}}");
            Assert.IsTrue(ClaudeFiles.WithHooks(root));
            var hooks = (Dictionary<string, object>)root["hooks"];
            Assert.AreEqual("sh mine.sh", FirstCommand((List<object>)hooks["Stop"]));
            Assert.AreEqual(3, ((List<object>)hooks["Stop"]).Count, "손으로 둔 것 · 컴파일 검사 · 말 받기");
            foreach (var name in new[] { "SessionStart", "UserPromptSubmit", "PostToolUse", "Stop", "StopFailure" }) StringAssert.Contains("hub-say.sh", MiniJson.Serialize(hooks[name]));
            StringAssert.Contains("\"async\":true,\"asyncRewake\":true", MiniJson.Serialize(hooks["SessionStart"]));
            StringAssert.Contains("hub-ask.sh", MiniJson.Serialize(hooks["PermissionRequest"]));
            Assert.IsTrue(hooks.ContainsKey("PreToolUse") && root.ContainsKey("permissions"));
            Assert.IsFalse(ClaudeFiles.WithHooks(root), "두 번째는 그대로");
        }
    }
}
