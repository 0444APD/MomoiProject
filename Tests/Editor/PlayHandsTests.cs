// AI가 게임을 조작하고 읽는 길의 시험: 키 이름 · 조건 · 모니터의 글.
using System;
using GBible.EditorTools;
using NUnit.Framework;

namespace GBible.Tests
{
    public sealed class PlayHandsTests
    {
        [Test]
        public void 수끼리는_크기를_글은_들었는지를_본다()
        {
            Assert.IsTrue(PlaySight.Holds("49 / 220", "<", "50"));
            Assert.IsFalse(PlaySight.Holds("50 / 220", "<", "50"));
            Assert.IsTrue(PlaySight.Holds("1,200", ">=", "1200"));
            Assert.IsTrue(PlaySight.Holds("01:30", "=", "90"));
            Assert.IsTrue(PlaySight.Holds("01:30 샘플 스테이지", "<", "2:00"));
            Assert.IsTrue(PlaySight.Holds("캐릭터 고르기", "=", "캐릭터"));
            Assert.IsTrue(PlaySight.Holds("로비", "!=", "결과"));
            Assert.IsFalse(PlaySight.Holds("로비", "<", "3"));
        }

        [Test]
        public void 모니터의_구역을_글로_읽는다()
        {
            var board = new HubBoard(null);
            var area = board.Area("몹", open: false).Main("남은 시간", () => "05:00", () => "초원").Count("살아 있음", () => 3).Line("페이즈", () => "a").Line("빈 것", () => "").Gauge("체력", () => 40, () => 100);
            CollectionAssert.AreEquivalent(new[] { "남은 시간 05:00 초원", "살아 있음 3", "페이즈 a", "체력 40 / 100" }, area.Words());
        }

#if ENABLE_INPUT_SYSTEM
        [Test]
        public void 키_이름을_읽는다()
        {
            Assert.AreEqual(PlayKeys.Read("W"), PlayKeys.Read("w"));
            Assert.AreEqual(PlayKeys.Read("Shift"), PlayKeys.Read("LeftShift"));
            Assert.AreEqual(PlayKeys.Read("1"), PlayKeys.Read("Digit1"));
            Assert.AreEqual(PlayKeys.Kind.Mouse, PlayKeys.Read("mouse.left").kind);
            Assert.AreEqual(PlayKeys.Kind.LeftTrigger, PlayKeys.Read("pad.lt").kind);
            CollectionAssert.AreEqual(new[] { "W", "Shift" }, PlayKeys.Split("W + Shift"));
            Assert.Throws<ArgumentException>(() => PlayKeys.Read("Foo"));
            Assert.Throws<ArgumentException>(() => PlayKeys.Read("mouse.9"));
            Assert.Throws<ArgumentException>(() => PlayKeys.Split(" "));
        }
#endif
    }
}
