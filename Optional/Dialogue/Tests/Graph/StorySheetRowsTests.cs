using System.Linq;
using NUnit.Framework;

namespace GBible.Dialogue.Tests
{
    public sealed class StorySheetRowsTests : StoryGraphFixture
    {
        [Test]
        public void 번역_시트에는_흐름_순서대로_대사와_고를_것이_문맥과_함께_나간다()
        {
            var scene = NewScene("meet");
            var graph = scene.graph;
            var loose = graph.Add(new LineNode { text = "닿지 않는 대사" });
            var entry = graph.Add(new EntryNode());
            var first = graph.Add(new LineNode { text = "안녕", comment = "반가운 말투" });
            var second = graph.Add(new LineNode { speaker = "hero", speakerName = "???", text = "누구지", thought = true });
            var choice = graph.Add(new ChoiceNode { prompt = "어떻게 할까" });
            choice.options.Add(new ChoiceOption { text = "간다" });
            choice.options.Add(new ChoiceOption { text = "" });
            graph.Connect(entry.guid, EntryNode.NextPort, first.guid, GraphNode.FlowInPort);
            graph.Connect(first.guid, LineNode.NextPort, second.guid, GraphNode.FlowInPort);
            graph.Connect(second.guid, LineNode.NextPort, choice.guid, GraphNode.FlowInPort);

            var rows = StorySheetRows.RowsOf(scene, key => key == "hero.name" ? "주인공" : null).ToList();

            CollectionAssert.AreEqual(
                new[] { first.key, second.key, second.key + ".speaker", choice.promptKey, choice.options[0].key, loose.key },
                rows.Select(r => r.Key).ToArray());
            Assert.IsTrue(rows.All(r => r.Context[StorySheetRows.SceneColumn] == "meet"));
            Assert.AreEqual("해설", rows[0].Context[StorySheetRows.SpeakerColumn]);
            Assert.AreEqual("반가운 말투", rows[0].Note);
            Assert.AreEqual("??? (생각)", rows[1].Context[StorySheetRows.SpeakerColumn]);
            Assert.AreEqual("???", rows[2].Source);
            Assert.AreEqual("어떻게 할까", rows[3].Source);
            Assert.AreEqual("간다", rows[4].Source);
        }
    }
}
