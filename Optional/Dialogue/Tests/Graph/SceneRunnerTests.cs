using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace GBible.Dialogue.Tests
{
    // 프로젝트가 더한 흐름 노드의 예: 이야기 값으로 두 갈래.
    [Serializable, StoryNode("부자인가", Category = "흐름")]
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed class RichGateNode : CustomFlowNode
    {
        public const string RichPort = "rich";
        public const string PoorPort = "poor";

        public static int Runs;

        public override string Run(SceneRunner runner)
        {
            Runs++;
            return runner.Values != null && runner.Values.GetNumber("gold") >= 10 ? RichPort : PoorPort;
        }

        public override IEnumerable<PortInfo> Ports
        {
            get
            {
                yield return PortInfo.FlowIn();
                yield return PortInfo.FlowOut(RichPort, "부자");
                yield return PortInfo.FlowOut(PoorPort, "가난");
            }
        }
    }

    public sealed class SceneRunnerTests : StoryGraphFixture
    {
        // ── 대사 · 클릭 ───────────────────────────────────────

        [Test]
        public void ClickIsOneUnit_TypeThenShowThenNext()
        {
            var scene = NewScene("s");
            var lines = scene.graph.Chain("가나다라마바", "둘째 줄");
            var stage = new FakeStage();
            var runner = NewRunner(stage: stage);
            var entered = new List<LineNode>();
            runner.LineEntered += entered.Add;
            SceneEnd? ended = null;
            runner.Ended += end => ended = end;

            Assert.IsTrue(runner.Start(scene));
            Assert.AreEqual(ScenePhase.Typing, runner.Phase);
            Assert.AreSame(lines[0], runner.Line);
            Assert.AreEqual(0, runner.VisibleCharacters);

            runner.Tick(0.11f);
            Assert.AreEqual(3, runner.VisibleCharacters);
            Assert.AreEqual(3, stage.Visible);

            // 타이핑 중 클릭: 글을 다 보인다.
            Assert.IsTrue(runner.Advance());
            Assert.AreEqual(ScenePhase.Shown, runner.Phase);
            Assert.AreEqual(6, runner.VisibleCharacters);
            Assert.AreSame(lines[0], runner.Line);

            // 다 나온 뒤 클릭: 다음 줄.
            Assert.IsTrue(runner.Advance());
            Assert.AreSame(lines[1], runner.Line);
            Assert.AreEqual("둘째 줄", stage.LineText);

            runner.Advance();
            runner.Advance();
            Assert.IsFalse(runner.IsActive);
            Assert.AreEqual(ScenePhase.Ended, runner.Phase);
            Assert.AreEqual(SceneEndReason.Result, ended.Value.Reason);
            Assert.AreEqual(StoryResults.Default, ended.Value.Result);
            Assert.IsTrue(stage.Hidden);
            Assert.AreEqual(2, entered.Count);
            Assert.IsNull(runner.Snapshot());
        }

        [Test]
        public void ClickCooldownDropsRapidSecondClick()
        {
            var scene = NewScene("s");
            scene.graph.Chain("하나", "둘");
            var runner = new SceneRunner();
            runner.Start(scene);
            // 첫 클릭은 글을 끝까지 건너뛴다 — 그 뒤 SkipCooldown(0.3초) 동안 받지 않는다.
            Assert.IsTrue(runner.Advance());
            Assert.IsFalse(runner.Advance());
            runner.Tick(0.2f);
            Assert.IsFalse(runner.Advance());
            runner.Tick(0.15f);
            Assert.IsTrue(runner.Advance());
        }

        [Test]
        public void RichTextTagsAreNotCountedAsCharacters()
        {
            Assert.AreEqual(4, RichTextLength.Visible("<b>굵게</b> <color=#ff0000>빨</color>"));
            // 태그가 아닌 꺾쇠 글은 글자다.
            Assert.AreEqual(5, RichTextLength.Visible("<주인공>"));
        }

        [Test]
        public void DanglingFlowEndsWithDefaultResultAndSaysWhere()
        {
            var scene = NewScene("s");
            var entry = scene.graph.Entry();
            var line = scene.graph.Line("끝이 이어지지 않은 줄");
            scene.graph.Flow(entry, EntryNode.NextPort, line);
            var runner = NewRunner();
            runner.Start(scene);
            runner.Advance();
            runner.Advance();
            Assert.AreEqual(SceneEndReason.DanglingFlow, runner.LastEnd.Reason);
            Assert.AreEqual(StoryResults.Default, runner.LastEnd.Result);
            Assert.AreEqual(line.guid, runner.LastEnd.Node);
            Assert.AreEqual(LineNode.NextPort, runner.LastEnd.Port);
        }

        [Test]
        public void StopEndsWithoutResult()
        {
            var scene = NewScene("s");
            scene.graph.Chain("하나");
            var runner = NewRunner();
            runner.Start(scene);
            runner.Stop();
            Assert.IsFalse(runner.IsActive);
            Assert.AreEqual(SceneEndReason.Stopped, runner.LastEnd.Reason);
            Assert.IsFalse(runner.LastEnd.HasResult);
        }

        [Test]
        public void TimedLineAdvancesByItselfAndAutoModeClicksForYou()
        {
            var scene = NewScene("s");
            var lines = scene.graph.Chain("가나다", "라마바");
            lines[0].advance = LineAdvance.Timed;
            lines[0].holdSeconds = 1f;
            var runner = NewRunner();
            runner.Start(scene);

            // 시간 진행(클릭 무시) 대사는 클릭을 받지 않는다.
            Assert.IsFalse(runner.Advance());
            Run(runner, 0.3f);
            Assert.AreEqual(ScenePhase.Shown, runner.Phase);
            Assert.IsFalse(runner.Advance());
            Run(runner, 1.2f);
            Assert.AreSame(lines[1], runner.Line);

            // 자동 진행: 다 나온 뒤 AutoDelay가 지나면 넘어간다.
            runner.AutoMode = true;
            runner.AutoDelay = 2f;
            Run(runner, 0.3f);
            Assert.IsTrue(runner.IsActive);
            Run(runner, 2f);
            Assert.IsFalse(runner.IsActive);
        }

        [Test]
        public void TextsGoThroughTheResolverAndRefreshOnLanguageChange()
        {
            var scene = NewScene("s");
            var lines = scene.graph.Chain("안녕", "잘 가");
            lines[0].speaker = "aria";
            var english = false;
            var stage = new FakeStage();
            var runner = NewRunner(stage: stage);
            runner.ResolveText = (key, source) => english && key == lines[0].key ? "Hello" : source;
            runner.ResolveSpeakerName = id => english ? "Aria" : "아리아";
            runner.Start(scene);
            runner.Advance();
            Assert.AreEqual("안녕", runner.Text);
            Assert.AreEqual("아리아", stage.SpeakerName);

            english = true;
            runner.RefreshTexts();
            Assert.AreEqual("Hello", runner.Text);
            Assert.AreEqual(5, runner.VisibleCharacters);
            Assert.AreEqual("Hello", stage.LineText);
            Assert.AreEqual("Aria", stage.SpeakerName);
            Assert.AreEqual("Hello", runner.Log[0].Text);
        }

        // ── 선택 ─────────────────────────────────────────────

        SceneGraphAsset LockedChoiceScene(out ChoiceNode choice)
        {
            var scene = NewScene("locked");
            var graph = scene.graph;
            var entry = graph.Entry();
            var line = graph.Line("문이 셋 있다.");
            choice = graph.Add(new ChoiceNode());
            var plain = choice.AddOption("그냥 문");
            var hidden = choice.AddOption("열쇠로 여는 문");
            hidden.condition = new FlagCondition { flag = "hasKey" };
            var greyed = choice.AddOption("돈을 내는 문");
            greyed.condition = new NumberCondition { value = "gold", op = CompareOp.GreaterOrEqual, amount = 10 };
            greyed.showWhenLocked = true;
            graph.Flow(entry, EntryNode.NextPort, line);
            graph.Flow(line, LineNode.NextPort, choice);
            graph.Flow(choice, ChoiceNode.OptionPort(plain.id), graph.Result("plain"));
            graph.Flow(choice, ChoiceNode.OptionPort(hidden.id), graph.Result("key"));
            graph.Flow(choice, ChoiceNode.OptionPort(greyed.id), graph.Result("gold"));
            return scene;
        }

        [Test]
        public void LockedOptionIsHiddenOrGreyedByItsCondition()
        {
            var scene = LockedChoiceScene(out var choice);
            var values = new StoryValueBag();
            var stage = new FakeStage();
            var runner = NewRunner(values, stage);
            IReadOnlyList<StoryChoice> shown = null;
            runner.ChoiceShown += (node, choices) => shown = choices;
            runner.Start(scene);
            runner.Advance();
            runner.Advance();

            Assert.AreEqual(ScenePhase.Choosing, runner.Phase);
            Assert.AreSame(choice, runner.Choice);
            // 조건이 안 맞는 '열쇠' 문은 숨고, '돈' 문은 흐리게 보인다.
            Assert.AreEqual(2, runner.Choices.Count);
            Assert.AreSame(choice.options[0], runner.Choices[0].Option);
            Assert.IsTrue(runner.Choices[0].Enabled);
            Assert.AreSame(choice.options[2], runner.Choices[1].Option);
            Assert.IsFalse(runner.Choices[1].Enabled);
            Assert.AreEqual(ChoiceLock.Condition, runner.Choices[1].Lock);
            Assert.AreEqual(2, shown.Count);
            Assert.AreEqual(2, stage.Choices.Count);
            Assert.AreSame(choice, stage.ChoiceNode);

            // 잠긴 것은 고를 수 없다. 대사 클릭도 선택 중에는 받지 않는다.
            Assert.IsFalse(runner.Choose(1));
            Assert.IsFalse(runner.Advance());
            Assert.AreEqual(ScenePhase.Choosing, runner.Phase);

            // 앞에서 얻은 것이 있으면 새로 생기고 열린다.
            values.SetFlag("hasKey", true);
            values.SetNumber("gold", 10);
            runner.Start(scene);
            runner.Advance();
            runner.Advance();
            Assert.AreEqual(3, runner.Choices.Count);
            Assert.IsTrue(runner.Choices[1].Enabled);
            Assert.IsTrue(runner.Choices[2].Enabled);
            Assert.IsTrue(runner.Choose(1));
            Assert.AreEqual("key", runner.LastEnd.Result);
        }

        [Test]
        public void ChoiceWithNothingToPickPassesThroughNoChoicePort()
        {
            var scene = NewScene("s");
            var graph = scene.graph;
            var entry = graph.Entry();
            var line = graph.Line("가게다.");
            var choice = graph.Add(new ChoiceNode());
            var buy = choice.AddOption("산다");
            buy.condition = new NumberCondition { value = "gold", amount = 100 };
            var nothing = graph.Line("살 수 있는 게 없네.");
            graph.Flow(entry, EntryNode.NextPort, line);
            graph.Flow(line, LineNode.NextPort, choice);
            graph.Flow(choice, ChoiceNode.OptionPort(buy.id), graph.Result("bought"));
            graph.Flow(choice, ChoiceNode.NoChoicePort, nothing);
            graph.Flow(nothing, LineNode.NextPort, graph.Result());

            var runner = NewRunner(new StoryValueBag());
            runner.Start(scene);
            runner.Advance();
            runner.Advance();
            Assert.AreSame(nothing, runner.Line);
            Assert.AreNotEqual(ScenePhase.Choosing, runner.Phase);
            CollectionAssert.AreEqual(new[] { SceneRunner.NoChoiceDecision }, runner.Snapshot().decisions);
        }

        [Test]
        public void StageTargetsCanBePickedByTheirId()
        {
            var scene = NewScene("s");
            var graph = scene.graph;
            var entry = graph.Entry();
            var choice = graph.Add(new ChoiceNode { presentation = ChoicePresentation.StageTargets });
            var actor = choice.AddOption("아리아에게 간다");
            actor.targetKind = ChoiceTargetKind.Actor;
            actor.target = "aria";
            var door = choice.AddOption("");
            door.targetKind = ChoiceTargetKind.Hotspot;
            door.target = "door";
            graph.Flow(entry, EntryNode.NextPort, choice);
            graph.Flow(choice, ChoiceNode.OptionPort(actor.id), graph.Result("aria"));
            graph.Flow(choice, ChoiceNode.OptionPort(door.id), graph.Result("door"));

            var runner = NewRunner();
            ChoiceOption picked = null;
            runner.ChoicePicked += (node, option) => picked = option;
            runner.Start(scene);
            Assert.AreEqual(ScenePhase.Choosing, runner.Phase);
            Assert.IsNull(runner.Line);
            Assert.IsFalse(runner.ChooseTarget("window"));
            Assert.IsTrue(runner.ChooseTarget("door"));
            Assert.AreSame(door, picked);
            Assert.AreEqual("door", runner.LastEnd.Result);
        }

        [Test]
        public void CostLocksWhenShortAndIsSpentWhenPicked()
        {
            var scene = NewScene("shop");
            var graph = scene.graph;
            var entry = graph.Entry();
            var choice = graph.Add(new ChoiceNode());
            var buy = choice.AddOption("산다");
            buy.costs.Add(new StoryCost { value = "gold", amount = 5 });
            buy.showWhenLocked = true;
            var leave = choice.AddOption("나간다");
            graph.Flow(entry, EntryNode.NextPort, choice);
            graph.Flow(choice, ChoiceNode.OptionPort(buy.id), graph.Result("bought"));
            graph.Flow(choice, ChoiceNode.OptionPort(leave.id), graph.Result("left"));

            var values = new StoryValueBag();
            values.SetNumber("gold", 3);
            var runner = NewRunner(values);
            var requests = new List<StoryChangeRequest>();
            runner.ValuesRequested += (request, failure) => requests.Add(request);
            runner.Start(scene);
            Assert.AreEqual(ChoiceLock.Cost, runner.Choices[0].Lock);
            Assert.IsFalse(runner.Choose(0));

            values.SetNumber("gold", 5);
            runner.Start(scene);
            Assert.IsTrue(runner.Choices[0].Enabled);
            Assert.IsTrue(runner.Choose(0));
            Assert.AreEqual(0, values.GetNumber("gold"));
            Assert.AreEqual("bought", runner.LastEnd.Result);
            Assert.AreEqual(1, requests.Count);
            Assert.AreEqual(StoryChangeSource.Cost, requests[0].Source);
            Assert.AreEqual(choice.guid, requests[0].Node);
        }

        [Test]
        public void ChanceOutcomeUsesInjectedRandomAndRestoreFollowsTheRecordedOutcome()
        {
            var scene = NewScene("gamble");
            var graph = scene.graph;
            var entry = graph.Entry();
            var choice = graph.Add(new ChoiceNode());
            var roll = choice.AddOption("주사위를 던진다");
            var good = new ChoiceOutcome { name = "성공", weight = 1 };
            var bad = new ChoiceOutcome { name = "실패", weight = 3 };
            roll.outcomes.Add(good);
            roll.outcomes.Add(bad);
            var goodLine = graph.Line("됐다!");
            var badLine = graph.Line("이런.");
            graph.Flow(entry, EntryNode.NextPort, choice);
            graph.Flow(choice, ChoiceNode.OptionPort(roll.id, good.id), goodLine);
            graph.Flow(choice, ChoiceNode.OptionPort(roll.id, bad.id), badLine);
            graph.Flow(goodLine, LineNode.NextPort, graph.Result("good"));
            graph.Flow(badLine, LineNode.NextPort, graph.Result("bad"));
            // 결과마다 점이 하나씩 있다.
            Assert.IsNotNull(choice.Port(ChoiceNode.OptionPort(roll.id, good.id)));
            Assert.IsNull(choice.Port(ChoiceNode.OptionPort(roll.id)));

            var random = new FixedRandom { Value = 0.1 };
            var runner = NewRunner();
            runner.Random = random;
            runner.Start(scene);
            Assert.IsTrue(runner.Choose(0));
            Assert.AreSame(goodLine, runner.Line);
            CollectionAssert.AreEqual(new[] { "gamble/" + roll.id }, random.Purposes);

            random.Value = 0.5;
            runner.Start(scene);
            Assert.IsTrue(runner.Choose(0));
            Assert.AreSame(badLine, runner.Line);
            var saved = runner.Snapshot();
            CollectionAssert.AreEqual(new[] { roll.id + "/" + bad.id }, saved.decisions);

            // 이어 할 때는 다시 뽑지 않고 그때 뽑힌 결과로 간다.
            var restored = NewRunner();
            Assert.IsTrue(restored.Restore(scene, saved));
            Assert.AreSame(badLine, restored.Line);

            // 난수를 넣지 않았으면 첫 결과로 가고 알린다.
            var warnings = new List<string>();
            var blind = NewRunner();
            blind.Warn = warnings.Add;
            blind.Start(scene);
            Assert.IsTrue(blind.Choose(0));
            Assert.AreSame(goodLine, blind.Line);
            Assert.AreEqual(1, warnings.Count);
        }

        // ── 값 바꾸기 ─────────────────────────────────────────

        [Test]
        public void ValueChangeThatFailsKeepsTheRunnerOnTheLine()
        {
            var scene = NewScene("pay");
            var graph = scene.graph;
            var entry = graph.Entry();
            var line1 = graph.Line("통행료는 10골드다.");
            var pay = graph.Add(new SetValuesNode());
            pay.changes.Add(new AddNumber { value = "gold", amount = -10, allowNegative = false });
            var line2 = graph.Line("지나가라.");
            graph.Flow(entry, EntryNode.NextPort, line1);
            graph.Flow(line1, LineNode.NextPort, pay);
            graph.Flow(pay, SetValuesNode.NextPort, line2);
            graph.Flow(line2, LineNode.NextPort, graph.Result());

            var values = new StoryValueBag();
            values.SetNumber("gold", 3);
            var runner = NewRunner(values);
            var failures = new List<string>();
            var requested = 0;
            runner.Failed += failures.Add;
            runner.ValuesRequested += (request, failure) => requested++;
            runner.Start(scene);
            runner.Advance();

            Assert.IsFalse(runner.Advance());
            Assert.AreSame(line1, runner.Line);
            Assert.AreEqual(ScenePhase.Shown, runner.Phase);
            Assert.AreEqual(1, failures.Count);
            Assert.AreEqual(3, values.GetNumber("gold"));
            // 미리 해 보기에서 걸렸으므로 실제 요청은 나가지 않았다.
            Assert.AreEqual(0, requested);

            values.SetNumber("gold", 10);
            Assert.IsTrue(runner.Advance());
            Assert.AreSame(line2, runner.Line);
            Assert.AreEqual(0, values.GetNumber("gold"));
            Assert.AreEqual(1, requested);
        }

        [Test]
        public void LaterValueChangeThatFailsReturnsToTheLine()
        {
            var scene = NewScene("pay2");
            var graph = scene.graph;
            var entry = graph.Entry();
            var line1 = graph.Line("두 번 낸다.");
            var first = graph.Add(new SetValuesNode());
            first.changes.Add(new AddNumber { value = "gold", amount = -5, allowNegative = false });
            var second = graph.Add(new SetValuesNode());
            second.changes.Add(new AddNumber { value = "gold", amount = -5, allowNegative = false });
            var line2 = graph.Line("끝.");
            graph.Flow(entry, EntryNode.NextPort, line1);
            graph.Flow(line1, LineNode.NextPort, first);
            graph.Flow(first, SetValuesNode.NextPort, second);
            graph.Flow(second, SetValuesNode.NextPort, line2);
            graph.Flow(line2, LineNode.NextPort, graph.Result());

            var values = new StoryValueBag();
            values.SetNumber("gold", 7);
            var runner = NewRunner(values);
            var failures = new List<string>();
            runner.Failed += failures.Add;
            runner.Start(scene);
            runner.Advance();
            Assert.IsFalse(runner.Advance());
            Assert.AreSame(line1, runner.Line);
            Assert.AreEqual(ScenePhase.Shown, runner.Phase);
            Assert.AreEqual(1, runner.Snapshot().stops);
            Assert.AreEqual(1, failures.Count);
        }

        [Test]
        public void StartIsRefusedWhenTheOpeningValueChangeFails()
        {
            var scene = NewScene("gate");
            var graph = scene.graph;
            var entry = graph.Entry();
            var pay = graph.Add(new SetValuesNode());
            pay.changes.Add(new AddNumber { value = "gold", amount = -1, allowNegative = false });
            var line = graph.Line("들어왔다.");
            graph.Flow(entry, EntryNode.NextPort, pay);
            graph.Flow(pay, SetValuesNode.NextPort, line);

            var runner = NewRunner(new StoryValueBag());
            var failures = new List<string>();
            runner.Failed += failures.Add;
            Assert.IsFalse(runner.Start(scene));
            Assert.IsFalse(runner.IsActive);
            Assert.AreEqual(1, failures.Count);
        }

        [Test]
        public void BranchReadsStoryValuesAndProjectFlowNodePicksItsPort()
        {
            var scene = NewScene("branch");
            var graph = scene.graph;
            var entry = graph.Entry();
            var branch = graph.Add(new BranchNode
            {
                condition = new AllCondition
                {
                    conditions =
                    {
                        new FlagCondition { flag = "invited" },
                        new NotCondition { condition = new FlagCondition { flag = "banned" } },
                        new AnyCondition { conditions = { new NumberCondition { value = "gold", amount = 10 }, new FlagCondition { flag = "noble" } } },
                    },
                },
            });
            var gate = graph.Add(new RichGateNode());
            graph.Flow(entry, EntryNode.NextPort, branch);
            graph.Flow(branch, BranchNode.TruePort, gate);
            graph.Flow(branch, BranchNode.FalsePort, graph.Result("refused"));
            graph.Flow(gate, RichGateNode.RichPort, graph.Result("rich"));
            graph.Flow(gate, RichGateNode.PoorPort, graph.Result("poor"));

            var values = new StoryValueBag();
            var runner = NewRunner(values);
            runner.Start(scene);
            Assert.AreEqual("refused", runner.LastEnd.Result);

            values.SetFlag("invited", true);
            values.SetFlag("noble", true);
            runner.Start(scene);
            Assert.AreEqual("poor", runner.LastEnd.Result);

            values.SetNumber("gold", 10);
            runner.Start(scene);
            Assert.AreEqual("rich", runner.LastEnd.Result);

            values.SetFlag("banned", true);
            runner.Start(scene);
            Assert.AreEqual("refused", runner.LastEnd.Result);
        }

        // ── 신호와 효과 ───────────────────────────────────────

        [Test]
        public void LineWaitsForTheEffectSignalBeforeItsTextStarts()
        {
            var scene = NewScene("gated");
            var lines = scene.graph.Chain("첫 줄", "연출이 끝난 뒤 나오는 줄");
            var wait = scene.graph.Add(new FlashEffect { duration = 1f });
            scene.graph.Signal(lines[1], LineNode.EnterPort, wait);
            scene.graph.Signal(wait, EffectNode.DonePort, lines[1], LineNode.TextStartPort);
            var stage = new FakeStage();
            var runner = NewRunner(stage: stage);
            runner.Start(scene);
            runner.Advance();
            runner.Advance();

            Assert.AreSame(lines[1], runner.Line);
            Assert.AreEqual(ScenePhase.Staging, runner.Phase);
            Assert.IsTrue(runner.InputBlocked);
            Run(runner, 0.5f);
            Assert.AreEqual(ScenePhase.Staging, runner.Phase);
            // 막는 효과가 도는 동안 클릭은 무시된다. 글은 아직 앞 줄이다.
            Assert.IsFalse(runner.Advance());
            Assert.AreEqual("첫 줄", stage.LineText);

            Run(runner, 0.6f);
            Assert.AreNotEqual(ScenePhase.Staging, runner.Phase);
            Assert.AreEqual("연출이 끝난 뒤 나오는 줄", stage.LineText);
            Assert.IsFalse(runner.InputBlocked);
        }

        [Test]
        public void ClickSkipsANonBlockingEffectToTheEndOfTheUnit()
        {
            var scene = NewScene("gated");
            var lines = scene.graph.Chain("기다리는 줄");
            var wait = scene.graph.Add(new FlashEffect { duration = 5f, blockInput = false });
            scene.graph.Signal(lines[0], LineNode.EnterPort, wait);
            scene.graph.Signal(wait, EffectNode.DonePort, lines[0], LineNode.TextStartPort);
            var runner = NewRunner();
            runner.Start(scene);
            Assert.AreEqual(ScenePhase.Staging, runner.Phase);
            // 클릭 = 넘기기 단위의 끝으로: 막지 않는 연출은 끝나고, 글도 다 나온다. 다음 줄로는 아직 가지 않는다.
            Assert.IsTrue(runner.Advance());
            Assert.AreEqual(ScenePhase.Shown, runner.Phase);
            Assert.AreEqual(0, runner.RunningEffects);
        }

        [Test]
        public void MarksAndDelayFireInTime()
        {
            var scene = NewScene("marks");
            var lines = scene.graph.Chain("줄");
            var wait = scene.graph.Add(new FlashEffect { delay = 0.5f, duration = 1f, blockInput = false });
            var half = new ProgressMark { percent = 50 };
            wait.marks.Add(half);
            var flash = scene.graph.Add(new FlashEffect { duration = 0.1f, blockInput = false });
            scene.graph.Signal(lines[0], LineNode.EnterPort, wait);
            scene.graph.Signal(wait, EffectNode.MarkPrefix + half.id, flash);
            var stage = new FakeStage();
            var runner = NewRunner(stage: stage);
            runner.Start(scene);
            Run(runner, 0.4f);
            CollectionAssert.DoesNotContain(stage.Begun, wait);
            Run(runner, 0.4f);
            CollectionAssert.Contains(stage.Begun, wait);
            CollectionAssert.DoesNotContain(stage.Begun, flash);
            Run(runner, 0.4f);
            CollectionAssert.Contains(stage.Begun, flash);
        }

        [Test]
        public void LeaveEffectsPlayBeforeTheNextLineEnters()
        {
            // 넘긴 뒤의 트윈이 다 끝나야 다음 대사가 들어온다(연출 탭과 같은 시간표).
            var scene = NewScene("leave");
            var lines = scene.graph.Chain("하나", "둘");
            var wait = scene.graph.Add(new FlashEffect { duration = 0.5f, blockInput = false });
            scene.graph.Signal(lines[0], LineNode.LeavePort, wait);
            var runner = NewRunner();
            runner.Start(scene);
            runner.FastForward();
            Assert.IsTrue(runner.Advance());
            Assert.AreEqual(ScenePhase.Playing, runner.Phase);
            Assert.AreSame(lines[0], runner.Line, "앞 대사가 화면에 남아 있다");
            Run(runner, 0.3f);
            Assert.AreSame(lines[0], runner.Line);
            Run(runner, 0.3f);
            Assert.AreSame(lines[1], runner.Line);

            // 넘긴 뒤의 넘길 수 있는 트윈은 클릭으로 건너뛴다 — 다음 대사가 바로 들어온다.
            var again = NewRunner();
            again.Start(scene);
            again.FastForward();
            again.Advance();
            Assert.IsTrue(again.Advance());
            Assert.AreSame(lines[1], again.Line);
        }

        [Test]
        public void SignalLoopIsCutAtTheSameRepeatsAsTheTweenTabAndBlocksOnlyItsFirstLap()
        {
            var scene = NewScene("loop");
            var lines = scene.graph.Chain("하나", "둘");
            var a = scene.graph.Add(new FlashEffect { duration = 0.2f });
            var b = scene.graph.Add(new FlashEffect { duration = 0.2f });
            scene.graph.Signal(lines[0], LineNode.EnterPort, a);
            scene.graph.Signal(a, EffectNode.DonePort, b);
            scene.graph.Signal(b, EffectNode.DonePort, a);
            var runner = NewRunner();
            runner.Start(scene);
            Assert.IsTrue(runner.InputBlocked);
            Run(runner, 0.6f);
            // 한 바퀴 돈 뒤에는 계속 돌아도 클릭을 막지 않는다.
            Assert.IsFalse(runner.InputBlocked);
            Assert.AreEqual(1, runner.RunningEffects);
            // 고리는 연출 탭처럼 노드마다 TweenTrack.MaxRepeats번에서 끊긴다(그 토막의 끝 = 여덟 바퀴).
            Assert.AreEqual(TweenTrack.MaxRepeats * 0.4f, runner.Segment.Length, 1e-4f);
            Assert.IsTrue(runner.Advance(), "두 바퀴째부터는 클릭이 넘기기 단위의 끝으로 건너뛴다");
            Assert.AreEqual(0, runner.RunningEffects);
            Assert.IsTrue(runner.Advance());
            Assert.AreSame(lines[1], runner.Line);
        }

        [Test]
        public void TheGameDrawsTheSameFramesAsTheTweenTab()
        {
            // 연출 탭(TweenTrack.Build)과 게임(SceneRunner)이 같은 시각에 같은 모습을 낸다 — 묶음 · 이벤트 · 대사 시작 신호까지.
            var preset = NewPreset("nod");
            var presetEntry = preset.graph.Add(new PresetEntryNode());
            var down = preset.graph.Add(new MoveTween { axis = MoveAxis.Y, y = -0.05f, duration = 0.3f, ease = Ease.Linear });
            var up = preset.graph.Add(new MoveTween { axis = MoveAxis.Y, y = 0f, duration = 0.3f, ease = Ease.Linear });
            preset.graph.Signal(presetEntry, PresetEntryNode.StartPort, down);
            preset.graph.Signal(down, EffectNode.DonePort, up);

            var scene = NewScene("same");
            var graph = scene.graph;
            var entry = graph.Entry();
            var first = graph.Line("가나다", "aria");
            var second = graph.Line("라마바사", "bren");
            graph.Flow(entry, EntryNode.NextPort, first);
            graph.Flow(first, LineNode.NextPort, second);
            graph.Flow(second, LineNode.NextPort, graph.Result());
            var enterA = graph.Add(new EnterPreset { target = "aria", slot = StageSlot.Left, feel = PresetFeel.Custom, seconds = 0.4f, blockInput = true });
            var enterB = graph.Add(new EnterPreset { target = "bren", slot = StageSlot.Right, feel = PresetFeel.Custom, seconds = 0.4f });
            var nod = graph.Add(new PresetEffect { preset = preset, target = "aria" });
            var send = graph.Add(new TweenEventNode { eventName = "끝" });
            var listen = graph.Add(new TweenListenNode { eventName = "끝" });
            var spin = graph.Add(new RotateTween { target = "bren", degrees = 15f, duration = 0.5f, ease = Ease.Linear });
            graph.Signal(entry, EntryNode.StartedPort, enterA);
            graph.Signal(first, LineNode.EnterPort, nod);
            graph.Signal(nod, EffectNode.DonePort, send, TweenEventNode.FirePort);
            graph.Signal(first, LineNode.LeavePort, enterB);
            graph.Signal(listen, TweenListenNode.HeardPort, spin);
            graph.Signal(enterB, EffectNode.DonePort, second, LineNode.TextStartPort);

            var track = TweenTrack.Build(scene);
            var runner = NewRunner();
            runner.Start(scene);
            // 게임은 바리게이트에서 기다린 시간을 시간표에 넣지 않으므로, 바로 넘기면 시간표의 시각이 연출 탭과 같다.
            for (var guard = 0; guard < 400 && runner.IsActive; guard++)
            {
                var expected = track.Evaluate(runner.TrackTime, null, runner.Segment.Index).State;
                Assert.AreEqual(JsonUtility.ToJson(expected), JsonUtility.ToJson(runner.Frame.State), $"{runner.TrackTime:0.00}초");
                if (runner.Phase == ScenePhase.Shown && runner.TrackTime >= runner.Segment.End - 1e-4f) runner.Advance();
                else runner.Tick(0.05f);
            }
            Assert.IsFalse(runner.IsActive);
            Assert.AreEqual(track.Length, runner.TrackTime, 1e-3f);
        }

        [Test]
        public void PresetPlaysItsInnerEffectsAndExportsSignals()
        {
            // 묶음: 시작 → 투명도(0.5초) → 완료하면 '맞음' 신호를 내보낸다.
            var preset = NewPreset("hitReaction");
            var presetEntry = preset.graph.Add(new PresetEntryNode());
            var inner = preset.graph.Add(new FadeTween { alpha = 0.4f, duration = 0.5f, blockInput = true });
            var output = preset.graph.Add(new PresetOutputNode { signal = "hit" });
            preset.graph.Signal(presetEntry, PresetEntryNode.StartPort, inner);
            preset.graph.Signal(inner, EffectNode.DonePort, output, PresetOutputNode.FirePort);

            var scene = NewScene("preset");
            var graph = scene.graph;
            var entry = graph.Entry();
            var enter = graph.Add(new EnterPreset { target = "bren", way = EnterWay.Cut });
            var line = graph.Line("맞았다!", "aria");
            var node = graph.Add(new PresetEffect { preset = preset, target = "bren" });
            var flash = graph.Add(new FlashEffect { duration = 0.1f });
            graph.Flow(entry, EntryNode.NextPort, line);
            graph.Flow(line, LineNode.NextPort, graph.Result());
            graph.Signal(entry, EntryNode.StartedPort, enter);
            graph.Signal(line, LineNode.EnterPort, node);
            graph.Signal(node, PresetEffect.OutputPrefix + "hit", flash);
            graph.Signal(node, EffectNode.DonePort, line, LineNode.TextStartPort);

            var stage = new FakeStage();
            var runner = NewRunner(stage: stage);
            runner.Start(scene);
            Assert.AreEqual(ScenePhase.Staging, runner.Phase);
            // 묶음 안에서 대상을 비운 효과는 묶음 노드의 대상을 가리킨다(화자가 아니라).
            Assert.AreEqual(0.4f, runner.State.Actor("bren").alpha, 1e-5f);
            CollectionAssert.DoesNotContain(stage.Begun, flash);
            Run(runner, 0.3f);
            Assert.AreEqual(ScenePhase.Staging, runner.Phase);
            Run(runner, 0.3f);
            CollectionAssert.Contains(stage.Begun, flash);
            Assert.AreNotEqual(ScenePhase.Staging, runner.Phase);
        }

        [Test]
        public void SignalNodeTellsTheGameOnceAndNotWhenRestoring()
        {
            var scene = NewScene("signal");
            var graph = scene.graph;
            var entry = graph.Entry();
            var line1 = graph.Line("가게를 연다.");
            var signal = graph.Add(new SignalNode { signal = "openShop" });
            var line2 = graph.Line("어서 오세요.");
            graph.Flow(entry, EntryNode.NextPort, line1);
            graph.Flow(line1, LineNode.NextPort, signal);
            graph.Flow(signal, SignalNode.NextPort, line2);
            graph.Flow(line2, LineNode.NextPort, graph.Result());

            var signals = new List<string>();
            var runner = NewRunner();
            runner.Signaled += signals.Add;
            runner.Start(scene);
            runner.Advance();
            runner.Advance();
            CollectionAssert.AreEqual(new[] { "openShop" }, signals);
            var saved = runner.Snapshot();

            var restored = NewRunner();
            restored.Signaled += signals.Add;
            Assert.IsTrue(restored.Restore(scene, saved));
            Assert.AreSame(line2, restored.Line);
            Assert.AreEqual(1, signals.Count);
        }

        // ── 같은 화면: 재생 · 빨리 감기 · 이어 하기 ───────────

        sealed class StagedScene
        {
            public SceneGraphAsset Scene;
            public List<LineNode> Lines;
            public SfxEffect Sfx;
            public BackgroundEffect Background;
            public FadeTween Fade;
        }

        StagedScene BuildStagedScene()
        {
            var staged = new StagedScene { Scene = NewScene("staged") };
            var graph = staged.Scene.graph;
            staged.Lines = graph.Chain("안녕.", "그래.", "좋아.");
            var lines = staged.Lines;
            lines[0].speaker = "aria";
            lines[1].speaker = "bren";
            lines[2].speaker = "aria";
            lines[2].expression = "smile";
            EntryNode entry = null;
            foreach (var found in graph.OfType<EntryNode>()) entry = found;

            staged.Background = graph.Add(new BackgroundEffect { background = "room", duration = 1f });
            graph.Signal(entry, EntryNode.StartedPort, staged.Background);

            // 첫 줄: 화자가 왼쪽에 들어오고, 끝나면 상대가 오른쪽에 들어온다.
            var enterA = graph.Add(new EnterPreset { slot = StageSlot.Left, feel = PresetFeel.Custom, seconds = 0.5f, blockInput = true });
            var enterB = graph.Add(new EnterPreset { target = "bren", slot = StageSlot.Right, feel = PresetFeel.Custom, seconds = 0.5f, blockInput = true });
            graph.Signal(lines[0], LineNode.EnterPort, enterA);
            graph.Signal(enterA, EffectNode.DonePort, enterB);

            // 둘째 줄: 카메라 · 이동 · 소품 · 효과음(한 번짜리).
            var camera = graph.Add(new CameraEffect { offset = new Vector3(0.1f, 0f, 1f), zoomPercent = 120f, duration = 0.6f });
            var move = graph.Add(new MotionPreset { target = "aria", kind = MotionKind.Shift, slot = StageSlot.Center, delay = 0.2f, blockInput = true });
            var prop = graph.Add(new EnterPreset { target = "key", what = EnterWhat.Prop, x = 0.7f, y = 0.3f, blockInput = true });
            staged.Sfx = graph.Add(new SfxEffect());
            graph.Signal(lines[1], LineNode.EnterPort, camera);
            graph.Signal(lines[1], LineNode.EnterPort, move);
            graph.Signal(lines[1], LineNode.EnterPort, prop);
            graph.Signal(lines[1], LineNode.EnterPort, staged.Sfx);

            // 셋째 줄: 투명도 · 카툰 컷 · 음악 · 초점.
            staged.Fade = graph.Add(new FadeTween { target = "bren", alpha = 0.6f, blockInput = true });
            var frame = graph.Add(new EnterPreset { target = "f1", what = EnterWhat.Cut, blockInput = true });
            var bgm = graph.Add(new BgmEffect { volume = 0.8f, duration = 2f });
            var focus = graph.Add(new FocusEffect { mode = FocusMode.Depth, depth = 3f });
            var letterbox = graph.Add(new LetterboxEffect { thickness = 0.12f });
            graph.Signal(lines[2], LineNode.EnterPort, staged.Fade);
            graph.Signal(lines[2], LineNode.EnterPort, frame);
            graph.Signal(lines[2], LineNode.EnterPort, bgm);
            graph.Signal(lines[2], LineNode.EnterPort, focus);
            graph.Signal(lines[2], LineNode.EnterPort, letterbox);
            return staged;
        }

        [Test]
        public void StateEffectsGiveTheSameStageWhetherPlayedFastForwardedOrRestored()
        {
            var staged = BuildStagedScene();

            // ① 시간을 흘리며 끝까지 재생.
            var playedStage = new FakeStage();
            var played = NewRunner(stage: playedStage);
            played.Start(staged.Scene);
            Run(played, 3f);
            Assert.IsTrue(played.Advance());
            Run(played, 3f);
            Assert.IsTrue(played.Advance());
            Run(played, 3f);
            Assert.AreSame(staged.Lines[2], played.Line);
            Assert.AreEqual(0, played.RunningEffects);

            // ② 빨리 감기로.
            var fast = NewRunner();
            fast.Start(staged.Scene);
            fast.FastForward();
            Assert.IsTrue(fast.Advance());
            fast.FastForward();
            Assert.IsTrue(fast.Advance());
            fast.FastForward();
            Assert.AreSame(staged.Lines[2], fast.Line);

            // ③ 진행 기록에서 이어 하기(저장 형식으로 오간 것).
            var saved = JsonUtility.FromJson<SceneProgress>(JsonUtility.ToJson(played.Snapshot()));
            Assert.AreEqual(3, saved.stops);
            var restoredStage = new FakeStage();
            var restored = NewRunner(stage: restoredStage);
            Assert.IsTrue(restored.Restore(staged.Scene, saved));
            Assert.AreSame(staged.Lines[2], restored.Line);
            Assert.IsFalse(restored.Replaying);
            // 상태 효과는 시작하는 순간 끝 모습을 적으므로, 이 줄의 연출이 아직 도는 중이어도 논리 상태는 같다.
            Assert.Greater(restored.RunningEffects, 0);
            var early = JsonUtility.ToJson(restored.State);
            restored.FastForward();

            var expected = JsonUtility.ToJson(played.State);
            Assert.AreEqual(expected, JsonUtility.ToJson(fast.State));
            Assert.AreEqual(expected, JsonUtility.ToJson(restored.State));
            Assert.AreEqual(expected, early);

            // 그 상태가 빈 것이 아닌지.
            var state = played.State;
            Assert.AreEqual("room", state.background);
            Assert.AreEqual("aria", state.speaker);
            Assert.AreEqual(2, state.actors.Count);
            Assert.AreEqual(0.5f, state.Actor("aria").x, 1e-5f);
            Assert.AreEqual("smile", state.Actor("aria").expression);
            Assert.AreEqual(0.8f, state.Actor("bren").x, 1e-5f);
            Assert.AreEqual(0.6f, state.Actor("bren").alpha, 1e-5f);
            Assert.AreEqual(1.2f, state.cameraZoom, 1e-5f);
            Assert.AreEqual(1f, state.cameraPosition.z, 1e-5f);
            Assert.AreEqual(1, state.props.Count);
            Assert.AreEqual(1, state.frames.Count);
            Assert.AreEqual(0.12f, state.letterbox, 1e-5f);
            Assert.IsTrue(state.musicSet);
            Assert.IsTrue(state.TryGetFocusDepth(out var focusDepth));
            Assert.AreEqual(3f, focusDepth, 1e-5f);

            // 한 번짜리 연출: 재생에서는 났고, 이어 하기에서는 지나온 줄의 것이 나지 않는다.
            CollectionAssert.Contains(playedStage.Begun, staged.Sfx);
            CollectionAssert.DoesNotContain(restoredStage.Begun, staged.Sfx);
            // 지나온 상태 효과는 전환 없이 끝 모습으로만 적용되고, 저장한 줄의 연출은 보통으로 재생된다.
            CollectionAssert.DoesNotContain(restoredStage.Begun, staged.Background);
            CollectionAssert.Contains(restoredStage.Begun, staged.Fade);
            Assert.AreEqual("room", restoredStage.Applied.background);
            Assert.AreEqual("좋아.", restoredStage.LineText);
            // 로그도 지나온 줄까지 되살아난다.
            Assert.AreEqual(3, restored.Log.Count);
        }

        [Test]
        public void SkipToChoiceGivesTheSameStageAsPlaying()
        {
            var staged = BuildStagedScene();
            var played = NewRunner();
            played.Start(staged.Scene);
            for (var i = 0; i < 3; i++)
            {
                Run(played, 3f);
                played.Advance();
            }
            Assert.IsFalse(played.IsActive);

            var stage = new FakeStage();
            var skipped = NewRunner(stage: stage);
            skipped.Start(staged.Scene);
            skipped.SkipToChoice();
            Assert.IsFalse(skipped.IsActive);
            Assert.AreEqual(JsonUtility.ToJson(played.State), JsonUtility.ToJson(skipped.State));
            CollectionAssert.DoesNotContain(stage.Begun, staged.Sfx);
            Assert.IsTrue(stage.Hidden);
        }

        // ── 진행 기록 ─────────────────────────────────────────

        [Test]
        public void RestoreFollowsRecordedDecisionsWithoutReapplyingValueChanges()
        {
            var scene = NewScene("coins");
            var graph = scene.graph;
            var entry = graph.Entry();
            var line1 = graph.Line("동전이 떨어져 있다.");
            var choice = graph.Add(new ChoiceNode());
            var take = choice.AddOption("줍는다");
            var pass = choice.AddOption("지나친다");
            var gain = graph.Add(new SetValuesNode());
            gain.changes.Add(new AddNumber { value = "gold", amount = 5 });
            gain.changes.Add(new SetFlag { flag = "tookCoins" });
            var took = graph.Line("주머니가 묵직하다.");
            var passed = graph.Line("못 본 척했다.");
            graph.Flow(entry, EntryNode.NextPort, line1);
            graph.Flow(line1, LineNode.NextPort, choice);
            graph.Flow(choice, ChoiceNode.OptionPort(take.id), gain);
            graph.Flow(gain, SetValuesNode.NextPort, took);
            graph.Flow(choice, ChoiceNode.OptionPort(pass.id), passed);
            graph.Flow(took, LineNode.NextPort, graph.Result());
            graph.Flow(passed, LineNode.NextPort, graph.Result());

            var values = new StoryValueBag();
            var runner = NewRunner(values);
            var progressChanges = 0;
            runner.ProgressChanged += () => progressChanges++;
            runner.Start(scene);
            runner.Advance();
            runner.Advance();

            // 선택 앞에서 저장한 것: 이어 하면 선택이 다시 뜬다.
            var atChoice = runner.Snapshot();
            Assert.AreEqual(2, atChoice.stops);
            Assert.AreEqual(choice.guid, atChoice.node);
            var choiceStage = new FakeStage();
            var resumedAtChoice = NewRunner(values, choiceStage);
            Assert.IsTrue(resumedAtChoice.Restore(scene, atChoice));
            Assert.AreEqual(ScenePhase.Choosing, resumedAtChoice.Phase);
            Assert.AreEqual(2, resumedAtChoice.Choices.Count);
            Assert.AreEqual(2, choiceStage.Choices.Count);
            Assert.AreEqual("동전이 떨어져 있다.", choiceStage.LineText);

            Assert.IsTrue(runner.Choose(0));
            Assert.AreSame(took, runner.Line);
            Assert.AreEqual(5, values.GetNumber("gold"));
            Assert.IsTrue(values.GetFlag("tookCoins"));
            Assert.Greater(progressChanges, 0);

            var saved = runner.Snapshot();
            Assert.AreEqual("coins", saved.scene);
            Assert.AreEqual(3, saved.stops);
            CollectionAssert.AreEqual(new[] { take.id }, saved.decisions);

            // 이어 하기: 같은 줄로 돌아오고, 값은 다시 바뀌지 않는다.
            var requested = 0;
            var entered = new List<LineNode>();
            var restored = NewRunner(values);
            restored.ValuesRequested += (request, failure) => requested++;
            restored.LineEntered += entered.Add;
            Assert.IsTrue(restored.Restore(scene, saved));
            Assert.AreSame(took, restored.Line);
            Assert.AreEqual(5, values.GetNumber("gold"));
            Assert.AreEqual(0, requested);
            // 게임 쪽에는 저장한 줄만 알린다.
            CollectionAssert.AreEqual(new[] { took }, entered);

            // 로그: 대사 → 고른 것 → 대사. 마지막으로 고른 뒤의 대사는 RecentLogStart부터.
            Assert.AreEqual(3, restored.Log.Count);
            Assert.IsTrue(restored.Log[1].IsChoice);
            Assert.AreEqual("줍는다", restored.Log[1].Text);
            Assert.AreEqual(2, restored.RecentLogStart);
            Assert.AreEqual("주머니가 묵직하다.", restored.Log[restored.RecentLogStart].Text);

            // 이어 한 뒤에는 보통으로 진행한다.
            restored.Advance();
            restored.Advance();
            Assert.IsFalse(restored.IsActive);
            Assert.AreEqual(StoryResults.Default, restored.LastEnd.Result);
        }

        [Test]
        public void RestoreDoesNotRerunProjectFlowNodesOrBranches()
        {
            var scene = NewScene("gate");
            var graph = scene.graph;
            var entry = graph.Entry();
            var gate = graph.Add(new RichGateNode());
            var branch = graph.Add(new BranchNode { condition = new FlagCondition { flag = "invited" } });
            var rich = graph.Line("어서 오십시오.");
            var poor = graph.Line("돌아가라.");
            var uninvited = graph.Line("초대장은?");
            graph.Flow(entry, EntryNode.NextPort, gate);
            graph.Flow(gate, RichGateNode.RichPort, branch);
            graph.Flow(gate, RichGateNode.PoorPort, poor);
            graph.Flow(branch, BranchNode.TruePort, rich);
            graph.Flow(branch, BranchNode.FalsePort, uninvited);

            var values = new StoryValueBag();
            values.SetNumber("gold", 10);
            values.SetFlag("invited", true);
            var runner = NewRunner(values);
            runner.Start(scene);
            Assert.AreSame(rich, runner.Line);
            var saved = runner.Snapshot();
            CollectionAssert.AreEqual(new[] { SceneRunner.FlowDecisionPrefix + RichGateNode.RichPort, SceneRunner.TrueDecision }, saved.decisions);

            // 저장한 뒤 값이 달라져도 그때 간 길을 따른다.
            values.SetNumber("gold", 0);
            values.SetFlag("invited", false);
            RichGateNode.Runs = 0;
            var restored = NewRunner(values);
            Assert.IsTrue(restored.Restore(scene, saved));
            Assert.AreSame(rich, restored.Line);
            Assert.AreEqual(0, RichGateNode.Runs);
        }

        [Test]
        public void RestoreFailsWhenTheGraphNoLongerMatches()
        {
            var scene = NewScene("short");
            scene.graph.Chain("하나");
            var stage = new FakeStage();
            var runner = NewRunner(stage: stage);
            var ended = 0;
            runner.Ended += end => ended++;
            Assert.IsFalse(runner.Restore(scene, new SceneProgress { scene = "short", entry = "start", stops = 5 }));
            Assert.IsFalse(runner.IsActive);
            Assert.AreEqual(0, ended);
            Assert.IsTrue(stage.Hidden);
            Assert.IsFalse(runner.Restore(scene, new SceneProgress { scene = "short", entry = "missing", stops = 1 }));
        }

        // ── 읽은 대사 ─────────────────────────────────────────

        [Test]
        public void LinesAreRecordedAsReadOnceShown()
        {
            var scene = NewScene("read");
            var lines = scene.graph.Chain("하나", "둘");
            var runner = NewRunner();
            var read = new List<string>();
            runner.LineRead += read.Add;
            runner.Start(scene);
            Assert.IsFalse(runner.LineWasRead);
            Assert.IsEmpty(read);
            runner.Advance();
            CollectionAssert.AreEqual(new[] { lines[0].key }, read);
            runner.Advance();
            runner.Advance();
            runner.Advance();
            CollectionAssert.AreEqual(new[] { lines[0].key, lines[1].key }, runner.Read.lines);

            // 기록은 저장 형식으로 오갈 수 있고, 다시 보면 읽은 줄로 들어온다.
            var again = NewRunner();
            again.Read = JsonUtility.FromJson<StoryReadRecord>(JsonUtility.ToJson(runner.Read));
            again.LineRead += read.Add;
            again.Start(scene);
            Assert.IsTrue(again.LineWasRead);
            again.Advance();
            Assert.AreEqual(2, read.Count);
        }

        [Test]
        public void SkipReadStopsAtTheFirstUnreadLine()
        {
            var scene = NewScene("skip");
            var lines = scene.graph.Chain("읽은 줄 하나", "읽은 줄 둘", "처음 보는 줄", "그다음 줄");
            var sfx = scene.graph.Add(new SfxEffect());
            var flash = scene.graph.Add(new FlashEffect { duration = 0.3f, blockInput = false });
            scene.graph.Signal(lines[1], LineNode.EnterPort, sfx);
            scene.graph.Signal(lines[2], LineNode.EnterPort, flash);

            var stage = new FakeStage();
            var runner = NewRunner(stage: stage);
            runner.Read.Add(lines[0].key);
            runner.Read.Add(lines[1].key);
            runner.Start(scene);
            Assert.IsTrue(runner.LineWasRead);

            Assert.IsTrue(runner.SkipRead());
            Assert.AreSame(lines[2], runner.Line);
            Assert.IsFalse(runner.LineWasRead);
            // 안 읽은 줄은 보통으로 시작한다: 글은 처음부터, 그 줄의 연출은 재생된다. 지나온 줄의 한 번짜리 연출은 나지 않는다.
            Assert.AreEqual(ScenePhase.Typing, runner.Phase);
            Assert.AreEqual(0, runner.VisibleCharacters);
            Assert.AreEqual("처음 보는 줄", stage.LineText);
            CollectionAssert.DoesNotContain(stage.Begun, sfx);
            CollectionAssert.Contains(stage.Begun, flash);
            CollectionAssert.DoesNotContain(stage.ShownLines, "읽은 줄 둘");

            // 아직 다 나오지 않은 안 읽은 줄에서는 건너뛰지 않는다.
            Assert.IsFalse(runner.SkipRead());
            Assert.AreSame(lines[2], runner.Line);

            // 다 본 뒤에는 그 줄을 지나 다음 안 읽은 줄에서 멈춘다.
            runner.Advance();
            Assert.IsTrue(runner.SkipRead());
            Assert.AreSame(lines[3], runner.Line);
            Assert.AreEqual(ScenePhase.Typing, runner.Phase);
        }

        [Test]
        public void SkipReadStopsAtAChoiceAndGoesToTheEndWhenEverythingIsRead()
        {
            var scene = NewScene("skip2");
            var graph = scene.graph;
            var entry = graph.Entry();
            var line1 = graph.Line("하나");
            var choice = graph.Add(new ChoiceNode());
            var only = choice.AddOption("간다");
            var line2 = graph.Line("둘");
            graph.Flow(entry, EntryNode.NextPort, line1);
            graph.Flow(line1, LineNode.NextPort, choice);
            graph.Flow(choice, ChoiceNode.OptionPort(only.id), line2);
            graph.Flow(line2, LineNode.NextPort, graph.Result("end"));

            var stage = new FakeStage();
            var runner = NewRunner(stage: stage);
            runner.Read.Add(line1.key);
            runner.Read.Add(line2.key);
            runner.Start(scene);
            Assert.IsTrue(runner.SkipRead());
            Assert.AreEqual(ScenePhase.Choosing, runner.Phase);
            Assert.AreEqual(1, stage.Choices.Count);
            Assert.IsFalse(runner.SkipRead());

            Assert.IsTrue(runner.Choose(0));
            Assert.IsTrue(runner.SkipRead());
            Assert.IsFalse(runner.IsActive);
            Assert.AreEqual("end", runner.LastEnd.Result);
        }

        [Test]
        public void SkipToChoiceStopsAtTheChoiceAndStillAppliesValueChanges()
        {
            var scene = NewScene("skip3");
            var graph = scene.graph;
            var entry = graph.Entry();
            var line1 = graph.Line("하나");
            var gain = graph.Add(new SetValuesNode());
            gain.changes.Add(new AddNumber { value = "gold", amount = 1 });
            var line2 = graph.Line("둘");
            var choice = graph.Add(new ChoiceNode());
            var only = choice.AddOption("간다");
            var sfx = graph.Add(new SfxEffect());
            graph.Flow(entry, EntryNode.NextPort, line1);
            graph.Flow(line1, LineNode.NextPort, gain);
            graph.Flow(gain, SetValuesNode.NextPort, line2);
            graph.Flow(line2, LineNode.NextPort, choice);
            graph.Flow(choice, ChoiceNode.OptionPort(only.id), graph.Result());
            graph.Signal(line2, LineNode.EnterPort, sfx);

            var values = new StoryValueBag();
            var stage = new FakeStage();
            var runner = NewRunner(values, stage);
            runner.Start(scene);
            runner.SkipToChoice();
            Assert.AreEqual(ScenePhase.Choosing, runner.Phase);
            Assert.AreEqual(1, values.GetNumber("gold"));
            Assert.AreEqual(1, stage.Choices.Count);
            Assert.AreEqual("둘", stage.LineText);
            CollectionAssert.DoesNotContain(stage.Begun, sfx);
            // 건너뛴 줄도 지나온 것이라 읽은 것으로 남는다.
            Assert.IsTrue(runner.Read.Contains(line2.key));
        }
    }
}
