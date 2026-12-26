using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GBible.EditorTools
{
    // 아직 에셋에 쓰지 않고 모아 둔 DB 변경(CodexStaging)의 창구: 보기 · 한 번에 적용 · 모두 버리기.
    // DB 반영 스크립트가 바꾼 것은 저절로 적용되고 통합 모니터에서 고친 값은 바로 에셋에 쓰므로, 여기 남는 것은 표 파일 가져오기나 ID가 겹쳐 막힌 것 정도다.
    // 남아 있으면 플레이 · 종료하기 전에 묻는다(CodexStaging.AskBeforeLeaving). AI는 'DB 변경 저장' · 'DB 변경 되돌리기'로 정리한다.
    public static class CodexChanges
    {
        public static bool HasChanges => EditorDatabase.Staging.HasChanges;

        // 아직 적용하지 않은 변경을 한 줄씩.
        public static List<DraftFieldChange> Rows()
        {
            var rows = new List<DraftFieldChange>();
            foreach (var change in EditorDatabase.Staging.Changes())
            {
                var kind = CodexStaging.KindText(change.Kind);
                if (change.Kind == PendingKind.Modified)
                    rows.AddRange(change.Fields.Select(f => new DraftFieldChange { Path = f.Path, Label = $"{kind} · {change.Label} › {f.Label}", Old = f.Old, New = f.New }));
                else
                    rows.Add(new DraftFieldChange
                    {
                        Label = $"{kind} · {change.Label}",
                        Old = change.Kind == PendingKind.Added ? "(없음)" : change.Item.DisplayName,
                        New = change.Kind == PendingKind.Added ? change.Item.DisplayName : "(삭제)",
                    });
            }
            return rows;
        }

        // 모아 둔 변경을 모두 에셋에 쓴다. 돌려주는 값: 적용한 변경 수.
        public static int Save()
        {
            if (!HasChanges)
            {
                // 바뀐 것은 없지만 원본과 같은 작업본만 남았으면(같은 값으로 Work만 한 DB 반영 스크립트 등) 치우고 '적용했다'로 친다 — 돌려 둔 스크립트가 기록된다.
                if (!EditorDatabase.Staging.IsEmpty) EditorDatabase.Staging.Commit();
                return 0;
            }
            var items = EditorDatabase.Staging.Commit();
            // 적용이 막혔거나(겹치는 ID 등 — 까닭은 바로 앞 오류) 일부가 실패하면 변경이 남는다: '변경 없음'으로 적지 않는다.
            if (HasChanges) Debug.LogWarning("[MomoiProject] 저장하지 못한 DB 변경이 남아 있습니다" + (items > 0 ? $"(저장한 것: DB 항목 {items}건)" : "") + ". 까닭은 바로 앞의 오류에 있습니다. AI에게 고쳐 달라고 하면 됩니다.");
            else Debug.Log($"[MomoiProject] 저장했습니다: DB 항목 {items}건");
            return items;
        }

        public static void Discard() => EditorDatabase.Staging.Discard();

        [EditorTask("DB 변경 저장")]
        static string SaveTask()
        {
            var items = Save();
            return HasChanges ? $"{items}건을 저장했고 {Rows().Count}건이 남았습니다(까닭은 콘솔)" : items > 0 ? $"{items}건을 저장했습니다" : "저장할 변경이 없습니다";
        }

        [EditorTask("DB 변경 되돌리기")]
        static string DiscardTask()
        {
            var rows = Rows();
            Discard();
            return rows.Count > 0 ? $"{rows.Count}건을 버렸습니다: " + string.Join(", ", rows.Take(10).Select(r => r.Label)) : "버릴 변경이 없습니다";
        }
    }
}
