// 트윈 트랙: 장면 그래프를 '트리거와 트윈의 연속'으로 펴서, 어느 시점이든 그 순간의 무대 모습을 계산으로 낸다.
//   토막(TweenSegment) = 트리거의 한 순간(장면 시작 · 대사가 뜸 · 넘김 · 고를 것이 뜸 · 고름)에서 시작하는 트윈 덩어리. 그 순간이 시간의 기준이다.
//   클립(TweenClip) = 노드 하나의 한 번 재생. 신호를 받은 때 + 지연 = 시작, 시작 + 시간 = 끝. 시작 · 진행 지점 · 완료 신호가 다음 노드를 그 시각에 부른다.
//   토막은 차례로 이어진다: 앞 토막의 트윈이 모두 끝나야 다음 토막이 시작한다. 플레이어를 기다리는 토막(Waits) 끝이 바리게이트다.
//   Evaluate(시간) = 처음 모습에서 시작해, 그 시각까지 시작한 클립을 시작 순서대로 적용한 결과. 진행 중인 것은 앞뒤 모습 사이를 곡선대로 섞는다.
//     — 재생한 적이 있는지 · 앞 프레임이 무엇이었는지에 기대지 않으므로 되감기 · 배속 · 중간부터 재생이 같은 결과를 낸다.
//     — 같은 속성에 트윈이 겹치면 늦게 시작한 것이 이긴다.
// 연출 탭(Build — 장면을 미리 한 줄로 편다)과 게임의 장면 실행기(Open → AddLine · AddMoment — 순간이 실제로 올 때마다 토막을 더한다)가 같은 토막 짓기를 쓴다.
// 클릭: 넘길 수 있는 트윈(클릭을 막지 않는 효과)만 도는 동안 누르면 그 넘기기 단위의 끝(또는 다음 넘길 수 없는 트윈이 시작하는 때)으로 건너뛰고, 잠깐 클릭을 막는다.
// 연출 탭이 계산에 넣지 않는 것: 조건 분기의 판정(이은 첫 길을 따라간다 — 게임은 지금 값으로 판정한다).
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace GBible.Dialogue
{
    // 편집 화면의 줄(대상). 노드의 [StoryField(Lane = true)] 칸이 정한다.
    public static class TweenLanes
    {
        public const string Speaker = "화자";
        public const string Screen = "화면";
        public const string Sound = "소리";
        const string FreeField = "lane";

        static FieldInfo LaneField(GraphNode node)
        {
            if (node == null) return null;
            foreach (var field in node.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                var info = field.GetCustomAttribute<StoryFieldAttribute>();
                if (info != null && info.Lane && field.FieldType == typeof(string)) return field;
            }
            return null;
        }

        static string Named(string id) => string.IsNullOrEmpty(id) ? Speaker : id;

        // 그 노드가 선 줄. 줄을 스스로 정하지 않은 노드(이벤트의 빈 줄)는 ""(앞뒤 노드의 줄을 따른다).
        public static string Of(GraphNode node)
        {
            switch (node)
            {
                case null: return "";
                case ShakeEffect shake: return shake.shakeActor ? Named(shake.actor) : Screen;
                case SfxEffect _:
                case BgmEffect _: return Sound;
            }
            var field = LaneField(node);
            if (field == null) return node is EffectNode ? Screen : "";
            var value = (string)field.GetValue(node) ?? "";
            return field.Name == FreeField ? value : value.Length > 0 ? value : EmptyOf(field);
        }

        // 줄 칸을 비웠을 때의 줄([StoryField(EmptyLane = …)], 기본 화자).
        static string EmptyOf(FieldInfo field)
        {
            var empty = field.GetCustomAttribute<StoryFieldAttribute>()?.EmptyLane;
            return string.IsNullOrEmpty(empty) ? Speaker : empty;
        }

        // 그 줄이 컷 안의 일러 줄이면 그 프레임 줄.
        public static string ParentOf(string lane) => StageState.SplitCut(lane, out var frame, out _) ? frame : "";

        static bool Fixed(string lane) => lane == Screen || lane == Speaker || lane == Sound;

        public static bool Movable(GraphNode node) => node is ShakeEffect || LaneField(node) != null;

        // 줄을 옮긴다(대상을 바꾼다). 줄이 없는 노드(화면 · 소리)는 거짓.
        public static bool Set(GraphNode node, string lane)
        {
            lane = lane ?? "";
            if (node is ShakeEffect shake)
            {
                shake.shakeActor = lane != Screen;
                if (shake.shakeActor) shake.actor = lane == Speaker ? "" : lane;
                return true;
            }
            var field = LaneField(node);
            if (field == null) return false;
            if (field.Name == FreeField)
            {
                field.SetValue(node, lane);
                return true;
            }
            // 비운 칸이 가리키는 줄이면 비우고, 그 밖의 고정 줄(화면 · 화자 · 소리)에는 서지 못한다.
            if (lane == EmptyOf(field)) lane = "";
            else if (Fixed(lane)) return false;
            field.SetValue(node, lane);
            return true;
        }
    }

    public enum TweenPhase
    {
        // 아직 신호를 받지 않았다.
        Before,
        // 신호를 받고 지연을 기다린다.
        Delay,
        Running,
        Done,
    }

    public sealed class TweenSegment
    {
        public int Index;
        // 기준 트리거(시작 · 대사 · 선택 노드)와 그 순간의 신호 점.
        public GraphNode Trigger;
        public string Port;
        // 그 순간의 이름("시작" · "대사가 뜰 때" · "넘긴 뒤" …).
        public string Label;
        // 트랙 처음부터의 시간(초).
        public float Start;
        public float Length;
        // 이 토막이 끝나면 플레이어를 기다린다(바리게이트).
        public bool Waits;
        // 시작 순서대로(같은 시각이면 놓인 차례).
        public readonly List<TweenClip> Clips = new List<TweenClip>();
        // 대사가 뜨는 토막: 글이 나오기 시작하는 때('대사 시작' 신호를 기다리면 그 신호가 온 때) · 다 나오는 때(트랙 처음부터). 대사가 아니면 -1.
        public float TypingStart = -1f;
        public float Typed = -1f;

        public float End => Start + Length;
    }

    public sealed class TweenClip
    {
        public GraphNode Node;
        public TweenSegment Segment;
        public EffectContext Context;
        // 신호를 받은 때 · 진행이 시작되는 때(받은 때 + 지연) · 진행 시간.
        public float Signaled;
        public float Start;
        public float Duration;
        public int Order;
        // 계산기가 끼워 넣은 것(화자 바뀜 · 대사의 표정) — 그래프에는 없다.
        public bool Synthetic;
        // 연출 묶음 안의 효과(노드가 장면 그래프가 아니라 묶음 에셋에 있다).
        public bool Inner;
        // 같은 토막에서 같은 노드가 다시 재생된 것(신호 고리의 두 바퀴째부터).
        public bool Lap;
        internal object Scope;

        public float End => Start + Duration;
        public float Wait => Start - Signaled;

        // 클릭으로 끝까지 건너뛸 수 있다 — 클릭을 막지 않는 효과 · 계산기가 끼워 넣은 것 · 이벤트 · 묶음 노드(안의 효과가 정한다) ·
        // 고리의 두 바퀴째부터(한 바퀴 돈 뒤에는 클릭을 막지 않는다 — 끝없이 막지 않게).
        public bool Skippable => Synthetic || Lap || !(Node is EffectNode effect) || effect is PresetEffect || !effect.blockInput;

        // 끝 시각에 닿으면 정확히 1이다(시각을 더하고 빼며 생기는 아주 작은 오차로 끝 모습이 1에 모자라지 않게).
        public float ProgressAt(float time) => Duration <= 0f ? (time >= Start ? 1f : 0f) : time >= End - EndTolerance ? 1f : Mathf.Clamp01((time - Start) / Duration);

        const float EndTolerance = 1e-5f;

        public TweenPhase PhaseAt(float time) =>
            time < Signaled ? TweenPhase.Before : time < Start ? TweenPhase.Delay : time < End ? TweenPhase.Running : TweenPhase.Done;
    }

    // 진행 중인 효과와 그 진행도. 한 번짜리(흔들기 · 번쩍임 …)는 frame.Live에, 진행 중인 상태 효과는 frame.Moving에 든다.
    public sealed class TweenLive
    {
        public TweenClip Clip;
        public float Progress;
        public float Eased;
        // 상태 효과(frame.Moving)만: 이 효과가 섞기 시작한 모습(앞)과 끝 모습(뒤). frame.State는 그 사이를 Eased만큼 섞은 것이다. 읽기만 한다.
        public StageState Before;
        public StageState After;
    }

    // 어느 시점의 결과.
    public sealed class TweenFrame
    {
        public float Time;
        // 되풀이 모션의 시계: 플레이어를 기다리는 동안에도 흐른다(게임). 미리보기 · 계산에서는 Time과 같다.
        public float Clock;
        // 지금 토막의 클립 시작 시각(Time의 시계)에 더하면 Clock의 시계가 된다 — 그 토막이 시작하기 전까지 기다린 시간(게임의 실행기만 채운다).
        public float ClockShift;
        public StageState State;
        // 진행 중인 한 번짜리 효과(흔들기 · 번쩍임 · 파티클 …).
        public readonly List<TweenLive> Live = new List<TweenLive>();
        // 진행 중인 상태 효과(앞 · 끝 모습과 함께 — 무대 층이 '바뀌는 중'을 따로 그릴 때. 예: 배경을 와이프로 바꾸기).
        public readonly List<TweenLive> Moving = new List<TweenLive>();
        // 게임의 실행기만 채운다: 앞 프레임 뒤에 시작한 것(소리 · 파티클처럼 한 번 내는 것을 여기서 낸다). 건너뛰거나 조용히 지나간 것은 들지 않는다.
        public readonly List<TweenClip> Started = new List<TweenClip>();
    }

    public sealed class TweenTrack
    {
        // 한 토막 안에서 같은 노드가 다시 재생되는 횟수의 끝(고리 막이). 게임도 같다.
        public const int MaxRepeats = 8;
        const int MaxDepth = 64;
        // 계산기가 끼워 넣는 것의 시간: 화자가 바뀜 · 대사에 적은 표정으로 바뀜. 화자 · 표정은 글 · 그림이라 시작하는 순간 바뀌므로
        // 모습(StageState)은 시간이 바꾸지 않는다 — 0이 기본이다(초점이 부드럽게 옮겨 가는 것은 무대가 그릴 때 한다).
        // 표정 시간을 0보다 크게 주면 그동안 frame.Moving에 앞 · 뒤 모습이 들어 무대가 두 그림을 겹쳐 바꿀 수 있다(아스트라에는 DB › 이야기 설정의 값을 넘긴다).
        public const float DefaultSpeakerChange = 0f;
        public const float DefaultExpressionChange = 0f;

        public SceneGraphAsset Scene { get; private set; }
        public readonly List<TweenSegment> Segments = new List<TweenSegment>();
        // 시작 순서대로.
        public readonly List<TweenClip> Clips = new List<TweenClip>();
        // 따라간 흐름 노드(트리거가 아닌 분기 · 값 바꾸기도 든다).
        public readonly List<GraphNode> Flow = new List<GraphNode>();
        // 계산하다 알게 된 것(고리 · 아직 넣지 않는 것).
        public readonly List<string> Notes = new List<string>();
        public float Length { get; private set; }

        public float SpeakerChangeSeconds = DefaultSpeakerChange;
        public float ExpressionChangeSeconds = DefaultExpressionChange;

        // 신호가 흐르는 그래프 하나(장면 그래프, 또는 그 안에서 재생된 연출 묶음 하나).
        sealed class SignalScope
        {
            public NodeGraph Graph;
            public EffectContext Context;
            public SignalScope Parent;
            // 묶음이면 그 묶음 노드(바깥 그래프에 있다).
            public PresetEffect Owner;
            public TweenClip OwnerClip;
        }

        int _segmentCount;
        // 지금 짓는 대사 토막의 대사와, 그 대사의 '대사 시작' 신호가 처음 온 때.
        LineNode _openLine;
        float _textStart;
        // 앞 토막에서 미리 온 '대사 시작' 신호(다음 대사가 들어오면 바로 말한다 — 다른 대사 앞으로 온 것은 버린다).
        readonly HashSet<string> _released = new HashSet<string>(StringComparer.Ordinal);

        // 하나씩 쌓는 빈 트랙(게임의 장면 실행기가 쓴다 — 트리거의 순간이 실제로 올 때마다 토막을 더한다).
        public static TweenTrack Open(SceneGraphAsset scene) => new TweenTrack { Scene = scene };

        // 장면 하나를 미리 펴 둔 트랙(연출 탭). 흐름은 갈림길에서 pick이 고른 점(없거나 null이면 선이 이어진 첫 점)을 따른다.
        // expressionChange = 대사에 적은 표정이 바뀌는 시간(게임의 실행기와 같게 — 프로젝트 설정에서 넘긴다).
        public static TweenTrack Build(SceneGraphAsset scene, string entryId = EntryNode.DefaultId, Func<GraphNode, string> pick = null, float typingSpeed = 30f, float expressionChange = DefaultExpressionChange)
        {
            var track = new TweenTrack { Scene = scene, ExpressionChangeSeconds = expressionChange };
            if (scene == null) return track;
            var graph = scene.graph;
            GraphNode node = scene.Entry(entryId);
            if (node == null)
            {
                track.Notes.Add($"시작 '{entryId}'이(가) 없습니다.");
                return track;
            }
            var seen = new HashSet<string>();
            var time = 0f;
            var speaker = "";
            while (node != null)
            {
                if (!seen.Add(node.guid))
                {
                    track.Note("흐름이 지나온 노드로 돌아옵니다 — 거기서 멈췄습니다.");
                    break;
                }
                track.Flow.Add(node);
                switch (node)
                {
                    case EntryNode entry:
                        time = track.AddMoment(entry, EntryNode.StartedPort, "시작", time, false, 0f, speaker).End;
                        node = graph.Next(entry, EntryNode.NextPort);
                        break;
                    case LineNode line:
                    {
                        // 클릭 대기는 글 없는 대사다: 화자는 그대로, 플레이어가 누르기만 기다린다.
                        var click = line is ClickNode;
                        var next = click ? speaker : line.speaker ?? "";
                        var changed = next != speaker;
                        speaker = next;
                        var timed = line.advance != LineAdvance.Click;
                        var typing = click ? 0f : TypingSeconds(line, typingSpeed);
                        time = track.AddLine(line, click ? "기다릴 때" : "대사가 뜰 때", time, !timed, typing, timed ? line.holdSeconds : 0f, speaker, changed).End;
                        time = track.AddMoment(line, LineNode.LeavePort, click ? "누른 뒤" : "넘긴 뒤", time, false, 0f, speaker).End;
                        node = graph.Next(line, LineNode.NextPort);
                        break;
                    }
                    case ChoiceNode choice:
                        time = track.AddMoment(choice, ChoiceNode.ShownPort, "고를 것이 뜰 때", time, true, 0f, speaker).End;
                        time = track.AddMoment(choice, ChoiceNode.PickedPort, "고른 뒤", time, false, 0f, speaker).End;
                        node = graph.Next(choice, pick?.Invoke(choice) ?? FirstWired(graph, choice));
                        break;
                    case BranchNode branch:
                        node = graph.Next(branch, pick?.Invoke(branch) ?? FirstWired(graph, branch));
                        break;
                    case JumpNode jump:
                    {
                        // 다른 시작으로 옮겨 간다: 그 시작의 '시작' 순간이 한 번 더 온다.
                        var target = scene.Entry(jump.entryId);
                        if (target == null)
                        {
                            track.Note($"이동할 시작 '{jump.entryId}'이(가) 없습니다.");
                            node = null;
                            break;
                        }
                        if (!seen.Add(target.guid))
                        {
                            track.Note("흐름이 지나온 노드로 돌아옵니다 — 거기서 멈췄습니다.");
                            node = null;
                            break;
                        }
                        track.Flow.Add(target);
                        time = track.AddMoment(target, EntryNode.StartedPort, "시작", time, false, 0f, speaker).End;
                        node = graph.Next(target, EntryNode.NextPort);
                        break;
                    }
                    case SetValuesNode _:
                    case SignalNode _:
                    case CustomFlowNode _:
                        node = graph.Next(node, CustomFlowNode.NextPort);
                        break;
                    default:
                        node = null;
                        break;
                }
            }
            track.Clips.Sort(ByStart);
            return track;
        }

        static int ByStart(TweenClip a, TweenClip b) => a.Start != b.Start ? a.Start.CompareTo(b.Start) : a.Order.CompareTo(b.Order);

        // 글이 다 나오는 데 걸리는 시간(초). 서식 태그는 글자로 세지 않는다.
        public static float TypingSeconds(LineNode line, float defaultSpeed)
        {
            var speed = line.typingSpeed > 0 ? line.typingSpeed : defaultSpeed;
            return speed <= 0 || string.IsNullOrEmpty(line.text) ? 0f : RichTextLength.Visible(line.text) / speed;
        }

        static string FirstWired(NodeGraph graph, GraphNode node)
        {
            foreach (var port in node.Ports)
                if (port.Kind == PortKind.Flow && port.Side == PortSide.Out && graph.HasWireFrom(node.guid, port.Id))
                    return port.Id;
            return null;
        }

        void Note(string text)
        {
            if (!Notes.Contains(text)) Notes.Add(text);
        }

        // ── 토막 짓기(연출 탭과 게임이 함께 쓴다) ─────────────────

        // 트리거의 한 순간(시작 · 넘긴 뒤 · 고를 것이 뜰 때 · 고른 뒤 · 누른 뒤)의 토막을 더한다.
        // least = 트윈이 없어도 머무는 시간. speaker = 지금 화자(대상을 비운 효과가 가리킨다).
        public TweenSegment AddMoment(GraphNode trigger, string port, string label, float time, bool waits, float least, string speaker)
        {
            var segment = OpenSegment(trigger, port, label, time, waits);
            var scope = new SignalScope { Graph = Scene.graph, Context = new EffectContext { Speaker = speaker ?? "" } };
            Signal(segment, scope, trigger, port, time, new Dictionary<(SignalScope, string), int>(), 0);
            return CloseSegment(segment, time + Mathf.Max(0f, least));
        }

        // 대사(또는 클릭 대기)가 뜨는 순간의 토막. typing = 글이 다 나오는 데 걸리는 시간, hold = 다 나온 뒤 머무는 시간(시간 진행 대사만).
        // changeSpeaker = 무대의 화자가 이 대사의 화자로 바뀐다. 화자 바뀜과 대사에 적은 표정은 계산기가 끼워 넣는다(그래프에는 없다).
        // 글은 이 순간에 나오기 시작한다 — 대사의 '대사 시작' 점에 선이 들어오면 그 신호가 온 때. 신호가 오지 않으면 연출이 다 끝난 때.
        public TweenSegment AddLine(LineNode line, string label, float time, bool waits, float typing, float hold, string speaker, bool changeSpeaker)
        {
            speaker = speaker ?? "";
            var segment = OpenSegment(line, LineNode.EnterPort, label, time, waits);
            var scope = new SignalScope { Graph = Scene.graph, Context = new EffectContext { Speaker = speaker } };
            var counts = new Dictionary<(SignalScope, string), int>();
            var released = _released.Remove(line.guid);
            _released.Clear();
            _openLine = line;
            _textStart = float.PositiveInfinity;
            Signal(segment, scope, line, LineNode.EnterPort, time, counts, 0);
            // 화자 바뀜 · 표정은 진입 신호로 등장한 인물까지 본 뒤에 적용된다(같은 시각이면 나중에 놓인 것이 이긴다).
            if (changeSpeaker) Place(segment, scope, new SpeakerChangeEffect { speaker = speaker, duration = Mathf.Max(0f, SpeakerChangeSeconds) }, time, 0f, true);
            if (!(line is ClickNode) && speaker.Length > 0 && (!string.IsNullOrEmpty(line.expression) || line.expressionSprite != null))
                Place(segment, scope, new ActorExpressionEffect { actor = speaker, expression = line.expression, sprite = line.expressionSprite, duration = Mathf.Max(0f, ExpressionChangeSeconds), blockInput = false }, time, 0f, true);
            var start = time;
            if (Scene.graph.HasWireTo(line.guid, LineNode.TextStartPort) && !released)
            {
                if (!float.IsPositiveInfinity(_textStart)) start = Mathf.Max(time, _textStart);
                else
                {
                    foreach (var clip in segment.Clips)
                        if (!clip.Synthetic)
                            start = Mathf.Max(start, clip.End);
                    Note("'대사 시작'을 기다리는 대사에 신호가 오지 않습니다 — 그 순간의 연출이 다 끝나면 글이 나옵니다.");
                }
            }
            _openLine = null;
            segment.TypingStart = start;
            segment.Typed = start + Mathf.Max(0f, typing);
            Signal(segment, scope, line, LineNode.TypedPort, segment.Typed, counts, 0);
            return CloseSegment(segment, segment.Typed + Mathf.Max(0f, hold));
        }

        // 그 토막 앞의 것을 지운다(게임의 실행기는 끝난 토막을 들고 있지 않는다 — 끝난 토막의 모습은 실행기가 접어 둔다).
        public void ForgetBefore(TweenSegment segment)
        {
            var at = Segments.IndexOf(segment);
            if (at <= 0) return;
            Segments.RemoveRange(0, at);
            Clips.RemoveAll(clip => clip.Segment.Index < segment.Index);
        }

        TweenSegment OpenSegment(GraphNode trigger, string port, string label, float time, bool waits)
        {
            var segment = new TweenSegment { Index = _segmentCount++, Trigger = trigger, Port = port, Label = label, Start = time, Waits = waits };
            Segments.Add(segment);
            return segment;
        }

        TweenSegment CloseSegment(TweenSegment segment, float leastEnd)
        {
            var end = Mathf.Max(segment.Start, leastEnd);
            foreach (var clip in segment.Clips) end = Mathf.Max(end, clip.End);
            segment.Length = end - segment.Start;
            segment.Clips.Sort(ByStart);
            Length = Mathf.Max(Length, end);
            return segment;
        }

        // 그 점에서 나가는 신호를 그 시각에 낸다: 닿는 노드가 그때 신호를 받는다.
        void Signal(TweenSegment segment, SignalScope scope, GraphNode from, string port, float at, Dictionary<(SignalScope, string), int> counts, int depth)
        {
            if (from == null || scope == null) return;
            if (depth > MaxDepth)
            {
                Note("신호가 너무 깊게 이어집니다(고리가 있는지 확인하세요).");
                return;
            }
            foreach (var edge in new List<GraphEdge>(scope.Graph.From(from.guid, port)))
            {
                var target = scope.Graph.Find(edge.toNode);
                switch (target)
                {
                    case PresetEffect preset when edge.toPort == EffectNode.PlayPort:
                        PlayPreset(segment, scope, preset, at, counts, depth);
                        break;
                    case EffectNode effect when edge.toPort == EffectNode.PlayPort:
                    {
                        if (!Count(counts, scope, effect, out var lap)) break;
                        var clip = Place(segment, scope, effect, at, Mathf.Max(0f, effect.delay), false);
                        clip.Lap = lap;
                        Signal(segment, scope, effect, EffectNode.StartedPort, clip.Start, counts, depth + 1);
                        foreach (var mark in effect.marks)
                            Signal(segment, scope, effect, EffectNode.MarkPrefix + mark.id, clip.Start + clip.Duration * Mathf.Clamp01(mark.percent / 100f), counts, depth + 1);
                        Signal(segment, scope, effect, EffectNode.DonePort, clip.End, counts, depth + 1);
                        break;
                    }
                    case TweenEventNode sender when edge.toPort == TweenEventNode.FirePort:
                    {
                        if (!Count(counts, scope, sender, out _)) break;
                        Place(segment, scope, sender, at, 0f, false);
                        foreach (var listener in new List<TweenListenNode>(scope.Graph.OfType<TweenListenNode>()))
                        {
                            if (listener.eventName != sender.eventName || !Count(counts, scope, listener, out _)) continue;
                            Place(segment, scope, listener, at, 0f, false);
                            Signal(segment, scope, listener, TweenListenNode.HeardPort, at, counts, depth + 1);
                        }
                        break;
                    }
                    case LineNode line when edge.toPort == LineNode.TextStartPort:
                        // '대사 시작': 지금 짓는 대사면 그때 글이 나오기 시작한다. 다른 대사 앞으로 온 것은 그 대사가 들어올 때 바로 말하게 한다.
                        if (line == _openLine) _textStart = Mathf.Min(_textStart, at);
                        else if (line != segment.Trigger) _released.Add(line.guid);
                        break;
                    case PresetOutputNode output when scope.Owner != null && edge.toPort == PresetOutputNode.FirePort:
                        // 묶음 밖으로 내보내는 신호: 바깥 그래프에서 묶음 노드의 그 점이 신호를 낸다.
                        Signal(segment, scope.Parent, scope.Owner, PresetEffect.OutputPrefix + output.signal, at, counts, depth + 1);
                        break;
                }
            }
        }

        // 연출 묶음: 안의 시작 노드들이 그 시각(+ 지연)에 신호를 내고, 안의 효과가 모두 끝나면 완료. 안에서 대상을 비운 효과는 묶음 노드의 대상을 가리킨다.
        void PlayPreset(TweenSegment segment, SignalScope scope, PresetEffect preset, float at, Dictionary<(SignalScope, string), int> counts, int depth)
        {
            if (!Count(counts, scope, preset, out var lap)) return;
            var clip = Place(segment, scope, preset, at, Mathf.Max(0f, preset.delay), false);
            clip.Lap = lap;
            var inner = new SignalScope
            {
                Graph = preset.preset != null ? preset.preset.graph : new NodeGraph(),
                Context = scope.Context.With(scope.Context.Resolve(preset.target)),
                Parent = scope,
                Owner = preset,
                OwnerClip = clip,
            };
            Signal(segment, scope, preset, EffectNode.StartedPort, clip.Start, counts, depth + 1);
            var first = segment.Clips.Count;
            foreach (var entry in new List<PresetEntryNode>(inner.Graph.OfType<PresetEntryNode>()))
                Signal(segment, inner, entry, PresetEntryNode.StartPort, clip.Start, counts, depth + 1);
            var end = clip.Start;
            for (var i = first; i < segment.Clips.Count; i++)
                if (Inside(segment.Clips[i].Scope as SignalScope, inner))
                    end = Mathf.Max(end, segment.Clips[i].End);
            clip.Duration = end - clip.Start;
            Signal(segment, scope, preset, EffectNode.DonePort, clip.End, counts, depth + 1);
        }

        static bool Inside(SignalScope scope, SignalScope ancestor)
        {
            for (var s = scope; s != null; s = s.Parent)
                if (s == ancestor)
                    return true;
            return false;
        }

        bool Count(Dictionary<(SignalScope, string), int> counts, SignalScope scope, GraphNode node, out bool lap)
        {
            counts.TryGetValue((scope, node.guid), out var played);
            lap = played > 0;
            if (played >= MaxRepeats)
            {
                Note($"같은 노드가 한 토막에서 {MaxRepeats}번 넘게 재생됩니다(고리) — 거기서 끊었습니다.");
                return false;
            }
            counts[(scope, node.guid)] = played + 1;
            return true;
        }

        TweenClip Place(TweenSegment segment, SignalScope scope, GraphNode node, float at, float wait, bool synthetic)
        {
            var effect = node as EffectNode;
            var duration = effect == null || effect is PresetEffect || !effect.HasDuration ? 0f : Mathf.Max(0f, effect.Length);
            var clip = new TweenClip
            {
                Node = node, Segment = segment, Context = scope.Context, Signaled = at, Start = at + wait, Duration = duration,
                Order = Clips.Count, Synthetic = synthetic, Inner = scope.Owner != null, Scope = scope,
            };
            Clips.Add(clip);
            segment.Clips.Add(clip);
            return clip;
        }

        // ── 읽기 ─────────────────────────────────────────────

        // 그 시각의 무대 모습. start = 장면이 시작할 때의 모습(없으면 빈 무대).
        // lastSegment = 여기까지의 토막만 센다 — 바리게이트에 서 있을 때, 같은 시각에 시작하는 다음 토막(넘긴 뒤 · 다음 대사)은 아직 일어나지 않았다.
        public TweenFrame Evaluate(float time, StageState start = null, int lastSegment = int.MaxValue)
        {
            var frame = new TweenFrame { Time = time, Clock = time, State = start != null ? start.Clone() : new StageState() };
            foreach (var segment in Segments)
            {
                if (segment.Start > time || segment.Index > lastSegment) break;
                Fold(frame, segment, time);
            }
            // 되풀이 모션(떨림 · 둥실 · 흐름)은 그리는 모습에만 얹는다 — 유지되는 모습에는 '돌고 있다'만 남는다.
            StageLoops.Apply(frame.State, frame.Clock);
            return frame;
        }

        // 토막 하나를 그 시각까지 frame에 접는다: 시작한 상태 효과를 시작 순서대로 적용하고(진행 중이면 앞뒤 모습 사이를 곡선대로), 진행 중인 한 번짜리 효과를 모은다.
        // 토막은 차례로 이어지므로(앞 토막의 효과는 다음 토막이 시작하기 전에 모두 끝난다) 토막마다 접어 나가도 처음부터 계산한 것과 같다.
        public static void Fold(TweenFrame frame, TweenSegment segment, float time)
        {
            foreach (var clip in segment.Clips)
            {
                if (clip.Start > time) break;
                if (!(clip.Node is EffectNode effect)) continue;
                var progress = clip.ProgressAt(time);
                if (effect.IsState && effect.Staged)
                {
                    // 연출 프리셋: 그 순간의 모습을 노드가 스스로 적는다(안쪽 트윈마다 길이 · 곡선이 다르다).
                    var since = clip.Start + frame.ClockShift;
                    if (progress >= 1f) effect.ApplyAt(frame.State, clip.Context, 1f, since);
                    else
                    {
                        var before = frame.State;
                        var after = before.Clone();
                        effect.ApplyAt(after, clip.Context, 1f, since);
                        var now = before.Clone();
                        effect.ApplyAt(now, clip.Context, progress, since);
                        frame.State = now;
                        frame.Moving.Add(new TweenLive { Clip = clip, Progress = progress, Eased = effect.MixAt(progress), Before = before, After = after });
                    }
                }
                else if (effect.IsState)
                {
                    if (progress >= 1f) effect.ApplyTo(frame.State, clip.Context);
                    else
                    {
                        var before = frame.State;
                        var after = before.Clone();
                        effect.ApplyTo(after, clip.Context);
                        var eased = Easing.Apply(effect.ease, progress);
                        frame.State = StageBlend.Lerp(before, after, eased);
                        frame.Moving.Add(new TweenLive { Clip = clip, Progress = progress, Eased = eased, Before = before, After = after });
                    }
                }
                else if (progress < 1f && !(effect is PresetEffect)) frame.Live.Add(new TweenLive { Clip = clip, Progress = progress, Eased = Easing.Apply(effect.ease, progress) });
            }
        }

        // 그 시각까지 시작한 상태 효과를 모두 끝 모습으로 적용한다(논리 상태 — 저장 · 건너뛰기 · 이어 하기가 쓰는 '유지되는 모습').
        // clockShift = 그 토막의 TweenFrame.ClockShift(되풀이 모션이 시작한 시각을 같은 시계로 적는다).
        public static void ApplyStarted(StageState state, TweenSegment segment, float time, float clockShift = 0f)
        {
            foreach (var clip in segment.Clips)
            {
                if (clip.Start > time) break;
                if (!(clip.Node is EffectNode effect) || !effect.IsState) continue;
                if (effect.Staged) effect.ApplyAt(state, clip.Context, 1f, clip.Start + clockShift);
                else effect.ApplyTo(state, clip.Context);
            }
        }

        // 그 시각이 든 토막. 바리게이트에 멈춰 선 때(기다리는 토막의 끝 시각)는 그 토막이다.
        public TweenSegment SegmentAt(float time)
        {
            foreach (var segment in Segments)
            {
                if (time < segment.End - 0.0001f) return segment;
                if (segment.Waits && Mathf.Abs(time - segment.End) <= 0.0001f) return segment;
            }
            return Segments.Count > 0 ? Segments[Segments.Count - 1] : null;
        }

        public IEnumerable<TweenClip> ClipsOf(GraphNode node)
        {
            foreach (var clip in Clips)
                if (clip.Node == node)
                    yield return clip;
        }

        public IEnumerable<TweenSegment> SegmentsOf(GraphNode trigger)
        {
            foreach (var segment in Segments)
                if (segment.Trigger == trigger)
                    yield return segment;
        }

        // 그 노드부터 재생하려면 가야 할 시각: 트윈 노드 = 신호를 받는 때, 트리거 = 그 트리거의 첫 순간. 트랙에 없으면 -1.
        public float TimeOf(GraphNode node)
        {
            foreach (var clip in Clips)
                if (clip.Node == node)
                    return clip.Signaled;
            foreach (var segment in Segments)
                if (segment.Trigger == node)
                    return segment.Start;
            return -1f;
        }
    }

    // 무대의 두 모습 사이(k = 0이면 앞, 1이면 뒤). 숫자는 섞고(프로젝트 값의 숫자도), 그림 · 표정 같은 것은 시작하는 순간 뒤의 것으로 바뀐다.
    // 새로 들어오는 인물 · 소품은 투명도가 0에서 올라오고, 나가는 것은 내려가다 사라진다.
    public static class StageBlend
    {
        public static StageState Lerp(StageState from, StageState to, float k)
        {
            var result = to.Clone();
            var fade = Mathf.Clamp01(k);
            result.cameraPosition = Vector3.LerpUnclamped(from.cameraPosition, to.cameraPosition, k);
            result.cameraZoom = Mathf.LerpUnclamped(from.cameraZoom, to.cameraZoom, k);
            result.focusDepth = Mathf.LerpUnclamped(from.focusDepth, to.focusDepth, k);
            result.illustrationOffset = Vector2.LerpUnclamped(from.illustrationOffset, to.illustrationOffset, k);
            result.illustrationZoom = Mathf.LerpUnclamped(from.illustrationZoom, to.illustrationZoom, k);
            result.letterbox = Mathf.Lerp(from.letterbox, to.letterbox, fade);
            result.dim = Mathf.Lerp(from.dim, to.dim, fade);
            result.musicVolume = Mathf.Lerp(from.musicVolume, to.musicVolume, fade);
            // 프로젝트 값(state.Custom): 숫자만 섞는다(앞에 없던 것은 0에서). 글 · 에셋은 시작하는 순간 뒤의 것으로 바뀐다.
            foreach (var after in result.custom)
            {
                var before = from.Custom(after.key);
                after.number = Mathf.LerpUnclamped(before != null ? before.number : 0f, after.number, k);
            }

            foreach (var after in result.actors)
            {
                var before = from.Actor(after.id);
                if (before == null)
                {
                    after.alpha *= fade;
                    continue;
                }
                after.x = Mathf.LerpUnclamped(before.x, after.x, k);
                after.y = Mathf.LerpUnclamped(before.y, after.y, k);
                after.depth = Mathf.LerpUnclamped(before.depth, after.depth, k);
                after.scale = Mathf.LerpUnclamped(before.scale, after.scale, k);
                after.rotation = Mathf.LerpUnclamped(before.rotation, after.rotation, k);
                after.alpha = Mathf.Lerp(before.alpha, after.alpha, fade);
                after.tint = Color.Lerp(before.tint, after.tint, fade);
            }
            foreach (var before in from.actors)
            {
                if (to.Actor(before.id) != null) continue;
                var leaving = before.Clone();
                leaving.alpha *= 1f - fade;
                if (leaving.alpha > 0f) result.actors.Add(leaving);
            }

            foreach (var after in result.props)
            {
                var before = from.Prop(after.id);
                if (before == null)
                {
                    after.alpha *= fade;
                    continue;
                }
                after.x = Mathf.LerpUnclamped(before.x, after.x, k);
                after.y = Mathf.LerpUnclamped(before.y, after.y, k);
                after.depth = Mathf.LerpUnclamped(before.depth, after.depth, k);
                after.size = Mathf.LerpUnclamped(before.size, after.size, k);
                after.scale = Mathf.LerpUnclamped(before.scale, after.scale, k);
                after.rotation = Mathf.LerpUnclamped(before.rotation, after.rotation, k);
                after.alpha = Mathf.Lerp(before.alpha, after.alpha, fade);
                after.tint = Color.Lerp(before.tint, after.tint, fade);
            }
            foreach (var before in from.props)
            {
                if (to.Prop(before.id) != null) continue;
                var leaving = before.Clone();
                leaving.alpha *= 1f - fade;
                if (leaving.alpha > 0f) result.props.Add(leaving);
            }

            foreach (var after in result.frames)
            {
                var before = from.Frame(after.id);
                if (before == null)
                {
                    after.alpha *= fade;
                    continue;
                }
                after.x = Mathf.LerpUnclamped(before.x, after.x, k);
                after.y = Mathf.LerpUnclamped(before.y, after.y, k);
                after.size = Mathf.LerpUnclamped(before.size, after.size, k);
                after.scale = Mathf.LerpUnclamped(before.scale, after.scale, k);
                after.rotation = Mathf.LerpUnclamped(before.rotation, after.rotation, k);
                after.alpha = Mathf.Lerp(before.alpha, after.alpha, fade);
                after.tint = Color.Lerp(before.tint, after.tint, fade);
                BlendContents(before, after, k, fade);
            }
            foreach (var before in from.frames)
            {
                if (to.Frame(before.id) != null) continue;
                var leaving = before.Clone();
                leaving.alpha *= 1f - fade;
                if (leaving.alpha > 0f) result.frames.Add(leaving);
            }
            return result;
        }

        // 컷 안의 일러: 숫자는 섞고, 새로 든 것은 투명도가 올라오고, 빠지는 것은 내려가다 사라진다.
        static void BlendContents(CutFrameState from, CutFrameState to, float k, float fade)
        {
            foreach (var after in to.contents)
            {
                var before = from.Content(after.id);
                if (before == null)
                {
                    after.alpha *= fade;
                    continue;
                }
                after.x = Mathf.LerpUnclamped(before.x, after.x, k);
                after.y = Mathf.LerpUnclamped(before.y, after.y, k);
                after.size = Mathf.LerpUnclamped(before.size, after.size, k);
                after.scale = Mathf.LerpUnclamped(before.scale, after.scale, k);
                after.rotation = Mathf.LerpUnclamped(before.rotation, after.rotation, k);
                after.alpha = Mathf.Lerp(before.alpha, after.alpha, fade);
                after.tint = Color.Lerp(before.tint, after.tint, fade);
            }
            foreach (var before in from.contents)
            {
                if (to.Content(before.id) != null) continue;
                var leaving = before.Clone();
                leaving.alpha *= 1f - fade;
                if (leaving.alpha > 0f) to.contents.Add(leaving);
            }
        }
    }

    // 클릭 한 번이 한 일.
    public enum TweenClick
    {
        // 할 것이 없다(트랙 끝 등).
        None,
        // 방금 건너뛰어 클릭을 막는 중이다.
        Cooldown,
        // 넘길 수 없는 트윈이 도는 중이라 받지 않았다.
        Locked,
        // 넘길 수 있는 트윈을 끝으로 건너뛰었다.
        Skipped,
        // 바리게이트를 넘겼다(다음 넘기기로).
        Passed,
    }

    // 트랙을 재생하는 시계(테스트 재생 · 미리보기). 시간만 움직인다 — 모습은 늘 Track.Evaluate(Time)이다.
    //   배속(0.25 · 0.5 · 1 · 2 … 음수면 거꾸로) · 정지 · 아무 시각으로 가기 · 고른 노드부터 재생. 앞으로 갈 때 바리게이트(플레이어를 기다리는 토막의 끝)에서 멈춘다.
    public sealed class TweenPlayback
    {
        const float Epsilon = 0.0001f;

        public TweenTrack Track { get; private set; }
        public float Time { get; private set; }
        public float Speed = 1f;
        public bool Playing { get; private set; }
        // 멈춰 선 바리게이트(그 토막의 트리거가 플레이어를 기다린다). 없으면 null.
        public TweenSegment Barrier { get; private set; }
        // 넘긴 바리게이트(그 차례까지는 다시 서지 않는다).
        int _passed = -1;

        // 건너뛴 뒤 클릭을 받지 않는 시간(초, 연타로 다음 넘기기까지 가지 않게). 게임의 SceneRunner.SkipCooldown과 같은 뜻.
        public float SkipBlock = 0.3f;
        // 남은 클릭 막힘(초).
        public float Blocked { get; private set; }
        // 클릭을 막는(넘길 수 없는) 트윈 — 마지막 클릭이 Locked였을 때.
        public TweenClip Locker { get; private set; }

        public TweenPlayback(TweenTrack track)
        {
            Track = track;
        }

        // 플레이어의 클릭 한 번:
        //  · 건너뛴 직후(SkipBlock 동안)면 받지 않는다.
        //  · 바리게이트에 서 있으면 넘긴다(다음 넘기기).
        //  · 넘길 수 없는 트윈이 도는 중(지연 포함)이면 받지 않는다.
        //  · 아니면 이 넘기기 단위의 끝으로 건너뛴다 — 그 사이에 넘길 수 없는 트윈이 시작하면 거기까지. 그 뒤 잠깐 클릭을 막는다.
        public TweenClick Click()
        {
            Locker = null;
            if (Track == null) return TweenClick.None;
            if (Blocked > 0f) return TweenClick.Cooldown;
            if (Barrier != null)
            {
                Pass();
                return TweenClick.Passed;
            }
            var segment = Track.SegmentAt(Time);
            if (segment == null || Ended) return TweenClick.None;
            var target = segment.End;
            foreach (var clip in segment.Clips)
            {
                if (clip.Skippable) continue;
                if (clip.Signaled <= Time + Epsilon && Time < clip.End - Epsilon)
                {
                    Locker = clip;
                    return TweenClick.Locked;
                }
                if (clip.Signaled > Time + Epsilon) target = Mathf.Min(target, clip.Signaled);
            }
            if (target <= Time + Epsilon) return TweenClick.None;
            Time = target;
            Blocked = SkipBlock;
            if (segment.Waits && segment.Index > _passed && target >= segment.End - Epsilon)
            {
                Barrier = segment;
                Playing = false;
            }
            return TweenClick.Skipped;
        }

        public bool Ended => Track != null && Time >= Track.Length - Epsilon;

        // 지금까지 온 토막의 끝(바리게이트에 서 있으면 그 토막까지 — 그 뒤 토막은 시각이 같아도 아직이다).
        public int Reached => Barrier != null ? Barrier.Index : int.MaxValue;

        // 지금 시각의 모습.
        public TweenFrame Frame(StageState start = null) => Track.Evaluate(Time, start, Reached);

        // 트랙이 바뀌었다(그래프를 고쳤다): 시각은 그대로 둔다.
        public void Rebind(TweenTrack track)
        {
            // 토막의 수가 그대로면(값만 고쳤다) 넘긴 바리게이트를 기억한다.
            if (Track == null || track == null || Track.Segments.Count != track.Segments.Count) _passed = -1;
            Track = track;
            Time = Mathf.Clamp(Time, 0f, track?.Length ?? 0f);
            Barrier = null;
            if (!Playing) Barrier = Waiting();
        }

        // 지금 시각에 걸린 바리게이트(막 넘긴 것은 뺀다).
        TweenSegment Waiting()
        {
            if (Track == null) return null;
            foreach (var segment in Track.Segments)
                if (segment.Waits && segment.Index > _passed && Mathf.Abs(segment.End - Time) <= Epsilon)
                    return segment;
            return null;
        }

        // 앞으로 갈 때 다음에 걸릴 바리게이트.
        TweenSegment Ahead()
        {
            foreach (var segment in Track.Segments)
                if (segment.Waits && segment.Index > _passed && segment.End >= Time - Epsilon)
                    return segment;
            return null;
        }

        public void Play()
        {
            if (Track == null) return;
            // 바리게이트에 서 있으면 넘긴다. 끝에 서 있으면(앞으로 갈 때) 처음부터 다시.
            if (Barrier != null) _passed = Barrier.Index;
            else if (Speed >= 0f && Ended) Seek(0f);
            Barrier = null;
            Playing = true;
        }

        public void Pause()
        {
            Playing = false;
        }

        // 넘기기: 바리게이트에서 다음 토막으로.
        public void Pass()
        {
            if (Barrier != null) Play();
        }

        public void Seek(float time)
        {
            Time = Mathf.Clamp(time, 0f, Track?.Length ?? 0f);
            Blocked = 0f;
            _passed = -1;
            Barrier = Playing ? null : Waiting();
        }

        // 그 노드부터 재생한다(트윈 노드 = 신호를 받는 때부터). 트랙에 없으면 거짓.
        public bool PlayFrom(GraphNode node)
        {
            var time = Track != null ? Track.TimeOf(node) : -1f;
            if (time < 0f) return false;
            Seek(time);
            // 그 시각에 끝나는 바리게이트는 이미 넘긴 것이다(그 뒤에서 시작한다). 그 노드가 든 토막 앞의 것만.
            var own = -1;
            foreach (var clip in Track.ClipsOf(node))
            {
                own = clip.Segment.Index;
                break;
            }
            if (own < 0)
                foreach (var segment in Track.SegmentsOf(node))
                {
                    own = segment.Index;
                    break;
                }
            _passed = own - 1;
            Barrier = null;
            Playing = true;
            return true;
        }

        public void Tick(float deltaTime)
        {
            // 클릭 막힘은 바리게이트에 서 있어도 줄어든다(게임에서는 기다리는 동안에도 시간이 간다). 배속을 따른다.
            if (Blocked > 0f) Blocked = Mathf.Max(0f, Blocked - deltaTime * Mathf.Max(0.01f, Mathf.Abs(Speed)));
            if (!Playing || Track == null) return;
            var next = Time + deltaTime * Speed;
            if (Speed < 0f)
            {
                _passed = -1;
                Time = Mathf.Max(0f, next);
                if (Time <= 0f) Playing = false;
                return;
            }
            var barrier = Ahead();
            if (barrier != null && next >= barrier.End - Epsilon)
            {
                Time = barrier.End;
                Barrier = barrier;
                Playing = false;
                return;
            }
            Time = Mathf.Min(next, Track.Length);
            if (Time >= Track.Length) Playing = false;
        }
    }
}
