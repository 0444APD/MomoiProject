// 통합 모니터 › 프로젝트의 몫: 이 게임이 무엇을 보이고 무엇을 시키나. 게임 프로젝트가 이 클래스를 하나 이어받아 적는다(없으면 빈 채로 뜬다).
//   Assets/MomoiProject/Code/Editor/Hub/GameHub.cs — `public sealed class GameHub : HubProject`
// 무엇을 넣나 · 무엇을 접나 · 양의 한계는 문서 `Modules/Hub-Board.md`가 정본이다. 여기에는 항목만 적고 모양은 적지 않는다.
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;

namespace GBible.EditorTools
{
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public abstract class HubProject
    {
        static HubProject _current;

        public static HubProject Current
        {
            get
            {
                if (_current != null) return _current;
                var type = TypeCache.GetTypesDerivedFrom<HubProject>().FirstOrDefault(t => !t.IsAbstract && t != typeof(NoProject));
                return _current = type == null ? new NoProject() : (HubProject)Activator.CreateInstance(type);
            }
        }

        // 위 줄 가운데의 한 줄(어느 칸에 있든 보인다): 지금 어디인가.
        public virtual string Summary(GameSession session) => "게임 켜짐 · " + HubUi.Clock(session.Clock.Time);

        // '지금' 칸: 수치와 객체.
        public abstract void Board(HubBoard board);

        // 'DB' 칸: 값이 채워진 항목의 갈래. 적지 않은 종류도 저절로 나온다(HubDb.cs).
        public virtual void Entries(HubDb db) { }

        // 그 칸의 글이 어느 형식의 칸 이름인가(굴린 스탯의 "attack" → 스탯 묶음). 정하면 부르는 말로 보이고, 고칠 때 목록에서 고른다.
        public virtual Type NamesFrom(FieldInfo field) => null;

        // '명령' 칸: 이 게임의 명령. 게임 행동(GameAction)과 코드의 session.Debug.Register로 등록한 것은 저절로 들어온다 — 여기에는 규칙을 건너뛰는 일과 게임을 켜기 전에도 쓰는 것을 적는다.
        public virtual HubCommand[] Commands => Array.Empty<HubCommand>();

        // 처음부터 별을 단 명령의 이름(8개까지). 개발자가 별을 눌러 바꾼다.
        public virtual string[] Pins => Array.Empty<string>();

        // 값 찾기와 이벤트의 칸에서 코드 이름을 부르는 말("hp" → "체력"). [FieldLabel]이 붙은 칸은 적지 않아도 된다.
        public virtual System.Collections.Generic.IReadOnlyDictionary<string, string> Words => NoWords;
        static readonly System.Collections.Generic.Dictionary<string, string> NoWords = new System.Collections.Generic.Dictionary<string, string>();

        // 원본(DB)에서 이름이 다른 칸("hp" → "maxHp"): 값을 눌렀을 때 원래 값을 찾는 데 쓴다. 이름이 같으면 적지 않아도 된다.
        public virtual System.Collections.Generic.IReadOnlyDictionary<string, string> Originals => NoWords;

        // DB 항목이 칸으로 직접 가리키지 않는 에셋(이름 규칙으로 불러오는 그림 · 프리팹 등).
        public virtual System.Collections.Generic.IEnumerable<(string name, UnityEngine.Object asset)> Assets(GBible.Data.GameData entry) => Array.Empty<(string, UnityEngine.Object)>();

        // '명령' 칸의 분류와 거기 드는 묶음. 적은 차례대로 단추가 된다. 여기에 없는 묶음은 GBible의 분류나 '그 밖'으로 간다.
        public virtual (string kind, string[] groups)[] Kinds => Array.Empty<(string, string[])>();

        // 게임 행동 · 이벤트의 칸을 채울 것: 판 안의 객체를 가리키는 칸(쓰는 유닛 · 상자)은 지금 있는 것 가운데서 고르게 한다. null이면 형식대로 묻는다.
        public virtual HubInput InputFor(Type type, System.Reflection.FieldInfo field) => null;

        // 지금 판의 플레이어. 둘 이상이면 게임 행동을 누가 하는지 고른다.
        public virtual System.Collections.Generic.IEnumerable<(string id, string name)> Actors(GameSession session) => Array.Empty<(string, string)>();

        // 0.25초마다(게임을 켠 뒤 이어서 할 일 등).
        public virtual void Tick() { }

        public bool Empty => this is NoProject;

        sealed class NoProject : HubProject
        {
            public override void Board(HubBoard board) { }
        }
    }

    // 지금 보고 고치는 판. 멀티면 판정하는 쪽(서버 · 방장)을 본다 — 비밀 값까지 보이고, 고친 것이 모두에게 간다.
    public static class HubSession
    {
        internal static GameSession Given;   // 시험이 넣은 판
        internal static string Look;         // 멀티에서 골라 보는 쪽(GameNet.Sessions의 이름). 비우면 판정하는 쪽

        static GameSession Looked => Look == null ? null : GameNet.Sessions.Where(s => s.name == Look).Select(s => s.session).FirstOrDefault();

        public static GameSession Authority => Given ?? (!EditorApplication.isPlaying ? null
            : Looked is GameSession picked && !picked.IsClient && !GameNet.IsReplaying ? picked
            : GameNet.Server?.Session ?? (GameNet.Client == null && !GameNet.IsReplaying ? GBibleRuntime.Session : null));

        public static GameSession View => Given ?? (EditorApplication.isPlaying ? Looked ?? Authority ?? GBibleRuntime.Session : null);

        // 판을 고치는 일은 모두 행동 하나로 — 기록에 남고 되돌릴 수 있다. 안 되면 까닭을 던진다(창이 알림으로 보인다).
        public static void Edit(string what, Action<GameApi> edit)
        {
            var session = Authority ?? throw new InvalidOperationException(EditorApplication.isPlaying ? "참가자 화면이라 판을 고칠 수 없습니다. 방장 화면에서 고칩니다." : "게임이 꺼져 있습니다.");
            var record = session.Do(new DeveloperEditAction { label = "통합 모니터: " + what, Edit = () => edit(session.Game) });
            if (record != null && record.Status == ActionStatus.Failed) throw new InvalidOperationException(record.Error);
        }
    }

    // 이 컴퓨터 · 이 프로젝트에만 남는 것(별 등). UserSettings에 있어 커밋되지 않는다.
    static class HubStore
    {
        public static string[] List(string key, string[] first)
        {
            var text = EditorUserSettings.GetConfigValue("MomoiProject.Hub." + key);
            if (string.IsNullOrEmpty(text)) return first;
            try { return (MiniJson.Deserialize(text) as System.Collections.Generic.List<object>)?.OfType<string>().ToArray() ?? first; }
            catch (FormatException) { return first; }
        }

        public static void Save(string key, string[] values) => EditorUserSettings.SetConfigValue("MomoiProject.Hub." + key, MiniJson.Serialize(values.Cast<object>().ToList()));

        // 있으면 빼고 없으면 더한다.
        public static void Toggle(string key, string[] first, string value)
        {
            var list = List(key, first).ToList();
            if (!list.Remove(value)) list.Add(value);
            Save(key, list.ToArray());
        }
    }
}
