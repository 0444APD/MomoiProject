using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using GBible.EditorTools;
using NUnit.Framework;

namespace GBible.Tests
{
    // UI 점검 도구와 UI 문서: 도구가 재는 것, 그리고 키트의 요소마다 문서가 있고 그 문서가 늘 읽는 문서의 표에 올라 있는지.
    public class UiCheckTests
    {
        static string Package => UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(UiCheck).Assembly).resolvedPath;
        static string Modules => Path.Combine(Package, "Documentation~/AI/Modules");
        static string Kit => Path.Combine(Package, "Documentation~/AI/Templates/UI");

        [Test]
        public void USS에서_간격_단계_밖의_값과_직접_적은_색을_찾는다()
        {
            const string uss = ":root { --br-hp: rgb(200, 0, 0); }\n/* margin: 7px; */\n.a { margin: 8px 6px; color: var(--br-hp); }\n.b { padding-left: -16px; background-color: rgba(0, 0, 0, 0); border-color: #fff; }\n.c { width: 7px; background-color: rgba(0, 0, 0, 0.5); }";
            var found = UiCheck.Styles(uss, "x.uss").Select(f => f.what).ToList();
            CollectionAssert.AreEqual(new[] { "x.uss:3 margin 6px", "x.uss:4 border-color", "x.uss:5 background-color" }, found, "변수 정의 · 주석 · 단계 안의 값 · 투명 · 크기는 걸리지 않는다");
        }

        [Test]
        public void UXML에서_번지는_속성과_맨_위_주석을_본다()
        {
            const string good = "<ui:UXML><!-- 주제: 설정 · 주인공: 고른 분류의 줄 · 흐름: 분류 → 줄 · 툴팁: 없음 · 영역: 여백 --><a style=\"width: 4px;\" /></ui:UXML>";
            const string bad = "<ui:UXML><!-- 설정 --><a style=\"width: 4px; --blur-size: 24;\" /></ui:UXML>";
            Assert.IsEmpty(UiCheck.Uxml(good, "a.uxml", memo: true));
            Assert.AreEqual(2, UiCheck.Uxml(bad, "a.uxml", memo: true).Count());
            CollectionAssert.AreEqual(new[] { "a.uxml 툴팁 · 영역" }, UiCheck.Uxml("<ui:UXML><!-- 주제: 설정 · 주인공: 줄 · 흐름: 위 → 아래 --></ui:UXML>", "a.uxml", memo: true).Select(f => f.what).ToList(), "빠진 것의 이름을 알려 준다");
            Assert.AreEqual(1, UiCheck.Uxml(bad, "a.uxml", memo: false).Count(), "HUD · 목록 칸은 주석을 보지 않는다");
            const string words = "<a><!-- text=\"주석\" --><ui:Label text=\"구매\" /><ui:Label text=\"견본\" binding-path=\"@shop.buy\" /><ui:Label text=\"1,280\" /></a>";
            CollectionAssert.AreEqual(new[] { "a.uxml \"구매\"" }, UiCheck.Uxml(words, "a.uxml", memo: false).Select(f => f.what).ToList(), "텍스트 키가 없는 한글만 찾는다");
        }

        [Test]
        public void 키트의_요소와_클래스는_모두_UI_문서에_있고_문서는_늘_읽는_표에_있다()
        {
            var docs = Directory.GetFiles(Modules, "UI-*.md").ToDictionary(Path.GetFileName, File.ReadAllText);
            var all = string.Join("\n", docs.Values);
            var core = docs["UI-Design.md"];
            foreach (var name in docs.Keys.Where(n => n != "UI-Design.md")) StringAssert.Contains(name, core, "늘 읽는 문서가 가리키지 않는 문서");
            foreach (var path in Directory.GetFiles(Path.Combine(Kit, "Code"), "*.cs.txt"))
                foreach (Match m in Regex.Matches(File.ReadAllText(path), @"\[UxmlElement\]\s*public (?:sealed )?partial class (\w+)")) StringAssert.Contains(m.Groups[1].Value, all, "문서에 없는 키트 요소");
            var uss = Regex.Replace(File.ReadAllText(Path.Combine(Kit, "Kit.uss")), @"/\*.*?\*/", "", RegexOptions.Singleline);
            // 코드가 스스로 붙이는 속 부품은 문서에 적지 않는다(요소의 이름과 속성만 적는다).
            var code = string.Join("\n", Directory.GetFiles(Path.Combine(Kit, "Code"), "*.cs.txt").Select(File.ReadAllText));
            var inside = new[] { "kit-halo", "kit-gauge-text", "kit-icon-sample", "kit-gauge--c", "kit-tip", "kit-graph", "kit-map" };
            var missing = Regex.Matches(uss, @"\.(kit-[\w-]+)").Cast<Match>().Select(m => Regex.Replace(m.Groups[1].Value, @"-[2-9]$", "-1")).Distinct()   // kit-grade-1~5는 문서에 범위로 적는다
                .Where(c => !inside.Any(c.StartsWith) && !code.Contains("\"" + c + "\""))
                .Where(c => { var at = c.IndexOf("--", 4, System.StringComparison.Ordinal); return !all.Contains(c) && (at < 0 || !all.Contains("`" + c.Substring(at) + "`")); }).ToList();
            Assert.IsEmpty(missing, "문서에 없는 키트 클래스: " + string.Join(", ", missing));
        }
    }
}
