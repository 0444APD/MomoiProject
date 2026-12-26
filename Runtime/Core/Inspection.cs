using System;
using System.Collections.Generic;

namespace GBible
{
    // 테스트·디버그용 조작. 통합 모니터의 명령에 나타난다.
    public sealed class DebugCommand
    {
        public string Group;
        public string Name;
        public string Description;
        public Action Execute;
    }

    public sealed class DebugCommands
    {
        readonly List<DebugCommand> _commands = new List<DebugCommand>();

        public IReadOnlyList<DebugCommand> All => _commands;
        public event Action Changed;

        // 거짓이면 등록을 무시한다(출시 빌드: 런타임이 끈다). 끄는 순간 이미 등록된 명령도 비운다.
        // 그래서 게임 코드는 개발 명령을 if (Debug.isDebugBuild)로 감싸지 않아도 된다.
        public bool Enabled
        {
            get => _enabled;
            set
            {
                _enabled = value;
                if (value || _commands.Count == 0) return;
                _commands.Clear();
                Changed?.Invoke();
            }
        }

        bool _enabled = true;

        public void Register(string group, string name, Action execute, string description = null)
        {
            if (execute == null) throw new ArgumentNullException(nameof(execute));
            if (!_enabled) return;
            _commands.RemoveAll(c => c.Group == group && c.Name == name);
            _commands.Add(new DebugCommand { Group = group, Name = name, Description = description, Execute = execute });
            Changed?.Invoke();
        }
    }

    // 조건·보상 문장에 이름을 채울 때 쓰는 조회 창구. 런타임은 세션, 에디터는 데이터베이스가 구현한다.
    public interface INameResolver
    {
        string StatName(string id);
        string AchievementName(string id);
    }

    public enum ValidationSeverity
    {
        Warning,
        Error,
    }

    public interface IValidationContext
    {
        bool StatExists(string id);
        bool AchievementExists(string id);
        StatDefinitionInfo? FindStat(string id);
        void Report(ValidationSeverity severity, string message);
    }

    public readonly struct StatDefinitionInfo
    {
        public readonly string Id;
        public readonly StatScope Scope;
        public readonly StatAggregate Aggregate;

        public StatDefinitionInfo(string id, StatScope scope, StatAggregate aggregate)
        {
            Id = id;
            Scope = scope;
            Aggregate = aggregate;
        }
    }

    // 문구 앞에 위치를 붙여 넘긴다(예: "규칙 2: ").
    public sealed class PrefixedContext : IValidationContext
    {
        readonly IValidationContext _inner;
        readonly string _prefix;

        public PrefixedContext(IValidationContext inner, string prefix)
        {
            _inner = inner;
            _prefix = prefix;
        }

        public bool StatExists(string id) => _inner.StatExists(id);
        public bool AchievementExists(string id) => _inner.AchievementExists(id);
        public StatDefinitionInfo? FindStat(string id) => _inner.FindStat(id);
        public void Report(ValidationSeverity severity, string message) => _inner.Report(severity, _prefix + message);
    }

    public static class ValidationExtensions
    {
        public static void Error(this IValidationContext context, string message) => context.Report(ValidationSeverity.Error, message);
        public static void Warning(this IValidationContext context, string message) => context.Report(ValidationSeverity.Warning, message);
    }
}
