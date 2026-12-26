// 통합 모니터 › DB 오류: 저장된 DB 항목의 검증 결과. 수는 위 줄과 'DB' 칸에, 하나하나는 상세 창에 보이고, 항목마다 또는 한꺼번에 대화에 붙인다.
//   검증은 여기서 하지 않는다 — DB가 바뀔 때마다 DbStatusReport가 한 것을 읽는다
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine.UIElements;

namespace GBible.EditorTools
{
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class HubChecks
    {
        const int Most = 20;   // 한 번에 대화에 붙이는 문제의 수. 나머지는 파일에 있다
        internal static IReadOnlyList<DbIssue> Given;   // 자동 시험이 쓰는 결과

        public static IReadOnlyList<DbIssue> All => Given ?? DbStatusReport.Issues;
        public static int Errors => All.Count(i => i.error);
        public static IEnumerable<DbIssue> Of(string id) => All.Where(i => i.id == id);

        // "오류 3 · 경고 2". 없으면 빈 글.
        public static string Brief(IReadOnlyCollection<DbIssue> issues)
        {
            var errors = issues.Count(i => i.error);
            return string.Join(" · ", new[] { ("오류", errors), ("경고", issues.Count - errors) }.Where(n => n.Item2 > 0).Select(n => n.Item1 + " " + n.Item2));
        }

        public static HubAttachment Attachment(string title, IReadOnlyCollection<DbIssue> issues)
        {
            var text = new StringBuilder("DB 검증에서 나온 문제입니다. 오류는 빌드를 막습니다. 고치는 법: GBible 문서 Modules/DB-Editor.md 13절\n");
            foreach (var issue in issues.Take(Most)) text.Append($"- {(issue.error ? "오류" : "경고")} · [{issue.kind}] {issue.id}: {issue.message}\n");
            if (issues.Count > Most) text.Append($"외 {issues.Count - Most}건은 {DbStatusReport.Path}에 있습니다.\n");
            return new HubAttachment { title = title, text = text.ToString() };
        }

        // 하나씩 보는 창. '지금' 칸의 것을 눌러도 바뀌지 않고 남는다.
        public static void Open(VisualElement from) => HubSheetWindow.Open(HubWindow.Any, HubSubject.Checks, from, false);

        public static string NameOf(DbIssue issue) => HubSources.Entry(issue.id) is Data.GameData entry ? HubSources.NameOf(entry) : issue.id.Length > 0 ? issue.id : issue.kind;
        public static string KindOf(DbIssue issue) => HubSources.Entry(issue.id) is Data.GameData entry && HubDb.Known.KindOf(entry) is HubDb.Kind kind ? kind.Name : issue.kind;
    }

    // 문제를 항목마다 묶어 늘어놓는다. 이름을 누르면 그 항목의 창이 옆에 뜬다.
    sealed class HubCheckList : VisualElement
    {
        const int Most = 60;

        public HubCheckList(IHubHost host, string note, IEnumerable<DbIssue> issues)
        {
            Add(HubUi.Text(note, "hub-dim hub-check__note"));
            var entries = issues.GroupBy(i => i.kind + "\n" + i.id).ToList();
            foreach (var entry in entries.Take(Most)) Add(Entry(host, entry.ToList()));
            if (entries.Count > Most) Add(HubUi.Text($"항목 {entries.Count - Most}개가 더 있습니다. 위의 것을 고치면 이어서 나옵니다.", "hub-dim hub-check__note"));
        }

        static VisualElement Entry(IHubHost host, List<DbIssue> issues)
        {
            var (first, name, kind) = (issues[0], HubChecks.NameOf(issues[0]), HubChecks.KindOf(issues[0]));
            var there = HubSources.Entry(first.id) != null;
            Button head = null;
            head = HubUi.Button("", () => { if (there) host.OpenSheet("@" + first.id, head); }, "hub-row hub-grow" + (there ? "" : " hub-row--still"));
            head.name = "hub-check";
            head.Add(HubUi.Text(name, "hub-object__name hub-one"));
            head.Add(HubUi.Text(kind == name ? "" : kind, "hub-dim hub-one"));
            var send = HubUi.Button("대화에 붙이기", () => host.Attach(HubChecks.Attachment($"{name}의 DB {HubChecks.Brief(issues)}", issues)), "hub-button--quiet hub-button--small");
            send.name = "hub-check-send";
            var box = HubUi.Box("hub-check", HubUi.Box("hub-line", head, send));
            foreach (var issue in issues) box.Add(HubUi.Text(issue.message, "hub-check__text", true));
            return box;
        }
    }

    // 한 항목의 창 맨 위에 보이는 그 항목의 문제. 고치면 다시 검증한 뒤 사라진다.
    sealed class HubCheckNotes : VisualElement
    {
        readonly string _id;
        IReadOnlyList<DbIssue> _seen;

        public HubCheckNotes(string id)
        {
            _id = id;
            AddToClassList("hub-check__notes");
            Tick();
        }

        public void Tick()
        {
            if (ReferenceEquals(_seen, HubChecks.All)) return;
            _seen = HubChecks.All;
            Clear();
            foreach (var issue in HubChecks.Of(_id)) Add(HubUi.Text(issue.message, issue.error ? "hub-bad" : "hub-warn", true));
            this.Show(childCount > 0);
        }
    }
}
