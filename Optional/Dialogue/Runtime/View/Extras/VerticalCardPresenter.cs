using UnityEngine;
using UnityEngine.UIElements;

namespace GBible.Dialogue
{
    // 세로 카드: 화면 가운데에 큰 카드(지금 버튼 모양)를 세로로 쌓는다. 물음 글은 카드 위에.
    [StoryEnumValue(typeof(ChoicePresentation), 100, "세로 카드")]
    public sealed class VerticalCardPresenter : IChoicePresenter
    {
        public bool HidesDialogue => true;      // 카드가 가운데를 차지하니 글상자는 숨기고 물음을 위에 띄운다

        public void Show(ChoiceView view)
        {
            var shade = new VisualElement { pickingMode = PickingMode.Ignore };
            Fill(shade);
            shade.style.backgroundColor = new Color(0f, 0f, 0f, 0.35f);
            view.Layer.Add(shade);

            var column = new VisualElement { pickingMode = PickingMode.Ignore };
            Fill(column);
            column.style.flexDirection = FlexDirection.Column;
            column.style.justifyContent = Justify.Center;
            column.style.alignItems = Align.Center;
            view.Layer.Add(column);

            var prompt = view.Prompt;
            if (!string.IsNullOrEmpty(prompt))
            {
                var title = new Label(prompt) { pickingMode = PickingMode.Ignore };
                title.style.color = Color.white;
                title.style.fontSize = 30;
                title.style.unityTextAlign = TextAnchor.MiddleCenter;
                title.style.whiteSpace = WhiteSpace.Normal;
                title.style.width = Length.Percent(60);
                title.style.marginBottom = 24;
                column.Add(title);
            }

            foreach (var choice in view.Choices)
            {
                var card = view.Button(choice);                 // 고른 버튼 모양 그대로(잠김 · 비용 표시 포함)
                card.style.width = Length.Percent(46);
                card.style.minHeight = Length.Percent(11);
                card.style.flexShrink = 1;
                card.style.marginTop = 8;
                card.style.marginBottom = 8;
                card.style.justifyContent = Justify.Center;
                column.Add(card);
            }
        }

        public void Tick(ChoiceView view, float deltaTime) { }

        static void Fill(VisualElement e)
        {
            e.style.position = Position.Absolute;
            e.style.left = 0;
            e.style.right = 0;
            e.style.top = 0;
            e.style.bottom = 0;
        }
    }
}
