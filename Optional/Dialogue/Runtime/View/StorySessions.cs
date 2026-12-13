// 세션마다 이야기의 플레이어 데이터 키를 정의한다 — 판 · 프로필을 불러오기 전에 있어야 저장한 진행이 들어온다.
// 멀티 서버: 들어오는 사람마다 그 사람의 몫(주인만 보는 칸)을 둔다.
// 화면 세션의 구동기(StoryDriver): 판을 저장하기 직전에 진행을 적고, 판을 불러온 뒤 이어 가고, 플레이가 멈추면 뗀다 — 프로젝트는 Attach만 부른다.
using GBible;
using UnityEngine;

namespace GBible.Dialogue
{
    static class StorySessions
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void Hook()
        {
            GBibleRuntime.SessionCreated += StoryRules.Prepare;
            GBibleRuntime.Saving += StoryDriver.Flush;
            GBibleRuntime.RunLoaded += StoryDriver.Resume;
            GBibleRuntime.Stopped += _ => StoryDriver.Detach();
            StoryRules.Prepare(GBibleRuntime.Session);
            GameNet.ServerStarted += WatchServer;
            GameNet.RoomStarting += room => WatchServer(room?.Server);
        }

        static void WatchServer(NetServer server)
        {
            if (server == null) return;
            StoryRules.Prepare(server.Session);
            foreach (var player in server.Players) server.Session.Data.AddPlayer(player.Id);
            server.PlayerJoined += player => server.Session.Data.AddPlayer(player.Id);
        }
    }
}
