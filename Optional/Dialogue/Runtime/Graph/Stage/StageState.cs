using System;
using System.Collections.Generic;
using UnityEngine;

namespace GBible.Dialogue
{
    // 초점을 어디에 맞추나.
    public enum FocusMode
    {
        // 지금 말하는 인물(기본).
        [InspectorName("말하는 인물")] Speaker,
        // 고른 인물 · 소품.
        [InspectorName("고른 대상")] Target,
        // 거리를 직접 정한다.
        [InspectorName("거리 지정")] Depth,
        // 초점 효과 없음.
        [InspectorName("끔")] Off,
    }

    // 카메라를 대상에 맞출 때 얼마나 가까이 잡나. 화면 세로에 담기는 몫은 무대를 그리는 쪽이 정한다.
    public enum CameraFraming
    {
        [InspectorName("온몸")] Whole,
        [InspectorName("상반신")] Upper,
        [InspectorName("얼굴")] Face,
        // 확대 %를 직접 적는다(가운데만 대상에 맞춘다).
        [InspectorName("직접")] Custom,
    }

    // 무대의 '유지되는 모습'(논리 상태). 상태 효과는 이 값을 끝 모습으로 바꾸고, 화면은 앞뒤 값 사이를 그린다.
    // 건너뛰기 · 이어 하기 · 미리보기는 이 값만 있으면 그 순간의 화면을 똑같이 만든다. 그리는 코드는 여기에 없다.
    // 거리(depth): 0 = 기준 평면, 클수록 카메라에서 멀다(단위는 무대를 그리는 쪽이 정한다).
    [Serializable]
    public sealed class StageState
    {
        // 지금 말하는 인물(해설이면 빈 값). 초점의 기본 대상.
        public string speaker = "";

        // 배경: ID(장소 등 — 무대가 그림을 찾는다)와 예외 그림(있으면 ID 대신).
        public string background = "";
        public Sprite backgroundSprite;
        // 그 배경의 지평선 높이(화면 자리의 세로: 기준 카메라에서 본 화면 비율, 아래가 0. 화면 밖이면 0 미만 · 1 초과).
        // 음수면 정하지 않은 것 — 무대가 이야기 설정의 눈높이를 쓴다. 인물은 이 선 쪽으로 작아지고, 바닥 자리에서 얼마나 먼지도 이 선으로 셈한다.
        public float horizon = -1f;

        // 깊이 켜기. 끄면 모두 한 평면에 선다(예전 방식) — 적어 둔 거리는 남고, 읽을 때 0이 된다(DepthOf · Flattened).
        public bool depthEnabled = true;

        public List<ActorState> actors = new List<ActorState>();
        public List<PropState> props = new List<PropState>();

        // 카메라: x · y는 옮김(화면 비율), z는 앞뒤(거리와 같은 단위). 확대는 1 = 원래.
        public Vector3 cameraPosition;
        public float cameraZoom = 1f;
        // 카메라를 맞춘 대상(인물 · 소품 · 카툰 컷 ID). 비었으면 위 좌표 · 확대 그대로. 대상이 무대에 없으면 좌표로 돌아간다.
        // 대상이 움직이면 카메라가 따라간다(자리를 그리는 순간에 읽는다). 얼마나 가까이가 '직접'이면 cameraZoom을 쓴다.
        public string cameraTarget = "";
        public CameraFraming cameraFraming = CameraFraming.Upper;

        public FocusMode focusMode = FocusMode.Speaker;
        public string focusTarget = "";
        public float focusDepth;

        // 카툰 프레임(그림이 든 팝업 패널). 여러 장이 함께 뜬다.
        public List<CutFrameState> frames = new List<CutFrameState>();

        // 풀일러(화면 가득한 그림).
        public bool illustrationShown;
        public string illustrationId = "";
        public Sprite illustration;
        // 풀일러의 구도: 옮김(화면 비율 — 그림이 그만큼 움직인다)과 확대(1 = 화면에 꼭 맞게).
        public Vector2 illustrationOffset;
        public float illustrationZoom = 1f;

        [Range(0, 0.5f)] public float letterbox;
        [Range(0, 1)] public float dim;

        // 장면이 음악을 정했는지(정하지 않았으면 게임의 음악을 건드리지 않는다).
        public bool musicSet;
        public AudioClip music;
        [Range(0, 1)] public float musicVolume = 1f;

        // 프로젝트가 더한 상태 효과의 값(날씨 · 시간대 등). 건너뛰기 · 이어 하기에 함께 따라간다.
        public List<CustomStateValue> custom = new List<CustomStateValue>();

        public ActorState Actor(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var actor in actors)
                if (actor.id == id)
                    return actor;
            return null;
        }

        public PropState Prop(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var prop in props)
                if (prop.id == id)
                    return prop;
            return null;
        }

        public CutFrameState Frame(string id)
        {
            foreach (var frame in frames)
                if (frame.id == id)
                    return frame;
            return null;
        }

        // 컷 안의 것은 "프레임/이름"으로 가리킨다(트윈의 대상 · 편집 화면의 줄 이름).
        public const char CutSeparator = '/';

        public static string CutPath(string frame, string content) => (frame ?? "") + CutSeparator + (content ?? "");

        // "프레임/이름"을 둘로 나눈다. 꼴이 아니면 거짓.
        public static bool SplitCut(string path, out string frame, out string content)
        {
            var at = string.IsNullOrEmpty(path) ? -1 : path.IndexOf(CutSeparator);
            frame = at > 0 ? path.Substring(0, at) : "";
            content = at > 0 ? path.Substring(at + 1) : "";
            return at > 0;
        }

        public CutContentState CutContent(string path) => SplitCut(path, out var frame, out var content) ? Frame(frame)?.Content(content) : null;

        public CustomStateValue Custom(string key, bool create = false)
        {
            foreach (var value in custom)
                if (value.key == key)
                    return value;
            if (!create) return null;
            var added = new CustomStateValue { key = key };
            custom.Add(added);
            return added;
        }

        // ── 깊이 · 초점을 읽는 법(무대는 이것으로 읽는다) ──

        public float DepthOf(ActorState actor) => depthEnabled && actor != null ? actor.depth : 0f;
        public float DepthOf(PropState prop) => depthEnabled && prop != null ? prop.depth : 0f;

        // 카메라 위치. 깊이를 끄면 앞뒤 움직임이 없다.
        public Vector3 CameraPosition => depthEnabled ? cameraPosition : new Vector3(cameraPosition.x, cameraPosition.y, 0f);

        // 초점 대상의 ID(말하는 인물 또는 고른 대상). 대상이 없는 방식이면 빈 값.
        public string FocusTargetId => focusMode == FocusMode.Speaker ? speaker : focusMode == FocusMode.Target ? focusTarget : "";

        // 초점이 맞는 거리. 깊이가 꺼졌거나, 초점을 껐거나, 대상이 무대에 없으면 거짓.
        public bool TryGetFocusDepth(out float depth)
        {
            depth = 0f;
            if (!depthEnabled || focusMode == FocusMode.Off) return false;
            if (focusMode == FocusMode.Depth)
            {
                depth = focusDepth;
                return true;
            }
            var id = FocusTargetId;
            var actor = Actor(id);
            if (actor != null)
            {
                depth = actor.depth;
                return true;
            }
            var prop = Prop(id);
            if (prop != null)
            {
                depth = prop.depth;
                return true;
            }
            return false;
        }

        // 깊이를 끈 모습을 그대로 적은 사본: 모든 거리 0, 카메라 앞뒤 0, 초점 끔. 깊이가 켜져 있으면 그냥 사본.
        public StageState Flattened()
        {
            var copy = Clone();
            if (depthEnabled) return copy;
            foreach (var actor in copy.actors) actor.depth = 0f;
            foreach (var prop in copy.props) prop.depth = 0f;
            copy.cameraPosition = CameraPosition;
            copy.focusMode = FocusMode.Off;
            copy.focusDepth = 0f;
            return copy;
        }

        public StageState Clone()
        {
            var copy = (StageState)MemberwiseClone();
            copy.actors = new List<ActorState>(actors.Count);
            foreach (var actor in actors) copy.actors.Add(actor.Clone());
            copy.props = new List<PropState>(props.Count);
            foreach (var prop in props) copy.props.Add(prop.Clone());
            copy.frames = new List<CutFrameState>(frames.Count);
            foreach (var frame in frames) copy.frames.Add(frame.Clone());
            copy.custom = new List<CustomStateValue>(custom.Count);
            foreach (var value in custom) copy.custom.Add(value.Clone());
            return copy;
        }
    }

    // 무대에 선 인물(스탠딩). 퇴장하면 목록에서 빠진다.
    [Serializable]
    public sealed class ActorState
    {
        public string id;
        public string expression = "";
        // 표정 ID 대신 직접 꽂은 그림(예외).
        public Sprite sprite;
        // 가로 위치(0 = 왼쪽 끝, 1 = 오른쪽 끝, 밖은 0 미만 · 1 초과).
        public float x = 0.5f;
        // 카메라와의 거리(0 = 기준 평면, 클수록 멀다).
        public float depth;
        public bool highlighted = true;
        // 투명도(0이면 안 보임).
        [Range(0, 1)] public float alpha = 1f;
        // 트윈 노드가 남기는 모습: 세로로 옮긴 만큼(화면 높이 비율, 위가 +) · 크기(1 = 원래) · 회전(도) · 곱하는 색.
        public float y;
        public float scale = 1f;
        public float rotation;
        public Color tint = Color.white;

        // 바닥 자리: 배경의 바닥 위 한 점을 딛고 선다 — ground = 발이 닿는 바닥의 높이(화면 자리의 세로), 가로는 x.
        // 얼마나 멀고 작게 보이는지는 무대가 배경의 지평선으로 셈한다(거리 칸은 쓰지 않는다). 거짓이면 전처럼 거리(depth)대로 선다.
        public bool grounded;
        public float ground;
        // 바닥을 걸어 옮겨 가는 중: 떠난 자리(가로 · 바닥에 서 있었나 · 그 높이)와 간 정도(0~1 — 땅 위에서의 비율. 화면에서는 가까울수록 빠르다).
        // 가는 곳은 x · grounded · ground에 이미 적혀 있다. 무대가 땅 위의 곧은 길로 잇는다.
        public bool walking;
        public float walk;
        public float walkFromX;
        public bool walkFromGrounded;
        public float walkFromGround;

        public bool Visible => alpha > 0f;

        public ActorState Clone() => (ActorState)MemberwiseClone();

        // 지금 자리에서 그 자리로 간 정도 k(0~1)의 모습을 적는다. 다 갔으면 그 자리에 선 것으로 남는다.
        public void WalkTo(float toX, bool toGrounded, float toGround, float k)
        {
            if (k <= 0f) return;
            if (k < 1f)
            {
                // 걷는 도중에 다시 걸으면 앞 걸음은 다 간 것으로 친다.
                walkFromX = x;
                walkFromGrounded = grounded;
                walkFromGround = ground;
            }
            walking = k < 1f;
            walk = k;
            x = toX;
            grounded = toGrounded;
            ground = toGround;
        }
    }

    // 무대에 놓인 소품 · 아이템. 숨기면 목록에서 빠진다.
    [Serializable]
    public sealed class PropState
    {
        public string id;
        public Sprite sprite;
        // 가운데 위치(화면 비율 0~1).
        public float x = 0.5f;
        public float y = 0.5f;
        public float depth;
        // 크기(화면 높이 비율).
        public float size = 0.2f;
        public bool highlighted = true;
        [Range(0, 1)] public float alpha = 1f;
        // 트윈 노드가 남기는 모습: 크기 배율(1 = 원래) · 회전(도) · 곱하는 색.
        public float scale = 1f;
        public float rotation;
        public Color tint = Color.white;

        public bool Visible => alpha > 0f;

        public PropState Clone() => (PropState)MemberwiseClone();
    }

    // 카툰 프레임 한 장: 마스크로 쓰는 모양 그림이 나타나고, 그 안(컷)에 일러 · 스탠딩 일러를 띄운다 — 안의 것은 프레임 모양 밖이 잘린다.
    [Serializable]
    public sealed class CutFrameState
    {
        public string id = "frame";
        // 프레임 모양(마스크 — 이 그림의 모양 밖은 잘린다).
        public Sprite sprite;
        // 가운데 위치(화면 비율 0~1)와 크기(화면 높이 비율).
        public float x = 0.5f;
        public float y = 0.5f;
        public float size = 0.6f;
        // 겹치는 순서(클수록 위).
        public int order;
        // 트윈 노드가 남기는 모습: 크기 배율(1 = 원래) · 회전(도) · 투명도 · 곱하는 색.
        public float scale = 1f;
        public float rotation;
        [Range(0, 1)] public float alpha = 1f;
        public Color tint = Color.white;
        // 컷 안의 것(뒤에 든 것이 위).
        public List<CutContentState> contents = new List<CutContentState>();

        public CutContentState Content(string contentId)
        {
            foreach (var content in contents)
                if (content.id == contentId)
                    return content;
            return null;
        }

        public CutFrameState Clone()
        {
            var copy = (CutFrameState)MemberwiseClone();
            copy.contents = new List<CutContentState>(contents.Count);
            foreach (var content in contents) copy.contents.Add(content.Clone());
            return copy;
        }
    }

    // 컷 안의 일러 하나: 그림이거나 인물의 스탠딩 일러(인물 ID + 표정). 자리 · 크기는 프레임 기준이다.
    [Serializable]
    public sealed class CutContentState
    {
        public string id = "";
        public Sprite sprite;
        // 스탠딩 일러: 그림이 비었으면 화면이 이 인물의 표정 그림을 찾는다.
        public string actor = "";
        public string expression = "";
        // 프레임 안 자리(0~1 — 0.5가 가운데)와 크기(프레임 높이 비율).
        public float x = 0.5f;
        public float y = 0.5f;
        public float size = 1f;
        public float scale = 1f;
        public float rotation;
        [Range(0, 1)] public float alpha = 1f;
        public Color tint = Color.white;

        public CutContentState Clone() => (CutContentState)MemberwiseClone();
    }

    [Serializable]
    public sealed class CustomStateValue
    {
        public string key;
        public string text;
        public float number;
        public UnityEngine.Object asset;

        public CustomStateValue Clone() => (CustomStateValue)MemberwiseClone();
    }

    // 가로 자리. '직접 지정'은 가로 위치 값을 그대로 쓴다.
    public enum StageSlot
    {
        [InspectorName("왼쪽 밖")] OffLeft,
        [InspectorName("왼쪽")] Left,
        [InspectorName("왼쪽 가운데")] CenterLeft,
        [InspectorName("가운데")] Center,
        [InspectorName("오른쪽 가운데")] CenterRight,
        [InspectorName("오른쪽")] Right,
        [InspectorName("오른쪽 밖")] OffRight,
        [InspectorName("직접 지정")] Custom,
    }

    public static class StageSlots
    {
        public static float X(StageSlot slot, float custom)
        {
            switch (slot)
            {
                case StageSlot.OffLeft: return -0.25f;
                case StageSlot.Left: return 0.2f;
                case StageSlot.CenterLeft: return 0.35f;
                case StageSlot.Center: return 0.5f;
                case StageSlot.CenterRight: return 0.65f;
                case StageSlot.Right: return 0.8f;
                case StageSlot.OffRight: return 1.25f;
                default: return custom;
            }
        }
    }

    // ── 무대(그리는 쪽)와의 약속 ──────────────────────────────

    // 장면을 실제로 그리는 쪽(무대 · 글상자 · 선택지 UI). 실행기는 '언제 무엇을'만 정하고 그리기는 여기에 맡긴다.
    public interface IStoryStage
    {
        // 그 순간의 모습을 그린다: 계산한 무대(frame.State — 트윈이 섞인 값) · 진행 중인 한 번짜리 연출(frame.Live — 흔들기 · 번쩍임 …의 진행도) ·
        // 방금 시작한 것(frame.Started — 소리 · 파티클처럼 한 번 내는 것은 여기서 낸다. 건너뛰거나 조용히 지나간 것은 들지 않는다).
        // 프레임마다 · 클릭 · 고르기 뒤 · 이어 하기 뒤에 불린다. 앞의 모습에 기대지 말고 늘 frame대로 그린다 — 연출 탭의 미리보기와 같은 값이다.
        void Present(TweenFrame frame);

        // 대사를 띄운다(글자는 SetVisibleCharacters만큼 보인다). speakerName은 보일 이름(해설이면 빈 값).
        // line이 클릭 대기(ClickNode)면 글상자를 숨기고 클릭만 기다린다.
        void ShowLine(LineNode line, string speakerName, string text);
        void SetVisibleCharacters(int count);

        // 고를 것들을 띄운다(node가 null이거나 목록이 비면 숨긴다). 띄우는 방식은 node.presentation과 고를 것마다의 대상을 본다.
        void ShowChoices(ChoiceNode node, IReadOnlyList<StoryChoice> choices);

        // 장면이 끝났다.
        void Hide();
    }
}
