// 씬 전환: 지도가 게임 씬을 바꿀 때(이야기 ↔ 전투 · 엔딩 → 타이틀)를 덮는 연출. 갈아 끼운다 — SceneTransitions.Current = new 다른전환();
// 프로젝트가 씬 흐름에 잇는다(GameScenes.Transition = SceneTransitions.Around). 씬을 바꾸지 않는 전환(전투 다시 시작)은 Covered(할 일)로 쓴다.
// 기본은 검은 페이드(암전). 시간은 실제 시간(일시정지 · 연출 속도와 상관없이). 값은 DB › 이야기 설정의 '씬 전환' 칸 셋.
//   검은 화면 시간은 완전히 덮인 때부터 잰다 — 씬을 여는 시간이 그 안에 들어가고, 여는 게 더 오래 걸리면 다 열릴 때까지 검다.
using System;
using System.Collections;
using GBible;
using UnityEngine;
using UnityEngine.UIElements;

namespace GBible.Dialogue
{
    // 전환 하나: 화면을 덮고(Cover가 끝나면 완전히 덮였다) · 걷는다(Reveal). 도중에 멈추면 Clear로 덮개를 치운다.
    public interface ISceneTransition
    {
        IEnumerator Cover();
        IEnumerator Reveal();
        void Clear();
    }

#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class SceneTransitions
    {
        // 지금 전환. 비우면 전환 없이 바로 바뀐다.
        public static ISceneTransition Current { get; set; } = new FadeTransition();

        // 덮여 있는 중(덮기 시작 ~ 걷기 끝).
        public static bool Busy { get; private set; }

        // 다음에 화면이 완전히 덮였을 때 한 번 할 일 — 전환 직전까지 보여야 하는 화면을 덮인 뒤에 닫는다
        // (먼저 닫으면 어두워지는 동안 그 화면만 툭 사라진다). 전환이 없으면 불리지 않는다 — 부르는 쪽이 그때를 챙긴다.
        public static void WhenCovered(Action action) => _whenCovered += action;
        static Action _whenCovered;

        static void FireCovered()
        {
            var actions = _whenCovered;
            _whenCovered = null;
            try { actions?.Invoke(); }
            catch (Exception e) { Debug.LogException(e); }
        }

        // 씬 열기를 감싼다(GameScenes.Transition).
        public static IEnumerator Around(IEnumerator load)
        {
            var transition = Current;
            Busy = true;
            try
            {
                if (transition != null) yield return transition.Cover();
                FireCovered();
                yield return load;
                if (transition != null) yield return transition.Reveal();
            }
            finally
            {
                transition?.Clear();
                Busy = false;
            }
        }

        // 씬을 바꾸지 않는 전환: 덮고 → 할 일(덮인 동안 다시 그리기 등) → 걷는다. 연출 대기열(GameView.Present)에 넣어 쓴다.
        public static IEnumerator Covered(Action whileCovered)
        {
            var transition = Current;
            Busy = true;
            try
            {
                if (transition != null) yield return transition.Cover();
                FireCovered();
                whileCovered?.Invoke();
                yield return null;
                if (transition != null) yield return transition.Reveal();
            }
            finally
            {
                transition?.Clear();
                Busy = false;
            }
        }
    }

    // 기본 전환: 겹침 층(GameScreens.Overlay — 월드와 모든 화면 위)에 검은 막을 깔고 투명도를 바꾼다. 막의 모양을 바꾸려면 테마 USS에서 클래스 story-curtain을 고친다.
    public sealed class FadeTransition : ISceneTransition
    {
        // DB(이야기 설정)를 읽지 못할 때의 값.
        public float CoverSeconds = 0.2f;
        public float RevealSeconds = 0.2f;
        public float Hold = 0.6f;

        VisualElement _curtain;
        float _coveredAt;
        const float Settle = 0.5f;       // 밝아지기 전에 프레임이 가벼워지기를 기다리는 한도(초)
        const float CalmFrame = 1f / 30f; // 이보다 짧으면 가벼운 프레임

        void Read()
        {
            var game = GBibleRuntime.Game;
            var settings = game != null ? StoryRules.Settings(game) : null;
            if (settings == null) return;
            CoverSeconds = settings.sceneFadeOut;
            Hold = settings.sceneBlack;
            RevealSeconds = settings.sceneFadeIn;
        }

        public IEnumerator Cover()
        {
            Remove();
            Read();
            var overlay = GameScreens.Overlay;
            if (overlay == null) yield break;
            _curtain = new VisualElement { name = "scene-curtain", pickingMode = PickingMode.Position };   // 덮인 동안 누름을 막는다
            _curtain.AddToClassList("story-curtain");
            _curtain.style.position = Position.Absolute;
            _curtain.style.left = 0;
            _curtain.style.top = 0;
            _curtain.style.right = 0;
            _curtain.style.bottom = 0;
            _curtain.style.backgroundColor = Color.black;
            _curtain.style.opacity = 0f;
            overlay.Add(_curtain);
            for (var t = 0f; t < 1f; t += Time.unscaledDeltaTime / Mathf.Max(0.01f, CoverSeconds))
            {
                if (_curtain == null) yield break;
                _curtain.style.opacity = Ease(t);
                yield return null;
            }
            if (_curtain != null) _curtain.style.opacity = 1f;
            _coveredAt = Time.realtimeSinceStartup;
        }

        public IEnumerator Reveal()
        {
            try
            {
                // 검은 화면 시간을 채운다(씬을 여는 시간 포함).
                while (_curtain != null && Time.realtimeSinceStartup - _coveredAt < Hold) yield return null;
                // 씬을 연 직후의 무거운 프레임(모델 · 셰이더 준비)이 밝아지는 구간과 겹치면 툭 밝아진다 —
                // 가벼운 프레임이 두 번 이어질 때까지 검은 채로 기다린다(길어도 Settle초).
                var settleFrom = Time.realtimeSinceStartup;
                for (var calm = 0; _curtain != null && calm < 2 && Time.realtimeSinceStartup - settleFrom < Settle;)
                {
                    yield return null;
                    calm = Time.unscaledDeltaTime <= CalmFrame ? calm + 1 : 0;
                }
                // 그래도 긴 프레임이 끼면 페이드가 건너뛰지 않게 한 프레임의 몫을 막는다.
                for (var t = 1f; t > 0f; t -= Mathf.Min(Time.unscaledDeltaTime, 0.1f) / Mathf.Max(0.01f, RevealSeconds))
                {
                    if (_curtain == null) yield break;
                    _curtain.style.opacity = Ease(t);
                    yield return null;
                }
            }
            finally
            {
                Remove();   // 멈춰도(예외 · 대기열 비우기) 검은 막이 남지 않게
            }
        }

        public void Clear() => Remove();

        void Remove()
        {
            _curtain?.RemoveFromHierarchy();
            _curtain = null;
        }

        static float Ease(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
    }
}
