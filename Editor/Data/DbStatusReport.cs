using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using GBible.Data;
using UnityEditor;
using UnityEngine;

namespace GBible.EditorTools
{
    // 저장된 DB 항목에서 찾은 문제 하나(빌드가 보는 것과 같다). 항목이 지워져도 읽을 수 있게 글로 둔다.
    [Serializable]
    public sealed class DbIssue
    {
        public string id = "";       // 항목의 ID. ID가 없으면 에셋 이름
        public string kind = "";
        public string message = "";
        public bool error;           // 빌드를 막는다. 아니면 경고
    }

    // DB의 상태: 검증 오류 · 경고와 '적용 전' 변경. 에디터가 다시 읽을 때(컴파일 뒤)와 DB가 바뀔 때(1초 모아서) 다시 검증한다. 게임을 켜 둔 동안에는 끌 때까지 미룬다(항목이 많으면 0.2초쯤 걸린다).
    //   개발자는 통합 모니터에서 본다(Issues → HubChecks). AI는 파일 Logs/MomoiProject/DbStatus.txt로 읽는다.
    // 시각 줄을 뺀 내용이 같으면 쓰지 않는다. 콘솔에는 남기지 않는다(경고가 콘솔을 덮지 않게).
    [InitializeOnLoad]
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class DbStatusReport
    {
        public const string Path = "Logs/MomoiProject/DbStatus.txt";
        const string KeptKey = "MomoiProject.DbStatusReport.Issues";
        const double Delay = 1.0;

        static double _due = -1;
        static string _lastBody;

        [Serializable] sealed class Kept { public List<DbIssue> issues = new List<DbIssue>(); }

        // 마지막 검증의 결과. 달라졌을 때만 새 목록이 된다. 코드를 다시 읽거나 게임을 켜도 남는다.
        public static IReadOnlyList<DbIssue> Issues => _issues ??= JsonUtility.FromJson<Kept>(SessionState.GetString(KeptKey, "{}")).issues;
        static List<DbIssue> _issues;
        // DB가 바뀌었는데 게임이 켜져 있어 아직 다시 검증하지 못했다.
        public static bool Waiting => _due >= 0 && EditorApplication.isPlaying;

        static void Keep(IEnumerable<ValidationIssue> found)
        {
            var issues = found.OrderByDescending(i => i.Severity == ValidationSeverity.Error).Select(i => new DbIssue
            {
                id = i.Asset != null ? i.Asset.DisplayName : "",
                kind = i.Asset != null ? DataTypes.Find(i.Asset.GetType())?.DisplayName ?? i.Asset.GetType().Name : "DB",
                message = i.Message.Replace("\n", " "),
                error = i.Severity == ValidationSeverity.Error,
            }).ToList();
            var text = JsonUtility.ToJson(new Kept { issues = issues });
            if (text == JsonUtility.ToJson(new Kept { issues = Issues.ToList() })) return;
            _issues = issues;
            SessionState.SetString(KeptKey, text);
        }

        static DbStatusReport()
        {
            EditorDatabase.Changed += Queue;
            EditorApplication.update += Tick;
            Queue();
        }

        static void Queue() => _due = EditorApplication.timeSinceStartup + Delay;

        static void Tick()
        {
            if (_due < 0 || EditorApplication.timeSinceStartup < _due) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                Queue();
                return;
            }
            _due = -1;
            Write();
        }

        // 지금 상태로 파일을 쓴다(바뀐 것이 없으면 그대로). 쓴 내용을 돌려준다.
        public static string Write()
        {
            if (!File.Exists(EditorDatabase.DatabaseAssetPath)) { Keep(Array.Empty<ValidationIssue>()); return null; }
            var body = new StringBuilder();
            try
            {
                var issues = DataValidator.ValidateCommitted();
                Keep(issues);
                if (EditorDatabase.Staging.HasChanges) issues = DataValidator.ValidateAll();   // AI에게는 아직 적용하지 않은 것까지 본 모습을 알린다
                var errors = issues.Where(i => i.Severity == ValidationSeverity.Error).ToList();
                var warnings = issues.Where(i => i.Severity == ValidationSeverity.Warning).ToList();
                body.AppendLine(errors.Count > 0 ? $"상태: 검증 오류 {errors.Count}건(빌드가 막힌다) · 경고 {warnings.Count}건"
                    : warnings.Count > 0 ? $"상태: 경고 {warnings.Count}건" : "상태: 검증 통과");
                Section(body, "오류", errors.Select(Line));
                Section(body, "경고", warnings.Select(Line));
                var pending = EditorDatabase.Staging.Changes();
                Section(body, "적용 전 변경(Editor.request의 'DB 변경 저장'으로 적용)", pending.Select(Pending));
                var strays = DataTypes.UnregisteredScriptableObjects();
                if (strays.Count > 0) Section(body, "GameData를 상속하지 않아 DB에 없는 ScriptableObject", strays.Select(t => t.FullName));
            }
            catch (Exception e)
            {
                body.AppendLine("상태를 만들지 못했습니다: " + e.Message);
            }
            var text = body.ToString();
            if (text == _lastBody && File.Exists(Path)) return text;
            _lastBody = text;
            try
            {
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path));
                File.WriteAllText(Path, $"# DB 상태 — {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n" + text, new UTF8Encoding(false));
            }
            catch (Exception)
            {
                // 다른 프로그램이 파일을 잡고 있으면 다음 변경 때 다시 쓴다.
                _lastBody = null;
            }
            return text;
        }

        static void Section(StringBuilder body, string title, IEnumerable<string> lines)
        {
            var list = lines.ToList();
            body.AppendLine();
            body.AppendLine($"## {title} {list.Count}");
            foreach (var line in list) body.AppendLine("- " + line);
        }

        static string Line(ValidationIssue issue)
        {
            var kind = issue.Asset != null ? DataTypes.Find(issue.Asset.GetType())?.DisplayName ?? issue.Asset.GetType().Name : "DB";
            var id = issue.Asset != null ? issue.Asset.Id : "";
            return $"[{kind}] {(string.IsNullOrEmpty(id) ? "" : id + ": ")}{issue.Message.Replace("\n", " ")}";
        }

        static string Pending(PendingChange change)
        {
            var kind = change.Item != null ? DataTypes.Find(change.Item.GetType())?.DisplayName ?? change.Item.GetType().Name : "";
            var what = change.Kind == PendingKind.Added ? "새 항목" : change.Kind == PendingKind.Removed ? "지움" : "고침";
            var fields = change.Fields.Count == 0 ? "" : " — " + string.Join(", ", change.Fields.Take(6).Select(f => $"{f.Label ?? f.Path}: {f.Old} → {f.New}")) + (change.Fields.Count > 6 ? " …" : "");
            return $"{what} · [{kind}] {change.Label ?? change.Item?.Id}{fields}";
        }
    }
}
