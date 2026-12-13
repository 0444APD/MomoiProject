// 앞 장면의 무대 이어받기: 실행기가 이어받은 무대에서 시작하고, 끝난 장면의 끝 모습을 기록대로 다시 세우고, 지도에서 앞 장면과 구멍을 찾는다.
using System.Linq;
using NUnit.Framework;

namespace GBible.Dialogue.Tests
{
    public sealed class StageCarryTests : StoryGraphFixture
    {
        // 대사 하나짜리 장면: 시작할 때 who가 등장하고(null이면 아무도), leave면 대사를 넘긴 뒤 퇴장한다. uses = 등장 없이 모션을 거는 대상.
        SceneGraphAsset Stage(string id, string who, bool leave = false, string uses = null)
        {
            var scene = NewScene(id);
            var g = scene.graph;
            var entry = g.Entry();
            var line = g.Line("대사");
            g.Flow(entry, EntryNode.NextPort, line);
            g.Flow(line, LineNode.NextPort, g.Result());
            if (who != null)
            {
                g.Signal(entry, EntryNode.StartedPort, g.Add(new EnterPreset { target = who }));
                if (leave) g.Signal(line, LineNode.LeavePort, g.Add(new ExitPreset { target = who }));
            }
            if (uses != null) g.Signal(entry, EntryNode.StartedPort, g.Add(new MotionPreset { target = uses, kind = MotionKind.Bump }));
            return scene;
        }

        static void Next(SceneRunner runner)
        {
            runner.FastForward();
            Assert.IsTrue(runner.Advance(), "대사를 넘긴다");
        }

        [Test]
        public void TheRunnerStartsFromTheInheritedStage()
        {
            var first = NewRunner();
            first.Start(Stage("a", "aria"));
            Next(first);
            Assert.IsTrue(first.LastEnd.HasResult);
            var left = first.State.Clone();
            Assert.IsNotNull(left.Actor("aria"), "끝난 장면의 끝 모습에 퇴장하지 않은 대상이 남는다");

            var empty = NewRunner();
            empty.Start(Stage("b", null));
            Assert.IsNull(empty.State.Actor("aria"), "그냥 시작하면 빈 무대다");

            var inherited = NewRunner();
            inherited.Start(Stage("c", null), EntryNode.DefaultId, left);
            Assert.IsNotNull(inherited.State.Actor("aria"), "이어받으면 앞 장면의 대상이 처음부터 서 있다");
            Assert.IsNotNull(inherited.Frame.State.Actor("aria"), "그리는 모습에도 있다");
            Assert.IsNotNull(left.Actor("aria"), "넘겨준 무대는 건드리지 않는다");
        }

        [Test]
        public void EndLookRetracesAFinishedSceneAlongItsRecord()
        {
            // 선택: 남는다 → 대사가 뜰 때 bren 등장 → 끝 / 간다 → 바로 끝.
            var scene = NewScene("pick");
            var g = scene.graph;
            var entry = g.Entry();
            var choice = g.Add(new ChoiceNode());
            var stay = choice.AddOption("남는다");
            var go = choice.AddOption("간다");
            var line = g.Line("남았다");
            g.Flow(entry, EntryNode.NextPort, choice);
            g.Flow(choice, ChoiceNode.OptionPort(stay.id), line);
            g.Flow(line, LineNode.NextPort, g.Result("stay"));
            g.Flow(choice, ChoiceNode.OptionPort(go.id), g.Result("go"));
            g.Signal(line, LineNode.EnterPort, g.Add(new EnterPreset { target = "bren" }));

            var runner = NewRunner();
            runner.Start(scene);
            Assert.IsTrue(runner.Choose(0));
            Next(runner);
            Assert.AreEqual("stay", runner.LastEnd.Result);
            var stayed = runner.LastProgress;
            Assert.IsNotNull(runner.State.Actor("bren"));

            runner.Start(scene);
            Assert.IsTrue(runner.Choose(1));
            Assert.AreEqual("go", runner.LastEnd.Result);
            var went = runner.LastProgress;

            var again = NewRunner();
            Assert.IsNotNull(again.EndLook(scene, stayed).Actor("bren"), "남는 길의 기록이면 bren이 서 있다");
            Assert.IsNull(again.EndLook(scene, went).Actor("bren"), "가는 길의 기록이면 없다");
            Assert.IsFalse(again.IsActive, "끝 모습만 세우고 장면은 열려 있지 않다");

            // 이어받은 무대 위에서 다시 세운다.
            var from = new StageState();
            from.actors.Add(new ActorState { id = "aria" });
            var both = again.EndLook(scene, stayed, from);
            Assert.IsNotNull(both.Actor("aria"));
            Assert.IsNotNull(both.Actor("bren"));

            // 기록이 그래프와 맞지 않으면(끝까지 가지 못함) null.
            var broken = stayed.Clone();
            broken.decisions.Clear();
            Assert.IsNull(again.EndLook(scene, broken));
        }

        [Test]
        public void TheMapFindsSourcesInheritedLooksAndGaps()
        {
            // 시작 → A(aria 등장) → 분기 → B(이어받기 · aria에 모션) / C(aria 등장 뒤 퇴장) → B
            var map = NewMap("m");
            var g = map.graph;
            var start = g.Add(new MapStartNode());
            var a = g.Add(new SceneMapNode { scene = Stage("a", "aria"), title = "A" });
            var c = g.Add(new SceneMapNode { scene = Stage("c", "aria", leave: true), title = "C" });
            var b = g.Add(new SceneMapNode { scene = Stage("b", null, uses: "aria"), title = "B", inheritStage = true });
            var branch = g.Add(new MapBranchNode());
            g.Flow(start, MapStartNode.NextPort, a);
            g.Flow(a, MapRequestNode.ResultPort(StoryResults.Default), branch);
            g.Flow(branch, MapBranchNode.TruePort, b);
            g.Flow(branch, MapBranchNode.FalsePort, c);
            g.Flow(c, MapRequestNode.ResultPort(StoryResults.Default), b);

            var sources = StageCarry.Sources(g, b, out var fromStart);
            CollectionAssert.AreEquivalent(new[] { a, c }, sources, "분기는 거슬러 지나가 바로 앞의 장면들을 찾는다");
            Assert.IsFalse(fromStart);

            CollectionAssert.Contains(StageCarry.Targets(StageCarry.Inherited(g, b, a)), "aria", "A에서 오면 aria가 남아 있다");
            CollectionAssert.DoesNotContain(StageCarry.Targets(StageCarry.Inherited(g, b, c)), "aria", "C에서 오면 퇴장해서 없다");
            CollectionAssert.AreEqual(new[] { "aria" }, StageCarry.Needs(b.scene), "등장 없이 쓰는 대상");

            var gaps = StageCarry.Gaps(g, b);
            Assert.AreEqual(1, gaps.Count, "aria를 남기지 않는 길은 C 하나다");
            StringAssert.Contains("'C'", gaps[0]);
            Assert.IsTrue(StoryChecks.CheckMap(map).Any(i => i.Kind == StoryIssueKind.CarryGap && i.Node == b.guid), "지도 검사가 경고한다");

            // 이어받지 않으면 재료도 구멍도 없다.
            b.inheritStage = false;
            Assert.IsNull(StageCarry.Inherited(g, b));
            Assert.IsEmpty(StageCarry.Gaps(g, b));
            Assert.IsFalse(StoryChecks.CheckMap(map).Any(i => i.Kind == StoryIssueKind.CarryGap));

            // 앞에 장면이 없는데 이어받게 하면 알린다.
            a.inheritStage = true;
            Assert.AreEqual(1, StageCarry.Gaps(g, a).Count);
        }
    }
}
