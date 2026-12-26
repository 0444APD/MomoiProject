using System;
using UnityEngine;

namespace GBible
{
    // 테스트 씬을 플레이할 때의 멀티플레이.
    public enum TestNetMode
    {
        // 혼자 하기.
        [InspectorName("혼자")] Off,
        // 시험 모드: 한 프로그램 안에 서버(화면 없음) + 이 화면은 그 클라이언트(메모리 전송, 일부러 지연).
        [InspectorName("시험 모드")] TestMode,
        // 방 생성: 직접 접속으로 방을 만든다(이 화면 = 방장).
        [InspectorName("방 생성")] Host,
        // 방 참가: 직접 접속으로 들어간다.
        [InspectorName("방 참가")] Join,
    }

    // 테스트 씬: 프로젝트마다 AI가 만드는 씬(Assets/MomoiProject/Scenes/Test.unity)에 이 컴포넌트를 하나 둔다.
    //   플레이하면 ① 'test' 슬롯으로 옮겨(개발자의 실제 저장을 건드리지 않음) ② 시작 테스트 상황을 불러오고(비었거나 불러오지 못하면 새 판 — 개발 빌드는 빌드에 같이 넣은 상황도 찾는다)
    //   ③ 멀티로 시작하게 정했으면 그 모드로 들어간다. 그 뒤의 조작(상황 저장 · 불러오기 · 시간 · 되돌리기 · 멀티 · 리플레이 · 개발 명령)은 통합 모니터에서 한다.
    // 에디터와 개발 빌드에서만 돈다(출시 빌드에서는 아무것도 하지 않는다). 다른 컴포넌트보다 먼저 돈다.
    [DefaultExecutionOrder(-10000)]
    [AddComponentMenu("MomoiProject/테스트 씬")]
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed class TestScene : MonoBehaviour
    {
        [Tooltip("시작할 테스트 상황(Assets/MomoiProject/Data/Tests — 개발 빌드에도 같이 들어간다). 비우거나 불러오지 못하면 새 판")] public string scenario = "";
        [Tooltip("이 테스트 씬이 복사해 온 게임 씬의 이름(TestSceneSetup이 넣는다). DB › 화면의 '열 씬'에 이 이름이 있으면 테스트 씬에서도 그 화면이 열린다")] public string sourceScene = "";
        [Tooltip("글자 시드. 비우면 상황의 시드(상황이 없으면 무작위)")] public string seed = "";
        [Tooltip("켜면 'test' 슬롯에서 돈다 — 개발자의 실제 저장(기본 슬롯)을 건드리지 않는다")] public bool separateSlot = true;
        [Tooltip("시작할 때의 게임 속도"), Range(0f, 8f)] public float speed = 1f;

        [Header("멀티플레이")]
        [Tooltip("플레이할 때 멀티로 시작: 시험 모드(한 프로그램) · 방 생성 · 방 참가(직접 접속)")] public TestNetMode multiplayer = TestNetMode.Off;
        [Tooltip("시험 모드: 한쪽 방향 지연(초)"), Range(0f, 1f)] public float latency = 0.08f;
        [Tooltip("시험 모드: 지연 흔들림(±초)"), Range(0f, 0.5f)] public float jitter = 0.02f;
        [Tooltip("시험 모드: 화면 없는 클라이언트 수(명단·공개 범위 시험)"), Range(0, 7)] public int extraClients;
        [Tooltip("방 생성: 열 포트")] public int port = GameNet.DefaultPort;
        [Tooltip("방 참가: 주소(IP:포트)")] public string address = "127.0.0.1:7777";
        [Tooltip("멀티에서 보일 이름(비우면 컴퓨터 사용자 이름)")] public string playerName = "";

        public const string Slot = "test";

        static bool Allowed => Application.isEditor || Debug.isDebugBuild;

        void Awake()
        {
            if (!Allowed)
            {
                enabled = false;
                return;
            }
            // 테스트 씬에 머문다: 판 값이 다른 씬을 가리켜도 씬 흐름이 씬을 바꾸지 않는다.
            GameScenes.Hold = true;
            if (separateSlot) GBibleRuntime.UseSlot(Slot, remember: false, ownProfile: true);
            var session = GBibleRuntime.Session;
            if (session == null) return;
            ulong? fixedSeed = string.IsNullOrWhiteSpace(seed) ? (ulong?)null : RandomStreams.SeedOf(seed);
            StartRun(session, scenario, fixedSeed);
            GameTime.SetSpeed(speed);
            StartNet(fixedSeed);
        }

        // 시작 상황으로 판을 연다. 비었거나 불러오지 못하면(파일 없음·형식이 틀림·데이터 구조가 바뀜) 새 판(시드 + 새 판 행동) — 빈 판으로 시작하지 않게.
        static void StartRun(GameSession session, string start, ulong? fixedSeed)
        {
            if (!string.IsNullOrWhiteSpace(start))
            {
                bool loaded;
                try { loaded = TestScenarios.Load(session, start, fixedSeed); }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    loaded = false;
                }
                if (loaded) return;
                Debug.LogWarning($"[MomoiProject] 테스트 씬: 테스트 상황 '{start}'를 불러오지 못해 새 판으로 시작합니다(이유는 콘솔 · 통합 모니터의 기록).");
            }
            GBibleRuntime.StartNewRun(session, fixedSeed);
        }

        string NameOrDefault() => string.IsNullOrWhiteSpace(playerName) ? Environment.UserName : playerName.Trim();

        void StartNet(ulong? fixedSeed)
        {
            switch (multiplayer)
            {
                case TestNetMode.TestMode:
                    var start = scenario;
                    // 서버 세션의 판: 시작 상황이 있으면 그것을, 없거나 불러오지 못하면 새 판(시드 + 새 판 행동).
                    GameNet.StartTestMode(latency, jitter, extraClients, NameOrDefault(), server => StartRun(server, start, fixedSeed));
                    break;
                case TestNetMode.Host:
                    GameNet.HostDirect(port, NameOrDefault());
                    break;
                case TestNetMode.Join:
                    GameNet.JoinDirect(address, NameOrDefault());
                    break;
            }
        }
    }
}
