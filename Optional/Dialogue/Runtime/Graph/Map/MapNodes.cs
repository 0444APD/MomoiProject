using System;
using System.Collections.Generic;
using UnityEngine;

namespace GBible.Dialogue
{
    // 스토리 지도의 노드.
    [Serializable]
    public abstract class MapNode : GraphNode
    {
        // 지도에 보일 이름(비워도 된다).
        public string title = "";
    }

    [Serializable, StoryNode("시작", Category = "지도", Graphs = GraphKinds.Map, Order = -10)]
    public sealed class MapStartNode : MapNode
    {
        public const string DefaultId = "start";
        public const string NextPort = "next";

        public string startId = DefaultId;

        public override string Summary => startId;

        public override IEnumerable<PortInfo> Ports
        {
            get { yield return PortInfo.FlowOut(NextPort, "다음"); }
        }
    }

    // 노드의 약속: 들어온다 → 자기 일을 한다 → 결과 이름을 내놓는다.
    // 지도 실행기는 들어올 때 요청(CreateRequest)을 게임 쪽에 내고 기다린다. 게임 쪽이 Complete(결과 이름)를 부르면 그 이름의 점에서 나가는 선을 따라간다.
    // 프로젝트는 이 클래스를 상속하고 [StoryNode(…, Graphs = GraphKinds.Map)]를 붙여 다른 방식의 이벤트 · 전투를 새 노드 종류로 더한다.
    [Serializable]
    public abstract class MapRequestNode : MapNode
    {
        public const string ResultPrefix = "out:";

        public static string ResultPort(string result) => ResultPrefix + result;

        // 이 노드가 내놓을 수 있는 결과 이름(결과마다 나가는 점이 하나씩 생긴다).
        public abstract IEnumerable<string> Results { get; }

        // 게임 쪽에 낼 요청.
        public abstract StoryRequest CreateRequest();

        public override IEnumerable<PortInfo> Ports
        {
            get
            {
                yield return PortInfo.FlowIn();
                foreach (var result in Results)
                    yield return PortInfo.FlowOut(ResultPort(result), result);
            }
        }
    }

    // 장면: 장면 그래프 하나를 시작 ID부터 재생한다. 결과 이름은 그 장면의 결과 노드들이 정한다.
    [Serializable, StoryNode("장면", Category = "지도", Graphs = GraphKinds.Map, Order = -9, Color = "#4C7BD9")]
    public class SceneMapNode : MapRequestNode
    {
        public SceneGraphAsset scene;
        public string entryId = EntryNode.DefaultId;
        // 앞 장면의 무대 이어받기: 켜면 지도에서 바로 앞에 끝난 장면의 끝 모습(퇴장하지 않은 대상)에서 시작한다. 끄면 빈 무대에서 시작한다.
        public bool inheritStage;

        public virtual bool IsEvent => false;

        public override string Summary => scene != null ? scene.SceneId : "없음";

        public override IEnumerable<string> Results => scene != null ? scene.ResultNames() : new List<string> { StoryResults.Default };

        public override StoryRequest CreateRequest() => new PlaySceneRequest(scene, entryId, IsEvent);
    }

    // 이벤트: 장면과 같은 것이고, 지도에서 이름표와 색만 다르다(플레이어가 고르는 것이 중심인 장면).
    [Serializable, StoryNode("이벤트", Category = "지도", Graphs = GraphKinds.Map, Order = -8, Color = "#D9A441")]
    public sealed class EventMapNode : SceneMapNode
    {
        public override bool IsEvent => true;
    }

    // 전투: 전투 하나를 시작하게 하고 결과(승 · 패 · 그 밖)를 기다린다. 결과 이름은 전투마다 정한다.
    [Serializable, StoryNode("전투", Category = "지도", Graphs = GraphKinds.Map, Order = -7, Color = "#D9534F")]
    public sealed class BattleMapNode : MapRequestNode
    {
        public const string Win = "win";
        public const string Lose = "lose";

        // 전투 ID와 전투 설정 에셋(어느 쪽을 쓸지는 게임 쪽이 정한다).
        public string battleId = "";
        public UnityEngine.Object config;
        public List<string> results = new List<string> { Win, Lose };

        public override string Summary => !string.IsNullOrEmpty(battleId) ? battleId : config != null ? config.name : "없음";

        public override IEnumerable<string> Results => results;

        public override StoryRequest CreateRequest() => new StartBattleRequest(battleId, config);
    }

    // 분기: 이야기 값으로 갈린다(기다리지 않는다).
    [Serializable, StoryNode("분기", Category = "지도", Graphs = GraphKinds.Map, Order = -6)]
    public sealed class MapBranchNode : MapNode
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

    // 엔딩: 지도의 끝.
    [Serializable, StoryNode("엔딩", Category = "지도", Graphs = GraphKinds.Map, Order = 10, Color = "#8E6FD9")]
    public sealed class EndingMapNode : MapNode
    {
        public string endingId = "";

        public override string Summary => endingId;

        public override IEnumerable<PortInfo> Ports
        {
            get { yield return PortInfo.FlowIn(); }
        }
    }

    // 빈 노드: 아직 종류를 정하지 않은 자리(씬 모니터의 플로우 화면에서 '새 노드'로 만든다). 실행기는 그냥 지나간다(다음 점으로).
    // holder = 빈 그룹(폴더)의 자리를 지키는 노드다 — 그 그룹에 노드가 들어오면 사라진다.
    [Serializable, StoryNode("빈 노드", Category = "지도", Graphs = GraphKinds.Map, Order = 20)]
    public sealed class BlankMapNode : MapNode
    {
        public const string NextPort = "next";

        [HideInInspector] public bool holder;

        public override string Summary => title;

        public override IEnumerable<PortInfo> Ports
        {
            get
            {
                yield return PortInfo.FlowIn();
                yield return PortInfo.FlowOut(NextPort, "다음");
            }
        }
    }

    // ── 게임 쪽에 내는 요청 ──────────────────────────────────

    public abstract class StoryRequest
    {
        // 요청을 낸 지도 노드.
        public MapNode Node { get; internal set; }
        // 저장한 진행에서 이어 온 요청(장면이면 장면의 진행 기록으로 이어 한다).
        public bool Resumed { get; internal set; }
    }

    public sealed class PlaySceneRequest : StoryRequest
    {
        public readonly SceneGraphAsset Scene;
        public readonly string EntryId;
        public readonly bool IsEvent;

        public PlaySceneRequest(SceneGraphAsset scene, string entryId, bool isEvent)
        {
            Scene = scene;
            EntryId = entryId;
            IsEvent = isEvent;
        }
    }

    public sealed class StartBattleRequest : StoryRequest
    {
        public readonly string BattleId;
        public readonly UnityEngine.Object Config;

        public StartBattleRequest(string battleId, UnityEngine.Object config)
        {
            BattleId = battleId;
            Config = config;
        }
    }

    public sealed class EndingRequest : StoryRequest
    {
        public readonly string EndingId;

        public EndingRequest(string endingId)
        {
            EndingId = endingId;
        }
    }

    // 프로젝트가 더한 노드 종류의 요청. 더 실어 보낼 것이 있으면 상속하거나, 받는 쪽이 Node를 자기 노드 형식으로 읽는다.
    public class CustomRequest : StoryRequest
    {
        public readonly string Kind;

        public CustomRequest(string kind)
        {
            Kind = kind;
        }
    }
}
