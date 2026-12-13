using NUnit.Framework;
using UnityEngine;

namespace GBible.Dialogue.Tests
{
    // 확장 출구(API 문서): 진행 중인 상태 효과(frame.Moving) · 프로젝트 값의 섞기 · 열린 목록.
    public sealed class ExtendTests : StoryGraphFixture
    {
        // 시험용 프로젝트 효과: 프로젝트 값 하나를 적는다([StoryNode]가 없어 편집 화면에는 뜨지 않는다).
        sealed class CustomNumberEffect : EffectNode
        {
            public string key = "rain";
            public float number = 1f;
            public override bool IsState => true;
            public override void ApplyTo(StageState state, EffectContext context) => state.Custom(key, true).number = number;
        }

        TweenTrack Track(out EntryNode entry, params EffectNode[] effects)
        {
            var scene = NewScene("extend");
            var graph = scene.graph;
            entry = graph.Entry();
            var line = graph.Line("가");
            graph.Flow(entry, EntryNode.NextPort, line);
            graph.Flow(line, LineNode.NextPort, graph.Result());
            GraphNode last = entry;
            foreach (var effect in effects)
            {
                graph.Add(effect);
                if (last == entry) graph.Signal(entry, EntryNode.StartedPort, effect);
                else graph.Signal(last, EffectNode.DonePort, effect);
                last = effect;
            }
            return TweenTrack.Build(scene);
        }

        [Test]
        public void 진행_중인_상태_효과는_앞뒤_모습과_함께_Moving에_든다()
        {
            var enter = new EnterPreset { target = "aria", slot = StageSlot.Left, feel = PresetFeel.Custom, seconds = 1f };
            var move = new MoveTween { target = "aria", x = 0.8f, duration = 1f, ease = Ease.Linear };
            var track = Track(out _, enter, move);

            var frame = track.Evaluate(1.5f);
            Assert.AreEqual(1, frame.Moving.Count, "등장은 끝났고 이동만 진행 중");
            var moving = frame.Moving[0];
            Assert.AreSame(move, moving.Clip.Node);
            Assert.AreEqual(0.5f, moving.Progress, 1e-4f);
            Assert.AreEqual(0.2f, moving.Before.Actor("aria").x, 1e-4f, "앞 모습 = 왼쪽");
            Assert.AreEqual(0.8f, moving.After.Actor("aria").x, 1e-4f, "끝 모습 = 오른쪽");
            Assert.AreEqual(0.5f, frame.State.Actor("aria").x, 1e-4f, "지금 모습은 그 사이");
            Assert.IsEmpty(frame.Live, "상태 효과는 한 번짜리 목록에 들지 않는다");

            Assert.IsEmpty(track.Evaluate(2.5f).Moving, "끝난 뒤에는 없다");
        }

        [Test]
        public void 프로젝트_값의_숫자는_섞이고_처음_생긴_값은_0에서_올라온다()
        {
            var on = new CustomNumberEffect { number = 1f, duration = 1f, ease = Ease.Linear };
            var half = new CustomNumberEffect { number = 0.5f, duration = 1f, ease = Ease.Linear };
            var track = Track(out _, on, half);

            Assert.AreEqual(0.25f, track.Evaluate(0.25f).State.Custom("rain").number, 1e-4f);
            Assert.AreEqual(1f, track.Evaluate(1f).State.Custom("rain").number, 1e-4f);
            Assert.AreEqual(0.75f, track.Evaluate(1.5f).State.Custom("rain").number, 1e-4f);
            Assert.AreEqual(0.5f, track.Evaluate(3f).State.Custom("rain").number, 1e-4f);
        }

        [Test]
        public void 열린_목록은_기본_값의_이름과_번호를_알고_모르는_번호는_일정하게_움직인다()
        {
            var all = StoryEnums.All(typeof(Ease));
            Assert.IsTrue(all.Exists(e => e.Value == (int)Ease.OutBack && e.Name == "살짝 넘쳤다 돌아옴"), "보이는 이름은 [InspectorName]");
            Assert.IsTrue(StoryEnums.TryParse(typeof(Ease), "OutQuad", out var byCode) && byCode == (int)Ease.OutQuad);
            Assert.IsTrue(StoryEnums.TryParse(typeof(Ease), "튕김", out var byName) && byName == (int)Ease.OutBounce);
            Assert.IsTrue(StoryEnums.TryParse(typeof(Ease), "199", out var byNumber) && byNumber == 199);
            Assert.AreEqual(0.3f, Easing.Apply((Ease)199, 0.3f), 1e-6f, "더한 곡선이 없는 번호는 일정하게");
            Assert.IsNull(StoryEnums.Instance<IStoryEase>(typeof(Ease), (int)Ease.Linear), "기본 값은 클래스가 없다");
        }
    }
}
