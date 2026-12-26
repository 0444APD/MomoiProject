using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace GBible.EditorTools
{
    // Claude Code 파일: 시작 설정이 만들고, 에디터를 열 때마다 패키지 경로·템플릿이 바뀌었으면 다시 맞춘다.
    //   CLAUDE.md                          — 표시한 칸(MomoiProject:begin~end)만 다시 쓴다. 칸 밖에 사람이 쓴 것은 그대로.
    //                                        상시 목차(AI/Index.md) 하나를 @가져오기로 불러온다(패키지 경로는 설치 방식마다 달라 여기서 채운다).
    //   .claude/hooks/compile-check.sh · .ps1 — 컴파일 검사(패키지 Tools~에서 복사 — .sh가 macOS는 스스로, Windows는 .ps1로 돈다)
    //   .claude/hooks/hub-say.sh           — 통합 모니터에서 보낸 말을 열려 있는 대화에 넣는다(Editor/Hub/HubSay.cs)
    //   .claude/hooks/hub-ask.sh           — 허락 · 선택지의 물음을 통합 모니터에도 띄운다(Editor/Hub/HubLine.cs)
    //   .claude/skills/hub-link/           — 통합 모니터에서 말 넣기 · 멈추기 · 모델과 노력 · 사용량 · 새 대화(모드 — 대화가 열릴 때 스스로 켜진다)
    //   .claude/settings.json              — 위 세 훅의 줄(이미 있으면 그대로, 예전 PowerShell 한 줄은 새 줄로 바꾼다, 다른 설정은 건드리지 않는다)
    //   Docs/PlanningSpec.md               — 기획 명세서 양식(없을 때만)
    //   Docs/Decisions.md                  — 결정 기록(없을 때만, AI/Start/Common.md 3절)
    //   Inbox/                             — 밖에서 가져온 파일을 담는 폴더(AI/Modules/Testing-Assets.md 7절). 든 것은 저장소에 올리지 않는다
    // 템플릿: 패키지 Documentation~/AI/Templates({{GBIBLE}} = 프로젝트에서 본 패키지 경로).
    public static class ClaudeFiles
    {
        const string BeginMark = "<!-- MomoiProject:begin";
        const string Begin = "<!-- MomoiProject:begin — 시작 설정이 다시 쓰는 칸. 이 칸 밖에 적은 것은 그대로 둔다. -->";
        const string End = "<!-- MomoiProject:end -->";
        public const string HookScript = ".claude/hooks/compile-check.sh";
        public const string HookScriptWindows = ".claude/hooks/compile-check.ps1";
        // Claude Code는 훅을 macOS에서 sh, Windows에서 Git Bash로 돌린다 — 한 줄로 두 OS를 맞춘다(.sh가 OS를 보고 갈린다).
        // 경로는 프로젝트 폴더에서(세션이 하위 폴더에 있어도 돈다).
        public const string HookCommand = "sh \"$CLAUDE_PROJECT_DIR/.claude/hooks/compile-check.sh\"";
        public const string SayScript = ".claude/hooks/hub-say.sh";
        public const string SayCommand = "sh \"$CLAUDE_PROJECT_DIR/.claude/hooks/hub-say.sh\"";
        // 대화가 열릴 때 · 말할 때 · 도구를 쓴 뒤 · 답이 끝날 때(오류로 끝날 때도) 기다리기 시작한다. 이미 기다리는 것이 있으면 스크립트가 바로 끝난다(0.005초).
        static readonly string[] SayEvents = { "SessionStart", "UserPromptSubmit", "PostToolUse", "Stop", "StopFailure" };
        public const string AskScript = ".claude/hooks/hub-ask.sh";
        public const string AskCommand = "sh \"$CLAUDE_PROJECT_DIR/.claude/hooks/hub-ask.sh\"";
        static readonly string[] LinkFiles = { ".claude-plugin/plugin.json", "hooks/hooks.json", "hooks/register.ts" };
        // 예전 한 줄(0.8.0까지 — Windows 전용, macOS에서는 돌지 않았다). 있으면 새 줄로 바꾼다.
        static readonly string[] OldHookCommands =
        {
            "powershell -NoProfile -ExecutionPolicy Bypass -File .claude/hooks/compile-check.ps1",
            "sh .claude/hooks/compile-check.sh",
        };

        static string ProjectRoot => Path.GetDirectoryName(Application.dataPath);

        // 패키지 폴더(절대 경로). 패키지가 아니라 Assets 안에 두었으면 이 파일에서 거슬러 찾는다.
        static string PackageRoot()
        {
            var info = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(ClaudeFiles).Assembly);
            if (info != null && Directory.Exists(info.resolvedPath)) return info.resolvedPath;
            var here = AssetDatabase.FindAssets("t:Script ClaudeFiles").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => p.EndsWith("/ClaudeFiles.cs"));
            if (here == null) return null;
            var dir = Path.GetDirectoryName(Path.GetFullPath(here));
            while (dir != null && !Directory.Exists(Path.Combine(dir, "Documentation~"))) dir = Path.GetDirectoryName(dir);
            return dir;
        }

        // 프로젝트 폴더 안이면 상대 경로(/), 밖이면 절대 경로(/).
        static string FromProject(string path)
        {
            var root = ProjectRoot.Replace('\\', '/').TrimEnd('/') + "/";
            var full = Path.GetFullPath(path).Replace('\\', '/');
            return full.StartsWith(root, StringComparison.OrdinalIgnoreCase) ? full.Substring(root.Length) : full;
        }

        // 이 파일이 있으면 맞추지 않는다(라이브러리 개발 프로젝트처럼 게임 규칙을 Claude에 넣지 않을 곳). 있으면 켜짐 — 만들고 지워서 바꾼다.
        public const string OffMarker = "ProjectSettings/MomoiProject/ClaudeFiles.off";
        public static bool IsOff => File.Exists(Path.Combine(ProjectRoot, OffMarker));

        // 맞춘 파일 목록을 돌려준다(바뀐 것이 없으면 빈 목록). 패키지 템플릿을 찾지 못했거나 '맞추지 않기'면 아무것도 하지 않는다.
        public static List<string> Sync()
        {
            var done = new List<string>();
            if (IsOff) return done;
            var package = PackageRoot();
            var templates = package == null ? null : Path.Combine(package, "Documentation~", "AI", "Templates");
            if (templates == null || !Directory.Exists(templates)) return done;
            var gbible = FromProject(package);
            string Template(string name) => File.ReadAllText(Path.Combine(templates, name)).Replace("{{GBIBLE}}", gbible).Replace("\r\n", "\n");

            var claude = Path.Combine(ProjectRoot, "CLAUDE.md");
            var block = Begin + "\n" + Template("CLAUDE.block.md").TrimEnd() + "\n" + End;
            var current = File.Exists(claude) ? File.ReadAllText(claude) : null;
            var next = current == null ? block + "\n" : WithBlock(current, block);
            if (next != current)
            {
                Write(claude, next);
                done.Add("CLAUDE.md");
            }

            // 예전(0.11까지)에 넣던 스킬 — 내용은 AI/Index.md · AI/Start/Common.md로 옮겼다. 남아 있으면 옛 지침을 따르게 되므로 치운다.
            var oldSkill = Path.Combine(ProjectRoot, ".claude", "skills", "think-momoi");
            if (File.Exists(Path.Combine(oldSkill, "SKILL.md")))
            {
                File.Delete(Path.Combine(oldSkill, "SKILL.md"));
                if (!Directory.EnumerateFileSystemEntries(oldSkill).Any()) Directory.Delete(oldSkill);
                done.Add(".claude/skills/think-momoi 치움");
            }

            var shell = Path.Combine(package, "Tools~", "compile-check.sh");
            var windows = Path.Combine(package, "Tools~", "compile-check.ps1");
            if (File.Exists(shell) && File.Exists(windows))
            {
                // .sh는 줄 끝을 LF로(Windows에서 받은 저장소가 CRLF여도 sh가 읽도록), .ps1은 BOM 그대로(Windows PowerShell 5.1이 한글을 읽도록).
                if (CopyHook(Encoding.UTF8.GetBytes(File.ReadAllText(shell).Replace("\r\n", "\n")), HookScript)) done.Add(HookScript);
                if (CopyHook(File.ReadAllBytes(windows), HookScriptWindows)) done.Add(HookScriptWindows);
            }
            void Copy(string from, string to)
            {
                var path = Path.Combine(package, "Tools~", from);
                if (File.Exists(path) && CopyHook(Encoding.UTF8.GetBytes(File.ReadAllText(path).Replace("\r\n", "\n")), to)) done.Add(to);
            }
            Copy("hub-say.sh", SayScript);
            Copy("hub-ask.sh", AskScript);
            foreach (var file in LinkFiles) Copy("hub-link/" + file, ".claude/skills/hub-link/" + file);
            if (EnsureHooks(Path.Combine(ProjectRoot, ".claude", "settings.json"))) done.Add(".claude/settings.json (응답을 끝낼 때 컴파일 검사 · 통합 모니터와 대화 잇기)");

            var spec = Path.Combine(ProjectRoot, "Docs", "PlanningSpec.md");
            var specTemplate = Path.Combine(templates, "PlanningSpec.md");
            if (!File.Exists(spec) && File.Exists(specTemplate))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(spec));
                File.Copy(specTemplate, spec);
                done.Add("Docs/PlanningSpec.md (기획 명세서 빈 양식)");
            }
            // 결정 기록: AI가 질문·답·추천값으로 정한 것을 쌓는다(없을 때만 — 이미 있으면 프로젝트 기록이라 건드리지 않는다).
            var decisions = Path.Combine(ProjectRoot, "Docs", "Decisions.md");
            var decisionsTemplate = Path.Combine(templates, "Decisions.md");
            if (!File.Exists(decisions) && File.Exists(decisionsTemplate))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(decisions));
                File.WriteAllText(decisions, Template("Decisions.md"));
                done.Add("Docs/Decisions.md (결정 기록)");
            }
            var inbox = Path.Combine(ProjectRoot, ProjectFolders.Inbox, ".gitignore");
            if (!File.Exists(inbox))
            {
                Write(inbox, "*\n!.gitignore\n");
                done.Add(ProjectFolders.Inbox + "/ (밖에서 가져온 파일을 담는 폴더)");
            }
            return done;
        }

        // 표시한 칸을 바꾼다. 칸이 없으면 맨 앞에 넣는다.
        static string WithBlock(string text, string block)
        {
            var normalized = text.Replace("\r\n", "\n");
            var begin = normalized.IndexOf(BeginMark, StringComparison.Ordinal);
            var end = begin < 0 ? -1 : normalized.IndexOf(End, begin, StringComparison.Ordinal);
            if (begin < 0 || end < 0) return block + "\n\n" + normalized;
            return normalized.Substring(0, begin) + block + normalized.Substring(end + End.Length);
        }

        static bool CopyHook(byte[] bytes, string relative)
        {
            var target = Path.Combine(ProjectRoot, relative);
            if (File.Exists(target) && File.ReadAllBytes(target).SequenceEqual(bytes)) return false;
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            File.WriteAllBytes(target, bytes);
            return true;
        }

        static void Write(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, text, new UTF8Encoding(false));
        }

        // .claude/settings.json의 hooks에 없는 줄만 더한다(예전 PowerShell 한 줄이면 새 줄로 바꾼다). 읽지 못하는 파일이면 건드리지 않는다.
        static bool EnsureHooks(string path)
        {
            Dictionary<string, object> root;
            if (File.Exists(path))
            {
                try { root = MiniJson.Deserialize(File.ReadAllText(path)) as Dictionary<string, object>; }
                catch (Exception) { root = null; }
                if (root == null)
                {
                    Debug.LogWarning($"[MomoiProject] {FromProject(path)}를 읽지 못해 훅을 넣지 않았습니다. JSON이 깨진 곳을 고치면 다음 컴파일 뒤에 넣습니다.");
                    return false;
                }
            }
            else root = new Dictionary<string, object>();
            if (!WithHooks(root)) return false;
            Write(path, Pretty(root, 0) + "\n");
            return true;
        }

        // 설정 전체를 맞춘다. 바꿨으면 참. (시험이 부른다)
        internal static bool WithHooks(Dictionary<string, object> root)
        {
            if (!(root.TryGetValue("hooks", out var value) && value is Dictionary<string, object> hooks))
                root["hooks"] = hooks = new Dictionary<string, object>();
            List<object> At(string name)
            {
                if (hooks.TryGetValue(name, out var found) && found is List<object> list) return list;
                hooks[name] = list = new List<object>();
                return list;
            }
            var changed = WithHook(At("Stop"));
            foreach (var name in SayEvents) changed |= WithSay(At(name));
            return changed | WithAsk(At("PermissionRequest"));
        }

        // 답할 때까지 기다린다(앱의 창과 나란히). timeout = 7일(초).
        static bool WithAsk(List<object> hooks)
        {
            if (MiniJson.Serialize(hooks).Contains("hub-ask.")) return false;
            hooks.Add(new Dictionary<string, object>
            {
                ["hooks"] = new List<object> { new Dictionary<string, object> { ["type"] = "command", ["command"] = AskCommand, ["timeout"] = 604800 } },
            });
            return true;
        }

        static bool WithSay(List<object> hooks)
        {
            if (MiniJson.Serialize(hooks).Contains("hub-say.")) return false;
            hooks.Add(new Dictionary<string, object>
            {
                ["hooks"] = new List<object>
                {
                    // 둘 다 있어야 한다: asyncRewake만 있으면 대화가 열릴 때 끝나기를 기다리느라 멈춘다. timeout = 7일(초) — 24일이 넘으면 바로 끝난다.
                    new Dictionary<string, object> { ["type"] = "command", ["command"] = SayCommand, ["async"] = true, ["asyncRewake"] = true, ["timeout"] = 604800 },
                },
            });
            return true;
        }

        // hooks.Stop 목록을 맞춘다. 바꿨으면 참. (시험이 부른다)
        internal static bool WithHook(List<object> stop)
        {
            var replaced = false;
            foreach (var entry in stop.OfType<Dictionary<string, object>>())
                if (entry.TryGetValue("hooks", out var list) && list is List<object> hooks)
                    foreach (var hook in hooks.OfType<Dictionary<string, object>>())
                        if (hook.TryGetValue("command", out var command) && OldHookCommands.Contains(command as string))
                        {
                            hook["command"] = HookCommand;
                            replaced = true;
                        }
            if (replaced) return true;
            if (MiniJson.Serialize(stop).Contains("compile-check.")) return false;   // 이미 있다(손으로 고친 줄도 그대로)
            stop.Add(new Dictionary<string, object>
            {
                ["hooks"] = new List<object>
                {
                    new Dictionary<string, object> { ["type"] = "command", ["command"] = HookCommand, ["timeout"] = 300 },
                },
            });
            return true;
        }

        // 사람이 읽을 수 있게 들여 쓴 JSON.
        static string Pretty(object value, int depth)
        {
            var pad = new string(' ', (depth + 1) * 2);
            var close = new string(' ', depth * 2);
            switch (value)
            {
                case Dictionary<string, object> map when map.Count > 0:
                    return "{\n" + string.Join(",\n", map.Select(p => pad + MiniJson.Serialize(p.Key) + ": " + Pretty(p.Value, depth + 1))) + "\n" + close + "}";
                case List<object> list when list.Count > 0:
                    return "[\n" + string.Join(",\n", list.Select(v => pad + Pretty(v, depth + 1))) + "\n" + close + "]";
                default:
                    return MiniJson.Serialize(value);
            }
        }
    }
}
