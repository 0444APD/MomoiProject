using System.IO;
using System.Linq;
using System.Reflection;
using GBible.Data;
using GBible.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GBible.Tests
{
    // 개발자의 입구는 통합 모니터 하나다: 항목은 AI가 만들고, 드물게 쓰는 창과 기능은 AI가 이름으로 부른다([EditorTask]).
    public sealed class EditorTaskTests
    {
        [Test]
        public void Project_창의_만들기_메뉴에도_DB_종류가_없다() =>
            CollectionAssert.IsEmpty(DataTypes.All.Where(i => i.Type.IsDefined(typeof(CreateAssetMenuAttribute), false)).Select(i => i.Type.Name), "[CreateAssetMenu]를 지운다 — 항목은 AI가 DB 반영 스크립트로 만든다");

#if UNITY_6000_3_OR_NEWER
        // 개발자의 입구는 상단의 MomoiProject 버튼 하나다(HubButton). 메뉴 대신 [EditorTask]나 통합 모니터의 명령으로 둔다.
        [Test]
        public void 상단_메뉴에_MomoiProject가_없다() =>
            CollectionAssert.IsEmpty(TypeCache.GetMethodsWithAttribute<MenuItem>().Where(m => m.GetCustomAttributes<MenuItem>().Any(i => i.menuItem.StartsWith("MomoiProject"))).Select(m => m.DeclaringType + "." + m.Name));
#endif

        [Test]
        public void AI가_부르는_일은_이름이_겹치지_않고_값은_글_하나까지다()
        {
            var tasks = EditorTasks.All.ToList();
            CollectionAssert.AllItemsAreUnique(tasks.Select(t => t.name));
            foreach (var (name, method) in tasks)
            {
                Assert.IsTrue(method.IsStatic, name);
                Assert.IsTrue(method.GetParameters().Length == 0 || method.GetParameters().Select(p => p.ParameterType).SequenceEqual(new[] { typeof(string) }), name);
            }
            StringAssert.StartsWith("✗ 없는 일", EditorTasks.Run("없는 이름"));
        }

        // 게임이 켜진 동안 쓴 코드 · 리소스는 끈 뒤에 읽는다(PlayGuard). 값(.asset)은 Unity가 직접 쓴 것이라 다시 읽을 까닭이 아니다.
        [Test]
        public void 켜_둔_동안_바뀐_코드와_리소스만_다시_읽을_것으로_본다()
        {
            var folder = Path.Combine(Path.GetTempPath(), "MomoiPlayGuard" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                var since = System.DateTime.UtcNow.AddMinutes(-1);
                File.WriteAllText(Path.Combine(folder, "a.asset"), "");
                File.WriteAllText(Path.Combine(folder, "a.cs.meta"), "");
                Assert.IsFalse(PlayGuard.ChangedAfter(since, folder));
                File.WriteAllText(Path.Combine(folder, "a.cs"), "");
                Assert.IsTrue(PlayGuard.ChangedAfter(since, folder));
                Assert.IsFalse(PlayGuard.ChangedAfter(System.DateTime.UtcNow.AddMinutes(1), folder));
            }
            finally { Directory.Delete(folder, true); }
        }

        // 화면이 없는 일은 잘못 부르면 무엇을 적어야 하는지 알려 준다.
        [TestCase("표 내보내기 없는종류 /tmp/a.csv", "종류:")]
        [TestCase("표 가져오기 없는종류 /tmp/a.csv", "종류:")]
        [TestCase("선택 기능 켜기 없는기능", "선택 기능:")]
        [TestCase("그림 맞추기", "틀:")]
        public void 잘못_부르면_고를_수_있는_것을_알려_준다(string line, string expected)
        {
            var said = EditorTasks.Run(line);
            StringAssert.StartsWith("✗", said);
            StringAssert.Contains(expected, said);
        }

        [Test]
        public void 표_파일로_내보낸다()
        {
            var path = Path.Combine(Path.GetTempPath(), "momoi 표 " + System.Guid.NewGuid().ToString("N") + ".csv");
            try
            {
                EditorTasks.Run($"표 내보내기 {DataTypes.Find(typeof(BalanceData)).DisplayName} {path}");
                Assert.AreEqual(DataCsv.Export(typeof(BalanceData)), DataCsv.ReadUtf8(path));
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Test]
        public void 지금_상태를_한_줄로_알려_준다()
        {
            var said = EditorTasks.Run("지금 상태");
            StringAssert.StartsWith("게임 꺼짐 · 열린 씬 ", said);
            StringAssert.Contains("DB 오류 ", said);
        }

        // 밸런싱의 기준은 경고로만 알린다. 검사하지 못하면 그것도 경고다(빌드를 막지 않는다).
        [Test]
        public void 정한_기준을_벗어난_항목은_경고로_알린다()
        {
            var weak = ScriptableObject.CreateInstance<BalanceData>();
            weak.EditorAssignId("weak");
            weak.value = 3;
            try
            {
                var issues = new System.Collections.Generic.List<ValidationIssue>();
                MethodInfo Method(string name) => typeof(EditorTaskTests).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic);
                DataValidator.CheckBalance(Method(nameof(Under5)), new GameData[] { weak }, issues);
                DataValidator.CheckBalance(Method(nameof(Broken)), new GameData[] { weak }, issues);
                Assert.IsTrue(issues.All(i => i.Severity == ValidationSeverity.Warning));
                Assert.AreSame(weak, issues[0].Asset);
                StringAssert.Contains("3은 5보다 작다", issues[0].Message);
                StringAssert.Contains("재지 못함", issues[1].Message);
            }
            finally
            {
                Object.DestroyImmediate(weak);
            }
        }

        static System.Collections.Generic.IEnumerable<(GameData, string)> Under5(System.Collections.Generic.IReadOnlyList<GameData> all) =>
            all.OfType<BalanceData>().Where(b => b.value < 5).Select(b => ((GameData)b, $"{b.value}은 5보다 작다"));
        static System.Collections.Generic.IEnumerable<(GameData, string)> Broken(System.Collections.Generic.IReadOnlyList<GameData> all) => throw new System.InvalidOperationException("재지 못함");

        [Test]
        public void 논리_블록은_연산자로_부른다()
        {
            Assert.AreEqual("&& AND", BlockTypes.DisplayName(typeof(AllOfCondition)));
            Assert.AreEqual("|| OR", BlockTypes.DisplayName(typeof(AnyOfCondition)));
            Assert.AreEqual("! NOT", BlockTypes.DisplayName(typeof(NotCondition)));
        }
    }
}
