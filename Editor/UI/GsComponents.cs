using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace GBible.EditorTools.UI
{
    public enum GsButtonKind
    {
        Default,
        Primary,
        Ghost,
    }

    // Unity 기본 버튼 모양을 쓰지 않는 자체 버튼.
    public sealed class GsButton : VisualElement
    {
        readonly Label _label;

        public GsButton(string text, Action onClick, GsButtonKind kind = GsButtonKind.Default)
        {
            AddToClassList("gs-button");
            if (kind == GsButtonKind.Primary) AddToClassList("gs-button--primary");
            if (kind == GsButtonKind.Ghost) AddToClassList("gs-button--ghost");
            _label = new Label(text);
            Add(_label);
            // 비활성화는 VisualElement.SetEnabled로 한다(:disabled 스타일 적용, 클릭 차단).
            this.AddManipulator(new Clickable(() => onClick?.Invoke()));
        }

        public string Text
        {
            get => _label.text;
            set => _label.text = value;
        }
    }

    public enum GsNoticeKind
    {
        Info,
        Ok,
        Warning,
        Error,
    }

    public sealed class GsNotice : VisualElement
    {
        public GsNotice(string text, GsNoticeKind kind)
        {
            AddToClassList("gs-notice");
            if (kind == GsNoticeKind.Error) AddToClassList("gs-notice--error");
            if (kind == GsNoticeKind.Warning) AddToClassList("gs-notice--warning");
            if (kind == GsNoticeKind.Ok) AddToClassList("gs-notice--ok");
            var label = Gs.Label(text, "gs-grow");
            if (kind == GsNoticeKind.Info) label.AddToClassList("gs-text-2");
            Add(label);
        }
    }

    // 켜짐·꺼짐을 보여 주는 작은 스위치(보이기만 한다. 누르는 동작은 이것을 담은 줄이 맡는다).
    public sealed class GsSwitch : VisualElement
    {
        public GsSwitch(bool on)
        {
            AddToClassList("gs-switch");
            pickingMode = PickingMode.Ignore;
            var knob = new VisualElement();
            knob.AddToClassList("gs-switch__knob");
            knob.pickingMode = PickingMode.Ignore;
            Add(knob);
            Set(on);
        }

        public bool On { get; private set; }

        public void Set(bool on)
        {
            On = on;
            EnableInClassList("gs-switch--on", on);
        }
    }
}
