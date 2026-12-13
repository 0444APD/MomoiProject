using System;
using UnityEngine;

namespace GBible.Dialogue
{
    // 흐림: 놓인 줄의 대상(인물 · 소품)을, 화면 줄에 놓으면 장면 전체(배경 · 인물 · 소품)를 그 세기로 흐리게 남긴다. 세기 0으로 다시 또렷하게.
    // 그리는 것은 무대(StoryStage)의 흐림 재질이다 — 초점 노드의 흐림과 겹치면 센 쪽. 카툰 컷 · 풀일러는 흐려지지 않는다.
    [Serializable, StoryNode("흐림", Category = "화면", Graphs = GraphKinds.SceneAndPreset)]
    public sealed class BlurEffect : EffectNode
    {
        [StoryField("대상", Lane = true, EmptyLane = TweenLanes.Screen)] public string target = "";
        [StoryField("세기", Steps = "또렷=0|약=0.3|중=0.6|강=1")] [Range(0, 1)] public float amount = 0.6f;

        public override bool IsState => true;
        public override string Summary => $"{(string.IsNullOrEmpty(target) ? "화면" : target)} · {amount:0.##}";

        public override void ApplyTo(StageState state, EffectContext context)
        {
            var id = !string.IsNullOrEmpty(target) ? target : context?.Target ?? "";
            state.Custom(string.IsNullOrEmpty(id) ? StoryStage.BlurKey : StoryStage.BlurKey + ":" + id, true).number = Mathf.Clamp01(amount);
        }
    }
}
