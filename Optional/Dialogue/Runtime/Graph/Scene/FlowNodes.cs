using System;
using System.Collections.Generic;
using UnityEngine;

namespace GBible.Dialogue
{
    // 장면에 들어오는 곳. 스토리 지도의 장면 노드 · '다른 시작으로' 노드가 이 ID로 들어온다.
    [Serializable, StoryNode("시작", Category = "흐름", Order = -10)]
    public sealed class EntryNode : GraphNode
    {
        public const string DefaultId = "start";
        public const string NextPort = "next";
        public const string StartedPort = "started";

        // 한 장면 안에서 겹치지 않게.
        public string entryId = DefaultId;

        public override string Summary => entryId;

        public override IEnumerable<PortInfo> Ports
        {
            get
            {
                yield return PortInfo.SignalOut(StartedPort, "시작 신호");
                yield return PortInfo.FlowOut(NextPort, "다음");
            }
        }
    }

    // 대사를 넘기는 방식.
    public enum LineAdvance
    {
        // 클릭(자동 진행이면 잠시 뒤 클릭한 것으로 친다).
        [InspectorName("클릭")] Click,
        // 머무는 시간 뒤 스스로 넘어간다. 클릭은 받지 않는다(연출처럼 흘러가는 대사).
        [InspectorName("시간 진행(클릭 무시)")] Timed,
        // 머무는 시간 뒤 넘어가고, 그 전에 클릭해도 넘어간다.
        [InspectorName("시간 진행(클릭 가능)")] TimedOrClick,
    }

    // 대사 한 줄.
    //  신호: 진입(이 줄에 들어옴) · 타이핑 완료 · 넘김(다음으로 가기 직전)
    //  '대사 시작'에 신호를 이으면 그 신호가 올 때까지 글자가 나오지 않는다(연출이 끝난 뒤 말하기).
    [Serializable, StoryNode("대사", Category = "흐름", Order = -9)]
    public class LineNode : GraphNode
    {
        public const string NextPort = "next";
        public const string TextStartPort = "textStart";
        public const string EnterPort = "enter";
        public const string TypedPort = "typed";
        public const string LeavePort = "leave";

        // 화자 ID(무대의 인물 ID와 같다. 비우면 해설).
        public string speaker = "";
        // 다른 이름(비우면 화자의 이름. 예: ???, 병사 A). 번역 키는 '<대사 키>.speaker'.
        public string speakerName = "";
        [TextArea(2, 10)] public string text = "";
        // 번역 키(자동, 바꾸지 않는다). 읽은 대사 기록도 이 키로 남는다.
        [HideInInspector] public string key = StoryIds.NewKey();
        // 화자의 표정 ID(비우면 그대로)와 예외 그림.
        public string expression = "";
        public Sprite expressionSprite;
        // 속마음.
        public bool thought;
        public AudioClip voice;
        // 초당 글자 수(0이면 실행기의 기본 속도).
        [Min(0)] public float typingSpeed;
        public LineAdvance advance = LineAdvance.Click;
        // 시간 진행: 글이 다 나온 뒤 머무는 시간(초).
        [Min(0)] public float holdSeconds = 1.5f;
        // 메모(번역 시트의 메모 칸으로 나간다).
        [TextArea(1, 4)] public string comment = "";

        public override string Summary => (!string.IsNullOrEmpty(speakerName) ? speakerName : string.IsNullOrEmpty(speaker) ? "해설" : speaker) + (thought ? " (생각)" : "");

        public override IEnumerable<PortInfo> Ports
        {
            get
            {
                yield return PortInfo.FlowIn();
                yield return PortInfo.SignalIn(TextStartPort, "대사 시작");
                yield return PortInfo.SignalOut(EnterPort, "진입");
                yield return PortInfo.SignalOut(TypedPort, "타이핑 완료");
                yield return PortInfo.SignalOut(LeavePort, "넘김");
                yield return PortInfo.FlowOut(NextPort, "다음");
            }
        }
    }

    // 클릭 대기: 글상자 없이 플레이어가 누르기만 기다리는 트리거 — 대사 없이 일러로만 된 연출에 둔다.
    //  신호: 기다릴 때(여기에 닿음) · 누른 뒤(다음으로 가기 직전).
    //  실행기는 글 없는 대사로 다룬다: 화자 · 초점은 그대로, 대화 로그 · 읽은 대사에 남지 않는다. 화면(IStoryStage.ShowLine)은 이 노드면 글상자를 숨긴다.
    [Serializable, StoryNode("클릭 대기", Category = "흐름", Order = -7)]
    public sealed class ClickNode : LineNode
    {
        public override string Summary => advance == LineAdvance.Click ? "누르면 넘어감" : $"{holdSeconds:0.##}초 뒤 넘어감";

        public override IEnumerable<PortInfo> Ports
        {
            get
            {
                yield return PortInfo.FlowIn();
                yield return PortInfo.SignalOut(EnterPort, "기다릴 때");
                yield return PortInfo.SignalOut(LeavePort, "누른 뒤");
                yield return PortInfo.FlowOut(NextPort, "다음");
            }
        }
    }

    // 고를 것들을 어떻게 내놓나(화면 쪽이 읽는 힌트). 열린 목록이다(StoryEnums — 프로젝트가 화면 쪽 클래스로 더한다).
    public enum ChoicePresentation
    {
        [InspectorName("대사 글 목록")] TextList,
        [InspectorName("화면 가득한 버튼")] FullScreenButtons,
        [InspectorName("무대 위의 것을 고르기")] StageTargets,
    }

    // 고를 것 버튼의 모양. 화면 쪽이 모양마다 버튼을 만드는 틀을 갈아 끼운다 — 기본은 고르는 방식마다의 기본 모양. 열린 목록이다(StoryEnums).
    public enum ChoiceLook
    {
        [InspectorName("방식의 기본")] Default,
        [InspectorName("글")] Text,
        [InspectorName("그림")] Sprite,
        [InspectorName("모양")] Shape,
    }

    // 고를 것이 무대의 무엇에 붙나.
    public enum ChoiceTargetKind
    {
        [InspectorName("없음(글)")] None,
        [InspectorName("인물")] Actor,
        [InspectorName("소품 · 아이템")] Prop,
        [InspectorName("배경 위 지점")] Hotspot,
    }

    // 확률로 갈리는 결과 하나. 고를 것에 결과가 둘 이상 있으면 가중치대로 하나가 뽑혀 그 점으로 간다.
    [Serializable]
    public sealed class ChoiceOutcome
    {
        [HideInInspector] public string id = StoryIds.NewId();
        public string name = "";
        [Min(0)] public float weight = 1f;
    }

    [Serializable]
    public sealed class ChoiceOption
    {
        [HideInInspector] public string id = StoryIds.NewId();
        // 번역 키(자동, 바꾸지 않는다).
        [HideInInspector] public string key = StoryIds.NewKey();
        [TextArea(1, 4)] public string text = "";
        // 버튼 모양이 '그림'일 때 버튼에 쓸 그림(비우면 글 버튼).
        public Sprite sprite;
        // 무대 위 대상: 인물 · 소품이면 그 ID, 배경 위 지점이면 지점 이름과 영역(배경 비율 0~1).
        public ChoiceTargetKind targetKind = ChoiceTargetKind.None;
        public string target = "";
        public Rect hotspot = new Rect(0.4f, 0.4f, 0.2f, 0.2f);
        // 보일 조건(비우면 항상).
        [SerializeReference] public StoryCondition condition;
        // 잠겨도(조건이 안 맞거나 비용이 모자라도) 흐리게 보여 준다.
        public bool showWhenLocked;
        // 비용: 고르면 이야기 값을 쓴다. 모자라면 잠긴다.
        public List<StoryCost> costs = new List<StoryCost>();
        // 확률 결과: 비면 점 하나, 있으면 결과마다 점 하나.
        public List<ChoiceOutcome> outcomes = new List<ChoiceOutcome>();

        public ChoiceOutcome Outcome(string outcomeId)
        {
            foreach (var outcome in outcomes)
                if (outcome.id == outcomeId)
                    return outcome;
            return null;
        }
    }

    // 선택. 노드 하나가 모든 방식을 다룬다: 글 목록 · 화면 가득한 버튼 · 무대 위의 인물 · 소품 · 배경 위 지점.
    //  신호: 나타남(고를 것들이 뜸) · 고름(떠나기 직전)
    //  고를 수 있는 것이 하나도 없으면 멈추지 않고 '고를 것 없음' 점으로 지나간다.
    [Serializable, StoryNode("선택", Category = "흐름", Order = -8)]
    public sealed class ChoiceNode : GraphNode
    {
        public const string ShownPort = "shown";
        public const string PickedPort = "picked";
        public const string OptionPrefix = "opt:";
        public const string NoChoicePort = "noChoice";
        public const char OutcomeSeparator = '/';

        public ChoicePresentation presentation = ChoicePresentation.TextList;
        // 버튼 모양(비우면 고르는 방식의 기본 모양).
        public ChoiceLook look = ChoiceLook.Default;
        // 고르는 동안 함께 보일 글(비우면 없음)과 그 번역 키.
        [TextArea(1, 4)] public string prompt = "";
        [HideInInspector] public string promptKey = StoryIds.NewKey();
        public List<ChoiceOption> options = new List<ChoiceOption>();

        public static string OptionPort(string optionId) => OptionPrefix + optionId;
        public static string OptionPort(string optionId, string outcomeId) => OptionPrefix + optionId + OutcomeSeparator + outcomeId;

        public ChoiceOption Option(string optionId)
        {
            foreach (var option in options)
                if (option.id == optionId)
                    return option;
            return null;
        }

        public override string Summary => $"{options.Count}개";

        public override IEnumerable<PortInfo> Ports
        {
            get
            {
                yield return PortInfo.FlowIn();
                yield return PortInfo.SignalOut(ShownPort, "나타남");
                yield return PortInfo.SignalOut(PickedPort, "고름");
                for (var i = 0; i < options.Count; i++)
                {
                    var option = options[i];
                    var label = string.IsNullOrEmpty(option.text) ? $"선택 {i + 1}" : option.text;
                    if (option.outcomes.Count == 0) yield return PortInfo.FlowOut(OptionPort(option.id), label);
                    else
                    {
                        for (var k = 0; k < option.outcomes.Count; k++)
                        {
                            var outcome = option.outcomes[k];
                            var name = string.IsNullOrEmpty(outcome.name) ? $"결과 {k + 1}" : outcome.name;
                            yield return PortInfo.FlowOut(OptionPort(option.id, outcome.id), $"{label} · {name}");
                        }
                    }
                }
                yield return PortInfo.FlowOut(NoChoicePort, "고를 것 없음");
            }
        }
    }

    [Serializable, StoryNode("조건 분기", Category = "흐름")]
    public sealed class BranchNode : GraphNode
    {
        public const string TruePort = "true";
        public const string FalsePort = "false";

        // 비면 참.
        [SerializeReference] public StoryCondition condition;

        public override string Summary => condition?.Summary;

        public override IEnumerable<PortInfo> Ports
        {
            get
            {
                yield return PortInfo.FlowIn();
                yield return PortInfo.FlowOut(TruePort, "참");
                yield return PortInfo.FlowOut(FalsePort, "거짓");
            }
        }
    }

    // 이야기 값을 바꾼다. 한 노드의 바꾸기는 한 묶음으로 요청되고, 안 되면 떠나온 대사 · 선택에 머문다.
    [Serializable, StoryNode("값 바꾸기", Category = "흐름")]
    public sealed class SetValuesNode : GraphNode
    {
        public const string NextPort = "next";

        [SerializeReference] public List<StoryChange> changes = new List<StoryChange>();

        public override string Summary => changes.Count == 1 && changes[0] != null ? changes[0].Summary : $"{changes.Count}개";

        public override IEnumerable<PortInfo> Ports
        {
            get
            {
                yield return PortInfo.FlowIn();
                yield return PortInfo.FlowOut(NextPort, "다음");
            }
        }
    }

    // 게임 코드에 신호를 보낸다(SceneRunner.Signaled). 기다리지 않고 다음으로 간다.
    [Serializable, StoryNode("신호 보내기", Category = "흐름")]
    public sealed class SignalNode : GraphNode
    {
        public const string NextPort = "next";

        public string signal = "";

        public override string Summary => signal;

        public override IEnumerable<PortInfo> Ports
        {
            get
            {
                yield return PortInfo.FlowIn();
                yield return PortInfo.FlowOut(NextPort, "다음");
            }
        }
    }

    // 장면의 끝. 결과 이름을 내놓고, 스토리 지도는 그 이름의 선을 따라간다.
    [Serializable, StoryNode("결과 내보내기", Category = "흐름", Order = 10)]
    public sealed class ResultNode : GraphNode
    {
        public string result = StoryResults.Default;

        public override string Summary => result;

        public override IEnumerable<PortInfo> Ports
        {
            get { yield return PortInfo.FlowIn(); }
        }
    }

    // 같은 장면의 다른 시작으로 간다(돌아오지 않는다).
    [Serializable, StoryNode("다른 시작으로", Category = "흐름")]
    public sealed class JumpNode : GraphNode
    {
        public string entryId = EntryNode.DefaultId;

        public override string Summary => entryId;

        public override IEnumerable<PortInfo> Ports
        {
            get { yield return PortInfo.FlowIn(); }
        }
    }

    // 프로젝트 전용 흐름 노드의 바탕. Run이 돌려준 점으로 흐름이 이어진다. [StoryNode]를 붙이면 노드 메뉴에 나온다.
    // 고른 점은 진행 기록에 남아 이어 할 때는 Run을 다시 부르지 않는다. Run 안에서 값을 바꾸지 않는다(값 바꾸기는 '값 바꾸기' 노드로).
    [Serializable]
    public abstract class CustomFlowNode : GraphNode
    {
        public const string NextPort = "next";

        public abstract string Run(SceneRunner runner);

        public override IEnumerable<PortInfo> Ports
        {
            get
            {
                yield return PortInfo.FlowIn();
                yield return PortInfo.FlowOut(NextPort, "다음");
            }
        }
    }
}
