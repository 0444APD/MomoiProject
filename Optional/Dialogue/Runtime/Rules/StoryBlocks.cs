// 이야기 쪽 결과 Block — 테스트 명령과 DB 결과 칸이 이야기 값 · 지도 진행을 건드릴 때 쓴다(행동을 거친다).
using System;
using System.Collections.Generic;
using GBible;
using GBible.Data;

namespace GBible.Dialogue
{
    [Serializable, BlockInfo("이야기 플래그 정하기", Category = "이야기", Description = "이야기 값(플래그)을 켜거나 끕니다.")]
    public class SetStoryFlagReward : Reward
    {
        [FieldLabel("플래그 이름")] public string flag = "";
        [FieldLabel("켜짐")] public bool on = true;

        public override RewardEffect Effect => RewardEffect.Reversible;
        public override void Grant(GameSession session) =>
            session.Game.Do(new ChangeStoryValues { Changes = new List<StoryChange> { new SetFlag { flag = flag, on = on } } });
        public override string Describe(INameResolver names) => $"이야기 플래그 {flag} = {(on ? "켬" : "끔")}";

        public override void Validate(IValidationContext context)
        {
            if (string.IsNullOrWhiteSpace(flag)) context.Error("플래그 이름이 비어 있습니다.");
        }
    }

    [Serializable, BlockInfo("이야기 숫자 더하기", Category = "이야기", Description = "이야기 값(숫자)에 더합니다(음수면 뺍니다).")]
    public class AddStoryNumberReward : Reward
    {
        [FieldLabel("값 이름")] public string value = "";
        [FieldLabel("더할 양")] public double amount = 1;

        public override RewardEffect Effect => RewardEffect.Reversible;
        public override void Grant(GameSession session) =>
            session.Game.Do(new ChangeStoryValues { Changes = new List<StoryChange> { new AddNumber { value = value, amount = amount } } });
        public override string Describe(INameResolver names) => $"이야기 숫자 {value} + {amount:0.##}";

        public override void Validate(IValidationContext context)
        {
            if (string.IsNullOrWhiteSpace(value)) context.Error("값 이름이 비어 있습니다.");
        }
    }

    [Serializable, BlockInfo("이야기 노드 끝내기", Category = "이야기", Description = "스토리 지도의 지금 노드를 그 결과 이름으로 끝내고 다음 노드로 갑니다. 결과 이름을 비우면 선이 이어진 첫 결과로 갑니다. 결과를 스스로 내는 노드(전투)는 그 결과를 씁니다.")]
    public class CompleteStoryNodeReward : Reward
    {
        [FieldLabel("결과 이름(비우면 첫 결과)")] public string result = "";

        public override RewardEffect Effect => RewardEffect.Reversible;

        public override void Grant(GameSession session)
        {
            var game = session.Game;
            var name = result;
            if (string.IsNullOrEmpty(name))
            {
                var wired = StoryRules.WiredResults(game);
                if (wired.Count > 0) name = wired[0];
            }
            game.Do(new CompleteStoryNode { result = name });
        }

        public override string Describe(INameResolver names) => string.IsNullOrEmpty(result) ? "이야기 노드를 첫 결과로 끝내기" : $"이야기 노드를 결과 {result}(으)로 끝내기";
    }

    // ── 다른 규칙(전투 설정 · 기믹의 '넣을 조건' …)이 이야기 값을 읽는 Block ──

    [Serializable, BlockInfo("이야기 플래그", Category = "이야기", Description = "이야기 값(플래그)이 켜져 있는지 봅니다. 이야기에서 고른 것에 따라 다른 규칙을 바꿀 때 씁니다.")]
    public class StoryFlagIs : SimpleCondition
    {
        [FieldLabel("플래그 이름")] public string flag = "";
        [FieldLabel("켜짐")] public bool on = true;

        protected override bool Check() => new GameStoryValues(Game).GetFlag(flag) == on;
        public override string Describe(INameResolver names) => $"이야기 플래그 {flag} {(on ? "켜짐" : "꺼짐")}";
    }

    [Serializable, BlockInfo("이야기 숫자", Category = "이야기", Description = "이야기 값(숫자)을 기준과 견줍니다.")]
    public class StoryNumberIs : SimpleCondition
    {
        [FieldLabel("값 이름")] public string value = "";
        [FieldLabel("비교")] public GBible.Dialogue.CompareOp op = GBible.Dialogue.CompareOp.GreaterOrEqual;
        [FieldLabel("기준")] public double amount = 1;

        protected override bool Check() => NumberCondition.Compare(new GameStoryValues(Game).GetNumber(value), op, amount);
        public override string Describe(INameResolver names) => $"이야기 숫자 {value} {NumberCondition.Symbol(op)} {amount:0.##}";
    }
}
