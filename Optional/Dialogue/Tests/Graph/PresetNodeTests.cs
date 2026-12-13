using NUnit.Framework;
using UnityEngine;

namespace GBible.Dialogue.Tests
{
    // 연출 프리셋: 등장 · 퇴장 · 모션은 그래프에서 노드 하나지만, 안에서는 트윈 여러 개가 속도(길이 단)에 맞춰 돈다.
    // 어느 시각이든 계산으로 그 순간의 모습을 낸다 — 되감기 · 건너뛰기 · 미리보기가 같은 그림.
    public sealed class PresetNodeTests : StoryGraphFixture
    {
        const float Tiny = 1e-4f;

        // 시작 → 대사 "가"(화자 aria) → 결과. 시작 순간에 nodes를 차례로 잇는다(첫 노드는 시작에, 그다음은 앞 노드의 완료에).
        SceneGraphAsset Staged(params EffectNode[] nodes)
        {
            var scene = NewScene("preset");
            var graph = scene.graph;
            var entry = graph.Entry();
            var line = graph.Line("가", "aria");
            graph.Flow(entry, EntryNode.NextPort, line);
            graph.Flow(line, LineNode.NextPort, graph.Result());
            GraphNode previous = entry;
            var port = EntryNode.StartedPort;
            foreach (var node in nodes)
            {
                graph.Add(node);
                graph.Signal(previous, port, node);
                previous = node;
                port = EffectNode.DonePort;
            }
            return scene;
        }

        [Test]
        public void 속도가_길이를_정한다()
        {
            Assert.AreEqual(0.05f, new EnterPreset { feel = PresetFeel.Short }.Length, Tiny);
            Assert.AreEqual(0.2f, new EnterPreset { feel = PresetFeel.Normal }.Length, Tiny);
            Assert.AreEqual(0.35f, new EnterPreset { feel = PresetFeel.Slow }.Length, Tiny);
            Assert.AreEqual(1.2f, new EnterPreset { feel = PresetFeel.Custom, seconds = 1.2f }.Length, Tiny);
            // Cut은 길이가 없다. 팝은 한 단씩 길고, 이동은 옮김이 페이드의 1.5배.
            Assert.AreEqual(0f, new EnterPreset { way = EnterWay.Cut }.Length, Tiny);
            Assert.AreEqual(0.35f, new EnterPreset { way = EnterWay.Pop }.Length, Tiny);
            Assert.AreEqual(0.3f, new EnterPreset { way = EnterWay.Move }.Length, Tiny);
            // 들썩은 주 트윈 뒤에 붙고, 급브레이크는 같이 시작한다.
            Assert.AreEqual(0.4f, new EnterPreset { extras = EnterExtras.Settle }.Length, Tiny);
            Assert.AreEqual(0.2f, new EnterPreset { feel = PresetFeel.Short, extras = EnterExtras.Rebound }.Length, Tiny);
            Assert.AreEqual(0f, new ExitPreset { way = ExitWay.Cut }.Length, Tiny);
            Assert.AreEqual(0.35f, new MotionPreset().Length, Tiny);
        }

        [Test]
        public void 시간표는_프리셋의_길이로_클립을_놓는다()
        {
            var enter = new EnterPreset { target = "aria", feel = PresetFeel.Slow, duration = 9f };
            var track = TweenTrack.Build(Staged(enter));
            var clip = track.Clips.Find(c => c.Node == enter);
            Assert.AreEqual(0.35f, clip.Duration, Tiny, "시간 칸(duration)이 아니라 속도가 길이를 정한다");
        }

        [Test]
        public void 등장_페이드는_투명도가_일정하게_오른다()
        {
            var enter = new EnterPreset { target = "aria", slot = StageSlot.Left, expression = "smile" };
            var track = TweenTrack.Build(Staged(enter));

            var half = track.Evaluate(0.1f);
            var actor = half.State.Actor("aria");
            Assert.NotNull(actor, "등장이 인물을 무대에 세운다");
            Assert.AreEqual(0.5f, actor.alpha, Tiny);
            Assert.AreEqual(0.2f, actor.x, Tiny);
            Assert.AreEqual("smile", actor.expression);
            Assert.AreEqual(1, half.Moving.Count);
            Assert.Null(half.Moving[0].Before.Actor("aria"));
            Assert.AreEqual(1f, half.Moving[0].After.Actor("aria").alpha, Tiny);

            Assert.AreEqual(1f, track.Evaluate(0.2f).State.Actor("aria").alpha, Tiny);
            Assert.AreEqual(0, track.Evaluate(0.2f).Moving.Count);
        }

        [Test]
        public void 등장_Cut은_그_순간_켜진다()
        {
            var track = TweenTrack.Build(Staged(new EnterPreset { target = "aria", way = EnterWay.Cut }));
            Assert.AreEqual(1f, track.Evaluate(0f).State.Actor("aria").alpha, Tiny);
        }

        [Test]
        public void 등장_팝은_넘쳤다_돌아온다()
        {
            // 보통 = 0.35초: 0 → 1.1배(0.17 : 0.13의 앞 구간) → 1배.
            var track = TweenTrack.Build(Staged(new EnterPreset { target = "aria", way = EnterWay.Pop }));
            var peak = 0.35f * 0.17f / 0.3f;
            Assert.AreEqual(0.55f, track.Evaluate(peak * 0.5f).State.Actor("aria").scale, 1e-3f);
            Assert.AreEqual(1.1f, track.Evaluate(peak).State.Actor("aria").scale, 1e-3f);
            Assert.AreEqual(1f, track.Evaluate(peak).State.Actor("aria").alpha, Tiny, "팝은 투명도를 건드리지 않는다");
            Assert.AreEqual(1f, track.Evaluate(0.35f).State.Actor("aria").scale, Tiny);
        }

        [Test]
        public void 등장_이동은_고른_쪽에서_제자리로_온다()
        {
            var track = TweenTrack.Build(Staged(new EnterPreset { target = "aria", way = EnterWay.Move, from = StageSide.Down }));
            var start = track.Evaluate(0f).State.Actor("aria");
            Assert.AreEqual(-PresetUnits.MoveIn, start.y, Tiny, "아래에서 — 제자리보다 아래에서 시작한다");
            Assert.AreEqual(0f, start.alpha, Tiny);
            // 페이드 0.2초가 끝나도 옮김(0.3초)은 아직 돈다.
            var late = track.Evaluate(0.2f).State.Actor("aria");
            Assert.AreEqual(1f, late.alpha, Tiny);
            Assert.Less(late.y, 0f);
            Assert.AreEqual(0f, track.Evaluate(0.3f).State.Actor("aria").y, Tiny);
        }

        [Test]
        public void 부가_효과는_주_트윈에_맞춰_돈다()
        {
            // 부착: 1.5배에서 1배로(천천히 시작), 주 트윈과 같은 길이.
            var large = TweenTrack.Build(Staged(new EnterPreset { target = "aria", extras = EnterExtras.FromLarge }));
            Assert.AreEqual(1.5f, large.Evaluate(0f).State.Actor("aria").scale, Tiny);
            Assert.AreEqual(1.5f - 0.5f * 0.25f, large.Evaluate(0.1f).State.Actor("aria").scale, 1e-3f);
            Assert.AreEqual(1f, large.Evaluate(0.2f).State.Actor("aria").scale, Tiny);

            // 들썩: 주 트윈 동안 1.07배 · 위에 있다가, 끝난 뒤 0.2초 동안 가라앉는다.
            var settle = TweenTrack.Build(Staged(new EnterPreset { target = "aria", extras = EnterExtras.Settle }));
            var raised = settle.Evaluate(0.2f).State.Actor("aria");
            Assert.AreEqual(PresetUnits.BumpScale, raised.scale, Tiny);
            Assert.AreEqual(PresetUnits.BumpRise, raised.y, Tiny);
            Assert.AreEqual(1f, raised.alpha, Tiny);
            var settled = settle.Evaluate(0.4f).State.Actor("aria");
            Assert.AreEqual(1f, settled.scale, Tiny);
            Assert.AreEqual(0f, settled.y, Tiny);

            // 급브레이크: 들어오는 쪽으로 물러난 데서 시작해 제자리를 지나쳤다 돌아온다.
            var rebound = TweenTrack.Build(Staged(new EnterPreset { target = "aria", feel = PresetFeel.Short, from = StageSide.Down, extras = EnterExtras.Rebound }));
            Assert.AreEqual(-PresetUnits.ReboundFrom, rebound.Evaluate(0f).State.Actor("aria").y, Tiny);
            Assert.AreEqual(PresetUnits.ReboundPast, rebound.Evaluate(0.2f * PresetUnits.ReboundFirst).State.Actor("aria").y, Tiny);
            Assert.AreEqual(0f, rebound.Evaluate(0.2f).State.Actor("aria").y, Tiny);
        }

        [Test]
        public void 뒤_딤은_주_트윈과_같은_길이로_걸리고_퇴장이_푼다()
        {
            var enter = new EnterPreset { target = "eyes", what = EnterWhat.Cut, extras = EnterExtras.BackDim, dimDepth = 0.5f, dimRange = BackDimRange.Behind };
            var exit = new ExitPreset { target = "eyes", extras = ExitExtras.ReleaseDim };
            var track = TweenTrack.Build(Staged(enter, exit));

            Assert.AreEqual(0.25f, StageBackDim.DepthOf(track.Evaluate(0.1f).State), Tiny);
            Assert.IsTrue(StageBackDim.Read(track.Evaluate(0.2f).State, out var target, out var range, out var depth));
            Assert.AreEqual("eyes", target);
            Assert.AreEqual(BackDimRange.Behind, range);
            Assert.AreEqual(0.5f, depth, Tiny);

            // 퇴장(0.2 ~ 0.4초): 컷이 사라지는 동안 딤도 같이 풀리고, 끝나면 둘 다 없다.
            var leaving = track.Evaluate(0.3f).State;
            Assert.AreEqual(0.5f, leaving.Frame("eyes").alpha, Tiny);
            Assert.AreEqual(0.25f, StageBackDim.DepthOf(leaving), Tiny);
            var gone = track.Evaluate(0.4f).State;
            Assert.Null(gone.Frame("eyes"));
            Assert.Null(gone.Custom(StageBackDim.Key));
        }

        [Test]
        public void 등장은_컷과_소품도_놓는다()
        {
            var cut = new EnterPreset { target = "card", what = EnterWhat.Cut, way = EnterWay.Cut, x = 0.3f, y = 0.6f, size = 0.4f };
            var second = new EnterPreset { target = "top", what = EnterWhat.Cut, way = EnterWay.Cut };
            var prop = new EnterPreset { target = "letter", what = EnterWhat.Prop, way = EnterWay.Cut, size = 0.2f };
            var state = TweenTrack.Build(Staged(cut, second, prop)).Evaluate(0f).State;

            var frame = state.Frame("card");
            Assert.NotNull(frame);
            Assert.AreEqual(0.3f, frame.x, Tiny);
            Assert.AreEqual(0.6f, frame.y, Tiny);
            Assert.AreEqual(0.4f, frame.size, Tiny);
            Assert.Greater(state.Frame("top").order, frame.order, "나중에 뜬 컷이 위에 선다");
            Assert.AreEqual(0.2f, state.Prop("letter").size, Tiny);
        }

        [Test]
        public void 놓인_것에는_움직임만_준다()
        {
            var show = new EnterPreset { target = "letter", what = EnterWhat.Prop, way = EnterWay.Cut, size = 0.3f };
            var enter = new EnterPreset { target = "letter", what = EnterWhat.Placed, size = 0.9f };
            var track = TweenTrack.Build(Staged(show, enter));
            var prop = track.Evaluate(0.1f).State.Prop("letter");
            Assert.AreEqual(0.5f, prop.alpha, Tiny);
            Assert.AreEqual(0.3f, prop.size, Tiny, "놓인 것의 자리 · 크기는 건드리지 않는다");
        }

        [Test]
        public void 크로스는_앞의_것을_걷으며_새것을_올린다()
        {
            // 인물: 표정만 바꾸고, 겹쳐 바꾸는 것은 무대가 Moving의 앞 · 뒤 모습과 섞인 정도로 한다.
            var first = new EnterPreset { target = "aria", way = EnterWay.Cut, expression = "calm" };
            var cross = new EnterPreset { target = "aria", way = EnterWay.Cross, expression = "angry", slot = StageSlot.Right };
            var track = TweenTrack.Build(Staged(first, cross));
            var frame = track.Evaluate(0.05f);
            Assert.AreEqual(1f, frame.State.Actor("aria").alpha, Tiny, "이미 서 있는 인물은 투명해지지 않는다");
            Assert.AreEqual("angry", frame.State.Actor("aria").expression);
            Assert.AreEqual(0.5f, frame.State.Actor("aria").x, Tiny, "크로스는 자리를 옮기지 않는다");
            Assert.AreEqual("calm", frame.Moving[0].Before.Actor("aria").expression);
            Assert.AreEqual(0.25f, frame.Moving[0].Eased, Tiny);

            // 대상이 무대에 없으면 페이드로 들어온다.
            var alone = TweenTrack.Build(Staged(new EnterPreset { target = "aria", way = EnterWay.Cross }));
            Assert.AreEqual(0.5f, alone.Evaluate(0.1f).State.Actor("aria").alpha, Tiny);
        }

        [Test]
        public void 퇴장은_방식대로_사라지고_끝나면_무대에서_빠진다()
        {
            var fade = TweenTrack.Build(Staged(new EnterPreset { target = "aria", way = EnterWay.Cut }, new ExitPreset { target = "aria" }));
            Assert.AreEqual(0.5f, fade.Evaluate(0.1f).State.Actor("aria").alpha, Tiny);
            Assert.Null(fade.Evaluate(0.2f).State.Actor("aria"));

            var fold = TweenTrack.Build(Staged(new EnterPreset { target = "aria", way = EnterWay.Cut }, new ExitPreset { target = "aria", way = ExitWay.Fold }));
            Assert.AreEqual(0.5f, fold.Evaluate(0.1f).State.Actor("aria").scale, Tiny);

            // 이동: 천천히 시작해 고른 쪽 화면 밖으로.
            var move = TweenTrack.Build(Staged(new EnterPreset { target = "aria", way = EnterWay.Cut }, new ExitPreset { target = "aria", way = ExitWay.Move, to = StageSide.Right }));
            Assert.AreEqual(0.5f + (PresetUnits.OffRight - 0.5f) * 0.25f, move.Evaluate(0.1f).State.Actor("aria").x, 1e-3f);

            var dark = TweenTrack.Build(Staged(new EnterPreset { target = "aria", way = EnterWay.Cut }, new ExitPreset { target = "aria", way = ExitWay.Silhouette }));
            Assert.AreEqual(0.5f, dark.Evaluate(0.1f).State.Actor("aria").tint.r, Tiny);
            Assert.AreEqual(1f, dark.Evaluate(0.1f).State.Actor("aria").alpha, Tiny);

            var cut = TweenTrack.Build(Staged(new EnterPreset { target = "aria", way = EnterWay.Cut }, new ExitPreset { target = "aria", way = ExitWay.Cut }));
            Assert.Null(cut.Evaluate(0f).State.Actor("aria"));
        }

        [Test]
        public void 모션은_한_번_하고_제_값으로_돌아오거나_끝_모습을_남긴다()
        {
            EnterPreset Stand() => new EnterPreset { target = "aria", way = EnterWay.Cut };

            // 이동(느리게 0.35초, 천천히 시작 · 끝).
            var shift = TweenTrack.Build(Staged(Stand(), new MotionPreset { target = "aria", slot = StageSlot.Right }));
            Assert.AreEqual(0.65f, shift.Evaluate(0.175f).State.Actor("aria").x, 1e-3f);
            Assert.AreEqual(0.8f, shift.Evaluate(0.35f).State.Actor("aria").x, Tiny);

            var by = TweenTrack.Build(Staged(Stand(), new MotionPreset { target = "aria", shiftTo = ShiftTo.By, shiftX = 0.1f, shiftY = -0.2f }));
            Assert.AreEqual(0.6f, by.Evaluate(0.35f).State.Actor("aria").x, Tiny);
            Assert.AreEqual(-0.2f, by.Evaluate(0.35f).State.Actor("aria").y, Tiny);

            // 들썩 · 흔들림은 끝나면 제 값이다.
            var bump = TweenTrack.Build(Staged(Stand(), new MotionPreset { target = "aria", kind = MotionKind.Bump, feel = PresetFeel.Normal }));
            Assert.AreEqual(PresetUnits.BumpScale, bump.Evaluate(0f).State.Actor("aria").scale, Tiny);
            Assert.AreEqual(1f, bump.Evaluate(0.2f).State.Actor("aria").scale, Tiny);
            var shake = TweenTrack.Build(Staged(Stand(), new MotionPreset { target = "aria", kind = MotionKind.Shake, feel = PresetFeel.Normal }));
            Assert.AreNotEqual(0f, shake.Evaluate(0.05f).State.Actor("aria").y);
            Assert.AreEqual(shake.Evaluate(0.05f).State.Actor("aria").y, shake.Evaluate(0.05f).State.Actor("aria").y, 0f, "같은 시각이면 같은 자리");
            Assert.AreEqual(0.5f, shake.Evaluate(0.2f).State.Actor("aria").x, Tiny);
            Assert.AreEqual(0f, shake.Evaluate(0.2f).State.Actor("aria").y, Tiny);

            // 다가옴 · 실루엣은 끝 모습이 남는다.
            var near = TweenTrack.Build(Staged(Stand(), new MotionPreset { target = "aria", kind = MotionKind.Approach, feel = PresetFeel.Custom, seconds = 1f }));
            Assert.AreEqual(1.05f, near.Evaluate(0.5f).State.Actor("aria").scale, Tiny);
            Assert.AreEqual(-1f, near.Evaluate(0.5f).State.Actor("aria").rotation, Tiny);
            Assert.AreEqual(1.1f, near.Evaluate(5f).State.Actor("aria").scale, Tiny);
            var dark = TweenTrack.Build(Staged(Stand(), new MotionPreset { target = "aria", kind = MotionKind.Silhouette, feel = PresetFeel.Normal }));
            Assert.AreEqual(0f, dark.Evaluate(0.2f).State.Actor("aria").tint.r, Tiny);

            // 강조: 그 순간 이 인물만 밝다.
            var other = new EnterPreset { target = "bell", way = EnterWay.Cut };
            var light = TweenTrack.Build(Staged(Stand(), other, new MotionPreset { target = "aria", kind = MotionKind.Highlight })).Evaluate(0f).State;
            Assert.IsTrue(light.Actor("aria").highlighted);
            Assert.IsFalse(light.Actor("bell").highlighted);
        }

        [Test]
        public void 되풀이_모션은_풀_때까지_돌고_유지되는_모습은_건드리지_않는다()
        {
            var stand = new EnterPreset { target = "aria", way = EnterWay.Cut };
            var bob = new MotionPreset { target = "aria", kind = MotionKind.Float, feel = PresetFeel.Normal, floatAmount = 0.02f, floatPeriod = 1f };
            var track = TweenTrack.Build(Staged(stand, bob));

            // 0.2초에 세기가 다 찼다. 주기 1초 — 시작한 뒤 0.25초에 맨 위, 0.75초에 맨 아래.
            Assert.AreEqual(0.02f, track.Evaluate(0.25f).State.Actor("aria").y, 1e-3f);
            Assert.AreEqual(-0.02f, track.Evaluate(0.75f).State.Actor("aria").y, 1e-3f);
            Assert.AreEqual(0.02f, StageLoops.AmountOf(track.Evaluate(0.75f).State, LoopKind.Float, "aria"), Tiny);

            // 유지되는 모습(저장 · 이어 하기)에는 '돌고 있다'만 남고 자리는 그대로다.
            var logical = new StageState();
            foreach (var segment in track.Segments) TweenTrack.ApplyStarted(logical, segment, 0.75f);
            Assert.AreEqual(0f, logical.Actor("aria").y, Tiny);
            Assert.AreEqual(0.02f, StageLoops.AmountOf(logical, LoopKind.Float, "aria"), Tiny);
        }

        [Test]
        public void 모션_풀기와_퇴장이_되풀이를_푼다()
        {
            var stand = new EnterPreset { target = "aria", way = EnterWay.Cut };
            var shiver = new MotionPreset { target = "aria", kind = MotionKind.Tremble, feel = PresetFeel.Short };
            var release = new MotionRelease { target = "aria", pick = LoopPick.Tremble };
            var track = TweenTrack.Build(Staged(stand, shiver, release));
            // 떨림 0 ~ 0.05초에 차오르고, 풀기 0.05 ~ 0.25초에 잦아든 뒤 사라진다.
            Assert.AreEqual(shiver.trembleAmount * 0.5f, StageLoops.AmountOf(track.Evaluate(0.15f).State, LoopKind.Tremble, "aria"), Tiny);
            Assert.Null(track.Evaluate(0.25f).State.Custom(StageLoops.Key(LoopKind.Tremble, "aria")));
            Assert.AreEqual(0.5f, track.Evaluate(0.25f).State.Actor("aria").x, Tiny);

            var flow = new MotionPreset { target = "pan/sky", kind = MotionKind.Flow, feel = PresetFeel.Short, flowSide = StageSide.Left, flowSpeed = 0.1f };
            var frame = new EnterPreset { target = "pan", what = EnterWhat.Cut, way = EnterWay.Cut };
            var sky = new EnterPreset { target = "pan/sky", what = EnterWhat.Cut, way = EnterWay.Cut, size = 1f };
            var exit = new ExitPreset { target = "pan", way = ExitWay.Cut };
            var panned = TweenTrack.Build(Staged(frame, sky, flow));
            // 흐름: 시작한 뒤 1초에 0.1만큼 왼쪽(컷 안 일러는 프레임 안 비율 그대로).
            Assert.AreEqual(0.5f - 0.1f, panned.Evaluate(1f).State.CutContent("pan/sky").x, 1e-3f);
            var left = TweenTrack.Build(Staged(frame, sky, flow, exit)).Evaluate(1f).State;
            Assert.Null(left.Frame("pan"));
            Assert.AreEqual(0, StageLoops.KeysOf(left, "pan").Count, "프레임이 퇴장하면 그 안의 일러에 걸린 되풀이도 풀린다");
        }

        [Test]
        public void 되풀이는_플레이어를_기다리는_동안에도_돈다()
        {
            // 대사가 뜰 때 둥실을 건다 — 글이 다 나온 뒤 클릭을 기다리는 동안 시간표의 시각은 서 있지만 모션은 계속 돈다.
            var scene = NewScene("idle");
            var graph = scene.graph;
            var entry = graph.Entry();
            var line = graph.Line("가", "aria");
            graph.Flow(entry, EntryNode.NextPort, line);
            graph.Flow(line, LineNode.NextPort, graph.Result());
            var stand = graph.Add(new EnterPreset { target = "aria", way = EnterWay.Cut });
            var bob = graph.Add(new MotionPreset { target = "aria", kind = MotionKind.Float, feel = PresetFeel.Short, floatAmount = 0.02f, floatPeriod = 1f });
            graph.Signal(entry, EntryNode.StartedPort, stand);
            graph.Signal(line, LineNode.EnterPort, bob);

            var stage = new FakeStage();
            var runner = NewRunner(stage: stage);
            runner.Start(scene);
            Run(runner, 2f);
            var waited = runner.TrackTime;
            var first = stage.LastFrame.State.Actor("aria").y;
            Run(runner, 0.25f);
            Assert.AreEqual(waited, runner.TrackTime, Tiny, "기다리는 동안 시간표의 시각은 서 있다");
            Assert.AreNotEqual(first, stage.LastFrame.State.Actor("aria").y, "그래도 둥실은 계속 돈다");
            Assert.AreEqual(0f, runner.State.Actor("aria").y, Tiny, "유지되는 모습은 그대로다");
        }

        [Test]
        public void 프리셋은_연출_묶음_안에서_묶음의_대상을_따른다()
        {
            var preset = NewPreset("커스텀");
            var start = preset.graph.Add(new PresetEntryNode());
            var inner = preset.graph.Add(new EnterPreset { way = EnterWay.Cut });
            preset.graph.Signal(start, PresetEntryNode.StartPort, inner);
            var state = TweenTrack.Build(Staged(new PresetEffect { preset = preset, target = "bell" })).Evaluate(0f).State;
            Assert.NotNull(state.Actor("bell"));
        }

        [Test]
        public void 쓰는_칸만_띄운다()
        {
            var enter = new EnterPreset();
            Assert.IsFalse(enter.ShowsField(nameof(EffectNode.duration)), "시간 · 곡선은 속도가 정한다");
            Assert.IsFalse(enter.ShowsField(nameof(EffectNode.ease)));
            Assert.IsTrue(enter.ShowsField(nameof(EffectNode.delay)));
            Assert.IsFalse(enter.ShowsField(nameof(EnterPreset.from)));
            Assert.IsFalse(enter.ShowsField(nameof(EnterPreset.seconds)));
            Assert.IsFalse(enter.ShowsField(nameof(EnterPreset.dimDepth)));
            Assert.IsTrue(enter.ShowsField(nameof(EnterPreset.expression)));
            Assert.IsFalse(enter.ShowsField(nameof(EnterPreset.picture)));

            enter.way = EnterWay.Move;
            enter.feel = PresetFeel.Custom;
            enter.extras = EnterExtras.BackDim | EnterExtras.Settle;
            enter.what = EnterWhat.Cut;
            Assert.IsTrue(enter.ShowsField(nameof(EnterPreset.from)));
            Assert.IsTrue(enter.ShowsField(nameof(EnterPreset.seconds)));
            Assert.IsTrue(enter.ShowsField(nameof(EnterPreset.dimDepth)));
            Assert.IsFalse(enter.ShowsField(nameof(EnterPreset.expression)));
            Assert.IsTrue(enter.ShowsField(nameof(EnterPreset.picture)));

            // Cut은 길이가 없어 속도 칸도 없다 — 들썩이 붙으면 그 길이를 정하러 다시 뜬다.
            var cut = new EnterPreset { way = EnterWay.Cut };
            Assert.IsFalse(cut.ShowsField(nameof(EnterPreset.feel)));
            cut.extras = EnterExtras.Settle;
            Assert.IsTrue(cut.ShowsField(nameof(EnterPreset.feel)));

            var motion = new MotionPreset { kind = MotionKind.Float };
            Assert.IsTrue(motion.ShowsField(nameof(MotionPreset.floatPeriod)));
            Assert.IsFalse(motion.ShowsField(nameof(MotionPreset.tremblePeriod)));
            Assert.IsFalse(motion.ShowsField(nameof(MotionPreset.slot)));
        }

        [Test]
        public void 딸린_칸은_부모_칸을_안다()
        {
            var enter = new EnterPreset();
            Assert.IsNull(enter.ParentOf(nameof(EnterPreset.way)));
            Assert.IsNull(enter.ParentOf(nameof(EnterPreset.feel)));
            Assert.IsNull(enter.ParentOf(nameof(EffectNode.delay)));
            Assert.AreEqual(nameof(EnterPreset.feel), enter.ParentOf(nameof(EnterPreset.seconds)));
            Assert.AreEqual(nameof(EnterPreset.extras), enter.ParentOf(nameof(EnterPreset.dimDepth)));
            Assert.AreEqual(nameof(EnterPreset.what), enter.ParentOf(nameof(EnterPreset.expression)));
            // 어디서: 이동이면 방식에, 급브레이크 때문에 뜬 것이면 부가 효과에 딸린다.
            Assert.AreEqual(nameof(EnterPreset.extras), enter.ParentOf(nameof(EnterPreset.from)));
            enter.way = EnterWay.Move;
            Assert.AreEqual(nameof(EnterPreset.way), enter.ParentOf(nameof(EnterPreset.from)));

            Assert.AreEqual(nameof(ExitPreset.way), new ExitPreset().ParentOf(nameof(ExitPreset.to)));
            var motion = new MotionPreset();
            Assert.AreEqual(nameof(MotionPreset.kind), motion.ParentOf(nameof(MotionPreset.shiftTo)));
            Assert.AreEqual(nameof(MotionPreset.shiftTo), motion.ParentOf(nameof(MotionPreset.slot)));
            Assert.AreEqual(nameof(MotionPreset.kind), motion.ParentOf(nameof(MotionPreset.floatPeriod)));
            Assert.AreEqual(nameof(MotionPreset.feel), motion.ParentOf(nameof(MotionPreset.seconds)));
            Assert.AreEqual(nameof(MotionRelease.feel), new MotionRelease().ParentOf(nameof(MotionRelease.seconds)));
        }

        [Test]
        public void 되풀이를_푸는_노드가_없으면_검사가_오류로_잡는다()
        {
            var bob = new MotionPreset { target = "aria", kind = MotionKind.Float };
            var scene = Staged(new EnterPreset { target = "aria", way = EnterWay.Cut }, bob);
            var issue = StoryChecks.CheckScene(scene).Find(i => i.Kind == StoryIssueKind.LoopWithoutRelease);
            Assert.NotNull(issue);
            Assert.AreEqual(StoryIssueSeverity.Error, issue.Severity);
            Assert.AreEqual(bob.guid, issue.Node);

            // 다른 대상의 퇴장 · 다른 모션을 고른 풀기는 푸는 것이 아니다.
            scene.graph.Signal(bob, EffectNode.DonePort, scene.graph.Add(new ExitPreset { target = "bell" }));
            scene.graph.Signal(bob, EffectNode.StartedPort, scene.graph.Add(new MotionRelease { target = "aria", pick = LoopPick.Tremble }));
            Assert.IsTrue(StoryChecks.CheckScene(scene).Exists(i => i.Kind == StoryIssueKind.LoopWithoutRelease));

            var release = scene.graph.Add(new MotionRelease { target = "aria" });
            scene.graph.Signal(bob, EffectNode.DonePort, release);
            Assert.IsFalse(StoryChecks.CheckScene(scene).Exists(i => i.Kind == StoryIssueKind.LoopWithoutRelease));

            // 한 번 하는 모션은 풀 것이 없다.
            var once = Staged(new EnterPreset { target = "aria", way = EnterWay.Cut }, new MotionPreset { target = "aria", kind = MotionKind.Bump });
            Assert.IsFalse(StoryChecks.CheckScene(once).Exists(i => i.Kind == StoryIssueKind.LoopWithoutRelease));
        }
    }
}
