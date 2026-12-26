// Unity 맨 위 도구 줄의 MomoiProject 버튼. 누르면 통합 모니터가 뜬다. GBible이 개발자에게 두는 단 하나의 입구다.
// 상단 메뉴 막대에는 두지 않는다 — Unity가 하위 항목 없는 메뉴를 받지 않아 버튼 하나로 만들 수 없다.
using System.Linq;
using UnityEditor;
using UnityEngine;
#if UNITY_6000_3_OR_NEWER
using UnityEditor.Toolbars;
#endif

namespace GBible.EditorTools
{
#if UNITY_6000_3_OR_NEWER
    [InitializeOnLoad]
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    static class HubButton
    {
        internal const string Id = "MomoiProject/통합 모니터";
        static EditorWindow _bar;
        static double _next;

        static HubButton() => EditorApplication.update += Keep;

        [MainToolbarElement(Id, defaultDockPosition = MainToolbarDockPosition.Left, defaultDockIndex = 100)]
        static MainToolbarElement Create() => new MainToolbarButton(new MainToolbarContent("MomoiProject", "통합 모니터를 엽니다."), Press);

        // 시작 설정을 마치지 않은 프로젝트에서는 그 창부터 연다. 배치를 불러오면 누른 도구 줄까지 새로 만들어지므로 누르기가 끝난 뒤에 연다.
        static void Press()
        {
            void Next()
            {
                EditorApplication.update -= Next;
                if (StartSetup.IsDone) HubWindow.Open();
                else StartSetupWindow.Open();
            }
            EditorApplication.update += Next;
        }

        // Unity는 프로젝트가 더한 버튼을 숨긴 채로 둔다. 하나뿐인 입구이므로 도구 줄이 새로 만들어질 때(Unity를 켬 · 컴파일 · 배치를 바꿈)마다 보이게 한다.
        static void Keep()
        {
            if (_bar != null || EditorApplication.timeSinceStartup < _next) return;
            _next = EditorApplication.timeSinceStartup + 0.5;
            var bar = Resources.FindObjectsOfTypeAll<EditorWindow>().FirstOrDefault(w => w.GetType().Name == "MainToolbarWindow");
            if (bar == null || !bar.TryGetOverlay(Id, out var button)) return;
            button.displayed = true;
            _bar = bar;
        }
    }
#else
    // 도구 줄에 버튼을 더할 수 없는 Unity(6000.3 앞)에서는 메뉴 하나로 연다.
    static class HubButton
    {
        [MenuItem("MomoiProject/통합 모니터")]
        static void Press() => HubWindow.Open();
    }
#endif
}
