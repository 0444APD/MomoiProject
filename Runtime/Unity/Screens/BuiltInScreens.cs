using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GBible.Data;
using UnityEngine.UIElements;

namespace GBible
{
    // 기본 화면: 코드로 만든 범용 화면(UXML 없음). 모양은 테마 USS의 클래스(momoi-panel · momoi-title · momoi-button …)와 변수로 바꾼다.
    // 글은 텍스트 키(momoi.ui.…)가 있으면 그 번역, 없으면 한국어 기본 글.

    // 기본 화면이 함께 쓰는 도우미.
    public static class ScreenUi
    {
        // 텍스트 키면 번역, 아니면 그대로.
        public static string Text(string keyOrText) => string.IsNullOrEmpty(keyOrText) ? "" : Texts.Has(keyOrText) ? Texts.Get(keyOrText) : keyOrText;

        // 라이브러리 글: 키가 있으면 그 번역({이름} 틀), 없으면 기본 글.
        public static string Text(string key, string fallback, params (string name, object value)[] args) =>
            Texts.Has(key) ? Texts.Get(key, args) : Texts.Catalog.FormatTemplate(fallback, TextArgs.From(args));

        // 가운데 패널(제목이 있으면 맨 위에).
        public static VisualElement Panel(VisualElement root, string title)
        {
            var center = new VisualElement();
            center.AddToClassList("momoi-center");
            root.Add(center);
            var panel = new VisualElement();
            panel.AddToClassList("momoi-panel");
            center.Add(panel);
            if (!string.IsNullOrEmpty(title))
            {
                var label = new Label(title);
                label.AddToClassList("momoi-title");
                panel.Add(label);
            }
            return panel;
        }

        public static VisualElement Row(VisualElement parent)
        {
            var row = new VisualElement();
            row.AddToClassList("momoi-row");
            parent.Add(row);
            return row;
        }

        // name = 요소 이름(플레이 요청의 click <화면>/<이름>이 찾는다 — 기본 화면의 버튼은 모두 이름이 있다).
        public static Button Button(VisualElement parent, string text, Action click, bool primary = false, string name = null)
        {
            var button = new Button(click) { text = text, name = name };
            button.AddToClassList("momoi-button");
            if (primary) button.AddToClassList("momoi-button--primary");
            parent.Add(button);
            return button;
        }

        public static string Duration(double seconds)
        {
            var time = TimeSpan.FromSeconds(Math.Max(0, seconds));
            return time.TotalHours >= 1 ? $"{(int)time.TotalHours}:{time.Minutes:00}:{time.Seconds:00}" : $"{time.Minutes}:{time.Seconds:00}";
        }

        // 나눈 화면(UI 배경 위 — UI-Design · UI 키트 견본 SplitScreen): 왼쪽 위 제목 · 오른쪽 위 닫기 · 왼쪽 목록(배경 위 글, 고른 것만 검정 판) ·
        // 오른쪽 틀(검정 틀 → 종이 안판 — 2중첩, 머리 띠 선 하나 · 아래 버튼 줄). 정보가 많은 기본 화면(설정 · 세이브 슬롯)이 쓴다.
        public static SplitLayout Split(VisualElement root, string title, Action close)
        {
            var split = Element(root, "momoi-split");
            var head = Element(split, "momoi-split-head");
            Element(head, "momoi-split-home");
            var label = new Label(title);
            label.AddToClassList("momoi-split-title");
            head.Add(label);
            var closeButton = Button(split, Text("momoi.ui.close", "닫기"), close);
            closeButton.name = "close";
            closeButton.AddToClassList("momoi-split-close");
            var nav = Element(split, "momoi-split-nav", "momoi-motion", "momoi-motion--left");
            var frame = Element(split, "momoi-split-frame", "momoi-motion");
            var frameHead = Element(frame, "momoi-split-frame-head");
            Element(frameHead, "momoi-split-mark");
            var frameTitle = new Label();
            frameTitle.AddToClassList("momoi-split-frame-title");
            frameHead.Add(frameTitle);
            Element(frameHead, "momoi-split-rule");
            var count = new Label();
            count.AddToClassList("momoi-split-count");
            frameHead.Add(count);
            var inner = Element(frame, "momoi-split-inner");
            var foot = Element(frame, "momoi-split-foot");
            return new SplitLayout { Nav = nav, FrameTitle = frameTitle, FrameCount = count, Body = inner, Foot = foot };
        }

        // 왼쪽 목록의 한 줄(글 + 아래 작은 글). 고른 줄은 검정 판. name은 요소 이름(플레이 요청의 click 화면/이름).
        public static Button NavItem(VisualElement nav, string text, string sub, bool on, Action click, string name = null)
        {
            var item = new Button(click) { name = name };
            item.AddToClassList("momoi-nav-item");
            if (on) item.AddToClassList("momoi-nav-item--on");
            Element(item, "momoi-nav-dot");
            var texts = Element(item, "momoi-nav-texts");
            var label = new Label(text);
            label.AddToClassList("momoi-nav-text");
            texts.Add(label);
            if (!string.IsNullOrEmpty(sub))
            {
                var subLabel = new Label(sub);
                subLabel.AddToClassList("momoi-nav-sub");
                texts.Add(subLabel);
            }
            nav.Add(item);
            return item;
        }

        static VisualElement Element(VisualElement parent, params string[] classes)
        {
            var element = new VisualElement();
            foreach (var name in classes) element.AddToClassList(name);
            parent.Add(element);
            return element;
        }
    }

    // ScreenUi.Split이 만든 나눈 화면의 자리.
    public sealed class SplitLayout
    {
        public VisualElement Nav;        // 왼쪽 목록(ScreenUi.NavItem)
        public Label FrameTitle;         // 오른쪽 틀의 제목
        public Label FrameCount;         // 오른쪽 틀 머리 띠 끝의 작은 글
        public VisualElement Body;       // 종이 안판
        public VisualElement Foot;       // 틀 아래 버튼 줄(오른쪽 정렬)
    }

    // 고르기 창: 지금 기다리는 선택(Game.Choice)을 보이고 답한다. 선택 대기가 생기면 저절로 열리고 없어지면 닫힌다(DB › 화면 설정 '고르기 창 저절로').
    // 하나만 고르면 누르는 즉시 답하고, 여럿이면 고른 뒤 확인. 최소 0이면 건너뛰기.
    public sealed class ChoiceWindow : GameScreen
    {
        readonly List<string> _picked = new List<string>();
        string _choiceId;
        string _optionsKey;
        Label _title, _hint;
        VisualElement _options;
        Button _skip, _confirm, _reroll;

        // 모두에게 온 선택, 내 번호에게 온 선택(멀티: '$choices:번호'), 지금 있는 플레이어별 선택 키.
        protected internal override string[] Watch
        {
            get
            {
                var session = GBibleRuntime.Session;
                var keys = new List<string> { ChoiceSystem.Key };
                if (session != null)
                {
                    if (session.LocalPlayer > 0) keys.Add(ChoiceSystem.KeyFor(session.LocalPlayer.ToString(CultureInfo.InvariantCulture)));
                    keys.AddRange(session.Data.Keys.Where(ChoiceSystem.IsChoiceKey));
                }
                return keys.Distinct().ToArray();
            }
        }

        protected internal override bool WaitForPresentation => false;

        protected internal override void OnOpen()
        {
            var panel = ScreenUi.Panel(Root, null);
            panel.AddToClassList("momoi-choice");
            _title = new Label();
            _title.AddToClassList("momoi-title");
            panel.Add(_title);
            _hint = new Label();
            _hint.AddToClassList("momoi-hint");
            panel.Add(_hint);
            _options = new VisualElement();
            _options.AddToClassList("momoi-options");
            panel.Add(_options);
            var row = ScreenUi.Row(panel);
            _reroll = ScreenUi.Button(row, ScreenUi.Text("momoi.ui.reroll", "다시 뽑기"), RerollPressed, name: "reroll");
            _skip = ScreenUi.Button(row, ScreenUi.Text("momoi.ui.skip", "건너뛰기"), () => Answer(new List<string>()), name: "skip");
            _confirm = ScreenUi.Button(row, ScreenUi.Text("momoi.ui.ok", "확인"), () => Answer(_picked.ToList()), primary: true, name: "ok");
            _choiceId = null;
            _optionsKey = null;
            _picked.Clear();
        }

        protected internal override void Draw()
        {
            var choice = Game?.Choice;
            if (choice == null) return;
            // 다른 선택이거나 후보가 바뀌면(다시 뽑기) 고른 표시를 지운다.
            var optionsKey = string.Join("|", choice.options.Select(o => o.id));
            if (choice.id != _choiceId || optionsKey != _optionsKey)
            {
                _choiceId = choice.id;
                _optionsKey = optionsKey;
                _picked.Clear();
            }
            var single = choice.max == 1;
            _title.text = string.IsNullOrEmpty(choice.prompt) ? ScreenUi.Text("momoi.ui.choose", "고르기") : ScreenUi.Text(choice.prompt);
            _hint.text = single ? ""
                : choice.min == choice.max ? ScreenUi.Text("momoi.ui.chooseCount", "{count}개를 고르세요", ("count", choice.min))
                : ScreenUi.Text("momoi.ui.chooseRange", "{min}~{max}개를 고르세요", ("min", choice.min), ("max", choice.max));
            _options.Clear();
            foreach (var option in choice.options)
            {
                var id = option.id;
                var button = ScreenUi.Button(_options, option.DisplayText(), () => Pick(id), name: "option-" + id);
                button.AddToClassList("momoi-option");
                // 설명 글: 후보의 detail(글 또는 텍스트 키), 비었으면 텍스트 표의 '<id>.desc'(있을 때만).
                var detail = option.DetailText();
                if (detail.Length > 0)
                {
                    var description = new Label(detail);
                    description.AddToClassList("momoi-option__desc");
                    button.Add(description);
                }
                if (_picked.Contains(id)) button.AddToClassList("momoi-option--selected");
            }
            _skip.style.display = choice.min == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            // 다시 뽑기: 프로젝트가 GameScreens.Reroll을 정했고 그 선택에 행동을 돌려줄 때만(표로 만든 선택은 Game.RerollChoice, 코드로 만든 선택은 그 행동이 CancelChoice 뒤 다시 Ask).
            _reroll.style.display = GameScreens.Reroll?.Invoke(choice) != null ? DisplayStyle.Flex : DisplayStyle.None;
            _confirm.style.display = single ? DisplayStyle.None : DisplayStyle.Flex;
            _confirm.SetEnabled(_picked.Count >= choice.min && _picked.Count <= choice.max);
        }

        void Pick(string id)
        {
            var choice = Game?.Choice;
            if (choice == null) return;
            if (choice.max == 1)
            {
                Answer(new List<string> { id });
                return;
            }
            if (!_picked.Remove(id) && _picked.Count < choice.max) _picked.Add(id);
            Draw();
        }

        void RerollPressed()
        {
            var choice = Game?.Choice;
            var action = choice == null ? null : GameScreens.Reroll?.Invoke(choice);
            if (action != null) GameScreens.Do(() => action, whileChoosing: true);
        }

        void Answer(List<string> picked)
        {
            var choice = Game?.Choice;
            if (choice == null) return;
            try { Game.Answer(choice.id, picked.Cast<object>()); }
            catch (GameFailure failure) { GameScreens.ShowFailure(failure.Message); }
        }
    }

    // 확인 팝업의 내용(GameScreens.Confirm이 만든다).
    public sealed class ConfirmRequest
    {
        public string message;
        public string yesText;
        public string noText;
        public Action yes;
        public Action no;
    }

    // 예/아니오. 뒤로(Esc)·닫기는 아니오.
    public sealed class ConfirmWindow : GameScreen
    {
        ConfirmRequest _request;
        bool _answered;

        protected internal override string[] Watch => new[] { "$momoi.confirm" };   // 플레이어 데이터가 아니다: 열 때와 언어가 바뀔 때만 그린다

        protected internal override void OnOpen()
        {
            _request = Argument as ConfirmRequest ?? new ConfirmRequest();
            _answered = false;
            var panel = ScreenUi.Panel(Root, null);
            panel.AddToClassList("momoi-confirm");
            var message = new Label(ScreenUi.Text(_request.message));
            message.AddToClassList("momoi-message");
            panel.Add(message);
            var row = ScreenUi.Row(panel);
            ScreenUi.Button(row, string.IsNullOrEmpty(_request.noText) ? ScreenUi.Text("momoi.ui.no", "아니오") : ScreenUi.Text(_request.noText), () => Finish(false), name: "no");
            ScreenUi.Button(row, string.IsNullOrEmpty(_request.yesText) ? ScreenUi.Text("momoi.ui.yes", "예") : ScreenUi.Text(_request.yesText), () => Finish(true), primary: true, name: "yes");
        }

        void Finish(bool yes)
        {
            _answered = true;
            var request = _request;
            Close();
            (yes ? request?.yes : request?.no)?.Invoke();
        }

        protected internal override void OnClose()
        {
            if (_answered) return;
            _answered = true;
            _request?.no?.Invoke();
        }
    }

    // 설정: 나눈 화면(UI 배경) — 왼쪽 = DB › 설정 항목의 분류, 오른쪽 = 고른 분류의 항목(켜기/끄기 = 토글, 숫자 = 슬라이더, 선택지 = 드롭다운, 글 = 입력칸).
    // 바꾸면 바로 GameSettings.Set. 분류가 비어 있는 항목은 '일반'.
    public sealed class SettingsWindow : GameScreen
    {
        SplitLayout _layout;
        string _category;

        protected internal override string[] Watch => new[] { "$momoi.settings" };   // 플레이어 데이터가 아니다: 열 때와 언어가 바뀔 때만 다시 만든다
        protected internal override bool WaitForPresentation => false;

        protected internal override void OnOpen()
        {
            _layout = ScreenUi.Split(Root, ScreenUi.Text("momoi.ui.settings", "설정"), Close);
            _layout.Body.AddToClassList("momoi-settings");
            _category = null;
            var reset = ScreenUi.Button(_layout.Foot, ScreenUi.Text("momoi.ui.resetAll", "기본값으로"), () =>
                GameScreens.Confirm(ScreenUi.Text("momoi.ui.resetAllAsk", "모든 설정을 기본값으로 되돌릴까요?"), () =>
                {
                    GameSettings.ResetAll();
                    Draw();
                }));
            reset.name = "reset";
            reset.AddToClassList("momoi-button--line");
        }

        protected internal override void OnClose() => GameSettings.Flush();

        protected internal override void Draw()
        {
            if (_layout == null) return;
            _layout.Nav.Clear();
            _layout.Body.Clear();
            var groups = GameSettings.All.GroupBy(s => s.category ?? "").ToList();
            if (groups.Count == 0)
            {
                _layout.FrameTitle.text = ScreenUi.Text("momoi.ui.settings", "설정");
                _layout.FrameCount.text = "";
                _layout.Body.Add(new Label(ScreenUi.Text("momoi.ui.noSettings", "설정 항목이 없습니다(DB › 설정).")));
                return;
            }
            if (_category == null || groups.All(g => g.Key != _category)) _category = groups[0].Key;
            foreach (var group in groups)
            {
                var key = group.Key;
                ScreenUi.NavItem(_layout.Nav, Name(key), null, key == _category, () =>
                {
                    _category = key;
                    Draw();
                }, "nav-" + groups.IndexOf(group));
            }
            var current = groups.First(g => g.Key == _category);
            _layout.FrameTitle.text = Name(_category);
            _layout.FrameCount.text = $"{groups.IndexOf(current) + 1} / {groups.Count}";
            var scroll = new ScrollView();
            scroll.AddToClassList("momoi-split-scroll");
            _layout.Body.Add(scroll);
            foreach (var setting in current) scroll.Add(Control(setting));
        }

        static string Name(string category) => category.Length == 0 ? ScreenUi.Text("momoi.ui.general", "일반") : ScreenUi.Text(category);

        static VisualElement Control(SettingData setting)
        {
            var id = setting.Id;
            var label = GameSettings.Label(id);
            VisualElement control;
            switch (setting.spec.kind)
            {
                case SettingKind.Toggle:
                {
                    var toggle = new Toggle(label) { value = GameSettings.Toggle(id) };
                    toggle.RegisterValueChangedCallback(e => GameSettings.Set(id, e.newValue));
                    control = toggle;
                    break;
                }
                case SettingKind.Slider:
                {
                    var spec = setting.spec;
                    var row = new VisualElement();
                    row.AddToClassList("momoi-row");
                    var slider = new Slider(label, (float)spec.min, (float)Math.Max(spec.max, spec.min)) { value = (float)GameSettings.Number(id) };
                    slider.style.flexGrow = 1;
                    var shown = new Label(Shown(setting, GameSettings.Number(id)));
                    shown.AddToClassList("momoi-value");
                    // 끄는 동안은 적용만 하고(음량이 바로 바뀐다) 파일에는 놓을 때·포커스를 잃을 때·창을 닫을 때 쓴다.
                    slider.RegisterValueChangedCallback(e =>
                    {
                        GameSettings.Set(id, (double)e.newValue, save: false);
                        shown.text = Shown(setting, GameSettings.Number(id));
                    });
                    slider.RegisterCallback<PointerCaptureOutEvent>(_ => GameSettings.Flush(), TrickleDown.TrickleDown);
                    slider.RegisterCallback<FocusOutEvent>(_ => GameSettings.Flush());
                    row.Add(slider);
                    row.Add(shown);
                    control = row;
                    break;
                }
                case SettingKind.Choice:
                {
                    var choices = GameSettings.ChoicesOf(id);
                    var current = GameSettings.Choice(id);
                    var index = Math.Max(0, choices.ToList().FindIndex(c => c.value == current));
                    var dropdown = new DropdownField(label, choices.Select(c => ScreenUi.Text(c.label)).ToList(), choices.Count == 0 ? -1 : index);
                    dropdown.RegisterValueChangedCallback(_ =>
                    {
                        if (dropdown.index >= 0 && dropdown.index < choices.Count) GameSettings.Set(id, choices[dropdown.index].value);
                    });
                    control = dropdown;
                    break;
                }
                default:
                {
                    var field = new TextField(label) { value = GameSettings.Text(id) };
                    field.RegisterCallback<FocusOutEvent>(_ => GameSettings.Set(id, field.value));
                    control = field;
                    break;
                }
            }
            control.AddToClassList("momoi-setting");
            return control;
        }

        // 0~1 음량은 %, 그 밖에는 숫자.
        static string Shown(SettingData setting, double value) =>
            setting.spec.min == 0 && setting.spec.max == 1 ? $"{GameNumbers.Round(value * 100)}%" : value.ToString("0.##", CultureInfo.InvariantCulture);
    }

    // 슬롯 화면의 내용(GameScreens.Open(GameScreens.Slots, new SlotsRequest { … })). 비우면 슬롯 "1"·"2"·"3".
    public sealed class SlotsRequest
    {
        public int count = 3;
        // 슬롯 이름(비우면 "1" … count). 이름은 폴더 이름이 된다.
        public List<string> names;
        // 고른 뒤 할 일(슬롯은 이미 바뀌어 있다). 비우면 화면만 닫는다.
        public Action<string> picked;
        public bool allowDelete = true;
    }

    // 세이브 슬롯: 나눈 화면(UI 배경) — 왼쪽 = 슬롯 목록(이름 + 요약), 오른쪽 = 고른 슬롯의 요약(GBibleRuntime.SlotSummary) · 플레이 시간 · 저장한 때 +
    // '이 슬롯으로'(그 슬롯으로 바꾼다) · '지우기'(확인을 거친다 — 지금 슬롯 · 빈 슬롯은 지우지 않는다). 처음 고른 줄은 지금 슬롯.
    public sealed class SlotsWindow : GameScreen
    {
        SplitLayout _layout;
        SlotsRequest _request;
        string _selected;

        protected internal override string[] Watch => new[] { "$momoi.slots" };   // 열 때와 언어가 바뀔 때만 다시 만든다
        protected internal override bool WaitForPresentation => false;

        protected internal override void OnOpen()
        {
            _request = Argument as SlotsRequest ?? new SlotsRequest();
            _layout = ScreenUi.Split(Root, ScreenUi.Text("momoi.ui.slots", "세이브 슬롯"), Close);
            _layout.Body.AddToClassList("momoi-slots");
            _selected = null;
        }

        protected internal override void Draw()
        {
            if (_layout == null) return;
            _layout.Nav.Clear();
            _layout.Body.Clear();
            _layout.Foot.Clear();
            var names = new List<string>();
            for (int i = 0; i < Math.Max(1, _request.count); i++)
                names.Add(_request.names != null && i < _request.names.Count ? _request.names[i] : (i + 1).ToString(CultureInfo.InvariantCulture));
            if (_selected == null || !names.Contains(_selected)) _selected = names.Contains(GBibleRuntime.Slot) ? GBibleRuntime.Slot : names[0];

            foreach (var name in names)
            {
                var info = GBibleRuntime.SlotInfoOf(name);
                var sub = info.IsEmpty ? ScreenUi.Text("momoi.ui.emptySlotShort", "빈 슬롯") : info.Summary;
                if (name == GBibleRuntime.Slot) sub = ScreenUi.Text("momoi.ui.currentSlot", "지금 슬롯") + (string.IsNullOrEmpty(sub) ? "" : " · " + sub);
                var item = ScreenUi.NavItem(_layout.Nav, SlotName(name), sub, name == _selected, () =>
                {
                    _selected = name;
                    Draw();
                }, "slot-" + name);
                if (name == GBibleRuntime.Slot) item.AddToClassList("momoi-nav-item--current");
            }

            var selected = GBibleRuntime.SlotInfoOf(_selected);
            var isCurrent = _selected == GBibleRuntime.Slot;
            _layout.FrameTitle.text = SlotName(_selected);
            _layout.FrameCount.text = $"{names.IndexOf(_selected) + 1} / {names.Count}";
            var summary = new Label(selected.IsEmpty ? ScreenUi.Text("momoi.ui.emptySlotShort", "빈 슬롯") : string.IsNullOrEmpty(selected.Summary) ? SlotName(_selected) : selected.Summary);
            summary.AddToClassList("momoi-slot-summary");
            _layout.Body.Add(summary);
            if (selected.IsEmpty)
                Fact(ScreenUi.Text("momoi.ui.slotState", "상태"), ScreenUi.Text("momoi.ui.notSavedYet", "아직 저장하지 않았습니다"));
            else
            {
                // 지금 슬롯의 플레이 시간은 저장된 값이 아니라 지금까지(저장 뒤에 흐른 시간 포함).
                var playTime = isCurrent ? Math.Max(selected.PlayTime, GBibleRuntime.PlayTime) : selected.PlayTime;
                Fact(ScreenUi.Text("momoi.ui.playTime", "플레이 시간"), ScreenUi.Duration(playTime));
                if (selected.SavedAt != default) Fact(ScreenUi.Text("momoi.ui.savedAt", "저장한 때"), selected.SavedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
            }

            var target = _selected;
            if (_request.allowDelete && !selected.IsEmpty && !isCurrent)
            {
                var delete = ScreenUi.Button(_layout.Foot, ScreenUi.Text("momoi.ui.delete", "지우기"), () =>
                    GameScreens.Confirm(ScreenUi.Text("momoi.ui.deleteSlotAsk", "슬롯 {slot}을(를) 지울까요?", ("slot", target)), () =>
                    {
                        GBibleRuntime.DeleteSlot(target);
                        Draw();
                    }));
                delete.name = "delete";
                delete.AddToClassList("momoi-button--line");
            }
            var use = ScreenUi.Button(_layout.Foot, ScreenUi.Text("momoi.ui.useSlot", "이 슬롯으로"), () => Pick(target));
            use.name = "use";
            use.AddToClassList("momoi-button--light");
        }

        static string SlotName(string name) => ScreenUi.Text("momoi.ui.slotName", "슬롯 {slot}", ("slot", name));

        void Fact(string name, string value)
        {
            var row = new VisualElement();
            row.AddToClassList("momoi-slot-fact");
            var nameLabel = new Label(name);
            nameLabel.AddToClassList("momoi-slot-fact-name");
            row.Add(nameLabel);
            var valueLabel = new Label(value);
            valueLabel.AddToClassList("momoi-slot-fact-value");
            row.Add(valueLabel);
            _layout.Body.Add(row);
        }

        void Pick(string name)
        {
            if (name != GBibleRuntime.Slot) GBibleRuntime.UseSlot(name);
            var picked = _request?.picked;
            Close();
            picked?.Invoke(name);
        }
    }

    // 일시정지: 계속하기 · 설정 · 타이틀로(GameScreens.QuitToTitle이 있을 때) · 게임 종료. 열린 동안 게임 시간이 멈춘다.
    public sealed class PauseWindow : GameScreen
    {
        protected internal override string[] Watch => new[] { "$momoi.pause" };

        protected internal override void OnOpen()
        {
            var panel = ScreenUi.Panel(Root, ScreenUi.Text("momoi.ui.pause", "일시정지"));
            panel.AddToClassList("momoi-pause");
            ScreenUi.Button(panel, ScreenUi.Text("momoi.ui.resume", "계속하기"), Close, primary: true, name: "resume");
            ScreenUi.Button(panel, ScreenUi.Text("momoi.ui.settings", "설정"), () => GameScreens.Open(GameScreens.Settings), name: "settings");
            if (GameScreens.QuitToTitle != null)
                ScreenUi.Button(panel, ScreenUi.Text("momoi.ui.toTitle", "타이틀로"), () =>
                {
                    var toTitle = GameScreens.QuitToTitle;
                    Close();
                    toTitle?.Invoke();
                }, name: "toTitle");
            ScreenUi.Button(panel, ScreenUi.Text("momoi.ui.quit", "게임 종료"), GameScreens.Quit, name: "quit");
        }
    }
}
