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
            // 모양은 대화 화면 USS의 story-ch-full(어두운 막) · story-ch-column(세로 줄)이 정한다.
            var column = new VisualElement { name = "choice-column" };
            Fill(column);
            column.AddToClassList("story-ch-full");
            column.AddToClassList("story-ch-column");
            ChoiceUi.Prompt(column, view.Prompt, "kit-t-title");
            foreach (var choice in view.Choices) column.Add(view.Button(choice));   // 고른 버튼 모양 그대로(잠김 · 비용 표시 포함)
            view.Layer.Add(column);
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
