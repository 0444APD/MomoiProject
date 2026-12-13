// DB 종류 '대화 배경': 대화 장면의 배경 그림마다 한 번 정해 두는 원근 값. '배경' 노드가 그 그림을 쓰면 무대가 이 값을 읽는다(Client/StoryStage.cs).
// 바닥을 딛고 선 인물(모션 › 이동 › 바닥 자리로)의 크기는 두 값에서 나온다:
//   지평선     바닥이 멀어지며 모이는 높이. 인물이 멀어질수록 얼마나 빨리 작아지는지를 정한다.
//   그린 눈높이 그림을 그린 눈의 높이(cm) = 지평선이 바닥에 선 인물의 몸을 지나는 높이. 그 그림 안에서 인물이 얼마나 크게 서는지를 정한다.
// 새 배경 그림을 넣으면 AI가 그림을 보고 두 값을 적는다(Modules/Dialogue.md '대화 배경'). 전투 배경(DB › 전투 배경)과는 따로다.
using System.Collections.Generic;
using GBible;
using GBible.Data;
using UnityEngine;

namespace GBible.Dialogue
{
    [Database("대화 배경", Group = "다이얼로그 시스템", Order = 12, IdPrefix = "storyBg", DeveloperAuthored = true)]
    public sealed class StoryBackgroundData : GameData
    {
        [FieldLabel("그림")] public Sprite picture;
        [FieldLabel("지평선"), Range(0f, 1f), Tooltip("그림에서 바닥이 멀어지며 모이는 높이 — 0 = 그림 아래 끝, 1 = 위 끝. 땅과 하늘 · 바다와 하늘이 만나는 줄, 방이면 바닥 줄눈을 이은 선들이 만나는 높이. 바닥에 선 인물은 멀어질수록 이 높이 쪽으로 작아진다.")]
        public float horizon = 0.5f;
        [FieldLabel("그린 눈높이"), Min(0f), Tooltip("cm. 그림을 그린 눈의 높이 — 바닥에 선 인물의 몸에서 지평선이 지나는 높이다(75면 키 150인 인물의 허리). 낮출수록 인물이 그림 안에서 크게 선다. 가구 · 문 옆에 세워 보고 어울리게 맞춘다. 0이면 앞에 선 인물의 크기에서 저절로 정한다.")]
        public float eyeHeight;

        public override void ValidateData(IValidationContext context)
        {
            if (picture == null) context.Warning("그림이 비어 있습니다.");
        }

        // 그 그림의 항목(없으면 null).
        public static StoryBackgroundData Of(IEnumerable<StoryBackgroundData> all, Sprite picture)
        {
            if (all == null || picture == null) return null;
            foreach (var one in all)
                if (one != null && one.picture == picture)
                    return one;
            return null;
        }
    }
}
