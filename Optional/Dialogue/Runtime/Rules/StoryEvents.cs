using System;
using GBible;

namespace GBible.Dialogue
{
    // 스토리 지도의 노드 종류(이벤트 필드로 거른다).
    public static class StoryNodeKinds
    {
        public const string Scene = "scene";
        public const string Event = "event";
        public const string Battle = "battle";
        public const string Custom = "custom";

        // 지도 노드의 종류와 대상(장면 · 이벤트면 장면 ID, 전투면 전투 ID, 프로젝트 노드면 요청 종류).
        public static string Of(MapNode node)
        {
            switch (node)
            {
                case EventMapNode _: return Event;
                case SceneMapNode _: return Scene;
                case BattleMapNode _: return Battle;
                default: return Custom;
            }
        }

        public static string TargetOf(MapNode node)
        {
            switch (node)
            {
                case SceneMapNode scene: return scene.scene != null ? scene.scene.SceneId : "";
                case BattleMapNode battle: return battle.battleId ?? "";
                case MapRequestNode request: return (request.CreateRequest() as CustomRequest)?.Kind ?? "";
                default: return "";
            }
        }
    }

    // 스토리 지도의 새 노드에 들어섰다(자동 저장하는 때). 멀티에서는 그 플레이어에게만 간다.
    [Serializable, GameEvent("이야기 노드에 들어섬")]
    public class StoryNodeEntered : IOwnedEvent
    {
        // 그 이야기의 플레이어(혼자 하기는 이 화면의 플레이어).
        public int player;
        public int Owner => player;
        public string map = "";
        public string node = "";
        // StoryNodeKinds의 값.
        public string kind = "";
        // 장면 · 이벤트면 장면 ID, 전투면 전투 설정 ID, 프로젝트 노드면 요청 종류.
        public string target = "";
    }

    // 엔딩에 닿았다(판 끝).
    [Serializable, GameEvent("엔딩에 닿음")]
    public class StoryEnded : IOwnedEvent
    {
        public int player;
        public int Owner => player;
        public string map = "";
        public string ending = "";
    }
}
