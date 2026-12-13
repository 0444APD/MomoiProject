// 클릭으로 고르는 연출 칸: 카메라를 대상에 맞추기 · 색 판 · 어둡게의 범위 · 배경 전환 · 흔들림 방식 · 누구 옆으로 · 풀일러 구도.
using NUnit.Framework;
using UnityEngine;

namespace GBible.Dialogue.Tests
{
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed class ClickControlTests : StoryGraphFixture
    {
        static readonly EffectContext Speaker = new EffectContext { Speaker = "aria" };

        [Test]
        public void TheCameraAimsAtATargetOrAPoint()
        {
            var state = new StageState();
            new CameraEffect { aim = CameraAim.Target, target = "bren", framing = CameraFraming.Face }.ApplyTo(state, Speaker);
            Assert.AreEqual("bren", state.cameraTarget);
            Assert.AreEqual(CameraFraming.Face, state.cameraFraming);

            new CameraEffect { aim = CameraAim.Target, framing = CameraFraming.Custom, zoomPercent = 150f }.ApplyTo(state, Speaker);
            Assert.AreEqual("aria", state.cameraTarget, "대상을 비우면 지금 화자");
            Assert.AreEqual(1.5f, state.cameraZoom, 1e-5f, "'직접'이면 확대 %를 쓴다");

            new CameraEffect { offset = new Vector3(0.1f, 0f, 0f), zoomPercent = 120f }.ApplyTo(state, Speaker);
            Assert.AreEqual("", state.cameraTarget, "좌표로 맞추면 대상을 놓는다");
            Assert.AreEqual(0.1f, state.cameraPosition.x, 1e-5f);

            new CameraEffect { aim = CameraAim.Reset }.ApplyTo(state, Speaker);
            Assert.AreEqual(Vector3.zero, state.cameraPosition);
            Assert.AreEqual(1f, state.cameraZoom, 1e-5f);

            var camera = new CameraEffect { aim = CameraAim.Target };
            Assert.IsTrue(camera.ShowsField(nameof(CameraEffect.target)));
            Assert.IsFalse(camera.ShowsField(nameof(CameraEffect.offset)));
            Assert.IsFalse(camera.ShowsField(nameof(CameraEffect.zoomPercent)), "얼마나 가까이가 '직접'일 때만 확대 %가 열린다");
        }

        [Test]
        public void AFlashRisesHoldsAndLeavesWhatRemains()
        {
            var flash = new FlashEffect { color = Color.red, rise = 0.2f, hold = 0.3f, duration = 0.5f, ease = Ease.Linear, remain = 0.4f };
            Assert.AreEqual(1f, flash.Length, 1e-5f);
            Assert.AreEqual(0.5f, flash.LevelAt(0.1f), 1e-4f, "켜지는 중");
            Assert.AreEqual(1f, flash.LevelAt(0.35f), 1e-4f, "머무는 중");
            Assert.AreEqual(0.7f, flash.LevelAt(0.75f), 1e-4f, "꺼지는 중(1 → 0.4의 절반)");
            Assert.AreEqual(0.4f, flash.LevelAt(1f), 1e-4f);

            var state = new StageState();
            flash.ApplyTo(state, Speaker);
            Assert.IsTrue(StagePlate.Read(state, out var color), "남기는 세기가 있으면 색 판이 남는다");
            Assert.AreEqual(0.4f, color.a, 1e-4f);
            Assert.AreEqual(1f, color.r, 1e-4f);

            // 다음 번쩍임(남기는 세기 0)이 끝나면 판이 걷힌다. 예전 번쩍임(켜짐 · 유지 0)은 곧바로 가득 차서 '시간' 동안 꺼진다.
            var plain = new FlashEffect { duration = 1f, ease = Ease.Linear };
            Assert.AreEqual(1f, plain.LevelAt(0f), 1e-4f);
            Assert.AreEqual(0.5f, plain.LevelAt(0.5f), 1e-4f);
            plain.ApplyAt(state, Speaker, 0.5f, 0f);
            Assert.IsTrue(StagePlate.Read(state, out color));
            Assert.AreEqual(0.5f, color.a, 1e-4f);
            plain.ApplyTo(state, Speaker);
            Assert.IsFalse(StagePlate.Read(state, out _));
        }

        [Test]
        public void DimPicksItsRange()
        {
            var state = new StageState();
            new DimEffect { amount = 0.6f }.ApplyTo(state, Speaker);
            Assert.AreEqual(0.6f, state.dim, 1e-5f);
            Assert.IsFalse(StageBackDim.Read(state, out _, out _, out _), "화면 전체는 딤 자리를 쓰지 않는다");

            new DimEffect { range = DimRange.Background, amount = 0.5f }.ApplyTo(state, Speaker);
            Assert.IsTrue(StageBackDim.Read(state, out var target, out var range, out var depth));
            Assert.AreEqual(BackDimRange.Background, range);
            Assert.AreEqual(0.5f, depth, 1e-5f);
            Assert.AreEqual(0.6f, state.dim, 1e-5f, "화면 전체의 어둡기는 그대로");

            new DimEffect { range = DimRange.Behind, behind = "cut", amount = 0.7f }.ApplyTo(state, Speaker);
            Assert.IsTrue(StageBackDim.Read(state, out target, out range, out depth));
            Assert.AreEqual("cut", target);
            Assert.AreEqual(BackDimRange.Behind, range);

            new DimEffect { range = DimRange.Background, amount = 0f }.ApplyTo(state, Speaker);
            Assert.IsFalse(StageBackDim.Read(state, out _, out _, out _), "세기 0이면 풀린다");
        }

        [Test]
        public void BackgroundGoesThroughBlack()
        {
            var change = new BackgroundEffect { way = BackgroundWay.Black, duration = 1f, blackHold = 0.2f, ease = Ease.Linear };
            Assert.AreEqual(0.5f, change.BlackAt(0.2f, out var swapped), 1e-4f, "덮이는 중(0.4초에 다 덮인다)");
            Assert.IsFalse(swapped, "다 덮이기 전에는 앞 배경");
            Assert.AreEqual(1f, change.BlackAt(0.45f, out swapped), 1e-4f);
            Assert.IsFalse(swapped);
            Assert.AreEqual(1f, change.BlackAt(0.55f, out swapped), 1e-4f);
            Assert.IsTrue(swapped, "검은 화면 한가운데에서 새 배경으로");
            Assert.AreEqual(0.5f, change.BlackAt(0.8f, out swapped), 1e-4f, "열리는 중");

            var cut = new BackgroundEffect { way = BackgroundWay.Cut, duration = 1f };
            Assert.AreEqual(0f, cut.Length, "Cut은 길이가 없다");
            Assert.IsFalse(cut.HasDuration);
            Assert.IsTrue(new BackgroundEffect { way = BackgroundWay.Wipe }.ShowsField(nameof(BackgroundEffect.wipeFrom)));
            Assert.IsFalse(new BackgroundEffect().ShowsField(nameof(BackgroundEffect.wipeFrom)));
        }

        [Test]
        public void ShakeEndsEitherWay()
        {
            var fading = StageShake.At(0.3f, 0.5f, 1f, ShakeAxes.Both, ShakeEnd.Fade, false);
            var steady = StageShake.At(0.3f, 0.5f, 1f, ShakeAxes.Both, ShakeEnd.Cut, false);
            Assert.AreEqual(steady.x * 0.5f, fading.x, 1e-5f, "잦아듦은 진행도만큼 줄고, 뚝 멎음은 끝까지 같은 세기");
            Assert.AreEqual(Vector2.zero, StageShake.At(0.3f, 1f, 1f, ShakeAxes.Both, ShakeEnd.Cut, false));
            Assert.AreEqual(0f, StageShake.At(0.3f, 0.2f, 1f, ShakeAxes.Across, ShakeEnd.Cut, true).y, "가로만");
            Assert.AreEqual(0f, StageShake.At(0.3f, 0.2f, 1f, ShakeAxes.Up, ShakeEnd.Cut, true).x, "세로만");
            // 불규칙: 같은 시각이면 늘 같은 값(되감기 · 미리보기가 같은 그림을 낸다), 세기를 넘지 않는다.
            var a = StageShake.At(0.777f, 0.2f, 1f, ShakeAxes.Both, ShakeEnd.Cut, true);
            Assert.AreEqual(a, StageShake.At(0.777f, 0.2f, 1f, ShakeAxes.Both, ShakeEnd.Cut, true));
            Assert.LessOrEqual(Mathf.Abs(a.x), 1f);
            Assert.AreNotEqual(a, StageShake.At(0.777f + StageShake.RandomStep * 3f, 0.2f, 1f, ShakeAxes.Both, ShakeEnd.Cut, true));
        }

        [Test]
        public void AMotionMovesBesideAnotherTarget()
        {
            var state = new StageState();
            state.actors.Add(new ActorState { id = "aria", x = 0.2f });
            state.actors.Add(new ActorState { id = "bren", x = 0.7f });
            var beside = new MotionPreset { target = "aria", kind = MotionKind.Shift, shiftTo = ShiftTo.Beside, beside = "bren", besideSide = BesideSide.Left, besideGap = 0.15f };
            beside.ApplyAt(state, Speaker, 1f, 0f);
            Assert.AreEqual(0.55f, state.Actor("aria").x, 1e-4f, "bren의 왼쪽으로 0.15");

            // 그 대상이 무대에 없으면 움직이지 않는다.
            new MotionPreset { target = "aria", kind = MotionKind.Shift, shiftTo = ShiftTo.Beside, beside = "nobody" }.ApplyAt(state, Speaker, 1f, 0f);
            Assert.AreEqual(0.55f, state.Actor("aria").x, 1e-4f);
        }

        [Test]
        public void TheIllustrationPansAndZooms()
        {
            var sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.zero);
            var scene = NewScene("illust");
            var g = scene.graph;
            var entry = g.Entry();
            var line = g.Line("본다");
            g.Flow(entry, EntryNode.NextPort, line);
            g.Flow(line, LineNode.NextPort, g.Result());
            var show = g.Add(new IllustrationShowEffect { sprite = sprite, duration = 0f });
            var move = g.Add(new IllustrationMoveEffect { offset = new Vector2(-0.2f, 0f), zoomPercent = 150f, duration = 1f, ease = Ease.Linear });
            g.Signal(entry, EntryNode.StartedPort, show);
            g.Signal(show, EffectNode.DonePort, move);

            var track = TweenTrack.Build(scene);
            var half = track.Evaluate(0.5f).State;
            Assert.AreEqual(-0.1f, half.illustrationOffset.x, 1e-4f, "구도는 앞뒤 값 사이를 간다");
            Assert.AreEqual(1.25f, half.illustrationZoom, 1e-4f);
            var end = track.Evaluate(5f).State;
            Assert.AreEqual(1.5f, end.illustrationZoom, 1e-4f);

            // 다른 그림을 보이면 처음 구도로, 지우면 구도도 지워진다.
            new IllustrationShowEffect { illustrationId = "other" }.ApplyTo(end, Speaker);
            Assert.AreEqual(1f, end.illustrationZoom, 1e-5f);
            end.illustrationZoom = 2f;
            new IllustrationHideEffect().ApplyTo(end, Speaker);
            Assert.AreEqual(1f, end.illustrationZoom, 1e-5f);
            Object.DestroyImmediate(sprite);
        }

        [Test]
        public void AStandingWalksToAFloorPointAndBack()
        {
            var state = new StageState();
            new BackgroundEffect { horizon = 0.5f }.ApplyTo(state, Speaker);
            Assert.AreEqual(0.5f, state.horizon, 1e-5f, "배경이 지평선을 정한다");
            new BackgroundEffect().ApplyTo(new StageState(), Speaker);
            Assert.Less(new BackgroundEffect().horizon, 0f, "적지 않으면 '설정대로'");

            new EnterPreset { target = "aria", slot = StageSlot.Left }.ApplyTo(state, Speaker);
            var start = state.Actor("aria").x;
            var walk = new MotionPreset { target = "aria", kind = MotionKind.Shift, shiftTo = ShiftTo.Floor, floorPoint = new Vector2(0.6f, 0.2f), feel = PresetFeel.Custom, seconds = 2f };
            Assert.IsTrue(walk.ShowsField(nameof(MotionPreset.floorPoint)));
            Assert.IsFalse(new MotionPreset().ShowsField(nameof(MotionPreset.floorPoint)));

            var mid = state.Clone();
            walk.ApplyAt(mid, Speaker, 0.5f, 0f);
            var going = mid.Actor("aria");
            Assert.IsTrue(going.walking, "가는 중");
            Assert.AreEqual(0.5f, going.walk, 1e-4f, "InOutQuad의 한가운데");
            Assert.AreEqual(start, going.walkFromX, 1e-5f);
            Assert.IsFalse(going.walkFromGrounded, "앞자리에서 떠났다");
            Assert.IsTrue(going.grounded);
            Assert.AreEqual(0.6f, going.x, 1e-5f, "가는 곳은 이미 적혀 있다");

            walk.ApplyTo(state, Speaker);
            var there = state.Actor("aria");
            Assert.IsFalse(there.walking);
            Assert.IsTrue(there.grounded);
            Assert.AreEqual(0.2f, there.ground, 1e-5f);

            // 바닥에서 '자리로'는 앞자리로 걸어 돌아온다.
            var home = new MotionPreset { target = "aria", kind = MotionKind.Shift, shiftTo = ShiftTo.Slot, slot = StageSlot.Right, feel = PresetFeel.Custom, seconds = 1f };
            var back = state.Clone();
            home.ApplyAt(back, Speaker, 0.5f, 0f);
            Assert.IsTrue(back.Actor("aria").walking);
            Assert.IsTrue(back.Actor("aria").walkFromGrounded);
            Assert.AreEqual(0.2f, back.Actor("aria").walkFromGround, 1e-5f);
            home.ApplyTo(state, Speaker);
            Assert.IsFalse(state.Actor("aria").grounded);
            Assert.AreEqual(StageSlots.X(StageSlot.Right, 0.5f), state.Actor("aria").x, 1e-5f);
        }
    }
}
