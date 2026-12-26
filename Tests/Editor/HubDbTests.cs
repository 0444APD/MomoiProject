using System;
using System.Collections.Generic;
using System.Linq;
using GBible.Data;
using GBible.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace GBible.Tests
{
    // 통합 모니터 › DB: 갈래 나누기, 상세 창의 자리, 값 고치기, 프리팹.
    public sealed class HubDbTests
    {
        public enum Cut { Heavy, Light }

        [Serializable] public sealed class Frame
        {
            [FieldLabel("튼튼함")] public double toughness = 5;
            [FieldLabel("무게")] public double weight = 2;
        }

        [Serializable] public sealed class Lining { [FieldLabel("따뜻함")] public double warmth = 3; }

        [Serializable] public sealed class Coat
        {
            [FieldLabel("값")] public int price = 7;
            [FieldLabel("재단")] public Cut cut;
            [FieldLabel("가벼울 때만"), ShowIf(nameof(cut), Cut.Light)] public double lightness = 1;
            [FieldLabel("뼈대")] public Frame frame = new Frame();
            [SerializeReference, FieldLabel("안감")] public Lining lining;
            [FieldLabel("단추")] public List<int> buttons = new List<int> { 1, 2 };
            [FieldLabel("줄이 많음")] public bool striped;
        }

        InstanceData _entry;

        InstanceData Given(Coat coat)
        {
            _entry = ScriptableObject.CreateInstance<InstanceData>();
            _entry.EditorAssignId("hubTestCoat");
            _entry.value = coat;
            return (InstanceData)(HubSources.Given = _entry);
        }

        [TearDown]
        public void Clear()
        {
            HubSources.Given = null;
            if (_entry != null) UnityEngine.Object.DestroyImmediate(_entry);
        }

        static HubSubject Seen(HubSheet sheet = null)
        {
            var subject = new HubSubject("@hubTestCoat");
            Assert.IsTrue(subject.Look());
            if (sheet != null) subject.Sheet = sheet;
            return subject;
        }

        // 보이는 단원의 이름.
        static string[] Folds(VisualElement view) => view.Query<HubFold>().Where(f => f.style.display != DisplayStyle.None).ToList().Select(f => f.Q<Label>(className: "hub-fold__title").text).ToArray();

        [Test]
        public void 갈래는_적은_차례와_조건대로_나뉜다()
        {
            var db = new HubDb().Of<Coat>("줄무늬 외투", when: c => c.striped).Of<Coat>("외투");
            Assert.AreEqual("외투", db.KindOf(Given(new Coat())).Name);
            Assert.AreEqual("줄무늬 외투", db.KindOf(Given(new Coat { striped = true })).Name, "먼저 적은 갈래의 조건에 맞으면 그쪽");
            Assert.IsEmpty(db.Problems());
            Assert.IsNotEmpty(db.Of<Coat>("외투").Problems(), "같은 이름을 두 번 적으면 알린다");
            Assert.IsNotEmpty(new HubDb().Of<Coat>("외투", sheet: s => s.Show("frame.없는칸")).Problems(), "안쪽 칸의 이름이 틀리면 알린다");
            Assert.IsNotEmpty(new HubDb().Of<Coat>("외투", sheet: s => s.Do("지우기", (_, _) => { })).Problems(), "DB에는 시킬 일을 두지 않는다");
        }

        [Test]
        public void 적지_않은_종류도_저절로_나오고_먼저_보일_값을_고른다()
        {
            var db = new HubDb();
            var entry = Given(new Coat());
            Assert.AreEqual(typeof(Coat), db.KindOf(entry).Type);
            Assert.AreSame(db.KindOf(entry), db.KindOf(entry), "갈래는 하나만 만든다");
            var view = new HubSheetView(null, Seen(db.SheetOf(entry)));
            view.Tick();
            var first = view.Q(className: "hub-sheet__main").Query<Button>("hub-value-name").ToList().Where(b => b.parent.parent.style.display != DisplayStyle.None).Select(b => b.Q<Label>().text).ToArray();
            CollectionAssert.AreEqual(new[] { "값", "재단", "줄이 많음", "튼튼함", "무게" }, first, "바로 가진 값, 모자라면 안쪽의 값까지 다섯");
        }

        [Test]
        public void 먼저_보인_안쪽_칸은_단원에서_빠지고_비어_있는_단원은_숨는다()
        {
            Given(new Coat());
            var some = new HubSheetView(null, Seen(new HubSheet<Coat>("외투", _ => "외투").Show("price", "frame.toughness")));
            some.Tick();
            CollectionAssert.AreEqual(new[] { "뼈대", "단추", "그 밖의 값" }, Folds(some), "없는 안감은 단원째 숨고, 나머지 값은 끝에 모인다");
            CollectionAssert.DoesNotContain(some.Q(className: "hub-sheet__more").Query<Button>("hub-value-name").ToList().Select(b => b.Q<Label>().text), "튼튼함");
            var all = new HubSheetView(null, Seen(new HubSheet<Coat>("외투", _ => "외투").Show("price").Group("몸", "frame.toughness", "frame.weight")));
            all.Tick();
            CollectionAssert.AreEqual(new[] { "몸", "단추", "그 밖의 값" }, Folds(all), "다 나온 묶음은 되풀이하지 않는다");
            Assert.IsNull(all.Q("hub-act"), "DB의 창에는 명령 단추가 없다");
        }

        [Test]
        public void 결과를_코드로_쓴_항목은_그_코드를_알린다()
        {
            var entry = ScriptableObject.CreateInstance<AchievementData>();
            try
            {
                var links = new VisualElement();
                entry.EditorAssignId("fn.achievement");   // BindToTests의 함수가 연결된 ID
                HubLinks.Entry(null, links, entry);
                StringAssert.EndsWith(".OnKill", links.Q<Button>("hub-bound").text);
                links.Clear();
                entry.EditorAssignId("fn.nothing");
                HubLinks.Entry(null, links, entry);
                Assert.IsNull(links.Q("hub-bound"));
            }
            finally { UnityEngine.Object.DestroyImmediate(entry); }
        }

        [Test]
        public void 지금_뜻이_없는_칸은_숨는다()
        {
            var coat = new Coat();
            Given(coat);
            Assert.IsFalse(HubValues.Under(null, "@hubTestCoat:").Any(n => n.Field.Name == nameof(Coat.lightness)));
            coat.cut = Cut.Light;
            Assert.IsTrue(HubValues.Under(null, "@hubTestCoat:").Any(n => n.Field.Name == nameof(Coat.lightness)));
        }

        [Test]
        public void 게임을_켜지_않아도_안쪽_값을_고친다()
        {
            var coat = new Coat();
            Given(coat);
            HubValues.Find(null, "@hubTestCoat:.frame.toughness").Set(9.0);
            Assert.AreEqual(9, coat.frame.toughness);
            Assert.IsTrue(HubEdits.Find(null, "@hubTestCoat:.frame.toughness", out var before));
            Assert.AreEqual(5.0, before, "고치기 전 값을 기억한다");
        }

        [Test]
        public void 접힌_한_줄은_든_것을_말한다()
        {
            Assert.AreEqual("1, 2", HubValues.Brief(new List<int> { 1, 2 }));
            Assert.AreEqual("없음", HubValues.Brief(new List<int>()));
            Assert.AreEqual("튼튼함 5 · 무게 2", HubValues.Brief(new Frame()));
            Assert.AreEqual("무게 2", HubValues.Brief(new Frame { toughness = 0 }), "0인 값은 빼고 말한다");
        }

        [Test]
        public void 프리팹의_스크립트를_읽고_고쳐_저장한다()
        {
            const string path = "Assets/HubDbTests_Prefab.prefab";
            var made = new GameObject("시험");
            try
            {
                made.AddComponent<BoxCollider>();
                made.AddComponent<NetTransformSync>();
                var prefab = PrefabUtility.SaveAsPrefabAsset(made, path);
                var part = HubPrefabs.Parts(prefab).Single();
                StringAssert.Contains("BoxCollider", HubPrefabs.Others(prefab), "Unity의 컴포넌트는 이름만");
                var value = HubValues.Under(null, part.path).Select(n => n.Value).First(v => v != null && v.Type == typeof(float));
                value.Set(12.5f);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                Assert.AreEqual(12.5f, HubValues.Find(null, value.Path).Get());
                StringAssert.Contains("12.5", System.IO.File.ReadAllText(path), "파일에 저장된다");
                var subject = new HubSubject(HubSubject.KeyOf(prefab));
                Assert.IsTrue(subject.Look());
                var view = new HubSheetView(null, subject);
                Assert.DoesNotThrow(view.Tick);
                Assert.AreEqual(1, Folds(view).Length);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(made);
                AssetDatabase.DeleteAsset(path);
            }
        }

        [Test]
        public void 이_프로젝트의_모든_항목이_한_갈래에_나오고_창이_열린다()
        {
            CollectionAssert.IsEmpty(HubDb.Known.Problems());
            var sorted = HubDb.Known.Sorted();
            CollectionAssert.AreEquivalent(EditorDatabase.Instance.Committed.Where(HubDb.Holds).Select(e => e.Id), sorted.SelectMany(s => s.entries).Select(e => e.Id));
            foreach (var (kind, entries) in sorted)
            {
                foreach (var entry in entries) Assert.AreNotEqual("—", HubDb.Summary(kind, entry), kind.Name + " › " + entry.Id);
                var subject = new HubSubject("@" + entries[0].Id);
                Assert.IsTrue(subject.Look(), entries[0].Id);
                Assert.DoesNotThrow(() => new HubSheetView(null, subject).Tick(), entries[0].Id);
            }
        }

        [Test]
        public void DB_칸은_찾는_낱말에_맞는_것만_보인다()
        {
            var root = new VisualElement();
            var panel = new HubDbPanel();
            panel.Build(root, (IHubHost)null);
            Assert.DoesNotThrow(panel.Tick);
            var list = root.Q(className: "hub-db");
            Assert.AreNotEqual(DisplayStyle.None, list.style.display.value);
            root.Q<TextField>("hub-db-search").value = "이런이름은없다";
            panel.Tick();
            Assert.AreEqual(DisplayStyle.None, list.style.display.value);
            Assert.AreEqual(0, root.Q(className: "hub-db__found").Query<Button>("hub-object").ToList().Count);
        }
    }
}
