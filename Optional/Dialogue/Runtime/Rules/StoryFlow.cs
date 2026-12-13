// 흐름 지점 — 되감을 수 있는 때(지도 노드에 들어섬 · 대사 · 선택, 프로젝트가 더하는 전투 시작 · 턴 시작)를 세션의 Undo 지점(HistoryMark)과 함께 적어 둔다.
// 프로젝트의 지점은 이음(StoryLink.Attached)에서 이벤트를 받아 host.Flow.Mark(FlowKinds.Battle, …)로 적는다.
// 되감기 = 그 지점 뒤의 행동을 모두 Undo한다(값 · 난수 · 전투 · 지도 자리가 함께 돌아간다). 재생 중인 장면은 StoryHost가 판 데이터에 맞춰 다시 놓는다.
// 지점은 이 세션 안에서만 뜻이 있다(판 저장에 Undo 이력이 없다) — 새 판 · 불러오기 · Undo 끊는 이벤트로 이력이 비면 지점도 사라진다.
using System;
using System.Collections.Generic;
using GBible;

namespace GBible.Dialogue
{
    public static class FlowKinds
    {
        public const string Node = "node";       // 지도 노드에 들어섬
        public const string Battle = "battle";   // 전투 시작(다시 시작 포함)
        public const string Turn = "turn";       // 턴 시작
        public const string Choice = "choice";   // 선택을 기다림
        public const string Line = "line";       // 대사
    }

    public sealed class FlowPoint
    {
        // 이 지점까지 끝난 행동(세션의 Undo 지점).
        public long mark;
        public string kind = "";
        public string label = "";
    }

    public sealed class StoryFlow : IDisposable
    {
        // 보관할 지점 수(오래된 것부터 버린다).
        public const int Limit = 80;

        readonly GameSession _session;
        readonly List<FlowPoint> _points = new List<FlowPoint>();
        readonly List<IDisposable> _subscriptions = new List<IDisposable>();

        // 되감은 뒤(화면은 판 데이터대로 다시 그린다).
        public event Action Rewound;

        public StoryFlow(GameSession session)
        {
            _session = session;
            _subscriptions.Add(session.Events.SubscribeAfterAction<StoryNodeEntered>(e => Mark(FlowKinds.Node, NodeLabel(e))));
            session.Data.TransactionUndone += OnUndone;
            session.Data.TransactionForgotten += OnForgotten;
        }

        public void Dispose()
        {
            foreach (var subscription in _subscriptions) subscription.Dispose();
            _subscriptions.Clear();
            _session.Data.TransactionUndone -= OnUndone;
            _session.Data.TransactionForgotten -= OnForgotten;
        }

        // 지금 되감을 수 있는 지점(오래된 것부터). 마지막 것이 지금 자리다.
        public IReadOnlyList<FlowPoint> Points
        {
            get
            {
                Prune();
                return _points;
            }
        }

        // 지금 자리를 지점으로 적는다(행동 밖에서). 같은 행동에서 여러 번 부르면 더 큰 단위 하나만 남는다(노드 > 전투 > 턴 > 선택 > 대사).
        public void Mark(string kind, string label)
        {
            Prune();
            var mark = _session.HistoryMark;
            if (mark <= 0) return;
            if (_points.Count > 0 && _points[_points.Count - 1].mark == mark)
            {
                var last = _points[_points.Count - 1];
                if (Rank(kind) > Rank(last.kind))
                {
                    last.kind = kind;
                    last.label = label ?? "";
                }
                return;
            }
            _points.Add(new FlowPoint { mark = mark, kind = kind, label = label ?? "" });
            if (_points.Count > Limit) _points.RemoveAt(0);
        }

        // 그 지점으로 되감는다. 되돌린 행동 수를 돌려준다(이미 그 자리면 0).
        public int RewindTo(FlowPoint point)
        {
            Prune();
            if (point == null || !_points.Contains(point)) return 0;
            var undone = _session.UndoTo(point.mark);
            Prune();
            Rewound?.Invoke();
            return undone;
        }

        // 한 지점 앞으로(지금 자리가 지점이면 그 앞 지점, 아니면 마지막 지점). 갈 곳이 없으면 거짓.
        public bool StepBack()
        {
            Prune();
            if (_points.Count == 0) return false;
            var last = _points[_points.Count - 1];
            var target = last.mark < _session.HistoryMark ? last : _points.Count > 1 ? _points[_points.Count - 2] : null;
            if (target == null) return false;
            RewindTo(target);
            return true;
        }

        void OnUndone(Transaction transaction) => _points.RemoveAll(p => p.mark >= transaction.Id);

        // 이력 한도를 넘어 잊힌 행동보다 앞의 지점으로는 갈 수 없다.
        void OnForgotten(Transaction transaction) => _points.RemoveAll(p => p.mark < transaction.Id);

        // 이력이 비었거나(새 판 · 불러오기 · Undo 끊는 이벤트) 앞으로 돌아갔으면 그 뒤 지점은 없다.
        void Prune()
        {
            var now = _session.HistoryMark;
            _points.RemoveAll(p => p.mark > now);
        }

        static int Rank(string kind)
        {
            switch (kind)
            {
                case FlowKinds.Node: return 5;
                case FlowKinds.Battle: return 4;
                case FlowKinds.Turn: return 3;
                case FlowKinds.Choice: return 2;
                default: return 1;
            }
        }

        static string NodeLabel(StoryNodeEntered entered)
        {
            switch (entered.kind)
            {
                case StoryNodeKinds.Scene: return "장면 · " + entered.target;
                case StoryNodeKinds.Event: return "이벤트 · " + entered.target;
                case StoryNodeKinds.Battle: return "전투 · " + entered.target;
                default: return "노드 · " + entered.target;
            }
        }
    }
}
