using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GBible.Dialogue.Tests
{
    // 프로젝트가 더한 지도 노드 종류의 예: 미니게임을 하게 하고 '성공 · 실패'를 기다린다.
    [Serializable, StoryNode("미니게임", Category = "지도", Graphs = GraphKinds.Map)]
    public sealed class MiniGameNode : MapRequestNode
    {
        public string game = "";

        public override IEnumerable<string> Results => new[] { "clear", "fail" };
        public override StoryRequest CreateRequest() => new CustomRequest("minigame");
    }

    public sealed class StoryMapRunnerTests : StoryGraphFixture
    {
        // 지도: 시작 → 장면(문 앞: 고르면 'fight' 또는 'talk') → fight면 전투 → 승이면 '승리 뒤' 장면 → 좋은 엔딩 / 패면 '패배 뒤' 장면 → 나쁜 엔딩.
        sealed class Sample
        {
            public StoryMapAsset Map;
            public SceneGraphAsset Intro;
            public SceneGraphAsset AfterWin;
            public SceneGraphAsset AfterLose;
            public SceneMapNode IntroNode;
            public BattleMapNode Battle;
        }

        Sample BuildSample(bool wireLose = true)
        {
            var sample = new Sample { Intro = NewScene("intro"), AfterWin = NewScene("afterWin"), AfterLose = NewScene("afterLose"), Map = NewMap("main") };

            var intro = sample.Intro.graph;
            var entry = intro.Entry();
            var line = intro.Line("문 앞에 누군가 서 있다.");
            var choice = intro.Add(new ChoiceNode());
            var fight = choice.AddOption("칼을 뽑는다");
            var talk = choice.AddOption("말을 건다");
            intro.Flow(entry, EntryNode.NextPort, line);
            intro.Flow(line, LineNode.NextPort, choice);
            intro.Flow(choice, ChoiceNode.OptionPort(fight.id), intro.Result("fight"));
            intro.Flow(choice, ChoiceNode.OptionPort(talk.id), intro.Result("talk"));

            sample.AfterWin.graph.Chain("이겼다.");
            sample.AfterLose.graph.Chain("졌다.");

            var map = sample.Map.graph;
            var start = map.Add(new MapStartNode());
            sample.IntroNode = map.Add(new SceneMapNode { scene = sample.Intro });
            sample.Battle = map.Add(new BattleMapNode { battleId = "gate" });
            var winScene = map.Add(new SceneMapNode { scene = sample.AfterWin });
            var loseScene = map.Add(new EventMapNode { scene = sample.AfterLose });
            var good = map.Add(new EndingMapNode { endingId = "good" });
            var bad = map.Add(new EndingMapNode { endingId = "bad" });
            var peace = map.Add(new EndingMapNode { endingId = "peace" });
            map.Flow(start, MapStartNode.NextPort, sample.IntroNode);
            map.Flow(sample.IntroNode, MapRequestNode.ResultPort("fight"), sample.Battle);
            map.Flow(sample.IntroNode, MapRequestNode.ResultPort("talk"), peace);
            map.Flow(sample.Battle, MapRequestNode.ResultPort(BattleMapNode.Win), winScene);
            if (wireLose) map.Flow(sample.Battle, MapRequestNode.ResultPort(BattleMapNode.Lose), loseScene);
            map.Flow(winScene, MapRequestNode.ResultPort(StoryResults.Default), good);
            map.Flow(loseScene, MapRequestNode.ResultPort(StoryResults.Default), bad);
            return sample;
        }

        // 장면 요청을 실제로 재생한다: 대사는 넘기고, 선택이 뜨면 pick번째를 고른다. 장면이 내놓은 결과 이름을 돌려준다.
        static string PlayScene(PlaySceneRequest request, int pick = 0)
        {
            var runner = NewRunner();
            string result = null;
            runner.Ended += end => result = end.Result;
            Assert.IsTrue(runner.Start(request.Scene, request.EntryId));
            for (var guard = 0; guard < 100 && runner.IsActive; guard++)
            {
                if (runner.Phase == ScenePhase.Choosing) Assert.IsTrue(runner.Choose(pick));
                else Assert.IsTrue(runner.Advance());
            }
            Assert.IsFalse(runner.IsActive, "장면이 끝나지 않았습니다.");
            return result;
        }

        [TestCase(BattleMapNode.Win, "afterWin", "good")]
        [TestCase(BattleMapNode.Lose, "afterLose", "bad")]
        public void SceneChoiceBattleThenResultDependentSceneAndEnding(string battleResult, string nextScene, string ending)
        {
            var sample = BuildSample();
            var map = new StoryMapRunner();
            var requests = new List<StoryRequest>();
            EndingMapNode ended = null;
            map.Requested += requests.Add;
            map.Ended += node => ended = node;

            Assert.IsTrue(map.Start(sample.Map));
            Assert.AreEqual(MapPhase.Waiting, map.Phase);
            var first = (PlaySceneRequest)map.Request;
            Assert.AreSame(sample.Intro, first.Scene);
            Assert.AreSame(sample.IntroNode, first.Node);
            Assert.IsFalse(first.IsEvent);

            // 장면에서 '칼을 뽑는다'를 고르면 결과 'fight' → 전투 요청.
            var sceneResult = PlayScene(first, pick: 0);
            Assert.AreEqual("fight", sceneResult);
            Assert.AreEqual(MapCompleteResult.Moved, map.Complete(sceneResult));
            var battle = (StartBattleRequest)map.Request;
            Assert.AreEqual("gate", battle.BattleId);
            Assert.AreSame(sample.Battle, map.Current);

            // 전투 결과에 따라 다음 장면이 갈린다.
            Assert.AreEqual(MapCompleteResult.Moved, map.Complete(battleResult));
            var after = (PlaySceneRequest)map.Request;
            Assert.AreEqual(nextScene, after.Scene.SceneId);
            Assert.AreEqual(battleResult == BattleMapNode.Lose, after.IsEvent);

            Assert.AreEqual(MapCompleteResult.Ended, map.Complete(PlayScene(after)));
            Assert.AreEqual(MapPhase.Ended, map.Phase);
            Assert.AreEqual(ending, map.EndingId);
            Assert.AreEqual(ending, ended.endingId);
            Assert.IsNull(map.Request);
            // 요청: 장면 → 전투 → 장면 → 엔딩.
            Assert.AreEqual(4, requests.Count);
            Assert.IsInstanceOf<EndingRequest>(requests[3]);
            Assert.AreEqual(3, map.Trail.Count);
            Assert.AreEqual("fight", map.Trail[0].result);
            Assert.AreEqual(battleResult, map.Trail[1].result);
        }

        [Test]
        public void OtherChoiceLeadsToOtherEnding()
        {
            var sample = BuildSample();
            var map = new StoryMapRunner();
            map.Start(sample.Map);
            var result = PlayScene((PlaySceneRequest)map.Request, pick: 1);
            Assert.AreEqual("talk", result);
            Assert.AreEqual(MapCompleteResult.Ended, map.Complete(result));
            Assert.AreEqual("peace", map.EndingId);
        }

        [Test]
        public void ResultWithoutWireIsReportedAndTheNodeKeepsWaiting()
        {
            // '패' 선이 없는 전투: 지면 어떻게 할지는 게임 쪽이 정한다(다시 하기).
            var sample = BuildSample(wireLose: false);
            var map = new StoryMapRunner();
            var requests = new List<StoryRequest>();
            var unwired = new List<string>();
            map.Requested += requests.Add;
            map.ResultUnwired += (node, result) => unwired.Add(node.guid + ":" + result);
            map.Start(sample.Map);
            map.Complete("fight");
            Assert.AreSame(sample.Battle, map.Current);

            Assert.IsTrue(map.HasWire(BattleMapNode.Win));
            Assert.IsFalse(map.HasWire(BattleMapNode.Lose));
            CollectionAssert.AreEqual(new[] { BattleMapNode.Win }, map.WiredResults());

            Assert.AreEqual(MapCompleteResult.NoWire, map.Complete(BattleMapNode.Lose));
            CollectionAssert.AreEqual(new[] { sample.Battle.guid + ":" + BattleMapNode.Lose }, unwired);
            Assert.AreEqual(MapPhase.Waiting, map.Phase);
            Assert.AreSame(sample.Battle, map.Current);
            // 지나온 길에는 남지 않는다.
            Assert.AreEqual(1, map.Trail.Count);

            // 다시 하기: 같은 전투 요청이 다시 나간다.
            var before = requests.Count;
            Assert.IsTrue(map.Retry());
            Assert.AreEqual(before + 1, requests.Count);
            Assert.AreSame(sample.Battle, requests[requests.Count - 1].Node);
            Assert.AreEqual(MapCompleteResult.Moved, map.Complete(BattleMapNode.Win));
        }

        [Test]
        public void CompleteWhenNothingIsWaitingIsRefused()
        {
            var map = new StoryMapRunner();
            Assert.AreEqual(MapCompleteResult.NotWaiting, map.Complete("win"));
            Assert.IsFalse(map.Retry());
        }

        [Test]
        public void BranchFollowsStoryValues()
        {
            var asset = NewMap("branch");
            var graph = asset.graph;
            var start = graph.Add(new MapStartNode());
            var branch = graph.Add(new MapBranchNode { condition = new FlagCondition { flag = "metKing" } });
            var yes = graph.Add(new EndingMapNode { endingId = "royal" });
            var no = graph.Add(new EndingMapNode { endingId = "common" });
            graph.Flow(start, MapStartNode.NextPort, branch);
            graph.Flow(branch, MapBranchNode.TruePort, yes);
            graph.Flow(branch, MapBranchNode.FalsePort, no);

            var values = new StoryValueBag();
            var map = new StoryMapRunner { Values = values };
            map.Start(asset);
            Assert.AreEqual("common", map.EndingId);

            values.SetFlag("metKing", true);
            map.Start(asset);
            Assert.AreEqual("royal", map.EndingId);
        }

        [Test]
        public void BrokenFlowIsReported()
        {
            var asset = NewMap("broken");
            var start = asset.graph.Add(new MapStartNode());
            var map = new StoryMapRunner();
            string broken = null;
            map.ResultUnwired += (node, port) => broken = node.guid + ":" + port;
            Assert.IsTrue(map.Start(asset));
            Assert.AreEqual(MapPhase.Broken, map.Phase);
            Assert.AreEqual(start.guid + ":" + MapStartNode.NextPort, broken);
        }

        [Test]
        public void SnapshotRestoreReturnsToTheWaitingNodeAsResumed()
        {
            var sample = BuildSample();
            var map = new StoryMapRunner();
            map.Start(sample.Map);
            map.Complete("fight");
            var saved = map.Snapshot();
            Assert.AreEqual("main", saved.map);
            Assert.AreEqual(sample.Battle.guid, saved.node);

            // 저장 형식 그대로 오갈 수 있다.
            var loaded = UnityEngine.JsonUtility.FromJson<StoryMapProgress>(UnityEngine.JsonUtility.ToJson(saved));
            var restored = new StoryMapRunner();
            StoryRequest request = null;
            restored.Requested += r => request = r;
            Assert.IsTrue(restored.Restore(sample.Map, loaded));
            Assert.AreSame(sample.Battle, restored.Current);
            Assert.IsInstanceOf<StartBattleRequest>(request);
            Assert.IsTrue(request.Resumed);
            Assert.AreEqual(1, restored.Trail.Count);
            Assert.AreEqual(MapCompleteResult.Moved, restored.Complete(BattleMapNode.Win));

            // 지도에 없는 노드면 이어 갈 수 없다.
            loaded.node = "missing";
            Assert.IsFalse(new StoryMapRunner().Restore(sample.Map, loaded));
        }

        [Test]
        public void ProjectNodeKindRaisesItsOwnRequest()
        {
            var asset = NewMap("custom");
            var graph = asset.graph;
            var start = graph.Add(new MapStartNode());
            var game = graph.Add(new MiniGameNode { game = "lockpick" });
            var clear = graph.Add(new EndingMapNode { endingId = "opened" });
            graph.Flow(start, MapStartNode.NextPort, game);
            graph.Flow(game, MapRequestNode.ResultPort("clear"), clear);

            var map = new StoryMapRunner();
            map.Start(asset);
            var request = (CustomRequest)map.Request;
            Assert.AreEqual("minigame", request.Kind);
            Assert.AreEqual("lockpick", ((MiniGameNode)request.Node).game);
            Assert.AreEqual(MapCompleteResult.NoWire, map.Complete("fail"));
            Assert.AreEqual(MapCompleteResult.Ended, map.Complete("clear"));
            Assert.AreEqual("opened", map.EndingId);
        }
    }
}
