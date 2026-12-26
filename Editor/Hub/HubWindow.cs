// 통합 모니터: 창 한 장에 Claude 대화(가운데) · 이 게임의 정보와 명령(오른쪽) · 늘 쓰는 조작(위). 쓰는 규칙은 Documentation~/AI/Modules/Hub.md.
// 대화는 Claude 앱(이나 터미널)이 돌린다. 이 창은 그 대화를 읽어 보이고, 말을 넣는다 — Unity는 Claude를 돌리지 않는다.
//   HubOrigins   세션 찾기 · 읽기 · 누가 켜 두었나
//   HubChat      읽은 것 → 대화 줄
//   HubSay       말 넣기(훅 Tools~/hub-say.sh가 가져간다)
//   HubLine      앱과 바로 이어진 길 — 허락 · 선택지 · 멈추기 · 모델과 노력 · 사용량
//   HubChatView  대화 화면 · 말 쓰는 칸
//   HubFresh     새 대화 — 첫말을 보낼 때 앱이 시작하게 한다
//   HubLink      쓰는 폴더 · 보고 있는 세션 · 앱에서 열기
//   HubQuestions 질문 블럭(Docs/OpenQuestions.md) / HubAskers 물은 대화 찾기
//   HubBoard     지금 — 판의 흐름과 객체의 이름(프로젝트가 적은 것을 정해진 모양으로)
//   HubSheet     상세 창에 무엇을 보이나 / HubSheetWindow 따로 뜨는 상세 창
//   HubFields    값 한 줄 · 속성 나무 · 값 찾기 — 읽고 고치고, 원래 값과 이어진 것으로 간다
//   HubHost      창이 함께 쓰는 것 — 알림 · 접고 펴는 묶음 · 이름과 값의 줄
//   HubScene     게임 화면에서 찍어 객체를 고른다
//   HubValues    모든 값 찾기 · 고치기
//   HubDb        DB 판(값이 채워진 항목과 프리팹)
//   HubPanels    기록 판 · 명령 판(어느 프로젝트에나 있는 것)
//   HubProject   프로젝트가 이어받는 자리(수치 · 객체 · 명령을 적는 곳 — 게임의 GameHub.cs)
//   HubLayout    화면 배치(모니터만 ↔ 전체 창)
//   HubParts     부품 · 답의 글 모양 / Hub.uss 모양
// 폭이 좁으면 오른쪽 판이 숨고 위의 칸(대화 · 지금 · 기록 · 명령)으로 하나씩 본다.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GBible.EditorTools.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace GBible.EditorTools
{
    public sealed class HubWindow : EditorWindow, IHubHost
    {
        public const string Title = "통합 모니터";
        const string Sheet = "Packages/com.momoi.gbible/Editor/Hub/Hub.uss";
        const float Narrow = 860;

        // 코드를 다시 읽어도 남는 것.
        [SerializeField] string _draft = "";
        [SerializeField] List<HubAttachment> _attached = new List<HubAttachment>();
        [SerializeField] HubFresh _fresh = new HubFresh();
        [SerializeField] int _panel;
        [SerializeField] bool _side;       // 좁을 때 오른쪽 판을 보고 있나

        public string Draft { get => _draft; set => _draft = value; }
        public List<HubAttachment> Attached => _attached;
        public HubFresh Fresh => _fresh;

        HubChat _chat;
        HubChatView _view;
        HubPanel[] _panels;
        VisualElement _root, _sideBox, _tabs, _narrowTabs, _live, _speedBox;
        readonly List<VisualElement> _bodies = new List<VisualElement>();
        Label _summary, _title;
        HubTold _told;
        Button _play, _pause, _step, _undo, _errors, _checks, _toApp, _toOther;
        readonly List<(float speed, Button button)> _speeds = new List<(float, Button)>();
        bool _refreshLater;
        string _shot = "";
        long _shotSize = -1;

        public static void Open()
        {
            if (Any == null && HubLayout.Return()) return;   // '모니터만' 배치에서 닫았으면 제자리로
            var window = GetWindow<HubWindow>();
            window.titleContent = new GUIContent(Title);
            window.minSize = new Vector2(420, 420);
            if (!window.docked && window.position.width < 700) window.position = new Rect(120, 90, 1240, 860);
            window.Show();
        }

        // 이름의 칸을 펴서 연다('DB' · '명령' …).
        public static void OpenPanel(string name)
        {
            Open();
            var hub = Any;
            var at = hub?._panels == null ? -1 : Array.FindIndex(hub._panels, p => p.Name == name);
            if (at >= 0) hub.SelectPanel(at, true);
        }

        // 열려 있는 통합 모니터. 없으면 null.
        internal static HubWindow Any => Resources.FindObjectsOfTypeAll<HubWindow>().FirstOrDefault();

        // 글꼴과 모양을 입힌다(상세 창도 쓴다).
        internal static void Dress(VisualElement root)
        {
            EditorFont.Apply(root);
            var sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(Sheet);
            if (sheet != null) root.styleSheets.Add(sheet);
        }

        void OnEnable() { EditorApplication.playModeStateChanged += OnPlayMode; EditorApplication.update += Behind; HubLine.Open(); }
        void OnDisable() { EditorApplication.playModeStateChanged -= OnPlayMode; EditorApplication.update -= Behind; if (Alone) HubLine.Close(false); }
        void OnDestroy() { if (Alone) HubLine.Close(true); }
        bool Alone => !Resources.FindObjectsOfTypeAll<HubWindow>().Any(w => w != this);   // 배치를 바꾸면 새 창이 먼저 열린다

        void OnPlayMode(PlayModeStateChange change)
        {
            // 게임이 켜진 동안 고친 파일은 꺼진 뒤에 읽는다(도중에 읽으면 게임이 끊긴다).
            if (change == PlayModeStateChange.EnteredEditMode && _refreshLater) { _refreshLater = false; AssetDatabase.Refresh(); }
            if (change == PlayModeStateChange.EnteredEditMode || change == PlayModeStateChange.EnteredPlayMode) Tick();
        }

        // 배치를 바꾸면 창이 새로 만들어진다 — 쓰던 글과 붙인 것을 들고 간다.
        [Serializable]
        sealed class Carried
        {
            public string draft;
            public List<HubAttachment> attached;
            public HubFresh fresh;
            public int panel;
        }

        const string CarryKey = "MomoiProject.Hub.Carry";

        public void Carry() => SessionState.SetString(CarryKey, JsonUtility.ToJson(new Carried { draft = _draft, attached = _attached, fresh = _fresh, panel = _panel }));

        void Unpack()
        {
            var text = SessionState.GetString(CarryKey, "");
            if (text.Length == 0) return;
            SessionState.EraseString(CarryKey);
            var carried = JsonUtility.FromJson<Carried>(text);
            _draft = carried.draft;
            _attached = carried.attached;
            _fresh = carried.fresh;
            _panel = carried.panel;
        }

        void CreateGUI()
        {
            Unpack();
            titleContent = new GUIContent(Title);
            _bodies.Clear();
            _speeds.Clear();
            rootVisualElement.Clear();
            _root = HubUi.Box("hub");
            Dress(_root);
            rootVisualElement.Add(_root);

            _root.Add(TopBar());
            _narrowTabs = HubUi.Box("hub-tabs hub-tabs--narrow");
            _root.Add(_narrowTabs);

            _view = new HubChatView(this);
            _view.Insert(0, ChatHead());
            var under = HubUi.Box("hub-column hub-past__under", _past);
            var over = HubUi.Box("hub-past", under);
            under.pickingMode = over.pickingMode = PickingMode.Ignore;
            _view.Add(over);
            _sideBox = HubUi.Box("hub-side");
            _tabs = HubUi.Box("hub-tabs");
            _sideBox.Add(_tabs);
            _panels = new HubPanel[] { new HubQuestionPanel(), new HubNowPanel(), new HubDbPanel(), new HubJournalPanel(), new HubCommandPanel() };
            foreach (var panel in _panels)
            {
                var body = new ScrollView(ScrollViewMode.Vertical);
                body.AddToClassList("hub-side__body");
                body.contentContainer.AddToClassList("hub-side__content");
                panel.Build(body.contentContainer, this);
                var whole = HubUi.Box("hub-side__panel", body, panel.Footer());
                _bodies.Add(whole);
                _sideBox.Add(whole);
            }
            _root.Add(HubUi.Box("hub-main", _view, _sideBox));
            _root.Add(_told = new HubTold());

            _root.RegisterCallback<GeometryChangedEvent>(e => Fit(e.newRect.width));
            _root.RegisterCallback<DragUpdatedEvent>(_ => { if (DragAndDrop.paths.Length > 0 || DragAndDrop.objectReferences.Length > 0) DragAndDrop.visualMode = DragAndDropVisualMode.Copy; });
            _root.RegisterCallback<DragPerformEvent>(_ => Drop());

            BindChat(_fresh.Showing ? "" : HubLink.Session);
            SelectPanel(Mathf.Clamp(_panel, 0, _panels.Length - 1), _side);
            _root.schedule.Execute(HubCommands.Warm);
            _root.schedule.Execute(Pull).Every(60);
            _root.schedule.Execute(Tick).Every(250);
            Tick();
        }

        // ── 위 줄: 늘 쓰는 조작 ───────────────────────────────

        VisualElement TopBar()
        {
            _play = HubUi.Icon("PlayButton", () => { if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode(); else EditorApplication.EnterPlaymode(); }, "게임 켜기 · 끄기");
            _play.name = "hub-play";
            _pause = HubUi.Icon("PauseButton", () => GameTime.TogglePause("개발 도구"), "게임 시간 멈추기 · 다시 가기");
            _step = HubUi.Icon("StepButton", () => GameTime.StepFrame(), "한 프레임만(멈춰 있을 때)");
            _speedBox = HubUi.Box("hub-speeds");
            foreach (var speed in new[] { 0.5f, 1f, 2f, 4f })
            {
                var button = HubUi.Button(speed + "×", () => { GameTime.SetSpeed(speed); Tick(); }, "hub-speed", $"게임 시간을 {speed}배로");
                _speeds.Add((speed, button));
                _speedBox.Add(button);
            }
            _undo = HubUi.Button("되돌리기", () =>
            {
                var session = GBibleRuntime.Session;
                if (session != null) Tell(session.Undo() ? "한 번 되돌렸습니다." : "되돌릴 것이 없습니다.");
            }, "hub-button--quiet", "마지막 행동 앞으로 되돌립니다.");
            _live = HubUi.Box("hub-dot");
            _summary = HubUi.Text("", "hub-one");
            _errors = HubUi.Button("", AttachErrors, "hub-errors", "Unity 오류를 말에 붙입니다.");
            _errors.name = "hub-errors";
            _checks = HubUi.Button("", () => HubChecks.Open(_checks), "hub-errors", "DB 항목의 오류를 하나씩 봅니다. 거기서 대화에 붙일 수 있습니다.");
            _checks.name = "hub-checks";
            var layout = HubUi.Button("", HubLayout.Toggle, "hub-icon",
                HubLayout.Focus ? "하이어라키 · 인스펙터 등 쓰던 Unity 창을 다시 엽니다." : "Scene · Game과 통합 모니터만 남기고 나머지 창을 숨깁니다.");
            layout.name = "hub-layout";
            // 누르면 될 모양을 작게 그린다: 창이 여럿(셋으로 나눔)이거나 둘만(반으로 나눔).
            layout.Add(HubLayout.Focus
                ? HubUi.Box("hub-panes", HubUi.Box("hub-panes__edge"), HubUi.Box("hub-panes__middle", HubUi.Box("hub-panes__upper")))
                : HubUi.Box("hub-panes", HubUi.Box("hub-panes__half")));
            return HubUi.Box("hub-top", HubUi.Box("hub-play", _play, _pause, _step), _speedBox, _undo, HubUi.Box("hub-summary", _live, _summary), _checks, _errors, layout);
        }

        VisualElement ChatHead()
        {
            _title = HubUi.Text("", "hub-dim hub-grow hub-one");
            var fresh = HubUi.Button("새 대화", NewChat, "hub-button--quiet", "빈 대화를 엽니다. 첫말을 보내면 이 프로젝트의 새 대화가 시작됩니다.");
            // Unity의 기본 메뉴(GenericMenu)를 쓰지 않는다: 맥에서는 메뉴가 열려 있는 동안 Unity 전체가 멈춰 게임도 허락 카드도 선다.
            _past = HubUi.Box("hub-palette hub-past__list");
            _past.Show(false);
            var past = HubUi.Button("지난 대화 ▾", () => { _past.Show(_past.style.display == DisplayStyle.None); _pastSeen = ""; DrawPast(); }, "hub-button--quiet");
            _root.RegisterCallback<PointerDownEvent>(e => { if (e.target is VisualElement t && !_past.Contains(t) && t != past && !past.Contains(t)) _past.Show(false); }, TrickleDown.TrickleDown);
            _toApp = HubUi.Button("앱에서 열기", OpenInApp, "hub-button--quiet", "이 대화를 Claude 앱에서 엽니다. 같은 세션이라 여기서 한 말이 그대로 있습니다.");
            _toOther = HubUi.Button("방금 켠 대화 보기", () => Open(_other), "hub-button--quiet hub-other", "앱이나 터미널에서 이 프로젝트의 다른 대화를 켰습니다.");
            _toOther.Show(false);
            return HubUi.Box("hub-column hub-chat__head", _title, _toOther, _toApp, past, fresh);
        }

        VisualElement _past;
        string _pastSeen = "";

        // 펴 둔 동안에는 1초마다 다시 본다(켜짐 · 마지막으로 쓴 때).
        void DrawPast()
        {
            if (_past == null || _past.style.display == DisplayStyle.None) return;
            var on = HubHolders.All().Select(h => h.Session).ToHashSet();
            var all = HubOrigins.List().Select(s => (s.id, s.title, note: $"{(on.Contains(s.id) ? "켜짐 · " : "")}{s.place} · {HubChatView.Ago(s.At)}")).ToList();
            var seen = _chat.Session + string.Join("|", all);
            if (seen == _pastSeen) return;
            _pastSeen = seen;
            _past.Clear();
            foreach (var (id, title, note) in all)
            {
                var row = HubUi.Button("", () => { _past.Show(false); Open(id); }, "hub-row" + (id == _chat.Session ? " hub-row--on" : ""));
                row.name = "hub-past-row";
                row.Add(HubUi.Text(title, "hub-grow hub-one"));
                row.Add(HubUi.Text(note, "hub-dim"));
                _past.Add(row);
            }
            if (all.Count == 0) _past.Add(HubUi.Text("아직 없습니다", "hub-dim hub-picker__note"));
        }

        // ── 대화 바꾸기 ───────────────────────────────────────

        void NewChat()
        {
            _fresh.Show(_chat.Session);
            if (!_fresh.Showing) { Tell("앞서 보낸 새 대화를 시작하고 있습니다."); return; }
            BindChat("");
            Look(true);
            _view.Refresh();
            _view.FocusInput();
        }

        // 새 대화의 첫말(쓰는 칸의 글과 붙인 것)을 보낸다.
        public void Begin()
        {
            _fresh.Begin(_draft, _attached, HubHolders.All());
            _view.Refresh();
        }

        readonly Dictionary<string, double> _on = new Dictionary<string, double>();   // 켜져 있는 대화와 그것을 마지막으로 본 때

        public string Session => _chat?.Session ?? "";
        // 표를 막 쓰는 중이라 한 번 못 읽은 것은 꺼진 것으로 치지 않는다.
        public bool IsOn(string session) => _on.TryGetValue(session, out var seen) && EditorApplication.timeSinceStartup - seen < 3;

        void BindChat(string session)
        {
            _chat = new HubChat(session, true);
            _chat.Finished += () =>
            {
                if (EditorApplication.isPlaying) _refreshLater = true;
                else AssetDatabase.Refresh();
            };
            _title.text = _fresh.Showing ? "새 대화" : HubOrigins.TitleOf(session);
            _toApp.Show(session.Length > 0);
            _nextLook = 0;
            _view.Bind(_chat);
        }

        // 이 프로젝트의 세션 하나를 연다.
        public void Open(string session)
        {
            _fresh.Leave();
            if (session != _chat.Session)
            {
                HubLink.Session = session;
                BindChat(session);
                Look(true);
            }
            SelectPanel(_panel, false);
            _view.FocusInput();
        }

        // ── 대화를 이어 보이기 ────────────────────────────────

        double _nextLook;
        string _other = "";              // 이 대화보다 나중에 켠 이 프로젝트의 다른 대화

        // 1초마다: 앱 · 터미널에서 오간 것을 이어 보이고, 누가 켜 두었는지 · 보낸 말이 들어갔는지 본다.
        void Look(bool now = false)
        {
            if (!now && EditorApplication.timeSinceStartup < _nextLook) return;
            _nextLook = EditorApplication.timeSinceStartup + (_chat.Working || _chat.Holding ? 0.5 : 1);
            var session = _chat.Session;
            try
            {
                if (!_chat.Follow(_back)) { BindChat(session); _nextLook = EditorApplication.timeSinceStartup + 1; }
                _back = false;
                if (_chat.Watch()) _view.Sync();
            }
            catch (IOException) { }   // 다음에 다시 읽는다
            var all = HubHolders.All();
            foreach (var host in all) _on[host.Session] = EditorApplication.timeSinceStartup;
            var mine = all.Where(h => h.Session == session).ToList();
            if (_chat.See(mine, HubSay.Listening(session)))
            {
                _view.Sync();
                if (_title.text.Length == 0) _title.text = HubOrigins.TitleOf(session);   // 새 대화의 제목은 첫 답 뒤에 생긴다
            }
            if (_chat.Ask(HubLine.Asked(session))) _view.Sync();
            var since = mine.Count == 0 ? DateTime.MinValue : mine.Max(h => h.Since);
            _other = all.Where(h => h.Session != session && h.Since > since && File.Exists(HubOrigins.FileOf(h.Session))).OrderByDescending(h => h.Since).FirstOrDefault()?.Session ?? "";
            _toOther.Show(_other.Length > 0 && !_fresh.Showing);
            DrawPast();
            var begun = _fresh.Look(all, out var told);
            if (told.Length > 0) Tell(told, true);
            if (begun.Length > 0)
            {
                var follow = _fresh.Showing;
                _view.Emptied(_fresh.Given);
                _attached.RemoveAll(_fresh.Took);
                _fresh.Settle();
                _view.Refresh();
                if (follow) { Open(begun); return; }
            }
            if (_other.Length > 0 && session.Length == 0 && !_fresh.Showing) Open(_other);   // 볼 것이 없었으면 첫 대화를 켤 때 바로 보인다
        }

        // ── 보일 때만 일하기 ──────────────────────────────────

        bool _hidden;                    // 다른 탭 뒤에 있거나 Unity가 가려졌다
        bool _back;                      // 다시 보이게 됐다 — 밀린 것을 읽을 차례
        double _nextBehind;
        public bool Hidden => _hidden;

        // 화면에 보이나. 가려지면 읽기와 그리기를 미루고, 다시 보이면 밀린 것을 한 번에 읽는다.
        bool OnScreen()
        {
            var shown = _root?.panel != null && HubScreen.Visible();
            if (shown != _hidden) return shown;
            _hidden = !shown;
            if (!shown || _chat == null) return shown;
            _back = true;
            Look(true);
            _chat.Pull();
            _view.Sync();
            return true;
        }

        // 늘 1초에 한 번: 앱과 이어진 길을 살핀다. 보이지 않는 동안에는 넣은 말이 있을 때만, 들어갔는지 본다(가져간 앱이 꺼졌으면 다시 넣는다).
        void Behind()
        {
            if (_chat == null || EditorApplication.timeSinceStartup < _nextBehind) return;
            _nextBehind = EditorApplication.timeSinceStartup + 1;
            HubLine.Open();
            foreach (var told in HubLine.Look(HubHolders.All())) Tell(told, true);
            if (!_chat.Holding || OnScreen()) return;
            try { _chat.Watch(); }
            catch (IOException) { }
        }

        public void OpenInApp()
        {
            try { Tell(HubLink.OpenInApp(_chat.Session) ? "Claude 앱에서 엽니다." : "이 대화를 앱에서 열지 못했습니다. Claude 앱의 목록에서 직접 열어 주세요."); }
            catch (Exception e) when (e is IOException || e is System.ComponentModel.Win32Exception) { Tell(e.Message, true); }
        }

        // ── 붙이기 ────────────────────────────────────────────

        public void Attach(HubAttachment attachment)
        {
            if (!_attached.Any(attachment.Same)) _attached.Add(attachment);
            SelectPanel(_panel, false);
            _view.Refresh();
            _view.FocusInput();
        }

        void AttachErrors()
        {
            var errors = HubConsole.Latest(5);
            if (errors.Count == 0) { Tell("붙일 오류가 없습니다."); return; }
            Attach(new HubAttachment { title = $"오류 {errors.Count}개", text = string.Join("\n\n", errors) });
        }

        public void AttachScreen()
        {
            var folder = Path.Combine(HubLink.Root, "shots");
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, DateTime.Now.ToString("MMdd-HHmmss") + ".png");
            if (EditorApplication.isPlaying)
            {
                ScreenCapture.CaptureScreenshot(path);   // 이 화면이 다 그려진 뒤에 파일이 생긴다
                _shot = path;
                _shotSize = -1;
                return;
            }
            var scene = SceneView.lastActiveSceneView;
            if (scene == null) { Tell("찍을 화면이 없습니다. 씬 화면을 열거나 게임을 켜 주세요."); return; }
            EditorWindowShots.Capture(scene, path);
            if (File.Exists(path)) Attach(new HubAttachment { title = "씬 화면", image = path });
        }

        void Drop()
        {
            DragAndDrop.AcceptDrag();
            foreach (var path in DragAndDrop.paths) AttachFile(path);
            // Unity 안에서 끌어 온 것: 에셋은 경로로, 씬의 오브젝트는 자리와 컴포넌트로.
            if (DragAndDrop.paths.Length == 0)
                foreach (var o in DragAndDrop.objectReferences.OfType<GameObject>())
                    Attach(new HubAttachment { title = o.name, text = "Unity 씬의 오브젝트: " + PathOf(o) });
        }

        public void PickFile()
        {
            var path = EditorUtility.OpenFilePanel("대화에 붙일 파일", "", "");
            if (!string.IsNullOrEmpty(path)) AttachFile(path);
        }

        void AttachFile(string path)
        {
            var full = Path.GetFullPath(path);
            var image = HubSay.IsPicture(full);
            Attach(new HubAttachment { title = Path.GetFileName(full), text = image ? "" : HubSay.FileMark + HubChat.Relative(full), image = image ? full : "" });
        }

        static string PathOf(GameObject o)
        {
            var name = o.name;
            for (var t = o.transform.parent; t != null; t = t.parent) name = t.name + "/" + name;
            return $"{name} (씬 {o.scene.name}, 컴포넌트 {string.Join(", ", o.GetComponents<Component>().Where(c => c != null).Select(c => c.GetType().Name))})";
        }

        // 그 id의 객체를 상세 창에 띄운다(게임 화면에서 찍음 · Scene 창에서 고름). 보고 있던 창은 그대로 쥐고 있게 한다.
        public void Select(string id)
        {
            var at = HubValues.PathById(HubSession.View, id);
            if (at == null) { Tell("그 객체는 지금 판에 없습니다.", true); return; }
            var was = focusedWindow;
            OpenSheet(at, null);
            if (was != null) was.Focus();
            HubScene.Flash(id);
        }

        public void OpenSheet(string key, VisualElement from) => HubSheetWindow.Open(this, key, from, true);

        // 그 칸을 보고 있나.
        public bool Shows(HubPanel panel) => _panels[_panel] == panel && _sideBox.resolvedStyle.display != DisplayStyle.None;

        // 질문 블럭에 답함: 답은 이미 문서에 적혔다. 물은 대화(지금 보는 대화)의 AI에게도 바로 알린다.
        public void Answered(string answers, int count)
        {
            if (_view.Say($"{HubQuestions.FilePath}의 질문에 답했습니다. 결정 기록에 옮기고 이어서 진행해 주세요.\n{answers}")) Tell($"답 {count}개를 적고 AI에게 보냈습니다.");
        }

        // ── 명령 ──────────────────────────────────────────────

        // 잃는 것이 있는 명령은 어디서 눌러도(판 · "/") 4초 안에 한 번 더 눌러야 한다. 실행했으면 true.
        public bool Run(HubCommand command)
        {
            // 고를 것이 있는 명령은 '명령' 칸에서 펼친다("/"로 불렀을 때).
            if (command.Run == null)
            {
                var at = Array.FindIndex(_panels, p => p is HubCommandPanel);
                SelectPanel(at, true);
                ((HubCommandPanel)_panels[at]).Open(command);
                return true;
            }
            return _told.Run(command);
        }

        // 창을 모르는 부품(답의 링크 등)이 알릴 때.
        public static void TellAll(string text, bool bad = false)
        {
            foreach (var window in Resources.FindObjectsOfTypeAll<HubWindow>()) window.Tell(text, bad);
        }

        public void Tell(string text, bool bad = false) => _told.Tell(text, bad);

        // ── 칸 ────────────────────────────────────────────────

        void SelectPanel(int panel, bool side)
        {
            _panel = panel;
            _side = side;
            _tabs.Clear();
            _narrowTabs.Clear();
            _narrowTabs.Add(Tab("대화", !_side, () => SelectPanel(_panel, false)));
            for (int i = 0; i < _panels.Length; i++)
            {
                var at = i;
                _tabs.Add(Tab(_panels[i], i == _panel, () => SelectPanel(at, _side)));
                _narrowTabs.Add(Tab(_panels[i], _side && i == _panel, () => SelectPanel(at, true)));
                _bodies[i].Show(i == _panel);
            }
            _panels[_panel].Tick();
            Badges();
            Fit(_root.layout.width);
        }

        static Button Tab(HubPanel panel, bool on, Action click)
        {
            var tab = Tab(panel.Name, on, click);
            var badge = HubUi.Text("", "hub-badge");
            badge.userData = panel;
            tab.Add(badge);
            return tab;
        }

        // 답을 기다리는 것의 수. 바뀔 때만 고친다.
        void Badges() => _root.Query<Label>(className: "hub-badge").ForEach(badge =>
        {
            var count = ((HubPanel)badge.userData).Badge;
            badge.Show(count > 0);
            badge.text = count.ToString();
        });

        static Button Tab(string name, bool on, Action click)
        {
            var tab = HubUi.Button("", click, "hub-tab" + (on ? " hub-tab--on" : ""));
            tab.Add(HubUi.Text(name));
            tab.name = "hub-tab-" + name;
            return tab;
        }

        void Fit(float width)
        {
            if (float.IsNaN(width) || width <= 0) return;
            var narrow = width < Narrow;
            _root.EnableInClassList("hub--narrow", narrow);
            _root.EnableInClassList("hub--tight", width < 620);
            _narrowTabs.Show(narrow);
            _tabs.Show(!narrow);
            var away = _view.style.display == DisplayStyle.None;
            _view.Show(!narrow || !_side);
            if (away && !(narrow && _side)) _view.Return();
            _sideBox.Show(!narrow || _side);
        }

        // ── 되풀이 ────────────────────────────────────────────

        static void Count(Button button, string name, int count)
        {
            button.Show(count > 0);
            button.text = name + (count > 99 ? "99+" : count.ToString());
        }

        int _rest;

        void Pull()
        {
            if (_chat == null || !_chat.Working && !_chat.Reading && !_view.Late && ++_rest % 4 != 0 || !OnScreen()) return;   // 쉴 때는 느긋하게
            if (_chat.Pull() | _chat.Live(HubLine.Of(_chat.Session)) | _view.Late) _view.Sync();
            else _view.Tick();
            if (_shot.Length > 0 && File.Exists(_shot))
            {
                // 다 쓰였을 때(크기가 그대로일 때) 붙인다.
                var size = new FileInfo(_shot).Length;
                if (size > 0 && size == _shotSize) { var path = _shot; _shot = ""; Attach(new HubAttachment { title = "게임 화면", image = path }); }
                _shotSize = size;
            }
        }

        void Tick()
        {
            if (_view == null || !OnScreen()) return;
            HubProject.Current.Tick();

            var playing = EditorApplication.isPlaying;
            var session = playing ? GBibleRuntime.Session : null;
            _play.EnableInClassList("hub-icon--on", playing);
            _pause.EnableInClassList("hub-icon--on", playing && GameTime.IsPaused);
            // 게임이 꺼져 있으면 쓸 수 없는 것은 보이지 않는다.
            foreach (var element in new VisualElement[] { _pause, _step, _speedBox, _undo }) element.EnableInClassList("hub-gone", !playing);
            _step.SetEnabled(playing && GameTime.IsPaused);
            _undo.SetEnabled(session != null && session.UndoCount > 0);
            foreach (var (speed, button) in _speeds)
            {
                button.EnableInClassList("hub-speed--on", playing && Mathf.Approximately(GameTime.Speed, speed));
            }
            _live.EnableInClassList("hub-dot--live", session != null && !GameTime.IsPaused);
            _summary.text = EditorApplication.isCompiling ? "코드를 읽는 중" : session == null ? "게임 꺼짐" : HubProject.Current.Summary(session) + (GameTime.IsPaused ? " · 멈춤" : "");

            Count(_errors, "오류 ", HubConsole.Errors());
            Count(_checks, "DB 오류 ", HubChecks.Errors);

            Look();
            foreach (var panel in _panels) panel.Watch();
            _panels[_panel].Tick();
            Badges();
            _told.Tick();
        }
    }
}
