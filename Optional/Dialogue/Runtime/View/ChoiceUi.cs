// 선택지 틀: 선택 노드의 '표시 방식'(presentation)과 '버튼 모양'(look)을 갈아 끼운다.
//   표시 방식 = IChoicePresenter — 고를 것들을 어디에 어떻게 늘어놓나(글 목록 · 화면 가득한 버튼 · 무대 위의 것).
//   버튼 모양 = IChoiceLook — 고를 것 하나의 버튼을 만든다(글 · 그림 · 모양).
//   새 방식 · 모양(열린 목록 — Modules/Dialogue-Extend.md): IChoicePresenter · IChoiceLook을 구현한 클래스에 [StoryEnumValue(typeof(ChoicePresentation 또는 ChoiceLook), 100부터, "이름")].
//   등록 코드 · enum 수정 없이 노드의 고르기 칸에 뜨고, 그 값을 고른 선택 노드에서 불린다(새 방식의 기본 모양은 글).
//   방식마다의 기본 모양: ChoiceUi.DefaultLooks[방식]. 노드의 모양이 '방식의 기본'이면 이것.
// 대화 화면(DialogueScreen)이 고르는 동안 Show → 매 프레임 Tick → 끝나면 층을 비운다. 고르면 ChoiceView.Pick(고를 것).
// 잠긴 것(조건 · 비용)은 흐리게 보이고 누를 수 없으며, 왜 잠겼는지 한 줄(비용이면 무엇이 얼마).
using System;
using System.Collections.Generic;
using GBible;
using UnityEngine;
using UnityEngine.UIElements;

namespace GBible.Dialogue
{
    // 고르기 한 번의 재료.
    public sealed class ChoiceView
    {
        // 그릴 층(대화 화면 전체를 덮는 칸, 눌림은 그린 것만 받는다).
        public VisualElement Layer;
        public ChoiceNode Node;
        public IReadOnlyList<StoryChoice> Choices;
        // 함께 보일 글(번역된 것, 없으면 빈 값).
        public string Prompt;
        // 이 고르기의 버튼 모양(노드 값 · 방식의 기본을 푼 것).
        public ChoiceLook Look;
        // 무대(무대 위 대상의 화면 자리 — 없으면 null).
        public StoryStage Stage;
        // 고른다(잠긴 것은 화면이 막는다).
        public Action<StoryChoice> Pick;

        // 고를 것 하나의 버튼(모양 틀로). small: 무대 위 꼬리표처럼 작게.
        public Button Button(StoryChoice choice, bool small = false, ChoiceLook? look = null) =>
            ChoiceUi.MakeButton(choice, look ?? Look, small, Pick);
    }

    public interface IChoicePresenter
    {
        // 대화 글상자를 숨기나(화면 가득한 방식처럼 그 자체가 장면일 때).
        bool HidesDialogue { get; }
        void Show(ChoiceView view);
        // 매 프레임(무대 위 자리를 따라가는 방식). 실제 시간 초.
        void Tick(ChoiceView view, float deltaTime);
    }

    public interface IChoiceLook
    {
        // 버튼 하나(이름 "choice", 누르면 pick). 잠김 · 비용 줄은 ChoiceUi.AddLockNote로.
        Button Make(StoryChoice choice, bool small, Action<StoryChoice> pick);
    }

#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class ChoiceUi
    {
        public static readonly Dictionary<ChoicePresentation, IChoicePresenter> Presenters = new Dictionary<ChoicePresentation, IChoicePresenter>
        {
            [ChoicePresentation.TextList] = new TextListPresenter(),
            [ChoicePresentation.FullScreenButtons] = new FullScreenPresenter(),
            [ChoicePresentation.StageTargets] = new StageTargetPresenter(),
        };

        public static readonly Dictionary<ChoiceLook, IChoiceLook> Looks = new Dictionary<ChoiceLook, IChoiceLook>
        {
            [ChoiceLook.Text] = new TextLook(),
            [ChoiceLook.Sprite] = new SpriteLook(),
            [ChoiceLook.Shape] = new ShapeLook(),
        };

        // 방식마다의 기본 모양.
        public static readonly Dictionary<ChoicePresentation, ChoiceLook> DefaultLooks = new Dictionary<ChoicePresentation, ChoiceLook>
        {
            [ChoicePresentation.TextList] = ChoiceLook.Text,
            [ChoicePresentation.FullScreenButtons] = ChoiceLook.Shape,
            [ChoicePresentation.StageTargets] = ChoiceLook.Shape,
        };

        public static IChoicePresenter PresenterOf(ChoiceNode node)
        {
            if (node == null) return Presenters[ChoicePresentation.TextList];
            if (Presenters.TryGetValue(node.presentation, out var presenter)) return presenter;
            return StoryEnums.Instance<IChoicePresenter>(typeof(ChoicePresentation), (int)node.presentation) ?? Presenters[ChoicePresentation.TextList];
        }

        public static ChoiceLook LookOf(ChoiceNode node)
        {
            if (node == null) return ChoiceLook.Text;
            if (node.look != ChoiceLook.Default) return node.look;
            return DefaultLooks.TryGetValue(node.presentation, out var look) ? look : ChoiceLook.Text;
        }

        public static Button MakeButton(StoryChoice choice, ChoiceLook look, bool small, Action<StoryChoice> pick)
        {
            if (!Looks.TryGetValue(look, out var maker)) maker = StoryEnums.Instance<IChoiceLook>(typeof(ChoiceLook), (int)look) ?? Looks[ChoiceLook.Text];
            return maker.Make(choice, small, pick);
        }

        // 버튼의 뼈대: 이름 "choice", 포커스 없음(바탕 층 화면 — 스페이스가 버튼을 누르지 않게), 잠기면 꺼짐.
        public static Button NewButton(StoryChoice choice, Action<StoryChoice> pick, params string[] classes)
        {
            var button = new Button { name = "choice", focusable = false, text = "" };
            button.AddToClassList("story-ch-btn");
            foreach (var name in classes) button.AddToClassList(name);
            button.clicked += () =>
            {
                if (choice.Enabled) pick?.Invoke(choice);
            };
            button.SetEnabled(choice.Enabled);
            return button;
        }

        public static Label AddLabel(VisualElement parent, string text)
        {
            var label = new Label(text ?? "") { pickingMode = PickingMode.Ignore };
            label.AddToClassList("story-ch-label");
            parent.Add(label);
            return label;
        }

        // 잠긴 까닭 한 줄(비용이면 '용기 2 필요', 조건이면 '잠김').
        public static void AddLockNote(VisualElement parent, StoryChoice choice)
        {
            if (choice.Enabled) return;
            var note = new Label(LockText(choice)) { pickingMode = PickingMode.Ignore };
            note.AddToClassList("story-ch-note");
            parent.Add(note);
        }

        public static string LockText(StoryChoice choice)
        {
            if (choice.Lock != ChoiceLock.Cost || choice.Option.costs == null || choice.Option.costs.Count == 0) return ScreenUi.Text("momoi.dialogue.locked", "잠김");
            var parts = new List<string>();
            foreach (var cost in choice.Option.costs)
                parts.Add(ScreenUi.Text("momoi.dialogue.cost", "{value} {amount} 필요", ("value", Texts.NameOf(cost.value)), ("amount", cost.amount)));
            return string.Join(" · ", parts);
        }

        public static Label Prompt(VisualElement parent, string text, params string[] classes)
        {
            if (string.IsNullOrEmpty(text)) return null;
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("story-ch-prompt");
            foreach (var name in classes) label.AddToClassList(name);
            parent.Add(label);
            return label;
        }
    }

    // ── 버튼 모양 ──────────────────────────────────────────

    // 글: 어두운 띠에 글 한 줄(지나가면 모래색).
    public sealed class TextLook : IChoiceLook
    {
        public Button Make(StoryChoice choice, bool small, Action<StoryChoice> pick)
        {
            var button = ChoiceUi.NewButton(choice, pick, "story-ch-text");
            ChoiceUi.AddLabel(button, choice.Text);
            ChoiceUi.AddLockNote(button, choice);
            return button;
        }
    }

    // 모양: 둥근 카드(작게면 알약 꼬리표).
    public sealed class ShapeLook : IChoiceLook
    {
        public Button Make(StoryChoice choice, bool small, Action<StoryChoice> pick)
        {
            var button = small ? ChoiceUi.NewButton(choice, pick, "story-ch-shape", "story-ch-shape--small") : ChoiceUi.NewButton(choice, pick, "story-ch-shape");
            ChoiceUi.AddLabel(button, choice.Text);
            if (!small) ChoiceUi.AddLockNote(button, choice);
            return button;
        }
    }

    // 그림: 고를 것의 그림(ChoiceOption.sprite) + 아래 글. 그림이 없으면 글 모양으로.
    public sealed class SpriteLook : IChoiceLook
    {
        public Button Make(StoryChoice choice, bool small, Action<StoryChoice> pick)
        {
            var sprite = choice.Option?.sprite;
            if (sprite == null) return ChoiceUi.Looks[ChoiceLook.Text].Make(choice, small, pick);
            var button = small ? ChoiceUi.NewButton(choice, pick, "story-ch-sprite", "story-ch-sprite--small") : ChoiceUi.NewButton(choice, pick, "story-ch-sprite");
            var art = new VisualElement { pickingMode = PickingMode.Ignore };
            art.AddToClassList("story-ch-sprite-art");
            art.style.backgroundImage = new StyleBackground(sprite);
            button.Add(art);
            ChoiceUi.AddLabel(button, choice.Text);
            ChoiceUi.AddLockNote(button, choice);
            return button;
        }
    }

    // ── 표시 방식 ──────────────────────────────────────────

    // 대사 글 목록: 글상자 위에 세로로(물음 글이 있으면 그 위에).
    public sealed class TextListPresenter : IChoicePresenter
    {
        public bool HidesDialogue => false;

        public void Show(ChoiceView view)
        {
            var list = new VisualElement { name = "choice-list", pickingMode = PickingMode.Ignore };
            list.AddToClassList("story-ch-list");
            ChoiceUi.Prompt(list, view.Prompt, "kit-t-title");
            // 그림 버튼은 가로 한 줄로(세로로 쌓으면 화면 위로 넘친다), 그림이 없어 글이 된 것은 그 아래 목록으로.
            VisualElement row = null;
            foreach (var choice in view.Choices)
            {
                var button = view.Button(choice);
                if (!button.ClassListContains("story-ch-sprite"))
                {
                    list.Add(button);
                    continue;
                }
                if (row == null)
                {
                    row = new VisualElement { pickingMode = PickingMode.Ignore };
                    row.AddToClassList("story-ch-row");
                    row.AddToClassList("story-ch-row--tiles");
                    list.Add(row);
                }
                row.Add(button);
            }
            view.Layer.Add(list);
        }

        public void Tick(ChoiceView view, float deltaTime)
        {
        }
    }

    // 화면 가득한 버튼: 어둡게 덮고 가운데에 물음 + 큰 버튼 한 줄.
    public sealed class FullScreenPresenter : IChoicePresenter
    {
        public bool HidesDialogue => true;

        public void Show(ChoiceView view)
        {
            var full = new VisualElement { name = "choice-full" };
            full.style.position = Position.Absolute;
            full.style.left = full.style.top = full.style.right = full.style.bottom = 0;
            full.AddToClassList("story-ch-full");
            ChoiceUi.Prompt(full, view.Prompt, "kit-t-display");
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.AddToClassList("story-ch-row");
            foreach (var choice in view.Choices) row.Add(view.Button(choice));
            full.Add(row);
            view.Layer.Add(full);
        }

        public void Tick(ChoiceView view, float deltaTime)
        {
        }
    }

    // 무대 위의 것을 고르기: 인물 · 소품 · 배경 위 지점마다 테두리 칸 + 꼬리표 버튼(작게). 칸 전체를 눌러도 고른다.
    // 무대에 없는 것 · 대상이 '없음'인 것은 글상자 위 목록으로.
    public sealed class StageTargetPresenter : IChoicePresenter
    {
        public bool HidesDialogue => false;

        // 칸을 화면 안에 둘 때의 여백과, 칸 아래로 걸치는 이름표의 자리(px).
        const float Margin = 12f;
        const float TagRoom = 26f;

        // 화면 픽셀 네모(왼쪽 아래가 원점) → 그 요소 안의 네모.
        static Rect ScreenToLocal(VisualElement element, Rect screen)
        {
            if (element?.panel == null) return default;
            var topLeft = RuntimePanelUtils.ScreenToPanel(element.panel, new Vector2(screen.xMin, Screen.height - screen.yMax));
            var bottomRight = RuntimePanelUtils.ScreenToPanel(element.panel, new Vector2(screen.xMax, Screen.height - screen.yMin));
            var a = element.WorldToLocal(topLeft);
            var b = element.WorldToLocal(bottomRight);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        // 고르기 하나에 하나뿐이라(화면이 한 번에 한 고르기만 띄운다) 방식 객체가 칸을 들고 있다.
        readonly List<(StoryChoice choice, VisualElement frame, VisualElement fallback)> _frames = new List<(StoryChoice, VisualElement, VisualElement)>();

        public void Show(ChoiceView view)
        {
            _frames.Clear();
            var list = new VisualElement { name = "choice-list", pickingMode = PickingMode.Ignore };
            list.AddToClassList("story-ch-list");
            view.Layer.Add(list);
            foreach (var choice in view.Choices)
            {
                var fallback = view.Button(choice, look: ChoiceLook.Text);
                list.Add(fallback);
                if (choice.Option.targetKind == ChoiceTargetKind.None) continue;
                fallback.style.display = DisplayStyle.None;   // 무대에서 찾지 못할 때만 목록에
                var frame = new VisualElement { name = "target" };
                frame.AddToClassList("story-ch-target");
                var picked = choice;
                frame.RegisterCallback<ClickEvent>(_ =>
                {
                    if (picked.Enabled) view.Pick?.Invoke(picked);
                });
                frame.SetEnabled(choice.Enabled);
                var tag = view.Button(choice, small: true);
                tag.AddToClassList("story-ch-target-tag");
                frame.Add(tag);
                frame.style.display = DisplayStyle.None;   // 첫 Tick에 자리를 잡고 보인다
                view.Layer.Add(frame);
                _frames.Add((choice, frame, fallback));
            }
            if (view.Prompt.Length > 0)
            {
                var prompt = ChoiceUi.Prompt(view.Layer, view.Prompt, "kit-t-title");
                prompt.style.position = Position.Absolute;
                prompt.style.top = 40;
                prompt.style.left = 0;
                prompt.style.right = 0;
                prompt.style.unityTextAlign = TextAnchor.MiddleCenter;
            }
        }

        public void Tick(ChoiceView view, float deltaTime)
        {
            foreach (var (choice, frame, fallback) in _frames)
            {
                var found = false;
                Rect screen = default;
                if (view.Stage != null)
                    found = choice.Option.targetKind == ChoiceTargetKind.Hotspot
                        ? view.Stage.TryGetHotspotRect(choice.Option.hotspot, out screen)
                        : view.Stage.TryGetScreenRect(choice.Option.target, out screen);
                fallback.style.display = found ? DisplayStyle.None : DisplayStyle.Flex;
                if (!found)
                {
                    frame.style.display = DisplayStyle.None;
                    continue;
                }
                // 화면 밖으로 나간 부분은 자른다(큰 인물은 아래가 화면 밖 — 이름표가 화면 안에 남게).
                var rect = ScreenToLocal(view.Layer, screen);
                var area = view.Layer.contentRect;
                if (area.width > 0f && area.height > 0f)
                {
                    var xMin = Mathf.Max(rect.xMin, area.xMin + Margin);
                    var yMin = Mathf.Max(rect.yMin, area.yMin + Margin);
                    var xMax = Mathf.Min(rect.xMax, area.xMax - Margin);
                    var yMax = Mathf.Min(rect.yMax, area.yMax - Margin - TagRoom);
                    rect = Rect.MinMaxRect(xMin, yMin, Mathf.Max(xMin, xMax), Mathf.Max(yMin, yMax));
                }
                frame.style.display = DisplayStyle.Flex;
                frame.style.left = rect.x;
                frame.style.top = rect.y;
                frame.style.width = rect.width;
                frame.style.height = rect.height;
            }
        }
    }
}
