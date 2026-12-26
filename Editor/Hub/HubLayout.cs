// 통합 모니터 › 화면 배치: '모니터만'(왼쪽 Scene · Game, 오른쪽 통합 모니터)과 '전체 창'(개발자가 쓰던 배치)을 오간다.
// 창을 없애는 것이 아니라 숨긴다. 떠날 때마다 그 배치를 저장하므로, 폭을 바꾸거나 창을 옮겨도 돌아오면 그대로다.
// 처음 배치는 '처음.wlt'에 한 번만 적고 덮어쓰지 않는다. 파일은 UserSettings에 있어 커밋되지 않는다.
// Unity가 배치 저장과 창 붙이기를 공개하지 않아 안쪽 기능을 빌린다 — 안 되면 배치를 건드리지 않고 이유를 말한다.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace GBible.EditorTools
{
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class HubLayout
    {
        const string Key = "MomoiProject.Hub.Layout";
        const float LeftPart = 0.56f;
        const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static readonly Assembly Editor = typeof(EditorWindow).Assembly;

        static string Folder => Path.Combine(HubLink.Project, "UserSettings/Layouts/Hub");
        static string First => Path.Combine(Folder, "처음.wlt");
        static string FileOf(bool focus) => Path.Combine(Folder, focus ? "모니터만.wlt" : "전체 창.wlt");

        // 지금 '모니터만' 배치인가.
        public static bool Focus
        {
            get => EditorUserSettings.GetConfigValue(Key) == "focus";
            private set => EditorUserSettings.SetConfigValue(Key, value ? "focus" : "full");
        }

        // 통합 모니터 윗줄의 작은 단추가 부른다.
        public static void Toggle()
        {
            // 누른 단추가 든 창이 사라지므로 이번 입력을 끝낸 뒤에 바꾼다(delayCall은 Unity가 뒤에 있으면 돌지 않는다).
            void Next()
            {
                EditorApplication.update -= Next;
                Switch(!Focus);
            }
            EditorApplication.update += Next;
        }

        // '모니터만' 배치에서 통합 모니터를 닫은 뒤 다시 열 때: 저장해 둔 배치를 불러 제자리(오른쪽)에 되살린다. 그 배치가 아니면 false.
        internal static bool Return()
        {
            if (!Focus || HasUnityPanels() || !File.Exists(FileOf(true))) return false;
            return EditorUtility.LoadWindowLayout(FileOf(true)) && Resources.FindObjectsOfTypeAll<HubWindow>().Length > 0;
        }

        public static void Switch(bool focus)
        {
            var saved = false;
            try
            {
                Directory.CreateDirectory(Folder);
                if (!File.Exists(First)) Save(First);
                foreach (var window in Resources.FindObjectsOfTypeAll<HubWindow>()) window.Carry();
                if (focus != Focus)
                {
                    if (focus) TabBesideScene();
                    // 표시와 실제 창이 어긋났으면(에디터가 갑자기 꺼진 뒤 등) 덮어쓰지 않는다 — 쓰던 배치를 잃지 않게.
                    if (Focus != HasUnityPanels()) Save(FileOf(Focus));
                    saved = File.Exists(FileOf(Focus));
                }
                if (File.Exists(FileOf(focus))) Load(FileOf(focus));
                else if (focus) Build();
                else Load(First);
                Focus = focus;
                if (focus) Save(FileOf(true));
            }
            catch (Exception e)
            {
                Debug.LogError("[통합 모니터] 화면 배치를 바꾸지 못했습니다: " + (e.InnerException ?? e).Message);
                if (saved) EditorUtility.LoadWindowLayout(FileOf(Focus));   // 바꾸다 만 창이 남지 않게
            }
        }

        static void Save(string path) => Method(Editor.GetType("UnityEditor.WindowLayout"), "SaveWindowLayout", typeof(string), typeof(bool)).Invoke(null, new object[] { path, false });

        static void Load(string path)
        {
            if (!EditorUtility.LoadWindowLayout(path)) throw new InvalidOperationException("저장한 배치를 읽지 못했습니다.");
        }

        // ── 창 붙이기 ─────────────────────────────────────────

        static readonly FieldInfo Parent = typeof(EditorWindow).GetField("m_Parent", Any);
        static readonly Type Dock = Editor.GetType("UnityEditor.DockArea");
        static readonly Type Split = Editor.GetType("UnityEditor.SplitView");
        static readonly Type View = Editor.GetType("UnityEditor.View");

        static HubWindow Hub => Resources.FindObjectsOfTypeAll<HubWindow>().FirstOrDefault() ?? EditorWindow.GetWindow<HubWindow>();
        static bool Docked(EditorWindow window) => Dock.IsInstanceOfType(Parent.GetValue(window));

        static bool InMain(EditorWindow window)
        {
            var parent = Parent.GetValue(window);
            var main = Editor.GetType("UnityEditor.ContainerWindow").GetProperty("mainWindow", Any).GetValue(null);
            return View.IsInstanceOfType(parent) && Equals(View.GetProperty("window", Any).GetValue(parent), main);
        }

        static bool HasUnityPanels() => Resources.FindObjectsOfTypeAll<EditorWindow>()
            .Any(w => Array.IndexOf(new[] { "HierarchyWindow", "SceneHierarchyWindow", "InspectorWindow", "ProjectBrowser" }, w.GetType().Name) >= 0 && InMain(w));

        static void Move(EditorWindow window, object to)
        {
            var from = Parent.GetValue(window);
            if (Equals(from, to)) return;
            if (Docked(window)) Method(Dock, "RemoveTab", typeof(EditorWindow), typeof(bool), typeof(bool)).Invoke(from, new object[] { window, true, false });
            Method(Dock, "AddTab", typeof(EditorWindow), typeof(bool)).Invoke(to, new object[] { window, false });
        }

        // '전체 창'에서는 통합 모니터가 떠서 다른 창을 가리지 않게 Scene 옆의 탭으로 둔다(이미 본 창에 붙였으면 그대로).
        static void TabBesideScene()
        {
            var hub = Hub;
            if (InMain(hub)) return;
            var scene = EditorWindow.GetWindow<SceneView>();
            Move(hub, Parent.GetValue(scene));
            scene.Focus();
        }

        // 처음 한 번: 본 창에서 Scene · Game만 남기고, 통합 모니터를 오른쪽에 붙인다.
        static void Build()
        {
            var scene = EditorWindow.GetWindow<SceneView>();
            var game = EditorWindow.GetWindow(Editor.GetType("UnityEditor.GameView"));
            var hub = Hub;
            if (!InMain(scene)) throw new InvalidOperationException("Scene 창이 본 창에 붙어 있지 않습니다. 본 창에 붙인 뒤 다시 눌러 주세요.");
            Move(game, Parent.GetValue(scene));

            // 본 창의 나머지 창을 닫는다(배치는 앞에서 저장했다). 위의 도구 줄은 Unity의 것이라 남는다.
            foreach (var window in Resources.FindObjectsOfTypeAll<EditorWindow>())
                if (window != scene && window != game && window != hub && Docked(window) && InMain(window)) window.Close();

            // Scene · Game이 든 가지를 가로로 두고 오른쪽에 통합 모니터의 자리를 더한다.
            var left = Parent.GetValue(scene);
            var branch = View.GetProperty("parent", Any).GetValue(left);
            if (!Split.IsInstanceOfType(branch)) throw new InvalidOperationException("본 창의 모양을 알아보지 못했습니다.");
            var position = View.GetProperty("position", Any);
            var area = (Rect)position.GetValue(branch);
            var right = ScriptableObject.CreateInstance(Dock);
            Split.GetField("vertical", Any).SetValue(branch, false);
            var at = (int)Method(View, "IndexOfChild", View).Invoke(branch, new[] { left });
            Method(Split, "AddChild", View, typeof(int)).Invoke(branch, new object[] { right, at + 1 });
            Move(hub, right);
            var width = Mathf.Round(area.width * LeftPart);
            position.SetValue(left, new Rect(0, 0, width, area.height));
            position.SetValue(right, new Rect(width, 0, area.width - width, area.height));
            Method(Split, "SetupSplitter").Invoke(branch, null);
            Method(Split, "Reflow").Invoke(branch, null);
            hub.Focus();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }

        static MethodInfo Method(Type type, string name, params Type[] arguments) =>
            type?.GetMethod(name, Any, null, arguments, null) ?? throw new MissingMethodException($"이 Unity 버전에는 {type?.Name}.{name}이(가) 없습니다.");
    }
}
