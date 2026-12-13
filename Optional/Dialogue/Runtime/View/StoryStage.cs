// 게임 화면의 무대: 실행기가 프레임마다 주는 모습(TweenFrame)을 월드에 그린다 — 연출 탭의 미리보기와 같은 값이다.
// 원근 카메라 + 스프라이트: 인물 · 소품은 거리만큼 뒤에 서고, 카메라가 옮겨 가면 가까운 것이 더 움직인다(패럴랙스).
// 인물 크기: 스탠딩 그림을 크게(DB › 이야기 설정의 인물 키 · 발 높이 — 기본은 허벅지쯤부터 위가 보임) 세우고, 원근은 눈높이 선(= 지평선)을 중심으로 —
// 멀리 선 인물은 그 선 쪽으로 작아진다(같은 바닥에 선 사람은 거리와 상관없이 지평선이 몸의 같은 높이를 지난다).
// 화면 보정: 프로젝트가 무대 카메라에 자기 보정(색감 …)을 걸 수 있다(StageLook — 인물 그림의 재질도 거기서 받는다). 걸지 않으면 기본 스프라이트 그대로다.
// 키 차이: 그림 전체가 아니라 인물의 키(발 → 머리 꼭대기)를 맞춘다 — 캐릭터의 키(cm) ÷ 기준 키 × 인물 키, 그림 높이 = 그 키 ÷ 그림 속 키(DB › 캐릭터).
// 카툰 컷: 프레임 모양 그림이 마스크다 — 컷 안의 일러는 프레임 밖이 잘린다. 그림이 없는 것은 색 상자(ID마다 같은 색 — 미리보기와 같다)와 이름표로 그린다.
// 소리(배경 음악 · 효과음)는 GBible 오디오로, 이펙트 생성은 프리팹(없으면 자리용 불꽃 — 진행도로 그려 미리보기에도 보인다), 초점은 거리 차이만큼 흐리게(배경은 흐리지 않는다 — AI가 정함).
// 글상자 · 선택지는 대화 화면(Story/DialogueScreen)이 맡는다 — 무대는 그림과 '화면에서 어디에 있나'(TryGetScreenRect)만 맡는다.
// 프로젝트가 더한 그림은 무대 층(IStageLayer — Modules/Dialogue-Extend.md)이 그린다: 기본 그림 뒤에 층마다 그림판(LayerCanvas)을 주고 부르며, 미리보기 무대도 같다.
using System.Collections.Generic;
using System.Linq;
using GBible;
using GBible.Data;
using UnityEngine;

namespace GBible.Dialogue
{
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed class StoryStage : MonoBehaviour, IStoryStage
    {
        // 기준 평면(거리 0)에서 보이는 화면 높이(월드 단위). 화면 비율 좌표(0~1)는 이 길이로 바뀐다.
        const float ViewHeight = 10f;
        const float FieldOfView = 30f;
        // 거리 1만큼 멀어지면 1 / (1 + 0.12)배로 보인다(연출 탭 미리보기와 같은 비율).
        const float DepthShrink = 0.12f;
        // 배경이 서는 거리와, 카메라가 옮겨 가도 가장자리가 보이지 않게 덮는 배수.
        const float BackgroundDepth = 12f;
        const float BackgroundCover = 1.35f;
        // 화면에 붙는 것(풀일러 · 어둡게 · 번쩍임 · 레터박스 · 배경 이름)이 서는 카메라 앞 거리.
        const float OverlayDistance = 1f;
        // 인물(스탠딩)의 키 · 발 높이 · 눈높이는 DB › 이야기 설정(Look). 그림이 없는 인물 상자의 너비는 키에 이 비율을 곱한다. 프레임 테두리(화면 높이 비율).
        const float ActorBoxAspect = 0.38f;
        const float FrameEdge = 0.012f;
        // 이름표 한 줄의 높이(화면 높이 비율).
        const float LabelHeight = 0.028f;
        const int LabelFontSize = 64;
        // 표정이 겹쳐 바뀔 때 앞 표정이 빠지는 마지막 구간(새 표정의 진행도 1 - 이 값부터 1까지). 길이는 DB(이야기 설정 · 표정 노드)가 정하고, 이것은 그리는 방식이다.
        const float OldExpressionTail = 0.1f;

        // 그리는 순서(sortingOrder). 배경은 GBible 규칙대로 -100. 인물 · 소품은 0부터(먼 것이 아래), 프레임마다 20칸(프레임 · 컷 안의 일러 · 이름표).
        const int BackgroundOrder = -100;
        const int IllustrationOrder = 500;
        const int FrameOrder = 1000;
        const int FrameBand = 20;
        const int DimOrder = 3000;
        const int FlashOrder = 3100;
        const int LetterboxOrder = 3200;
        const int CaptionOrder = 3300;

        // 초점: 거리 1만큼 떨어질 때 흐림(월드 길이)과 가장 큰 흐림.
        const float FocusBlurPerDepth = 0.05f;
        const float FocusBlurMax = 0.32f;
        // 자리용 불꽃(이펙트 생성에 프리팹이 없을 때): 조각 수 · 퍼지는 반지름(화면 높이 비율).
        const int BurstPieces = 8;
        const float BurstRadius = 0.09f;

        static readonly Color EmptyColor = new Color(0.11f, 0.12f, 0.14f);
        static readonly Color FrameFill = new Color(0.32f, 0.33f, 0.36f);

        sealed class Figure
        {
            public Transform Root;
            public SpriteRenderer Body;
            // 표정이 겹쳐 바뀌는 동안 Body 밑에 깔리는 앞 표정. 처음 쓸 때 만든다.
            public SpriteRenderer Under;
            public SpriteRenderer Border;
            public SpriteMask Mask;
            public TextMesh Label;
            public MeshRenderer LabelRenderer;
            public Material Plain;
            // 인물: Plain · 흐림이 인물 재질(스텐실 표시 128)이다.
            public bool Character;
        }

        readonly Dictionary<string, Figure> _figures = new Dictionary<string, Figure>();
        readonly HashSet<string> _seen = new HashSet<string>();
        readonly List<string> _gone = new List<string>();
        readonly List<Vector3Int> _standing = new List<Vector3Int>();
        readonly List<float> _depths = new List<float>();
        readonly List<int> _cuts = new List<int>();
        // 이번에 그린 카툰 프레임 ID → 그 프레임의 그리는 순서 첫 칸(층의 FrameOrder).
        readonly Dictionary<string, int> _frameOrders = new Dictionary<string, int>();

        Camera _camera;
        // 프로젝트의 화면 보정(StageLook.NewGrade — 없으면 null).
        IStageGrade _tone;
        Transform _world;
        // 지금 그리는 프레임(흔들기 · 흐림을 그리는 쪽이 읽는다).
        TweenFrame _now;
        Figure _background;
        Figure _illustration;
        SpriteRenderer _dim;
        SpriteRenderer _flash;
        SpriteRenderer _upper;
        SpriteRenderer _lower;
        Figure _caption;
        // 카메라에서 기준 평면까지, 거리 1의 월드 길이.
        float _baseDistance;
        float _depthUnit;

        static Sprite _white;
        static Font _font;
        static Material _blur;
        MaterialPropertyBlock _block;
        bool _hasFocus;
        float _focusDepth;
        // 카메라가 대상을 늦게 따라가기: 앞 프레임의 시계 · 맞춘 대상 · 그때 가려던 구도와 실제로 놓은 구도, 그 빠르기.
        // 구도가 바뀌는 동안(카메라 노드)에는 뒤처져 있던 만큼(_turnLag)을 그 사이에 좁힌다.
        bool _cameraSeen, _cameraTurning;
        float _cameraClock, _cameraZoom, _cameraAimZoom, _cameraZoomSpeed, _turnLagZoom;
        string _cameraTarget = "";
        Vector3 _cameraPlace, _cameraAim, _cameraSpeed, _turnLag;
        // 시계가 이보다 크게 건너뛰면(넘기기 · 막대를 끌기) 따라가지 않고 그 구도에 바로 놓는다.
        const float FollowBreak = 0.25f;
        AudioClip _music;
        bool _isolated;

        public Camera Camera => _camera;

        // 그려도 되나(StoryDriver가 이야기 씬에서만 켠다 — 타이틀 · 전투로 나가 있는 동안은 장면이 살아 있어도 보이지 않는다).
        public bool Allowed { get; set; } = true;
        // 소리 · 이펙트 프리팹을 내나(연출 탭 미리보기는 끈다).
        public bool LiveOutput { get; set; } = true;

        // 무대를 만든다(꺼진 채 — 첫 모습을 받으면 켜진다). StoryDriver.Attach가 부른다.
        public static StoryStage Create(bool persistent = true)
        {
            var root = new GameObject("[무대]");
            if (persistent) DontDestroyOnLoad(root);
            var stage = root.AddComponent<StoryStage>();
            stage.Build();
            root.SetActive(false);
            return stage;
        }

        // 에디터 미리보기용 무대(연출 탭): 따로 떨어진 씬(미리보기 씬)에 숨김 · 저장 안 함으로 만든다 — 열린 씬을 건드리지 않고,
        // 카메라는 그 씬만 그린다(Render로 렌더 텍스처에). 소리 · 이펙트 프리팹은 내지 않는다(LiveOutput 끔).
        public static StoryStage CreateIsolated(UnityEngine.SceneManagement.Scene scene)
        {
            var root = new GameObject("[무대 미리보기]") { hideFlags = HideFlags.HideAndDontSave };
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
            var stage = root.AddComponent<StoryStage>();
            stage._isolated = true;
            stage.LiveOutput = false;
            stage.Build();
            stage._camera.scene = scene;
            stage._camera.enabled = false;   // 스스로 그리지 않는다 — 미리보기가 Render로 부른다
            root.SetActive(false);
            return stage;
        }

        // 아이 오브젝트: 부모의 숨김 플래그를 이어받는다(미리보기 무대의 것은 씬에 보이지도 저장되지도 않게).
        static GameObject Child(string name, Transform parent)
        {
            var made = new GameObject(name) { hideFlags = parent.gameObject.hideFlags };
            made.transform.SetParent(parent, false);
            return made;
        }

        void OnDestroy() => _tone?.Dispose();

        // 떨어진 무대(미리보기)는 바로 지운다 — 곧바로 Render로 찍으므로, 프레임 끝에 지우면 사라진 것이 한 번 더 찍힌다.
        void Discard(Object target)
        {
            if (target == null) return;
            if (Application.isPlaying && !_isolated) Destroy(target);
            else DestroyImmediate(target);
        }

        // 그림이 없는 것의 색: ID마다 같은 색(연출 탭 미리보기도 이것을 쓴다).
        public static Color ColorOf(string id)
        {
            var hash = 0;
            foreach (var letter in id ?? "") hash = hash * 31 + letter;
            return Color.HSVToRGB(Mathf.Abs(hash % 360) / 360f, 0.38f, 0.92f);
        }

        static Sprite White
        {
            get
            {
                if (_white != null) return _white;
                var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false) { name = "무대 색 상자", hideFlags = HideFlags.DontSave };
                var pixels = new Color32[16];
                for (var i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
                texture.SetPixels32(pixels);
                texture.Apply();
                _white = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
                _white.name = "무대 색 상자";
                _white.hideFlags = HideFlags.DontSave;
                return _white;
            }
        }

        // 이름표 글꼴: 그림이 없을 때만 쓰는 임시 표시라 운영체제 글꼴을 빌린다.
        // 플레이를 끝내도 남긴다(DontSave) — 에디터의 미리보기 무대가 플레이를 넘어 같은 글꼴을 쓴다(지워지면 글자가 분홍 네모).
        static Font LabelFont
        {
            get
            {
                if (_font != null && _font.material != null) return _font;
                _font = Font.CreateDynamicFontFromOSFont(new[] { "Apple SD Gothic Neo", "AppleSDGothicNeo-Regular", "Malgun Gothic", "Noto Sans CJK KR", "Arial" }, LabelFontSize);
                _font.hideFlags = HideFlags.DontSave;
                if (_font.material != null) _font.material.hideFlags = HideFlags.DontSave;
                return _font;
            }
        }

        void Build()
        {
            _baseDistance = ViewHeight * 0.5f / Mathf.Tan(FieldOfView * 0.5f * Mathf.Deg2Rad);
            _depthUnit = DepthShrink * _baseDistance;

            var eye = Child("카메라", transform);
            eye.transform.localPosition = new Vector3(0f, 0f, -_baseDistance);
            _camera = eye.AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = EmptyColor;
            _camera.orthographic = false;
            _camera.fieldOfView = FieldOfView;
            _camera.nearClipPlane = 0.05f;
            _camera.farClipPlane = 1000f;
            // 장면이 열린 동안 씬의 카메라 위에 그린다(장면이 끝나면 무대가 꺼져 씬의 카메라가 다시 보인다).
            _camera.depth = 10f;
            _tone = StageLook.NewGrade?.Invoke(_camera);

            _world = Child("월드", transform).transform;
            _background = NewFigure("배경", _world);
            _background.Body.sortingOrder = BackgroundOrder;
            _illustration = NewFigure("풀일러", eye.transform);
            _illustration.Body.sortingOrder = IllustrationOrder;
            _dim = Overlay("어둡게", DimOrder);
            _flash = Overlay("번쩍임", FlashOrder);
            _upper = Overlay("레터박스 위", LetterboxOrder);
            _lower = Overlay("레터박스 아래", LetterboxOrder);
            _caption = NewFigure("배경 이름", eye.transform);
            _caption.Body.enabled = false;
        }

        Figure NewFigure(string name, Transform parent)
        {
            var root = Child(name, parent).transform;
            var body = Child("그림", root).AddComponent<SpriteRenderer>();
            return new Figure { Root = root, Body = body, Plain = body.sharedMaterial };
        }

        SpriteRenderer Overlay(string name, int order)
        {
            var overlay = Child(name, _camera.transform).AddComponent<SpriteRenderer>();
            overlay.sprite = White;
            overlay.sortingOrder = order;
            overlay.enabled = false;
            return overlay;
        }

        // ── 실행기와의 약속(IStoryStage) ─────────────────────────

        public void Present(TweenFrame frame)
        {
            if (this == null || frame?.State == null) return;
            if (!Allowed)
            {
                Silence();
                if (gameObject.activeSelf) gameObject.SetActive(false);
                return;
            }
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            var state = frame.State;
            var width = ViewHeight * _camera.aspect;
            _seen.Clear();
            _now = frame;
            _hasFocus = state.TryGetFocusDepth(out _focusDepth);
            // 초점 대상이 바닥 자리에 선 인물이면 그 자리의 거리로 맞춘다(자료의 거리 칸에는 바닥 자리가 없다).
            var focused = _hasFocus ? state.Actor(state.FocusTargetId) : null;
            if (focused != null) _focusDepth = StandOf(state, focused).Depth;

            PlaceCamera(frame, state, width);
            DrawBackground(state, width);
            DrawStanding(frame, state, width);
            DrawFrames(state, width);
            DrawOverlays(frame, state);
            DrawBursts(frame, state, width);
            PlayOnce(frame, state, width);
            DrawLayers(frame);

            _gone.Clear();
            foreach (var key in _figures.Keys)
                if (!_seen.Contains(key))
                    _gone.Add(key);
            foreach (var key in _gone)
            {
                if (_figures[key].Root != null) Discard(_figures[key].Root.gameObject);
                _figures.Remove(key);
            }
        }

        // 글상자 · 선택지는 대화 화면이 그린다(아직 없다). 무대는 그림만 맡는다.
        public void ShowLine(LineNode line, string speakerName, string text)
        {
        }

        public void SetVisibleCharacters(int count)
        {
        }

        public void ShowChoices(ChoiceNode node, IReadOnlyList<StoryChoice> choices)
        {
        }

        public void Hide()
        {
            if (this != null) gameObject.SetActive(false);
        }

        // 무대를 떠날 때(이야기 씬 밖으로): 장면의 배경 음악을 멈춘다. 돌아오면 모습의 배경 음악으로 다시 맞춘다.
        public void Silence()
        {
            if (_music == null) return;
            if (LiveOutput) GameAudio.StopBgm();
            _music = null;
        }

        // ── 화면에서의 자리(대화 화면 · 선택지가 무대 위의 것에 칸을 맞출 때) ──

        // 그 인물 · 소품이 지금 화면에서 차지하는 네모(픽셀, 왼쪽 아래가 원점). 무대에 없거나 보이지 않으면 거짓.
        public bool TryGetScreenRect(string id, out Rect rect)
        {
            rect = default;
            if (this == null || !gameObject.activeInHierarchy || string.IsNullOrEmpty(id)) return false;
            if (!_figures.TryGetValue("a:" + id, out var figure) && !_figures.TryGetValue("p:" + id, out figure)) return false;
            if (figure.Root == null || figure.Body == null || figure.Body.sprite == null || figure.Body.color.a <= 0.01f) return false;
            return Project(figure.Body.bounds, out rect);
        }

        // 배경 위 지점(화면 비율 0~1, 아래가 0 — '화면 자리'와 같다)이 지금 화면에서 차지하는 네모. 배경 평면에 붙어 카메라를 따라 움직인다.
        public bool TryGetHotspotRect(Rect hotspot, out Rect rect)
        {
            rect = default;
            if (this == null || !gameObject.activeInHierarchy) return false;
            var width = ViewHeight * _camera.aspect;
            var z = BackgroundDepth * _depthUnit;
            var grow = (_baseDistance + z) / _baseDistance;
            var min = _world.TransformPoint(new Vector3((hotspot.xMin - 0.5f) * width * grow, (hotspot.yMin - 0.5f) * ViewHeight * grow, z));
            var max = _world.TransformPoint(new Vector3((hotspot.xMax - 0.5f) * width * grow, (hotspot.yMax - 0.5f) * ViewHeight * grow, z));
            return Project(new Bounds((min + max) * 0.5f, max - min), out rect);
        }

        // 지금 화면의 한 점(0~1, 아래가 0)이 가리키는 배경 위의 자리(화면 자리 — 기준 카메라에서 본 비율). 배경 평면에서 잰다(미리보기에서 바닥 · 지평선을 찍을 때).
        public bool ViewToBackground(Vector2 view, out Vector2 point)
        {
            point = default;
            if (this == null || _camera == null) return false;
            var ray = _camera.ViewportPointToRay(new Vector3(view.x, view.y, 0f));
            var origin = _world.InverseTransformPoint(ray.origin);
            var direction = _world.InverseTransformDirection(ray.direction);
            var z = BackgroundDepth * _depthUnit;
            if (direction.z <= 0.0001f) return false;
            var hit = origin + direction * ((z - origin.z) / direction.z);
            var grow = (_baseDistance + z) / _baseDistance;
            point = new Vector2(0.5f + hit.x / (ViewHeight * _camera.aspect * grow), 0.5f + hit.y / (ViewHeight * grow));
            return true;
        }

        // 배경 위의 자리가 지금 화면에서 보이는 곳(0~1, 아래가 0).
        public bool BackgroundToView(Vector2 point, out Vector2 view)
        {
            view = default;
            if (this == null || _camera == null) return false;
            var z = BackgroundDepth * _depthUnit;
            var grow = (_baseDistance + z) / _baseDistance;
            var seen = _camera.WorldToViewportPoint(_world.TransformPoint(new Vector3((point.x - 0.5f) * ViewHeight * _camera.aspect * grow, (point.y - 0.5f) * ViewHeight * grow, z)));
            view = new Vector2(seen.x, seen.y);
            return seen.z > 0f;
        }

        bool Project(Bounds bounds, out Rect rect)
        {
            rect = default;
            var lo = new Vector2(float.MaxValue, float.MaxValue);
            var hi = new Vector2(float.MinValue, float.MinValue);
            for (var i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? bounds.min.x : bounds.max.x, (i & 2) == 0 ? bounds.min.y : bounds.max.y, (i & 4) == 0 ? bounds.min.z : bounds.max.z);
                var point = _camera.WorldToScreenPoint(corner);
                if (point.z <= 0f) return false;
                lo = Vector2.Min(lo, point);
                hi = Vector2.Max(hi, point);
            }
            rect = Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
            return true;
        }

        // ── 그리기 ───────────────────────────────────────────────

        // 카메라: 옮김(화면 비율 · 앞뒤는 거리 단위) 또는 맞춘 대상 · 확대(화각을 좁힌다) · 화면 흔들기(진행 중인 한 번짜리 효과).
        void PlaceCamera(TweenFrame frame, StageState state, float width)
        {
            CameraPose(state, width, out var place, out var zoom);
            var aim = place;
            var aimZoom = zoom;
            var target = state.cameraTarget ?? "";
            var step = frame.Clock - _cameraClock;
            // 앞 프레임에서 이어지는가(같은 대상을 보고 있었고 시계가 조금 흘렀다) · 같은 순간을 다시 그리는가(멈춰 둔 미리보기).
            var flowing = _cameraSeen && target == _cameraTarget && step > 0f && step < FollowBreak;
            var still = _cameraSeen && target == _cameraTarget && step == 0f;
            // 카메라 노드가 도는 중이면 앞 구도에서 끝 구도로 간다(대상이 바뀌어도 미끄러지듯).
            TweenLive turning = null;
            foreach (var moving in frame.Moving)
                if (moving.Clip.Node is CameraEffect)
                    turning = moving;
            if (turning != null)
            {
                CameraPose(turning.Before, width, out var fromPlace, out var fromZoom);
                CameraPose(turning.After, width, out var toPlace, out var toZoom);
                if (!_cameraTurning)
                {
                    // 대상을 따라가느라 뒤처져 있었으면 그 자리에서 출발한다(튀지 않게).
                    var lagging = _cameraSeen && step >= 0f && step < FollowBreak;
                    _turnLag = lagging ? _cameraPlace - fromPlace : Vector3.zero;
                    _turnLagZoom = lagging ? _cameraZoom - fromZoom : 0f;
                }
                var left = 1f - Mathf.Clamp01(turning.Eased);
                place = Vector3.LerpUnclamped(fromPlace, toPlace, turning.Eased) + _turnLag * left;
                zoom = Mathf.LerpUnclamped(fromZoom, toZoom, turning.Eased) + _turnLagZoom * left;
                _cameraSpeed = Vector3.zero;
                _cameraZoomSpeed = 0f;
            }
            else if (target.Length > 0 && Look.cameraFollowTime > 0f && flowing)
            {
                // 대상이 움직이면 조금 늦게, 부드럽게 따라간다. 멎으면 그 구도에 닿는다.
                place = Vector3.SmoothDamp(_cameraPlace, aim, ref _cameraSpeed, Look.cameraFollowTime, Mathf.Infinity, step);
                zoom = Mathf.SmoothDamp(_cameraZoom, aimZoom, ref _cameraZoomSpeed, Look.cameraFollowTime, Mathf.Infinity, step);
            }
            else if (target.Length > 0 && still && (aim - _cameraAim).sqrMagnitude < 1e-8f && Mathf.Abs(aimZoom - _cameraAimZoom) < 1e-5f)
            {
                place = _cameraPlace;
                zoom = _cameraZoom;
            }
            else
            {
                _cameraSpeed = Vector3.zero;
                _cameraZoomSpeed = 0f;
            }
            _cameraSeen = true;
            _cameraTurning = turning != null;
            _cameraClock = frame.Clock;
            _cameraTarget = target;
            _cameraAim = aim;
            _cameraAimZoom = aimZoom;
            _cameraPlace = place;
            _cameraZoom = zoom;
            var shake = ShakeOf(frame, null);
            zoom = Mathf.Max(0.1f, zoom);
            _camera.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(FieldOfView * 0.5f * Mathf.Deg2Rad) / zoom) * Mathf.Rad2Deg;
            _camera.transform.localPosition = new Vector3(place.x + shake.x, place.y + shake.y, -_baseDistance + place.z);
        }

        // 그 모습의 카메라 구도: 자리(월드 — 가로 · 세로 · 앞뒤)와 확대. 대상에 맞췄으면 그 대상의 지금 자리를 읽는다(대상이 움직이면 따라간다).
        void CameraPose(StageState state, float width, out Vector3 place, out float zoom)
        {
            var raw = state.CameraPosition;
            place = new Vector3(raw.x * width, raw.y * ViewHeight, raw.z * _depthUnit);
            zoom = Mathf.Max(0.1f, state.cameraZoom);
            if (string.IsNullOrEmpty(state.cameraTarget)) return;
            var framing = state.cameraFraming;
            // 화면 세로에 담는 몫: 온몸은 여유를 두고 전부, 상반신은 위쪽 절반 남짓, 얼굴은 머리 둘레.
            var up = framing == CameraFraming.Whole ? 0.5f : framing == CameraFraming.Face ? 0.9f : 0.75f;
            var share = framing == CameraFraming.Whole ? 1.2f : framing == CameraFraming.Face ? 0.32f : 0.6f;
            if (!TargetPoint(state, state.cameraTarget, width, up, out var point, out var tall)) return;
            place = new Vector3(point.x, point.y, 0f);
            if (framing != CameraFraming.Custom && tall > 0f)
            {
                // 화면보다 큰 대상의 온몸은 배경이 덮는 데까지만 물러난다(더 물러나면 배경 밖이 보인다).
                var grow = (_baseDistance + point.z) / _baseDistance;
                zoom = Mathf.Clamp(ViewHeight * grow / (tall * share), 1f / BackgroundCover, 8f);
            }
            // 대상에 맞춘 카메라는 배경 밖을 비추지 않는다: 배경이 덮는 데까지만 옆 · 위아래로 간다(확대할수록 더 멀리).
            var far = (_baseDistance + BackgroundDepth * _depthUnit) / _baseDistance;
            var room = Mathf.Max(0f, BackgroundCover - 1f / zoom) * far * 0.5f;
            place.x = Mathf.Clamp(place.x, -room * width, room * width);
            place.y = Mathf.Clamp(place.y, -room * ViewHeight, room * ViewHeight);
        }

        // 그 모습에서 대상(인물 · 소품 · 카툰 컷 · 컷 안의 일러)의 한 점(월드)과 키(월드). up = 대상의 키에서 그 점의 높이(0 = 바닥, 1 = 꼭대기).
        // 그려진 것이 아니라 자료에서 셈한다 — 앞 · 끝 모습(아직 그리지 않은 것)의 자리도 읽을 수 있다. 무대에 없으면 거짓.
        bool TargetPoint(StageState state, string id, float width, float up, out Vector3 point, out float tall)
        {
            point = Vector3.zero;
            tall = 0f;
            var it = StageTarget.Find(state, id);
            if (it.Actor != null)
            {
                var stand = StandOf(state, it.Actor);
                var look = Look;
                var size = it.Actor.scale * stand.Place * stand.Shrink;
                tall = BodyHeight(it.Actor.id) * size;
                var feet = (stand.RootY - 0.5f) * ViewHeight * stand.Place - (look.eyeLevel - look.standingFeet) * ViewHeight * size;
                point = new Vector3((stand.X - 0.5f) * width * stand.Place, feet + tall * up, stand.Z);
                return true;
            }
            if (it.Prop != null)
            {
                var z = DepthZ(state.DepthOf(it.Prop));
                var grow = (_baseDistance + z) / _baseDistance;
                tall = it.Prop.size * ViewHeight * it.Prop.scale;
                point = new Vector3((it.Prop.x - 0.5f) * width * grow, (it.Prop.y - 0.5f) * ViewHeight * grow + tall * (up - 0.5f), z);
                return true;
            }
            var cut = it.Frame ?? it.Owner;
            if (cut == null) return false;
            tall = cut.size * ViewHeight * cut.scale;
            point = new Vector3((cut.x - 0.5f) * width, (cut.y - 0.5f) * ViewHeight + tall * (up - 0.5f), 0f);
            return true;
        }

        // 진행 중인 흔들기 가운데 그 대상의 것을 모은 자리(월드). id가 null이면 화면 전체의 것.
        Vector2 ShakeOf(TweenFrame frame, string id)
        {
            var sum = Vector2.zero;
            if (frame == null) return sum;
            foreach (var live in frame.Live)
            {
                if (!(live.Clip.Node is ShakeEffect shaking)) continue;
                if (id == null ? shaking.shakeActor : !shaking.shakeActor || Resolve(live, shaking.actor) != id) continue;
                sum += shaking.At(frame.Time, live.Progress) * ViewHeight;
            }
            return sum;
        }

        // 흐림 노드가 그 대상에 건 흐림(0~1). 화면 전체에 건 것과 그 대상에 건 것 가운데 센 쪽.
        float BlurOf(string id)
        {
            var state = _now?.State;
            if (state == null) return 0f;
            var whole = state.Custom(BlurKey)?.number ?? 0f;
            var own = string.IsNullOrEmpty(id) ? 0f : state.Custom(BlurKey + ":" + id)?.number ?? 0f;
            return Mathf.Clamp01(Mathf.Max(whole, own));
        }

        // 흐림 노드가 적는 프로젝트 값의 이름("blur" = 화면 전체, "blur:대상" = 그 대상)과, 세기 1일 때의 흐림(화면 높이 비율).
        public const string BlurKey = "blur";
        const float EffectBlurMax = 0.045f;

        void DrawBackground(StageState state, float width)
        {
            var sprite = state.backgroundSprite;
            var id = state.background ?? "";
            var shown = sprite != null || id.Length > 0;
            _background.Root.gameObject.SetActive(shown);
            // 화면 보정: 배경 그림이 있을 때만(그림이 없으면 끔 — 자리용 색 상자는 보정하지 않는다).
            _tone?.Set(sprite != null);
            if (!shown) return;
            var z = BackgroundDepth * _depthUnit;
            var grow = (_baseDistance + z) / _baseDistance * BackgroundCover;
            _background.Root.localPosition = new Vector3(0f, 0f, z);
            if (sprite != null)
            {
                Cover(_background.Body, sprite, width * grow, ViewHeight * grow);
                _background.Body.color = Color.white;
                // 화면 전체에 건 흐림은 배경도 흐린다.
                Soften(_background, BlurOf(null) * EffectBlurMax * ViewHeight * grow, ViewHeight * grow);
            }
            else
            {
                Box(_background.Body, width * grow, ViewHeight * grow, false);
                _background.Body.color = Shade(ColorOf(id), 0.45f, 1f);
            }
        }

        // 인물 · 소품: 거리가 먼 것부터 아래에(같은 거리면 소품이 아래 — 미리보기와 같다).
        void DrawStanding(TweenFrame frame, StageState state, float width)
        {
            _standing.Clear();
            _depths.Clear();
            for (var i = 0; i < state.actors.Count; i++)
            {
                _standing.Add(new Vector3Int(1, i, _standing.Count));
                _depths.Add(StandOf(state, state.actors[i]).Depth);
            }
            for (var i = 0; i < state.props.Count; i++)
            {
                _standing.Add(new Vector3Int(0, i, _standing.Count));
                _depths.Add(state.DepthOf(state.props[i]));
            }
            _standing.Sort((a, b) =>
            {
                var depth = _depths[b.z].CompareTo(_depths[a.z]);
                if (depth != 0) return depth;
                return a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y);
            });
            for (var rank = 0; rank < _standing.Count; rank++)
            {
                var entry = _standing[rank];
                if (entry.x == 1) DrawActor(frame, state, state.actors[entry.y], rank * 2, width);
                else DrawProp(state, state.props[entry.y], rank * 2, width);
            }
        }

        // 거리만큼 뒤에 세운다: 화면 비율 자리가 기준 카메라에서 같은 자리로 보이게 옮기고, 크기는 그대로 둬서 멀수록 작게 보인다.
        float DepthZ(float depth) => Mathf.Max(depth * _depthUnit, -_baseDistance * 0.8f);

        // 인물이 선 자리. 원근은 지평선 하나로 셈한다: 같은 바닥에 선 것은 멀어진 배율만큼 지평선 쪽으로 작아진다.
        //   X · RootY = 기준 카메라에서 본 뿌리(눈높이 점)의 화면 자리, Shrink = 보이는 크기의 비(1 = 앞에 선 크기),
        //   Place = 실제로 세우는 곳의 멀어진 배율 · Z = 그 깊이, Depth = 거리 단위로 고친 값(앞뒤 순서 · 초점 흐림).
        // 바닥을 딛고 선 인물은 배경 평면에 세우고 크기로 맞춘다(StandPlace) — 배경에 붙어 카메라가 움직여도 발이 그려진 바닥에서 미끄러지지 않는다.
        struct Stand
        {
            public float X, RootY, Shrink, Place, Z, Depth;
        }

        // 지평선에 닿을 만큼 먼 자리는 이 배율에서 멎는다(크기 4%).
        const float FloorGrowMax = 25f;

        // 그 모습의 지평선 높이(화면 자리의 세로): 배경 노드가 직접 적었으면 그 값, 아니면 그 그림의 DB › 대화 배경 값, 그것도 없으면 이야기 설정의 눈높이.
        // aspect = 화면의 가로 ÷ 세로(그림이 화면을 덮는 방식이 여기에 달렸다).
        public static float HorizonOf(StageState state, float aspect) =>
            state != null && state.horizon >= 0f ? state.horizon : HorizonOf(state?.backgroundSprite, aspect);

        public static float HorizonOf(Sprite picture, float aspect)
        {
            var data = PictureOf(picture);
            return data != null ? PictureToScreen(data.horizon, picture, aspect) : Look.eyeLevel;
        }

        // 그림 안의 높이(0 = 그림 아래 끝, 1 = 위 끝) → 화면 자리의 세로. 배경은 화면보다 BackgroundCover배 크게, 그림의 비율이 화면보다 좁으면 가로에 맞춰 덮는다(Cover).
        public static float PictureToScreen(float height, Sprite picture, float aspect)
        {
            var size = picture != null ? picture.bounds.size : Vector3.zero;
            var own = size.x > 0f && size.y > 0f ? size.x / size.y : aspect;
            return 0.5f + (height - 0.5f) * BackgroundCover * Mathf.Max(1f, aspect / own);
        }

        // 그 그림의 DB › 대화 배경 항목(없으면 null). 에디터에서는 DB를 고치는 대로 따라가게 1초에 한 번까지 다시 읽는다.
        static readonly Dictionary<Sprite, StoryBackgroundData> _pictures = new Dictionary<Sprite, StoryBackgroundData>();
        static float _picturesReadAt = -10f;
        static bool _picturesRead;

        public static StoryBackgroundData PictureOf(Sprite picture)
        {
            if (picture == null) return null;
            var now = Time.realtimeSinceStartup;
            if ((!_picturesRead || Application.isEditor) && now - _picturesReadAt >= 1f)
            {
                _picturesReadAt = now;
                var database = GameDatabase.Load();
                if (database != null)
                {
                    _pictures.Clear();
                    foreach (var one in database.All<StoryBackgroundData>())
                        if (one != null && one.picture != null)
                            _pictures[one.picture] = one;
                    _picturesRead = true;
                }
            }
            return _pictures.TryGetValue(picture, out var found) ? found : null;
        }

        // 바닥에 선 인물의 발에서 지평선까지의 높이(화면 높이 비율 — 앞에 선 크기의 인물로 쳐서). 그림을 그린 눈높이(cm)가 있으면 그 키만큼,
        // 없으면 앞에 선 인물의 발 높이에서 지평선까지(앞에 선 자리와 그려진 바닥이 한 땅이라고 본다).
        public static float FloorDrop(float horizon, float feet, float eyeHeight, float standingHeight, float referenceHeight) =>
            eyeHeight > 0f ? standingHeight * eyeHeight / Mathf.Max(referenceHeight, 1f) : horizon - feet;

        // 바닥의 그 높이(화면 자리의 세로)를 딛고 선 인물이 앞에 선 크기보다 몇 배 작아 보이나(= 몇 배 먼가):
        // 바닥 위의 점은 멀수록 지평선에 다가가고, 지평선까지 남은 높이가 거리에 반비례한다 → drop(발에서 지평선까지 — FloorDrop) ÷ (지평선 − 딛는 높이).
        // 보이는 크기는 그 역수. 지평선에 닿거나 넘는 자리는 FloorGrowMax에서 멎는다.
        public static float FloorGrow(float horizon, float drop, float ground)
        {
            if (drop <= 0f) return 1f;
            return Mathf.Clamp(drop / Mathf.Max(horizon - ground, drop / FloorGrowMax), 0.2f, FloorGrowMax);
        }

        // 실제로 세우는 곳의 멀어진 배율: 바닥을 딛고 선 인물은 늘 배경 평면에(가깝든 멀든 — 카메라가 움직여도 발이 그려진 바닥에서 어긋나지 않는다),
        // 앞에 선 인물은 제 거리에(배경 평면까지만). 보이는 크기는 그 차이만큼 키우거나 줄여 맞춘다.
        public static float StandPlace(bool grounded, float grow)
        {
            const float far = 1f + BackgroundDepth * DepthShrink;
            return grounded ? far : Mathf.Min(grow, far);
        }

        // 땅 위의 곧은 길로 k(0~1)만큼 간 자리: 가로(화면 자리)와 멀어진 배율. 땅에서 고르게 잇는다 — 화면에서는 가까울수록 빠르고 멀수록 느리며, 길은 화면에서도 곧다.
        public static void FloorWalk(float fromX, float fromGrow, float toX, float toGrow, float k, out float x, out float grow)
        {
            k = Mathf.Clamp01(k);
            grow = Mathf.Lerp(fromGrow, toGrow, k);
            x = 0.5f + Mathf.Lerp((fromX - 0.5f) * fromGrow, (toX - 0.5f) * toGrow, k) / grow;
        }

        Stand StandOf(StageState state, ActorState actor)
        {
            var look = Look;
            var horizon = HorizonOf(state, _camera != null ? _camera.aspect : 16f / 9f);
            // 발에서 지평선까지: 앞에 선 인물은 제 발 높이에서, 바닥을 딛고 선 인물은 그 그림의 눈높이로(FloorDrop).
            var front = horizon - look.standingFeet;
            var floor = FloorDrop(horizon, look.standingFeet, PictureOf(state.backgroundSprite)?.eyeHeight ?? 0f, look.standingHeight, look.referenceHeight);
            float DropOf(bool grounded) => grounded && state.depthEnabled ? floor : front;
            // 멀어진 배율: 바닥 자리면 지평선으로 셈하고, 아니면 거리 칸대로.
            float GrowOf(bool grounded, float ground)
            {
                if (!state.depthEnabled) return 1f;
                return grounded ? FloorGrow(horizon, floor, ground) : Mathf.Max(1f + actor.depth * DepthShrink, 0.2f);
            }
            var grow = GrowOf(actor.grounded, actor.ground);
            var drop = DropOf(actor.grounded);
            var place = StandPlace(actor.grounded, grow);
            var x = actor.x;
            if (actor.walking)
            {
                var from = GrowOf(actor.walkFromGrounded, actor.walkFromGround);
                var k = Mathf.Clamp01(actor.walk);
                place = Mathf.Lerp(StandPlace(actor.walkFromGrounded, from), place, k);
                drop = Mathf.Lerp(DropOf(actor.walkFromGrounded), drop, k);
                FloorWalk(actor.walkFromX, from, x, grow, actor.walk, out x, out grow);
            }
            var shrink = 1f / grow;
            return new Stand
            {
                X = x,
                // 발은 지평선에서 drop × 줄어든 배율만큼 아래에 닿고, 몸은 그 발 위로 줄어든 크기만큼 선다.
                RootY = horizon - drop * shrink + (look.eyeLevel + actor.y - look.standingFeet) * shrink,
                Shrink = shrink,
                Place = place,
                Z = (place - 1f) * _baseDistance,
                Depth = (grow - 1f) / DepthShrink,
            };
        }

        void DrawActor(TweenFrame frame, StageState state, ActorState actor, int order, float width)
        {
            var stand = StandOf(state, actor);
            var z = stand.Z;
            var grow = 1f / stand.Shrink;
            // 한 번짜리 움직임: 이 대상에 건 흔들기.
            var bump = ShakeOf(frame, actor.id);

            // 뿌리 = 인물이 눈높이 선과 만나는 점. 거리(멀수록 그 선 쪽으로 작아짐) · 크기 · 회전이 여기를 중심으로 — 그림은 발이 뿌리에서 lift만큼 아래.
            // 크기: 인물의 키(발 → 머리 꼭대기)가 실제 키 비율대로 — 그림 전체 높이는 그 키 ÷ 그림 속 키.
            var look = Look;
            var body = BodyHeight(actor.id);
            var height = PictureHeight(actor, body);
            var lift = -(look.eyeLevel - look.standingFeet) * ViewHeight;
            var figure = FigureOf("a:" + actor.id, _world);
            MarkCharacter(figure);
            figure.Root.localPosition = new Vector3(((stand.X - 0.5f) * width + bump.x * stand.Shrink) * stand.Place, ((stand.RootY - 0.5f) * ViewHeight + bump.y * stand.Shrink) * stand.Place, z);
            figure.Root.localRotation = Quaternion.Euler(0f, 0f, actor.rotation);
            figure.Root.localScale = Vector3.one * (actor.scale * stand.Place * stand.Shrink);
            var shade = actor.highlighted ? 1f : 0.7f;
            var alpha = Mathf.Clamp01(actor.alpha) * actor.tint.a;
            ClearMask(figure);
            var sprite = SpriteOf(actor);
            var mix = 1f;
            var fading = sprite != null ? FadingFrom(frame, actor.id, out mix) : null;
            if (sprite != null)
            {
                FitHeight(figure.Body, sprite, height, true, lift);
                HideLabel(figure);
                if (fading != null)
                {
                    // 표정이 겹쳐 바뀜: 앞 표정을 밑에 불투명하게 깔고 새 표정이 그 위로 서서히 나타난다 — 둘 다 반투명이 되면 몸 너머로 배경이 비치므로
                    // (게임에서 재 보니 한가운데에 10%쯤), 앞 표정은 새 표정이 거의 다 덮은 마지막 구간에만 빠진다(모양이 다른 곳만 그때 사라진다).
                    var under = UnderOf(figure);
                    under.enabled = true;
                    FitHeight(under, fading, height, true, lift);
                    under.color = Shade(actor.tint, shade, alpha * Mathf.Clamp01((1f - mix) / OldExpressionTail));
                    figure.Body.color = Shade(actor.tint, shade, alpha * mix);
                }
                else
                {
                    if (figure.Under != null) figure.Under.enabled = false;
                    figure.Body.color = Shade(actor.tint, shade, alpha);
                }
            }
            else
            {
                if (figure.Under != null) figure.Under.enabled = false;
                height = body;
                Box(figure.Body, height * ActorBoxAspect, height, true);
                figure.Body.transform.localPosition += new Vector3(0f, lift, 0f);
                figure.Body.color = Shade(ColorOf(actor.id) * actor.tint, shade, alpha);
                // 이름표는 상자 위쪽(머리 자리) — 아래쪽은 화면 밖이거나 글상자에 가린다.
                var labelY = lift + height - ViewHeight * 0.04f;
                ShowLabel(figure, string.IsNullOrEmpty(actor.expression) ? actor.id : actor.id + "\n" + actor.expression, new Vector3(0f, labelY, 0f), TextAnchor.UpperCenter, order + 1, alpha, null, grow / Mathf.Max(0.01f, actor.scale));
            }
            Focus(figure, stand.Depth, height * actor.scale * stand.Place * stand.Shrink, actor.id);
            // 겹쳐 바뀌는 동안은 앞 표정이 order, 새 표정이 order + 1(그때는 이름표가 없어 그 칸이 빈다).
            figure.Body.sortingOrder = fading != null ? order + 1 : order;
            if (fading != null)
            {
                figure.Under.sortingOrder = order;
                figure.Under.maskInteraction = figure.Body.maskInteraction;
                figure.Under.sharedMaterial = figure.Body.sharedMaterial;
                _block ??= new MaterialPropertyBlock();
                figure.Body.GetPropertyBlock(_block);
                figure.Under.SetPropertyBlock(_block);
            }
        }

        // 인물의 키(발 → 머리 꼭대기, 무대 길이) = 이야기 설정의 인물 키 × (캐릭터의 키 ÷ 기준 키). 캐릭터가 아니거나 키가 0이면 기준 키.
        static float BodyHeight(string actorId)
        {
            var look = Look;
            var reference = Mathf.Max(1f, look.referenceHeight);
            var character = StoryCharacters.Find(actorId);
            var tall = character != null && character.Height > 0f ? character.Height : reference;
            return Mathf.Max(0.05f, look.standingHeight) * (tall / reference) * ViewHeight;
        }

        // 그림 전체를 그릴 높이: 캐릭터의 표정 그림이면 키 ÷ 그림 속 키(머리 위로 나온 빗자루 · 헤일로는 키에 넣지 않는다), 직접 꽂은 그림(예외)이면 그림 전체가 키.
        static float PictureHeight(ActorState actor, float body)
        {
            if (actor.sprite != null) return body;
            var character = StoryCharacters.Find(actor.id);
            return character != null ? body / Mathf.Max(0.05f, character.PictureHeight) : body;
        }

        // 인물의 그림: 직접 꽂은 그림(예외)이 먼저, 없으면 캐릭터(DB › 캐릭터 — 인물 ID = 캐릭터 ID)의 그 표정 그림. 없으면 null(색 상자 + 이름표).
        public static Sprite SpriteOf(ActorState actor)
        {
            if (actor == null) return null;
            if (actor.sprite != null) return actor.sprite;
            var character = StoryCharacters.Find(actor.id);
            return character != null ? character.SpriteOf(actor.expression) : null;
        }

        // 이 순간 그 인물의 그림이 다른 그림에서 바뀌는 중이면 앞 그림(과 새 그림의 진행도 mix — 곡선을 지난 값). 아니면 null.
        // 진행 중인 상태 효과(frame.Moving)의 앞 · 뒤 모습에서 그 인물의 그림이 다를 때다 — 대사의 표정 · 등장한 채 다시 등장(크로스).
        static Sprite FadingFrom(TweenFrame frame, string id, out float mix)
        {
            mix = 1f;
            Sprite from = null;
            foreach (var live in frame.Moving)
            {
                var before = live.Before?.Actor(id);
                var after = live.After?.Actor(id);
                if (before == null || after == null) continue;
                var old = SpriteOf(before);
                var next = SpriteOf(after);
                if (old == null || next == null || old == next) continue;
                from = old;
                mix = Mathf.Clamp01(live.Eased);
            }
            return from;
        }

        static SpriteRenderer UnderOf(Figure figure)
        {
            if (figure.Under != null) return figure.Under;
            figure.Under = Child("앞 표정", figure.Root).AddComponent<SpriteRenderer>();
            figure.Under.transform.SetSiblingIndex(0);
            return figure.Under;
        }

        void DrawProp(StageState state, PropState prop, int order, float width)
        {
            var z = DepthZ(state.DepthOf(prop));
            var grow = (_baseDistance + z) / _baseDistance;
            var size = prop.size * ViewHeight;
            var figure = FigureOf("p:" + prop.id, _world);
            var bump = ShakeOf(_now, prop.id);
            figure.Root.localPosition = new Vector3(((prop.x - 0.5f) * width + bump.x) * grow, ((prop.y - 0.5f) * ViewHeight + bump.y) * grow, z);
            figure.Root.localRotation = Quaternion.Euler(0f, 0f, prop.rotation);
            figure.Root.localScale = Vector3.one * prop.scale;
            var alpha = Mathf.Clamp01(prop.alpha) * prop.tint.a;
            ClearMask(figure);
            if (prop.sprite != null)
            {
                FitHeight(figure.Body, prop.sprite, size, false);
                figure.Body.color = Shade(prop.tint, 1f, alpha);
                HideLabel(figure);
            }
            else
            {
                Box(figure.Body, size, size, false);
                figure.Body.color = Shade(ColorOf(prop.id) * prop.tint, 1f, alpha);
                ShowLabel(figure, prop.id, new Vector3(0f, -size * 0.5f + ViewHeight * 0.015f * grow, 0f), TextAnchor.LowerCenter, order + 1, alpha, null, grow / Mathf.Max(0.01f, prop.scale));
            }
            Focus(figure, state.DepthOf(prop), size * prop.scale, prop.id);
            figure.Body.sortingOrder = order;
        }

        // 카툰 컷: 순서가 큰 프레임이 위. 프레임마다 마스크 하나가 그 프레임 몫의 그리는 순서(20칸)에만 듣는다 — 겹친 프레임끼리 서로 자르지 않는다.
        void DrawFrames(StageState state, float width)
        {
            _cuts.Clear();
            for (var i = 0; i < state.frames.Count; i++) _cuts.Add(i);
            _cuts.Sort((a, b) =>
            {
                var order = state.frames[a].order.CompareTo(state.frames[b].order);
                return order != 0 ? order : a.CompareTo(b);
            });
            _frameOrders.Clear();
            for (var rank = 0; rank < _cuts.Count; rank++)
            {
                var cut = state.frames[_cuts[rank]];
                _frameOrders[cut.id ?? ""] = FrameOrder + rank * FrameBand;
                DrawFrame(cut, FrameOrder + rank * FrameBand, width);
            }
        }

        // 무대 배경과 똑같이(층의 FitBackground): 같은 거리 · 덮는 크기 · 그림(ID만 있으면 자리용 색).
        bool FitLikeBackground(SpriteRenderer part, StageState state)
        {
            if (part == null) return false;
            var sprite = state?.backgroundSprite;
            var id = state?.background ?? "";
            if (sprite == null && id.Length == 0)
            {
                part.sprite = null;                 // 배경이 없다 — 받은 부품은 아무것도 그리지 않게 비운다
                part.color = Color.clear;
                return false;
            }
            var width = ViewHeight * _camera.aspect;
            var z = BackgroundDepth * _depthUnit;
            var grow = (_baseDistance + z) / _baseDistance * BackgroundCover;
            if (sprite != null)
            {
                Cover(part, sprite, width * grow, ViewHeight * grow);
                part.color = Color.white;
            }
            else
            {
                Box(part, width * grow, ViewHeight * grow, false);
                part.color = Shade(ColorOf(id), 0.45f, 1f);
            }
            part.transform.localPosition += new Vector3(0f, 0f, z);
            part.transform.localRotation = Quaternion.identity;
            return true;
        }

        void DrawFrame(CutFrameState cut, int order, float width)
        {
            var tall = cut.size * ViewHeight;
            var aspect = cut.sprite != null && cut.sprite.rect.height > 0 ? cut.sprite.rect.width / cut.sprite.rect.height : 1.2f;
            var wide = tall * aspect;
            var alpha = Mathf.Clamp01(cut.alpha) * cut.tint.a;
            var figure = FigureOf("f:" + cut.id, _world);
            var bump = ShakeOf(_now, cut.id);
            figure.Root.localPosition = new Vector3((cut.x - 0.5f) * width + bump.x, (cut.y - 0.5f) * ViewHeight + bump.y, 0f);
            figure.Root.localRotation = Quaternion.Euler(0f, 0f, cut.rotation);
            figure.Root.localScale = Vector3.one * cut.scale;

            var mask = figure.Mask;
            if (mask == null)
            {
                mask = figure.Mask = Child("마스크", figure.Root).AddComponent<SpriteMask>();
            }
            mask.enabled = true;
            mask.isCustomRangeActive = true;
            mask.backSortingOrder = order + 1;
            mask.frontSortingOrder = order + FrameBand - 1;
            if (cut.sprite != null)
            {
                // 모양 그림이 프레임이자 마스크다.
                FitHeight(figure.Body, cut.sprite, tall, false);
                figure.Body.color = Shade(cut.tint, 1f, alpha);
                mask.sprite = cut.sprite;
                mask.transform.localPosition = figure.Body.transform.localPosition;
                mask.transform.localScale = figure.Body.transform.localScale;
                if (figure.Border != null) figure.Border.enabled = false;
                HideLabel(figure);
            }
            else
            {
                // 모양 그림이 없으면 네모 프레임(흰 테두리 + 회색 바탕)이고, 네모로 자른다.
                Box(figure.Body, wide, tall, false);
                figure.Body.color = Shade(FrameFill * cut.tint, 1f, alpha);
                if (figure.Border == null)
                {
                    figure.Border = Child("테두리", figure.Root).AddComponent<SpriteRenderer>();
                }
                var edge = FrameEdge * ViewHeight;
                figure.Border.enabled = true;
                Box(figure.Border, wide + edge * 2f, tall + edge * 2f, false);
                figure.Border.color = new Color(1f, 1f, 1f, 0.85f * alpha);
                figure.Border.sortingOrder = order;
                mask.sprite = White;
                mask.transform.localPosition = Vector3.zero;
                mask.transform.localScale = new Vector3(wide, tall, 1f);
                ShowLabel(figure, cut.id, new Vector3(-wide * 0.5f + ViewHeight * 0.012f, -tall * 0.5f + ViewHeight * 0.01f, 0f), TextAnchor.LowerLeft, order + FrameBand - 1, alpha, Color.white);
            }
            figure.Body.sortingOrder = order + 1;

            for (var i = 0; i < cut.contents.Count && i < FrameBand - 3; i++)
                DrawContent(cut, cut.contents[i], figure.Root, order + 2 + i, wide, tall, alpha);
        }

        void DrawContent(CutFrameState cut, CutContentState content, Transform frame, int order, float wide, float tall, float frameAlpha)
        {
            var standing = !string.IsNullOrEmpty(content.actor);
            // 그림이 비었으면 캐릭터의 그 표정 그림.
            var sprite = content.sprite != null ? content.sprite : standing ? StoryCharacters.Find(content.actor)?.SpriteOf(content.expression) : null;
            var high = content.size * content.scale * tall;
            var aspect = sprite != null && sprite.rect.height > 0 ? sprite.rect.width / sprite.rect.height : standing ? 0.45f : 1.4f;
            var alpha = Mathf.Clamp01(content.alpha) * content.tint.a * frameAlpha;
            var figure = FigureOf("f:" + cut.id + StageState.CutSeparator + content.id, frame);
            var bump = ShakeOf(_now, StageState.CutPath(cut.id, content.id));
            figure.Root.localPosition = new Vector3((content.x - 0.5f) * wide + bump.x, (content.y - 0.5f) * tall + bump.y, 0f);
            figure.Root.localRotation = Quaternion.Euler(0f, 0f, content.rotation);
            figure.Root.localScale = Vector3.one;
            if (sprite != null)
            {
                FitHeight(figure.Body, sprite, high, false);
                figure.Body.color = Shade(content.tint, 1f, alpha);
            }
            else
            {
                Box(figure.Body, high * aspect, high, false);
                figure.Body.color = Shade(ColorOf(standing ? content.actor : StageState.CutPath(cut.id, content.id)) * content.tint, 1f, alpha);
            }
            // 이름표는 마스크에 잘리지 않아 컷 안의 일러에는 달지 않는다.
            HideLabel(figure);
            figure.Body.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            figure.Body.sortingOrder = order;
        }

        // 화면에 붙는 것: 풀일러(화면을 덮는다) · 어둡게 · 번쩍임 · 레터박스 · 배경 이름(그림이 없을 때).
        void DrawOverlays(TweenFrame frame, StageState state)
        {
            var view = ViewSize(OverlayDistance);
            // 색 판(번쩍임 노드가 적는다 — 켜짐 · 유지 · 꺼짐 · 남는 세기).
            var white = StagePlate.Read(state, out var flashColor) ? flashColor.a : 0f;

            _illustration.Root.gameObject.SetActive(state.illustrationShown);
            if (state.illustrationShown)
            {
                var far = ViewSize(OverlayDistance * 1.5f);
                // 구도: 옮김 · 확대. 화면 흔들기는 카메라를 흔드는데 풀일러는 카메라에 붙어 있으므로 여기서 같이 흔든다.
                var jolt = ShakeOf(frame, null) * (far.y / ViewHeight);
                var illustZoom = Mathf.Max(0.1f, state.illustrationZoom);
                _illustration.Root.localPosition = new Vector3(state.illustrationOffset.x * far.x - jolt.x, state.illustrationOffset.y * far.y - jolt.y, OverlayDistance * 1.5f);
                _illustration.Root.localScale = Vector3.one * illustZoom;
                if (state.illustration != null)
                {
                    Cover(_illustration.Body, state.illustration, far.x * 1.02f, far.y * 1.02f);
                    _illustration.Body.color = Color.white;
                    HideLabel(_illustration);
                }
                else
                {
                    var id = string.IsNullOrEmpty(state.illustrationId) ? "풀일러" : state.illustrationId;
                    Box(_illustration.Body, far.x * 1.02f, far.y * 1.02f, false);
                    _illustration.Body.color = Shade(ColorOf(id), 0.8f, 1f);
                    ShowLabel(_illustration, "풀일러 " + id, Vector3.zero, TextAnchor.MiddleCenter, IllustrationOrder + 1, 1f, Color.black, far.y / ViewHeight);
                }
            }

            Cover(_dim, view, state.dim, Color.black);
            Cover(_flash, view, white, flashColor);
            var band = Mathf.Clamp(state.letterbox, 0f, 0.5f) * view.y;
            Band(_upper, view, band, true);
            Band(_lower, view, band, false);

            var name = state.backgroundSprite == null && !string.IsNullOrEmpty(state.background) ? "배경 " + state.background : "";
            if (name.Length == 0) HideLabel(_caption);
            else
            {
                _caption.Root.localPosition = new Vector3(-view.x * 0.5f, view.y * 0.5f, OverlayDistance * 0.99f);
                var margin = view.y * 0.02f;
                ShowLabel(_caption, name, new Vector3(margin, -margin - view.y * Mathf.Clamp(state.letterbox, 0f, 0.5f), 0f), TextAnchor.UpperLeft, CaptionOrder, 0.6f, Color.white, view.y / ViewHeight);
            }
        }

        // 카메라 앞 그 거리에서 보이는 화면의 가로 · 세로(월드 단위).
        Vector2 ViewSize(float distance)
        {
            var high = 2f * distance * Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            return new Vector2(high * _camera.aspect, high);
        }

        static void Cover(SpriteRenderer overlay, Vector2 view, float alpha, Color color)
        {
            overlay.enabled = alpha > 0.001f;
            if (!overlay.enabled) return;
            overlay.transform.localPosition = new Vector3(0f, 0f, OverlayDistance);
            overlay.transform.localScale = new Vector3(view.x * 1.02f, view.y * 1.02f, 1f);
            overlay.color = new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha));
        }

        static void Band(SpriteRenderer overlay, Vector2 view, float thickness, bool top)
        {
            overlay.enabled = thickness > 0.0001f;
            if (!overlay.enabled) return;
            overlay.transform.localPosition = new Vector3(0f, (view.y - thickness) * 0.5f * (top ? 1f : -1f), OverlayDistance);
            overlay.transform.localScale = new Vector3(view.x * 1.02f, thickness, 1f);
            overlay.color = Color.black;
        }

        // ── 조각 ─────────────────────────────────────────────────

        Figure FigureOf(string key, Transform parent)
        {
            _seen.Add(key);
            if (!_figures.TryGetValue(key, out var found) || found.Root == null) _figures[key] = found = NewFigure(key, parent);
            else if (found.Root.parent != parent) found.Root.SetParent(parent, false);
            return found;
        }

        static string Resolve(TweenLive live, string id) => live.Clip.Context != null ? live.Clip.Context.Resolve(id) : id;

        static Color Shade(Color color, float shade, float alpha) => new Color(color.r * shade, color.g * shade, color.b * shade, alpha);

        // 초점: 초점 거리에서 먼 만큼 흐리게(초점이 꺼져 있거나 대상이 무대에 없으면 또렷).
        void Focus(Figure figure, float depth, float height, string id = null)
        {
            var blur = _hasFocus ? Mathf.Min(Mathf.Abs(depth - _focusDepth) * FocusBlurPerDepth, FocusBlurMax) : 0f;
            blur = Mathf.Max(blur, BlurOf(id) * EffectBlurMax * ViewHeight);
            Soften(figure, blur, height);
        }

        // 그 부품을 흐리게 그린다(blur = 흐림 반지름 · height = 그림의 높이 — 같은 단위). 0이면 원래 재질로.
        void Soften(Figure figure, float blur, float height)
        {
            if (blur <= 0.001f || BlurMaterial == null || height <= 0f)
            {
                if (figure.Body.sharedMaterial != figure.Plain) figure.Body.sharedMaterial = figure.Plain;
                return;
            }
            var blurred = figure.Character ? BlurCharacterMaterial : _blur;
            if (figure.Body.sharedMaterial != blurred) figure.Body.sharedMaterial = blurred;
            _block ??= new MaterialPropertyBlock();
            figure.Body.GetPropertyBlock(_block);
            _block.SetFloat("_Blur", blur / height);
            figure.Body.SetPropertyBlock(_block);
        }

        static Material BlurMaterial
        {
            get
            {
                if (_blur != null) return _blur;
                var shader = Resources.Load<Shader>("GBibleStageBlur");
                if (shader == null) return null;
                _blur = new Material(shader) { name = "무대 초점 흐림", hideFlags = HideFlags.DontSave };
                return _blur;
            }
        }

        // 흐릴 때의 인물 재질(프로젝트의 보정이 인물 표시를 한다). 또렷할 때는 StageLook.CharacterMaterial.
        static Material _blurCharacter;

        static Material BlurCharacterMaterial
        {
            get
            {
                if (_blurCharacter != null) return _blurCharacter;
                if (BlurMaterial == null) return null;
                _blurCharacter = new Material(BlurMaterial) { name = "무대 초점 흐림(인물)", hideFlags = HideFlags.DontSave };
                StageLook.MarkCharacter?.Invoke(_blurCharacter);
                return _blurCharacter;
            }
        }

        // 인물 그림을 인물 재질로(셰이더가 없으면 기본 재질 그대로 — 배경 값으로 보정된다).
        static void MarkCharacter(Figure figure)
        {
            if (figure.Character) return;
            var material = StageLook.CharacterMaterial?.Invoke();
            if (material == null) return;
            figure.Character = true;
            if (figure.Body.sharedMaterial == figure.Plain) figure.Body.sharedMaterial = material;
            figure.Plain = material;
        }

        // ── 무대 층(프로젝트가 더한 그림 — IStageLayer) ─────────────

        List<LayerCanvas> _layers;

        // 층마다 그림판 하나: 부품(Part)은 층의 뿌리 아래(무대 안 · 화면에 붙음 둘)에 만들고, 이번 그리기에서 받지 않은 부품은 치운다.
        // 미리보기 무대의 부품은 뿌리의 숨김 플래그를 이어받아 씬에 보이지도 저장되지도 않는다.
        sealed class LayerCanvas : IStageCanvas
        {
            readonly StoryStage _stage;
            readonly string _name;
            readonly Dictionary<string, Component> _parts = new Dictionary<string, Component>();
            readonly HashSet<string> _used = new HashSet<string>();
            readonly List<string> _drop = new List<string>();
            Transform _stageRoot;
            Transform _overlayRoot;
            bool _warned;

            public readonly IStageLayer Layer;

            public LayerCanvas(StoryStage stage, IStageLayer layer)
            {
                _stage = stage;
                Layer = layer;
                _name = layer.GetType().Name;
            }

            public Camera Camera => _stage._camera;
            public bool LiveOutput => _stage.LiveOutput;
            float IStageCanvas.ViewHeight => StoryStage.ViewHeight;
            public Vector3 StagePoint(Vector2 screen, float depth) => _stage.StagePoint(screen, depth);
            public Vector2 OverlaySize => _stage.ViewSize(OverlayDistance);

            public Vector3 OverlayPoint(Vector2 screen)
            {
                var size = OverlaySize;
                return new Vector3((screen.x - 0.5f) * size.x, (screen.y - 0.5f) * size.y, OverlayDistance);
            }

            public bool TargetPoint(StageState state, string id, float up, out Vector3 point) => _stage.TargetPoint(state, id, StoryStage.ViewHeight * _stage._camera.aspect, up, out point, out _);

            public Transform FigureOf(string id)
            {
                if (string.IsNullOrEmpty(id)) return null;
                if (_stage._figures.TryGetValue("a:" + id, out var figure) || _stage._figures.TryGetValue("p:" + id, out figure) || _stage._figures.TryGetValue("f:" + id, out figure))
                    return figure.Root;
                return null;
            }

            Sprite IStageCanvas.White => StoryStage.White;

            public int FrameOrder(string frameId) => frameId != null && _stage._frameOrders.TryGetValue(frameId, out var order) ? order : -1;

            public bool FitBackground(SpriteRenderer part, StageState state) => _stage.FitLikeBackground(part, state);

            // 바로 그릴 수 있게 채워 둔다: 선은 스프라이트 기본 재질(정점 색), 글은 무대 글꼴.
            void Prepare(Component part)
            {
                switch (part)
                {
                    case TextMesh text:
                        text.font = LabelFont;
                        text.fontSize = LabelFontSize;
                        text.anchor = TextAnchor.MiddleCenter;
                        text.alignment = TextAlignment.Center;
                        text.characterSize = LabelHeight * StoryStage.ViewHeight * 10f / LabelFontSize;
                        text.GetComponent<MeshRenderer>().sharedMaterial = LabelFont.material;
                        break;
                    case LineRenderer _:
                    case TrailRenderer _:
                        var line = (Renderer)part;
                        if (line.sharedMaterial == null) line.sharedMaterial = _stage._background.Plain;
                        break;
                }
            }

            public T Part<T>(string key, StageSpace space = StageSpace.Stage) where T : Component
            {
                var full = (space == StageSpace.Overlay ? "o:" : "s:") + key;
                _used.Add(full);
                if (_parts.TryGetValue(full, out var found) && found is T known)
                {
                    if (!known.gameObject.activeSelf) known.gameObject.SetActive(true);
                    return known;
                }
                if (found != null) _stage.Discard(found.gameObject);
                var parent = space == StageSpace.Overlay
                    ? _overlayRoot != null ? _overlayRoot : _overlayRoot = Child("[층] " + _name, _stage._camera.transform).transform
                    : _stageRoot != null ? _stageRoot : _stageRoot = Child("[층] " + _name, _stage._world).transform;
                var made = Child(key, parent);
                var part = typeof(T) == typeof(Transform) ? (T)(Component)made.transform : made.AddComponent<T>();
                Prepare(part);
                _parts[full] = part;
                return part;
            }

            public void Draw(TweenFrame frame)
            {
                _used.Clear();
                try
                {
                    Layer.Draw(frame, this);
                }
                catch (System.Exception error)
                {
                    if (!_warned) Debug.LogException(error);
                    _warned = true;
                }
                _drop.Clear();
                foreach (var pair in _parts)
                    if (!_used.Contains(pair.Key))
                        _drop.Add(pair.Key);
                foreach (var key in _drop)
                {
                    if (_parts[key] != null) _stage.Discard(_parts[key].gameObject);
                    _parts.Remove(key);
                }
            }
        }

        // 층들을 그린다(처음 그릴 때 IStageLayer를 구현한 클래스를 찾아 하나씩 만든다 — 등록 코드 없음).
        void DrawLayers(TweenFrame frame)
        {
            if (_layers == null)
            {
                _layers = new List<LayerCanvas>();
                foreach (var type in StoryTypes.Implementing(typeof(IStageLayer)))
                {
                    try { _layers.Add(new LayerCanvas(this, (IStageLayer)System.Activator.CreateInstance(type))); }
                    catch (System.Exception error) { Debug.LogWarning($"[무대] 층 {type.Name}을(를) 만들 수 없습니다: {error.Message}"); }
                }
            }
            foreach (var layer in _layers) layer.Draw(frame);
        }

        // 무대 안 자리: 화면 비율 + 거리 → 월드 뿌리 기준 위치(인물 · 소품과 같은 규칙 — 기준 카메라에서 그 화면 자리로 보인다).
        Vector3 StagePoint(Vector2 screen, float depth)
        {
            var width = ViewHeight * _camera.aspect;
            var z = DepthZ(depth);
            var grow = (_baseDistance + z) / _baseDistance;
            return new Vector3((screen.x - 0.5f) * width * grow, (screen.y - 0.5f) * ViewHeight * grow, z);
        }

        // ── 한 번 내는 것 · 이펙트 ──────────────────────────────

        // 방금 시작한 소리 · 이펙트 프리팹(보통 재생에서만 — 건너뛴 것은 오지 않는다). 이어 하기 · 건너뛰기로 지나간 배경 음악은 모습대로 맞춘다.
        void PlayOnce(TweenFrame frame, StageState state, float width)
        {
            if (!LiveOutput) return;
            foreach (var clip in frame.Started)
                switch (clip.Node)
                {
                    case SfxEffect sound when sound.clip != null:
                        GameAudio.PlaySfx(sound.clip, sound.volume);
                        break;
                    case BgmEffect music:
                        Music(music.clip, music.volume, music.duration);
                        break;
                    case SpawnFxEffect spawn when spawn.prefab != null:
                        var made = Instantiate(spawn.prefab, _world);
                        made.transform.localPosition = FxPlace(spawn, clip, state, width);
                        Destroy(made, Lifetime(made));
                        break;
                }
            if (state.musicSet && state.music != _music) Music(state.music, state.musicVolume, -1f);
        }

        void Music(AudioClip clip, float volume, float fade)
        {
            _music = clip;
            if (clip == null) GameAudio.StopBgm(fade < 0f ? 1f : fade);
            else GameAudio.PlayBgm(clip, volume, fade);
        }

        static float Lifetime(GameObject made)
        {
            var longest = 0f;
            foreach (var system in made.GetComponentsInChildren<ParticleSystem>())
                longest = Mathf.Max(longest, system.main.duration + system.main.startLifetime.constantMax);
            return longest > 0f ? longest + 0.2f : 3f;
        }

        Vector3 FxPlace(SpawnFxEffect spawn, TweenClip clip, StageState state, float width)
        {
            if (spawn.OnTarget)
            {
                // 대상에 붙인다: 머리 위 · 몸(키의 70% — 인물의 가슴쯤) · 발밑.
                var id = clip.Context != null ? clip.Context.Resolve(spawn.actor) : spawn.actor;
                var up = StageAttach.Up(spawn.attach);
                if (TargetPoint(state, id, width, up, out var point, out _)) return point + new Vector3(0f, 0f, -0.01f);
            }
            var z = DepthZ(spawn.depth);
            var grow = (_baseDistance + z) / _baseDistance;
            return new Vector3((spawn.screenPosition.x - 0.5f) * width * grow, (spawn.screenPosition.y - 0.5f) * ViewHeight * grow, z - 0.01f);
        }

        // 자리용 불꽃: 프리팹이 없는 이펙트 생성은 진행도대로 조각이 퍼지며 사라진다(연출 탭 미리보기와 같은 모습).
        void DrawBursts(TweenFrame frame, StageState state, float width)
        {
            foreach (var live in frame.Live)
            {
                if (!(live.Clip.Node is SpawnFxEffect spawn) || spawn.prefab != null) continue;
                var center = FxPlace(spawn, live.Clip, state, width);
                var key = "x:" + spawn.guid + ":" + live.Clip.Start.ToString("0.###");
                var t = Mathf.Clamp01(live.Progress);
                var radius = BurstRadius * ViewHeight * (0.25f + 0.75f * (1f - (1f - t) * (1f - t)));
                var piece = ViewHeight * 0.022f * (1f - 0.6f * t);
                for (var i = 0; i < BurstPieces; i++)
                {
                    var angle = i * Mathf.PI * 2f / BurstPieces + 0.3f;
                    var figure = FigureOf(key + ":" + i, _world);
                    figure.Root.localPosition = center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
                    figure.Root.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg + 45f);
                    figure.Root.localScale = Vector3.one;
                    ClearMask(figure);
                    Box(figure.Body, piece, piece, false);
                    figure.Body.color = new Color(1f, 0.93f, 0.72f, 1f - t);
                    figure.Body.sortingOrder = IllustrationOrder - 1;
                    HideLabel(figure);
                }
            }
        }

        static void ClearMask(Figure figure)
        {
            if (figure.Mask != null) figure.Mask.enabled = false;
            if (figure.Border != null) figure.Border.enabled = false;
            figure.Body.maskInteraction = SpriteMaskInteraction.None;
        }

        // 색 상자: 가로 · 세로 크기의 흰 네모(색은 부른 쪽이 칠한다). bottom이면 아래 가운데가 기준점.
        static void Box(SpriteRenderer body, float width, float height, bool bottom)
        {
            body.sprite = White;
            body.transform.localScale = new Vector3(width, height, 1f);
            body.transform.localPosition = new Vector3(0f, bottom ? height * 0.5f : 0f, 0f);
        }

        // 그림을 그 높이로(가로세로 비율은 그대로). bottom이면 그림의 아래 가운데, 아니면 한가운데가 기준점.
        // lift = 맞춘 뒤 세로로 더 옮기는 길이(인물: 발이 뿌리보다 아래).
        static void FitHeight(SpriteRenderer body, Sprite sprite, float height, bool bottom, float lift = 0f)
        {
            var bounds = sprite.bounds;
            var scale = bounds.size.y > 0f ? height / bounds.size.y : 1f;
            body.sprite = sprite;
            body.transform.localScale = new Vector3(scale, scale, 1f);
            body.transform.localPosition = new Vector3(-bounds.center.x * scale, (bottom ? -bounds.min.y : -bounds.center.y) * scale + lift, 0f);
        }

        // 서 있는 인물의 키 · 발 높이 · 눈높이(DB › 이야기 설정). 항목이 없으면 그 종류의 기본값(1초에 한 번까지 다시 찾는다). 미리보기 무대도 같은 값.
        static StorySettingsData _look, _lookDefault;
        static float _lookTriedAt = -10f;

        static StorySettingsData Look
        {
            get
            {
                if (_look != null) return _look;
                if (Time.realtimeSinceStartup - _lookTriedAt >= 1f)
                {
                    _lookTriedAt = Time.realtimeSinceStartup;
                    _look = GameDatabase.Load()?.All<StorySettingsData>().FirstOrDefault();
                    if (_look != null) return _look;
                }
                if (_lookDefault == null)
                {
                    _lookDefault = ScriptableObject.CreateInstance<StorySettingsData>();
                    _lookDefault.hideFlags = HideFlags.DontSave;
                }
                return _lookDefault;
            }
        }

        // 그림이 그 네모를 빈틈없이 덮게(넘치는 쪽은 밖으로).
        static void Cover(SpriteRenderer body, Sprite sprite, float width, float height)
        {
            var bounds = sprite.bounds;
            var scale = Mathf.Max(bounds.size.x > 0f ? width / bounds.size.x : 1f, bounds.size.y > 0f ? height / bounds.size.y : 1f);
            body.sprite = sprite;
            body.transform.localScale = new Vector3(scale, scale, 1f);
            body.transform.localPosition = new Vector3(-bounds.center.x * scale, -bounds.center.y * scale, 0f);
        }

        // 이름표(그림이 없을 때만). size = 글 크기 배율 — 먼 것은 그만큼 키워 화면에서 같은 크기로 읽히게, 화면에 붙는 것은 카메라 앞이라 작은 월드 길이에 그린다.
        static void ShowLabel(Figure figure, string text, Vector3 place, TextAnchor anchor, int order, float alpha, Color? color = null, float size = 1f)
        {
            if (figure.Label == null)
            {
                var holder = Child("이름표", figure.Root);
                figure.Label = holder.AddComponent<TextMesh>();
                figure.Label.fontSize = LabelFontSize;
                figure.Label.alignment = TextAlignment.Center;
                figure.LabelRenderer = holder.GetComponent<MeshRenderer>();
            }
            if (figure.Label.font != LabelFont || figure.LabelRenderer.sharedMaterial != LabelFont.material)
            {
                figure.Label.font = LabelFont;                                  // 처음 · 글꼴이 다시 만들어졌을 때
                figure.LabelRenderer.sharedMaterial = LabelFont.material;
            }
            figure.Label.gameObject.SetActive(true);
            if (figure.Label.text != text) figure.Label.text = text;
            figure.Label.anchor = anchor;
            figure.Label.alignment = anchor == TextAnchor.LowerLeft || anchor == TextAnchor.UpperLeft ? TextAlignment.Left : TextAlignment.Center;
            figure.Label.characterSize = LabelHeight * ViewHeight * size * 10f / LabelFontSize;
            figure.Label.transform.localPosition = place + new Vector3(0f, 0f, -0.001f);
            var tone = color ?? new Color(0f, 0f, 0f, 0.8f);
            figure.Label.color = new Color(tone.r, tone.g, tone.b, tone.a * alpha);
            figure.LabelRenderer.sortingOrder = order;
        }

        static void HideLabel(Figure figure)
        {
            if (figure.Label != null) figure.Label.gameObject.SetActive(false);
        }
    }
}
