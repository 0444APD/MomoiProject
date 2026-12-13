// 이야기 진행의 플레이어 데이터. 그래프 코어의 기록 모양을 GBible 데이터 클래스로 옮겨 담는다.
// 자리: 판 데이터 'dialogue.story'(플레이어마다 — 멀티에서는 그 사람에게만 보인다) · 읽은 대사와 본 엔딩 'dialogue.record'(혼자 하기는 프로필, 멀티는 플레이어마다 계정 값).
using System;
using System.Collections.Generic;
using GBible;
using UnityEngine;

namespace GBible.Dialogue
{
    // 판 데이터: 스토리 지도의 지금 자리 · 지나온 길 · 이야기 값 · 재생 중인 장면의 진행.
    [Serializable]
    public class StoryState
    {
        // 지금 지도의 ID(빈 값 = 이야기를 아직 시작하지 않았다).
        public string map = "";
        // 지금 있는 지도 노드.
        public string node = "";
        // 엔딩에 닿았다(판이 끝났다).
        public bool ended;
        public string ending = "";
        public List<StoryStep> trail = new List<StoryStep>();
        // 재생 중인 장면의 진행(장면 밖이거나 아직 멈춘 곳이 없으면 null). 저장 직전과 장면이 끝날 때 적는다.
        public StorySceneSave scene;
        // 이어받을 무대의 재료: 바로 앞에 끝난 장면의 진행 기록. 그 장면도 무대를 이어받았으면 그 앞의 것부터 차례로 든다.
        // 무대 자체(그림 · 소리 에셋)는 저장하지 않고, 이어받는 장면이 열릴 때 이 기록대로 조용히 밟아 끝 모습을 다시 세운다.
        public List<StoryCarry> carry = new List<StoryCarry>();
        [SerializeField] public Dictionary<string, double> numbers = new Dictionary<string, double>();
        [SerializeField] public Dictionary<string, bool> flags = new Dictionary<string, bool>();
        // 마지막으로 굴린 확률 값(선택지의 확률 결과).
        public double roll;
        // 굴린 횟수(멀티 클라이언트가 서버의 새 값이 왔는지 본다).
        public int rolls;

        public bool IsActive => map.Length > 0 && !ended;
    }

    // 세이브 칸과 상관없이 남는 것: 읽은 대사 키(읽은 대사 건너뛰기) · 본 엔딩 ID.
    [Serializable]
    public class StoryRecord
    {
        public List<string> readLines = new List<string>();
        public List<string> endings = new List<string>();
    }

    // 플레이어 데이터 키와 꺼내기. 키는 세션이 만들어질 때 정의되고(StoryRules.Prepare), 없으면 꺼낼 때 정의한다(테스트의 세션).
    public static class StoryKeys
    {
        public const string Story = "dialogue.story";
        public const string Record = "dialogue.record";
        // 멀티의 기록(플레이어마다 · 계정에 남는다).
        public const string PlayerRecord = "dialogue.record.player";
        // 멀티 서버만 보는 값 바꾸기 확인 자리(StoryGuard).
        public const string Guard = "dialogue.guard";

        // 지금 플레이어(행동 안이면 그 행동을 한 사람, 밖이면 이 화면)의 이야기 진행.
        public static StoryState State(GameApi game)
        {
            var session = game.Session;
            Prepare(session);
            EnsureShare(session, Story);
            return session.Data.Get<StoryState>(Story);
        }

        // 지금 플레이어의 기록(읽은 대사 · 본 엔딩).
        public static StoryRecord RecordOf(GameApi game)
        {
            var session = game.Session;
            Prepare(session);
            if (session.Role == SessionRole.Local) return session.Data.Get<StoryRecord>(Record);
            EnsureShare(session, PlayerRecord);
            return session.Data.Get<StoryRecord>(PlayerRecord);
        }

        // 지금 플레이어 번호(행동 안이면 그 행동을 한 사람).
        public static int PlayerOf(GameApi game) => game.Session.Data.CurrentPlayer?.Invoke() ?? 0;

        // 그 세션에 이야기 키가 정의되어 있나(이야기를 쓰지 않는 세션을 건드리지 않고 볼 때).
        public static bool Has(GameSession session) => session != null && session.Data.IsPerPlayer(Story);

        public static void Prepare(GameSession session)
        {
            var data = session.Data;
            if (!data.IsPerPlayer(Story))
                data.DefinePerPlayer(Story, DataZone.Session, typeof(StoryState), new StoryState(), "이야기 진행", ownerOnly: true);
            if (session.Role == SessionRole.Local)
            {
                if (!data.IsDefined(Record)) data.Define(Record, DataZone.Meta, new StoryRecord(), "이야기 기록");
            }
            else
            {
                if (!data.IsPerPlayer(PlayerRecord))
                    data.DefinePerPlayer(PlayerRecord, DataZone.Session, typeof(StoryRecord), new StoryRecord(), "이야기 기록", ownerOnly: true, account: true);
                if (!data.IsPerPlayer(Guard))
                    data.DefinePerPlayer(Guard, DataZone.Session, typeof(StoryGuardState), new StoryGuardState(), "이야기 값 바꾸기 확인", serverOnly: true);
            }
            // 이 화면의 플레이어 몫은 지금 둔다(행동 밖 — 서버는 들어오는 사람마다 StorySessions가 둔다).
            if (session.Role != SessionRole.Server) data.AddPlayer(data.CurrentPlayer?.Invoke() ?? 0);
        }

        // 지금 플레이어의 몫이 아직 없으면 만든다(키를 늦게 정의했거나 플레이어가 그 뒤에 들어왔을 때).
        internal static void EnsureShare(GameSession session, string key)
        {
            var data = session.Data;
            if (data.IsDefined(key)) return;
            data.AddPlayer(data.CurrentPlayer?.Invoke() ?? 0);
        }
    }

    // 멀티 서버의 값 바꾸기 확인 자리: 마지막으로 본 멈춘 곳과 그 뒤에 바꾼 노드.
    [Serializable]
    public class StoryGuardState
    {
        public string stop = "";
        public string last = "";
    }

    // 끝난 장면 하나: 어느 지도 노드의 장면이 어떤 길로 끝났나.
    [Serializable]
    public class StoryCarry
    {
        public string node = "";
        public StorySceneSave scene;
    }

    // 지나온 길 한 칸: 어느 노드가 어떤 결과를 냈나.
    [Serializable]
    public class StoryStep
    {
        public string node = "";
        public string result = "";
    }

    // 장면 진행 기록(스토리 그래프의 SceneProgress와 같은 모양).
    [Serializable]
    public class StorySceneSave
    {
        public string scene = "";
        public string entry = "";
        public List<string> decisions = new List<string>();
        public int stops;
        public string node = "";

        public StorySceneSave Clone() => new StorySceneSave
        {
            scene = scene, entry = entry, decisions = new List<string>(decisions), stops = stops, node = node,
        };

        public static StorySceneSave From(SceneProgress progress) => progress == null ? null : new StorySceneSave
        {
            scene = progress.scene, entry = progress.entry, decisions = new List<string>(progress.decisions),
            stops = progress.stops, node = progress.node,
        };

        public SceneProgress ToProgress() => new SceneProgress
        {
            scene = scene, entry = entry, decisions = new List<string>(decisions), stops = stops, node = node,
        };
    }
}
