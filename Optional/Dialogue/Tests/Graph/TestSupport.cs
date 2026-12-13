using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace GBible.Dialogue.Tests
{
    // 테스트가 만든 에셋을 끝날 때 지운다.
    public abstract class StoryGraphFixture
    {
        readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void DestroyCreated()
        {
            foreach (var created in _created)
                if (created != null)
                    Object.DestroyImmediate(created);
            _created.Clear();
        }

        protected SceneGraphAsset NewScene(string id)
        {
            var scene = ScriptableObject.CreateInstance<SceneGraphAsset>();
            scene.name = id;
            scene.id = id;
            _created.Add(scene);
            return scene;
        }

        protected EffectPresetAsset NewPreset(string name)
        {
            var preset = ScriptableObject.CreateInstance<EffectPresetAsset>();
            preset.name = name;
            _created.Add(preset);
            return preset;
        }

        protected StoryMapAsset NewMap(string id)
        {
            var map = ScriptableObject.CreateInstance<StoryMapAsset>();
            map.name = id;
            map.id = id;
            _created.Add(map);
            return map;
        }

        // 클릭 연타 막기를 끈 실행기(테스트는 시간을 흘리지 않고 연달아 누른다). 건너뛴 뒤의 막기도 끈다.
        protected static SceneRunner NewRunner(IStoryValues values = null, IStoryStage stage = null) =>
            new SceneRunner { ClickCooldown = 0f, SkipCooldown = 0f, Values = values, Stage = stage };

        // 시간을 잘게 나눠 흘린다.
        protected static void Run(SceneRunner runner, float seconds, float step = 0.05f)
        {
            for (var t = 0f; t < seconds - 1e-4f; t += step) runner.Tick(step);
        }
    }

    // 그래프를 코드로 짓는 줄임.
    public static class GraphBuild
    {
        public static void Flow(this NodeGraph graph, GraphNode from, string port, GraphNode to)
        {
            Assert.IsTrue(graph.CanConnect(from.guid, port, to.guid, GraphNode.FlowInPort, out var reason), reason);
            graph.Connect(from.guid, port, to.guid, GraphNode.FlowInPort);
        }

        public static void Signal(this NodeGraph graph, GraphNode from, string port, GraphNode to, string toPort = EffectNode.PlayPort)
        {
            Assert.IsTrue(graph.CanConnect(from.guid, port, to.guid, toPort, out var reason), reason);
            graph.Connect(from.guid, port, to.guid, toPort);
        }

        public static EntryNode Entry(this NodeGraph graph, string entryId = EntryNode.DefaultId) => graph.Add(new EntryNode { entryId = entryId });

        public static LineNode Line(this NodeGraph graph, string text, string speaker = "") => graph.Add(new LineNode { text = text, speaker = speaker });

        public static ResultNode Result(this NodeGraph graph, string result = StoryResults.Default) => graph.Add(new ResultNode { result = result });

        public static ChoiceOption AddOption(this ChoiceNode choice, string text)
        {
            var option = new ChoiceOption { text = text };
            choice.options.Add(option);
            return option;
        }

        // 시작 → 대사들 → 결과로 한 줄로 이은 장면. 대사 노드들을 돌려준다.
        public static List<LineNode> Chain(this NodeGraph graph, params string[] texts)
        {
            var entry = graph.Entry();
            var lines = new List<LineNode>();
            GraphNode previous = entry;
            var port = EntryNode.NextPort;
            foreach (var text in texts)
            {
                var line = graph.Line(text);
                graph.Flow(previous, port, line);
                lines.Add(line);
                previous = line;
                port = LineNode.NextPort;
            }
            graph.Flow(previous, port, graph.Result());
            return lines;
        }
    }

    // 화면 대신 불린 것을 적어 두는 무대.
    public sealed class FakeStage : IStoryStage
    {
        // 시작했다고 알려 온 효과(보통 재생에서만 — 건너뛰거나 조용히 지나간 것은 들지 않는다).
        public readonly List<EffectNode> Begun = new List<EffectNode>();
        public readonly List<string> ShownLines = new List<string>();
        public StageState Applied;
        public TweenFrame LastFrame;
        public int ApplyCount;
        public string LineText;
        public string SpeakerName;
        public int Visible;
        public ChoiceNode ChoiceNode;
        public List<StoryChoice> Choices = new List<StoryChoice>();
        public bool Hidden;

        public void Present(TweenFrame frame)
        {
            LastFrame = frame;
            Applied = frame.State.Clone();
            ApplyCount++;
            Hidden = false;
            foreach (var clip in frame.Started)
                if (clip.Node is EffectNode effect)
                    Begun.Add(effect);
        }

        public void ShowLine(LineNode line, string speakerName, string text)
        {
            LineText = text;
            SpeakerName = speakerName;
            ShownLines.Add(text);
        }

        public void SetVisibleCharacters(int count) => Visible = count;

        public void ShowChoices(ChoiceNode node, IReadOnlyList<StoryChoice> choices)
        {
            ChoiceNode = node;
            Choices = new List<StoryChoice>(choices);
        }

        public void Hide() => Hidden = true;
    }

    public sealed class FixedRandom : IStoryRandom
    {
        public double Value;
        public readonly List<string> Purposes = new List<string>();

        public double Next(string purpose)
        {
            Purposes.Add(purpose);
            return Value;
        }
    }
}
