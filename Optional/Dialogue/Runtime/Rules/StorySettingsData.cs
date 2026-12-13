using System.Collections.Generic;
using GBible;
using GBible.Data;
using UnityEngine;

namespace GBible.Dialogue
{
    // DB › 이야기 설정(항목 하나): 새 게임이 시작하는 스토리 지도와, 게임이 쓰는 그 밖의 지도.
    [Database("이야기 설정", Group = "다이얼로그 시스템", Order = 10, IdPrefix = "story", Single = true)]
    public sealed class StorySettingsData : GameData
    {
        [FieldLabel("시작 지도"), Tooltip("새 게임이 시작하는 스토리 지도.")]
        public StoryMapAsset startMap;
        [FieldLabel("시작 ID"), Tooltip("시작 지도의 어느 시작 노드에서 출발하나(시작 노드의 ID).")]
        public string startId = MapStartNode.DefaultId;
        [FieldLabel("그 밖의 지도"), Tooltip("시작 지도 말고 따로 여는 지도(테스트용 지도 등).")]
        public List<StoryMapAsset> maps = new List<StoryMapAsset>();
        // 대사에 적은 표정으로 바뀔 때 앞 표정에서 새 표정으로 겹쳐 바뀌는 시간. 연출 노드 '등장'의 크로스는 노드의 속도를 쓴다.
        [FieldLabel("표정이 바뀌는 시간"), Min(0f), Tooltip("초. 대사의 표정 칸으로 표정이 바뀔 때 앞 그림 위로 새 그림이 서서히 나타난다. 0이면 바로 바뀐다.")]
        public float expressionFade = 0.25f;
        // 카메라를 맞춘 대상이 움직이면 카메라가 조금 늦게, 부드럽게 따라간다.
        [FieldLabel("카메라가 따라가는 늦기"), Min(0f), Tooltip("초. 카메라를 맞춘 대상이 움직일 때 카메라가 이만큼 늦게 부드럽게 따라간다. 0이면 딱 붙어 따라간다.")]
        public float cameraFollowTime = 0.3f;

        // 대화 무대에 서는 인물(스탠딩 그림)의 크기 · 자리. 발을 화면 아래 밖에 둬서 허벅지쯤부터 위가 보이게 한다.
        // 크기는 그림 전체가 아니라 인물의 키(발 → 머리 꼭대기)로 — 캐릭터마다 '키'(cm)와 '그림 속 키'(DB › 캐릭터)가 있어 실제 키 비율대로 보인다.
        // 원근: 인물은 눈높이 선(= 배경의 지평선)을 중심으로 멀수록 작아진다 — 같은 바닥에 선 사람은 거리와 상관없이 지평선이 몸의 같은 높이를 지난다.
        [FieldLabel("인물 키"), Min(0.05f), Tooltip("키가 '기준 키'인 인물의 발부터 머리 꼭대기까지의 높이(화면 높이 비율). 다른 인물은 키 비율대로 커지고 작아진다. 발 높이와 더해 1보다 크면 머리가 화면 밖.")]
        public float standingHeight = 1.4f;
        [FieldLabel("기준 키"), Min(1f), Tooltip("cm. 이 키인 인물이 '인물 키'만큼 보인다. 캐릭터의 키가 0이면 이 키로 친다.")]
        public float referenceHeight = 150f;
        [FieldLabel("인물 발 높이"), Tooltip("거리 0에 선 인물의 그림 아래 끝(발)이 오는 높이 — 화면 아래에서 잰 비율, 음수면 화면 아래 밖. 머리 꼭대기 = 발 높이 + 인물 키 × 키 비율.")]
        public float standingFeet = -0.56f;
        [FieldLabel("눈높이(지평선)"), Range(0f, 1f), Tooltip("화면 아래에서 잰 비율. 멀리 선 인물은 이 높이 쪽으로 작아진다(배경 그림의 지평선에 맞추면 원근이 맞는다). 인물의 크기 · 회전도 이 높이를 중심으로.")]
        public float eyeLevel = 0.5f;

        // 씬 전환(검은 페이드 — 이야기 ↔ 전투 · 타이틀 · 전투 다시 시작). 페이드는 짧게, 검은 화면은 조금 길어도 된다 — 합쳐 1초쯤.
        [FieldLabel("씬 전환: 어두워지는 시간"), Min(0f), Tooltip("초. 씬이 바뀔 때 화면이 검게 덮이는 데 걸리는 시간.")]
        public float sceneFadeOut = 0.2f;
        [FieldLabel("씬 전환: 검은 화면 시간"), Min(0f), Tooltip("초. 완전히 검은 채로 머무는 시간. 다음 씬을 여는 데 이보다 오래 걸리면 다 열릴 때까지 검다.")]
        public float sceneBlack = 0.6f;
        [FieldLabel("씬 전환: 밝아지는 시간"), Min(0f), Tooltip("초. 검은 화면이 걷히는 데 걸리는 시간.")]
        public float sceneFadeIn = 0.2f;

        public override void ValidateData(IValidationContext context)
        {
            if (startMap == null) context.Warning("시작 지도가 비어 있습니다 — 새 게임을 시작할 수 없습니다.");
            else if (startMap.StartNode(startId) == null) context.Warning($"시작 지도에 시작 ID '{startId}'인 시작 노드가 없습니다.");
        }
    }
}
