using NUnit.Framework;
using UnityEngine;

namespace GBible.Dialogue.Tests
{
    // 트윈 트랙: 트리거와 트윈의 연속을 시간으로 펴고, 어느 시점이든 계산으로 그 순간의 모습을 낸다.
    public sealed class TweenTrackTests : StoryGraphFixture
    {
        const float Tiny = 1e-4f;

        sealed class Staged
        {
            public SceneGraphAsset Scene;
            public EntryNode Entry;
            public LineNode First;
            public LineNode Second;
            public EnterPreset Enter;
            public MoveTween Move;
            public ScaleTween Scale;
            public TweenEventNode Send;
            public TweenListenNode Listen;
            public FadeTween Fade;
        }

        // 시작 → [등장 0.4초] → 대사 1(뜰 때: 0.5초 뒤 위치 1초 → 크기 0.5초 → 이벤트 '끝' ⇢ 받기 → 투명도 1초) → 대사 2 → 결과.
        // 글은 30자/초 — "가나다"는 0.1초.
        Staged Build()
        {
            var s = new Staged { Scene = NewScene("tween") };
            var graph = s.Scene.graph;
            s.Entry = graph.Entry();
            s.First = graph.Line("가나다", "aria");
            s.Second = graph.Line("라마바");
            graph.Flow(s.Entry, EntryNode.NextPort, s.First);
            graph.Flow(s.First, LineNode.NextPort, s.Second);
            graph.Flow(s.Second, LineNode.NextPort, graph.Result());

            s.Enter = graph.Add(new EnterPreset { target = "aria", slot = StageSlot.Left, feel = PresetFeel.Custom, seconds = 0.4f, blockInput = true });
            s.Move = graph.Add(new MoveTween { target = "aria", x = 0.8f, delay = 0.5f, duration = 1f, ease = Ease.Linear });
            s.Scale = graph.Add(new ScaleTween { target = "aria", scale = 2f, duration = 0.5f, ease = Ease.Linear });
            s.Send = graph.Add(new TweenEventNode { eventName = "끝" });
            s.Listen = graph.Add(new TweenListenNode { eventName = "끝" });
            s.Fade = graph.Add(new FadeTween { alpha = 0.5f, duration = 1f, ease = Ease.Linear });
            graph.Signal(s.Entry, EntryNode.StartedPort, s.Enter);
            graph.Signal(s.First, LineNode.EnterPort, s.Move);
            graph.Signal(s.Move, EffectNode.DonePort, s.Scale);
            graph.Signal(s.Scale, EffectNode.DonePort, s.Send, TweenEventNode.FirePort);
            graph.Signal(s.Listen, TweenListenNode.HeardPort, s.Fade);
            return s;
        }

        static TweenClip Clip(TweenTrack track, GraphNode node)
        {
            foreach (var clip in track.ClipsOf(node)) return clip;
            Assert.Fail("트랙에 없는 노드: " + node.Summary);
            return null;
        }

        [Test]
        public void 트리거마다_토막이_서고_트윈은_신호와_지연으로_시각이_정해진다()
        {
            var s = Build();
            var track = TweenTrack.Build(s.Scene);

            // 시작 · 대사 1(뜰 때 · 넘긴 뒤) · 대사 2(뜰 때 · 넘긴 뒤).
            Assert.AreEqual(5, track.Segments.Count);
            Assert.AreSame(s.Entry, track.Segments[0].Trigger);
            Assert.AreEqual(0.4f, track.Segments[0].Length, Tiny);
            Assert.IsFalse(track.Segments[0].Waits);

            var shown = track.Segments[1];
            Assert.AreSame(s.First, shown.Trigger);
            Assert.AreEqual(LineNode.EnterPort, shown.Port);
            Assert.AreEqual(0.4f, shown.Start, Tiny);
            Assert.IsTrue(shown.Waits, "대사는 플레이어를 기다린다(바리게이트)");

            // 위치: 0.4에 신호 → 0.5초 지연 → 0.9 ~ 1.9. 크기: 완료에 이어 1.9 ~ 2.4. 이벤트: 2.4. 받기 → 투명도 2.4 ~ 3.4.
            var move = Clip(track, s.Move);
            Assert.AreEqual(0.4f, move.Signaled, Tiny);
            Assert.AreEqual(0.9f, move.Start, Tiny);
            Assert.AreEqual(1.9f, move.End, Tiny);
            var scale = Clip(track, s.Scale);
            Assert.AreEqual(1.9f, scale.Start, Tiny);
            Assert.AreEqual(2.4f, scale.End, Tiny);
            Assert.AreEqual(2.4f, Clip(track, s.Send).Start, Tiny);
            Assert.AreEqual(2.4f, Clip(track, s.Listen).Start, Tiny, "떨어져 있는 '이벤트 받기'가 같은 순간 시작한다");
            var fade = Clip(track, s.Fade);
            Assert.AreEqual(2.4f, fade.Start, Tiny);
            Assert.AreEqual(3.4f, fade.End, Tiny);

            // 토막은 그 안의 트윈이 모두 끝나야 끝난다. 다음 토막은 거기서 시작한다.
            Assert.AreEqual(3.4f, shown.End, Tiny);
            Assert.AreEqual(3.4f, track.Segments[2].Start, Tiny);
            Assert.AreEqual(3.4f, track.Segments[3].Start, Tiny);
            // 대사 2는 트윈이 없어도 글이 다 나올 때까지(0.1초) 머문다.
            Assert.AreEqual(3.5f, track.Length, Tiny);

            Assert.AreEqual(TweenPhase.Before, move.PhaseAt(0.2f));
            Assert.AreEqual(TweenPhase.Delay, move.PhaseAt(0.6f));
            Assert.AreEqual(TweenPhase.Running, move.PhaseAt(1.4f));
            Assert.AreEqual(0.5f, move.ProgressAt(1.4f), Tiny);
            Assert.AreEqual(TweenPhase.Done, move.PhaseAt(2f));
        }

        [Test]
        public void 어느_시점이든_그_순간의_모습이_계산으로_나온다()
        {
            var s = Build();
            var track = TweenTrack.Build(s.Scene);

            // 등장하는 중(0.2초 = 절반): 투명도가 올라오는 중이다.
            var entering = track.Evaluate(0.2f).State.Actor("aria");
            Assert.IsNotNull(entering);
            Assert.AreEqual(0.5f, entering.alpha, Tiny);

            // 위치 트윈의 절반(1.4초): 왼쪽(0.2)과 0.8의 가운데.
            var half = track.Evaluate(1.4f).State.Actor("aria");
            Assert.AreEqual(0.5f, half.x, Tiny);
            Assert.AreEqual(1f, half.scale, Tiny);

            // 크기 트윈의 절반(2.15초): 자리는 다 갔고 크기는 1.5배.
            var grown = track.Evaluate(2.15f).State.Actor("aria");
            Assert.AreEqual(0.8f, grown.x, Tiny);
            Assert.AreEqual(1.5f, grown.scale, Tiny);

            // 투명도 트윈의 절반(2.9초): 대상을 비웠으므로 지금 화자(aria)에 걸린다.
            var fading = track.Evaluate(2.9f).State.Actor("aria");
            Assert.AreEqual(0.75f, fading.alpha, Tiny);
            Assert.AreEqual(2f, fading.scale, Tiny);
            Assert.AreEqual("aria", track.Evaluate(2.9f).State.speaker);

            // 끝: 모두 끝 모습.
            var end = track.Evaluate(track.Length).State.Actor("aria");
            Assert.AreEqual(0.8f, end.x, Tiny);
            Assert.AreEqual(2f, end.scale, Tiny);
            Assert.AreEqual(0.5f, end.alpha, Tiny);
            // 대사 2는 해설이다 — 화자가 비워진다.
            Assert.AreEqual("", track.Evaluate(track.Length).State.speaker);
        }

        [Test]
        public void 되감아도_건너뛰어도_같은_시각이면_같은_모습이다()
        {
            var s = Build();
            var track = TweenTrack.Build(s.Scene);
            var fresh = track.Evaluate(1.4f).State.Actor("aria");

            // 끝까지 갔다가 거꾸로 돌아온다.
            var playback = new TweenPlayback(track);
            playback.Seek(3f);
            playback.Speed = -1f;
            playback.Play();
            for (var i = 0; i < 16; i++) playback.Tick(0.1f);
            Assert.AreEqual(1.4f, playback.Time, 1e-3f);
            var rewound = track.Evaluate(playback.Time).State.Actor("aria");
            Assert.AreEqual(fresh.x, rewound.x, 1e-3f);
            Assert.AreEqual(fresh.scale, rewound.scale, 1e-3f);
            Assert.AreEqual(fresh.alpha, rewound.alpha, 1e-3f);

            // 앞뒤로 아무 데나 갔다 와도 같다.
            track.Evaluate(3.3f);
            track.Evaluate(0.1f);
            var again = track.Evaluate(1.4f).State.Actor("aria");
            Assert.AreEqual(fresh.x, again.x, Tiny);
            Assert.AreEqual(fresh.alpha, again.alpha, Tiny);
        }

        [Test]
        public void 같은_속성에_겹치면_늦게_시작한_트윈이_이긴다()
        {
            var scene = NewScene("overlap");
            var graph = scene.graph;
            var entry = graph.Entry();
            var line = graph.Line("가", "aria");
            graph.Flow(entry, EntryNode.NextPort, line);
            graph.Flow(line, LineNode.NextPort, graph.Result());
            var enter = graph.Add(new EnterPreset { target = "aria", slot = StageSlot.Left, way = EnterWay.Cut });
            var slow = graph.Add(new MoveTween { target = "aria", x = 1f, duration = 2f, ease = Ease.Linear });
            var late = graph.Add(new MoveTween { target = "aria", x = 0f, delay = 1f, duration = 0.5f, ease = Ease.Linear });
            // 겹치지 않는 속성은 서로 건드리지 않는다.
            var turn = graph.Add(new RotateTween { target = "aria", degrees = 90f, duration = 2f, ease = Ease.Linear });
            graph.Signal(entry, EntryNode.StartedPort, enter);
            graph.Signal(line, LineNode.EnterPort, slow);
            graph.Signal(line, LineNode.EnterPort, late);
            graph.Signal(line, LineNode.EnterPort, turn);
            var track = TweenTrack.Build(scene);

            // 0.5초: 느린 것만 진행 중 — 0.2 → 1의 1/4.
            Assert.AreEqual(0.4f, track.Evaluate(0.5f).State.Actor("aria").x, Tiny);
            // 1.25초: 늦은 것이 그 순간의 자리(0.7)에서 0으로 절반.
            Assert.AreEqual(0.35f, track.Evaluate(1.25f).State.Actor("aria").x, Tiny);
            // 늦은 것이 끝난 뒤(1.75초 · 끝): 느린 것이 아직 돌거나 끝났어도 자리는 늦은 것의 끝 값이다.
            Assert.AreEqual(0f, track.Evaluate(1.75f).State.Actor("aria").x, Tiny);
            Assert.AreEqual(0f, track.Evaluate(track.Length).State.Actor("aria").x, Tiny);
            // 회전은 제 시간대로 간다.
            Assert.AreEqual(45f, track.Evaluate(1f).State.Actor("aria").rotation, 1e-3f);
            Assert.AreEqual(90f, track.Evaluate(track.Length).State.Actor("aria").rotation, 1e-3f);
        }

        [Test]
        public void 스프라이트_바꾸기는_그_순간_바뀌고_지연을_따른다()
        {
            var scene = NewScene("swap");
            var graph = scene.graph;
            var entry = graph.Entry();
            var line = graph.Line("가", "aria");
            graph.Flow(entry, EntryNode.NextPort, line);
            graph.Flow(line, LineNode.NextPort, graph.Result());
            var enter = graph.Add(new EnterPreset { target = "aria", way = EnterWay.Cut });
            var wait = graph.Add(new FlashEffect { duration = 1f });
            var swap = graph.Add(new SpriteSwapTween { target = "aria", expression = "smile" });
            graph.Signal(entry, EntryNode.StartedPort, enter);
            graph.Signal(line, LineNode.EnterPort, wait);
            graph.Signal(wait, EffectNode.DonePort, swap);
            var track = TweenTrack.Build(scene);

            Assert.AreNotEqual("smile", track.Evaluate(0.99f).State.Actor("aria").expression);
            Assert.AreEqual("smile", track.Evaluate(1f).State.Actor("aria").expression);
            Assert.AreEqual("smile", track.Evaluate(track.Length).State.Actor("aria").expression);
        }

        [Test]
        public void 재생은_바리게이트에서_멈추고_넘기면_이어진다()
        {
            var s = Build();
            var track = TweenTrack.Build(s.Scene);
            var playback = new TweenPlayback(track);

            playback.Play();
            playback.Tick(100f);
            Assert.IsFalse(playback.Playing);
            Assert.AreSame(track.Segments[1], playback.Barrier, "대사 1에서 멈춘다");
            Assert.AreEqual(3.4f, playback.Time, Tiny);

            // 넘기지 않으면 시간이 흘러도 그대로다.
            playback.Tick(1f);
            Assert.AreEqual(3.4f, playback.Time, Tiny);

            // 바리게이트에 서 있는 동안에는, 같은 시각에 시작하는 다음 대사의 것(화자가 바뀜)이 아직 일어나지 않았다.
            Assert.AreEqual("aria", playback.Frame().State.speaker);

            playback.Pass();
            Assert.IsTrue(playback.Playing);
            Assert.AreEqual("", playback.Frame().State.speaker, "넘긴 순간 다음 대사(해설)로 바뀐다");
            playback.Tick(100f);
            Assert.AreSame(track.Segments[3], playback.Barrier, "대사 2에서 멈춘다");
            Assert.AreEqual(3.5f, playback.Time, Tiny);

            playback.Pass();
            playback.Tick(100f);
            Assert.IsNull(playback.Barrier);
            Assert.IsTrue(playback.Ended);
            Assert.IsFalse(playback.Playing);
        }

        [Test]
        public void 배속_정지_고른_노드부터_재생()
        {
            var s = Build();
            var track = TweenTrack.Build(s.Scene);
            var playback = new TweenPlayback(track);

            // 2배: 0.5초에 1초를 간다. 0.5배: 0.5초에 0.25초.
            playback.Speed = 2f;
            playback.Play();
            playback.Tick(0.5f);
            Assert.AreEqual(1f, playback.Time, Tiny);
            playback.Speed = 0.5f;
            playback.Tick(0.5f);
            Assert.AreEqual(1.25f, playback.Time, Tiny);

            // 정지: 시간이 흐르지 않는다.
            playback.Pause();
            playback.Tick(5f);
            Assert.AreEqual(1.25f, playback.Time, Tiny);

            // 고른 트윈 노드부터: 그 노드가 신호를 받는 때로 가서 재생한다(앞의 것은 끝 모습으로 깔려 있다).
            playback.Speed = 1f;
            Assert.IsTrue(playback.PlayFrom(s.Scale));
            Assert.IsTrue(playback.Playing);
            Assert.AreEqual(1.9f, playback.Time, Tiny);
            Assert.AreEqual(0.8f, track.Evaluate(playback.Time).State.Actor("aria").x, Tiny);
            playback.Tick(0.25f);
            Assert.AreEqual(0.5f, Clip(track, s.Scale).ProgressAt(playback.Time), Tiny);

            // 트리거부터: 대사 2의 첫 순간. 앞 대사의 바리게이트에 다시 서지 않는다.
            Assert.IsTrue(playback.PlayFrom(s.Second));
            Assert.AreEqual(3.4f, playback.Time, Tiny);
            playback.Tick(0.05f);
            Assert.AreEqual(3.45f, playback.Time, Tiny);

            // 트랙에 없는 노드.
            Assert.IsFalse(playback.PlayFrom(new MoveTween()));
        }

        [Test]
        public void 줄은_대상으로_나뉘고_옮기면_대상이_바뀐다()
        {
            var move = new MoveTween { target = "aria" };
            Assert.AreEqual("aria", TweenLanes.Of(move));
            Assert.AreEqual(TweenLanes.Speaker, TweenLanes.Of(new MoveTween()));
            Assert.AreEqual(TweenLanes.Screen, TweenLanes.Of(new DimEffect()));
            Assert.AreEqual(TweenLanes.Sound, TweenLanes.Of(new SfxEffect()));
            Assert.AreEqual("", TweenLanes.Of(new TweenEventNode()), "이벤트는 줄을 스스로 정하지 않는다(앞뒤를 따른다)");
            Assert.AreEqual(TweenLanes.Screen, TweenLanes.Of(new ShakeEffect()));

            Assert.IsTrue(TweenLanes.Set(move, "bren"));
            Assert.AreEqual("bren", move.target);
            Assert.IsTrue(TweenLanes.Set(move, TweenLanes.Speaker));
            Assert.AreEqual("", move.target);
            Assert.IsFalse(TweenLanes.Set(new DimEffect(), "aria"), "화면에 거는 효과는 줄을 옮기지 못한다");

            var send = new TweenEventNode();
            Assert.IsTrue(TweenLanes.Set(send, "aria"));
            Assert.AreEqual("aria", TweenLanes.Of(send));
        }

        [Test]
        public void 클릭은_넘길_수_있는_트윈을_넘기기_단위_끝으로_건너뛰고_잠깐_막는다()
        {
            var s = Build();
            var track = TweenTrack.Build(s.Scene);
            var playback = new TweenPlayback(track);

            // 등장(넘길 수 없음으로 둔 것)이 도는 동안은 받지 않는다.
            playback.Seek(0.2f);
            Assert.AreEqual(TweenClick.Locked, playback.Click());
            Assert.AreSame(s.Enter, playback.Locker.Node);

            // 대사 1의 트윈(넘길 수 있음 — 트윈 노드의 기본)이 도는 중: 그 넘기기 단위의 끝(바리게이트)으로.
            playback.Seek(1f);
            Assert.AreEqual(TweenClick.Skipped, playback.Click());
            Assert.AreEqual(3.4f, playback.Time, Tiny);
            Assert.AreSame(track.Segments[1], playback.Barrier);
            Assert.AreEqual(0.5f, playback.Frame().State.Actor("aria").alpha, Tiny, "투명도까지 끝 모습");

            // 건너뛴 뒤 잠깐(0.3초)은 클릭을 받지 않는다 — 멈춰 서 있어도 시간이 가면 풀린다.
            Assert.AreEqual(TweenClick.Cooldown, playback.Click());
            playback.Tick(0.31f);
            Assert.AreEqual(0f, playback.Blocked);
            Assert.AreEqual(TweenClick.Passed, playback.Click(), "그다음 클릭은 다음 넘기기로");
            Assert.IsTrue(playback.Playing);
        }

        [Test]
        public void 넘길_수_없는_트윈이_시작하는_때까지만_건너뛴다()
        {
            var s = Build();
            s.Scale.blockInput = true;
            var track = TweenTrack.Build(s.Scene);
            var playback = new TweenPlayback(track);

            playback.Seek(1f);
            Assert.AreEqual(TweenClick.Skipped, playback.Click());
            Assert.AreEqual(1.9f, playback.Time, Tiny, "크기(넘길 수 없음)가 신호를 받는 때까지");
            Assert.IsNull(playback.Barrier);
            playback.Tick(0.31f);
            Assert.AreEqual(TweenClick.Locked, playback.Click(), "크기가 도는 동안은 받지 않는다");
            Assert.AreSame(s.Scale, playback.Locker.Node);
        }

        [Test]
        public void 클릭_대기는_글_없는_바리게이트다()
        {
            var scene = NewScene("cut");
            var graph = scene.graph;
            var entry = graph.Entry();
            var click = graph.Add(new ClickNode());
            var line = graph.Line("다음", "aria");
            graph.Flow(entry, EntryNode.NextPort, click);
            graph.Flow(click, LineNode.NextPort, line);
            graph.Flow(line, LineNode.NextPort, graph.Result());
            var frame = graph.Add(new EnterPreset { target = "c1", what = EnterWhat.Cut, way = EnterWay.Cut });
            graph.Signal(click, LineNode.EnterPort, frame);

            var track = TweenTrack.Build(scene);
            Assert.AreSame(click, track.Segments[1].Trigger);
            Assert.AreEqual("기다릴 때", track.Segments[1].Label);
            Assert.IsTrue(track.Segments[1].Waits);
            Assert.AreEqual("누른 뒤", track.Segments[2].Label);

            var stage = new FakeStage();
            var runner = NewRunner(stage: stage);
            Assert.IsTrue(runner.Start(scene));
            Run(runner, 0.5f);
            Assert.IsInstanceOf<ClickNode>(runner.Line);
            Assert.AreEqual(ScenePhase.Shown, runner.Phase);
            Assert.AreEqual("", runner.Text);
            Assert.AreEqual(0, runner.Log.Count, "대화 로그에 남지 않는다");
            Assert.AreEqual(1, runner.State.frames.Count);
            Assert.IsTrue(runner.Advance());
            Assert.AreSame(line, runner.Line);
        }

        [Test]
        public void 컷_안의_일러도_트윈의_대상이다()
        {
            var scene = NewScene("cartoon");
            var graph = scene.graph;
            var entry = graph.Entry();
            graph.Flow(entry, EntryNode.NextPort, graph.Result());
            var frame = graph.Add(new EnterPreset { target = "c1", what = EnterWhat.Cut, feel = PresetFeel.Custom, seconds = 0.4f });
            var put = graph.Add(new EnterPreset { target = "c1/a", what = EnterWhat.Cut, way = EnterWay.Cut, x = 0.2f, y = 0.5f });
            var move = graph.Add(new MoveTween { target = "c1/a", x = 0.8f, duration = 1f, ease = Ease.Linear });
            var spin = graph.Add(new RotateTween { target = "c1", degrees = 10f, duration = 1f, ease = Ease.Linear });
            graph.Signal(entry, EntryNode.StartedPort, frame);
            graph.Signal(frame, EffectNode.DonePort, put);
            graph.Signal(put, EffectNode.DonePort, move);
            graph.Signal(put, EffectNode.DonePort, spin);

            var track = TweenTrack.Build(scene);
            var half = track.Evaluate(0.2f).State;
            Assert.AreEqual(0.5f, half.Frame("c1").alpha, Tiny, "새 프레임은 투명도가 올라온다");
            var state = track.Evaluate(0.9f).State;
            Assert.AreEqual(0.5f, state.CutContent("c1/a").x, Tiny, "컷 안 일러가 프레임 안에서 움직인다");
            Assert.AreEqual(5f, state.Frame("c1").rotation, Tiny, "프레임도 트윈된다");

            // 줄: 프레임마다 한 줄, 컷 안 일러는 "프레임/이름" 줄(프레임 줄 아래).
            Assert.AreEqual("c1", TweenLanes.Of(frame));
            Assert.AreEqual("c1/a", TweenLanes.Of(put));
            Assert.AreEqual("c1/a", TweenLanes.Of(move));
            Assert.AreEqual("c1", TweenLanes.ParentOf("c1/a"));
            Assert.IsTrue(TweenLanes.Set(put, "c2/b"));
            Assert.AreEqual("c2/b", put.target);
        }

        [Test]
        public void 게임의_실행기도_넘길_수_있는_연출은_클릭으로_건너뛰고_잠깐_막는다()
        {
            var scene = NewScene("skip");
            var graph = scene.graph;
            var lines = graph.Chain("가나다라마바사아자차카타파하", "둘째");
            var fade = graph.Add(new FadeTween { target = "aria", alpha = 0.5f, duration = 2f });
            graph.Signal(lines[0], LineNode.EnterPort, fade);

            var runner = new SceneRunner { ClickCooldown = 0f, SkipCooldown = 0.3f };
            Assert.IsTrue(runner.Start(scene));
            runner.Tick(0.05f);
            Assert.AreEqual(ScenePhase.Typing, runner.Phase);
            Assert.IsTrue(runner.Advance(), "첫 클릭: 끝으로 건너뜀");
            Assert.AreEqual(ScenePhase.Shown, runner.Phase, "글도 다 나온다");
            Assert.AreEqual(0, runner.RunningEffects, "넘길 수 있는 연출은 끝났다");
            Assert.AreSame(lines[0], runner.Line, "아직 넘어가지 않았다");
            Assert.IsFalse(runner.Advance(), "건너뛴 직후에는 받지 않는다");
            Run(runner, 0.35f);
            Assert.IsTrue(runner.Advance(), "그다음 클릭은 다음 넘기기로");
            Assert.AreSame(lines[1], runner.Line);

            // 넘길 수 없는 연출이 도는 동안은 받지 않는다.
            var blocked = NewScene("block");
            var g = blocked.graph;
            var start = g.Entry();
            var only = g.Line("하나");
            g.Flow(start, EntryNode.NextPort, only);
            g.Flow(only, LineNode.NextPort, g.Result());
            var locked = g.Add(new FadeTween { target = "aria", alpha = 0.5f, duration = 2f, blockInput = true });
            g.Signal(only, LineNode.EnterPort, locked);
            var second = new SceneRunner { ClickCooldown = 0f, SkipCooldown = 0.3f };
            Assert.IsTrue(second.Start(blocked));
            second.Tick(0.5f);
            Assert.IsFalse(second.Advance());
        }

        [Test]
        public void 게임의_실행기도_이벤트를_같은_이름의_받기에_전한다()
        {
            var s = Build();
            var stage = new FakeStage();
            var runner = NewRunner(stage: stage);
            Assert.IsTrue(runner.Start(s.Scene));
            Run(runner, 4f);
            CollectionAssert.Contains(stage.Begun, s.Scale);
            CollectionAssert.Contains(stage.Begun, s.Fade, "이벤트 '끝'을 받은 줄이 시작했다");
        }
    }
}
