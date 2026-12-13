// 멀티플레이의 이야기. 서버가 값의 주인이다 — 이야기 진행 · 값은 플레이어마다 따로(그 사람에게만 보인다), 값 바꾸기는 서버가 그 노드에서 다시 찾아 확인한 뒤 바꾼다(StoryGuard).
// 클라이언트: 행동은 보내기만 하고 결과는 뒤에 온다.
//   값 바꾸기 — 지금 값으로 먼저 해 보고(서버도 같은 값으로 같은 판정을 한다) 되면 보내고, 결과가 올 때까지 바뀐 값을 겹쳐 읽는다.
//   확률 결과 — 서버가 굴린 값이 올 때까지 실행기가 기다렸다가 같은 선택을 다시 고른다.
//   보낸 것이 남아 있는 동안은 넘기기 · 고르기를 받지 않고 진행도 적지 않는다(StoryHost). 서버가 거절하면 장면을 서버의 진행(앞의 멈춘 곳)으로 되돌린다.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using GBible;

namespace GBible.Dialogue
{
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class StoryNetwork
    {
        sealed class ClientState
        {
            public NetClient Client;
            public bool Watching;
            public StoryOverlay Overlay;
            public bool AwaitingRoll;
            public int RollsBefore;
            public bool Rejected;
        }

        static readonly ConditionalWeakTable<GameSession, ClientState> States = new ConditionalWeakTable<GameSession, ClientState>();

        // 그 클라이언트의 세션을 잇는다. GameNet이 연 클라이언트는 저절로 찾는다 — 직접 만든 클라이언트(테스트 · 봇)만 부른다.
        public static void Bind(NetClient client)
        {
            if (client == null) return;
            var state = States.GetOrCreateValue(client.Session);
            state.Client = client;
            Watch(state);
        }

        // 보낸 행동의 결과를 기다리는 중인가(멀티 클라이언트만 참).
        public static bool Waiting(GameSession session)
        {
            if (session == null || session.Role != SessionRole.Client) return false;
            var client = ClientOf(session);
            return client != null && client.PendingActions > 0;
        }

        // 서버가 이야기 행동을 거절했나(한 번 읽으면 지운다).
        public static bool TakeRejected(GameSession session)
        {
            if (session == null || !States.TryGetValue(session, out var state) || !state.Rejected) return false;
            state.Rejected = false;
            return true;
        }

        static NetClient ClientOf(GameSession session)
        {
            var state = States.GetOrCreateValue(session);
            if (state.Client == null)
            {
                state.Client = GameNet.Client != null && ReferenceEquals(GameNet.Client.Session, session) ? GameNet.Client
                    : GameNet.ExtraClients.FirstOrDefault(c => c != null && ReferenceEquals(c.Session, session));
                Watch(state);
            }
            return state.Client;
        }

        static void Watch(ClientState state)
        {
            if (state.Watching || state.Client == null) return;
            state.Watching = true;
            state.Client.ActionFailed += failure =>
            {
                if (!(failure.Action is ChangeStoryValues || failure.Action is RollStoryChance || failure.Action is CompleteStoryNode || failure.Action is RecordStoryProgress)) return;
                state.Overlay = null;
                state.AwaitingRoll = false;
                state.Rejected = true;
            };
        }

        // 결과가 오기 전까지 겹쳐 읽을 값(기다리는 것이 없으면 null).
        internal static StoryOverlay Overlay(GameSession session)
        {
            if (session == null || session.Role != SessionRole.Client || !States.TryGetValue(session, out var state) || state.Overlay == null) return null;
            if (!Waiting(session)) state.Overlay = null;
            return state.Overlay;
        }

        internal static string Apply(GameStoryValues values, ChangeStoryValues action, bool dryRun)
        {
            var session = values.Game.Session;
            var scratch = new StoryOverlay(values);
            try
            {
                foreach (var change in action.Changes ?? Array.Empty<StoryChange>()) change?.Apply(scratch);
            }
            catch (StoryFailure failure)
            {
                return failure.Message;
            }
            if (dryRun) return null;
            var state = States.GetOrCreateValue(session);
            ClientOf(session);
            values.Game.Do(action);
            var overlay = state.Overlay ?? new StoryOverlay(null);
            foreach (var pair in scratch.numbers) overlay.numbers[pair.Key] = pair.Value;
            foreach (var pair in scratch.flags) overlay.flags[pair.Key] = pair.Value;
            state.Overlay = overlay;
            return null;
        }

        internal static double Roll(GameApi game, string purpose)
        {
            var session = game.Session;
            var state = States.GetOrCreateValue(session);
            ClientOf(session);
            var story = StoryKeys.State(game);
            if (!state.AwaitingRoll)
            {
                state.AwaitingRoll = true;
                state.RollsBefore = story.rolls;
                game.Do(new RollStoryChance { purpose = purpose });
                return double.NaN;
            }
            if (Waiting(session)) return double.NaN;
            state.AwaitingRoll = false;
            return story.rolls != state.RollsBefore ? story.roll : double.NaN;
        }
    }

    // 값 위에 겹친 바뀐 값(멀티 클라이언트가 보낸 뒤 결과를 기다리는 동안 · 먼저 해 볼 때).
    sealed class StoryOverlay : IStoryValueWriter
    {
        readonly IStoryValueReader _under;
        public readonly Dictionary<string, double> numbers = new Dictionary<string, double>(StringComparer.Ordinal);
        public readonly Dictionary<string, bool> flags = new Dictionary<string, bool>(StringComparer.Ordinal);

        public StoryOverlay(IStoryValueReader under)
        {
            _under = under;
        }

        public double GetNumber(string name) => numbers.TryGetValue(name ?? "", out var value) ? value : _under?.GetNumber(name) ?? 0;
        public bool GetFlag(string name) => flags.TryGetValue(name ?? "", out var value) ? value : _under != null && _under.GetFlag(name);

        public void SetNumber(string name, double value)
        {
            if (!string.IsNullOrEmpty(name)) numbers[name] = value;
        }

        public void SetFlag(string name, bool value)
        {
            if (!string.IsNullOrEmpty(name)) flags[name] = value;
        }
    }

    // 멀티 서버: 클라이언트가 보낸 값 바꾸기가 그 사람의 장면 진행에서 닿는 노드인지 본다.
    // 마지막으로 적힌 멈춘 곳(대사 · 선택 — RecordStoryProgress)과 그 뒤에 바꾼 노드에서 그래프의 선을 따라가며, 다른 '값 바꾸기' · 선택 노드는 지나가지 않는다
    // (앞의 값 바꾸기를 건너뛰거나 같은 것을 다시 보낼 수 없다). 분기는 두 길 다 본다. 확률 결과가 어느 길로 갔는지는 보지 않는다.
    static class StoryGuard
    {
        internal static bool Allow(GameApi game, SceneGraphAsset scene, GraphNode target, bool cost)
        {
            if (scene == null || target == null) return false;
            var session = game.Session;
            StoryKeys.EnsureShare(session, StoryKeys.Guard);
            var guard = session.Data.Get<StoryGuardState>(StoryKeys.Guard);
            var saved = StoryKeys.State(game).scene;
            var here = saved != null && saved.scene == scene.SceneId ? saved : null;
            var stop = here == null ? scene.SceneId : $"{here.scene}/{here.entry}/{here.stops}/{here.node}";
            if (guard.stop != stop)
            {
                guard.stop = stop;
                guard.last = "";
            }

            var starts = new List<GraphNode>();
            if (guard.last.Length > 0) starts.Add(scene.graph.Find(guard.last));
            else if (here != null && here.node.Length > 0)
            {
                var at = scene.graph.Find(here.node);
                // 선택의 비용은 그 선택에 멈춰 있을 때만.
                if (cost) return Accept(guard, target, ReferenceEquals(at, target));
                starts.Add(at);
            }
            else if (here != null && scene.Entry(here.entry) is EntryNode entry) starts.Add(entry);
            else starts.AddRange(scene.graph.OfType<EntryNode>());
            if (cost) return Accept(guard, target, false);

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var queue = new Queue<GraphNode>();
            foreach (var start in starts)
                foreach (var next in Next(scene, start))
                    queue.Enqueue(next);
            while (queue.Count > 0)
            {
                var node = queue.Dequeue();
                if (node == null || !seen.Add(node.guid)) continue;
                if (ReferenceEquals(node, target)) return Accept(guard, target, true);
                // 다른 값 바꾸기 · 선택은 지나가지 않는다.
                if (node is SetValuesNode || node is ChoiceNode) continue;
                foreach (var next in Next(scene, node)) queue.Enqueue(next);
            }
            return Accept(guard, target, false);
        }

        static bool Accept(StoryGuardState guard, GraphNode target, bool ok)
        {
            if (ok) guard.last = target.guid;
            return ok;
        }

        static IEnumerable<GraphNode> Next(SceneGraphAsset scene, GraphNode node)
        {
            if (node == null) yield break;
            foreach (var edge in scene.graph.edges)
                if (edge != null && edge.fromNode == node.guid)
                    yield return scene.graph.Find(edge.toNode);
            if (node is JumpNode jump) yield return scene.Entry(jump.entryId);
        }
    }
}
