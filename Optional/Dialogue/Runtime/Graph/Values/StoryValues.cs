using System;
using System.Collections.Generic;
using UnityEngine;

namespace GBible.Dialogue
{
    // 이야기 값(이름 붙은 플래그 · 숫자) 읽기. 조건이 이것으로 읽는다.
    public interface IStoryValueReader
    {
        // 없는 이름이면 0.
        double GetNumber(string name);
        // 없는 이름이면 거짓.
        bool GetFlag(string name);
    }

    // 이야기 값 쓰기. 값 바꾸기(StoryChange)가 이것으로 쓴다 — 게임 쪽이 '바꿔도 되는 때'에만 넘겨준다.
    public interface IStoryValueWriter : IStoryValueReader
    {
        void SetNumber(string name, double value);
        void SetFlag(string name, bool value);
    }

    // 게임 쪽이 구현하는 이야기 값 창구. 실행기는 값을 직접 바꾸지 않고 요청만 한다(게임 쪽에서는 되돌릴 수 있는 행동으로 돌 수 있다).
    public interface IStoryValues : IStoryValueReader
    {
        // 값 바꾸기 한 묶음. 됐으면 null, 안 됐으면 플레이어에게 보일 실패 글을 돌려준다.
        // 실패하면 묶음 전체가 바뀌지 않아야 한다. request.DryRun이면 되는지만 보고 아무것도 남기지 않는다.
        string Apply(StoryChangeRequest request);
    }

    // 확률로 갈리는 결과에 쓰는 난수. 게임 쪽이 넣는다(실행기는 스스로 난수를 만들지 않는다).
    public interface IStoryRandom
    {
        // 0 이상 1 미만. purpose는 무엇을 뽑는지(장면 · 선택지 ID — 게임 쪽 난수 흐름 이름으로 쓸 수 있다).
        // 아직 값이 없으면(멀티 클라이언트가 서버의 값을 기다림) NaN — 실행기가 기다렸다가 같은 선택을 다시 고른다.
        double Next(string purpose);
    }

    public enum StoryChangeSource
    {
        // '값 바꾸기' 노드.
        SetValues,
        // 선택지의 비용.
        Cost,
    }

    public sealed class StoryChangeRequest
    {
        public readonly string Scene;
        public readonly string Node;
        public readonly IReadOnlyList<StoryChange> Changes;
        public readonly StoryChangeSource Source;
        public readonly bool DryRun;
        // 비용이면 고른 선택지의 ID(아니면 null).
        public readonly string Option;

        public StoryChangeRequest(string scene, string node, IReadOnlyList<StoryChange> changes, StoryChangeSource source, bool dryRun, string option = null)
        {
            Scene = scene;
            Node = node;
            Changes = changes;
            Source = source;
            DryRun = dryRun;
            Option = option;
        }
    }

    // 값 바꾸기가 안 될 때 던진다(메시지는 플레이어에게 보일 글, Key는 번역 키).
    public sealed class StoryFailure : Exception
    {
        public string Key { get; }

        public StoryFailure(string key, string message) : base(message)
        {
            Key = key;
        }
    }

    // ── 조건 ─────────────────────────────────────────────────
    // 프로젝트는 StoryCondition을 상속해 자기 조건을 더한다([SerializeReference] 칸이라 그대로 고를 수 있다).

    [Serializable]
    public abstract class StoryCondition
    {
        public abstract bool Evaluate(IStoryValueReader values);
        public virtual string Summary => GetType().Name;
    }

    public enum CompareOp
    {
        [InspectorName("=")] Equal,
        [InspectorName("≠")] NotEqual,
        [InspectorName(">")] Greater,
        [InspectorName("≥")] GreaterOrEqual,
        [InspectorName("<")] Less,
        [InspectorName("≤")] LessOrEqual,
    }

    [Serializable]
    public sealed class NumberCondition : StoryCondition
    {
        public string value = "";
        public CompareOp op = CompareOp.GreaterOrEqual;
        public double amount;

        public override bool Evaluate(IStoryValueReader values) => Compare(values.GetNumber(value), op, amount);
        public override string Summary => $"{value} {Symbol(op)} {amount:0.##}";

        public static bool Compare(double left, CompareOp op, double right)
        {
            switch (op)
            {
                case CompareOp.Equal: return Math.Abs(left - right) < 1e-9;
                case CompareOp.NotEqual: return Math.Abs(left - right) >= 1e-9;
                case CompareOp.Greater: return left > right;
                case CompareOp.GreaterOrEqual: return left >= right;
                case CompareOp.Less: return left < right;
                default: return left <= right;
            }
        }

        public static string Symbol(CompareOp op)
        {
            switch (op)
            {
                case CompareOp.Equal: return "=";
                case CompareOp.NotEqual: return "≠";
                case CompareOp.Greater: return ">";
                case CompareOp.GreaterOrEqual: return "≥";
                case CompareOp.Less: return "<";
                default: return "≤";
            }
        }
    }

    [Serializable]
    public sealed class FlagCondition : StoryCondition
    {
        public string flag = "";
        public bool expected = true;

        public override bool Evaluate(IStoryValueReader values) => values.GetFlag(flag) == expected;
        public override string Summary => expected ? flag : "!" + flag;
    }

    // 모두 참(비면 참).
    [Serializable]
    public sealed class AllCondition : StoryCondition
    {
        [SerializeReference] public List<StoryCondition> conditions = new List<StoryCondition>();

        public override bool Evaluate(IStoryValueReader values)
        {
            foreach (var condition in conditions)
                if (condition != null && !condition.Evaluate(values))
                    return false;
            return true;
        }

        public override string Summary => $"모두({conditions.Count})";
    }

    // 하나라도 참(비면 거짓).
    [Serializable]
    public sealed class AnyCondition : StoryCondition
    {
        [SerializeReference] public List<StoryCondition> conditions = new List<StoryCondition>();

        public override bool Evaluate(IStoryValueReader values)
        {
            foreach (var condition in conditions)
                if (condition != null && condition.Evaluate(values))
                    return true;
            return false;
        }

        public override string Summary => $"하나라도({conditions.Count})";
    }

    [Serializable]
    public sealed class NotCondition : StoryCondition
    {
        [SerializeReference] public StoryCondition condition;

        public override bool Evaluate(IStoryValueReader values) => condition == null || !condition.Evaluate(values);
        public override string Summary => "아님: " + (condition?.Summary ?? "없음");
    }

    // ── 값 바꾸기 ─────────────────────────────────────────────
    // 프로젝트는 StoryChange를 상속해 자기 바꾸기를 더한다. 안 되는 일이면 Apply에서 StoryFailure를 던진다.

    [Serializable]
    public abstract class StoryChange
    {
        public abstract void Apply(IStoryValueWriter values);
        public virtual string Summary => GetType().Name;
    }

    [Serializable]
    public sealed class SetNumber : StoryChange
    {
        public string value = "";
        public double amount;

        public override void Apply(IStoryValueWriter values) => values.SetNumber(value, amount);
        public override string Summary => $"{value} = {amount:0.##}";
    }

    [Serializable]
    public sealed class AddNumber : StoryChange
    {
        public const string NotEnoughKey = "storyGraph.notEnough";

        public string value = "";
        public double amount = 1;
        // 끄면 결과가 0보다 작아질 때 실패한다(비용처럼 모자라면 안 되는 값).
        public bool allowNegative = true;

        public override void Apply(IStoryValueWriter values)
        {
            var result = values.GetNumber(value) + amount;
            if (!allowNegative && result < 0) throw new StoryFailure(NotEnoughKey, $"'{value}'이(가) 모자랍니다.");
            values.SetNumber(value, result);
        }

        public override string Summary => $"{value} {(amount >= 0 ? "+" : "−")} {Math.Abs(amount):0.##}";
    }

    [Serializable]
    public sealed class SetFlag : StoryChange
    {
        public string flag = "";
        public bool on = true;

        public override void Apply(IStoryValueWriter values) => values.SetFlag(flag, on);
        public override string Summary => on ? flag + " 켜기" : flag + " 끄기";
    }

    // 선택지의 비용: 이야기 값(숫자)을 그만큼 쓴다. 모자라면 고를 수 없다.
    [Serializable]
    public sealed class StoryCost
    {
        public string value = "";
        public double amount = 1;
    }

    // ── 기본 구현 ─────────────────────────────────────────────

    [Serializable]
    public sealed class StoryNumberValue
    {
        public string name;
        public double value;
    }

    [Serializable]
    public sealed class StoryFlagValue
    {
        public string name;
        public bool value;
    }

    // 메모리에 든 이야기 값. 테스트 · 미리보기 · 다른 저장 수단이 없는 프로젝트가 그대로 쓴다(JsonUtility로 저장할 수 있는 모양).
    [Serializable]
    public sealed class StoryValueBag : IStoryValues, IStoryValueWriter
    {
        public List<StoryNumberValue> numbers = new List<StoryNumberValue>();
        public List<StoryFlagValue> flags = new List<StoryFlagValue>();

        public double GetNumber(string name)
        {
            foreach (var entry in numbers)
                if (entry.name == name)
                    return entry.value;
            return 0;
        }

        public bool GetFlag(string name)
        {
            foreach (var entry in flags)
                if (entry.name == name)
                    return entry.value;
            return false;
        }

        public void SetNumber(string name, double value)
        {
            foreach (var entry in numbers)
                if (entry.name == name)
                {
                    entry.value = value;
                    return;
                }
            numbers.Add(new StoryNumberValue { name = name, value = value });
        }

        public void SetFlag(string name, bool value)
        {
            foreach (var entry in flags)
                if (entry.name == name)
                {
                    entry.value = value;
                    return;
                }
            flags.Add(new StoryFlagValue { name = name, value = value });
        }

        // 사본에 먼저 해 보고, 모두 되면 그 결과를 받아들인다(중간에 실패하면 아무것도 바뀌지 않는다).
        public string Apply(StoryChangeRequest request)
        {
            var trial = Clone();
            try
            {
                foreach (var change in request.Changes)
                    change?.Apply(trial);
            }
            catch (StoryFailure failure)
            {
                return failure.Message;
            }
            if (request.DryRun) return null;
            numbers = trial.numbers;
            flags = trial.flags;
            return null;
        }

        public StoryValueBag Clone()
        {
            var copy = new StoryValueBag();
            foreach (var entry in numbers) copy.numbers.Add(new StoryNumberValue { name = entry.name, value = entry.value });
            foreach (var entry in flags) copy.flags.Add(new StoryFlagValue { name = entry.name, value = entry.value });
            return copy;
        }
    }
}
