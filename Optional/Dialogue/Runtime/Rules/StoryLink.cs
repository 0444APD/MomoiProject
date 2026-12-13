// 프로젝트가 스토리 지도를 자기 게임에 잇는 자리: 지도 노드에 들어설 때 할 일(씬 정하기 · 전투 시작)과, 결과를 스스로 내는 노드(전투)의 결과.
// 세션마다 하나 — 규칙 등록 자리(Bootstrap.RegisterRules)에서 StoryRules.Link(session, new 내것()).
// 잇지 않아도 장면 · 이벤트 · 분기 · 엔딩은 흐른다. 전투 · 미니게임 · 프로젝트 노드는 누군가 CompleteStoryNode를 할 때까지 기다린다.
using System;
using System.Collections.Generic;
using GBible;

namespace GBible.Dialogue
{
    public abstract class StoryLink
    {
        // 지도의 새 노드에 들어섰다(행동 안 — 판 데이터를 바꾸고 다른 행동을 해도 된다). 이벤트 StoryNodeEntered를 쏘기 직전이다.
        public virtual void Entered(GameApi game, StoryNodeEntered entered) { }

        // 엔딩에 닿았다(행동 안 — StoryEnded를 쏘기 직전).
        public virtual void Ended(GameApi game, StoryEnded ended) { }

        // 지금 노드가 스스로 낸 결과 이름(전투의 승 · 패). null이면 CompleteStoryNode가 받은 결과를 쓴다. 아직 결과가 없으면 Game.Fail을 던진다.
        public virtual string ResultOf(GameApi game, MapNode node) => null;

        // 그 결과에서 나가는 선이 없다. 참을 돌려주면 그 노드에 다시 들어선다(Entered가 다시 불린다 — 전투 다시 하기). 거짓이면 지도가 끊긴 것이다.
        public virtual bool Retry(GameApi game, MapNode node, string result) => false;

        // 개발 도구가 다른 노드로 건너뛴다(JumpToStoryNode) — 하던 것(전투)을 결과 없이 그만둔다.
        public virtual void Abandon(GameApi game) { }

        // 판을 불러온 뒤 지금 노드가 장면이 아니다(전투 · 프로젝트 노드) — 그 노드를 다시 연다. 행동 밖이다.
        public virtual void Resumed(GameApi game, MapNode node) { }

        // 이야기 진행 창구(StoryHost)가 열렸다. 되감기 지점처럼 창구에 물릴 것을 여기서 건다 — 받은 목록에 넣은 구독은 창구와 함께 닫힌다.
        public virtual void Attached(StoryHost host, List<IDisposable> subscriptions) { }
    }
}
