// 통합 모니터 › 명령: 프로젝트의 모든 게임 행동(GameAction)을 명령으로 낸다. 행동을 새로 만들면 저절로 들어온다.
// 실제 길 그대로 부른다 — 비용 · 조건 검사도 돌고, 안 되면 까닭을 알림으로 보인다. 규칙을 건너뛰는 명령은 프로젝트의 HubProject.Commands에 있다.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace GBible.EditorTools
{
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    static class HubActions
    {
        public const string Group = "게임 행동";
        static List<HubCommand> _all;

        public static IReadOnlyList<HubCommand> All
        {
            get
            {
                _all ??= ProjectCode.Actions().Select(Make).OrderBy(c => c.Group, StringComparer.CurrentCulture).ThenBy(c => c.Name, StringComparer.CurrentCulture).ToList();
                // 고를 것이 없는 행동은 누르면 바로 한다(플레이어가 둘 이상이 되면 누가 하는지 고른다).
                foreach (var command in _all)
                {
                    var ask = command.More("").Length > 0;
                    command.Inputs = ask ? Array.Empty<HubInput>() : null;
                    command.Run = ask ? (Action)null : () => command.RunWith(Array.Empty<string>());
                }
                return _all;
            }
        }

        static HubCommand Make(Type type)
        {
            var info = type.GetCustomAttribute<BlockInfoAttribute>();
            var self = type.IsDefined(typeof(SystemActionAttribute), false);
            var fields = HubValues.FieldsOf(type).Where(f => f.DeclaringType != typeof(GameAction) && !f.IsInitOnly).ToList();
            var given = fields.Where(f => HubValues.CanEdit(f.FieldType) || HubValues.Listing(f.FieldType) != null).ToList();
            var left = fields.Except(given).Select(HubValues.Word).ToList();
            var notes = new[] { info?.Description, self ? "게임이 스스로 하는 행동입니다." : null, left.Count > 0 ? "여기서 적을 수 없어 비워 두는 것: " + string.Join(", ", left) : null }.Where(n => !string.IsNullOrEmpty(n));
            return new HubCommand
            {
                Key = Group + "/" + type.Name,
                Group = Group + " › " + (self ? "게임이 스스로" : string.IsNullOrEmpty(info?.Category) ? "그 밖" : info.Category),
                Name = info?.DisplayName ?? type.Name,
                Note = string.Join(" ", notes),
                More = _ => Who().Concat(given.Select(f => Input(type, f))).ToArray(),
                RunWith = v =>
                {
                    var action = (GameAction)Activator.CreateInstance(type);
                    var at = 0;
                    if (Who().Any() && int.TryParse(v[at++], out var who)) action.actorId = who;
                    foreach (var field in given)
                    {
                        var text = v[at++];
                        if (text.Length > 0 || field.FieldType == typeof(string) || HubValues.Listing(field.FieldType) != null) field.SetValue(action, HubValues.Parse(text, field.FieldType));
                    }
                    (HubSession.Authority ?? HubSession.View).Do(action);
                },
            };
        }

        // 플레이어가 둘 이상이면 누가 하는 행동인지 고른다.
        static IEnumerable<HubInput> Who()
        {
            var players = HubArea.Safe(() => HubProject.Current.Actors(HubSession.View).ToList(), new List<(string, string)>());
            return players.Count < 2 ? Enumerable.Empty<HubInput>() : new[] { new HubInput { Name = "누가", Value = players[0].Item1, Choices = () => players } };
        }

        // 행동 · 이벤트의 칸 하나. made = 그 형식을 새로 만든 것(처음 값을 읽는다).
        public static HubInput Input(Type type, FieldInfo field, object made = null) => Input(field, field.GetValue(made ?? Activator.CreateInstance(type)), HubArea.Safe(() => HubProject.Current.InputFor(type, field), null));

        // 칸 하나를 묻는 것: 정해진 것 가운데 고르는 칸은 고르게 하고, 나머지는 적는다.
        public static HubInput Input(FieldInfo field, object value, HubInput input = null)
        {
            input ??= new HubInput();
            var list = HubValues.Listing(field.FieldType) != null;
            if (input.Name.Length == 0) input.Name = HubValues.Word(field);
            if (input.Value.Length == 0 && !list) input.Value = value is bool || value is Enum ? value.ToString() : HubValues.Raw(value);
            if (input.Empty.Length == 0 && (list || field.FieldType == typeof(string))) input.Empty = list ? "비움 — 여럿이면 쉼표로" : "비움";
            if (input.Choices != null) return input;
            if (field.FieldType == typeof(bool)) input.Choices = () => new[] { ("True", "켜짐"), ("False", "꺼짐") };
            else if (field.FieldType.IsEnum) input.Choices = () => Enum.GetValues(field.FieldType).Cast<Enum>().Select(e => (e.ToString(), HubValues.EnumWord(e)));
            else if (field.FieldType == typeof(string) && HubSources.Picks(field)) input.Choices = () => HubSources.Choices(field);
            return input;
        }
    }
}
