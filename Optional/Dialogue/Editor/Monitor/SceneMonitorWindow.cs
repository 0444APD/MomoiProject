// 씬 모니터 — 화면 둘. 통합 모니터 › 명령의 '씬 모니터 열기'로 연다.
// ① 플로우 화면(처음 · 플레이 전에도 — SceneMonitorWindow.Flow.cs): 스토리 지도 — 고른 길 한 줄 + 갈림길 · 그룹 · 창 나누기 · 확대 축소, 그 아래에 고른 것의 인스펙터. 머리 줄의 '○○ 모니터링 →' 하나로 들어간다(지금 노드만 모니터링한다).
// ② 모니터링 화면('전투 모니터링' 등): 지금 플레이 중인 씬 하나를 보고 바로 조작한다. '← 플로우'로 나간다.
//    왼쪽: 판 — 패널 · 제목 없이 줄 맞춘 카드(전투 = 적 / 아군 / 핸드 · 그 아래 덱 · 버려진 덱 · 소멸 덱 카드 · 드로우 · 생성 · 버리기 · 소멸 버튼 / 값(종류끼리 묶어 한 줄에 하나) / 행동(종류마다 한 줄)). 더미는 단추를 누르면 팝업에 뜬다.
//    오른쪽: 인스펙터(고른 카드의 원본과 지금 값 · 값 고치기 · 그 요소에 거는 버튼) + 접는 서랍(흐름 · 이벤트 쏘기 · 방금 일어난 일).
// 입력 칸은 모두 제목 + 입력 칸 템플릿(TitledField.cs)을 쓴다.
// 씬이 바뀌면 판이 저절로 바뀐다. 모양은 GBible의 DB · 모니터 창과 같은 부품(Gs)을 쓴다.
// 보이는 내용과 조작은 SceneMonitorModel.cs · SceneMonitorFlow.cs가 만든다(씬 종류를 더할 때 이 창은 고치지 않는다).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GBible;
using GBible.EditorTools;
using GBible.EditorTools.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace GBible.Dialogue
{
    public sealed partial class SceneMonitorWindow : EditorWindow
    {
        const string NoSession = "<none>";
        const float SideWidth = 400;

        // 쪽을 다시 만들어도 남는 입력(양 · 대상).
        readonly MonitorOptions _options = new MonitorOptions();
        // 이벤트 쏘기: 고른 이벤트와 채운 값(형식 이름 → 필드 → 글자).
        [SerializeField] string _eventType = "";
        readonly Dictionary<string, Dictionary<string, string>> _eventValues = new Dictionary<string, Dictionary<string, string>>();
        int _eventCount = 1;

        // 거짓 = 플로우 화면, 참 = 모니터링 화면. 플레이를 멈추면 플로우로 돌아간다.
        bool _monitoring;
        GsButton _back;
        GsButton _enter;

        VisualElement _root;
        VisualElement _flow;
        VisualElement _overlay;
        ScrollView _tables;
        ScrollView _side;
        // 플로우 화면의 인스펙터(그래프 아래 — 그래프는 좌우로 뻗는다).
        ScrollView _bottom;
        VisualElement _dot;
        Label _title;
        Label _status;
        Label _message;
        string _signature;
        MonitorPage _page;
        // 고른 카드(표 이름 · 줄의 첫 칸)와 접어 둔 서랍.
        string _selectedTable = "";
        string _selectedLine = "";
        readonly HashSet<string> _folded = new HashSet<string> { EventTitle, LogTitle };
        // 열어 둔 더미(표 이름 · 더미 이름) · 플레이 전에 보일 지도. 플로우 화면의 상태(창 · 탭 · 고른 것)는 SceneMonitorWindow.Flow.cs.
        string _pileTable = "";
        string _pileName = "";
        // 열어 둔 고르는 팝업(그 표의 그 버튼 — 드로우 · 생성 · 버리기 · 소멸).
        string _pickTable = "";
        string _pickLabel = "";
        StoryMapAsset _designMap;
        double _designSearchAt;

        const string FlowTitle = "흐름";
        const string EventTitle = "이벤트 쏘기";
        const string LogTitle = "방금 일어난 일";

        [InitializeOnLoadMethod]
        static void AddCommand() => HubCommands.More.Add(() => new[]
        {
            new HubCommand { Group = "제작 도구", Name = "씬 모니터 열기", Note = "스토리 지도와 장면의 연출을 짭니다.", WhenOff = true, Run = Open },
        });

        [EditorTask("씬 모니터")]
        public static void Open()
        {
            var window = GsWindows.Get<SceneMonitorWindow>();
            window.titleContent = new GUIContent("씬 모니터");
            window.minSize = new Vector2(1100, 560);
        }

        void OnEnable()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.update += TweenTick;
            Undo.undoRedoPerformed += OnUndoRedo;
        }

        // 되돌리기 · 다시 하기: 지도 · 장면 에셋이 바뀌었을 수 있다.
        void OnUndoRedo()
        {
            _signature = null;
            Refresh(true);
        }

        void OnDisable()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.update -= TweenTick;
            Undo.undoRedoPerformed -= OnUndoRedo;
            SaveFlowView();
        }

        void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredEditMode) _monitoring = false;
            if (change == PlayModeStateChange.EnteredPlayMode || change == PlayModeStateChange.EnteredEditMode)
                rootVisualElement.schedule.Execute(Build).StartingIn(50);
        }

        void CreateGUI() => Build();

        void Build()
        {
            var host = rootVisualElement;
            host.Clear();
            _signature = null;

            _root = Gs.Col();
            Gs.Apply(_root);   // 글꼴(Pretendard)도 입힌다
            _root.style.flexGrow = 1;
            _root.style.paddingLeft = 24;
            _root.style.paddingRight = 24;
            _root.style.paddingTop = 20;
            host.Add(_root);
            HookFlow();

            var header = Gs.Row();
            header.style.marginBottom = 14;
            _back = new GsButton("← 플로우", () => ShowView(false), GsButtonKind.Ghost);
            _back.tooltip = "플로우 화면으로 나갑니다.";
            _back.style.marginRight = 12;
            header.Add(_back);
            _dot = new VisualElement();
            _dot.style.width = 10;
            _dot.style.height = 10;
            _dot.style.borderTopLeftRadius = _dot.style.borderTopRightRadius = _dot.style.borderBottomLeftRadius = _dot.style.borderBottomRightRadius = 5;
            _dot.style.marginRight = 12;
            header.Add(_dot);
            var titles = Gs.Col();
            _title = Gs.Label("", "gs-display");
            _status = Gs.Label("", "gs-caption");
            _status.style.marginTop = 4;
            titles.Add(_title);
            titles.Add(_status);
            header.Add(titles);
            header.Add(Gs.Spacer());
            header.Add(Legend());
            header.Add(Gs.HSpace(16));
            _enter = new GsButton("모니터링 →", () => ShowView(true), GsButtonKind.Primary);
            header.Add(_enter);
            header.Add(Gs.HSpace(16));
            var monitor = new GsButton("통합 모니터", HubWindow.Open);
            monitor.tooltip = "통합 모니터를 엽니다(판의 값 · 기록 · 명령).";
            header.Add(monitor);
            header.Add(Gs.HSpace(8));
            var database = new GsButton("DB", () => HubWindow.OpenPanel("DB"));
            database.tooltip = "통합 모니터의 DB 칸을 엽니다.";
            header.Add(database);
            _root.Add(header);

            // 조작 결과 한 줄(안 된 까닭).
            _message = Gs.Label("", "gs-caption");
            _message.style.color = Gs.Accent;
            _message.style.marginBottom = 8;
            _message.style.display = DisplayStyle.None;
            _root.Add(_message);

            var body = Gs.Row("gs-grow");
            body.style.alignItems = Align.Stretch;
            body.style.minHeight = 0;
            _root.Add(body);

            var left = Gs.Col("gs-grow");
            left.style.minWidth = 0;
            body.Add(left);
            // 플로우 화면의 그래프(모니터링 화면에서는 감춘다).
            _flow = Gs.Col("gs-grow");
            _flow.style.minHeight = 0;
            left.Add(_flow);
            _bottom = new ScrollView(ScrollViewMode.Vertical);
            _bottom.style.flexShrink = 0;
            _bottom.style.maxHeight = 320;
            _bottom.style.marginTop = 10;
            left.Add(_bottom);
            _tables = new ScrollView(ScrollViewMode.Vertical);
            _tables.AddToClassList("gs-grow");
            left.Add(_tables);
            // 더미 팝업이 뜨는 겹(판 위). 바깥을 누르면 닫힌다.
            _overlay = new VisualElement();
            _overlay.style.position = Position.Absolute;
            _overlay.style.left = _overlay.style.right = _overlay.style.top = _overlay.style.bottom = 0;
            _overlay.style.backgroundColor = new Color(0, 0, 0, 0.45f);
            _overlay.style.paddingLeft = _overlay.style.paddingRight = 28;
            _overlay.style.paddingTop = 48;
            _overlay.style.display = DisplayStyle.None;
            _overlay.RegisterCallback<ClickEvent>(_ => ClosePile());
            left.Add(_overlay);

            _side = new ScrollView(ScrollViewMode.Vertical);
            _side.style.width = SideWidth;
            _side.style.flexShrink = 0;
            _side.style.marginLeft = 16;
            body.Add(_side);

            Refresh(true);
            _root.schedule.Execute(() => Refresh(false)).Every(250);
        }

        // 글자 색이 뜻하는 것.
        static VisualElement Legend()
        {
            var legend = Gs.Row();
            var origin = Gs.Label("원본", "gs-caption");
            origin.style.color = Gs.WithAlpha(Gs.Text, 0.62f);
            var live = Gs.Label("지금", "gs-caption");
            live.style.color = Gs.Text;
            live.style.marginLeft = 14;
            var changed = Gs.Label("달라짐", "gs-caption");
            changed.style.color = Gs.Accent;
            changed.style.marginLeft = 14;
            legend.Add(origin);
            legend.Add(live);
            legend.Add(changed);
            return legend;
        }

        static GameSession Session => Application.isPlaying ? GBibleRuntime.Session : null;

        void Refresh(bool force)
        {
            if (_root == null) return;
            // 값을 적는 중에는 다시 그리지 않는다(적던 칸이 사라진다).
            if (!force && _root.focusController?.focusedElement is VisualElement focused && (focused is TextField || focused.GetFirstAncestorOfType<TextField>() != null)) return;

            var session = Session;
            MonitorPage page = null;
            string error = null;
            try
            {
                if (session != null) page = SceneMonitor.Current(session, StoryHost.Current, _options);
                else if (!EditorApplication.isPlaying) page = SceneMonitor.Design(DesignMap());
            }
            catch (Exception exception) { error = exception.Message; }

            if (page == null)
            {
                var state = NoSession + error;
                if (!force && _signature == state) return;
                _signature = state;
                _page = null;
                ShowIdle(error);
                return;
            }

            var signature = page.Signature();
            if (!force && signature == _signature) return;
            _signature = signature;
            _page = page;
            Draw(page);
        }

        // 플레이 전에 보일 지도: 프로젝트의 스토리 지도 에셋 가운데 첫째(이름순). 없으면 가끔 다시 찾는다.
        StoryMapAsset DesignMap()
        {
            if (_designMap != null || EditorApplication.timeSinceStartup < _designSearchAt) return _designMap;
            _designSearchAt = EditorApplication.timeSinceStartup + 3;
            _designMap = AssetDatabase.FindAssets("t:" + nameof(StoryMapAsset)).Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path, StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<StoryMapAsset>).FirstOrDefault(asset => asset != null);
            return _designMap;
        }

        void ShowIdle(string error)
        {
            _flow.Clear();
            _flow.style.display = DisplayStyle.None;
            _bottom.Clear();
            _bottom.style.display = DisplayStyle.None;
            _side.style.display = DisplayStyle.Flex;
            _tables.style.display = DisplayStyle.Flex;
            _back.style.display = DisplayStyle.None;
            _enter.style.display = DisplayStyle.None;
            _overlay.Clear();
            _overlay.style.display = DisplayStyle.None;
            _dot.style.backgroundColor = new Color(1, 1, 1, 0.2f);
            _title.text = "씬 모니터";
            _status.text = error != null ? "읽는 중에 오류가 났습니다" : "세션 없음";
            _tables.Clear();
            _side.Clear();
            if (error != null)
            {
                _tables.Add(new GsNotice(error, GsNoticeKind.Error));
                return;
            }
            var empty = Gs.Box("gs-empty");
            empty.Add(Gs.Label(EditorApplication.isPlaying ? "세션이 없습니다" : "스토리 지도가 없습니다", "gs-title"));
            empty.Add(Gs.Space(8));
            empty.Add(Gs.Label(EditorApplication.isPlaying
                ? "GBibleRuntime이 시작되지 않았습니다."
                : "스토리 지도를 만들면 플로우가 뜨고, 플레이를 시작하면 모니터링으로 들어갈 수 있습니다.", "gs-caption"));
            _tables.Add(empty);
        }

        void Draw(MonitorPage page)
        {
            var design = page.key == SceneMonitor.DesignKey;
            var monitoring = _monitoring && !design;
            var now = page.map?.nodes.FirstOrDefault(n => n.current);
            _dot.style.backgroundColor = page.active ? Gs.Success : new Color(1, 1, 1, 0.2f);
            _title.text = monitoring ? MonitoringTitle(page) : "플로우";
            _status.text = monitoring ? page.status + (page.note.Length > 0 ? " · " + page.note : "")
                : design || page.map == null ? page.status : $"지도 {page.map.id}" + (now != null ? $" · 지금 {now.kind} · {now.name}" : "");
            _back.style.display = monitoring ? DisplayStyle.Flex : DisplayStyle.None;
            _enter.style.display = monitoring ? DisplayStyle.None : DisplayStyle.Flex;
            _enter.Text = design ? "모니터링 →" : MonitoringTitle(page) + " →";
            _enter.SetEnabled(!design);
            _enter.tooltip = design ? "플레이를 시작하면 지금 씬의 모니터링으로 들어갈 수 있습니다." : "지금 씬을 보고 조작하는 화면으로 들어갑니다.";

            var table = page.Table(_selectedTable);
            var line = table?.Find(_selectedLine);
            if (line == null) table = null;
            // 플로우 화면에서 고른 노드가 없으면 지금 노드를 보인다.
            if (!monitoring && line == null && now != null)
            {
                table = page.Table(SceneMonitor.FlowTable);
                line = table?.Find(now.key);
                if (line == null) table = null;
            }

            _flow.style.display = monitoring ? DisplayStyle.None : DisplayStyle.Flex;
            _tables.style.display = monitoring ? DisplayStyle.Flex : DisplayStyle.None;
            _bottom.style.display = monitoring ? DisplayStyle.None : DisplayStyle.Flex;
            _side.style.display = monitoring ? DisplayStyle.Flex : DisplayStyle.None;
            _flow.Clear();
            _bottom.Clear();
            _tables.Clear();
            _overlay.Clear();
            _overlay.style.display = DisplayStyle.None;
            var sideOffset = _side.scrollOffset;
            _side.Clear();

            if (!monitoring)
            {
                // 모니터링으로 들어가는 버튼은 머리 줄의 하나뿐이다(지금 노드만 모니터링한다).
                DrawFlow(page);
            }
            else
            {
                var offset = _tables.scrollOffset;
                _tables.Add(Render(page, Press, Commit, Select, line, _pileTable.Length > 0 ? _pileName : "", TogglePile, OpenPick));
                _tables.Add(Gs.Space(24));
                _tables.scrollOffset = offset;

                // 팝업(이 쪽에 있을 때만): 고르는 팝업(드로우 · 생성 · 버리기 · 소멸)이 먼저, 아니면 열어 둔 더미.
                var picks = page.Table(_pickTable);
                var picking = picks != null && !picks.hidden ? picks.FindPick(_pickLabel) : null;
                if (picking != null && !picking.enabled) picking = null;
                if (picking == null) _pickTable = _pickLabel = "";
                var piles = page.Table(_pileTable);
                var open = piles != null && !piles.hidden && (piles.pilesBefore.Contains(_pileName) || piles.pilesAfter.Contains(_pileName));
                _overlay.style.display = open || picking != null ? DisplayStyle.Flex : DisplayStyle.None;
                if (picking != null) _overlay.Add(RenderPick(picks, picking, option => Report(SceneMonitor.Pick(StoryHost.Current, picking, option)), ClosePile));
                else if (open) _overlay.Add(RenderPile(piles, _pileName, Press, Select, line, ClosePile));

                _side.Add(RenderInspector(page, table, line, Press, Commit));
                _side.Add(RenderFlow(page, Press, () => Report(SceneMonitor.Undo(Session, StoryHost.Current)), _folded.Contains(FlowTitle), () => Fold(FlowTitle)));
                _side.Add(EventPanel());
                _side.Add(RenderLog(page, _folded.Contains(LogTitle), () => Fold(LogTitle)));
            }
            _side.Add(Gs.Space(24));
            // 패널이 눌려 줄지 않게(줄면 내용이 넘쳐 아래 패널까지 스크롤이 닿지 않는다).
            foreach (var child in _side.Children()) child.style.flexShrink = 0;
            foreach (var child in _tables.Children()) child.style.flexShrink = 0;
            _side.scrollOffset = sideOffset;
        }

        // 모니터링 화면의 이름: '전투 모니터링' · '이야기 모니터링' · '선택지 모니터링'.
        public static string MonitoringTitle(MonitorPage page) => page.title + " 모니터링";

        // 화면을 바꾼다(참 = 모니터링, 거짓 = 플로우). 고른 것 · 열어 둔 더미는 비운다.
        public void ShowView(bool monitoring)
        {
            _monitoring = monitoring;
            _selectedTable = "";
            _selectedLine = "";
            _pileTable = "";
            _pileName = "";
            _pickTable = _pickLabel = "";
            _picked.Clear();
            Refresh(true);
        }

        public bool Monitoring => _monitoring;

        // 그 제목의 입력 칸에 초점을 준다(적으려고 누른 모양을 확인할 때). 없으면 거짓.
        public bool FocusField(string title)
        {
            var field = _root?.Query<TitledField>().ToList().FirstOrDefault(f => f.Title == title);
            if (field == null) return false;
            Focus();
            field.Input.Focus();
            return true;
        }

        // 더미 단추: 같은 더미를 다시 누르면 닫힌다.
        void TogglePile(MonitorTable table, string name)
        {
            if (_pileTable == table.title && _pileName == name)
            {
                ClosePile();
                return;
            }
            _pileTable = table.title;
            _pileName = name;
            _pickTable = _pickLabel = "";
            Refresh(true);
        }

        // 팝업(더미 · 고르기)을 닫는다.
        void ClosePile()
        {
            _pileTable = "";
            _pileName = "";
            _pickTable = _pickLabel = "";
            Refresh(true);
        }

        // 고르는 버튼: 스킬 판의 버튼(드로우 · 생성 · 버리기 · 소멸)은 고르는 팝업을 띄우고, 줄 끝의 '+ 추가'는 도감(DB › 인스턴스)의 원본 목록을 메뉴로 띄운다.
        void OpenPick(MonitorPick pick)
        {
            var owner = _page?.tables.FirstOrDefault(t => t.picks.Contains(pick));
            if (owner != null)
            {
                var same = _pickTable == owner.title && _pickLabel == pick.label;
                _pickTable = same ? "" : owner.title;
                _pickLabel = same ? "" : pick.label;
                _pileTable = _pileName = "";
                Refresh(true);
                return;
            }
            var menu = new GenericMenu();
            if (pick.options.Count == 0) menu.AddDisabledItem(new GUIContent("도감에 없습니다"));
            foreach (var option in pick.options)
            {
                var id = option;
                menu.AddItem(new GUIContent(id), false, () => Report(SceneMonitor.Pick(StoryHost.Current, pick, id)));
            }
            menu.ShowAsContext();
        }

        void Fold(string title)
        {
            if (!_folded.Remove(title)) _folded.Add(title);
            Refresh(true);
        }

        // 카드를 고른다(인스펙터에 뜬다). 대상이 될 수 있는 카드면 기능 버튼 · 스킬 쓰기의 대상도 된다.
        void Select(MonitorTable table, MonitorLine line)
        {
            _selectedTable = table.title;
            _selectedLine = line.Text(0);
            if (table.title == SceneMonitor.FlowTable)
            {
                var node = _page?.map?.nodes.FirstOrDefault(n => n.key == line.Text(0));
                _picked.Clear();
                if (node != null) _picked.Add(node.id);
            }
            var target = line.FindAct(SceneMonitor.ActTarget);
            if (target != null && target.enabled) target.run?.Invoke();
            Refresh(true);
        }

        // ── 밖에서 부르기(요청 파일로 조작 · 캡처 — SceneMonitorRemote.cs) ──

        // 지금 그려진 쪽(없으면 null).
        public MonitorPage Shown => _page;
        public MonitorOptions Options => _options;
        public void PressAct(MonitorAct act) => Press(act);
        public void CommitEdit(MonitorEdit edit) => Commit(edit);
        public void UndoOnce() => Report(SceneMonitor.Undo(Session, StoryHost.Current));
        public void RefreshNow() => Refresh(true);
        public string LastMessage => _message != null ? _message.text : "";

        // 그 표의 그 줄(첫 칸 글자) 카드를 고른다. 없으면 거짓.
        public bool SelectCard(string tableTitle, string lineName)
        {
            var table = _page?.Table(tableTitle);
            var line = table?.Find(lineName);
            if (line == null) return false;
            Select(table, line);
            return true;
        }

        // 그 표의 더미를 연다(이름을 비우면 닫는다). 없는 더미면 거짓.
        public bool OpenPile(string tableTitle, string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                ClosePile();
                return true;
            }
            var table = _page?.Table(tableTitle);
            if (table == null || !(table.pilesBefore.Contains(name) || table.pilesAfter.Contains(name))) return false;
            _pileTable = tableTitle;
            _pileName = name;
            Refresh(true);
            return true;
        }

        public void PickFrom(MonitorPick pick, string option) => Report(SceneMonitor.Pick(StoryHost.Current, pick, option));

        // 그 표의 고르는 팝업을 연다(이름을 비우면 닫는다). 없는 버튼이면 거짓.
        public bool OpenPicker(string tableTitle, string label)
        {
            if (string.IsNullOrEmpty(label))
            {
                ClosePile();
                return true;
            }
            if (_page?.FindPick(tableTitle, label) == null) return false;
            _pickTable = tableTitle;
            _pickLabel = label;
            _pileTable = _pileName = "";
            Refresh(true);
            return true;
        }

        // 그 이름의 묶음(side면 옆 패널)이 맨 위에 오게 내린다. 비우면 맨 위로. 접힌 서랍이면 편다.
        // 막 다시 그린 직후에는 자리가 아직 계산되지 않아, 한 박자 뒤에 옮긴다.
        public bool ScrollTo(string title, bool side = false)
        {
            var scroll = side ? _side : _tables;
            if (scroll == null) return false;
            if (side && _folded.Remove(title)) Refresh(true);
            if (!string.IsNullOrEmpty(title) && Heading(scroll, title) == null) return false;
            scroll.schedule.Execute(() =>
            {
                var heading = string.IsNullOrEmpty(title) ? null : Heading(scroll, title);
                float y = 0;
                for (VisualElement e = heading; e != null && e != scroll.contentContainer; e = e.hierarchy.parent) y += e.layout.y;
                scroll.scrollOffset = new Vector2(0, Mathf.Max(0, y - 24));
            }).StartingIn(150);
            Repaint();
            return true;
        }

        static Label Heading(ScrollView scroll, string title) => scroll.Query<Label>().ToList().FirstOrDefault(l => l.text == title);

        public void FireEvent(Type type, IDictionary<string, string> values, int count)
        {
            _eventType = type.FullName;
            _eventValues[type.FullName] = new Dictionary<string, string>(values);
            _eventCount = Mathf.Clamp(count, 1, 1000);
            Report(SceneMonitor.Fire(Session, StoryHost.Current, type, values, count));
        }

        // ── 조작 ─────────────────────────────────────────────────

        void Press(MonitorAct act) => Report(SceneMonitor.Run(StoryHost.Current, act));

        void Commit(MonitorEdit edit) => Report(SceneMonitor.Apply(StoryHost.Current, edit));

        void Report(string error)
        {
            _message.text = error ?? "";
            _message.style.display = string.IsNullOrEmpty(error) ? DisplayStyle.None : DisplayStyle.Flex;
            Refresh(true);
        }

        // ── 왼쪽: 판 ─────────────────────────────────────────────

        // 쪽의 판: 표마다 한 덩이(패널 · 제목 없이 옅은 이름 한 줄). 줄 하나 = 카드 하나(값 모양의 표는 칩 하나). 더미에 든 줄은 팝업에서 보인다.
        // 테스트가 그리기 코드를 돌려 보려고 밖에 열어 둔다.
        public static VisualElement Render(MonitorPage page, Action<MonitorAct> press = null, Action<MonitorEdit> commit = null,
            Action<MonitorTable, MonitorLine> select = null, MonitorLine selected = null, string openPile = "",
            Action<MonitorTable, string> pile = null, Action<MonitorPick> pick = null)
        {
            var root = Gs.Col();
            var tables = page.tables.Where(t => !t.hidden).OrderBy(t => t.order).ToList();
            if (tables.Count == 0)
            {
                var hint = Faint(page.status);
                hint.style.whiteSpace = WhiteSpace.Normal;
                hint.style.marginBottom = 12;
                root.Add(hint);
            }
            foreach (var table in tables)
            {
                VisualElement block;
                switch (table.style)
                {
                    case MonitorTableStyle.Hand: block = HandBlock(table, press, select, selected, openPile, pile, pick); break;
                    case MonitorTableStyle.Values: block = ValuesBlock(table, commit, select, selected); break;
                    default: block = CardsBlock(table, press, select, selected, pick); break;
                }
                block.style.marginBottom = 14;
                root.Add(block);
                if (table.pageActs.Count == 0 || !page.acts.Any(a => table.pageActs.Contains(a.group))) continue;
                if (table.style == MonitorTableStyle.Values)
                {
                    var heading = Faint("행동");
                    heading.style.marginTop = GroupGap - 14;
                    root.Add(heading);
                }
                var acts = ActRow(page, table.pageActs, press, commit);
                acts.style.marginBottom = 14;
                root.Add(acts);
            }

            // 어느 표도 맡지 않은 쪽 버튼.
            var claimed = new HashSet<string>(page.tables.SelectMany(t => t.pageActs).Concat(page.tables.Select(t => t.actGroup)));
            var loose = page.acts.Select(a => a.group).Distinct().Where(g => !claimed.Contains(g)).ToList();
            if (loose.Count > 0)
            {
                root.Add(Faint("행동"));
                root.Add(ActRow(page, loose, press, commit));
            }
            return root;
        }

        // 옅고 작은 이름 한 줄.
        static Label Faint(string text)
        {
            var label = Gs.Label(text, "gs-caption");
            label.style.color = Gs.WithAlpha(Gs.Text, 0.42f);
            label.style.fontSize = 11;
            return label;
        }

        static VisualElement WrapRow()
        {
            var row = Gs.Row();
            row.style.flexWrap = Wrap.Wrap;
            row.style.alignItems = Align.Center;
            return row;
        }

        static VisualElement CardsBlock(MonitorTable table, Action<MonitorAct> press, Action<MonitorTable, MonitorLine> select, MonitorLine selected, Action<MonitorPick> pick)
        {
            var block = Gs.Col();
            if (table.Label.Length > 0)
            {
                var name = Faint(table.Label);
                name.tooltip = table.caption;
                block.Add(name);
            }
            var cards = WrapRow();
            foreach (var line in table.OnBoard) cards.Add(Card(table, line, line == selected, press, select));
            if (table.lines.Count == 0)
            {
                var empty = Faint(table.empty);
                empty.style.marginTop = 8;
                empty.style.marginRight = 8;
                cards.Add(empty);
            }
            if (table.pick != null) cards.Add(PickButton(table.pick, pick));
            block.Add(cards);
            return block;
        }

        public const string PileClass = "sm-pile";
        public const string PickClass = "sm-pick";
        public const string ChoiceClass = "sm-choice";
        const float PileGap = 28;

        // 스킬 판: 핸드 카드 한 줄 → 그 아래 더미 카드 한 줄([덱]   [버려진 덱] [소멸 덱] — 핸드 카드와 같은 규격, 덱과 버려진 덱 사이는 띄운다)
        // → 그 아래 고르는 버튼 한 줄(드로우 · 생성 · 버리기 · 소멸 — 누르면 고르는 팝업).
        static VisualElement HandBlock(MonitorTable table, Action<MonitorAct> press, Action<MonitorTable, MonitorLine> select, MonitorLine selected,
            string openPile, Action<MonitorTable, string> pile, Action<MonitorPick> pick)
        {
            var block = Gs.Col();
            block.Add(Faint(SceneMonitor.PileHand));
            var row = WrapRow();
            var any = false;
            foreach (var line in table.OnBoard)
            {
                row.Add(Card(table, line, line == selected, press, select));
                any = true;
            }
            if (!any)
            {
                var empty = Faint("핸드가 비었습니다");
                empty.style.marginTop = 8;
                empty.style.marginRight = 8;
                row.Add(empty);
            }
            block.Add(row);

            var piles = WrapRow();
            piles.style.marginTop = 4;
            foreach (var name in table.pilesBefore) piles.Add(PileCard(table, name, openPile == name, pile, PileGap));
            foreach (var name in table.pilesAfter) piles.Add(PileCard(table, name, openPile == name, pile, 0));
            block.Add(piles);

            if (table.picks.Count > 0)
            {
                var buttons = WrapRow();
                buttons.style.marginTop = 6;
                foreach (var one in table.picks)
                {
                    var chosen = one;
                    var button = new GsButton(chosen.label, () => pick?.Invoke(chosen));
                    button.AddToClassList(PickClass);
                    button.tooltip = chosen.tooltip;
                    button.SetEnabled(chosen.enabled && pick != null);
                    button.style.marginRight = 6;
                    button.style.marginTop = 6;
                    buttons.Add(button);
                }
                block.Add(buttons);
            }
            return block;
        }

        // 더미 카드(핸드 카드와 같은 규격): 더미 이름 + 장수. 누르면 그 더미의 카드가 팝업에 뜬다. gap = 다음 더미와 더 띄우는 너비.
        static VisualElement PileCard(MonitorTable table, string name, bool open, Action<MonitorTable, string> pile, float gap)
        {
            var count = table.lines.Count(l => l.section == name);
            var card = new VisualElement();
            card.AddToClassList(PileClass);
            CardFrame(card, open);
            card.style.marginRight = 8 + gap;
            card.tooltip = $"{name}에 든 스킬 {count}장을 펼쳐 봅니다.";
            var title = Gs.Label(name);
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.color = Gs.WithAlpha(Gs.Text, count > 0 ? 1f : 0.5f);
            card.Add(title);
            var text = Gs.Label($"{count}장", "gs-caption");
            text.style.marginTop = 3;
            text.style.color = Gs.WithAlpha(Gs.Text, count > 0 ? 0.7f : 0.4f);
            card.Add(text);
            card.RegisterCallback<ClickEvent>(e =>
            {
                e.StopPropagation();
                pile?.Invoke(table, name);
            });
            return card;
        }

        // 카드의 테두리 · 여백 · 너비(핸드 카드 · 더미 카드 · 고르는 팝업의 카드가 함께 쓴다).
        static void CardFrame(VisualElement card, bool selected)
        {
            card.style.paddingLeft = card.style.paddingRight = 12;
            card.style.paddingTop = card.style.paddingBottom = 8;
            card.style.marginRight = 8;
            card.style.marginTop = 8;
            card.style.minWidth = 118;
            card.style.maxWidth = 280;
            Outline(card, selected ? Gs.Accent : Gs.WithAlpha(Gs.Text, 0.14f), 8);
            card.style.backgroundColor = Gs.WithAlpha(Gs.Text, selected ? 0.09f : 0.03f);
        }

        static VisualElement PickButton(MonitorPick pick, Action<MonitorPick> open)
        {
            var button = new GsButton(pick.label, () => open?.Invoke(pick), GsButtonKind.Ghost);
            button.tooltip = pick.tooltip;
            button.SetEnabled(pick.enabled && open != null);
            button.style.marginTop = 8;
            button.style.flexShrink = 0;
            var text = button.Q<Label>();
            if (text != null) text.style.fontSize = 12;
            return button;
        }

        const float ValueWidth = 240;
        const float GroupGap = 22;

        // 값 모양: 같은 종류끼리 한 묶음(옅은 묶음 이름 아래에 값이 한 줄에 하나), 묶음 사이는 여백으로 나눈다.
        // 고치는 값은 정보 글(있으면) 아래에 제목 + 입력 칸, 나머지는 옅은 '이름  값'. 줄을 누르면 원본과 보는 조건이 인스펙터에 뜬다.
        static VisualElement ValuesBlock(MonitorTable table, Action<MonitorEdit> commit, Action<MonitorTable, MonitorLine> select, MonitorLine selected)
        {
            var block = Gs.Col();
            if (table.Label.Length > 0)
            {
                var name = Faint(table.Label);
                name.tooltip = table.caption;
                block.Add(name);
            }
            string group = null;
            VisualElement box = null;
            foreach (var line in table.lines)
            {
                var current = line;
                if (box == null || line.section != group)
                {
                    group = line.section;
                    var first = box == null;
                    box = Gs.Col();
                    box.AddToClassList(GroupClass);
                    box.style.marginTop = first ? 0 : GroupGap;
                    if (group.Length > 0) box.Add(Faint(group));
                    block.Add(box);
                }
                var cell = line.cells.FirstOrDefault(c => c.edit != null);
                var editing = cell != null && commit != null;
                var row = editing ? Gs.Col() : Gs.Row();
                row.AddToClassList(CardClass);
                row.style.marginTop = 6;
                row.tooltip = "줄을 누르면 원본과 보는 조건이 오른쪽에 뜹니다.";
                row.RegisterCallback<ClickEvent>(_ => select?.Invoke(table, current));
                if (editing)
                {
                    // 정보 글(보는 조건 · 원본과 다른 점) → 그 아래에 입력 칸.
                    if (line.note.Length > 0)
                    {
                        var note = Faint(line.note.Replace("\n", " · "));
                        note.style.whiteSpace = WhiteSpace.Normal;
                        note.style.marginTop = 4;
                        note.style.marginBottom = 3;
                        if (line == selected) note.style.color = Gs.Accent;
                        row.Add(note);
                    }
                    var field = EditField(line.CardTitle, cell.text, cell.edit, cell.changed, commit);
                    field.style.width = ValueWidth;
                    field.style.flexShrink = 0;
                    field.style.alignSelf = Align.FlexStart;
                    row.Add(field);
                }
                else
                {
                    row.style.alignItems = Align.Center;
                    row.style.minHeight = 22;
                    var name = Gs.Label(line.CardTitle);
                    name.style.fontSize = 12;
                    name.style.width = 96;
                    name.style.flexShrink = 0;
                    name.style.color = line == selected ? Gs.Accent : Gs.WithAlpha(Gs.Text, 0.5f);
                    row.Add(name);
                    var summary = cell != null ? cell.text : line.CardSummary;
                    var value = Gs.Label(summary.Replace("\n", " · "));
                    value.style.fontSize = 12;
                    value.style.flexShrink = 1;
                    value.style.whiteSpace = WhiteSpace.Normal;
                    value.style.color = line.CardChanged ? Gs.Accent : Gs.WithAlpha(Gs.Text, 0.82f);
                    row.Add(value);
                }
                box.Add(row);
            }
            if (table.lines.Count == 0) block.Add(Faint(table.empty));
            return block;
        }

        public const string GroupClass = "sm-group";

        public const string CardClass = "sm-card";

        // 카드 하나: 이름과 한 줄. 누르면 고르고(인스펙터), 두 번 누르면 그 줄의 주 버튼(쓰기 · 고르기)을 누른다. badge는 이름 앞의 옅은 번호(더미 안의 차례).
        static VisualElement Card(MonitorTable table, MonitorLine line, bool selected, Action<MonitorAct> press, Action<MonitorTable, MonitorLine> select, string badge = "")
        {
            var card = new VisualElement();
            card.AddToClassList(CardClass);
            CardFrame(card, selected);
            if (line.dim) card.style.opacity = 0.45f;

            var title = Gs.Label((badge.Length > 0 ? badge + "  " : "") + (line.marked ? "◎ " : "") + line.CardTitle);
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.whiteSpace = WhiteSpace.Normal;
            card.Add(title);
            var summary = line.CardSummary;
            if (summary.Length > 0)
            {
                var text = Gs.Label(summary, "gs-caption");
                text.style.marginTop = 3;
                text.style.whiteSpace = WhiteSpace.Normal;
                text.style.color = line.CardChanged ? Gs.Accent : Gs.WithAlpha(Gs.Text, 0.7f);
                card.Add(text);
            }

            var quick = line.acts.FirstOrDefault(a => a.primary && a.enabled && a.label != SceneMonitor.ActJump);
            card.tooltip = line.marked ? "지금 대상입니다." : quick != null ? $"두 번 누르면 '{quick.label}'." : "";
            card.RegisterCallback<ClickEvent>(e =>
            {
                e.StopPropagation();
                if (e.clickCount == 2 && quick != null) press?.Invoke(quick);
                else select?.Invoke(table, line);
            });
            return card;
        }

        static void Outline(VisualElement element, Color color, float radius, float width = 1)
        {
            element.style.borderLeftWidth = element.style.borderRightWidth = element.style.borderTopWidth = element.style.borderBottomWidth = width;
            element.style.borderLeftColor = element.style.borderRightColor = element.style.borderTopColor = element.style.borderBottomColor = color;
            element.style.borderTopLeftRadius = element.style.borderTopRightRadius = element.style.borderBottomLeftRadius = element.style.borderBottomRightRadius = radius;
        }

        // 더미 팝업: 그 더미의 카드를 핸드 카드처럼 격자로 늘어놓는다(차례 번호 붙음). 카드를 누르면 인스펙터에 뜬다.
        public static VisualElement RenderPile(MonitorTable table, string name, Action<MonitorAct> press = null, Action<MonitorTable, MonitorLine> select = null,
            MonitorLine selected = null, Action close = null)
        {
            var lines = table.lines.Where(l => l.section == name).ToList();
            var panel = Gs.Col();
            panel.style.backgroundColor = Gs.Surface2;
            Outline(panel, Gs.WithAlpha(Gs.Text, 0.22f), 12);
            panel.style.paddingLeft = panel.style.paddingRight = 18;
            panel.style.paddingTop = 12;
            panel.style.paddingBottom = 18;
            panel.RegisterCallback<ClickEvent>(e => e.StopPropagation());

            var head = Gs.Row();
            head.style.alignItems = Align.Center;
            var title = Gs.Label($"{name} · {lines.Count}장");
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            head.Add(title);
            if (name == SceneMonitor.PileDeck)
            {
                var order = Faint("위에서부터");
                order.style.marginLeft = 10;
                head.Add(order);
            }
            head.Add(Gs.Spacer());
            head.Add(new GsButton("닫기", () => close?.Invoke(), GsButtonKind.Ghost));
            panel.Add(head);

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.maxHeight = 420;
            var grid = WrapRow();
            grid.style.alignItems = Align.FlexStart;
            for (int i = 0; i < lines.Count; i++) grid.Add(Card(table, lines[i], lines[i] == selected, press, select, (i + 1).ToString()));
            if (lines.Count == 0)
            {
                var empty = Faint("비어 있습니다");
                empty.style.marginTop = 8;
                grid.Add(empty);
            }
            scroll.Add(grid);
            panel.Add(scroll);
            return panel;
        }

        // 고르는 팝업: 버튼이 옮길 수 있는 카드(덱 · 핸드의 카드, 생성이면 도감의 스킬)를 늘어놓는다. 카드를 누르면 바로 옮기고,
        // 팝업은 열려 있다(이어서 고른다 — 더 고를 것이 없거나 닫기 · 바깥을 누르면 닫힌다).
        public static VisualElement RenderPick(MonitorTable table, MonitorPick pick, Action<string> choose = null, Action close = null)
        {
            var panel = Gs.Col();
            panel.style.backgroundColor = Gs.Surface2;
            Outline(panel, Gs.WithAlpha(Gs.Text, 0.22f), 12);
            panel.style.paddingLeft = panel.style.paddingRight = 18;
            panel.style.paddingTop = 12;
            panel.style.paddingBottom = 18;
            panel.RegisterCallback<ClickEvent>(e => e.StopPropagation());

            var head = Gs.Row();
            head.style.alignItems = Align.Center;
            var title = Gs.Label(pick.label);
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            head.Add(title);
            var hint = Faint((pick.hint.Length > 0 ? pick.hint + " · " : "") + "카드를 누르면 바로 옮깁니다");
            hint.style.marginLeft = 10;
            head.Add(hint);
            head.Add(Gs.Spacer());
            head.Add(new GsButton("닫기", () => close?.Invoke(), GsButtonKind.Ghost));
            panel.Add(head);

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.maxHeight = 420;
            var grid = WrapRow();
            grid.style.alignItems = Align.FlexStart;
            for (int i = 0; i < pick.options.Count; i++)
            {
                var option = pick.options[i];
                var line = pick.section.Length > 0 ? table.Find(option) : null;
                pick.notes.TryGetValue(option, out var note);
                var card = new VisualElement();
                card.AddToClassList(ChoiceClass);
                CardFrame(card, false);
                var name = Gs.Label(line != null ? (i + 1) + "  " + line.CardTitle : option);
                name.style.unityFontStyleAndWeight = FontStyle.Bold;
                name.style.whiteSpace = WhiteSpace.Normal;
                card.Add(name);
                var summary = line != null ? line.CardSummary : note ?? "";
                if (summary.Length > 0)
                {
                    var text = Gs.Label(summary, "gs-caption");
                    text.style.marginTop = 3;
                    text.style.color = Gs.WithAlpha(Gs.Text, 0.7f);
                    card.Add(text);
                }
                card.RegisterCallback<MouseEnterEvent>(_ => Outline(card, Gs.Accent, 8));
                card.RegisterCallback<MouseLeaveEvent>(_ => Outline(card, Gs.WithAlpha(Gs.Text, 0.14f), 8));
                card.RegisterCallback<ClickEvent>(e =>
                {
                    e.StopPropagation();
                    choose?.Invoke(option);
                });
                grid.Add(card);
            }
            if (pick.options.Count == 0)
            {
                var empty = Faint(pick.section.Length > 0 ? "비어 있습니다" : "도감에 없습니다");
                empty.style.marginTop = 8;
                grid.Add(empty);
            }
            scroll.Add(grid);
            panel.Add(scroll);
            return panel;
        }

        // ── 위: 플로우 줄 ────────────────────────────────────────

        const float FlowCell = 156;
        const float FlowGap = 40;
        const float FlowPitch = FlowCell + FlowGap;
        const float FlowBoxHeight = 46;
        public const string FlowNodeClass = "sm-flow-node";
        public const string FlowChipClass = "sm-flow-chip";

        // 스토리 지도를 고른 길 한 줄 + 갈림길로 보인다. 갈림길(테두리가 굵다) 밑의 칩: 채워진 칩 = 펴진 길, 빈 칩 = 접힌 길(남은 노드 수).
        // 칩을 누르면 그 길만 펴고(한 갈래), +는 함께 펴고(트리), 펴진 칩을 다시 누르면 접는다. 노드를 누르면 인스펙터에 뜬다.
        // fill = 남는 자리를 다 쓴다(플로우 화면). enter = 지금 노드를 두 번 누르면 부른다(모니터링으로 들어가기).
        public static VisualElement RenderFlowLine(MonitorPage page, FlowFolds folds, Action<MonitorTable, MonitorLine> select = null, MonitorLine selected = null, Action changed = null,
            bool fill = false, Action enter = null)
        {
            var root = Gs.Col();
            var map = page.map;
            if (map == null) return root;
            if (fill)
            {
                root.style.flexGrow = 1;
                root.style.minHeight = 0;
            }
            var table = page.Table(SceneMonitor.FlowTable);

            var head = Gs.Row();
            head.style.alignItems = Align.Center;
            head.Add(Faint("지도"));
            var id = Gs.Label(map.id);
            id.style.fontSize = 12;
            id.style.marginLeft = 8;
            id.style.color = Gs.WithAlpha(Gs.Text, 0.7f);
            head.Add(id);
            head.Add(Gs.Spacer());
            if (map.playing)
            {
                var follow = Gs.Row();
                follow.style.alignItems = Align.Center;
                follow.tooltip = "켜 두면 손대지 않은 갈림길이 지나온 길 · 지금 값으로 갈 길을 따라 펴집니다.";
                follow.Add(new GsSwitch(folds.follow));
                var text = Faint("지금 길 따라가기");
                text.style.marginLeft = 6;
                follow.Add(text);
                follow.RegisterCallback<ClickEvent>(_ =>
                {
                    folds.follow = !folds.follow;
                    changed?.Invoke();
                });
                head.Add(follow);
                head.Add(Gs.HSpace(10));
            }
            var single = new GsButton("한 줄로", () =>
            {
                folds.Reset();
                changed?.Invoke();
            }, GsButtonKind.Ghost);
            single.tooltip = "모든 갈림길을 한 갈래로 되돌립니다.";
            head.Add(single);
            var all = new GsButton("모두 펼치기", () =>
            {
                folds.ExpandAll(map);
                changed?.Invoke();
            }, GsButtonKind.Ghost);
            all.tooltip = "모든 갈림길의 모든 길을 폅니다.";
            head.Add(all);
            root.Add(head);

            root.Add(RenderFlowGraph(FlowMaps.View(map, "", folds), folds, new FlowGraphOptions
            {
                fill = fill, enters = enter != null, changed = changed,
                picked = selected != null ? map.nodes.Where(n => n.key == selected.Text(0)).Select(n => n.id).ToList() : new List<string>(),
                pick = (node, row, twice, add, range) =>
                {
                    var entry = table?.Find(node.key);
                    if (twice && node.current && enter != null) enter();
                    else if (entry != null) select?.Invoke(table, entry);
                },
            }));
            return root;
        }

        // ── 오른쪽: 인스펙터 ─────────────────────────────────────

        // 고른 카드의 자세한 것: 칸마다 한 줄(원본은 흐리게 · 지금 값은 밝게 · 고칠 수 있는 값은 입력 칸) + 그 줄의 버튼 + 그 요소에 거는 쪽 버튼.
        public static VisualElement RenderInspector(MonitorPage page, MonitorTable table, MonitorLine line, Action<MonitorAct> press = null, Action<MonitorEdit> commit = null)
        {
            if (table == null || line == null)
            {
                var none = Gs.Panel("인스펙터", "카드 · 노드를 누르면 여기에 뜹니다", out _, out _);
                none.style.marginBottom = 16;
                return none;
            }

            // 어디의 무엇인지 한 줄: 있는 곳(더미 · 표의 이름) · 자리. "핸드 1"처럼 자리가 있는 곳을 담고 있으면 자리만 적는다.
            var place = line.section.Length > 0 ? line.section : table.Label.Length > 0 ? table.Label : table.title;
            var spot = line.Text(0) != line.CardTitle ? line.Text(0) : "";
            var where = spot.Length == 0 ? place : spot.StartsWith(place, StringComparison.Ordinal) ? spot : place + " · " + spot;
            var panel = Gs.Panel(line.CardTitle, where, out var tools, out var body);
            panel.style.marginBottom = 16;
            if (!string.IsNullOrEmpty(line.dataId))
            {
                var id = line.dataId;
                var open = new GsButton("DB", () => OpenData(id), GsButtonKind.Ghost);
                open.tooltip = $"'{id}'의 상세 창을 엽니다.";
                tools.Add(open);
            }
            else if (line.asset != null)
            {
                var asset = line.asset;
                var ping = new GsButton("에셋", () => EditorGUIUtility.PingObject(asset), GsButtonKind.Ghost);
                ping.tooltip = "Project 창에서 이 에셋을 가리킵니다.";
                tools.Add(ping);
            }

            for (int i = 0; i < table.columns.Count && i < line.cells.Count; i++)
            {
                var cell = line.cells[i];
                // 첫 칸(이름 · 자리)은 제목과 그 아래 줄에 이미 있다.
                if (i == 0) continue;
                if (cell.text.Length == 0 && cell.edit == null) continue;
                if (cell.edit != null && commit != null)
                {
                    // 고칠 수 있는 값: 제목 + 입력 칸.
                    var field = EditField(table.columns[i].name == "지금" ? line.CardTitle : table.columns[i].name, cell.text, cell.edit, cell.changed, commit);
                    field.style.marginTop = 6;
                    field.style.marginBottom = 2;
                    body.Add(field);
                    continue;
                }
                var row = Gs.Box("gs-sheet__row");
                row.style.minHeight = 32;
                row.style.alignItems = Align.Center;
                var name = Gs.Label(table.columns[i].name, "gs-caption");
                name.style.width = 118;
                name.style.flexShrink = 0;
                row.Add(name);
                var value = Cell(cell.text, new MonitorColumn(), cell, commit);
                row.Add(value);
                body.Add(row);
            }

            var acts = line.acts.Where(a => a.label != SceneMonitor.ActTarget).ToList();
            var results = acts.Where(a => a.label.StartsWith(SceneMonitor.ActResult, StringComparison.Ordinal)).ToList();
            var plain = acts.Except(results).ToList();
            if (plain.Count > 0)
            {
                var buttons = Gs.Row();
                buttons.style.flexWrap = Wrap.Wrap;
                buttons.style.marginTop = 6;
                foreach (var act in plain)
                {
                    var button = Button(act, press, 0);
                    button.style.marginRight = 6;
                    button.style.marginTop = 6;
                    buttons.Add(button);
                }
                body.Add(buttons);
            }
            // 모양이 다른 것은 줄을 바꾼다: 결과를 골라 끝내는 묶음은 버튼 줄 아래에.
            if (results.Count > 0) body.Add(Complete(table, results, press));
            if (table.actGroup.Length > 0 && !line.dim) ActRows(body, page, new[] { table.actGroup }, press, commit);
            return panel;
        }

        // 노드 완료: 지금 노드를 고른 결과로 바로 끝낸다. 결과의 수는 노드마다 다르다 — [결과 · 고른 것 ▾ | 완료].
        static VisualElement Complete(MonitorTable table, List<MonitorAct> results, Action<MonitorAct> press)
        {
            var labels = results.Select(a => a.caption.Length > 0 ? a.caption : a.label.Substring(SceneMonitor.ActResult.Length)).ToList();
            var key = "완료:" + table.title;
            PickedActs.TryGetValue(key, out var last);
            var picked = Mathf.Max(0, results.FindIndex(a => a.label == last));
            var combo = new ActionField(null, labels, picked, i => PickedActs[key] = results[i].label, i => press?.Invoke(results[i]),
                i => results[i].enabled && press != null, i => results[i].tooltip, "완료", "결과");
            combo.style.width = 300;
            combo.style.marginTop = 12;
            combo.style.alignSelf = Align.FlexStart;
            return combo;
        }

        // 표의 칸 하나(cell이 null이면 머리 줄). 고칠 수 있는 칸은 입력 칸이 된다.
        static VisualElement Cell(string text, MonitorColumn column, MonitorCell cell, Action<MonitorEdit> commit)
        {
            VisualElement element;
            if (cell?.edit != null && commit != null) element = EditField(cell.edit.label, text, cell.edit, cell.changed, commit);
            else
            {
                var label = Gs.Label(text, "gs-sheet__cell");
                label.style.whiteSpace = WhiteSpace.Normal;
                label.style.paddingTop = cell != null ? 6 : 0;
                label.style.paddingBottom = cell != null ? 6 : 0;
                label.style.paddingRight = 12;
                label.style.fontSize = 13;
                if (cell != null)
                    switch (cell.kind)
                    {
                        case MonitorCellKind.Name:
                            label.style.unityFontStyleAndWeight = FontStyle.Bold;
                            break;
                        case MonitorCellKind.Origin:
                            label.style.color = Gs.WithAlpha(Gs.Text, 0.62f);
                            break;
                        default:
                            label.style.color = cell.changed ? Gs.Accent : Gs.Text;
                            break;
                    }
                element = label;
            }
            if (column.width > 0)
            {
                element.style.width = column.width;
                element.style.flexShrink = 0;
            }
            else
            {
                element.style.flexGrow = 1;
                element.style.flexShrink = 1;
                element.style.flexBasis = 0;
            }
            return element;
        }

        // 고칠 수 있는 값 하나: 제목 + 입력 칸 템플릿. 숫자는 Enter · 칸을 떠날 때 반영하고 값 말고 더 보일 것("/ 3")은 뒤에 옅게, 참거짓은 스위치.
        static VisualElement EditField(string title, string text, MonitorEdit edit, bool changed, Action<MonitorEdit> commit)
        {
            if (edit.kind == MonitorEditKind.Flag)
            {
                var toggle = new TitledSwitch(title, edit.flag, on =>
                {
                    edit.flag = on;
                    commit(edit);
                });
                toggle.tooltip = edit.tooltip;
                return toggle;
            }
            var shown = edit.number.ToString("0.##", CultureInfo.InvariantCulture);
            TitledField field = null;
            field = new TitledField(title, shown, typed =>
            {
                if (!double.TryParse(typed, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
                {
                    field.Set(shown);
                    return;
                }
                if (Math.Abs(value - edit.number) < 1e-9) return;
                edit.number = value;
                // 값이 반영된 뒤 다시 그리게 초점을 놓는다.
                field.Input.Blur();
                commit(edit);
            }, true, Rest(text ?? "", edit.number));
            field.tooltip = edit.tooltip;
            if (changed) field.Tint(Gs.Accent);
            if (edit.locked) field.Lock();
            return field;
        }

        static string Rest(string text, double number)
        {
            var shown = number.ToString("0.##", CultureInfo.InvariantCulture);
            return text.StartsWith(shown, StringComparison.Ordinal) ? text.Substring(shown.Length).Trim() : text == shown ? "" : text;
        }

        static GsButton Button(MonitorAct act, Action<MonitorAct> press, float marginLeft)
        {
            var button = new GsButton(act.label, () => press?.Invoke(act), act.primary && act.enabled ? GsButtonKind.Primary : GsButtonKind.Default);
            button.tooltip = act.tooltip;
            button.SetEnabled(act.enabled && press != null);
            button.style.marginLeft = marginLeft;
            button.style.flexShrink = 0;
            var text = button.Q<Label>();
            if (text != null) text.style.whiteSpace = WhiteSpace.NoWrap;
            button.RegisterCallback<ClickEvent>(e => e.StopPropagation());
            return button;
        }

        // ── 쪽 버튼 · 서랍(흐름 · 이벤트 · 방금 일어난 일) ─────────

        // 묶음마다 고른 행동(입력 칸 + 행동 고르기 + 실행 묶음 — 다시 그려도 남는다).
        static readonly Dictionary<string, string> PickedActs = new Dictionary<string, string>();

        // 쪽 버튼: 종류(묶음)마다 옅은 묶음 이름 한 줄 → 그 아래 버튼 한 줄. 모양이 다른 것은 줄을 바꾼다 —
        // '양'을 쓰는 버튼들의 [양 | 행동 ▾ | 실행] 묶음은 같은 종류여도 따로 한 줄.
        static VisualElement ActRow(MonitorPage page, IEnumerable<string> groups, Action<MonitorAct> press, Action<MonitorEdit> commit)
        {
            var column = Gs.Col();
            var names = groups.Where(g => page.acts.Any(a => a.group == g)).ToList();
            var first = true;
            foreach (var group in names)
            {
                if (names.Count > 1)
                {
                    var name = Faint(group);
                    name.style.marginTop = first ? 6 : 14;
                    column.Add(name);
                }
                first = false;
                var acts = page.acts.Where(a => a.group == group).ToList();
                var users = page.inputs.Count > 0 ? acts.Where(a => a.amount).ToList() : new List<MonitorAct>();
                var placed = false;
                VisualElement row = null;
                foreach (var act in acts)
                {
                    if (users.Contains(act))
                    {
                        if (placed) continue;
                        placed = true;
                        var combo = AmountActs(page.inputs[0], group, users, press, commit != null);
                        combo.style.marginTop = 6;
                        combo.style.alignSelf = Align.FlexStart;
                        column.Add(combo);
                        row = null;
                        continue;
                    }
                    if (row == null)
                    {
                        row = WrapRow();
                        column.Add(row);
                    }
                    var button = Button(act, press, 0);
                    button.style.marginRight = 6;
                    button.style.marginTop = 6;
                    row.Add(button);
                }
            }
            return column;
        }

        // [양 | 행동 ▾ | 실행]: 양은 적는 대로 바로 쓰인다(다시 그리지 않는다 — 적고 바로 실행을 눌러도 눌림이 사라지지 않게).
        static VisualElement AmountActs(MonitorEdit input, string group, List<MonitorAct> users, Action<MonitorAct> press, bool editable)
        {
            var field = new TitledField(input.label, input.number.ToString("0.##", CultureInfo.InvariantCulture), typed =>
            {
                if (!double.TryParse(typed, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)) return;
                input.number = value;
                input.apply?.Invoke(input);
            }, false);
            field.tooltip = input.tooltip;
            if (!editable) field.Lock();
            PickedActs.TryGetValue(group, out var last);
            var picked = Mathf.Max(0, users.FindIndex(a => a.label == last));
            var combo = new ActionField(field, users.Select(a => a.label).ToList(), picked, i => PickedActs[group] = users[i].label, i => press?.Invoke(users[i]),
                i => users[i].enabled && press != null, i => users[i].tooltip);
            combo.style.width = users.Count > 1 ? 270 : 210;
            combo.style.flexShrink = 0;
            return combo;
        }

        // 인스펙터 안: 쪽 버튼을 묶음마다 body에 더한다.
        static void ActRows(VisualElement body, MonitorPage page, IEnumerable<string> groups, Action<MonitorAct> press, Action<MonitorEdit> commit)
        {
            var row = ActRow(page, groups, press, commit);
            row.style.marginTop = 6;
            body.Add(row);
        }

        // 쪽 버튼만 모은 줄(groups를 비우면 모두).
        public static VisualElement RenderActs(MonitorPage page, Action<MonitorAct> press = null, Action<MonitorEdit> commit = null, IEnumerable<string> groups = null) =>
            ActRow(page, groups ?? page.acts.Select(a => a.group).Distinct(), press, commit);

        // 접는 서랍 하나(머리의 단추로 접고 편다).
        static VisualElement Drawer(string title, string caption, bool folded, Action toggle, out VisualElement body)
        {
            if (folded)
            {
                // 접힌 서랍은 이름 한 줄만 남는다.
                var bar = Gs.Row();
                bar.style.alignItems = Align.Center;
                bar.style.marginBottom = 2;
                bar.style.paddingLeft = 4;
                var name = Gs.Label(title);
                name.style.fontSize = 12;
                name.style.color = Gs.WithAlpha(Gs.Text, 0.6f);
                bar.Add(name);
                bar.Add(Gs.Spacer());
                if (toggle != null) bar.Add(new GsButton("펴기", toggle, GsButtonKind.Ghost));
                body = new VisualElement();
                return bar;
            }
            var panel = Gs.Panel(title, caption, out var tools, out body);
            panel.style.marginBottom = 16;
            if (toggle != null) tools.Add(new GsButton("접기", toggle, GsButtonKind.Ghost));
            return panel;
        }

        // 되감을 수 있는 흐름 지점(새것부터) + 한 행동 되돌리기.
        public static VisualElement RenderFlow(MonitorPage page, Action<MonitorAct> press = null, Action undo = null, bool folded = false, Action toggle = null)
        {
            var panel = Drawer(FlowTitle, "그 지점으로 되감습니다", folded, toggle, out var body);
            panel.tooltip = "되감으면 값 · 난수 · 전투 · 지도 자리가 그 지점으로 함께 돌아가고, 재생 중인 장면도 그 자리로 다시 놓입니다.";
            if (folded) return panel;
            var top = Gs.Row();
            top.style.marginTop = 8;
            var back = new GsButton("한 행동 되돌리기", () => undo?.Invoke());
            back.tooltip = "마지막 행동 하나를 되돌립니다(Undo).";
            back.SetEnabled(undo != null);
            top.Add(back);
            body.Add(top);
            if (page.flow.Count == 0)
            {
                body.Add(Small("아직 되감을 지점이 없습니다."));
                return panel;
            }
            foreach (var point in page.flow)
            {
                var row = Gs.Row();
                row.style.minHeight = 30;
                row.style.alignItems = Align.Center;
                var label = Gs.Label((point.current ? "● " : "○ ") + point.label, "gs-grow");
                label.style.whiteSpace = WhiteSpace.Normal;
                label.style.flexShrink = 1;
                label.style.flexBasis = 0;
                label.style.color = point.current ? Gs.Text : Gs.WithAlpha(Gs.Text, 0.78f);
                if (point.current) label.style.unityFontStyleAndWeight = FontStyle.Bold;
                row.Add(label);
                if (!point.current) row.Add(Button(point.rewind, press, 6));
                body.Add(row);
            }
            return panel;
        }

        public static VisualElement RenderLog(MonitorPage page, bool folded = false, Action toggle = null)
        {
            var panel = Drawer(LogTitle, "새것부터", folded, toggle, out var body);
            if (folded) return panel;
            if (page.log.Count == 0) body.Add(Small("아직 없습니다."));
            foreach (var line in page.log)
            {
                var label = Small(line);
                label.style.whiteSpace = WhiteSpace.Normal;
                label.style.marginTop = 4;
                body.Add(label);
            }
            return panel;
        }

        static Label Small(string text)
        {
            var label = Gs.Label(text, "gs-caption");
            label.style.marginTop = 6;
            return label;
        }

        // 이벤트 쏘기: 이벤트를 고르고 값을 채워 쏜다(값을 덮어쓰지 않고, 그 이벤트를 받는 트리거 · 전투 기믹 · 상태 효과가 게임처럼 반응한다).
        VisualElement EventPanel()
        {
            var folded = _folded.Contains(EventTitle);
            var panel = Drawer(EventTitle, "이벤트만 쏩니다", folded, () => Fold(EventTitle), out var body);
            panel.tooltip = "그 이벤트를 받는 트리거 · 전투 기믹 · 상태 효과가 게임처럼 반응합니다(행동 하나로 기록되고 되돌릴 수 있습니다).";
            if (folded) return panel;
            var types = SceneMonitor.EventTypes();
            if (types.Count == 0)
            {
                body.Add(Small("이벤트가 없습니다."));
                return panel;
            }
            var type = types.FirstOrDefault(t => t.FullName == _eventType) ?? types[0];
            _eventType = type.FullName;

            var picker = new PopupField<Type>(types, type, SceneMonitor.EventName, SceneMonitor.EventName);
            picker.style.marginTop = 8;
            picker.style.marginLeft = 0;
            picker.RegisterValueChangedCallback(change =>
            {
                _eventType = change.newValue.FullName;
                Refresh(true);
            });
            body.Add(picker);

            if (!_eventValues.TryGetValue(type.FullName, out var values)) _eventValues[type.FullName] = values = new Dictionary<string, string>();
            foreach (var field in SceneMonitor.EventFields(type))
            {
                values.TryGetValue(field.Name, out var current);
                var key = field.Name;
                VisualElement input;
                if (field.FieldType == typeof(bool))
                {
                    var on = current == "true";
                    input = new TitledSwitch(field.Name, on, next =>
                    {
                        values[key] = next ? "true" : "false";
                        Refresh(true);
                    });
                }
                else if (field.FieldType.IsEnum)
                {
                    var names = Enum.GetNames(field.FieldType).ToList();
                    var popup = new PopupField<string>(names, names.Contains(current) ? current : names[0]);
                    popup.style.marginLeft = 0;
                    popup.RegisterValueChangedCallback(change => values[key] = change.newValue);
                    input = new VisualElement();
                    TitledField.Frame(input);
                    input.Add(TitledField.Caption(field.Name));
                    input.Add(popup);
                }
                else input = new TitledField(field.Name, current ?? "", typed => values[key] = typed, false);
                input.style.marginTop = 6;
                body.Add(input);
            }

            var fire = Gs.Row();
            fire.style.marginTop = 8;
            fire.style.alignItems = Align.Center;
            var count = new TitledField("횟수", _eventCount.ToString(), typed =>
            {
                if (int.TryParse(typed, out var parsed)) _eventCount = Mathf.Clamp(parsed, 1, 1000);
            }, false);
            count.style.width = 90;
            fire.Add(count);
            fire.Add(Gs.Spacer());
            fire.Add(new GsButton("쏘기", () => Report(SceneMonitor.Fire(Session, StoryHost.Current, type, values, _eventCount))));
            body.Add(fire);
            return panel;
        }

        static void OpenData(string id)
        {
            var item = EditorDatabase.Instance.FindById(id);
            if (item != null) HubSources.Open(item);
            else Debug.Log($"[MomoiProject] DB에 '{id}' 항목이 없습니다.");
        }
    }
}
