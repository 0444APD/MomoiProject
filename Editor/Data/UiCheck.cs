using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using GBible.Data;
using UnityEditor;
using UnityEngine.UIElements;

namespace GBible.EditorTools
{
    // UI 점검: 플레이 요청(PlayRequests)이 게임 화면을 찍을 때 열린 화면을 재고, 결과 파일 끝에 적는다(AI/Modules/UI-Design.md 4절).
    //   잰 것     : 칸을 넘는 글 · 누름 크기 · 판 깊이 · 장면 위 버튼의 포커스 · 아래 누름을 막는 덮개 · USS에 없는 클래스(화면 트리) · 간격 단계 · 색 값(프로젝트 USS) · 번지는 속성 · 텍스트 키가 아닌 글 · 맨 위 주석(UXML)
    //   읽을 문서 : 그 화면이 쓴 요소마다의 문서 — 읽지 않고 쓴 것이 있으면 여기서 드러난다
    //   물음      : 도구가 재지 못하는 대전제 점검(AI/Modules/UI-Check.md를 그대로 옮긴다)
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class UiCheck
    {
        const string UiFolder = ProjectFolders.UI;
        const int Shown = 6;   // 한 가지에 적는 수(나머지는 '외 n')

        static readonly string[] Memo = { "주제", "주인공", "흐름", "툴팁", "영역" };
        static readonly HashSet<float> Steps = new HashSet<float> { 0, 4, 8, 12, 16, 24, 32, 48, 64, 96 };

        // 요소 → 문서(AI/Modules). 형식 이름과 클래스 앞부분.
        static readonly (string doc, string[] types, string[] classes)[] Docs =
        {
            ("UI-Kit-Basics.md", new[] { "KitHalo", "KitTip", "KitRow", "KitTabs", "KitSlot" }, new[] { "kit-t-", "kit-bt", "kit-tab", "kit-row", "kit-slot", "kit-surface", "kit-field", "kit-tag" }),
            ("UI-List.md", new[] { "KitScroll", "KitPicture", "KitFrame" }, new[] { "kit-frame", "kit-art" }),
            ("UI-Kit-Gauge.md", new[] { "KitGauge", "KitSlash" }, new[] { "kit-slider" }),
            ("UI-Kit-Board.md", new[] { "KitGraph", "KitMap" }, new string[0]),
            ("UI-Kit-Backdrop.md", new[] { "KitFade", "KitBlur" }, new string[0]),
            ("UI-Kit-Shape.md", new[] { "KitLine", "KitRule", "KitSpark", "KitGlow" }, new string[0]),
        };

        sealed class Seen
        {
            public readonly SortedSet<string> Docs = new SortedSet<string>(StringComparer.Ordinal);
            public readonly Dictionary<string, List<string>> Problems = new Dictionary<string, List<string>>();

            public void Add(string kind, string what)
            {
                if (!Problems.TryGetValue(kind, out var list)) Problems[kind] = list = new List<string>();
                if (!list.Contains(what)) list.Add(what);
            }
        }

        static readonly SortedDictionary<string, Seen> Screens = new SortedDictionary<string, Seen>(StringComparer.Ordinal);
        static readonly SortedSet<string> Sheets = new SortedSet<string>(StringComparer.Ordinal);

        public static void Clear()
        {
            Screens.Clear();
            Sheets.Clear();
        }

        // 지금 열린 화면을 잰다(찍을 때마다). 알림 층은 빼고.
        public static void Look()
        {
            var known = KnownClasses();
            foreach (var screen in GameScreens.All)
            {
                if (screen.Root?.panel == null || screen.IsCovered || screen.Data == null || screen.Data.layer == ScreenLayer.Toast) continue;
                if (!Screens.TryGetValue(screen.Id, out var seen)) Screens[screen.Id] = seen = new Seen();
                Tree(screen, seen, known);
                Layout(screen.Data, seen);
                foreach (var sheet in screen.Data.styles)
                {
                    var path = AssetDatabase.GetAssetPath(sheet);
                    if (!string.IsNullOrEmpty(path) && !path.StartsWith(UiFolder + "/Kit/", StringComparison.Ordinal)) Sheets.Add(path);
                }
            }
        }

        // 결과 파일 끝에 붙일 글(잰 화면이 없으면 빈 글).
        public static string Report()
        {
            if (Screens.Count == 0) return "";
            var text = new StringBuilder("\nUI 점검 — 찍은 화면 " + Screens.Count + "개(AI/Modules/UI-Design.md 4절)\n");
            foreach (var (id, seen) in Screens.Select(p => (p.Key, p.Value)))
            {
                text.Append($"[{id}] 쓴 요소의 문서: {(seen.Docs.Count > 0 ? string.Join(" · ", seen.Docs) : "없음")}\n");
                Write(text, seen);
            }
            var sheets = new Seen();
            foreach (var path in Sheets.Where(File.Exists))
                foreach (var (kind, what) in Styles(File.ReadAllText(path), Path.GetFileName(path))) sheets.Add(kind, what);
            if (sheets.Problems.Count > 0)
            {
                text.Append("[화면 USS]\n");
                Write(text, sheets);
            }
            if (sheets.Problems.Count == 0 && Screens.Values.All(s => s.Problems.Count == 0)) text.Append("도구가 잰 것은 모두 통과.\n");
            var questions = Questions();
            if (questions.Count > 0) text.Append("찍은 그림을 보며 화면마다 답한다(AI/Modules/UI-Check.md):\n" + string.Join("\n", questions) + "\n");
            return text.ToString();
        }

        static void Write(StringBuilder text, Seen seen)
        {
            foreach (var (kind, list) in seen.Problems.Select(p => (p.Key, p.Value)))
                text.Append($"   △ {kind}: {string.Join(" · ", list.Take(Shown))}{(list.Count > Shown ? $" 외 {list.Count - Shown}" : "")}\n");
        }

        // ── 화면 트리 ─────────────────────────────────────────

        static void Tree(GameScreen screen, Seen seen, HashSet<string> known)
        {
            var overScene = screen.Data.layer == ScreenLayer.Base || (screen.Data.layer == ScreenLayer.Window && !screen.Data.blockInput);
            if (screen.Data.layer == ScreenLayer.Base) seen.Docs.Add("UI-Hud.md");
            var whole = screen.Root.worldBound;
            screen.Root.Query<VisualElement>().ForEach(e =>
            {
                var classes = e.GetClasses().ToList();
                var type = e.GetType().Name;
                if (type == "KitPanel" && !classes.Contains("kit-bg")) seen.Docs.Add("UI-Kit-Shape.md");   // 바탕의 옅은 무늬는 기본이다
                foreach (var (doc, types, starts) in Docs)
                    if (types.Contains(type) || classes.Any(c => starts.Any(s => c.StartsWith(s, StringComparison.Ordinal)))) seen.Docs.Add(doc);
                foreach (var c in classes)
                    if (!c.StartsWith("unity-", StringComparison.Ordinal) && !c.StartsWith("momoi-", StringComparison.Ordinal) && !known.Contains(c)) seen.Add("USS에 없는 클래스", c);
                if (e is ScrollView && !IsKitScroll(e) && !InTextField(e)) seen.Add("끝이 뚝 잘리는 스크롤(KitScroll로)", Name(e));
                if (!IsShown(e)) return;
                if (IsSurface(classes) && TooDeep(e)) seen.Add("판 깊이(두 단까지)", Name(e));
                if (overScene && e != screen.Root && e.pickingMode == PickingMode.Position && !(e is Button) && e.worldBound.width >= whole.width * 0.95f && e.worldBound.height >= whole.height * 0.95f)
                    seen.Add("장면 위 화면을 통째로 덮어 아래를 누를 수 없음(picking-mode)", Name(e));
                if (e is Button button)
                {
                    if (button.layout.height < 31.5f && IsPressed(button)) seen.Add("누르는 것의 높이(32 이상)", $"{Name(e)} {button.layout.height:0}");
                    if (overScene && button.canGrabFocus) seen.Add("장면 위 버튼인데 focusable", Name(e));
                }
                if (e is TextElement label && !classes.Contains("kit-halo-stamp")) Overflow(label, seen);
            });
        }

        static bool IsShown(VisualElement e)
        {
            if (e.layout.width <= 0f || e.layout.height <= 0f) return false;
            for (var up = e; up != null; up = up.hierarchy.parent)
                if (up.resolvedStyle.display == DisplayStyle.None || up.resolvedStyle.visibility == Visibility.Hidden || up.resolvedStyle.opacity <= 0f) return false;
            return true;
        }

        // 누르지 않는 줄 · 칸(KitRow · KitFrame · KitSlot은 Button을 물려받는다)은 누르는 것이 아니다.
        static bool IsPressed(Button button) => button.clickable != null;

        // 키트는 프로젝트의 코드라 형식을 이름으로 알아본다(물려받은 것도).
        static bool IsKitScroll(VisualElement e)
        {
            for (var type = e.GetType(); type != null; type = type.BaseType)
                if (type.Name == "KitScroll") return true;
            return false;
        }

        // 여러 줄 글 칸 안의 스크롤은 Unity의 것이라 보지 않는다.
        static bool InTextField(VisualElement e) => e.GetFirstAncestorOfType<TextField>() != null;

        static bool IsSurface(IEnumerable<string> classes) => classes.Any(c => c.StartsWith("kit-surface", StringComparison.Ordinal));

        static bool TooDeep(VisualElement e)
        {
            var above = 0;
            for (var up = e.hierarchy.parent; up != null; up = up.hierarchy.parent)
            {
                var classes = up.GetClasses().ToList();
                if (classes.Contains("kit-slot") || classes.Contains("kit-frame")) return true;
                if (IsSurface(classes)) above++;
            }
            return above >= 2;
        }

        static void Overflow(TextElement label, Seen seen)
        {
            var text = label.text;
            if (string.IsNullOrEmpty(text)) return;
            var box = label.contentRect;
            var wraps = label.resolvedStyle.whiteSpace == WhiteSpace.Normal || label.resolvedStyle.whiteSpace == WhiteSpace.PreWrap;
            var size = label.MeasureTextSize(text, wraps ? box.width : 0f, wraps ? VisualElement.MeasureMode.Exactly : VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined);
            var over = wraps ? size.y > box.height + 2f : size.x > box.width + 1.5f && label.resolvedStyle.textOverflow != TextOverflow.Ellipsis;
            if (over) seen.Add("칸을 넘는 글", $"{Name(label)} \"{(text.Length > 16 ? text.Substring(0, 16) + "…" : text)}\"");
        }

        // 이름 → 없으면 가장 뚜렷한 클래스 → 없으면 형식. 이름 없는 것은 이름 있는 부모를 붙인다.
        static string Name(VisualElement e)
        {
            if (!string.IsNullOrEmpty(e.name)) return e.name;
            var own = e.GetClasses().LastOrDefault(c => !c.StartsWith("unity-", StringComparison.Ordinal)) ?? e.GetType().Name;
            for (var up = e.hierarchy.parent; up != null; up = up.hierarchy.parent)
                if (!string.IsNullOrEmpty(up.name)) return up.name + "/" + own;
            return own;
        }

        // ── 파일 ─────────────────────────────────────────────

        static void Layout(ScreenData data, Seen seen)
        {
            foreach (var tree in new[] { data.layout }.Concat(data.items).Where(t => t != null))
            {
                var path = AssetDatabase.GetAssetPath(tree);
                if (!File.Exists(path)) continue;
                foreach (var (kind, what) in Uxml(File.ReadAllText(path), Path.GetFileName(path), memo: tree == data.layout && data.layer != ScreenLayer.Base)) seen.Add(kind, what);
            }
        }

        // UXML 글: 번지는 속성(style 안의 --…) · 맨 위 주석에 쓰기 전에 정한 다섯 가지(memo).
        internal static IEnumerable<(string kind, string what)> Uxml(string text, string file, bool memo)
        {
            foreach (Match m in Regex.Matches(text, "style=\"[^\"]*?(--[\\w-]+)")) yield return ("UXML의 style에 적은 -- 속성(다른 요소에 번진다)", $"{file} {m.Groups[1].Value}");
            foreach (Match m in Regex.Matches(Regex.Replace(text, "<!--.*?-->", "", RegexOptions.Singleline), "<[^>]*\\b(?:text|label|tag|note|side|side-note)=\"([^\"]*[가-힣][^\"]*)\"[^>]*>"))
                if (!m.Value.Contains("binding-path=")) yield return ("텍스트 키가 아닌 글", $"{file} \"{m.Groups[1].Value}\"");
            if (!memo) yield break;
            var comment = Regex.Match(text, "<!--(.*?)-->", RegexOptions.Singleline).Groups[1].Value;
            var missing = Memo.Where(word => !comment.Contains(word)).ToList();
            if (missing.Count > 0) yield return ("맨 위 주석에 빠진 것(쓰기 전 점검 — UI-Design 4-1)", $"{file} {string.Join(" · ", missing)}");
        }

        // USS 글: 간격 단계 밖의 margin · padding, 변수 정의가 아닌 곳에 직접 적은 색(완전히 투명한 것은 뺀다).
        internal static IEnumerable<(string kind, string what)> Styles(string text, string file)
        {
            text = Regex.Replace(text, @"/\*.*?\*/", m => new string('\n', m.Value.Count(c => c == '\n')), RegexOptions.Singleline);
            foreach (Match m in Regex.Matches(text, @"(?<![\w-])([\w-]+)\s*:\s*([^;{}]+)[;}]"))
            {
                string property = m.Groups[1].Value, value = m.Groups[2].Value;
                if (property.StartsWith("--", StringComparison.Ordinal)) continue;
                var line = text.Take(m.Index).Count(c => c == '\n') + 1;
                if (property.StartsWith("margin", StringComparison.Ordinal) || property.StartsWith("padding", StringComparison.Ordinal))
                    foreach (Match n in Regex.Matches(value, @"-?(\d+(?:\.\d+)?)px"))
                        if (!Steps.Contains(float.Parse(n.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture))) yield return ("간격 단계 밖(4 · 8 · 12 · 16 · 24 · 32 · 48 · 64 · 96)", $"{file}:{line} {property} {n.Value}");
                foreach (Match c in Regex.Matches(value, @"rgba?\([^)]*\)|#[0-9a-fA-F]{3,8}\b"))
                    if (!Regex.IsMatch(c.Value, @",\s*0(\.0+)?\s*\)$") || !c.Value.StartsWith("rgba", StringComparison.Ordinal)) yield return ("직접 적은 색(역할 변수로)", $"{file}:{line} {property}");
            }
        }

        // 프로젝트 UI 폴더의 USS가 가진 클래스 모두.
        static HashSet<string> KnownClasses()
        {
            var known = new HashSet<string>(StringComparer.Ordinal);
            if (!Directory.Exists(UiFolder)) return known;
            foreach (var path in Directory.GetFiles(UiFolder, "*.uss", SearchOption.AllDirectories))
                foreach (Match m in Regex.Matches(Regex.Replace(File.ReadAllText(path), @"/\*.*?\*/", "", RegexOptions.Singleline), @"\.([A-Za-z_][\w-]*)")) known.Add(m.Groups[1].Value);
            return known;
        }

        static List<string> Questions()
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(UiCheck).Assembly);
            var path = package == null ? "" : Path.Combine(package.resolvedPath, "Documentation~/AI/Modules/UI-Check.md");
            return File.Exists(path) ? File.ReadAllLines(path).Where(l => l.StartsWith("- [ ]", StringComparison.Ordinal)).ToList() : new List<string>();
        }
    }
}
