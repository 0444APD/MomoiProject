// DB 종류 '캐릭터' 틀(GBible 다이얼로그 — Modules/Dialogue.md 2절): 대화 무대의 인물 ID = 이 항목의 ID. 표정(표정 ID → 스탠딩 그림) · 키를 지닌다.
// 프로젝트에 이미 캐릭터 종류가 있으면 이 파일을 쓰지 않고 그 종류에 IStoryCharacter만 구현한다(전투 모델 · 초상 같은 칸은 그 종류에 그대로 둔다).
// 보일 이름은 텍스트 키 '<ID>.name'.
// 복사할 곳: Assets/MomoiProject/Code/Rules/CharacterData.cs
using System;
using System.Collections.Generic;
using GBible;
using GBible.Data;
using GBible.Dialogue;
using UnityEngine;

namespace GBible.Dialogue.Tests
{
    [Serializable, DataRow]
    public sealed class CharacterExpression
    {
        [FieldLabel("표정 ID"), Tooltip("대사 · 연출 노드의 표정 칸에 적는 이름(예: 00 · smile). 이 캐릭터 안에서만 겹치지 않으면 된다.")] public string id = "";
        [FieldLabel("스탠딩 그림")] public Sprite sprite;
    }

    [Database("캐릭터", Group = "DB", Order = 20, IdPrefix = "character", DeveloperAuthored = true)]
    public sealed class CharacterData : GameData, IStoryCharacter
    {
        [FieldLabel("표정"), Tooltip("표정 ID와 그 스탠딩 그림. 대사 · 연출 노드의 표정 칸이 이 ID를 고른다.")]
        public List<CharacterExpression> expressions = new List<CharacterExpression>();
        [FieldLabel("기본 표정"), Tooltip("표정 칸을 비웠을 때 보일 표정 ID(비우면 첫 표정).")] public string defaultExpression = "";
        [FieldLabel("키"), Min(0f), Tooltip("cm. 대화 무대에서 인물들의 키가 이 비율로 보인다. 0이면 DB › 이야기 설정의 '기준 키'.")] public float height;
        [FieldLabel("그림 속 키"), Min(0.05f), Tooltip("스탠딩 그림에서 발(그림 아래 끝)부터 머리 꼭대기까지가 그림 높이의 몇 배인가(머리 위 장식 · 들고 있는 것은 빼고). 표정 그림들은 같은 크기여야 한다.")] public float pictureHeight = 1f;

        public Sprite SpriteOf(string expression)
        {
            var key = string.IsNullOrEmpty(expression) ? DefaultId : expression;
            foreach (var row in expressions)
                if (row != null && row.id == key)
                    return row.sprite;
            return null;
        }

        public IEnumerable<string> ExpressionIds
        {
            get
            {
                foreach (var row in expressions)
                    if (row != null) yield return row.id;
            }
        }

        public float Height => height;
        public float PictureHeight => pictureHeight;

        public string DefaultId => !string.IsNullOrEmpty(defaultExpression) ? defaultExpression : expressions.Count > 0 ? expressions[0].id : "";
    }
}
