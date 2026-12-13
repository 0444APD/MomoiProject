// 제목 + 입력 칸 한 묶음 — 이 프로젝트 에디터 도구의 입력 칸은 모두 이 모양을 쓴다.
//   비어 있으면 칸 안에 무엇을 적는 칸인지 옅게 적혀 있고, 적으려고 누르면 칸(테두리)이 강조되고, 글이 적히기 시작하면 제목이 글 위에 작게 뜬다.
// TitledField = 글 · 숫자 칸, TitledSwitch = 켜고 끄는 줄(상자 없이 제목 + 오른쪽 스위치 — 자리는 입력 칸과 같다), ActionField = 입력 칸 + 행동 고르기 + 실행 한 묶음.
using System;
using System.Collections.Generic;
using UnityEditor;
using GBible.EditorTools.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace GBible.Dialogue
{
    public sealed class TitledField : VisualElement
    {
        public const string Class = "sm-field";

        readonly Label _title;
        // 강조할 틀(보통은 자기 자신, 묶음 안에 들어가면 그 묶음).
        VisualElement _box;
        readonly TextField _input;

        public TextField Input => _input;
        public string Title => _title.text;

        // changed: delayed면 Enter · 칸을 떠날 때, 아니면 글자마다. suffix: 값 뒤에 옅게 붙는 글("/ 3").
        public TitledField(string title, string value, Action<string> changed = null, bool delayed = true, string suffix = "")
        {
            AddToClassList(Class);
            Frame(this);
            _box = this;

            _title = Caption(title);
            Add(_title);

            var row = Gs.Row();
            row.style.alignItems = Align.Center;
            _input = new TextField { value = value ?? "", isDelayed = delayed };
            _input.textEdition.placeholder = title;
            _input.style.flexGrow = 1;
            _input.style.flexShrink = 1;
            _input.style.minWidth = 24;
            _input.style.marginLeft = _input.style.marginRight = _input.style.marginTop = _input.style.marginBottom = 0;
            // 안쪽 입력 칸의 테두리 · 바탕은 지운다(틀이 대신한다).
            var inner = _input.Q(className: "unity-base-text-field__input") ?? _input.Q(className: "unity-text-field__input");
            if (inner != null)
            {
                inner.style.backgroundColor = new Color(0, 0, 0, 0);
                inner.style.borderLeftWidth = inner.style.borderRightWidth = inner.style.borderTopWidth = inner.style.borderBottomWidth = 0;
                inner.style.paddingLeft = inner.style.paddingRight = inner.style.paddingTop = inner.style.paddingBottom = 0;
                inner.style.fontSize = 13;
            }
            row.Add(_input);
            if (!string.IsNullOrEmpty(suffix))
            {
                var rest = Gs.Label(suffix);
                rest.style.fontSize = 12;
                rest.style.marginLeft = 6;
                rest.style.color = Gs.WithAlpha(Gs.Text, 0.5f);
                rest.style.flexShrink = 0;
                row.Add(rest);
            }
            Add(row);

            ShowTitle(_input.value.Length > 0);
            _input.RegisterCallback<FocusInEvent>(_ => Highlight(_box, _title, true));
            _input.RegisterCallback<FocusOutEvent>(_ => Highlight(_box, _title, false));
            _input.RegisterCallback<InputEvent>(e => ShowTitle(!string.IsNullOrEmpty(e.newData)));
            _input.RegisterValueChangedCallback(change =>
            {
                ShowTitle(change.newValue.Length > 0);
                changed?.Invoke(change.newValue);
            });
            // 칸을 누른 것이 바깥(카드 고르기 등)으로 번지지 않게.
            RegisterCallback<ClickEvent>(e => e.StopPropagation());
        }

        // 값 글자의 색(원본과 달라진 값은 강조색).
        public void Tint(Color color)
        {
            _input.style.color = color;
        }

        // 값을 바꾼다(changed는 부르지 않는다).
        public void Set(string value)
        {
            _input.SetValueWithoutNotify(value ?? "");
            ShowTitle(_input.value.Length > 0);
        }

        // 보기만 하는 칸(고칠 수 없는 값): 적을 수 없고 흐리게 보인다.
        public void Lock()
        {
            _input.isReadOnly = true;
            _input.focusable = false;
            style.opacity = 0.55f;
        }

        // 묶음(ActionField) 안에 들어간다: 자기 테두리는 지우고, 적으려고 누르면 묶음이 강조된다.
        public void Embed(VisualElement group)
        {
            _box = group;
            style.borderLeftWidth = style.borderRightWidth = style.borderTopWidth = style.borderBottomWidth = 0;
        }

        void ShowTitle(bool show) => _title.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;

        // ── 틀(TitledSwitch와 함께 쓴다) ─────────────────────────

        internal static void Frame(VisualElement box)
        {
            box.style.paddingLeft = box.style.paddingRight = 10;
            box.style.paddingTop = 4;
            box.style.paddingBottom = 5;
            box.style.minHeight = 42;
            box.style.justifyContent = Justify.Center;
            // 안은 채우지 않고 테두리로만 나눈다(시험).
            box.style.borderLeftWidth = box.style.borderRightWidth = box.style.borderTopWidth = box.style.borderBottomWidth = 1;
            box.style.borderTopLeftRadius = box.style.borderTopRightRadius = box.style.borderBottomLeftRadius = box.style.borderBottomRightRadius = 6;
            Highlight(box, null, false);
        }

        internal static Label Caption(string title)
        {
            var label = Gs.Label(title);
            label.style.fontSize = 10;
            label.style.color = Gs.WithAlpha(Gs.Text, 0.5f);
            label.style.marginBottom = 1;
            return label;
        }

        internal static void Highlight(VisualElement box, Label title, bool on)
        {
            var color = on ? Gs.Accent : Gs.WithAlpha(Gs.Text, 0.2f);
            box.style.borderLeftColor = box.style.borderRightColor = box.style.borderTopColor = box.style.borderBottomColor = color;
            if (title != null) title.style.color = on ? Gs.Accent : Gs.WithAlpha(Gs.Text, 0.5f);
        }
    }

    // 켜고 끄는 값: 상자에 넣지 않는다 — 왼쪽에 제목, 오른쪽 끝에 스위치(켜짐 · 꺼짐 글은 적지 않는다 — 제목과 스위치로 보인다).
    // 한 칸이 차지하는 자리(안쪽 여백 · 높이)는 입력 칸과 같다. 누르면 뒤집는다.
    public sealed class TitledSwitch : VisualElement
    {
        public TitledSwitch(string title, bool on, Action<bool> changed = null)
        {
            AddToClassList(TitledField.Class);
            TitledField.Frame(this);
            // 테두리는 자리만 차지하고 보이지 않는다.
            var none = new Color(0, 0, 0, 0);
            style.borderLeftColor = style.borderRightColor = style.borderTopColor = style.borderBottomColor = none;
            style.flexDirection = FlexDirection.Row;
            style.alignItems = Align.Center;
            style.justifyContent = Justify.SpaceBetween;

            var text = Gs.Label(title);
            text.style.fontSize = 13;
            text.style.flexShrink = 1;
            text.style.whiteSpace = WhiteSpace.Normal;
            Add(text);
            var toggle = new GsSwitch(on);
            toggle.style.flexShrink = 0;
            toggle.style.marginLeft = 12;
            Add(toggle);
            RegisterCallback<ClickEvent>(e =>
            {
                e.StopPropagation();
                changed?.Invoke(!on);
            });
        }
    }

    // 행동이 여럿 엮인 한 묶음: 한 테두리 안에 [제목 · 값 | 행동 ▾ | 실행].
    // 행동은 가운데 칸을 눌러 목록에서 고르고, 오른쪽 버튼이 고른 행동을 부른다. 행동이 하나뿐이면 [제목 · 값 | 행동 이름].
    // 입력 칸 없이도 쓴다(field = null): [제목 · 고른 것 ▾ | 실행] — 고를 것의 수가 그때그때 다른 버튼 묶음(노드의 결과 등).
    public sealed class ActionField : VisualElement
    {
        public const string Class = "sm-action-field";

        int _picked;

        // actions: 행동 이름들. picked: 처음 고른 것. pick: 고른 것이 바뀔 때. run: 실행할 때(고른 번호). enabled · tip: 그 행동을 부를 수 있는지 · 설명.
        // title: 입력 칸이 없을 때 고르는 칸 위에 작게 적는 제목.
        public ActionField(TitledField field, IReadOnlyList<string> actions, int picked, Action<int> pick, Action<int> run,
            Func<int, bool> enabled = null, Func<int, string> tip = null, string runLabel = "실행", string title = "")
        {
            AddToClassList(Class);
            _picked = Mathf.Clamp(picked, 0, Mathf.Max(0, actions.Count - 1));
            style.flexDirection = FlexDirection.Row;
            style.alignItems = Align.Stretch;
            style.minHeight = 42;
            style.borderLeftWidth = style.borderRightWidth = style.borderTopWidth = style.borderBottomWidth = 1;
            style.borderTopLeftRadius = style.borderTopRightRadius = style.borderBottomLeftRadius = style.borderBottomRightRadius = 6;
            style.overflow = Overflow.Hidden;
            TitledField.Highlight(this, null, false);

            if (field != null)
            {
                field.Embed(this);
                field.style.flexGrow = 1;
                field.style.flexShrink = 1;
                field.style.flexBasis = 0;
                Add(field);
            }

            var single = actions.Count == 1;
            Label chosen = null;
            Label go = null;
            void Sync()
            {
                if (chosen != null) chosen.text = field != null ? actions[_picked] + "  ▾" : actions[_picked];
                var can = enabled == null || enabled(_picked);
                go.parent.style.opacity = can ? 1f : 0.4f;
                go.parent.tooltip = tip != null ? tip(_picked) : "";
            }

            if (!single || field == null)
            {
                if (field != null) Add(Divider());
                var choose = Part(out chosen);
                chosen.style.color = Gs.WithAlpha(Gs.Text, 0.9f);
                if (field == null)
                {
                    // 고르는 칸이 앞자리: 작은 제목 아래에 고른 것, 오른쪽 끝에 ▾.
                    choose.style.flexGrow = 1;
                    choose.style.flexShrink = 1;
                    choose.style.flexDirection = FlexDirection.Row;
                    choose.style.alignItems = Align.Center;
                    choose.style.justifyContent = Justify.SpaceBetween;
                    choose.style.paddingLeft = choose.style.paddingRight = 10;
                    var texts = new VisualElement();
                    texts.style.flexShrink = 1;
                    if (title.Length > 0) texts.Add(TitledField.Caption(title));
                    chosen.RemoveFromHierarchy();
                    texts.Add(chosen);
                    choose.Add(texts);
                    var arrow = Gs.Label(single ? "" : "▾");
                    arrow.style.fontSize = 13;
                    arrow.style.marginLeft = 10;
                    arrow.style.color = Gs.WithAlpha(Gs.Text, 0.6f);
                    choose.Add(arrow);
                }
                choose.tooltip = single ? "" : "눌러서 고릅니다.";
                choose.RegisterCallback<ClickEvent>(e =>
                {
                    e.StopPropagation();
                    if (actions.Count < 2) return;
                    var menu = new GenericMenu();
                    for (int i = 0; i < actions.Count; i++)
                    {
                        var index = i;
                        menu.AddItem(new GUIContent(actions[i]), i == _picked, () =>
                        {
                            _picked = index;
                            pick?.Invoke(index);
                            Sync();
                        });
                    }
                    menu.DropDown(choose.worldBound);
                });
                Add(choose);
            }

            Add(Divider());
            var trigger = Part(out go);
            go.text = single && field != null ? actions[0] : runLabel;
            go.style.color = Gs.Accent;
            go.style.unityFontStyleAndWeight = FontStyle.Bold;
            trigger.RegisterCallback<ClickEvent>(e =>
            {
                e.StopPropagation();
                if (enabled == null || enabled(_picked)) run?.Invoke(_picked);
            });
            Add(trigger);
            Sync();
            RegisterCallback<ClickEvent>(e => e.StopPropagation());
        }

        public int Picked => _picked;

        static VisualElement Divider()
        {
            var line = new VisualElement();
            line.style.width = 1;
            line.style.flexShrink = 0;
            line.style.backgroundColor = Gs.WithAlpha(Gs.Text, 0.2f);
            return line;
        }

        // 묶음 안의 누르는 칸 하나(행동 고르기 · 실행). 올리면 바탕이 옅게 뜬다.
        static VisualElement Part(out Label label)
        {
            var part = new VisualElement();
            part.style.flexShrink = 0;
            part.style.justifyContent = Justify.Center;
            part.style.paddingLeft = part.style.paddingRight = 14;
            label = Gs.Label("");
            label.style.fontSize = 13;
            label.style.whiteSpace = WhiteSpace.NoWrap;
            part.Add(label);
            part.RegisterCallback<MouseEnterEvent>(_ => part.style.backgroundColor = Gs.WithAlpha(Gs.Text, 0.08f));
            part.RegisterCallback<MouseLeaveEvent>(_ => part.style.backgroundColor = new Color(0, 0, 0, 0));
            return part;
        }
    }
}
