using System.Collections.Generic;
using NUnit.Framework;

namespace GBible.Dialogue.Tests
{
    public sealed class StoryChecksTests : StoryGraphFixture
    {
        static List<StoryIssue> Of(List<StoryIssue> issues, StoryIssueKind kind) => issues.FindAll(issue => issue.Kind == kind);

        static string Describe(List<StoryIssue> issues) => string.Join("\n", issues);

        [Test]
        public void MapCatchesADanglingResultAndAnUnreachableNode()
        {
            var scene = NewScene("intro");
            scene.graph.Chain("안녕.");

            var map = NewMap("main");
            var graph = map.graph;
            var start = graph.Add(new MapStartNode());
            var intro = graph.Add(new SceneMapNode { scene = scene });
            var battle = graph.Add(new BattleMapNode { battleId = "gate" });
            var ending = graph.Add(new EndingMapNode { endingId = "good" });
            var orphan = graph.Add(new EndingMapNode { endingId = "lost" });
            graph.Flow(start, MapStartNode.NextPort, intro);
            graph.Flow(intro, MapRequestNode.ResultPort(StoryResults.Default), battle);
            // '승'만 잇고 '패'는 잇지 않는다.
            graph.Flow(battle, MapRequestNode.ResultPort(BattleMapNode.Win), ending);

            var issues = StoryChecks.CheckMap(map);
            var dangling = Of(issues, StoryIssueKind.DanglingResult);
            Assert.AreEqual(1, dangling.Count, Describe(issues));
            Assert.AreEqual(battle.guid, dangling[0].Node);
            Assert.AreEqual(MapRequestNode.ResultPort(BattleMapNode.Lose), dangling[0].Port);

            var unreachable = Of(issues, StoryIssueKind.UnreachableNode);
            Assert.AreEqual(1, unreachable.Count, Describe(issues));
            Assert.AreEqual(orphan.guid, unreachable[0].Node);

            // 잇고 지우면 깨끗하다.
            graph.Flow(battle, MapRequestNode.ResultPort(BattleMapNode.Lose), orphan);
            Assert.IsEmpty(StoryChecks.CheckMap(map), Describe(StoryChecks.CheckMap(map)));
        }

        [Test]
        public void MapCatchesMissingSceneMissingEntryAndStaleResultWire()
        {
            var scene = NewScene("intro");
            var entry = scene.graph.Entry();
            var line = scene.graph.Line("안녕.");
            var result = scene.graph.Result("left");
            scene.graph.Flow(entry, EntryNode.NextPort, line);
            scene.graph.Flow(line, LineNode.NextPort, result);

            var map = NewMap("main");
            var graph = map.graph;
            var start = graph.Add(new MapStartNode());
            var intro = graph.Add(new SceneMapNode { scene = scene });
            var empty = graph.Add(new SceneMapNode());
            var wrongEntry = graph.Add(new EventMapNode { scene = scene, entryId = "nope" });
            var ending = graph.Add(new EndingMapNode { endingId = "end" });
            graph.Flow(start, MapStartNode.NextPort, intro);
            graph.Flow(intro, MapRequestNode.ResultPort("left"), empty);
            graph.Flow(empty, MapRequestNode.ResultPort(StoryResults.Default), wrongEntry);
            graph.Flow(wrongEntry, MapRequestNode.ResultPort("left"), ending);

            var issues = StoryChecks.CheckMap(map);
            Assert.AreEqual(empty.guid, Of(issues, StoryIssueKind.MissingAsset)[0].Node, Describe(issues));
            Assert.AreEqual(wrongEntry.guid, Of(issues, StoryIssueKind.MissingEntry)[0].Node, Describe(issues));
            Assert.IsEmpty(Of(issues, StoryIssueKind.BrokenEdge));

            // 장면의 결과 이름을 바꾸면 지도의 옛 선이 끊긴 선으로 잡히고, 새 결과는 이어지지 않은 결과로 잡힌다.
            result.result = "gone";
            issues = StoryChecks.CheckMap(map);
            Assert.IsNotEmpty(Of(issues, StoryIssueKind.BrokenEdge), Describe(issues));
            Assert.IsNotEmpty(Of(issues, StoryIssueKind.DanglingResult), Describe(issues));
            Assert.Greater(graph.Prune(), 0);
        }

        [Test]
        public void MapWithoutStartIsAnError()
        {
            var map = NewMap("empty");
            var issues = StoryChecks.CheckMap(map);
            Assert.AreEqual(1, Of(issues, StoryIssueKind.NoEntry).Count);
            Assert.AreEqual(StoryIssueSeverity.Error, issues[0].Severity);
        }

        [Test]
        public void CleanSceneHasNoIssues()
        {
            var scene = NewScene("clean");
            var lines = scene.graph.Chain("하나", "둘");
            var enter = scene.graph.Add(new EnterPreset { target = "aria" });
            scene.graph.Signal(lines[0], LineNode.EnterPort, enter);
            scene.graph.Add(new NoteNode { text = "메모는 검사하지 않는다." });
            var issues = StoryChecks.CheckScene(scene);
            Assert.IsEmpty(issues, Describe(issues));
        }

        [Test]
        public void SceneCatchesUnreachableEmptyLineDanglingFlowAndDuplicates()
        {
            var scene = NewScene("messy");
            var graph = scene.graph;
            var entry = graph.Entry();
            var again = graph.Entry();
            var line = graph.Line("   ");
            var copied = graph.Line("복사한 줄");
            copied.key = line.key;
            var orphanLine = graph.Line("아무도 오지 않는 줄");
            var orphanEffect = graph.Add(new FlashEffect());
            var jump = graph.Add(new JumpNode { entryId = "nowhere" });
            graph.Flow(entry, EntryNode.NextPort, line);
            graph.Flow(line, LineNode.NextPort, copied);
            graph.Flow(again, EntryNode.NextPort, jump);
            // copied의 '다음'은 잇지 않는다.

            var issues = StoryChecks.CheckScene(scene);
            Assert.AreEqual(1, Of(issues, StoryIssueKind.DuplicateEntryId).Count, Describe(issues));
            Assert.AreEqual(line.guid, Of(issues, StoryIssueKind.EmptyLine)[0].Node, Describe(issues));
            Assert.AreEqual(copied.guid, Of(issues, StoryIssueKind.DuplicateKey)[0].Node, Describe(issues));
            Assert.AreEqual(jump.guid, Of(issues, StoryIssueKind.MissingEntry)[0].Node, Describe(issues));

            var unreachable = Of(issues, StoryIssueKind.UnreachableNode).ConvertAll(issue => issue.Node);
            CollectionAssert.AreEquivalent(new[] { orphanLine.guid, orphanEffect.guid }, unreachable, Describe(issues));

            // 이어지지 않은 흐름 점은 닿는 노드의 것만 알린다(닿지 않는 줄은 위에서 따로 알렸다).
            var dangling = Of(issues, StoryIssueKind.DanglingFlow);
            Assert.AreEqual(1, dangling.Count, Describe(issues));
            Assert.AreEqual(copied.guid, dangling[0].Node);
            Assert.AreEqual(LineNode.NextPort, dangling[0].Port);
        }

        [Test]
        public void SceneCatchesSignalLoopAndChoiceProblems()
        {
            var scene = NewScene("loops");
            var graph = scene.graph;
            var entry = graph.Entry();
            var line = graph.Line("고리");
            var a = graph.Add(new FlashEffect { duration = 1f });
            var b = graph.Add(new FlashEffect { duration = 1f });
            var once = graph.Add(new FlashEffect());
            var locked = graph.Add(new ChoiceNode());
            var only = locked.AddOption("열쇠가 있어야 한다");
            only.condition = new FlagCondition { flag = "hasKey" };
            var empty = graph.Add(new ChoiceNode());
            graph.Flow(entry, EntryNode.NextPort, line);
            graph.Flow(line, LineNode.NextPort, locked);
            graph.Flow(locked, ChoiceNode.OptionPort(only.id), empty);
            graph.Signal(line, LineNode.EnterPort, a);
            graph.Signal(a, EffectNode.DonePort, b);
            graph.Signal(b, EffectNode.DonePort, a);
            graph.Signal(b, EffectNode.StartedPort, once);

            var issues = StoryChecks.CheckScene(scene);
            var loops = Of(issues, StoryIssueKind.SignalLoop).ConvertAll(issue => issue.Node);
            CollectionAssert.AreEquivalent(new[] { a.guid, b.guid }, loops, Describe(issues));
            CollectionAssert.AreEquivalent(new[] { a.guid, b.guid }, StoryChecks.LoopingEffects(graph));

            Assert.AreEqual(locked.guid, Of(issues, StoryIssueKind.ChoiceWithoutFallback)[0].Node, Describe(issues));
            Assert.AreEqual(empty.guid, Of(issues, StoryIssueKind.EmptyChoice)[0].Node, Describe(issues));

            // 조건 없는 것이 하나라도 있으면 '고를 것 없음'은 이어지지 않아도 된다.
            locked.AddOption("그냥 간다");
            issues = StoryChecks.CheckScene(scene);
            Assert.AreEqual(0, Of(issues, StoryIssueKind.ChoiceWithoutFallback).FindAll(issue => issue.Node == locked.guid).Count, Describe(issues));
        }

        [Test]
        public void KeysMustBeUniqueAcrossScenes()
        {
            var first = NewScene("first");
            var second = NewScene("second");
            var a = first.graph.Chain("하나")[0];
            var b = second.graph.Chain("둘")[0];
            Assert.IsEmpty(StoryChecks.CheckKeys(new[] { first, second }));

            b.key = a.key;
            var issues = StoryChecks.CheckKeys(new[] { first, second });
            Assert.AreEqual(1, issues.Count);
            Assert.AreEqual(StoryIssueKind.DuplicateKey, issues[0].Kind);
            Assert.AreEqual(b.guid, issues[0].Node);
        }

        [Test]
        public void PresetCatchesMissingStartAndUnreachableEffect()
        {
            var preset = NewPreset("p");
            var orphan = preset.graph.Add(new FlashEffect());
            var issues = StoryChecks.CheckPreset(preset);
            Assert.AreEqual(1, Of(issues, StoryIssueKind.NoEntry).Count);
            Assert.AreEqual(orphan.guid, Of(issues, StoryIssueKind.UnreachableNode)[0].Node);

            var start = preset.graph.Add(new PresetEntryNode());
            preset.graph.Signal(start, PresetEntryNode.StartPort, orphan);
            Assert.IsEmpty(StoryChecks.CheckPreset(preset));
        }

        [Test]
        public void GraphRefusesWrongConnections()
        {
            var graph = new NodeGraph();
            var entry = graph.Entry();
            var line = graph.Line("줄");
            var other = graph.Line("다른 줄");
            var effect = graph.Add(new FlashEffect());

            // 흐름 점과 신호 점은 서로 잇지 않는다.
            Assert.IsFalse(graph.CanConnect(entry.guid, EntryNode.NextPort, effect.guid, EffectNode.PlayPort, out _));
            Assert.IsFalse(graph.CanConnect(line.guid, LineNode.EnterPort, other.guid, GraphNode.FlowInPort, out _));
            // 들어오는 점에서 나가는 점으로는 잇지 않는다.
            Assert.IsFalse(graph.CanConnect(line.guid, GraphNode.FlowInPort, entry.guid, EntryNode.NextPort, out _));

            // 흐름 점은 한 곳으로만: 새로 이으면 이전 선을 뗀다. 신호 점은 여러 곳으로.
            graph.Flow(entry, EntryNode.NextPort, line);
            graph.Flow(entry, EntryNode.NextPort, other);
            Assert.AreSame(other, graph.Next(entry, EntryNode.NextPort));
            Assert.AreEqual(1, graph.edges.Count);
            var second = graph.Add(new FlashEffect());
            graph.Signal(line, LineNode.EnterPort, effect);
            graph.Signal(line, LineNode.EnterPort, second);
            Assert.AreEqual(3, graph.edges.Count);

            graph.Remove(effect);
            Assert.AreEqual(2, graph.edges.Count);
            Assert.IsNull(graph.Find(effect.guid));
        }
    }
}
