// 이야기 진행 창구(StoryHost)를 화면 세션에 물린다: 프레임 시간 · 저장 직전에 진행 적기 · 판을 불러온 뒤 이어 가기.
// 무대(StoryStage — 인물 · 소품 · 컷을 월드에 그린다)는 여기서 만들어 창구에 물린다. 화면(대화 · 선택 · 전투)은 StoryDriver.Host를 읽고 입력을 넘긴다(Host.Scene.Advance · Choose).
// 이야기 씬을 정했으면(StoryScene) 이야기는 그 씬(또는 씬 흐름을 붙잡은 테스트 씬)에서만 흐른다: 다른 씬(타이틀 · 전투)에 나가 있는 동안 장면은 멈춘 채 살아 있고 무대는 꺼진다. 씬 전환이 덮고 있는 동안은 모습만 그리고 시간은 흘리지 않는다.
// 프로젝트의 시작 코드는 Bootstrap.Started에서 Attach만 부른다(저장 직전 Flush · 불러온 뒤 Resume · 멈출 때 Detach는 StorySessions가 잇는다).
using GBible;
using UnityEngine;

namespace GBible.Dialogue
{
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed class StoryDriver : MonoBehaviour
    {
        static StoryDriver _instance;
        static StoryStage _stage;

        // 지금 화면 세션의 이야기 진행 창구(플레이 중이 아니면 null).
        public static StoryHost Host { get; private set; }

        // 지금 무대(장면이 열려 있지 않으면 꺼져 있다).
        public static StoryStage Stage => _stage;

        // 이야기가 흐르는 게임 씬의 이름(비우면 어느 씬에서나 흐른다).
        public static string StoryScene { get; private set; } = "";

        // 이야기가 흐르는 곳인가: 이야기 씬, 또는 씬 흐름을 붙잡은 테스트 씬.
        public static bool InStoryScene => string.IsNullOrEmpty(StoryScene) || GameScenes.Hold || GameScenes.Current == StoryScene;

        // Bootstrap.Started에서 부른다(플레이마다 · 슬롯을 바꿀 때마다). setup = 창구가 장면을 열기 전에 할 일(글자 속도 · 자동 진행 기다림 같은 설정 넣기).
        public static void Attach(GameSession session, string storyScene = "", System.Action<StoryHost> setup = null)
        {
            Detach();
            StoryScene = storyScene ?? "";
            _stage = StoryStage.Create();
            _stage.Allowed = InStoryScene;
            Host = new StoryHost(session, _stage);
            Host.Scene.ResolveSpeakerName = id => string.IsNullOrEmpty(id) ? "" : Texts.NameOf(id);
            Host.Scene.ResolveText = (key, text) => !string.IsNullOrEmpty(key) && Texts.Has(key) ? Texts.Get(key) : text;
            // 대사의 목소리: 목소리 채널로 낸다(목소리 없는 대사에서 앞 목소리가 멈춘다). 자동 진행은 목소리가 끝날 때까지 기다린다.
            Host.Scene.LineEntered += line =>
            {
                if (line.voice != null) GameAudio.PlayVoice(line.voice);
                else GameAudio.StopVoice();
            };
            Host.Scene.HoldAuto = () => GameAudio.IsVoicePlaying;
            setup?.Invoke(Host);
            var holder = new GameObject("[이야기 진행]") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(holder);
            _instance = holder.AddComponent<StoryDriver>();
            // 이 창구보다 먼저 판이 시작됐으면(테스트 씬 · 이어 하기) 그 자리의 장면을 연다.
            Host.Sync();
        }

        public static void Detach()
        {
            Host?.Dispose();
            Host = null;
            if (_instance != null) Destroy(_instance.gameObject);
            _instance = null;
            if (_stage != null) Destroy(_stage.gameObject);
            _stage = null;
        }

        // 저장 직전: 재생 중인 장면의 진행과 새로 읽은 대사를 판 데이터에 적는다.
        public static void Flush(GameSession session) => Host?.Flush();

        // 저장한 판 · 테스트 상황을 불러온 뒤: 장면은 저장된 자리에서, 전투는 처음부터.
        public static void Resume(GameSession session) => Host?.Resume();

        void Update()
        {
            if (Host == null) return;
            var allowed = InStoryScene;
            if (_stage != null && _stage.Allowed != allowed)
            {
                _stage.Allowed = allowed;
                if (!allowed)
                {
                    _stage.Silence();
                    _stage.Hide();
                }
                else if (Host.Scene.IsActive) _stage.Present(Host.Scene.Frame);
            }
            if (!allowed) return;
            // 씬이 막 열려 덮개가 걷히는 중: 첫 모습만 그려 두고 대사 · 연출은 걷힌 뒤에 시작한다.
            if (SceneTransitions.Busy)
            {
                if (Host.Scene.IsActive && _stage != null && !_stage.gameObject.activeSelf) _stage.Present(Host.Scene.Frame);
                return;
            }
            Host.Tick(GameView.DeltaTime);
        }
    }
}
