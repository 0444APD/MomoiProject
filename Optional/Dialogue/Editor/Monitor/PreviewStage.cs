// 연출 탭 미리보기의 무대: 게임의 무대(StoryStage)를 에디터의 미리보기 씬에 하나 두고, 미리보기가 부를 때마다 그 모습을 렌더 텍스처에 찍는다.
// 미리보기 씬은 열린 씬과 떨어져 있어(숨김 · 저장 안 함) 씬을 더럽히지 않는다. 미리보기가 여럿이어도 무대는 하나 — 그리기는 그 자리에서 끝난다(Render).
// 코드를 다시 읽기 전 · 에디터를 끌 때 무대와 미리보기 씬을 치운다.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GBible.Dialogue
{
    [InitializeOnLoad]
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class PreviewStage
    {
        static Scene _scene;
        static StoryStage _stage;

        static PreviewStage()
        {
            AssemblyReloadEvents.beforeAssemblyReload += Dispose;
            EditorApplication.quitting += Dispose;
        }

        // 그 순간의 모습을 텍스처에 찍는다. 찍지 못하면(무대를 만들 수 없음) 거짓.
        // beforeRender: 모습을 놓은 뒤 · 찍기 전에 부른다(영상 자막처럼 카메라에 붙여 함께 찍을 것).
        public static bool Draw(TweenFrame frame, RenderTexture target, System.Action<Camera> beforeRender = null)
        {
            if (frame?.State == null || target == null) return false;
            var stage = Ensure();
            if (stage == null) return false;
            var camera = stage.Camera;
            camera.targetTexture = target;   // 비율(화면 너비)을 텍스처에 맞춘 뒤 모습을 놓는다
            stage.Present(frame);
            beforeRender?.Invoke(camera);
            camera.Render();
            return true;
        }

        // 방금 찍은 화면의 한 점(0~1, 아래가 0) ↔ 배경 위의 자리(화면 자리). 미리보기에서 바닥 · 지평선을 찍고 그 표시를 그릴 때.
        public static bool ViewToBackground(Vector2 view, out Vector2 point)
        {
            point = default;
            return _stage != null && _stage.ViewToBackground(view, out point);
        }

        public static bool BackgroundToView(Vector2 point, out Vector2 view)
        {
            view = default;
            return _stage != null && _stage.BackgroundToView(point, out view);
        }

        // 그 텍스처를 지우기 전에 부른다 — 무대 카메라가 지워진 텍스처를 쥐고 있지 않게.
        public static void Release(RenderTexture target)
        {
            if (_stage != null && _stage.Camera != null && _stage.Camera.targetTexture == target) _stage.Camera.targetTexture = null;
        }

        static StoryStage Ensure()
        {
            if (_stage != null) return _stage;
            Dispose();
            _scene = EditorSceneManager.NewPreviewScene();
            _stage = StoryStage.CreateIsolated(_scene);
            return _stage;
        }

        static void Dispose()
        {
            if (_stage != null)
            {
                if (_stage.Camera != null) _stage.Camera.targetTexture = null;
                Object.DestroyImmediate(_stage.gameObject);
            }
            _stage = null;
            if (_scene.IsValid()) EditorSceneManager.ClosePreviewScene(_scene);
            _scene = default;
        }
    }
}
