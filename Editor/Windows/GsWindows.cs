using UnityEditor;
using UnityEngine;

namespace GBible.EditorTools
{
    // MomoiProject 창을 여는 공통 방법.
    // 유틸리티 창: Unity의 탭 막대 없이 떠 있는 창(제목은 OS 창 제목줄에). 도킹은 안 되고 Unity 메인 창 위에 뜬다.
    public static class GsWindows
    {
        // 하나만 두는 창: 열려 있으면 그것을, 없으면 새로 연다.
        public static T Get<T>(bool focus = true) where T : EditorWindow => EditorWindow.GetWindow<T>(true, null, focus);

        // 같은 종류를 하나 더 연다(그룹을 새 창에서 열기 등).
        public static T Open<T>(string title, Vector2 size) where T : EditorWindow
        {
            var window = ScriptableObject.CreateInstance<T>();
            window.titleContent = new GUIContent(title);
            var main = EditorGUIUtility.GetMainWindowPosition();
            window.position = new Rect(main.x + (main.width - size.x) / 2, main.y + (main.height - size.y) / 2, size.x, size.y);
            window.ShowUtility();
            return window;
        }
    }
}
