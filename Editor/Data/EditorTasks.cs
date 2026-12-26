using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine.SceneManagement;

namespace GBible.EditorTools
{
    // 이 정적 함수를 AI가 이름으로 부를 수 있다(EditorTasks). 받는 값은 없거나 글 하나, 돌려주는 값은 없거나 결과 한 줄.
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class EditorTaskAttribute : Attribute
    {
        public string Name { get; }
        public EditorTaskAttribute(string name) => Name = name;
    }

    // 개발자가 말로 부탁한 에디터 일을 AI가 대신 하는 길. 개발자에게 보이는 상단 버튼은 MomoiProject 하나뿐이라(HubButton)
    // 드물게 쓰는 창과 기능은 모두 이 길로 연다.
    //   요청: Logs/MomoiProject/Editor.request 에 한 줄에 하나씩 '이름' 또는 '이름 값'(# 뒤는 주석). 예: 씬 모니터 / 시트 내보내기 /Users/me/texts.csv
    //   에디터가 1초마다 보고, 먼저 새로 읽은 다음(방금 쓴 코드를 컴파일) 차례로 한 뒤 Logs/MomoiProject/EditorResults.txt 에 줄마다 결과를 쓰고 요청 파일을 지운다. 플레이 중에도 된다.
    //   '도움말'은 할 수 있는 일의 이름을 모두 적는다. 플레이 요청(PlayRequests)의 단계 task <이름 값>도 같은 것이다.
    // 프로젝트도 자기 에디터 함수에 [EditorTask("이름")]을 붙여 더한다.
    [InitializeOnLoad]
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class EditorTasks
    {
        public const string RequestPath = "Logs/MomoiProject/Editor.request";
        public const string ResultPath = "Logs/MomoiProject/EditorResults.txt";
        const string RefreshedKey = "MomoiProject.EditorTasks.Refreshed";
        const double Interval = 1.0;
        static double _next;

        static EditorTasks() => EditorApplication.update += Poll;

        internal static IEnumerable<(string name, MethodInfo method)> All =>
            TypeCache.GetMethodsWithAttribute<EditorTaskAttribute>().Select(m => (m.GetCustomAttribute<EditorTaskAttribute>().Name, m)).OrderBy(t => t.Name, StringComparer.Ordinal);

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < _next) return;
            _next = EditorApplication.timeSinceStartup + Interval;
            if (!File.Exists(RequestPath) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            // 요청 하나에 한 번: 방금 쓴 코드를 먼저 읽는다(컴파일되면 다음 확인에서 이어서). 플레이 중에는 읽지 않는다.
            var stamp = File.GetLastWriteTimeUtc(RequestPath).Ticks.ToString();
            if (!EditorApplication.isPlaying && SessionState.GetString(RefreshedKey, "") != stamp)
            {
                SessionState.SetString(RefreshedKey, stamp);
                AssetDatabase.Refresh();
                return;
            }
            var lines = File.ReadAllLines(RequestPath).Select(l => l.Split('#')[0].Trim()).Where(l => l.Length > 0).ToList();
            File.Delete(RequestPath);   // 먼저 지운다: 확인 창을 띄우거나 Unity를 다시 여는 일이 있다
            var report = new StringBuilder($"# 에디터에서 한 일 — {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n");
            foreach (var line in lines) report.AppendLine($"{line} — {Run(line)}");
            Directory.CreateDirectory(Path.GetDirectoryName(ResultPath));
            File.WriteAllText(ResultPath, report.ToString());
        }

        // 한 줄을 하고 결과를 돌려준다. 하지 못했으면 '✗ 까닭'.
        public static string Run(string line)
        {
            line = (line ?? "").Trim();
            if (line == "도움말") return string.Join(" · ", All.Select(t => t.name));
            var (name, method) = All.Where(t => line == t.name || line.StartsWith(t.name + " ", StringComparison.Ordinal)).OrderByDescending(t => t.name.Length).FirstOrDefault();
            if (method == null) return "✗ 없는 일입니다. 할 수 있는 일: " + string.Join(" · ", All.Select(t => t.name));
            var value = line.Substring(name.Length).Trim();
            try { return method.Invoke(null, method.GetParameters().Length == 0 ? null : new object[] { value }) as string ?? "함"; }
            catch (TargetInvocationException e) { return "✗ " + (e.InnerException ?? e).Message; }
        }

        // 일을 시작하기 전에 AI가 본다: 지금 코드나 DB를 고쳐도 되나, 개발자가 무엇을 열어 두었나.
        [EditorTask("지금 상태")]
        static string Now()
        {
            var playing = EditorApplication.isPlaying;
            var scenes = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Select(s => (s.name.Length > 0 ? s.name : "새 씬") + (!playing && s.isDirty ? "(저장하지 않은 변경 있음)" : ""));
            var issues = DbStatusReport.Issues;
            return string.Join(" · ", new[]
            {
                !playing ? "게임 꺼짐" : (EditorApplication.isPaused ? "게임 켜짐(멈춰 둠)" : "게임 켜짐") + (HubSession.View is GameSession view ? ": " + HubArea.Safe(() => HubProject.Current.Summary(view), "") : ""),
                "열린 씬 " + string.Join(", ", scenes),
                EditorUtility.scriptCompilationFailed ? "컴파일 오류 있음" : "컴파일 오류 없음",
                $"DB 오류 {issues.Count(i => i.error)} · 경고 {issues.Count(i => !i.error)}" + (DbStatusReport.Waiting ? "(게임을 끄면 다시 검사)" : ""),
                CodexChanges.HasChanges ? "DB에 적용 전 변경 있음" : "",
            }.Where(t => t.Length > 0));
        }

        // 'on' · 'off'로 켜고 끄는 일의 값.
        internal static bool OnOff(string value) => value == "on" || (value == "off" ? false : throw new ArgumentException("on이나 off를 붙입니다."));
    }
}
