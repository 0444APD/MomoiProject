// Assets/Dev/Checks/CheckPanel.cs — PendingChecks.md 점검용. 점검이 끝나면 Assets/Dev/Checks 폴더째 지운다.
// 빌드한 게임에는 통합 모니터가 없으므로, 게임 화면 왼쪽 위에 점검에 쓸 단추를 띄운다(F1로 펴고 접는다. 에디터 · 개발 빌드만).
using System;
using System.Collections.Generic;
using System.Linq;
using GBible;
using UnityEngine;

namespace MomoiChecks
{
    public sealed class CheckPanel : MonoBehaviour
    {
        const int WindowId = 0x6D6F6D6F;   // IMGUI 창 번호(다른 창과 겹치지 않게 고정)

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            if (Application.isEditor || Debug.isDebugBuild) DontDestroyOnLoad(new GameObject("점검 패널", typeof(CheckPanel)));
        }

        bool _open = true;
        Vector2 _scroll;
        string _saveName = "", _message = "", _address = "127.0.0.1:7777";
        Rect _window = new Rect(12, 12, 340, 560);
        readonly List<string> _picked = new List<string>();
        // 디스크 목록(테스트 상황 · 리플레이 파일)은 1초에 한 번만 다시 읽는다(OnGUI는 한 프레임에 여러 번 불린다).
        float _listsAt = -1;
        string[] _scenarioNames = Array.Empty<string>(), _replayFiles = Array.Empty<string>();

        // 이름은 테스트 씬 컴포넌트의 Player Name, 비었으면 컴퓨터 사용자 이름.
        static string Name() => FindAnyObjectByType<TestScene>() is TestScene scene && !string.IsNullOrWhiteSpace(scene.playerName) ? scene.playerName.Trim() : Environment.UserName;

        // 판을 바꾸는 쪽: 이 프로그램에 서버 세션이 있으면 그것, 남의 방에 들어갔거나 리플레이 중이면 없음.
        static GameSession Authority => GameNet.Server?.Session ?? (GameNet.Client == null && !GameNet.IsReplaying ? GBibleRuntime.Session : null);

        void RefreshLists()
        {
            if (Time.unscaledTime < _listsAt) return;
            _listsAt = Time.unscaledTime + 1f;
            _scenarioNames = TestScenarios.Names().ToArray();
            _replayFiles = GameNet.ReplayFiles().Take(5).ToArray();
        }

        // 선택 대기: 후보를 눌러 고르고 답한다.
        void DrawChoices(GameSession session)
        {
            foreach (var choice in session.Choices.All)
            {
                GUILayout.Space(6);
                GUILayout.Label($"선택 대기 · {choice.prompt}");
                foreach (var option in choice.options)
                {
                    var on = _picked.Contains(option.id);
                    if (GUILayout.Toggle(on, option.DisplayText()) == on) continue;
                    if (on) _picked.Remove(option.id); else _picked.Add(option.id);
                }
                if (GUILayout.Button("답하기")) Run(() => { session.Game.Answer(choice.id, _picked.ToArray<object>()); _picked.Clear(); }, "답했습니다");
            }
        }

        void OnGUI()
        {
            if (GBibleRuntime.Session == null) return;
            // 키는 IMGUI 이벤트로 받는다(입력 방식 — 예전 Input·Input System — 과 상관없이 돈다).
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.F1)
            {
                _open = !_open;
                Event.current.Use();
            }
            if (!_open)
            {
                if (GUI.Button(new Rect(12, 12, 90, 24), "점검(F1)")) _open = true;
                return;
            }
            _window = GUILayout.Window(WindowId, _window, DrawWindow, "점검 패널");
        }

        void DrawWindow(int id)
        {
            var session = GBibleRuntime.Session;
            RefreshLists();
            GUILayout.BeginHorizontal();
            GUILayout.Label($"슬롯 '{GBibleRuntime.Slot}' · 시각 {session.Clock.Time:0.0}초");
            if (GUILayout.Button("접기", GUILayout.Width(48))) _open = false;
            GUILayout.EndHorizontal();
            _scroll = GUILayout.BeginScrollView(_scroll);

            // 시간·Undo
            GUILayout.Label("시간");
            GUILayout.BeginHorizontal();
            foreach (var s in new[] { 0.5f, 1f, 2f, 4f })
                if (GUILayout.Toggle(Mathf.Approximately(GameTime.Speed, s), $"×{s}", "Button")) GameTime.SetSpeed(s);
            if (GUILayout.Button(GameTime.IsPaused ? "계속" : "멈춤")) GameTime.TogglePause("점검");
            GUILayout.EndHorizontal();
            // Undo·새 판·테스트 상황은 판을 가진 쪽(서버)에서 한다.
            var authority = Authority;
            var client = GameNet.Client;
            GUILayout.BeginHorizontal();
            if (authority != null)
            {
                GUI.enabled = authority.UndoCount > 0 && !authority.Data.InTransaction;
                if (GUILayout.Button($"Undo ({authority.UndoCount})")) Run(() => authority.Undo());
                GUI.enabled = true;
                if (GUILayout.Button("새 판")) Run(() =>
                {
                    GBibleRuntime.StartNewRun(authority);
                });
            }
            else if (client != null)
            {
                if (GUILayout.Button("Undo(서버)")) Run(() => client.RunDeveloperCommand("세션", "Undo (Undo)"), "서버에 보냄");
                if (GUILayout.Button("새 판(서버)")) Run(() => client.RunDeveloperCommand("저장", "새 판"), "서버에 보냄");
            }
            GUILayout.EndHorizontal();

            DrawChoices(session);
            DrawNet(session);
            DrawReplay();

            // 테스트 상황
            GUILayout.Space(6);
            GUILayout.Label("테스트 상황");
            if (authority == null) GUILayout.Label("남의 서버에 들어가 있어 저장·불러오기는 서버에서 합니다.");
            else
            {
                GUILayout.BeginHorizontal();
                _saveName = GUILayout.TextField(_saveName);
                GUI.enabled = !string.IsNullOrWhiteSpace(_saveName);
                if (GUILayout.Button("지금 저장", GUILayout.Width(80))) Run(() => TestScenarios.Save(authority, _saveName), $"저장: {_saveName}");
                GUI.enabled = true;
                GUILayout.EndHorizontal();
                foreach (var name in _scenarioNames)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(name);
                    if (GUILayout.Button("불러오기", GUILayout.Width(80))) LoadScenario(authority, name);
                    GUILayout.EndHorizontal();
                }
            }

            // 테스트 명령(DB › 개발 명령 · 코드 등록)
            foreach (var group in session.Debug.All.GroupBy(c => c.Group ?? "개발"))
            {
                GUILayout.Space(6);
                GUILayout.Label(group.Key);
                foreach (var command in group)
                    if (GUILayout.Button(new GUIContent(command.Name, command.Description ?? ""))) Run(command.Execute, command.Name);
            }

            if (!string.IsNullOrEmpty(_message))
            {
                GUILayout.Space(6);
                GUILayout.Label(_message);
            }
            GUILayout.EndScrollView();
            GUI.DragWindow();
        }

        // 멀티: 시작·상태(내 번호·명단·핑)·시험 모드 지연·나가기.
        void DrawNet(GameSession session)
        {
            GUILayout.Space(6);
            GUILayout.Label("멀티");
            if (!GameNet.IsOnline)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("시험 모드")) Run(() => GameNet.StartTestMode(0.08, 0.02, 0, Name()), "시험 모드");
                if (GUILayout.Button($"방 생성 :{GameNet.DefaultPort}")) Run(() => GameNet.HostDirect(GameNet.DefaultPort, Name()), "방을 만들었습니다");
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                _address = GUILayout.TextField(_address);
                if (GUILayout.Button("방 참가", GUILayout.Width(80))) Run(() => GameNet.JoinDirect(_address, Name()), "참가하는 중…");
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button($"매칭큐 서버 :{GameNet.DefaultPort}")) Run(() => GameNet.StartMatchServer(GameNet.DefaultPort), "매칭큐 서버를 열었습니다");
                if (GUILayout.Button("매칭 찾기(주소)")) Run(() => GameNet.FindMatch(_address, Name()), "매칭큐 서버에 들어가는 중…");
                GUILayout.EndHorizontal();
                return;
            }
            if (GameNet.Hub is NetHub hub)
            {
                GUILayout.Label($"매칭큐 서버 · 로비 {hub.LobbyCount}명 · 방 {hub.Rooms.Count}개");
                GUILayout.Label("접속 주소: " + GameNet.Address);
                foreach (var room in hub.Rooms)
                    GUILayout.Label($"  방 {room.MatchId}{(room.Ready ? "" : " (기다리는 중)")}: {string.Join(", ", room.Server.Players.Select(p => p.Name + (p.Connected ? "" : "(나감)")))}");
                if (GUILayout.Button("서버 닫기")) Run(GameNet.Leave, "닫았습니다");
                return;
            }
            var client = GameNet.Client;
            if (client != null && client.Account != null && !client.IsJoined && client.State != NetClientState.Joining)
            {
                // 매칭큐 로비.
                GUILayout.Label($"{client.Account.Name} · 점수 {client.Account.Rating:0} · {client.Account.Wins}승 {client.Account.Losses}패 {client.Account.Draws}무");
                switch (client.State)
                {
                    case NetClientState.Lobby:
                        if (GUILayout.Button("줄 서기")) Run(() => client.Queue(), "줄을 섰습니다");
                        break;
                    case NetClientState.Queued:
                        GUILayout.Label("매칭을 기다리는 중…");
                        if (GUILayout.Button("취소")) Run(client.CancelQueue);
                        break;
                    case NetClientState.MatchFound:
                        GUILayout.Label("매치 성사: " + string.Join(", ", client.Match?.Players ?? Array.Empty<string>()));
                        GUILayout.BeginHorizontal();
                        if (GUILayout.Button("수락")) Run(() => client.AnswerMatch(true), "수락했습니다");
                        if (GUILayout.Button("거절")) Run(() => client.AnswerMatch(false), "거절했습니다");
                        GUILayout.EndHorizontal();
                        break;
                }
                if (GUILayout.Button("나가기(혼자 하기)")) Run(GameNet.Leave, "혼자 하기로 돌아왔습니다");
                return;
            }
            var role = GameNet.IsTestMode ? "시험 모드" : GameNet.IsHost ? "방장" : "클라이언트";
            var state = client == null ? "" : client.IsJoined ? $" · 핑 {client.RoundTrip * 1000:0}ms" : $" · {client.State}";
            GUILayout.Label($"{role} · 내 번호 #{session.LocalPlayer}{state}");
            if (GameNet.IsHost) GUILayout.Label("접속 주소: " + GameNet.Address);
            if (GameNet.Server != null)
                foreach (var player in GameNet.Server.Players) GUILayout.Label($"  #{player.Id} {player.Name}{(player.Connected ? "" : " (나감)")}");
            else if (client != null)
                foreach (var player in client.Players) GUILayout.Label($"  #{player.Id} {player.Name}{(player.Connected ? "" : " (나감)")}");
            if (GameNet.TestNetwork is MemoryNetwork net)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"지연 {net.Latency * 1000:0}ms", GUILayout.Width(90));
                net.Latency = GUILayout.HorizontalSlider((float)net.Latency, 0f, 0.5f);
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                GUILayout.Label($"흔들림 {net.Jitter * 1000:0}ms", GUILayout.Width(90));
                net.Jitter = GUILayout.HorizontalSlider((float)net.Jitter, 0f, 0.2f);
                GUILayout.EndHorizontal();
            }
            if (client != null && GUILayout.Button(GameNet.IsReconnecting ? "다시 접속하는 중…" : "끊김 시험(다시 접속)")) Run(GameNet.SimulateDrop, "연결을 끊었습니다");
            if (GUILayout.Button("나가기(혼자 하기)")) Run(GameNet.Leave, "혼자 하기로 돌아왔습니다");
        }

        // 리플레이: 녹화 켜기·저장·틀기(지난 녹화·파일)·재생 조작.
        void DrawReplay()
        {
            GUILayout.Space(6);
            GUILayout.Label("리플레이");
            if (GameNet.Replay is NetReplayPlayer player)
            {
                GUILayout.Label($"{player.Replay.Source} · {player.Time:0.0} / {player.Duration:0.0}초");
                var seek = GUILayout.HorizontalSlider((float)player.Time, 0f, (float)Math.Max(0.01, player.Duration));
                if (Math.Abs(seek - player.Time) > 0.05) player.Seek(seek);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(player.Playing ? "멈춤" : "재생"))
                {
                    if (player.AtEnd) player.Seek(0);
                    player.Playing = !player.Playing;
                }
                if (GUILayout.Button("한 칸")) player.Step();
                foreach (var s in new[] { 0.5, 1, 2, 4 })
                    if (GUILayout.Toggle(Math.Abs(player.Speed - s) < 0.001, $"×{s}", "Button")) player.Speed = s;
                GUILayout.EndHorizontal();
                if (GUILayout.Button("그만 보기(혼자 하기)")) Run(GameNet.StopReplay, "혼자 하기로 돌아왔습니다");
                return;
            }
            GameNet.RecordReplays = GUILayout.Toggle(GameNet.RecordReplays, GameNet.Recording is NetReplay recording ? $"녹화 중 · {recording.Duration:0}초" : "녹화(혼자·방장 = 모두, 클라이언트 = 들어갈 때부터)");
            // 지금 녹화와 지난 녹화(나가거나 세션이 다시 시작되며 끝난 것)를 따로 — 나가자마자 새 녹화가 시작돼도 방금 녹화를 틀 수 있게.
            ReplayRow("지금", GameNet.Recording);
            ReplayRow("지난", GameNet.LastReplay);
            foreach (var file in _replayFiles)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(System.IO.Path.GetFileNameWithoutExtension(file));
                if (GUILayout.Button("틀기", GUILayout.Width(60))) Run(() => GameNet.PlayReplay(file), "리플레이");
                GUILayout.EndHorizontal();
            }
        }

        void ReplayRow(string label, NetReplay replay)
        {
            if (replay == null) return;
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{label} 녹화 · {replay.Duration:0}초", GUILayout.Width(120));
            if (GUILayout.Button("저장"))
            {
                string path = null;
                Run(() => path = GameNet.SaveReplay(replay));
                if (path != null) _message = "저장: " + path;
            }
            if (GUILayout.Button("틀기")) Run(() => GameNet.PlayReplay(replay), "리플레이");
            GUILayout.EndHorizontal();
        }

        // 패널의 '불러오기': 불러오지 못하면(Load가 거짓) 그렇다고 보인다(이유는 콘솔).
        void LoadScenario(GameSession session, string name)
        {
            var loaded = false;
            Run(() => loaded = TestScenarios.Load(session, name));
            if (loaded) _message = $"불러옴: {name}";
            else if (string.IsNullOrEmpty(_message)) _message = $"'{name}'를 불러오지 못했습니다(콘솔에 까닭).";
        }

        void Run(Action action, string done = null)
        {
            try
            {
                action?.Invoke();
                _message = done ?? "";
            }
            catch (GameFailure failure)
            {
                _message = "플레이어용 실패: " + failure.Message;
            }
            catch (Exception e)
            {
                _message = "오류: " + e.Message;
                Debug.LogException(e);
            }
        }
    }
}
