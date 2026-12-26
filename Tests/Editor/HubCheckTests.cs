using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GBible.Data;
using GBible.EditorTools;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace GBible.Tests
{
    // 통합 모니터 › DB 오류: 수, 항목마다 묶은 목록, 대화에 붙일 글.
    public sealed class HubCheckTests
    {
        sealed class Host : IHubHost
        {
            public readonly List<HubAttachment> Attached = new List<HubAttachment>();
            public readonly List<string> Opened = new List<string>();
            public bool Run(HubCommand command) => true;
            public void Tell(string text, bool bad = false) { }
            public void Attach(HubAttachment attachment) => Attached.Add(attachment);
            public void OpenSheet(string key, VisualElement from) => Opened.Add(key);
        }

        InstanceData _entry;

        static DbIssue Issue(string id, bool error, string message) => new DbIssue { id = id, kind = "인스턴스", message = message, error = error };

        [SetUp]
        public void Make()
        {
            _entry = ScriptableObject.CreateInstance<InstanceData>();
            _entry.EditorAssignId("hubCheckCoat");
            HubSources.Given = _entry;
        }

        [TearDown]
        public void Clear()
        {
            HubChecks.Given = null;
            HubSources.Given = null;
            Object.DestroyImmediate(_entry);
        }

        [Test]
        public void 수는_오류만_세고_없으면_비운다()
        {
            HubChecks.Given = new List<DbIssue>();
            Assert.AreEqual(0, HubChecks.Errors);
            Assert.AreEqual("", HubChecks.Brief(HubChecks.All));
            HubChecks.Given = new[] { Issue("a", true, "하나"), Issue("a", true, "둘"), Issue("b", false, "셋") };
            Assert.AreEqual(2, HubChecks.Errors);
            Assert.AreEqual("오류 2 · 경고 1", HubChecks.Brief(HubChecks.All));
            Assert.AreEqual(2, new HubDbPanel().Badge, "'DB' 이름 옆의 수");
        }

        [Test]
        public void 많으면_앞의_것만_붙이고_나머지는_파일을_가리킨다()
        {
            var issues = Enumerable.Range(0, 25).Select(i => Issue("item" + i, true, "틀린 값 " + i)).ToList();
            var text = HubChecks.Attachment("DB 오류 25", issues).text;
            StringAssert.Contains("- 오류 · [인스턴스] item0: 틀린 값 0", text);
            StringAssert.DoesNotContain("item20:", text);
            StringAssert.Contains("외 5건은 " + DbStatusReport.Path, text);
        }

        [Test]
        public void 항목마다_묶어_보이고_항목_하나만도_붙인다()
        {
            HubChecks.Given = new[] { Issue("hubCheckCoat", true, "하나"), Issue("hubCheckCoat", true, "둘"), Issue("없는 파일", true, "ID가 없습니다."), Issue("hubCheckCoat", false, "셋") };
            var subject = new HubSubject(HubSubject.Checks);
            Assert.IsTrue(subject.Look());
            Assert.AreEqual("DB 오류 3 · 경고 1", subject.Title);
            Assert.IsTrue(subject.Stored, "게임을 꺼도 닫히지 않는다");
            var host = new Host();
            var view = new HubSheetView(host, subject);
            Assert.AreEqual(3, view.Query<VisualElement>("hub-check").ToList().Count, "오류 두 항목과 경고 한 항목");
            Press(view, "hub-check-send", 0);
            StringAssert.Contains("하나", host.Attached.Single().text);
            StringAssert.Contains("둘", host.Attached.Single().text);
            StringAssert.DoesNotContain("셋", host.Attached.Single().text);
            Press(view, "hub-check", 0);
            Press(view, "hub-check", 1);
            CollectionAssert.AreEqual(new[] { "@hubCheckCoat" }, host.Opened, "없는 항목은 열지 않는다");
        }

        [Test]
        public void 결과가_달라지면_다시_그리고_다_고치면_빈다()
        {
            HubChecks.Given = new[] { Issue("a", true, "하나") };
            var subject = new HubSubject(HubSubject.Checks);
            subject.Look();
            Assert.IsFalse(subject.Look(), "같은 결과면 그대로 둔다");
            HubChecks.Given = new[] { Issue("a", false, "하나") };
            Assert.IsTrue(subject.Look());
            HubChecks.Given = new List<DbIssue>();
            Assert.IsTrue(subject.Look());
            Assert.IsNull(subject.Item);
        }

        [Test]
        public void 항목을_붙일_때_그_항목의_문제도_함께_간다()
        {
            HubChecks.Given = new[] { Issue("hubCheckCoat", true, "값이 비었습니다."), Issue("다른 것", true, "남의 문제") };
            var subject = new HubSubject("@hubCheckCoat");
            subject.Look();
            var text = HubSheetView.Describe(subject);
            StringAssert.Contains("DB 오류: 값이 비었습니다.", text);
            StringAssert.DoesNotContain("남의 문제", text);
        }

        static void Press(VisualElement view, string name, int nth) =>
            typeof(Clickable).GetMethod("Invoke", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(view.Query<Button>(name).ToList()[nth].clickable, new object[] { null });
    }
}
