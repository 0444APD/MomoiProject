// 지도에 없는 시험 장면(연출 탭의 '@이름' · 원격 명령 'stage …'). 프로젝트의 편집기 코드가 [InitializeOnLoadMethod]에서 건다 —
// AI가 새 연출 노드 · 무대 층을 에셋 없이 메모리의 장면으로 열어 보고 찍는 도구다. 걸지 않으면 '@이름'은 없는 장면이다.
using System;

namespace GBible.Dialogue
{
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class StageDemos
    {
        public delegate NodeGraph LooseMap(string name, out SceneMapNode node);

        // 이름 → 시험 장면(없으면 null).
        public static Func<string, SceneGraphAsset> Scenes;
        // 이름 → 그 장면을 품은 메모리의 지도(이어받기를 보일 때 — 없으면 null).
        public static LooseMap Maps;
        // 원격 명령 'stage <나머지>'를 처리하고 결과 글을 돌려준다.
        public static Func<string, string> Commands;

        public static SceneGraphAsset SceneFor(string name) => Scenes?.Invoke(name);

        public static NodeGraph MapFor(string name, out SceneMapNode node)
        {
            node = null;
            return Maps?.Invoke(name, out node);
        }

        public static string Run(string rest) => Commands != null ? Commands(rest) : "✗ 시험 장면 도구가 없습니다(프로젝트가 StageDemos를 걸지 않았다).";
    }
}
