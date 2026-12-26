using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace GBible.EditorTools.UI
{
    // 창 위에 뜨는 패널. 바깥 클릭·Esc는 닫기 요청으로 전달한다(저장 안 된 변경 확인 등은 요청 처리 쪽 몫).
    public sealed class GsModal : VisualElement
    {
        readonly VisualElement _content;
        bool _closing;

        public event Action Closed;
        public Action RequestClose;

        GsModal(VisualElement content)
        {
            AddToClassList("gs-modal");
            AddToClassList("gs-modal--hidden");
            focusable = true;
            _content = content;
            _content.AddToClassList("gs-modal__content");
            Add(_content);
            RequestClose = Close;

            RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.target == this) RequestClose?.Invoke();
            });
            RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode != KeyCode.Escape) return;
                e.StopPropagation();
                RequestClose?.Invoke();
            });
        }

        public VisualElement Content => _content;

        // host는 디자인 시스템이 적용된 창 루트(gs-root)여야 토큰 색이 적용된다.
        public static GsModal Show(VisualElement host, VisualElement content)
        {
            var modal = new GsModal(content);
            host.Add(modal);
            modal.schedule.Execute(() =>
            {
                modal.RemoveFromClassList("gs-modal--hidden");
                modal.Focus();
            }).StartingIn(16);
            return modal;
        }

        public void Close()
        {
            if (_closing) return;
            _closing = true;
            AddToClassList("gs-modal--hidden");
            schedule.Execute(RemoveFromHierarchy).StartingIn(200);
            Closed?.Invoke();
        }
    }
}
