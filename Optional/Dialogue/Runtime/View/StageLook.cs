// 프로젝트가 무대의 그리는 방식에 손대는 자리(게임 값이 아니다): 무대 카메라에 거는 화면 보정과 인물 그림의 재질.
// 게임과 편집기 미리보기가 같은 무대를 쓰므로, 플레이 밖에서도 걸려 있어야 한다 — [RuntimeInitializeOnLoadMethod]와 편집기의 [InitializeOnLoadMethod] 둘 다에서 건다.
using System;
using UnityEngine;

namespace GBible.Dialogue
{
    // 무대 카메라 하나에 건 보정. 무대가 사라질 때 Dispose한다.
    public interface IStageGrade : IDisposable
    {
        // 지금 배경 그림이 있나(없으면 보정을 끈다 — 자리용 색 상자는 보정하지 않는다).
        void Set(bool on);
    }

#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class StageLook
    {
        // 무대 카메라가 생길 때 부른다(보정을 걸어 돌려준다).
        public static Func<Camera, IStageGrade> NewGrade;
        // 인물 그림(스탠딩)의 재질. null이면 스프라이트 기본 재질.
        public static Func<Material> CharacterMaterial;
        // 무대가 만든 인물용 재질(초점 흐림)에 프로젝트의 인물 표시를 한다.
        public static Action<Material> MarkCharacter;
    }
}
