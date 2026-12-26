using System;
using System.Collections.Generic;
using System.Linq;
using GBible.Data;
using NUnit.Framework;
using UnityEngine;

namespace GBible.Tests
{
    // DB: 인스턴스·프리팹 항목.
    public class CodexTests
    {
        [Test]
        public void 인스턴스는_사본을_만들어_준다()
        {
            var template = ScriptableObject.CreateInstance<InstanceData>();
            try
            {
                template.instanceType = typeof(TestLoot).FullName;
                template.value = new TestLoot { name = "훈련용 검", grade = 2, tags = { "dummy" } };
                var copy = template.CreateInstance<TestLoot>();
                Assert.AreEqual("훈련용 검", copy.name);
                Assert.AreNotSame(template.value, copy, "원본을 건드리지 않게 사본을 준다");
                copy.tags.Add("changed");
                CollectionAssert.AreEqual(new[] { "dummy" }, ((TestLoot)template.value).tags);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(template);
            }
        }

        [Test]
        public void 인스턴스_형식과_값이_다르면_검증_오류()
        {
            var template = ScriptableObject.CreateInstance<InstanceData>();
            try
            {
                template.EditorAssignId("templateBad");
                template.instanceType = typeof(TestLoot).FullName;
                template.value = new TestBag();
                var issues = GBible.EditorTools.DataValidator.Validate(new List<GameData> { template });
                Assert.IsTrue(issues.Any(i => i.Message.Contains("형식")));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(template);
            }
        }
    }
}
