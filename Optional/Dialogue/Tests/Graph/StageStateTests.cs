using NUnit.Framework;
using UnityEngine;

namespace GBible.Dialogue.Tests
{
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed class StageStateTests : StoryGraphFixture
    {
        static readonly EffectContext Context = new EffectContext { Speaker = "aria" };

        static StageState Staged()
        {
            var state = new StageState();
            // 거리를 주는 노드는 지금 없다 — 무대의 틀(초점 · 깊이 켜기 · 끄기)을 보려고 상태에 바로 적는다.
            new EnterPreset { target = "aria", slot = StageSlot.Left, way = EnterWay.Cut }.ApplyTo(state, Context);
            new EnterPreset { target = "bren", slot = StageSlot.Right, way = EnterWay.Cut }.ApplyTo(state, Context);
            new EnterPreset { target = "key", what = EnterWhat.Prop, way = EnterWay.Cut }.ApplyTo(state, Context);
            state.Actor("aria").depth = 3f;
            state.Actor("bren").depth = 6f;
            state.Prop("key").depth = 4f;
            new CameraEffect { offset = new Vector3(0.1f, 0.2f, 2f), zoomPercent = 150f }.ApplyTo(state, Context);
            new SpeakerChangeEffect { speaker = "aria" }.ApplyTo(state, Context);
            return state;
        }

        [Test]
        public void DepthToggleOffFlattensEveryDepthAndOnBringsThemBack()
        {
            var state = Staged();
            Assert.IsTrue(state.depthEnabled);
            Assert.AreEqual(3f, state.DepthOf(state.Actor("aria")));
            Assert.AreEqual(4f, state.DepthOf(state.Prop("key")));
            Assert.AreEqual(2f, state.CameraPosition.z);

            new DepthToggleEffect { on = false }.ApplyTo(state, Context);
            Assert.IsFalse(state.depthEnabled);
            // 읽는 값은 모두 한 평면이다.
            Assert.AreEqual(0f, state.DepthOf(state.Actor("aria")));
            Assert.AreEqual(0f, state.DepthOf(state.Actor("bren")));
            Assert.AreEqual(0f, state.DepthOf(state.Prop("key")));
            Assert.AreEqual(new Vector3(0.1f, 0.2f, 0f), state.CameraPosition);
            Assert.IsFalse(state.TryGetFocusDepth(out _));
            // 가로 자리 · 확대는 그대로다.
            Assert.AreEqual(0.2f, state.Actor("aria").x, 1e-5f);
            Assert.AreEqual(1.5f, state.cameraZoom, 1e-5f);

            // 평면으로 적은 사본: 무대가 그대로 그리면 예전 방식이다.
            var flat = state.Flattened();
            foreach (var actor in flat.actors) Assert.AreEqual(0f, actor.depth);
            foreach (var prop in flat.props) Assert.AreEqual(0f, prop.depth);
            Assert.AreEqual(0f, flat.cameraPosition.z);
            Assert.AreEqual(FocusMode.Off, flat.focusMode);
            // 사본을 만들어도 적어 둔 거리는 남아 있다.
            Assert.AreEqual(3f, state.Actor("aria").depth);

            new DepthToggleEffect { on = true }.ApplyTo(state, Context);
            Assert.AreEqual(3f, state.DepthOf(state.Actor("aria")));
            Assert.AreEqual(6f, state.DepthOf(state.Actor("bren")));
            Assert.AreEqual(2f, state.CameraPosition.z);
            Assert.AreEqual(3f, state.Flattened().Actor("aria").depth);
        }

        [Test]
        public void DepthToggleInAPlayedSceneFlattensTheLogicalState()
        {
            var scene = NewScene("flat");
            var lines = scene.graph.Chain("깊이가 있는 장면.", "평면으로.");
            lines[0].speaker = "aria";
            var enter = scene.graph.Add(new EnterPreset { way = EnterWay.Cut });
            var camera = scene.graph.Add(new CameraEffect { offset = new Vector3(0f, 0f, 2f), duration = 0.2f });
            var toggle = scene.graph.Add(new DepthToggleEffect { on = false, duration = 0.5f });
            scene.graph.Signal(lines[0], LineNode.EnterPort, enter);
            scene.graph.Signal(lines[0], LineNode.EnterPort, camera);
            scene.graph.Signal(lines[1], LineNode.EnterPort, toggle);

            var runner = NewRunner();
            runner.Start(scene);
            Assert.IsNotNull(runner.State.Actor("aria"));
            Assert.AreEqual(2f, runner.State.CameraPosition.z);
            Assert.IsTrue(runner.State.TryGetFocusDepth(out _));

            runner.FastForward();
            runner.Advance();
            // 효과가 시작하는 순간 논리 상태는 이미 끝 모습(평면)이다.
            Assert.IsFalse(runner.State.depthEnabled);
            Assert.AreEqual(0f, runner.State.CameraPosition.z);
            Assert.AreEqual(0f, runner.State.Flattened().cameraPosition.z);
            Assert.IsFalse(runner.State.TryGetFocusDepth(out _));
        }

        [Test]
        public void FocusDefaultsToTheSpeakerAndCanBePointedElsewhere()
        {
            var state = Staged();
            Assert.AreEqual(FocusMode.Speaker, state.focusMode);
            Assert.AreEqual("aria", state.FocusTargetId);
            Assert.IsTrue(state.TryGetFocusDepth(out var depth));
            Assert.AreEqual(3f, depth);

            new SpeakerChangeEffect { speaker = "bren" }.ApplyTo(state, Context);
            Assert.IsTrue(state.TryGetFocusDepth(out depth));
            Assert.AreEqual(6f, depth);

            // 해설(화자 없음)이면 맞출 대상이 없다.
            new SpeakerChangeEffect { speaker = "" }.ApplyTo(state, Context);
            Assert.IsFalse(state.TryGetFocusDepth(out _));

            new FocusEffect { mode = FocusMode.Target, target = "key" }.ApplyTo(state, Context);
            Assert.IsTrue(state.TryGetFocusDepth(out depth));
            Assert.AreEqual(4f, depth);

            new FocusEffect { mode = FocusMode.Depth, depth = 9f }.ApplyTo(state, Context);
            Assert.IsTrue(state.TryGetFocusDepth(out depth));
            Assert.AreEqual(9f, depth);

            new FocusEffect { mode = FocusMode.Off }.ApplyTo(state, Context);
            Assert.IsFalse(state.TryGetFocusDepth(out _));
        }

        [Test]
        public void TheLineExpressionChangesOnlyAnActorOnStage()
        {
            var state = Staged();
            // 대상을 비우면 지금 화자.
            new ActorExpressionEffect { expression = "angry" }.ApplyTo(state, Context);
            Assert.AreEqual("angry", state.Actor("aria").expression);
            // 무대에 없는 인물이면 아무것도 하지 않는다(세우지 않는다).
            new ActorExpressionEffect { actor = "nobody", expression = "angry" }.ApplyTo(state, Context);
            Assert.IsNull(state.Actor("nobody"));
            Assert.AreEqual(2, state.actors.Count);
        }

        [Test]
        public void ScreenEffectsWriteTheirEndLook()
        {
            var state = new StageState();
            new IllustrationShowEffect { illustrationId = "cg01" }.ApplyTo(state, Context);
            Assert.IsTrue(state.illustrationShown);
            Assert.AreEqual("cg01", state.illustrationId);
            new IllustrationHideEffect().ApplyTo(state, Context);
            Assert.IsFalse(state.illustrationShown);

            new BackgroundEffect { background = "street" }.ApplyTo(state, Context);
            new DimEffect { amount = 0.3f }.ApplyTo(state, Context);
            new LetterboxEffect { thickness = 0.1f }.ApplyTo(state, Context);
            new BgmEffect { volume = 0.5f }.ApplyTo(state, Context);
            Assert.AreEqual("street", state.background);
            Assert.AreEqual(0.3f, state.dim, 1e-5f);
            Assert.AreEqual(0.1f, state.letterbox, 1e-5f);
            Assert.IsTrue(state.musicSet);
            Assert.AreEqual(0.5f, state.musicVolume, 1e-5f);

            // 한 번짜리 효과는 상태를 바꾸지 않는다.
            Assert.IsFalse(new SfxEffect().IsState);
            Assert.IsFalse(new ShakeEffect().IsState);
            // 번쩍임은 색 판을 켰다 끄는 상태 효과다(남기는 세기가 있을 수 있다).
            Assert.IsTrue(new FlashEffect().IsState);
            Assert.IsFalse(new SpawnFxEffect().IsState);
        }

        [Test]
        public void CloneIsIndependent()
        {
            var state = Staged();
            var copy = state.Clone();
            copy.Actor("aria").depth = 99f;
            copy.props.Clear();
            Assert.AreEqual(3f, state.Actor("aria").depth);
            Assert.AreEqual(1, state.props.Count);
        }
    }
}
