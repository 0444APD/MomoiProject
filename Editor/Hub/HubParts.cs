// 통합 모니터 › 부품: 글 · 단추 · 게이지 · 흐름 선, 그리고 답의 글 모양(제목 · 목록 · 표 · 코드 · 그림 · 파일)을 그리는 것.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.Experimental;

namespace GBible.EditorTools
{
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class HubUi
    {
        public static VisualElement Box(string classes, params VisualElement[] children)
        {
            var box = new VisualElement();
            foreach (var c in classes.Split(' ')) if (c.Length > 0) box.AddToClassList(c);
            foreach (var child in children) if (child != null) box.Add(child);
            return box;
        }

        public static Label Text(string text, string classes = "", bool selectable = false)
        {
            var label = new Label(text);
            foreach (var c in classes.Split(' ')) if (c.Length > 0) label.AddToClassList(c);
            if (selectable) label.selection.isSelectable = true;
            return label;
        }

        public static Button Button(string text, Action click, string classes = "", string tip = null)
        {
            var button = new Button(click) { text = text, tooltip = tip };
            button.ClearClassList();
            button.AddToClassList("hub-button");
            foreach (var c in classes.Split(' ')) if (c.Length > 0) button.AddToClassList(c);
            return button;
        }

        // Unity가 쓰는 그림(재생 · 멈춤 등)을 그대로 쓰는 단추.
        public static Button Icon(string icon, Action click, string tip)
        {
            var button = Button("", click, "hub-icon", tip);
            button.Add(new Image { image = EditorGUIUtility.IconContent(icon).image, pickingMode = PickingMode.Ignore });
            return button;
        }

        // 말에 붙인 것 하나. 그림과 영상은 네모 미리보기로(이름은 마우스를 올리면, 누르면 크게), 나머지는 이름만 있는 얇은 칩으로.
        public static VisualElement Chip(HubAttachment a, Action drop)
        {
            if (HubSay.IsQuote(a)) return Quote(a, drop);
            var video = HubSay.VideoOf(a);
            var picture = a.image.Length > 0 ? HubPicture.Square(a.image, 56) : null;
            var tile = picture != null || video.Length > 0;
            var chip = tile ? Box("hub-tile", picture) : Box("hub-chip", Text(a.title, HubSay.Gone(a) ? "hub-one hub-bad" : "hub-one"));
            if (HubSay.Gone(a)) chip.tooltip = "파일이 사라졌습니다.";
            if (tile)
            {
                chip.tooltip = a.title + (video.Length > 0 ? "\n누르면 재생합니다." : "\n누르면 크게 봅니다.");
                chip.AddManipulator(new Clickable(() => HubViewer.Open(chip, video.Length > 0 ? video : a.image, a.title)));
            }
            if (video.Length > 0)
            {
                HubVideo.Poster(video, file => { var first = HubPicture.Square(file, 56); if (first != null) chip.Insert(0, first); });
                chip.Add(Text("▶", "hub-tile__play"));
            }
            chip.Add(Button("×", drop, tile ? "hub-tile__x" : "hub-chip__x", "빼기"));
            return chip;
        }

        // 인용: 왼쪽에 줄을 긋고 고른 글을 세 줄까지 보인다. drop이 없으면 보낸 말 속의 것이다.
        public static VisualElement Quote(HubAttachment a, Action drop = null)
        {
            var text = Text(HubSay.Quoted(a).Replace("<", "<\u200B"), "hub-quote__text");
            text.tooltip = a.text;
            return Box("hub-quote", text, drop == null ? null : Button("×", drop, "hub-chip__x", "빼기"));
        }

        public static void Show(this VisualElement element, bool on) => element.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;

        public static string Clock(double seconds)
        {
            seconds = Math.Max(0, seconds);
            return $"{(int)(seconds / 60):00}:{(int)(seconds % 60):00}";
        }

        // "파일:줄"이면 코드는 그 줄에서 연다. 없는 파일이면 그렇다고 말한다.
        public static void OpenFile(string path)
        {
            var (full, line) = Spot(path);
            var relative = HubChat.Relative(full);
            if (relative.StartsWith("Assets/", StringComparison.Ordinal) || relative.StartsWith("Packages/", StringComparison.Ordinal))
            {
                var asset = AssetDatabase.LoadMainAssetAtPath(relative);
                if (asset != null)
                {
                    EditorGUIUtility.PingObject(asset);
                    Selection.activeObject = asset;
                    if (asset is MonoScript || asset is TextAsset) AssetDatabase.OpenAsset(asset, line);
                    return;
                }
            }
            if (File.Exists(full)) EditorUtility.OpenWithDefaultApp(full);
            else if (Directory.Exists(full)) EditorUtility.RevealInFinder(full);
            else HubWindow.TellAll("파일이 없습니다: " + relative, true);
        }

        static (string full, int line) Spot(string path)
        {
            var spot = Regex.Match(path, @"^(.*?)[:#]L?(\d+)(?:[-:].*)?$");
            if (spot.Success) path = spot.Groups[1].Value;
            return (Path.IsPathRooted(path) ? path : Path.Combine(HubLink.Project, path), spot.Success && int.TryParse(spot.Groups[2].Value, out var line) ? line : -1);
        }

        // 글 속의 이 낱말이 지금 있는 파일이나 폴더인가. 폴더는 경로로 적힌 것만 본다("Docs" 같은 낱말은 그냥 낱말이다).
        public static bool IsFile(string word)
        {
            if (word.Length < 2 || word.Length > 400 || Regex.IsMatch(word, @"[<>|""*?\x00-\x1f]")) return false;
            var full = Spot(word).full;
            return File.Exists(full) || word.IndexOf('/') >= 0 && Directory.Exists(full);
        }

        static Font _mono;
        public static Font Mono => _mono != null ? _mono : _mono = EditorGUIUtility.Load("Fonts/RobotoMono/RobotoMono-Regular.ttf") as Font;

        // 코드 · 명령 · 결과 글. most = 보일 줄 수(넘으면 줄인다).
        public static VisualElement Code(string text, int most = 0)
        {
            text = text.Replace("\t", "    ").TrimEnd();
            if (most > 0)
            {
                var lines = text.Split('\n');
                if (lines.Length > most) text = string.Join("\n", lines.Take(most)) + $"\n… {lines.Length - most}줄 더";
            }
            var label = Text(text.Replace("<", "<\u200B"), "hub-code__text", true);
            if (Mono != null) label.style.unityFontDefinition = FontDefinition.FromFont(Mono);
            var scroll = new ScrollView(ScrollViewMode.Horizontal);
            scroll.AddToClassList("hub-code");
            scroll.Add(label);
            // 세로로 굴리는 것은 대화가 받는다(가로로만 굴러간다).
            scroll.RegisterCallback<WheelEvent>(e =>
            {
                if (Mathf.Abs(e.delta.y) <= Mathf.Abs(e.delta.x)) return;
                e.StopImmediatePropagation();
                var outer = scroll.parent?.GetFirstAncestorOfType<ScrollView>();
                if (outer != null) Roll(outer, e.delta.y * 18);
            }, TrickleDown.TrickleDown);
            return scroll;
        }

        // 위아래로 굴린다. scrollOffset은 적은 대로 들어가므로(끝을 넘어도) 여기서 끝을 지킨다.
        public static void Roll(ScrollView scroll, float by) =>
            scroll.scrollOffset = new Vector2(scroll.scrollOffset.x, Mathf.Clamp(scroll.scrollOffset.y + by, 0, Mathf.Max(0, scroll.verticalScroller.highValue)));

        // 고친 줄: 뺀 줄 · 넣은 줄.
        public static VisualElement Diff(string before, string after, int most = 14)
        {
            var box = Box("hub-diff");
            // 모든 줄에 같이 든 앞 빈칸은 뺀다(좁은 폭에서 글이 밀리지 않게).
            var all = (before + "\n" + after).Replace("\t", "    ").Split('\n').Where(l => l.Trim().Length > 0).ToList();
            var indent = all.Count == 0 ? 0 : all.Min(l => l.Length - l.TrimStart(' ').Length);
            void Lines(string text, string sign, string look)
            {
                if (text.Length == 0) return;
                var lines = text.TrimEnd('\n').Split('\n');
                foreach (var line in lines.Take(most))
                {
                    var plain = line.Replace("\t", "    ");
                    var label = Text(sign + " " + (plain.Length > indent ? plain.Substring(indent) : "").Replace("<", "<\u200B"), "hub-diff__line " + look, true);
                    if (Mono != null) label.style.unityFontDefinition = FontDefinition.FromFont(Mono);
                    box.Add(label);
                }
                if (lines.Length > most) box.Add(Text($"… {lines.Length - most}줄 더", "hub-diff__line hub-dim"));
            }
            Lines(before, "−", "hub-diff__line--out");
            Lines(after, "+", "hub-diff__line--in");
            return box;
        }
    }

    // 단추를 눈금에 맞춰 늘어놓는다. 너비는 눈금 한 칸이나 두 칸(글이 더 길면 그만큼)이고, 다음 단추가 들어갈 자리가 없는 줄은 끝까지 채운다 — 글 길이가 달라도 양 끝이 맞는다.
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed class HubGrid : VisualElement
    {
        const float Unit = 84, Between = 6, Inside = 14;
        static readonly Dictionary<string, float> Widths = new Dictionary<string, float>();   // 글마다 한 번만 잰다
        readonly Label _ruler = HubUi.Text("", "hub-grid__ruler");
        string _laid;

        public HubGrid()
        {
            AddToClassList("hub-grid");
            _ruler.pickingMode = PickingMode.Ignore;
            hierarchy.Add(_ruler);
            style.visibility = Visibility.Hidden;   // 처음 놓기 전에는 들쭉날쭉하다
            RegisterCallback<GeometryChangedEvent>(_ => Lay());
        }

        public bool Any => childCount > 1;   // 하나는 글을 재는 자

        public void Fill(IEnumerable<VisualElement> buttons)
        {
            Clear();
            hierarchy.Add(_ruler);
            foreach (var button in buttons) Add(button);
            _laid = null;
            Lay();
        }

        // 너비 · 글 · 보이는 단추가 달라졌을 때만 다시 놓는다.
        public void Lay()
        {
            var wide = Mathf.Floor(contentRect.width);
            if (panel == null || !(wide > 0)) return;
            var shown = Children().Where(c => c != _ruler && c.style.display != DisplayStyle.None).ToList();
            var laid = wide + "|" + string.Join("|", shown.Select(TextOf));
            if (laid == _laid) return;
            _laid = laid;
            var columns = Mathf.Max(2, Mathf.RoundToInt((wide + Between) / (Unit + Between)));
            float Edge(int column) => Mathf.Round((wide + Between) * column / columns);   // 그 칸이 시작하는 자리
            var row = new List<(VisualElement button, int span)>();
            var used = 0;
            var top = 0f;
            void Close(bool full)
            {
                if (full && row.Count > 0) row[row.Count - 1] = (row[row.Count - 1].button, row[row.Count - 1].span + columns - used);
                var at = 0;
                foreach (var (button, span) in row)
                {
                    button.style.width = Edge(at + span) - Edge(at) - Between;
                    button.style.marginRight = at + span < columns ? Between : 0;
                    button.style.marginTop = top;
                    at += span;
                }
                row.Clear();
                used = 0;
                top = Between;
            }
            foreach (var button in shown)
            {
                var span = Mathf.Clamp(Mathf.CeilToInt((Width(TextOf(button)) + Between) / ((wide + Between) / columns)), 1, columns);
                if (used + span > columns) Close(true);
                row.Add((button, span));
                used += span;
            }
            Close(false);
            style.visibility = Visibility.Visible;
        }

        static string TextOf(VisualElement element) => element is TextElement text ? text.text : "";

        float Width(string text)
        {
            if (!Widths.TryGetValue(text, out var width)) Widths[text] = width = _ruler.MeasureTextSize(text, 0, MeasureMode.Undefined, 0, MeasureMode.Undefined).x + Inside;
            return width;
        }
    }

    // 줄 여럿. two = 좌우 두 줄로 나눈다: 앞의 절반이 왼쪽, 나머지가 오른쪽(왼쪽을 다 읽고 오른쪽으로 간다). 좁으면 같은 차례로 한 줄이 된다.
    public sealed class HubRows : VisualElement
    {
        const float Narrow = 400;
        readonly VisualElement _left, _right;
        List<VisualElement> _rows = new List<VisualElement>();

        public HubRows(bool two = false)
        {
            if (!two) return;
            AddToClassList("hub-two");
            Add(_left = HubUi.Box("hub-two__side"));
            Add(_right = HubUi.Box("hub-two__side hub-two__side--right"));
            RegisterCallback<GeometryChangedEvent>(e => EnableInClassList("hub-two--one", e.newRect.width < Narrow));
        }

        // 차례대로 놓는다. 여기 없는 것은 뺀다.
        public void Set(IEnumerable<VisualElement> rows)
        {
            var now = rows.ToList();
            foreach (var gone in _rows.Except(now)) gone.RemoveFromHierarchy();
            _rows = now;
            Lay();
        }

        // 숨은 줄은 세지 않는다. 줄이 나타나거나 숨었을 때만 자리가 바뀐다.
        public void Lay()
        {
            void Put(VisualElement to, int at, VisualElement row) { if (at >= to.childCount || to[at] != row) to.Insert(at, row); }
            if (_left == null) { for (int i = 0; i < _rows.Count; i++) Put(this, i, _rows[i]); return; }
            bool Seen(VisualElement row) => row.style.display != DisplayStyle.None;
            var half = (_rows.Count(Seen) + 1) / 2;
            int seen = 0, left = 0, right = 0;
            foreach (var row in _rows)
            {
                if (Seen(row)) seen++;
                if (seen <= half) Put(_left, left++, row); else Put(_right, right++, row);
            }
            _right.EnableInClassList("hub-two__side--bare", seen <= half);   // 오른쪽이 비었으면 가운데 줄도 없다
        }
    }

    // 가로 게이지 한 줄.
    public sealed class HubMeter : VisualElement
    {
        readonly VisualElement _fill;

        // 이보다 적게 남으면 경고 색. 모자라도 괜찮은 막대(본 데까지)는 0.
        public float Low = 0.3f;

        public HubMeter(string classes = "")
        {
            AddToClassList("hub-meter");
            foreach (var c in classes.Split(' ')) if (c.Length > 0) AddToClassList(c);
            _fill = HubUi.Box("hub-meter__fill");
            Add(_fill);
        }

        public void Set(double now, double max)
        {
            var part = max <= 0 ? 0 : Mathf.Clamp01((float)(now / max));
            _fill.style.width = Length.Percent(part * 100);
            EnableInClassList("hub-meter--low", part < Low);
        }
    }

    // 지난 값의 흐름(선 하나).
    public sealed class HubSpark : VisualElement
    {
        readonly Queue<float> _values = new Queue<float>();
        readonly int _most;

        public HubSpark(int most = 90)
        {
            _most = most;
            AddToClassList("hub-spark");
            generateVisualContent += Draw;
        }

        public void Push(float value)
        {
            _values.Enqueue(value);
            while (_values.Count > _most) _values.Dequeue();
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext context)
        {
            if (_values.Count < 2) return;
            var r = contentRect;
            var top = Mathf.Max(1, _values.Max()) * 1.1f;
            var p = context.painter2D;
            p.strokeColor = resolvedStyle.color;
            p.lineWidth = 2;
            p.lineJoin = LineJoin.Round;
            p.lineCap = LineCap.Round;
            p.BeginPath();
            var i = 0;
            foreach (var value in _values)
            {
                var at = new Vector2(r.width - (_values.Count - 1 - i) * r.width / (_most - 1), r.height - 1 - (r.height - 2) * value / top);
                if (i == 0) p.MoveTo(at); else p.LineTo(at);
                i++;
            }
            p.Stroke();
        }
    }

    // 답의 글. 써지는 동안 여러 번 불려도 바뀐 토막만 다시 만든다.
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed class HubMarkdown : VisualElement
    {
        readonly List<string> _blocks = new List<string>();

        public HubMarkdown(string text = "")
        {
            AddToClassList("hub-md");
            Set(text);
        }

        public void Set(string text)
        {
            var blocks = Split(text);
            var same = 0;
            while (same < blocks.Count && same < _blocks.Count && blocks[same] == _blocks[same]) same++;
            while (childCount > same) RemoveAt(childCount - 1);
            _blocks.RemoveRange(same, _blocks.Count - same);
            for (int i = same; i < blocks.Count; i++)
            {
                _blocks.Add(blocks[i]);
                var made = Make(blocks[i]);
                if (i == 0) made.AddToClassList("hub-md__first");   // 맨 위 토막은 위를 띄우지 않는다
                Add(made);
            }
        }

        static readonly Regex ListLine = new Regex(@"^(\s*)([-*•]|\d+[.)])\s+(.*)$");
        static readonly Regex Alone = new Regex(@"^\s*(!?)\[([^\]]*)\]\(([^)]+)\)\s*$");

        // 토막 나누기: 코드 · 표 · 목록 한 줄 · 제목 · 문단.
        static List<string> Split(string text)
        {
            var blocks = new List<string>();
            var lines = text.Replace("\r", "").Split('\n');
            var paragraph = new List<string>();
            void Flush()
            {
                if (paragraph.Count > 0) blocks.Add(string.Join("\n", paragraph));
                paragraph.Clear();
            }
            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                var trimmed = line.TrimStart();
                if (trimmed.StartsWith("```", StringComparison.Ordinal))
                {
                    Flush();
                    var code = new StringBuilder(line).Append('\n');
                    for (i++; i < lines.Length; i++)
                    {
                        if (lines[i].TrimStart().StartsWith("```", StringComparison.Ordinal)) break;
                        code.Append(lines[i]).Append('\n');
                    }
                    blocks.Add(code.ToString());
                }
                else if (trimmed.StartsWith("|", StringComparison.Ordinal))
                {
                    Flush();
                    var table = new List<string>();
                    for (; i < lines.Length && lines[i].TrimStart().StartsWith("|", StringComparison.Ordinal); i++) table.Add(lines[i]);
                    i--;
                    blocks.Add(string.Join("\n", table));
                }
                else if (trimmed.Length == 0) Flush();
                else if (trimmed.StartsWith("#", StringComparison.Ordinal) || trimmed.StartsWith(">", StringComparison.Ordinal) || ListLine.IsMatch(line) || Alone.IsMatch(line) || Regex.IsMatch(trimmed, @"^-{3,}$"))
                {
                    Flush();
                    blocks.Add(line);
                }
                else if (line.StartsWith("  ", StringComparison.Ordinal) && paragraph.Count == 0 && blocks.Count > 0 && ListLine.IsMatch(blocks[blocks.Count - 1].Split('\n')[0]))
                    blocks[blocks.Count - 1] += "\n" + trimmed;   // 목록 한 줄이 이어진 글
                else paragraph.Add(line);
            }
            Flush();
            return blocks;
        }

        static readonly Regex Media = new Regex(@"!\[([^\]]*)\]\(([^)]+\.(?:png|jpe?g|mp4|mov|webm))\)", RegexOptions.IgnoreCase);

        // 글이나 목록 줄에 그림 · 영상이 섞여 있으면 글은 그대로 두고(링크로 남는다) 바로 아래에 보인다.
        VisualElement Make(string block)
        {
            var made = MakeText(block);
            var start = block.TrimStart();
            if (start.StartsWith("```", StringComparison.Ordinal) || start.StartsWith("|", StringComparison.Ordinal) || Alone.IsMatch(block)) return made;
            VisualElement box = null;
            foreach (Match media in Media.Matches(block))
            {
                var shown = FileCard(media.Groups[1].Value, media.Groups[2].Value);
                if (shown == null) continue;
                if (box == null) box = HubUi.Box("", made);
                box.Add(shown);
            }
            return box ?? made;
        }

        VisualElement MakeText(string block)
        {
            var trimmed = block.TrimStart();
            if (trimmed.StartsWith("```", StringComparison.Ordinal))
            {
                var first = block.IndexOf('\n');
                return HubUi.Code(first < 0 ? "" : block.Substring(first + 1));
            }
            if (trimmed.StartsWith("|", StringComparison.Ordinal)) return Table(block);
            if (Regex.IsMatch(trimmed, @"^-{3,}$")) return HubUi.Box("hub-md__rule");
            var heading = Regex.Match(trimmed, @"^(#{1,6})\s+(.*)$");
            if (heading.Success) return Rich(heading.Groups[2].Value.Replace("**", ""), heading.Groups[1].Length <= 2 ? "hub-md__h1" : "hub-md__h2");
            if (trimmed.StartsWith(">", StringComparison.Ordinal)) return Rich(trimmed.TrimStart('>', ' '), "hub-md__quote");
            var alone = Alone.Match(block);
            if (alone.Success)
            {
                var card = FileCard(alone.Groups[2].Value, alone.Groups[3].Value);
                if (card != null) return card;
            }
            var list = ListLine.Match(block.Split('\n')[0]);
            if (list.Success)
            {
                var row = HubUi.Box("hub-md__item");
                row.style.marginLeft = 4 + Math.Min(4, list.Groups[1].Length / 2) * 18;
                var mark = list.Groups[2].Value;
                row.Add(HubUi.Text(char.IsDigit(mark[0]) ? mark : "•", "hub-md__mark"));
                var rest = block.IndexOf('\n');
                row.Add(Rich(list.Groups[3].Value + (rest < 0 ? "" : block.Substring(rest)), "hub-md__p hub-md__fill"));
                return row;
            }
            return Rich(block, "hub-md__p");
        }

        // 그림은 바로 보이고, 그 밖의 파일은 누르면 열리는 줄로.
        static VisualElement FileCard(string name, string path)
        {
            if (path.StartsWith("http", StringComparison.Ordinal)) return null;
            var full = Path.IsPathRooted(path) ? path : Path.Combine(HubLink.Project, path);
            if (!File.Exists(full)) return null;
            var extension = Path.GetExtension(full).ToLowerInvariant();
            if (extension == ".png" || extension == ".jpg" || extension == ".jpeg")
            {
                var picture = HubPicture.FromFile(full);
                if (picture != null)
                {
                    picture.tooltip = name + "\n" + path + "\n누르면 크게 봅니다.";
                    picture.AddManipulator(new Clickable(() => HubViewer.Open(picture, full, name)));
                    return picture;
                }
            }
            if (HubSay.IsVideo(full)) return new HubVideo(full, name);
            var size = new FileInfo(full).Length;
            var card = HubUi.Box("hub-file",
                new Image { image = UnityEditorInternal.InternalEditorUtility.GetIconForFile(full), pickingMode = PickingMode.Ignore },
                HubUi.Box("hub-grow", HubUi.Text(name.Length > 0 ? name : Path.GetFileName(full), "hub-file__name"),
                    HubUi.Text($"{HubChat.Relative(full)} · {(size < 1024 * 1024 ? $"{Math.Max(1, size / 1024)}KB" : $"{size / 1024f / 1024f:0.0}MB")}", "hub-dim hub-one")),
                HubUi.Button("폴더에서 보기", () => EditorUtility.RevealInFinder(full), "hub-button--quiet"));
            card.AddManipulator(new Clickable(() => HubUi.OpenFile(full)));
            return card;
        }

        VisualElement Table(string block)
        {
            var rows = block.Split('\n').Where(l => !Regex.IsMatch(l, @"^\s*\|[\s:|-]+\|?\s*$"))
                .Select(l => Regex.Split(l.Trim().Trim('|'), @"(?<!\\)\|").Select(c => c.Trim().Replace("\\|", "|")).ToArray()).ToList();
            var table = HubUi.Box("hub-table");
            if (rows.Count == 0) return table;
            var columns = rows.Max(r => r.Length);
            // 열의 폭: 가장 긴 칸의 글자 수에 맞춰(한 열이 다 차지하지 않게 위아래를 막는다).
            var weights = Enumerable.Range(0, columns).Select(c => Mathf.Clamp(rows.Max(r => c < r.Length ? Plain(r[c]).Length : 0), 5, 34)).ToArray();
            for (int r = 0; r < rows.Count; r++)
            {
                var row = HubUi.Box(r == 0 ? "hub-table__row hub-table__row--head" : "hub-table__row");
                for (int c = 0; c < columns; c++)
                {
                    var cell = Rich(c < rows[r].Length ? rows[r][c] : "", "hub-table__cell");
                    cell.style.width = Length.Percent(100f * weights[c] / weights.Sum());
                    row.Add(cell);
                }
                table.Add(row);
            }
            return table;
        }

        static string Plain(string text) => Regex.Replace(text, @"[`*]|\]\([^)]*\)|\[", "");

        static Label Rich(string text, string classes)
        {
            // 같은 곳을 가리키는 링크가 둘이어도 가리킨 것만 진해지게 차례를 붙인다.
            var links = 0;
            var drawn = "<line-height=138%>" + Regex.Replace(Inline(text), "<link=\"", _ => $"<link=\"{links++}|");
            var label = HubUi.Text(drawn, classes, true);
            if (links == 0) return label;
            label.RegisterCallback<PointerUpLinkTagEvent>(e =>
            {
                var to = e.linkID.Substring(e.linkID.IndexOf('|') + 1);
                if (to.StartsWith("http", StringComparison.Ordinal)) Application.OpenURL(to);
                else HubUi.OpenFile(to);
            });
            label.RegisterCallback<PointerOverLinkTagEvent>(e =>
            {
                var at = drawn.IndexOf(Faint, Math.Max(0, drawn.IndexOf($"<link=\"{e.linkID}\">", StringComparison.Ordinal)), StringComparison.Ordinal);
                label.text = drawn.Substring(0, at) + $"<color={LinkColor}>" + drawn.Substring(at + Faint.Length);
            });
            label.RegisterCallback<PointerOutLinkTagEvent>(_ => label.text = drawn);
            return label;
        }

        // 글 안의 굵게 · 코드 · 이어진 곳. links = 누를 수 있는 자리인가(아니면 링크도 그냥 글로 보인다).
        public static string Inline(string text, bool links = true)
        {
            var b = new StringBuilder();
            for (int i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (c == '`')
                {
                    var end = text.IndexOf('`', i + 1);
                    if (end > i)
                    {
                        // 링크로 적지 않은 파일도 있는 것이면 눌러서 연다.
                        var word = text.Substring(i + 1, end - i - 1);
                        if (links && HubUi.IsFile(word)) b.Append(Link(word, word));
                        else b.Append("<color=#FFB3C6>").Append(Escape(word)).Append("</color>");
                        i = end;
                        continue;
                    }
                }
                if (c == '*' && i + 1 < text.Length && text[i + 1] == '*')
                {
                    var end = text.IndexOf("**", i + 2, StringComparison.Ordinal);
                    if (end > i)
                    {
                        b.Append("<b>").Append(Inline(text.Substring(i + 2, end - i - 2), links)).Append("</b>");
                        i = end + 1;
                        continue;
                    }
                }
                if (c == '[' || (c == '!' && i + 1 < text.Length && text[i + 1] == '['))
                {
                    var link = Regex.Match(text.Substring(i), @"^!?\[([^\]]*)\]\(([^)]+)\)");
                    if (link.Success)
                    {
                        b.Append(links ? Link(link.Groups[2].Value, link.Groups[1].Value) : Inline(link.Groups[1].Value, false));
                        i += link.Length - 1;
                        continue;
                    }
                }
                b.Append(c == '<' ? "<\u200B" : c.ToString());
            }
            return b.ToString();
        }

        // 밑줄은 바깥 글자색을 따른다: 연하게 긋고, 마우스를 올리면 글자와 같은 색이 된다(Rich).
        const string LinkColor = "#8FC7FF", Faint = "<color=" + LinkColor + "66>";
        static string Link(string to, string name) => $"<link=\"{to.Replace("\"", "")}\">{Faint}<u><color={LinkColor}>{Escape(Regex.Replace(name, @"\*\*|`", ""))}</color></u></color></link>";
        static string Escape(string text) => text.Replace("<", "<\u200B");
    }

    // 녹화 하나: 첫 장면을 보이고, 누르면 창 안에서 튼다(HubViewer). 첫 장면은 맥에 든 도구가 뽑는다(다른 OS에서는 줄만 보인다).
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed class HubVideo : VisualElement
    {
        public HubVideo(string path, string name)
        {
            AddToClassList("hub-video");
            tooltip = $"{name}\n{HubChat.Relative(path)}\n누르면 재생합니다.";
            Add(HubUi.Box("hub-video__row", HubUi.Text("▶", "hub-video__sign"), HubUi.Text(name.Length > 0 ? name : Path.GetFileName(path), "hub-grow hub-one")));
            this.AddManipulator(new Clickable(() => HubViewer.Open(this, path, name)));
            Poster(path, file =>
            {
                var picture = HubPicture.FromFile(file);
                if (picture == null) return;
                picture.AddToClassList("hub-video__screen");
                picture.pickingMode = PickingMode.Ignore;
                Insert(0, picture);
            });
        }

        static readonly Dictionary<string, System.Threading.Tasks.Task> Making = new Dictionary<string, System.Threading.Tasks.Task>();

        // 첫 장면을 뽑아 그 그림 파일을 넘긴다. 못 뽑으면 부르지 않는다.
        public static async void Poster(string path, Action<string> then)
        {
#if UNITY_EDITOR_OSX
            try
            {
                var folder = Path.Combine(HubLink.Root, "shots/첫 장면", Hash128.Compute(path + File.GetLastWriteTimeUtc(path).Ticks).ToString());
                if (!Directory.Exists(folder) || Making.ContainsKey(folder))
                {
                    // 같은 영상을 여러 곳에 띄워도 한 번만 뽑고, 다 뽑힐 때까지 함께 기다린다.
                    if (!Making.TryGetValue(folder, out var making)) Making[folder] = making = System.Threading.Tasks.Task.Run(() =>
                    {
                        Directory.CreateDirectory(folder);
                        using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("/usr/bin/qlmanage")
                        {
                            ArgumentList = { "-t", "-s", "1120", "-o", folder, path }, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
                        });
                        process.StandardOutput.ReadToEndAsync();
                        if (!process.WaitForExit(8000)) process.Kill();
                    });
                    await making;
                }
                var file = Directory.GetFiles(folder, "*.png").FirstOrDefault();
                if (file != null) then(file);
            }
            catch (Exception e) when (e is IOException || e is System.ComponentModel.Win32Exception) { }
#else
            await System.Threading.Tasks.Task.CompletedTask;
#endif
        }
    }

    // 그림 하나(파일이나 받은 바이트). 창에서 빠지면 메모리를 비운다.
    public sealed class HubPicture : Image
    {
        // most = 가장 넓게, tall = 가장 높게. 비율은 그대로다.
        public static HubPicture FromFile(string path, int most = 560, int tall = int.MaxValue)
        {
            try { return FromBytes(File.ReadAllBytes(path), most, tall); }
            catch (IOException) { return null; }
        }

        // 작은 네모 칸: 어떤 비율이든 칸을 채우고 넘치는 쪽을 자른다.
        public static HubPicture Square(string path, int size)
        {
            HubPicture picture;
            try { picture = Load(File.ReadAllBytes(path)); }
            catch (IOException) { return null; }
            if (picture == null) return null;
            picture.scaleMode = ScaleMode.ScaleAndCrop;
            (picture.style.width, picture.style.height) = (size, size);
            return picture;
        }

        // 크게 보기용: 크기는 띄우는 쪽이 정한다.
        public static HubPicture Whole(byte[] bytes) => bytes == null ? null : Load(bytes);

        public static HubPicture FromBytes(byte[] bytes, int most = 560, int tall = int.MaxValue)
        {
            var picture = bytes == null ? null : Load(bytes);
            if (picture == null) return null;
            var texture = picture.image;
            // 높이는 실제로 받은 폭에서 정한다(폭이 줄면 위아래에 빈 띠가 남지 않게).
            var width = Mathf.Min(texture.width, most, (float)tall * texture.width / texture.height);
            picture.style.width = width;
            picture.style.height = width * texture.height / texture.width;
            picture.RegisterCallback<GeometryChangedEvent>(e =>
            {
                var height = Mathf.Round(e.newRect.width * texture.height / Mathf.Max(1, texture.width));
                if (e.newRect.width > 0 && Mathf.Abs(height - e.newRect.height) > 1) picture.style.height = height;
            });
            return picture;
        }

        static HubPicture Load(byte[] bytes)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            if (!texture.LoadImage(bytes)) { UnityEngine.Object.DestroyImmediate(texture); return null; }
            var picture = new HubPicture { image = texture, scaleMode = ScaleMode.ScaleToFit };
            picture.AddToClassList("hub-picture");
            // 창을 옮겨 붙일 때도 잠깐 빠지므로 한 박자 뒤에 본다.
            picture.RegisterCallback<DetachFromPanelEvent>(_ => EditorApplication.delayCall += () =>
            {
                if (picture.panel == null && texture != null) UnityEngine.Object.DestroyImmediate(texture);
            });
            return picture;
        }
    }

    // Unity가 화면에 보이나. 최소화했거나 다른 창에 다 가려졌으면 아니다(맥이 앱마다 알려 준다). 보이지 않는 동안은 읽지도 그리지도 않는다.
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class HubScreen
    {
#if UNITY_EDITOR_OSX
        [System.Runtime.InteropServices.DllImport("/usr/lib/libobjc.A.dylib")] static extern IntPtr objc_getClass(string name);
        [System.Runtime.InteropServices.DllImport("/usr/lib/libobjc.A.dylib")] static extern IntPtr sel_registerName(string name);
        [System.Runtime.InteropServices.DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")] static extern IntPtr Ask(IntPtr to, IntPtr what);

        const long Shown = 1 << 1;   // NSApplicationOcclusionStateVisible
        static readonly IntPtr App = Ask(objc_getClass("NSApplication"), sel_registerName("sharedApplication")), State = sel_registerName("occlusionState");
        public static Func<bool> Visible = () => ((long)Ask(App, State) & Shown) != 0;
#else
        public static Func<bool> Visible = () => true;
#endif
    }
}
