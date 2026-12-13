using System;
using System.IO;
using System.Text;
using UnityEditor;

namespace GBible.EditorTools
{
    // 개발자가 켜 둔 플레이를 AI가 요청 파일로 멈춘다 — 새 코드를 컴파일하거나 테스트 · 플레이 요청을 돌려야 하는데 플레이가 막고 있을 때
    // (테스트 · 플레이 요청은 개발자의 플레이가 끝나기를 기다리기만 한다. 개발자가 플레이를 켜 둔 채 자리를 비우면 AI가 Play 버튼을 누를 수 없다).
    //   요청: Logs/MomoiProject/Stop.request(내용은 비워도 된다 — 적으면 결과에 까닭으로 남는다) → 결과: Logs/MomoiProject/StopResults.txt
    //   플레이 중이면(일시 정지 중이어도) 멈추고, 아니면 아무것도 하지 않는다. 어느 쪽이든 결과를 쓰고 요청 파일을 지운다.
    //   멈추면 그 플레이의 상태(플레이 중에 바꾼 씬 값 포함)는 사라진다 — Unity가 원래 그렇다. AI는 꼭 필요할 때만 쓰고 보고에 적는다.
    //   AI의 플레이 요청이 도는 중에 멈추면 그 요청은 멈춘 때까지의 결과로 끝난다(PlayResults.txt에 '중간에 멈춤').
    [InitializeOnLoad]
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class StopRequests
    {
        public const string RequestPath = "Logs/MomoiProject/Stop.request";
        public const string ResultPath = "Logs/MomoiProject/StopResults.txt";

        static double _checkAt;

        static StopRequests()
        {
            EditorApplication.update += Update;
        }

        static void Update()
        {
            var now = EditorApplication.timeSinceStartup;
            if (now < _checkAt) return;
            _checkAt = now + 0.5;
            if (!File.Exists(RequestPath)) return;
            // 플레이에 들어가는 중 · 나오는 중에는 끝날 때까지 기다린다.
            if (EditorApplication.isPlaying != EditorApplication.isPlayingOrWillChangePlaymode) return;

            string reason;
            try
            {
                reason = File.ReadAllText(RequestPath).Trim();
                File.Delete(RequestPath);
            }
            catch (IOException)
            {
                return;   // 아직 쓰는 중 — 다음 확인에서
            }

            var report = new StringBuilder();
            report.AppendLine($"# 플레이 멈춤 요청 결과 — {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            if (EditorApplication.isPlaying)
            {
                report.AppendLine("상태: 플레이를 멈췄습니다" + (EditorApplication.isPaused ? "(일시 정지 중이었습니다)" : "") + ".");
                if (PlayRequests.IsRunning) report.AppendLine("AI의 플레이 요청이 도는 중이었습니다 — 그 결과(PlayResults.txt)는 멈춘 때까지입니다.");
            }
            else report.AppendLine("상태: 플레이 중이 아니었습니다 — 아무것도 하지 않았습니다.");
            if (reason.Length > 0) report.AppendLine("까닭: " + reason);
            Directory.CreateDirectory(Path.GetDirectoryName(ResultPath));
            File.WriteAllText(ResultPath, report.ToString());

            if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
        }
    }
}
