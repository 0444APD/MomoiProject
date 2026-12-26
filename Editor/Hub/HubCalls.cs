// AI가 통합 모니터의 명령을 이름과 값으로 부른다 — 개발자가 누르는 것과 같은 명령이고, 값을 묻는 것도 부른다.
//   명령 몹 놓기 | 큰 더미 | 몇 = 3     적은 차례대로 채운다. '칸 = 값'이면 그 칸에. 적지 않은 칸은 처음 값
//   명령 찾기 몹                       그 글이 든 명령과 묻는 값
// Editor.request의 일(EditorTasks)이고, 플레이 요청의 단계 command도 등록된 개발 명령에 없으면 여기로 온다.
using System;
using System.Collections.Generic;
using System.Linq;

namespace GBible.EditorTools
{
    public static class HubCalls
    {
        const string Sure = "확인";

        [EditorTask("명령")]
        public static string Do(string line)
        {
            var parts = (line ?? "").Split('|').Select(p => p.Trim()).Where(p => p.Length > 0).ToList();
            if (parts.Count == 0) return "✗ '명령 <이름> | <값> | …'으로 적습니다. 이름은 '명령 찾기 <글>'로 찾습니다";
            var hits = HubCommands.All().Where(c => c.Key == parts[0] || c.Name == parts[0] || c.Group + "/" + c.Name == parts[0]).ToList();
            if (hits.Count == 0) return "✗ 없는 명령" + Near(parts[0]);
            if (hits.Count > 1) return "✗ 이름이 같은 명령이 여럿입니다. 묶음까지 적습니다: " + string.Join(", ", hits.Select(c => c.Group + "/" + c.Name));
            var command = hits[0];
            var given = parts.Skip(1).ToList();
            var sure = given.Remove(Sure);
            var values = Fill(command, given, out var why);
            if (why != null) return "✗ " + why;
            // 창에서 두 번 눌러야 하는 것은 여기서도 한 번 더 묻는다.
            if (command.Loses.Length > 0 && !sure) return $"✗ {command.Loses} — 개발자가 시킨 일이면 끝에 '| {Sure}'을 붙입니다";
            if (command.Inputs == null) command.Run(); else command.RunWith(values);
            return command.On == null ? "돌림" : "돌림 — 지금 " + (command.On() ? "켜짐" : "꺼짐");
        }

        [EditorTask("명령 찾기")]
        static string Look(string query)
        {
            const int Most = 40;
            var found = HubCommands.Find(query ?? "").ToList();
            if (found.Count == 0) return "없음" + (HubSession.View == null ? "(게임이 꺼져 있습니다. 대부분의 명령은 게임이 켜져 있을 때 나옵니다)" : "");
            return string.Join("\n  ", found.Take(Most).Select(Explain).Prepend($"{found.Count}개")) + (found.Count > Most ? $"\n  … 외 {found.Count - Most}개" : "");
        }

        // 물을 것의 값을 차례로 정한다. 첫 값에 따라 더 묻는 명령(이벤트의 칸 등)은 첫 값을 정한 뒤에 나머지를 안다.
        static string[] Fill(HubCommand command, List<string> given, out string why)
        {
            why = null;
            if (command.Inputs == null)
            {
                if (given.Count > 0) why = "값을 받지 않는 명령입니다";
                return null;
            }
            var named = new Dictionary<string, string>();
            foreach (var one in given.Where(g => g.Contains(" = "))) named[one.Substring(0, one.IndexOf(" = ", StringComparison.Ordinal)).Trim()] = one.Substring(one.IndexOf(" = ", StringComparison.Ordinal) + 3).Trim();
            var rest = new Queue<string>(given.Where(g => !g.Contains(" = ")));
            var inputs = command.Inputs.Length == 0 && command.More != null ? command.More("") : command.Inputs;
            var values = new List<string>();
            for (int i = 0; i < inputs.Length; i++)
            {
                var input = inputs[i];
                var said = named.Remove(input.Name, out var byName) ? byName : rest.Count > 0 ? rest.Dequeue() : null;
                if (said == null && input.Value.Length == 0 && input.Empty.Length == 0 && !(i > 0 && command.More != null))
                {
                    why = $"적어야 하는 값: {input.Name}{Options(input, 20)}";
                    return null;
                }
                var value = said == null ? input.Value : Pick(input, said, out why);
                if (why != null) return null;
                values.Add(value);
                if (i == 0 && command.More != null && command.Inputs.Length > 0) inputs = command.Inputs.Concat(command.More(value)).ToArray();
            }
            if (named.Count > 0 || rest.Count > 0) why = "받지 않는 값이 있습니다: " + string.Join(", ", named.Keys.Concat(rest)) + ". 묻는 것: " + string.Join(", ", inputs.Select(i => i.Name));
            return values.ToArray();
        }

        // 고르는 칸이면 보이는 이름이나 번호로, 없으면 그 글이 든 하나로.
        static string Pick(HubInput input, string said, out string why)
        {
            why = null;
            if (input.Choices == null) return said;
            var choices = input.Choices().ToList();
            var same = choices.Where(c => string.Equals(c.name, said, StringComparison.OrdinalIgnoreCase) || string.Equals(c.id, said, StringComparison.OrdinalIgnoreCase)).ToList();
            if (same.Count == 0) same = choices.Where(c => c.name.IndexOf(said, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            if (same.Count == 1) return same[0].id;
            why = $"{input.Name}: '{said}' — {(same.Count == 0 ? "찾지 못했습니다" : $"맞는 것이 {same.Count}개입니다")}{Options(input, 20)}";
            return null;
        }

        static string Near(string name)
        {
            var near = HubCommands.Find(name).Take(8).Select(c => c.Name).ToList();
            return near.Count > 0 ? ". 비슷한 것: " + string.Join(", ", near) : HubSession.View == null ? "(게임이 꺼져 있습니다)" : "";
        }

        static string Explain(HubCommand command) =>
            command.Group + "/" + command.Name + string.Concat((command.Inputs ?? Array.Empty<HubInput>()).Select(i => " | " + i.Name + (i.Value.Length > 0 ? " = " + i.Value : i.Empty.Length > 0 ? $"(비우면 {i.Empty})" : "") + Options(i, 8)))
            + (command.More != null ? " | …(첫 값에 따라 더 묻습니다)" : "") + (command.Loses.Length > 0 ? $" | {Sure}({command.Loses})" : "") + (string.IsNullOrEmpty(command.Note) ? "" : " — " + command.Note);

        static string Options(HubInput input, int most)
        {
            if (input.Choices == null) return "";
            var names = input.Choices().Select(c => c.name).ToList();
            return $" [{string.Join(", ", names.Take(most))}{(names.Count > most ? $" … 외 {names.Count - most}" : "")}]";
        }
    }
}
