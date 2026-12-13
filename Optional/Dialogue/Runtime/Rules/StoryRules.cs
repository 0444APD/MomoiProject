// 그래프 코어 ↔ GBible: 이야기 값 창구 · 지도 따라가기 · 행동.
// 그래프 코어(Runtime/Graph)는 GBible의 세션을 모른다. 이 파일이 코어의 실행기를 행동 안에서 돌려, 진행과 값이 판 데이터에 남게 한다(저장 · 기록 · 멀티).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using GBible;

namespace GBible.Dialogue
{
    // 이야기 값 창구: 읽기는 판 데이터에서, 바꾸기는 행동(ChangeStoryValues)으로.
    // 프로젝트 조건 · 값 바꾸기(StoryCondition · StoryChange를 상속한 것)는 받은 values를 이 형식으로 바꿔 Game을 쓴다(규칙 함수를 부를 때).
    // 멀티 클라이언트: 행동은 보내기만 하고 결과는 뒤에 온다. 그래서 같은 값 바꾸기를 지금 값으로 먼저 해 보고(서버도 같은 값으로 같은 판정을 한다),
    // 되면 보낸 뒤 결과가 올 때까지 바뀐 값을 겹쳐 읽는다(StoryNetwork). 서버가 거절하면 창구(StoryHost)가 장면을 서버의 진행으로 되돌린다.
    public sealed class GameStoryValues : IStoryValues, IStoryValueWriter
    {
        public GameApi Game { get; }

        public GameStoryValues(GameApi game)
        {
            Game = game;
        }

        StoryState Story => StoryKeys.State(Game);

        public double GetNumber(string name)
        {
            if (string.IsNullOrEmpty(name)) return 0;
            var overlay = StoryNetwork.Overlay(Game.Session);
            if (overlay != null && overlay.numbers.TryGetValue(name, out var guessed)) return guessed;
            return Story.numbers.TryGetValue(name, out var value) ? value : 0;
        }

        public bool GetFlag(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            var overlay = StoryNetwork.Overlay(Game.Session);
            if (overlay != null && overlay.flags.TryGetValue(name, out var guessed)) return guessed;
            return Story.flags.TryGetValue(name, out var value) && value;
        }

        // 행동 안에서만 부른다(ChangeStoryValues).
        public void SetNumber(string name, double value)
        {
            if (!string.IsNullOrEmpty(name)) Story.numbers[name] = value;
        }

        public void SetFlag(string name, bool value)
        {
            if (!string.IsNullOrEmpty(name)) Story.flags[name] = value;
        }

        public string Apply(StoryChangeRequest request)
        {
            var action = new ChangeStoryValues
            {
                scene = request.Scene, node = request.Node, cost = request.Source == StoryChangeSource.Cost, option = request.Option ?? "", Changes = request.Changes,
            };
            if (Game.Session.Role == SessionRole.Client) return StoryNetwork.Apply(this, action, request.DryRun);
            if (request.DryRun) return Game.CanDo(action, out var reason) ? null : reason ?? "";
            try
            {
                Game.Do(action);
                return null;
            }
            catch (GameFailure failure)
            {
                return failure.Message;
            }
        }
    }

    // 선택지의 확률 결과가 쓰는 난수: 행동으로 굴려 판의 난수 흐름("story")에 남긴다.
    // 멀티 클라이언트: 서버가 굴린 값이 올 때까지 NaN(실행기가 기다렸다가 다시 묻는다).
    public sealed class GameStoryRandom : IStoryRandom
    {
        readonly GameApi _game;

        public GameStoryRandom(GameApi game)
        {
            _game = game;
        }

        public double Next(string purpose)
        {
            if (_game.Session.Role == SessionRole.Client) return StoryNetwork.Roll(_game, purpose ?? "");
            _game.Do(new RollStoryChance { purpose = purpose ?? "" });
            return StoryKeys.State(_game).roll;
        }
    }

#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class StoryRules
    {
        public const string RandomStream = "story";

        static readonly ConditionalWeakTable<GameSession, StoryLink> Links = new ConditionalWeakTable<GameSession, StoryLink>();

        // 세션을 이야기에 쓸 준비: 플레이어 데이터 키를 정의한다(판을 불러오기 전에 있어야 저장한 진행이 들어온다). 화면 쪽이 세션마다 부르고, 테스트의 세션은 처음 쓸 때 저절로 된다.
        public static void Prepare(GameSession session)
        {
            if (session != null) StoryKeys.Prepare(session);
        }

        // 프로젝트의 이음(StoryLink)을 그 세션에 건다(규칙 등록 자리에서 — 세션마다 하나, 다시 걸면 바뀐다).
        public static void Link(GameSession session, StoryLink link)
        {
            Links.Remove(session);
            if (link != null) Links.Add(session, link);
        }

        public static StoryLink LinkOf(GameSession session) => session != null && Links.TryGetValue(session, out var link) ? link : null;

        public static StorySettingsData Settings(GameApi game) => game.Entries<StorySettingsData>().FirstOrDefault();

        // 지금 플레이어의 이야기 진행(판 데이터) · 기록(읽은 대사 · 본 엔딩).
        public static StoryState State(GameApi game) => StoryKeys.State(game);
        public static StoryRecord Record(GameApi game) => StoryKeys.RecordOf(game);

        // 지도를 ID로 찾는다(빈 ID = 시작 지도). 없으면 null.
        public static StoryMapAsset FindMap(GameApi game, string id)
        {
            var settings = Settings(game);
            if (settings == null) return null;
            if (string.IsNullOrEmpty(id)) return settings.startMap;
            if (settings.startMap != null && settings.startMap.MapId == id) return settings.startMap;
            foreach (var map in settings.maps)
                if (map != null && map.MapId == id)
                    return map;
            return null;
        }

        // 지금 있는 지도 노드(이야기 밖이면 null).
        public static MapNode CurrentNode(GameApi game)
        {
            var story = StoryKeys.State(game);
            if (story.map.Length == 0) return null;
            return FindMap(game, story.map)?.graph.Find(story.node) as MapNode;
        }

        // 지금 노드가 장면 · 이벤트면 그 노드(아니면 null).
        public static SceneMapNode CurrentSceneNode(GameApi game) => CurrentNode(game) as SceneMapNode;

        // 지금 노드에서 그 결과 이름으로 나가는 선이 있나(예: '패' 선이 없으면 전투를 다시 한다).
        public static bool HasWire(GameApi game, string result)
        {
            var story = StoryKeys.State(game);
            var map = FindMap(game, story.map);
            return map != null && map.graph.Find(story.node) is MapRequestNode node
                && map.graph.Next(node, MapRequestNode.ResultPort(string.IsNullOrEmpty(result) ? StoryResults.Default : result)) != null;
        }

        // 지금 노드의 결과 이름 가운데 선이 이어진 것.
        public static List<string> WiredResults(GameApi game)
        {
            var wired = new List<string>();
            var story = StoryKeys.State(game);
            var map = FindMap(game, story.map);
            if (map != null && map.graph.Find(story.node) is MapRequestNode node)
                foreach (var result in node.Results)
                    if (map.graph.Next(node, MapRequestNode.ResultPort(result)) != null)
                        wired.Add(result);
            return wired;
        }

        internal static StoryMapRunner NewRunner(GameApi game) => new StoryMapRunner
        {
            Values = new GameStoryValues(game),
            Warn = message => game.Session.Journal.Append(JournalKind.Warning, "Story", message),
        };

        // 판 데이터의 지금 자리에서 기다리는 실행기를 만든다(요청은 다시 내지 않는다).
        internal static StoryMapRunner Reopen(GameApi game)
        {
            var story = StoryKeys.State(game);
            if (!story.IsActive) throw new InvalidOperationException("이야기가 진행 중이 아닙니다(먼저 StartStory).");
            var map = FindMap(game, story.map) ?? throw new InvalidOperationException($"스토리 지도 '{story.map}'를 찾을 수 없습니다(DB › 이야기 설정).");
            var progress = new StoryMapProgress { map = story.map, node = story.node };
            foreach (var step in story.trail) progress.trail.Add(new MapTrailStep { node = step.node, result = step.result });
            var runner = NewRunner(game);
            if (!runner.Restore(map, progress))
                throw new InvalidOperationException($"스토리 지도 '{story.map}'에 저장된 노드 '{story.node}'가 없습니다(지도가 바뀌었습니다).");
            return runner;
        }

        // 실행기가 닿은 곳을 판 데이터에 적고 알린다. 프로젝트의 이음(StoryLink)이 그 노드에서 할 일(씬 정하기 · 전투 시작)을 한다.
        internal static void Arrive(GameApi game, StoryMapRunner runner)
        {
            var story = StoryKeys.State(game);
            var link = LinkOf(game.Session);
            if (runner.Phase == MapPhase.Broken || runner.Current == null)
                throw new InvalidOperationException($"스토리 지도 '{runner.Map?.MapId}'가 '{runner.Current?.GetType().Name}'에서 끊겼습니다(나가는 선을 이으세요).");

            story.map = runner.Map.MapId;
            story.node = runner.Current.guid;
            story.scene = null;
            story.trail.Clear();
            foreach (var step in runner.Trail) story.trail.Add(new StoryStep { node = step.node, result = step.result });

            if (runner.Phase == MapPhase.Ended)
            {
                story.ended = true;
                story.ending = runner.EndingId ?? "";
                var seen = StoryKeys.RecordOf(game).endings;
                if (story.ending.Length > 0 && !seen.Contains(story.ending)) seen.Add(story.ending);
                var ended = new StoryEnded { player = StoryKeys.PlayerOf(game), map = story.map, ending = story.ending };
                link?.Ended(game, ended);
                game.Events.Publish(ended);
                return;
            }

            var entered = new StoryNodeEntered { player = StoryKeys.PlayerOf(game), map = story.map, node = story.node, kind = StoryNodeKinds.Custom };
            switch (runner.Request)
            {
                case PlaySceneRequest scene:
                    entered.kind = scene.IsEvent ? StoryNodeKinds.Event : StoryNodeKinds.Scene;
                    entered.target = scene.Scene != null ? scene.Scene.SceneId : "";
                    break;
                case StartBattleRequest battle:
                    entered.kind = StoryNodeKinds.Battle;
                    entered.target = battle.BattleId ?? "";
                    break;
                case CustomRequest custom:
                    entered.target = custom.Kind ?? "";
                    break;
            }
            link?.Entered(game, entered);
            game.Events.Publish(entered);
        }

        // 읽은 대사를 프로필에 더한다(세이브 칸과 상관없이 남는다).
        internal static void AddRead(GameApi game, List<string> keys)
        {
            if (keys == null || keys.Count == 0) return;
            var read = StoryKeys.RecordOf(game).readLines;
            var known = new HashSet<string>(read, StringComparer.Ordinal);
            foreach (var key in keys)
                if (!string.IsNullOrEmpty(key) && known.Add(key))
                    read.Add(key);
        }
    }

    // ── 행동 ─────────────────────────────────────────────────

    // 이야기를 처음부터 시작한다(새 판 행동). 지도의 첫 노드까지 가서 알린다.
    [Serializable, BlockInfo("이야기 시작")]
    public class StartStory : GameAction
    {
        // 비우면 DB › 이야기 설정의 시작 지도.
        public string map = "";
        // 비우면 이야기 설정의 시작 ID.
        public string startId = "";

        public override string Describe() => string.IsNullOrEmpty(map) ? "이야기 시작" : $"이야기 시작 ({map})";

        protected override void Run()
        {
            var asset = StoryRules.FindMap(Game, map)
                ?? throw Game.Fail("fail.story.noMap", "시작할 스토리 지도가 없습니다(DB › 이야기 설정의 시작 지도).");
            var start = startId;
            if (string.IsNullOrEmpty(start)) start = string.IsNullOrEmpty(map) ? StoryRules.Settings(Game)?.startId : null;
            if (string.IsNullOrEmpty(start)) start = MapStartNode.DefaultId;

            var story = StoryKeys.State(Game);
            story.map = asset.MapId;
            story.node = "";
            story.ended = false;
            story.ending = "";
            story.scene = null;
            story.trail.Clear();

            var runner = StoryRules.NewRunner(Game);
            if (!runner.Start(asset, start))
                throw new InvalidOperationException($"스토리 지도 '{asset.MapId}'에 시작 ID '{start}'인 시작 노드가 없습니다.");
            StoryRules.Arrive(Game, runner);
        }
    }

    // 지금 노드를 결과 이름으로 끝내고 그 선을 따라 다음 노드로 간다.
    // 장면 · 이벤트 · 프로젝트 노드는 result를 쓴다. 프로젝트의 이음(StoryLink.ResultOf)이 결과를 내는 노드(전투)는 그 결과를 쓴다(result는 무시).
    [Serializable, BlockInfo("이야기 노드 끝내기")]
    public class CompleteStoryNode : GameAction
    {
        public string result = "";
        // 이 장면에서 새로 읽은 대사 키(프로필에 더한다).
        public List<string> read = new List<string>();
        // 끝난 장면의 진행 기록(다음 장면이 무대를 이어받을 때의 재료 — 장면 실행기가 끝낼 때만 넣는다. 없으면 이어받을 것이 없다).
        public StorySceneSave scene;

        public override string Describe() => $"이야기 노드 끝내기 ({result})";

        protected override void Run()
        {
            var runner = StoryRules.Reopen(Game);
            // 장면이 끝났다: 그 기록을 이어받을 재료로 둔다. 무대를 이어받지 않은 장면이면 그 앞의 것은 버린다. 전투 · 분기 · 프로젝트 노드는 건드리지 않는다.
            if (runner.Current is SceneMapNode done)
            {
                var carry = StoryKeys.State(Game).carry;
                if (!done.inheritStage || scene == null) carry.Clear();
                if (scene != null) carry.Add(new StoryCarry { node = done.guid, scene = scene.Clone() });
            }
            var link = StoryRules.LinkOf(Game.Session);
            var outcome = link?.ResultOf(Game, runner.Current) ?? result;
            StoryRules.AddRead(Game, read);
            switch (runner.Complete(outcome))
            {
                case MapCompleteResult.NoWire when link != null && link.Retry(Game, runner.Current, outcome):
                    // 그 결과(보통 '패')에서 나가는 선이 없는 전투는 다시 한다.
                    var again = new StoryNodeEntered { player = StoryKeys.PlayerOf(Game), map = runner.Map.MapId, node = runner.Current.guid, kind = StoryNodeKinds.Of(runner.Current), target = StoryNodeKinds.TargetOf(runner.Current) };
                    link.Entered(Game, again);
                    Game.Events.Publish(again);
                    return;
                case MapCompleteResult.NoWire:
                    throw new InvalidOperationException($"스토리 지도 '{runner.Map.MapId}'의 지금 노드에 결과 '{outcome}'에서 나가는 선이 없습니다.");
                case MapCompleteResult.NotWaiting:
                    throw new InvalidOperationException("이야기가 결과를 기다리는 노드에 있지 않습니다.");
            }
            StoryRules.Arrive(Game, runner);
        }
    }

    // 지도의 그 노드로 바로 간다(개발 도구의 '여기서부터' — 플로우 줄). 이야기 값은 그대로 두고, 지나온 길 · 장면 진행은 비우고, 하던 전투는 결과 없이 그만둔다.
    // 게임 안의 기능이 아니다(플레이어에게는 건너뛰기가 없다).
    [Serializable, BlockInfo("이야기 노드로 건너뛰기")]
    public class JumpToStoryNode : GameAction
    {
        public string node = "";

        public override string Describe() => $"이야기 노드로 건너뛰기 ({node})";

        protected override void Run()
        {
            var story = StoryKeys.State(Game);
            var map = StoryRules.FindMap(Game, story.map)
                ?? throw Game.Fail("fail.story.noMap", "시작할 스토리 지도가 없습니다(DB › 이야기 설정의 시작 지도).");
            StoryRules.LinkOf(Game.Session)?.Abandon(Game);
            story.map = map.MapId;
            story.ended = false;
            story.ending = "";
            story.scene = null;
            story.trail.Clear();
            story.carry.Clear();
            var runner = StoryRules.NewRunner(Game);
            if (!runner.Jump(map, node)) throw new InvalidOperationException($"스토리 지도 '{map.MapId}'에 노드 '{node}'가 없습니다.");
            StoryRules.Arrive(Game, runner);
        }
    }

    // 장면의 값 바꾸기 · 선택지 비용. 안 되는 값 바꾸기(StoryFailure)는 플레이어용 실패가 되어 아무것도 바뀌지 않는다.
    [Serializable, BlockInfo("이야기 값 바꾸기")]
    public class ChangeStoryValues : GameAction
    {
        public string scene = "";
        public string node = "";
        // 선택지의 비용인가(아니면 '값 바꾸기' 노드). 비용이면 고른 선택지의 ID.
        public bool cost;
        public string option = "";
        // 바꿀 것(실행기가 넘긴다 — 기록에는 장면 · 노드만 남는다). 없으면(멀티 서버 · 다시 하기) 지금 장면의 그 노드에서 찾는다.
        [NonSerialized] public IReadOnlyList<StoryChange> Changes;

        public override string Describe() => $"이야기 값 바꾸기 ({scene})";

        protected override void Run()
        {
            var changes = Changes;
            if (changes == null)
            {
                var asset = StoryRules.CurrentSceneNode(Game)?.scene;
                var found = asset?.graph.Find(node);
                changes = found is SetValuesNode set ? set.changes
                    : cost && found is ChoiceNode choice && choice.Option(option) is ChoiceOption picked ? SceneRunner.CostChanges(picked)
                    : null;
                if (changes == null) throw new InvalidOperationException($"장면 '{scene}'의 노드 '{node}'에서 바꿀 값을 찾지 못했습니다.");
                // 멀티 서버: 보낸 사람의 장면 진행에서 닿는 노드인가(건너뛰기 · 같은 것 다시 보내기를 막는다).
                if (Game.Session.Role == SessionRole.Server && !StoryGuard.Allow(Game, asset, found, cost))
                    throw Game.Fail("fail.story.outOfStep", "이야기 진행과 맞지 않는 값 바꾸기입니다.");
            }
            var values = new GameStoryValues(Game);
            try
            {
                foreach (var change in changes) change?.Apply(values);
            }
            catch (StoryFailure failure)
            {
                throw Game.Fail(string.IsNullOrEmpty(failure.Key) ? "fail.story.change" : failure.Key, failure.Message);
            }
        }
    }

    // 재생 중인 장면의 진행과 새로 읽은 대사를 판 데이터 · 프로필에 적는다(멈춘 곳마다, 그리고 판 저장 직전).
    [Serializable, BlockInfo("이야기 진행 적기")]
    public class RecordStoryProgress : GameAction
    {
        // 장면 밖이면 null.
        public StorySceneSave scene;
        public List<string> read = new List<string>();

        protected override void Run()
        {
            StoryKeys.State(Game).scene = scene?.Clone();
            StoryRules.AddRead(Game, read);
        }
    }

    // 선택지의 확률 결과를 굴린다(값은 판 데이터에 남는다).
    [Serializable, BlockInfo("이야기 확률 굴리기")]
    public class RollStoryChance : GameAction
    {
        public string purpose = "";

        public override string Describe() => $"이야기 확률 굴리기 ({purpose})";

        protected override void Run()
        {
            var story = StoryKeys.State(Game);
            story.roll = Game.Random(StoryRules.RandomStream).NextDouble();
            story.rolls++;
        }
    }
}
