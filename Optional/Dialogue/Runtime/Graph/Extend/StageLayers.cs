// 무대 층(API 문서 '무대 층'): 프로젝트가 무대에 그림을 더하는 자리. 새 연출 노드가 남긴 값(state.Custom) · 진행 중인 효과(frame.Live · frame.Moving)를
// 읽어 그린다. IStageLayer를 구현한 클래스는 찾아서 무대마다 하나씩 만들어진다(등록 코드 없음) — 게임의 무대와 연출 탭 미리보기의 무대가 같은 층을 쓴다.
// 그리기 규칙은 무대와 같다: 늘 받은 frame대로 그린다(앞 프레임에 기대지 않는다 — 되감기 · 건너뛰기 · 미리보기가 같은 그림을 낸다).
using UnityEngine;

namespace GBible.Dialogue
{
    public interface IStageLayer
    {
        // 무대가 그 순간의 모습을 그릴 때마다(무대의 기본 그림을 그린 뒤) 불린다. 필요한 부품은 canvas.Part로 받는다 — 이번에 받지 않은 부품은 무대가 치운다.
        void Draw(TweenFrame frame, IStageCanvas canvas);
    }

    // 부품이 서는 곳.
    public enum StageSpace
    {
        // 무대 안(인물 · 소품과 같은 공간): 카메라가 옮겨 가면 함께 움직이고, 거리만큼 뒤에 선다. 자리는 canvas.StagePoint.
        Stage,
        // 화면에 붙음(카메라 앞 일정한 거리 — 어둡게 · 번쩍임과 같다): 카메라가 움직여도 화면에 그대로. 자리는 canvas.OverlayPoint, 크기는 canvas.OverlaySize.
        Overlay,
    }

    // 층이 받는 그림판(무대가 만든다).
    public interface IStageCanvas
    {
        Camera Camera { get; }
        // 소리 · 프리팹처럼 한 번 내보내는 것을 내도 되나(연출 탭 미리보기는 거짓 — 그림만 그린다).
        bool LiveOutput { get; }
        // 기준 평면(거리 0)에서 화면 높이 1(화면 비율)이 되는 월드 길이. 무대 안 부품의 크기는 이것에 곱한다.
        float ViewHeight { get; }
        // 무대 안 자리(부품의 localPosition): 화면 비율(0~1, 왼쪽 아래가 0) + 거리(0 = 기준 평면, 클수록 멀다 — 인물의 거리와 같은 단위).
        // 기준 카메라에서 그 화면 자리로 보이게 놓는다(멀수록 같은 크기가 작게 보인다).
        Vector3 StagePoint(Vector2 screen, float depth);
        // 화면에 붙는 자리(부품의 localPosition)와 그 평면에서 화면 전체의 가로 · 세로(월드 길이).
        Vector3 OverlayPoint(Vector2 screen);
        Vector2 OverlaySize { get; }
        // 지금 무대에 그려진 인물 · 소품 · 카툰 프레임(ID)의 뿌리. 없으면 null. 붙여 그릴 때 자리 · 크기를 읽는다(바꾸지 않는다).
        // 무대 안(Stage) 부품과 같은 좌표계다 — 뿌리의 localPosition · localRotation · localScale을 부품에 그대로 옮기면 겹친다.
        Transform FigureOf(string id);
        // 그 모습에서 대상(인물 · 소품 · 카툰 컷)의 한 점(무대 부품의 좌표). up = 대상의 키에서 그 점의 높이(0 = 바닥 · 1 = 꼭대기).
        // 그려진 그림이 아니라 자료에서 셈한다(카메라를 대상에 맞출 때와 같은 자리). 무대에 없으면 거짓.
        bool TargetPoint(StageState state, string id, float up, out Vector3 point);
        // 카툰 프레임 하나의 그리는 순서 첫 칸(지금 그려져 있지 않으면 -1). 한 장은 StageOrders.FrameBand칸:
        // +0 테두리 자리 · +1 바탕(모양 그림) · +2부터 컷 안의 일러. 그 프레임의 마스크는 +1 ~ +(FrameBand − 1)에만 듣는다.
        int FrameOrder(string frameId);
        // 부품(무대 안 SpriteRenderer)을 그 모습(state)의 배경과 똑같이 맞춘다 — 같은 거리 · 자리 · 크기 · 그림(그림 없이 ID만 있으면 무대가 쓰는 자리용 색).
        // 순서(sortingOrder)와 투명도(color.a를 곱해서)는 층이 정한다. 그 모습에 배경이 없으면 거짓(부품은 그대로).
        bool FitBackground(SpriteRenderer part, StageState state);
        // 이 층의 부품 하나(key마다 하나 — 없으면 만든다). T는 SpriteRenderer · SpriteMask · TextMesh · LineRenderer 같은 컴포넌트,
        // Transform이면 빈 오브젝트. 선(LineRenderer · TrailRenderer)에는 스프라이트 기본 재질, 글(TextMesh)에는 무대 글꼴이 들어 있다.
        T Part<T>(string key, StageSpace space = StageSpace.Stage) where T : Component;
        // 흰 네모 그림(1×1 월드 단위, 가운데 기준) — 색 상자 · 막 · 띠를 그릴 때 색을 입혀 크기만 늘린다.
        Sprite White { get; }
    }

    // 무대가 그리는 순서(SpriteRenderer.sortingOrder). 층은 이 사이에 끼워 그린다.
    public static class StageOrders
    {
        public const int Background = -100;
        // 인물 · 소품은 0부터 거리 순으로 한 칸에 둘씩(먼 것이 아래).
        public const int Standing = 0;
        public const int Illustration = 500;
        // 카툰 프레임은 여기부터 한 장에 FrameBand칸(순서가 큰 프레임이 위 — 한 장의 첫 칸은 canvas.FrameOrder).
        public const int Frames = 1000;
        public const int FrameBand = 20;
        public const int Dim = 3000;
        public const int Flash = 3100;
        public const int Letterbox = 3200;
        public const int Caption = 3300;
    }
}
