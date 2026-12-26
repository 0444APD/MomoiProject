// 통합 모니터 › 자리와 앱: 이 창이 쓰는 폴더 · 보고 있는 세션 · Claude 앱에서 열기.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace GBible.EditorTools
{
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class HubLink
    {
        public static string Project => Path.GetDirectoryName(Application.dataPath);
        public static string Root = Path.Combine(Project, "Logs/MomoiProject/Hub");   // 시험에서 바꿔 끼운다

        // 이 창이 보고 있는 세션(창을 새로 불러와도 · Unity를 껐다 켜도 남는다). 고른 적이 없으면 가장 최근 것.
        public static string Session
        {
            get
            {
                var file = Path.Combine(Root, "session.txt");
                var id = File.Exists(file) ? File.ReadAllText(file).Trim() : "";
                return id.Length > 0 && File.Exists(HubOrigins.FileOf(id)) ? id : HubOrigins.List(1).FirstOrDefault()?.id ?? "";
            }
            set
            {
                Directory.CreateDirectory(Root);
                File.WriteAllText(Path.Combine(Root, "session.txt"), value);
            }
        }

        // ── Claude 앱에서 열기 ────────────────────────────────

        static bool Mac => Application.platform == RuntimePlatform.OSXEditor;

        // 앱에 이미 있는 세션이면 그 화면으로 가고, 없으면 공식 명령(claude --desktop --resume)으로 들인다.
        // 이 명령은 터미널 안에서만 돌아서 script로 감싼다(script는 이어진 입력이 없으면 멈추므로 빈 입력을 준다). 열 길이 없으면 false.
        public static bool OpenInApp(string session)
        {
            var known = InApp(session);
            if (known.Length > 0) { Application.OpenURL("claude://claude.ai/epitaxy/" + known); return true; }
            var claude = Mac ? FindClaude() : null;
            if (claude == null) return false;
            var command = $"/usr/bin/script -q /dev/null {Quote(claude)} --desktop --resume {Quote(session)} < /dev/null > /dev/null 2>&1";
            var info = new ProcessStartInfo("/bin/zsh") { ArgumentList = { "-lc", command }, UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Project };
            // Unity가 Claude 앱에서 켜졌으면 그 앱의 연결 정보를 물려받는다. 떼어 내고 개발자가 직접 한 로그인만 쓴다.
            foreach (var key in info.Environment.Keys.Where(k => k.StartsWith("CLAUDE", StringComparison.Ordinal) || k.StartsWith("ANTHROPIC", StringComparison.Ordinal)).ToList()) info.Environment.Remove(key);
            Process.Start(info)?.Dispose();
            return true;
        }

        // 앱의 새 대화 화면을 연다(폴더와 글을 채운 채로).
        public static void NewInApp(string text) =>
            Application.OpenURL("claude://code/new?folder=" + Uri.EscapeDataString(Project) + (text.Length > 0 ? "&q=" + Uri.EscapeDataString(text) : ""));

        static string Quote(string text) => "'" + text.Replace("'", "'\\''") + "'";

        // 앱이 이 세션에 붙인 이름(없으면 "").
        public static string InApp(string session) => Path.GetFileNameWithoutExtension(AppFile(session));

        // 앱이 이 대화에 대해 적어 두는 파일(없으면 ""). 읽기만 한다.
        static string AppFile(string session)
        {
            var data = Mac ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library/Application Support") : Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var folder = Path.Combine(data, "Claude/claude-code-sessions");
            if (!Directory.Exists(folder)) return "";
            var mine = new Regex("\"cliSessionId\"\\s*:\\s*\"" + session + "\"");
            return Directory.GetFiles(folder, "local_*.json", SearchOption.AllDirectories).FirstOrDefault(f => mine.IsMatch(File.ReadAllText(f))) ?? "";
        }

        sealed class Kept { public string File = "", Effort = ""; public DateTime Written, Sought; }
        static readonly Dictionary<string, Kept> Known = new Dictionary<string, Kept>();

        // 앱이 적어 둔 이 대화의 노력(모르면 ""). 파일이 바뀌었을 때만 읽는다.
        public static string EffortInApp(string session)
        {
            lock (Known)
            {
                if (!Known.TryGetValue(session, out var kept)) Known[session] = kept = new Kept();
                try
                {
                    if (kept.File.Length == 0)
                    {
                        if ((DateTime.UtcNow - kept.Sought).TotalSeconds < 20) return "";
                        kept.Sought = DateTime.UtcNow;
                        kept.File = AppFile(session);
                        if (kept.File.Length == 0) return "";
                    }
                    var written = File.GetLastWriteTimeUtc(kept.File);
                    if (written == kept.Written) return kept.Effort;
                    var found = Regex.Match(File.ReadAllText(kept.File), "\"effort\"\\s*:\\s*\"(\\w+)\"");
                    if (found.Success) (kept.Effort, kept.Written) = (found.Groups[1].Value, written);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }   // 다음에 다시 읽는다
                return kept.Effort;
            }
        }

        // 따로 설치한 것이 먼저, 없으면 Claude 앱에 든 것(가장 새 판).
        static string FindClaude()
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            foreach (var path in new[] { home + "/.local/bin/claude", "/opt/homebrew/bin/claude", "/usr/local/bin/claude" })
                if (File.Exists(path)) return path;
            var bundled = home + "/Library/Application Support/Claude/claude-code";
            if (!Directory.Exists(bundled)) return null;
            return Directory.GetDirectories(bundled)
                .Select(d => (folder: d, version: Version.TryParse(Path.GetFileName(d), out var v) ? v : null))
                .Where(x => x.version != null)
                .OrderByDescending(x => x.version)
                .Select(x => Directory.GetDirectories(x.folder).Select(d => d + "/claude.app/Contents/MacOS/claude").FirstOrDefault(File.Exists))
                .FirstOrDefault(x => x != null);
        }
    }
}
