// 이야기 진행을 맡는 창구: 판 데이터의 지금 노드가 장면이면 장면 실행기를 열고, 장면이 끝나면 지도를 다음 노드로 보낸다.
// 화면이 없어도 돈다(무대 없이) — 규칙 테스트는 이것으로 이야기를 끝까지 돌리고, 화면(단계 2)은 여기에 무대와 프레임 시간을 물린다.
// 되감기: 멈춘 곳(대사 · 선택)마다 진행을 판 데이터에 적고 흐름 지점(Flow)을 남긴다. Undo · 되감기로 판 데이터가 돌아가면 다음 Tick에 장면을 그 자리로 다시 놓는다.
using System;
using System.Collections.Generic;
using GBible;

namespace GBible.Dialogue
{
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed class StoryHost : IDisposable
    {
        readonly GameSession _session;
        readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        readonly List<string> _newlyRead = new List<string>();
        bool _dirty;
        bool _closing;
        // Undo가 있었다(다음 Tick에 장면을 판 데이터에 맞춘다).
        bool _resync;
        // 마지막으로 지점을 적은 멈춘 곳.
        string _marked = "";

        // 지금 열려 있는 창구(보기용 — 씬 모니터가 재생 중인 장면을 읽는다). 규칙 · 화면은 이것에 기대지 않는다.
        public static StoryHost Current { get; private set; }

        public SceneRunner Scene { get; } = new SceneRunner();
        public StoryReadRecord Read { get; } = new StoryReadRecord();
        public GameStoryValues Values { get; }
        // 되감을 수 있는 흐름 지점.
        public StoryFlow Flow { get; }

        GameApi Game => _session.Game;

        // 이 창구가 읽는 세션.
        public GameSession Session => _session;

        // 전투 노드에 들어섰다(전투는 이미 시작됐다 — 화면이 전투 씬을 연다).
        public event Action<StoryNodeEntered> BattleEntered;
        // 프로젝트가 더한 노드에 들어섰다(끝나면 CompleteStoryNode).
        public event Action<StoryNodeEntered> CustomEntered;
        public event Action<StoryEnded> Ended;
        // Undo · 되감기 뒤 장면을 판 데이터에 맞췄다(화면은 판 데이터대로 다시 그린다).
        public event Action Resynced;

        // 이어받을 무대(끝 모습)와 그것을 세운 기록의 표(판 데이터의 기록이 달라지면 다시 세운다 — 불러오기 · 되감기).
        StageState _carried;
        string _carriedKey = "";
        // 방금 끝난 장면의 끝 모습(노드 끝내기 행동이 도는 동안만 든다).
        StageState _ended;
        string _endedScene = "";

        public StoryHost(GameSession session, IStoryStage stage = null)
        {
            _session = session;
            Values = new GameStoryValues(session.Game);
            Scene.Values = Values;
            Scene.Random = new GameStoryRandom(session.Game);
            Scene.Hold = () => StoryNetwork.Waiting(session);
            Scene.Read = Read;
            Scene.Stage = stage;
            Scene.Warn = message => session.Journal.Append(JournalKind.Warning, "Story", message);
            Scene.ProgressChanged += () => _dirty = true;
            Scene.LineRead += key =>
            {
                _newlyRead.Add(key);
                _dirty = true;
            };
            Scene.Ended += OnSceneEnded;
            _subscriptions.Add(session.Events.SubscribeAfterAction<StoryNodeEntered>(OnNodeEntered));
            _subscriptions.Add(session.Events.SubscribeAfterAction<StoryEnded>(ended =>
            {
                Close();
                Ended?.Invoke(ended);
            }));
            Flow = new StoryFlow(session);
            StoryRules.LinkOf(session)?.Attached(this, _subscriptions);
            session.Data.TransactionUndone += OnUndone;
            LoadRead();
            Current = this;
        }

        void OnUndone(Transaction transaction) => _resync = true;

        public void Dispose()
        {
            if (ReferenceEquals(Current, this)) Current = null;
            foreach (var subscription in _subscriptions) subscription.Dispose();
            _subscriptions.Clear();
            _session.Data.TransactionUndone -= OnUndone;
            Flow.Dispose();
            Close();
        }

        // 프레임마다(화면이 부른다. 화면 없이 돌릴 때는 Tick(0)): Undo가 있었으면 장면을 다시 놓고, 장면 시간을 흘리고, 새로 멈춘 곳이면 진행을 적고 흐름 지점을 남긴다.
        public void Tick(float deltaTime)
        {
            // 멀티 클라이언트: 서버가 거절했으면 장면을 서버의 진행으로 되돌린다.
            if (StoryNetwork.TakeRejected(_session)) _resync = true;
            if (_resync) Sync();
            if (Scene.IsActive && deltaTime > 0) Scene.Tick(deltaTime);
            Checkpoint();
        }

        // 재생 중인 장면을 판 데이터에 맞춘다(Undo · 되감기 뒤, 화면이 판보다 늦게 열렸을 때). 이미 같은 자리면 아무것도 하지 않는다. 전투는 건드리지 않는다.
        public void Sync()
        {
            _resync = false;
            var story = StoryKeys.State(Game);
            var node = story.IsActive ? StoryRules.CurrentSceneNode(Game) : null;
            if (node == null || node.scene == null)
            {
                Close();
                _marked = "";
            }
            else if (!Scene.IsActive || Scene.Scene != node.scene || !SamePlace(Scene.Snapshot(), story.scene))
            {
                LoadRead();
                Open(node, story.scene);
                _dirty = false;
                _marked = Place();
            }
            Resynced?.Invoke();
        }

        // 새로 멈춘 곳(대사 · 선택)이면 진행을 판 데이터에 적고(행동 하나) 흐름 지점을 남긴다.
        void Checkpoint()
        {
            if (!Scene.IsActive || (Scene.Line == null && Scene.Choice == null)) return;
            // 멀티 클라이언트: 보낸 것의 결과가 오기 전에는 적지 않는다(거절되면 앞의 멈춘 곳으로 돌아가야 하므로).
            if (StoryNetwork.Waiting(_session)) return;
            var place = Place();
            if (place == _marked) return;
            _marked = place;
            Flush();
            if (Scene.Choice != null) Flow.Mark(FlowKinds.Choice, "선택 · " + OneLine(string.IsNullOrEmpty(Scene.Choice.prompt) ? $"선택지 {Scene.Choice.options.Count}개" : Scene.Choice.prompt));
            else Flow.Mark(FlowKinds.Line, $"대사 · {Scene.Line.Summary}: {OneLine(Scene.Line.text)}");
        }

        string Place()
        {
            var progress = Scene.Snapshot();
            return progress == null ? "" : $"{progress.scene}|{progress.entry}|{progress.stops}|{progress.node}|{progress.decisions.Count}";
        }

        // 재생 중인 자리와 판 데이터에 적힌 자리가 같은가. 적힌 것이 없으면 '처음'과 견준다.
        static bool SamePlace(SceneProgress playing, StorySceneSave saved)
        {
            if (playing == null) return false;
            if (saved == null) return playing.stops <= 1 && playing.decisions.Count == 0;
            if (playing.scene != saved.scene || playing.entry != saved.entry || playing.stops != saved.stops || playing.node != saved.node) return false;
            if (playing.decisions.Count != saved.decisions.Count) return false;
            for (int i = 0; i < saved.decisions.Count; i++)
                if (playing.decisions[i] != saved.decisions[i])
                    return false;
            return true;
        }

        static string OneLine(string text)
        {
            var line = (text ?? "").Replace("\r", "").Replace("\n", " ");
            return line.Length > 28 ? line.Substring(0, 28) + "…" : line;
        }

        // 판을 불러온 뒤 · 화면이 열릴 때: 지금 노드가 장면이면 저장된 진행으로 이어 가고(없으면 처음부터), 그 밖의 노드(전투 …)는 프로젝트의 이음(StoryLink.Resumed)이 다시 연다.
        public void Resume()
        {
            _resync = false;
            _marked = "";
            Close();
            LoadRead();
            var story = StoryKeys.State(Game);
            if (!story.IsActive) return;
            switch (StoryRules.CurrentNode(Game))
            {
                case SceneMapNode scene:
                    Open(scene, story.scene);
                    break;
                case MapNode other:
                    // 전투 · 프로젝트 노드: 프로젝트의 이음이 그 노드를 다시 연다(전투면 처음부터).
                    StoryRules.LinkOf(_session)?.Resumed(Game, other);
                    var entered = new StoryNodeEntered { map = story.map, node = story.node, kind = StoryNodeKinds.Of(other), target = StoryNodeKinds.TargetOf(other) };
                    if (entered.kind == StoryNodeKinds.Battle) BattleEntered?.Invoke(entered);
                    else CustomEntered?.Invoke(entered);
                    break;
            }
        }

        // 재생 중인 장면의 진행과 새로 읽은 대사를 판 데이터에 적는다(저장 직전 — GBibleRuntime.Saving에서 부른다). 바뀐 것이 없으면 아무것도 하지 않는다.
        public void Flush()
        {
            if (!_dirty) return;
            var action = new RecordStoryProgress { scene = Scene.IsActive ? StorySceneSave.From(Scene.Snapshot()) : null, read = new List<string>(_newlyRead) };
            _newlyRead.Clear();
            _dirty = false;
            Game.Do(action);
        }

        void LoadRead()
        {
            Read.Clear();
            foreach (var key in StoryKeys.RecordOf(Game).readLines) Read.Add(key);
            _newlyRead.Clear();
            _dirty = false;
        }

        void OnNodeEntered(StoryNodeEntered entered)
        {
            // 장면이 끝나기 전에 지도가 넘어갔으면(테스트 명령 · 씬 모니터) 앞 장면을 닫는다.
            Close();
            _marked = "";
            switch (entered.kind)
            {
                case StoryNodeKinds.Scene:
                case StoryNodeKinds.Event:
                    if (StoryRules.CurrentNode(Game) is SceneMapNode scene && scene.guid == entered.node) Open(scene, null);
                    break;
                case StoryNodeKinds.Battle:
                    BattleEntered?.Invoke(entered);
                    break;
                default:
                    CustomEntered?.Invoke(entered);
                    break;
            }
        }

        void Open(SceneMapNode node, StorySceneSave saved)
        {
            Close();
            if (node.scene == null)
            {
                _session.Journal.Append(JournalKind.Warning, "Story", $"지도 노드 '{node.title}'에 장면이 비어 있습니다.");
                return;
            }
            // 대사에 적은 표정이 겹쳐 바뀌는 시간(DB › 이야기 설정).
            var settings = StoryRules.Settings(Game);
            if (settings != null) Scene.ExpressionChangeSeconds = settings.expressionFade;
            // 앞 장면의 무대 이어받기: 켠 장면만 앞 장면의 끝 모습에서 시작한다.
            var from = node.inheritStage ? Carried() : null;
            if (saved != null && saved.scene == node.scene.SceneId && Scene.Restore(node.scene, saved.ToProgress(), from)) return;
            if (saved != null) _session.Journal.Append(JournalKind.Warning, "Story", $"장면 '{node.scene.SceneId}'의 저장된 진행이 지금 그래프와 맞지 않아 처음부터 재생합니다.");
            Scene.Start(node.scene, node.entryId, from);
        }

        // 이어받을 무대: 판 데이터의 기록(바로 앞에 끝난 장면들)대로 조용히 밟아 끝 모습을 세운다. 방금 끝난 장면의 것이면 그때의 모습을 그대로 쓴다.
        // 기록이 없거나 지금 지도 · 그래프와 맞지 않으면 빈 무대(null)다.
        StageState Carried()
        {
            KeepEndLook();
            var story = StoryKeys.State(Game);
            if (story.carry.Count == 0) return null;
            var key = CarryKey(story);
            if (_carried != null && _carriedKey == key) return _carried;
            var graph = StoryRules.FindMap(Game, story.map)?.graph;
            StageState look = null;
            foreach (var step in story.carry)
            {
                var source = graph?.Find(step.node) as SceneMapNode;
                var next = source != null && source.scene != null && step.scene != null && step.scene.scene == source.scene.SceneId
                    ? Scene.EndLook(source.scene, step.scene.ToProgress(), look)
                    : null;
                if (next == null)
                {
                    _session.Journal.Append(JournalKind.Warning, "Story", $"이어받을 장면 '{step.scene?.scene}'의 기록이 지금 지도 · 그래프와 맞지 않아 빈 무대에서 시작합니다.");
                    look = null;
                    break;
                }
                look = next;
            }
            _carried = look;
            _carriedKey = key;
            return look;
        }

        static string CarryKey(StoryState story)
        {
            var key = new System.Text.StringBuilder(story.map);
            foreach (var step in story.carry)
            {
                key.Append('|').Append(step.node).Append(':').Append(step.scene?.entry);
                if (step.scene != null)
                    foreach (var decision in step.scene.decisions)
                        key.Append(',').Append(decision);
            }
            return key.ToString();
        }

        void Close()
        {
            if (!Scene.IsActive) return;
            _closing = true;
            Scene.Stop();
            _closing = false;
        }

        void OnSceneEnded(SceneEnd end)
        {
            if (_closing || !end.HasResult) return;
            var read = new List<string>(_newlyRead);
            _newlyRead.Clear();
            _dirty = false;
            // 끝 모습과 그 기록: 다음 장면이 무대를 이어받으면 이 모습에서 시작한다(판 데이터에는 기록만 남고, 불러온 뒤에는 기록대로 다시 세운다).
            var record = StorySceneSave.From(Scene.LastProgress);
            _ended = record != null ? Scene.State.Clone() : null;
            _endedScene = record != null ? record.scene : "";
            try
            {
                Game.Do(new CompleteStoryNode { result = end.Result, read = read, scene = record });
                KeepEndLook();
            }
            finally
            {
                _ended = null;
            }
        }

        // 방금 끝난 장면의 끝 모습을 이어받을 무대로 둔다(판 데이터의 마지막 기록이 그 장면일 때 — 다음 장면이 이 행동 안에서 바로 열려도 다시 밟지 않게).
        void KeepEndLook()
        {
            if (_ended == null) return;
            var story = StoryKeys.State(Game);
            var last = story.carry.Count > 0 ? story.carry[story.carry.Count - 1].scene : null;
            if (last != null && last.scene == _endedScene)
            {
                _carried = _ended;
                _carriedKey = CarryKey(story);
            }
            _ended = null;
        }
    }
}
