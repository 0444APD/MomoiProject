using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace GBible.EditorTools
{
    // 게임 뷰 해상도 요청 — AI가 찍기 · 녹화 전에 게임 뷰를 고정 해상도(예: 1920x1080)로 바꾸고, 끝나면 개발자가 쓰던 크기로 되돌린다.
    // 게임 뷰가 작게 도킹돼 있으면(예: 691×344) 캡처 · 녹화의 글이 읽히지 않아서 둔다(플레이 요청의 capture · record는 게임 뷰 크기로 찍는다).
    //   요청: Logs/MomoiProject/GameView.request 한 줄 — "1920x1080"(그 크기로) 또는 "restore"(되돌리기). 결과: Logs/MomoiProject/GameViewResults.txt
    //   Unity 내부 형식(GameView · GameViewSizes)을 리플렉션으로 쓴다(개발 도구) — Unity가 바꾸면 결과에 실패를 적고 아무것도 바꾸지 않는다.
    [InitializeOnLoad]
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class GameViewRequests
    {
        public const string RequestPath = "Logs/MomoiProject/GameView.request";
        public const string ResultPath = "Logs/MomoiProject/GameViewResults.txt";
        const string SavedKey = "MomoiProject.GameView.SavedIndex";
        static double _checkAt;

        static GameViewRequests()
        {
            EditorApplication.update += Update;
        }

        static void Update()
        {
            if (EditorApplication.timeSinceStartup < _checkAt) return;
            _checkAt = EditorApplication.timeSinceStartup + 0.5;
            if (!File.Exists(RequestPath)) return;
            var text = File.ReadAllText(RequestPath).Trim();
            File.Delete(RequestPath);
            string result;
            try { result = Apply(text); }
            catch (Exception e) { result = "✗ " + e.Message; }
            File.WriteAllText(ResultPath, $"# 게임 뷰 요청 — {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n{text} — {result}\n");
        }

        static string Apply(string text)
        {
            var editor = typeof(UnityEditor.Editor).Assembly;
            var viewType = editor.GetType("UnityEditor.GameView");
            var sizesType = editor.GetType("UnityEditor.GameViewSizes");
            var sizeType = editor.GetType("UnityEditor.GameViewSize");
            var sizeKind = editor.GetType("UnityEditor.GameViewSizeType");
            if (viewType == null || sizesType == null || sizeType == null || sizeKind == null) return "✗ Unity 내부 형식을 찾지 못함";
            var views = Resources.FindObjectsOfTypeAll(viewType);
            if (views.Length == 0) return "✗ 열린 게임 뷰가 없음";
            var view = views[0];
            var selected = viewType.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (selected == null) return "✗ selectedSizeIndex 없음";

            if (text == "restore")
            {
                var saved = SessionState.GetInt(SavedKey, -1);
                if (saved < 0) return "되돌릴 것 없음";
                selected.SetValue(view, saved);
                SessionState.EraseInt(SavedKey);
                ((EditorWindow)view).Repaint();
                return $"되돌림(크기 칸 {saved})";
            }

            var parts = text.ToLowerInvariant().Split('x');
            if (parts.Length != 2 || !int.TryParse(parts[0], out var width) || !int.TryParse(parts[1], out var height)) return "✗ '1920x1080' 또는 'restore'로 적으세요";

            var instance = typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null);
            var groupType = sizesType.GetProperty("currentGroupType").GetValue(instance);
            var group = sizesType.GetMethod("GetGroup").Invoke(instance, new[] { groupType });
            var label = $"AI 캡처 {width}x{height}";
            var texts = (string[])group.GetType().GetMethod("GetDisplayTexts").Invoke(group, null);
            var index = Array.FindIndex(texts, t => t.StartsWith(label, StringComparison.Ordinal));
            if (index < 0)
            {
                var size = sizeType.GetConstructor(new[] { sizeKind, typeof(int), typeof(int), typeof(string) })
                    .Invoke(new object[] { Enum.ToObject(sizeKind, 1), width, height, label });   // 1 = 고정 해상도
                group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size });
                texts = (string[])group.GetType().GetMethod("GetDisplayTexts").Invoke(group, null);
                index = Array.FindIndex(texts, t => t.StartsWith(label, StringComparison.Ordinal));
            }
            if (index < 0) return "✗ 크기 칸을 만들지 못함";
            if (SessionState.GetInt(SavedKey, -1) < 0) SessionState.SetInt(SavedKey, (int)selected.GetValue(view));
            selected.SetValue(view, index);
            ((EditorWindow)view).Repaint();
            return $"바꿈(크기 칸 {index})";
        }
    }
}
