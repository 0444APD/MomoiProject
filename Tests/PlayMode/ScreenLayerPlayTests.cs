using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GBible.Data;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace GBible.Tests
{
    // 화면의 층(GameScreens.Layers.cs): 쌓으면 아래는 숨을 뿐 살아 있고, 바꾸면 맨 위만 바뀌고, 배경과 뒷배경은 이어진다.
    public sealed class ScreenLayerPlayTests
    {
        sealed class Probe : GameScreen
        {
            public int Opens, Closes, Draws;
            public readonly List<bool> Covers = new List<bool>();
            public Button Button;

            protected internal override bool WaitForPresentation => false;
            protected internal override void OnOpen()
            {
                Opens++;
                Button = new Button();
                Root.Add(Button);
                var stay = new VisualElement();
                stay.AddToClassList(GameScreens.StayClass);
                if (Equals(Argument, "stay")) Root.Add(stay);
            }
            protected internal override void OnClose() => Closes++;
            protected internal override void Draw() => Draws++;
            protected internal override void OnCover(bool covered) => Covers.Add(covered);
        }

        readonly Dictionary<string, Probe> _screens = new Dictionary<string, Probe>();
        readonly List<Object> _made = new List<Object>();

        Probe Make(string id, ScreenLayer layer = ScreenLayer.Window, ScreenBackdrop backdrop = ScreenBackdrop.Blur, string background = "", bool unload = false, ScreenBelow below = ScreenBelow.Auto)
        {
            var data = ScriptableObject.CreateInstance<ScreenData>();
            (data.layer, data.backdrop, data.background, data.unloadCovered, data.below) = (layer, backdrop, background, unload, below);
            _made.Add(data);
            GameScreens.Add(id, data, _screens[id] = new Probe());
            return _screens[id];
        }

        static VisualElement Backdrop(GameScreen screen) => screen.Root.parent.Q(className: "momoi-backdrop");
        static bool Clear(GameScreen screen) => Backdrop(screen).style.backgroundColor.keyword == StyleKeyword.Undefined;   // 인라인으로 비웠다 = 아래와 함께 쓴다
        static IEnumerator Settle() { for (var end = Time.realtimeSinceStartup + 0.3f; Time.realtimeSinceStartup < end;) yield return null; }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Assume.That(GBibleHost.Instance != null, "게임이 켜져 있어야 한다");
            if (GameScreens.Overlay == null) Assert.Ignore("화면(UI Toolkit)이 준비되지 않은 실행입니다.");
            GameScreens.CloseAll();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (var id in _screens.Keys.Reverse().ToList()) GameScreens.Remove(id);
            foreach (var made in _made) Object.Destroy(made);
            _screens.Clear();
            _made.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator 쌓으면_아래_창은_숨을_뿐_닫히지_않고_위를_닫으면_돌아온다()
        {
            Probe hud = Make("t.hud", ScreenLayer.Base, ScreenBackdrop.Plain), low = Make("t.low"), top = Make("t.top", ScreenLayer.Popup);
            GameScreens.Open("t.hud");
            GameScreens.Open("t.low");
            yield return Settle();
            low.Button.Focus();
            GameScreens.Open("t.top");
            yield return Settle();
            Assert.IsTrue(low.IsOpen && low.IsCovered, "아래 창은 열린 채 가려진다");
            Assert.AreEqual(Visibility.Hidden, low.Button.resolvedStyle.visibility, "투명해진 뒤에는 그리지 않는다");
            Assert.IsNull(low.Root.focusController.focusedElement, "가려진 버튼은 고른 채로 남지 않는다");
            Assert.IsFalse(hud.IsCovered, "블러 창은 HUD를 숨기지 않는다");
            Assert.IsTrue(Clear(top), "블러는 아래 창의 것을 함께 쓴다");
            GameScreens.Close("t.top");
            yield return Settle();
            Assert.IsFalse(low.IsCovered);
            Assert.AreEqual(Visibility.Visible, low.Button.resolvedStyle.visibility);
            Assert.AreSame(low.Button, low.Root.focusController.focusedElement, "고르던 것이 돌아온다");
            Assert.AreEqual((1, 0), (low.Opens, low.Closes), "다시 만들지 않았다");
            CollectionAssert.AreEqual(new[] { true, false }, low.Covers);
        }

        [UnityTest]
        public IEnumerator 일반_배경의_팝업은_아래를_숨기지_않고_UI_배경은_HUD까지_숨긴다()
        {
            Probe hud = Make("t.hud", ScreenLayer.Base, ScreenBackdrop.Plain), low = Make("t.low");
            Make("t.plain", ScreenLayer.Popup, ScreenBackdrop.Plain);
            Make("t.full", ScreenLayer.Window, ScreenBackdrop.Ui);
            Make("t.keep", ScreenLayer.Popup, ScreenBackdrop.Blur, below: ScreenBelow.Keep);
            GameScreens.Open("t.hud");
            GameScreens.Open("t.low");
            GameScreens.Open("t.plain");
            Assert.IsFalse(low.IsCovered, "일반 배경 = 그대로");
            GameScreens.Close("t.plain");
            var keep = GameScreens.Open("t.keep");
            Assert.IsFalse(low.IsCovered, "'그대로 둔다'");
            Assert.IsFalse(Clear(keep), "내용이 보이는 화면 위에서는 제 블러를 쓴다");
            GameScreens.Close("t.keep");
            GameScreens.Open("t.full");
            Assert.IsTrue(low.IsCovered && hud.IsCovered, "통째로 덮으면 HUD도 그리지 않는다");
            GameScreens.Close("t.full");
            Assert.IsFalse(low.IsCovered || hud.IsCovered);
            yield return null;
        }

        [UnityTest]
        public IEnumerator 바꾸면_맨_위만_치워지고_뒷배경은_물려받는다()
        {
            Probe low = Make("t.low"), a = Make("t.a", ScreenLayer.Popup), b = Make("t.b", ScreenLayer.Popup), c = Make("t.c");
            GameScreens.Open("t.low");
            GameScreens.Open("t.a");
            yield return Settle();
            GameScreens.Swap("t.b");
            Assert.AreEqual((true, false, true), (low.IsOpen, a.IsOpen, b.IsOpen), "뒤의 층은 살아 있고 맨 위만 바뀐다");
            CollectionAssert.AreEqual(new[] { true }, low.Covers, "뒤의 층은 바뀌는 동안 드러나지 않는다");
            var blur = Backdrop(low);
            GameScreens.Swap("t.c");
            Assert.AreEqual((false, false, true), (low.IsOpen, b.IsOpen, c.IsOpen), "창을 바꾸면 그 위의 팝업도 치워진다");
            Assert.AreSame(blur, Backdrop(c), "뒷배경 요소를 그대로 물려받는다");
            yield return Settle();
            Assert.IsNotNull(blur.panel, "닫힌 화면과 함께 떨어지지 않았다");
            Assert.AreEqual(1f, blur.resolvedStyle.opacity, 0.001f);
            GameScreens.Open("t.a");
            GameScreens.Swap("t.c");
            Assert.AreEqual((false, 1), (a.IsOpen, c.Opens), "이미 열린 화면으로 바꾸면 그 위의 것만 치운다");
        }

        [UnityTest]
        public IEnumerator 아래_화면이_먼저_닫히면_뒷배경은_위로_옮겨진다()
        {
            Probe low = Make("t.low"), top = Make("t.top", ScreenLayer.Popup);
            GameScreens.Open("t.low");
            GameScreens.Open("t.top");
            yield return Settle();
            var blur = Backdrop(low);
            GameScreens.Close("t.low");
            Assert.AreSame(blur, Backdrop(top));
            Assert.IsFalse(Clear(top), "이제 제 것이다");
            GameScreens.Close("t.top");
            var next = Make("t.next");
            GameScreens.Open("t.next");
            Assert.AreSame(blur, Backdrop(next), "닫고 같은 프레임에 이어서 열어도 물려받는다");
        }

        [UnityTest]
        public IEnumerator 함께_까는_배경은_쓰는_화면이_남아_있는_동안_그대로다()
        {
            Probe back = Make("t.back", ScreenLayer.Base, ScreenBackdrop.Ui), hud = Make("t.hud", ScreenLayer.Base, ScreenBackdrop.Plain);
            Make("t.lobby", backdrop: ScreenBackdrop.Plain, background: "t.back");
            Make("t.shop", background: "t.back");
            Make("t.other");
            GameScreens.Open("t.hud");
            GameScreens.Open("t.lobby");
            Assert.IsTrue(back.IsOpen, "화면을 열면 배경이 함께 깔린다");
            Assert.Less(back.Root.parent.parent.IndexOf(back.Root.parent), hud.Root.parent.parent.IndexOf(hud.Root.parent), "배경은 HUD보다 아래");
            yield return null;
            GameScreens.Close("t.lobby");
            GameScreens.Open("t.shop");
            yield return null;
            GameScreens.Open("t.other");
            yield return null;
            Assert.AreEqual((1, 0), (back.Opens, back.Closes), "같은 배경을 쓰는 화면끼리 바뀌고 위에 다른 창이 떠도 배경은 다시 열리지 않는다");
            Assert.IsFalse(back.IsCovered, "창이 겹쳐도 배경은 보인다");
            GameScreens.CloseAll(ScreenLayer.Window);
            yield return null;
            Assert.IsFalse(back.IsOpen, "쓰는 화면이 없으면 함께 닫힌다");
        }

        [UnityTest]
        public IEnumerator 가려지면_치우는_화면은_같은_값으로_제자리에_돌아온다()
        {
            Probe back = Make("t.back", ScreenLayer.Base, ScreenBackdrop.Plain), heavy = Make("t.heavy", background: "t.back", unload: true);
            Probe side = Make("t.side", backdrop: ScreenBackdrop.Plain), top = Make("t.top", ScreenLayer.Popup), next = Make("t.next", ScreenLayer.Popup);
            GameScreens.Open("t.heavy", 7);
            GameScreens.Open("t.side");
            GameScreens.Open("t.top");
            yield return null;
            Assert.IsFalse(heavy.IsOpen, "가려지면 닫힌다");
            Assert.IsTrue(back.IsOpen, "치워 둔 화면이 쓰는 배경은 남는다");
            GameScreens.Swap("t.next");
            Assert.IsFalse(heavy.IsOpen, "위의 것끼리 바뀌는 동안에는 돌아오지 않는다");
            GameScreens.Close("t.next");
            Assert.IsTrue(heavy.IsOpen);
            Assert.AreEqual((7, 2), ((int)heavy.Argument, heavy.Opens), "같은 값으로 다시 연다");
            Assert.Less(heavy.Root.parent.parent.IndexOf(heavy.Root.parent), side.Root.parent.parent.IndexOf(side.Root.parent), "있던 자리(나중에 연 창의 아래)로 돌아온다");
            GameScreens.Open("t.top");
            Assert.IsTrue(GameScreens.Close("t.heavy"), "치워 둔 동안 닫으면 다시 열리지 않는다");
            GameScreens.Close("t.top");
            Assert.IsFalse(heavy.IsOpen);
            GameScreens.Open("t.heavy");
            GameScreens.Open("t.top");
            GameScreens.CloseAll();
            Assert.AreEqual(0, GameScreens.All.Count(s => s is Probe), "모두 닫으면 치워 둔 것도 돌아오지 않는다");
        }

        [UnityTest]
        public IEnumerator 가려진_동안에는_그리지_않고_드러날_때_한_번_그리며_남길_것은_보인다()
        {
            Probe low = Make("t.low");
            Make("t.top", ScreenLayer.Popup);
            GameScreens.Open("t.low", "stay");
            yield return Settle();
            var stay = low.Root.Q(className: GameScreens.StayClass);
            GameScreens.Open("t.top");
            yield return Settle();
            Assert.AreEqual(Visibility.Visible, stay.resolvedStyle.visibility, "momoi-stay는 가려져도 보인다");
            Assert.AreEqual(Visibility.Hidden, low.Button.resolvedStyle.visibility);
            var draws = low.Draws;
            GameView.RedrawAll();
            yield return null;
            yield return null;
            Assert.AreEqual(draws, low.Draws, "가려진 동안에는 그리지 않는다");
            GameScreens.Close("t.top");
            Assert.AreEqual(draws + 1, low.Draws, "드러날 때 한 번");
        }
    }
}
