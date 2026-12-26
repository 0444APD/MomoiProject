// 통합 모니터 › 크게 보기: 그림이나 영상 하나를 창 전체에 띄운다. 바탕 · × · Esc로 닫는다. 영상은 창 안에서 튼다(누르거나 스페이스로 멈추고 잇기 · 막대로 옮기기).
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Video;

namespace GBible.EditorTools
{
    public sealed class HubViewer : VisualElement
    {
        readonly string _path;
        readonly VisualElement _stage;
        Focusable _before;           // 닫으면 글 쓰던 자리로 돌아간다

        // from이 놓인 통합 모니터에 띄운다. 파일이 없고 받은 바이트만 있으면 bytes로 보인다.
        public static HubViewer Open(VisualElement from, string path, string name, byte[] bytes = null)
        {
            var root = from;
            while (root != null && !root.ClassListContains("hub")) root = root.parent;
            if (root == null) return null;
            if (bytes == null && !File.Exists(path)) { HubWindow.TellAll("파일이 없습니다: " + HubChat.Relative(path), true); return null; }
            root.Q<HubViewer>()?.Close();
            var viewer = new HubViewer(path, name, bytes) { _before = root.focusController?.focusedElement };
            root.Add(viewer);
            viewer.Query<Button>().ForEach(b => b.focusable = false);   // 스페이스 · Esc는 늘 이 화면이 받는다
            viewer.Focus();
            return viewer;
        }

        HubViewer(string path, string name, byte[] bytes)
        {
            _path = path;
            name = string.IsNullOrEmpty(name) ? Path.GetFileName(path) : name;
            AddToClassList("hub-viewer");
            focusable = true;
            var top = HubUi.Box("hub-viewer__top", HubUi.Text(name, "hub-grow hub-one"));
            if (path.Length > 0)
            {
                top.Add(HubUi.Button("기본 앱에서 열기", () => EditorUtility.OpenWithDefaultApp(path), "hub-button--quiet"));
                top.Add(HubUi.Button("폴더에서 보기", () => EditorUtility.RevealInFinder(path), "hub-button--quiet"));
            }
            top.Add(HubUi.Button("×", Close, "hub-viewer__x", "닫기(Esc)"));
            _stage = HubUi.Box("hub-viewer__stage");
            Add(top);
            Add(_stage);
            if (path.Length > 0 && HubSay.IsVideo(path)) RegisterCallback<AttachToPanelEvent>(_ => Play());
            else Still(path.Length > 0 && File.Exists(path) ? HubPicture.Whole(File.ReadAllBytes(path)) : HubPicture.Whole(bytes));
            this.AddManipulator(new Clickable(Close));
            RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode == KeyCode.Escape) Close();
                else if (e.keyCode == KeyCode.Space && _video != null) Toggle();
                else return;
                e.StopPropagation();
            });
            RegisterCallback<DetachFromPanelEvent>(_ => { Stop(); EditorApplication.delayCall += RemoveFromHierarchy; });   // 창을 옮겨 붙이면 닫는다
        }

        public void Close()
        {
            RemoveFromHierarchy();
            _before?.Focus();
        }

        // 원래 크기보다 키우지 않는다(작은 그림이 뭉개지지 않게).
        void Still(HubPicture picture)
        {
            if (picture == null) { _stage.Add(HubUi.Text("그림을 읽지 못했습니다.", "hub-dim")); return; }
            Fit(picture, picture.image.width, picture.image.height);
        }

        void Fit(Image screen, float width, float height)
        {
            screen.AddToClassList("hub-viewer__screen");
            screen.scaleMode = ScaleMode.ScaleToFit;
            (screen.style.width, screen.style.height) = (StyleKeyword.Null, StyleKeyword.Null);
            (screen.style.maxWidth, screen.style.maxHeight) = (width, height);
            _stage.Insert(0, screen);
        }

        // ── 영상 ──────────────────────────────────────────────
        // 게임이 꺼져 있으면 Unity가 영상을 돌리지 않으므로, 보는 동안만 한 번씩 돌게 한다. Unity가 뒤에 있으면 멈춘다.

        VideoPlayer _video;
        Image _screen;
        Label _time;
        VisualElement _done, _play, _pause;
        bool _going = true;
        double _asked, _next, _moved;
        long _frame = -1;

        void Play()
        {
            if (_video != null) return;
            _screen = new Image { pickingMode = PickingMode.Ignore };
            Fit(_screen, 1, 1);
            _play = HubUi.Icon("PlayButton", Toggle, "잇기(스페이스)");
            _pause = HubUi.Icon("PauseButton", Toggle, "멈추기(스페이스)");
            _done = HubUi.Box("hub-seek__done");
            var seek = HubUi.Box("hub-seek", HubUi.Box("hub-seek__line", _done));
            _time = HubUi.Text("", "hub-dim hub-viewer__time");
            Add(HubUi.Box("hub-viewer__bar", _play, _pause, seek, _time));
            seek.RegisterCallback<PointerDownEvent>(e => { seek.CapturePointer(e.pointerId); Seek(e.localPosition.x / seek.layout.width); e.StopPropagation(); });
            seek.RegisterCallback<PointerMoveEvent>(e => { if (seek.HasPointerCapture(e.pointerId)) Seek(e.localPosition.x / seek.layout.width); });
            seek.RegisterCallback<PointerUpEvent>(e => { seek.ReleasePointer(e.pointerId); e.StopPropagation(); });
            _stage.AddManipulator(new Clickable(Toggle));

            _video = EditorUtility.CreateGameObjectWithHideFlags("통합 모니터의 영상", HideFlags.HideAndDontSave, typeof(VideoPlayer)).GetComponent<VideoPlayer>();
            _video.playOnAwake = false;
            _video.isLooping = true;
            _video.source = VideoSource.Url;
            _video.url = Path.GetFullPath(_path);
            _video.renderMode = VideoRenderMode.APIOnly;
            _video.audioOutputMode = VideoAudioOutputMode.Direct;
            _video.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;   // 게임을 멈추거나 빠르게 돌려도 영상은 제 빠르기로
            _video.errorReceived += (_, why) => Fail(why);
            _video.Prepare();
            _asked = EditorApplication.timeSinceStartup;
            EditorApplication.update += Roll;
            AssemblyReloadEvents.beforeAssemblyReload += Stop;
            Marks();
        }

        void Roll()
        {
            var now = EditorApplication.timeSinceStartup;
            if (_video == null || now < _next) return;
            _next = now + 1 / 60.0;
            if (!_video.isPrepared)
            {
                if (now - _asked > 4 && UnityEditorInternal.InternalEditorUtility.isApplicationActive) { Fail(""); return; }
            }
            else if (_screen.image == null)
            {
                Fit(_screen, _video.width, _video.height);
                _screen.image = _video.texture;
                if (_going) _video.Play();
            }
            if (_going || !_video.isPrepared || now - _moved < 0.5) EditorApplication.QueuePlayerLoopUpdate();
            if (_video.frame == _frame) return;
            _frame = _video.frame;
            _screen.MarkDirtyRepaint();
            if (now - _moved > 0.5) Marks();
        }

        void Toggle()
        {
            if (_video == null) return;
            _going = !_going;
            if (_video.isPrepared) { if (_going) _video.Play(); else _video.Pause(); }
            Marks();
        }

        void Seek(float share)
        {
            if (_video == null || !_video.isPrepared) return;
            _moved = EditorApplication.timeSinceStartup;
            var to = Mathf.Clamp01(share) * _video.length;
            _video.time = to;
            Marks(to);
        }

        void Marks(double at = -1)
        {
            _play.Show(!_going);
            _pause.Show(_going);
            if (at < 0) at = Math.Max(0, _video.time);
            _done.style.width = Length.Percent(_video.length > 0 ? (float)(100 * at / _video.length) : 0);
            _time.text = $"{HubUi.Clock(at)} / {HubUi.Clock(_video.length)}";
        }

        // 여기서 틀 수 없는 영상(모르는 압축 방식 등)은 기본 앱에 맡긴다.
        void Fail(string why)
        {
            if (_video == null) return;
            Stop();
            if (why.Length > 0) Debug.Log("통합 모니터: 영상을 틀지 못했습니다.\n" + why);
            _stage.Clear();
            _stage.Add(HubUi.Text("이 영상은 여기서 재생되지 않습니다. 위의 '기본 앱에서 열기'를 눌러 주세요.", "hub-dim"));
            this.Q(className: "hub-viewer__bar")?.RemoveFromHierarchy();
        }

        void Stop()
        {
            EditorApplication.update -= Roll;
            AssemblyReloadEvents.beforeAssemblyReload -= Stop;
            if (_video != null) UnityEngine.Object.DestroyImmediate(_video.gameObject);
            _video = null;
        }
    }
}
