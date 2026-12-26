using System;
using System.IO;
using UnityEditor;

namespace GBible.EditorTools
{
    // 게임을 켜 둔 동안 AI가 코드나 리소스를 써도 그 판이 깨지지 않게 한다.
    // Unity는 창을 볼 때마다 바뀐 파일을 읽고, 플레이 중이어도 코드를 다시 컴파일해 하던 판을 무너뜨린다.
    // 그래서 게임이 켜진 동안은 저절로 읽는 것을 쉬고, 끄면 그동안 바뀐 파일을 한 번에 읽는다.
    // 값은 상관없다 — 표 가져오기와 통합 모니터는 에셋을 직접 고친다. 손으로 새로 읽기(Ctrl+R)도 그대로 된다.
    [InitializeOnLoad]
    static class PlayGuard
    {
        const string HeldKey = "MomoiProject.PlayGuard.Held";     // 쉬게 해 둔 채인가(도메인을 다시 읽어도 남는다)
        const string SinceKey = "MomoiProject.PlayGuard.Since";

        static PlayGuard()
        {
            EditorApplication.playModeStateChanged -= OnPlayMode;
            EditorApplication.playModeStateChanged += OnPlayMode;
        }

        static void OnPlayMode(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode && !SessionState.GetBool(HeldKey, false))
            {
                SessionState.SetBool(HeldKey, true);
                SessionState.SetString(SinceKey, DateTime.UtcNow.Ticks.ToString());
                AssetDatabase.DisallowAutoRefresh();
            }
            if (change == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(HeldKey, false))
            {
                SessionState.SetBool(HeldKey, false);
                AssetDatabase.AllowAutoRefresh();
                if (long.TryParse(SessionState.GetString(SinceKey, ""), out var since) && ChangedAfter(new DateTime(since, DateTimeKind.Utc)))
                    EditorApplication.delayCall += () => { if (!EditorApplication.isPlayingOrWillChangePlaymode) AssetDatabase.Refresh(); };
            }
        }

        // 켜 둔 동안 바뀐 코드 · 화면 · 리소스가 있나(에셋 값은 Unity가 직접 쓴 것이라 보지 않는다).
        internal static bool ChangedAfter(DateTime since, string folder = "Assets")
        {
            foreach (var path in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
            {
                if (path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) continue;
                if (File.GetLastWriteTimeUtc(path) > since) return true;
            }
            return false;
        }
    }
}
