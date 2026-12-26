// 통합 모니터 › 어느 게임에나 있는 구역과 명령: 소리 · 멀티 · 리플레이 · 대화 수치. 그 기능을 쓰는 프로젝트에서만, 볼 것이 있을 때만 보인다.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GBible.Data;
using UnityEngine;

namespace GBible.EditorTools
{
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    static class HubShared
    {
        const string Dialogue = "dialogue.";
        const string Me = "모니터";

        static bool? _many;
        // 멀티를 쓰는 프로젝트인가: 플레이어마다 따로 두는 데이터가 있다.
        static bool Many
        {
            get
            {
                if (_many != null) return _many.Value;
                EditorDatabase.Changed -= Forget;
                EditorDatabase.Changed += Forget;
                return (_many = EditorDatabase.Instance.Committed.OfType<PlayerDataEntry>().Any(e => e.perPlayer)).Value;
            }
        }

        static void Forget() => _many = null;

        static NetClient Client => GameNet.Client;
        static MemoryNetwork Test => GameNet.TestNetwork as MemoryNetwork;
        static NetReplayPlayer Replay => GameNet.Replay;

        sealed class Person { public string Id = "", Name = "", State = ""; }

        static IEnumerable<Person> People()
        {
            if (GameNet.Hub != null)
                foreach (var room in GameNet.Hub.Rooms) yield return new Person { Id = "room" + room.MatchId, Name = "방 " + room.MatchId, State = string.Join(", ", room.Server.Players.Select(p => p.Name)) };
            else if (GameNet.Server != null)
                foreach (var p in GameNet.Server.Players) yield return new Person { Id = "p" + p.Id, Name = $"#{p.Id} {p.Name}", State = p.IsLocal ? "나" : p.Connected ? "접속함" : "나감" };
            else if (Client != null)
                foreach (var p in Client.Players) yield return new Person { Id = "p" + p.Id, Name = $"#{p.Id} {p.Name}", State = p.Id == HubSession.View?.LocalPlayer ? "나" : p.Connected ? "접속함" : "나감" };
            foreach (var bot in GameNet.ExtraClients.Where(b => !b.IsJoined)) yield return new Person { Id = "bot" + bot.Name, Name = "봇 " + bot.Name, State = StateOf(bot) };
        }

        static string StateOf(NetClient client) => client.State switch
        {
            NetClientState.Lobby => "로비",
            NetClientState.Queued => "매칭을 기다리는 중",
            NetClientState.MatchFound => "매치가 잡힘 — 수락을 기다리는 중",
            NetClientState.Joining => "들어가는 중",
            _ => client.IsJoined ? "들어와 있음" : client.State.ToString(),
        };

        public static void Board(HubBoard board)
        {
            board.Shared = true;
            var net = board.Area("멀티", () => GameNet.IsOnline)
                .Line("역할", () => (GameNet.Hub != null ? "매칭큐 서버" : GameNet.IsTestMode ? "시험 모드" : GameNet.IsHost ? "방장" : "참가자") + (GameNet.Sessions.FirstOrDefault(s => s.session == HubSession.View).name is string seen ? " · 보는 쪽 " + seen : ""))
                .Line("내 상태", () => Client == null ? "판정하는 쪽(지연 없음)" : $"{(GameNet.IsReconnecting ? "다시 접속하는 중" : StateOf(Client))} · 핑 {Client.RoundTrip * 1000:0}ms")
                .Line("접속 주소", () => string.IsNullOrEmpty(GameNet.Address) ? "없음" : GameNet.Address, copy: true)
                .Line("시험 지연(ms)", () => Test == null ? "시험 모드에서만" : HubValues.Text(Test.Latency * 1000), edit: () => Test == null ? null : HubValues.Of("시험 지연", () => Test.Latency * 1000, v => Test.Latency = Math.Max(0, v) / 1000))
                .Line("시험 흔들림(ms)", () => Test == null ? "시험 모드에서만" : HubValues.Text(Test.Jitter * 1000), edit: () => Test == null ? null : HubValues.Of("시험 흔들림", () => Test.Jitter * 1000, v => Test.Jitter = Math.Max(0, v) / 1000));
            net.Objects(People, p => p.State, name: p => p.Name, id: p => p.Id).Buttons("보는 쪽 바꾸기");

            board.Area("리플레이", () => GameNet.IsReplaying)
                .Gauge("본 데까지(초)", () => Replay.Time, () => Replay.Duration, edit: () => HubValues.Of("본 데까지", () => Replay.Time, v => Replay.Seek(v)), warn: false)
                .Line("빠르기", () => "× " + HubValues.Text(Replay.Speed), edit: () => HubValues.Of("빠르기", () => Replay.Speed, v => Replay.Speed = Math.Max(0.05, v)))
                .Line("무엇", () => Replay.Replay.Source);

            var sound = new HubSound(board.Host);
            board.Area("소리", () => HubSound.Tape.Any, false, HubSound.Tape.Brief)
                .Line("전체 음량", () => HubSound.Loud(AudioChannel.Master), edit: () => HubSound.Volume("전체 음량", AudioChannel.Master))
                .View(sound, sound.Tick)
                .Buttons("음소거", "소리 모두 멈추기");

            board.Of<ActiveStatus>("상태 효과", HubStatuses.NameOf, HubStatuses.Sheet);
            board.Of<AchievementDefinition>("도전과제", g => g.DisplayName ?? g.Id, sheet => sheet.Line("얼마나", Progress).Line("조건", g => Trigger.NaturalOrNone(g.When, HubSession.View)).Link("DB 항목", g => HubSources.Entry(g.Id)));
            board.Of<StatDefinition>("로그", d => d.DisplayName ?? d.Id, sheet => sheet
                .Line("지금 값", Kept, d => HubValues.Find(HubSession.View, PlayerDataKeys.Stat(d.Id)))
                .Line("세는 법", d => (d.Scope == StatScope.Run ? "이번 판" : "누적") + " · " + StatSystem.AggregateText(d.Aggregate))
                .Link("DB 항목", d => HubSources.Entry(d.Id)));

            bool Any<T>(Func<GameSession, IEnumerable<T>> of) => HubSession.View != null && of(HubSession.View).Any();
            IEnumerable<AchievementDefinition> Goals() => HubSession.View.Achievements.Definitions;
            board.Area("도전과제", () => Any(s => s.Achievements.Definitions), false, () => $"{Goals().Count(Reached)} / {Goals().Count()}")
                .Objects(() => Goals().OrderBy(Reached), Progress, id: g => g.Id)
                .Buttons("도전과제 달성", "도전과제 조건 채우기", "도전과제 처음으로");

            board.Area("로그", () => Any(s => s.Stats.Definitions), false, () => $"{HubSession.View.Stats.Definitions.Count()}개")
                .Objects(() => HubSession.View.Stats.Definitions, Kept, id: d => d.Id)
                .Buttons("로그를 이벤트로 올리기", "이번 판 수치 초기화");

            board.Area("비어 있는 필수 값", () => Any(s => s.Data.MissingRequired))
                .Objects(() => HubSession.View.Data.MissingRequired.Select(m => new Person { Id = m.key + m.where, Name = HubSession.View.Data.LabelOf(m.key), State = DataModel.NaturalPath(HubSession.View.Data.TypeOf(m.key), m.where) }), m => m.State, name: m => m.Name, id: m => m.Id);

            board.Area("세션", () => HubSession.View != null, false, () => $"게임 시각 {HubValues.Text(Math.Round(HubSession.View.Clock.Time, 1))}초")
                .Line("난수 시드", () => HubSession.View.Random.MasterSeed.ToString(), edit: () => new HubValue
                {
                    Label = "난수 시드", Type = typeof(ulong), Now = () => (true, HubSession.View.Random.MasterSeed),
                    Set = to => HubSession.Edit("난수 시드 고치기", game => game.Session.Random.Reseed((ulong)to)),
                })
                .Line("저장 칸", () => GBibleRuntime.Slot.Length == 0 ? "기본" : GBibleRuntime.Slot)
                .Line("되돌릴 수 있는 행동", () => HubSession.View.UndoCount.ToString())
                .Buttons("판 저장", "판 불러오기", "새 판");

            board.Area("대화 수치", () => HubSession.View != null && HubSession.View.Data.Keys.Any(k => k.StartsWith(Dialogue, StringComparison.Ordinal)))
                .Tree(() => HubValues.Tops(HubSession.View, k => k.StartsWith(Dialogue, StringComparison.Ordinal)));
        }

        static bool Reached(AchievementDefinition goal) => HubSession.View.Achievements.IsUnlocked(goal.Id);
        static string Progress(AchievementDefinition goal) => Reached(goal) ? "달성함" : HubSession.View.Achievements.TryGetProgress(goal.Id, out var now, out var most) ? $"{HubValues.Text(now)} / {HubValues.Text(most)}" : "아직";
        static string Kept(StatDefinition stat) => HubValues.Show(HubSession.View.Data.Get(PlayerDataKeys.Stat(stat.Id)));

        public static IEnumerable<HubCommand> Commands()
        {
            HubCommand One(string group, string name, Action run, Func<bool> when, string note = null, Func<bool> on = null) => new HubCommand { Group = group, Name = name, Note = note, Run = run, When = when, On = on };
            HubCommand Ask(string group, string name, HubInput[] inputs, Action<string[]> run, Func<bool> when, string note = null) => new HubCommand { Group = group, Name = name, Note = note, Inputs = inputs, RunWith = run, When = when };
            double Number(string text) => (double)HubValues.Parse(text, typeof(double));
            int Whole(string text) => (int)HubValues.Parse(text, typeof(int));
            HubInput Port() => new HubInput { Name = "포트", Value = GameNet.DefaultPort.ToString() };
            HubInput Address() => new HubInput { Name = "주소", Value = "127.0.0.1:" + GameNet.DefaultPort };

            if (Many || GameNet.IsOnline)
            {
                bool Alone() => !GameNet.IsOnline && !GameNet.IsReplaying;
                yield return Ask("멀티", "시험 모드 켜기", new[] { new HubInput { Name = "지연(ms)", Value = "80" }, new HubInput { Name = "흔들림(ms)", Value = "20" }, new HubInput { Name = "봇", Value = "0" } },
                    v => GameNet.StartTestMode(Number(v[0]) / 1000, Number(v[1]) / 1000, Whole(v[2]), Me), Alone, "이 프로그램 안에 서버를 두고 혼자서 멀티 규칙을 시험합니다. 봇은 접속만 한 플레이어입니다.");
                yield return Ask("멀티", "방 만들기(직접 접속)", new[] { Port() }, v => GameNet.HostDirect(Whole(v[0]), Me), Alone, "접속 주소는 '지금' 칸의 멀티에 나옵니다.");
                yield return Ask("멀티", "방 참가(직접 접속)", new[] { Address() }, v => GameNet.JoinDirect(v[0], Me), Alone);
                yield return Ask("멀티", "매칭큐 서버 열기", new[] { Port(), new HubInput { Name = "한 판의 사람 수", Value = "2" } }, v => GameNet.StartMatchServer(Whole(v[0]), Whole(v[1])), Alone);
                yield return Ask("멀티", "매칭 찾기", new[] { Address() }, v => GameNet.FindMatch(v[0], Me), Alone);
                yield return Ask("멀티", "보는 쪽 바꾸기", new[] { new HubInput { Name = "보는 쪽", Empty = "판정하는 쪽", Choices = () => GameNet.Sessions.Select(s => (s.name, s.name)) } },
                    v => HubSession.Look = v[0].Length == 0 ? null : v[0], () => GameNet.Sessions.Count() > 1, "참가자를 고르면 그 화면이 받은 값이 보입니다(서버와 견줄 때). 값을 고치면 판정하는 쪽에 들어갑니다.");
                yield return One("멀티", "줄 서기", () => Client.Queue(), () => Client?.State == NetClientState.Lobby);
                yield return One("멀티", "줄 서기 취소", () => Client.CancelQueue(), () => Client?.State == NetClientState.Queued);
                yield return One("멀티", "매치 수락", () => Client.AnswerMatch(true), () => Client?.State == NetClientState.MatchFound);
                yield return One("멀티", "매치 거절", () => Client.AnswerMatch(false), () => Client?.State == NetClientState.MatchFound);
                yield return One("멀티", "끊김 시험", GameNet.SimulateDrop, () => Client != null, "연결을 끊습니다. 다시 접속하는지 봅니다.");
                yield return One("멀티", "나가기(혼자 하기)", GameNet.Leave, () => GameNet.IsOnline, "시험 모드도 이것으로 끕니다.");
                yield return Ask("멀티", "서버에 명령 시키기", new[] { new HubInput { Name = "명령", Choices = () => HubSession.View.Debug.All.Select(c => (c.Group + "/" + c.Name, c.Group + " › " + c.Name)) } },
                    v => { var at = v[0].IndexOf('/'); Client.RunDeveloperCommand(v[0].Substring(0, at), v[0].Substring(at + 1)); }, () => Client != null && HubSession.Authority == null, "참가자 화면에서 남의 서버의 개발 명령을 부릅니다.");
            }

            yield return One("소리", "음소거", () => GameAudio.SetMuted(AudioChannel.Master, !GameAudio.IsMuted(AudioChannel.Master)), () => Application.isPlaying, "켜 두면 모든 소리가 들리지 않습니다. 게임을 끄면 풀립니다.", () => GameAudio.IsMuted(AudioChannel.Master));
            yield return One("소리", "소리 모두 멈추기", () => GameAudio.StopAll(0.2f), () => HubSound.Tape.Notes.Any(n => n.On), "지금 나는 소리를 모두 멈춥니다. 다음에 나는 소리는 그대로 납니다.");

            yield return One("리플레이", "녹화", () => GameNet.RecordReplays = !GameNet.RecordReplays, () => !GameNet.IsReplaying, "켜 두면 판을 녹화합니다. 혼자이거나 방장이면 모두, 참가자는 들어갈 때부터 담깁니다.", () => GameNet.RecordReplays);
            IEnumerable<(string, string)> Kept()
            {
                if (GameNet.Recording != null) yield return ("now", $"지금 녹화 · {GameNet.Recording.Duration:0}초");
                if (GameNet.LastReplay != null) yield return ("last", $"지난 녹화 · {GameNet.LastReplay.Duration:0}초");
            }
            NetReplay Which(string id) => id == "now" ? GameNet.Recording : GameNet.LastReplay;
            bool Any() => !GameNet.IsReplaying && (GameNet.Recording != null || GameNet.LastReplay != null);
            yield return Ask("리플레이", "녹화 저장", new[] { new HubInput { Name = "무엇", Choices = Kept } }, v => Debug.Log("[통합 모니터] 녹화를 저장했습니다: " + GameNet.SaveReplay(Which(v[0]))), Any, "저장한 자리는 콘솔에 나옵니다.");
            yield return Ask("리플레이", "녹화 틀기", new[] { new HubInput { Name = "무엇", Choices = () => Kept().Concat(GameNet.ReplayFiles().Select(f => (f, Path.GetFileNameWithoutExtension(f)))) } },
                v => { if (v[0] == "now" || v[0] == "last") GameNet.PlayReplay(Which(v[0])); else GameNet.PlayReplay(v[0]); }, () => Any() || !GameNet.IsReplaying && GameNet.RecordReplays);
            yield return One("리플레이", "이어서 틀기", () => { if (Replay.AtEnd) Replay.Seek(0); Replay.Playing = !Replay.Playing; }, () => GameNet.IsReplaying, null, () => Replay.Playing);
            yield return One("리플레이", "한 칸 넘기기", () => Replay.Step(), () => GameNet.IsReplaying);
            yield return One("리플레이", "그만 보기", GameNet.StopReplay, () => GameNet.IsReplaying);
        }
    }
}
