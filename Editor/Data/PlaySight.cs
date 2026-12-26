using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace GBible.EditorTools
{
    // AI의 눈: 지금 화면과 판을 글로 읽고, 누를 자리를 찾고, 조건이 되었는지 본다(플레이 요청의 see · until · point).
    //   판의 값은 통합 모니터 '지금' 칸에 적은 것(HubProject.Board)을 그대로 읽는다 — 따로 적을 것이 없다.
    internal static class PlaySight
    {
        const int MostElements = 40, MostObjects = 20;
        static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

        internal static Vector2 ScreenSize => Handles.GetMainGameViewSize();

        // ── 자리 ─────────────────────────────────────────────

        // 월드의 자리 → 화면 픽셀(왼쪽 아래가 원점). 카메라 뒤거나 화면 밖이면 false.
        internal static bool OnScreen(Vector3 world, out Vector2 screen)
        {
            screen = default;
            var camera = Camera.main;
            if (camera == null) return false;
            var view = camera.WorldToViewportPoint(world);
            var rect = camera.rect;
            screen = Vector2.Scale(new Vector2(rect.x + view.x * rect.width, rect.y + view.y * rect.height), ScreenSize);
            return view.z > 0 && view.x >= 0 && view.x <= 1 && view.y >= 0 && view.y <= 1;
        }

        // 가리킬 것 → 화면 픽셀. 못 찾으면 까닭을 돌려준다.
        //   <화면 ID>/<요소>[@n] · world:<물체 이름>[@n] · world:(x,y,z) · 50%,30%(왼쪽 위에서) · by 120,-40(지금 자리에서 픽셀, 오른쪽 · 아래가 +)
        internal static string Aim(string target, Vector2 now, out Vector2 screen)
        {
            screen = default;
            target = (target ?? "").Trim();
            if (target.StartsWith("world:", StringComparison.Ordinal))
            {
                var what = target.Substring(6).Trim();
                if (what.StartsWith("(", StringComparison.Ordinal))
                {
                    var at = Numbers(what.Trim('(', ')'));
                    if (at == null || at.Length != 3) return "world:(x,y,z)로 적으세요";
                    return OnScreen(new Vector3(at[0], at[1], at[2]), out screen) ? null : "그 자리는 화면 밖";
                }
                Nth(ref what, out var nth);
                var found = Objects(what);
                if (found.Count == 0) return $"'{what}'(이)라는 물체가 없음";
                if (nth >= found.Count) return $"'{what}'은(는) {found.Count}개뿐";
                return OnScreen(Middle(found[nth]), out screen) ? null : "그 물체는 화면 밖(카메라 뒤 · 옆)";
            }
            if (target.StartsWith("by ", StringComparison.Ordinal))
            {
                var by = Numbers(target.Substring(3));
                if (by == null || by.Length != 2) return "by x,y로 적으세요";
                screen = now + new Vector2(by[0], -by[1]);
                return null;
            }
            if (target.Contains("%"))
            {
                var part = Numbers(target.Replace("%", ""));
                if (part == null || part.Length != 2) return "50%,30%처럼 적으세요";
                screen = Vector2.Scale(new Vector2(part[0] / 100, 1 - part[1] / 100), ScreenSize);
                return null;
            }
            if (!target.Contains("/")) return "가리킬 것은 <화면 ID>/<요소> · world:<물체> · 50%,30% · by x,y";
            var problem = Element(target, out var element);
            if (problem != null) return problem;
            screen = ToScreen(element);
            return Inside(screen) ? null : $"그 요소의 가운데가 게임 화면 밖({Place(screen)} — 게임 화면 {ScreenSize.x:0}×{ScreenSize.y:0})";
        }

        static bool Inside(Vector2 screen) => screen.x >= 0 && screen.y >= 0 && screen.x <= ScreenSize.x && screen.y <= ScreenSize.y;

        static float[] Numbers(string text)
        {
            var parts = text.Split(',');
            var all = new float[parts.Length];
            for (int i = 0; i < parts.Length; i++)
                if (!float.TryParse(parts[i].Trim(), NumberStyles.Float, Culture, out all[i])) return null;
            return all;
        }

        static void Nth(ref string name, out int nth)
        {
            nth = 0;
            var at = name.LastIndexOf('@');
            if (at <= 0 || !int.TryParse(name.Substring(at + 1), out nth)) { nth = 0; return; }
            name = name.Substring(0, at);
        }

        // "<화면 ID>/<요소>[@n]" → 보이고 켜진 요소.
        internal static string Element(string target, out VisualElement element)
        {
            element = null;
            var slash = target.IndexOf('/');
            if (slash < 0) return "<화면 ID>/<요소 이름> 으로 적으세요";
            var screen = GameScreens.Get(target.Substring(0, slash));
            if (screen?.Root == null) return "화면이 열려 있지 않음";
            var name = target.Substring(slash + 1);
            Nth(ref name, out var nth);
            element = screen.Root.Query<VisualElement>(name).ToList().ElementAtOrDefault(nth);
            if (element == null) return "요소가 없음";
            return Visible(element) ? null : "보이지 않는 요소";
        }

        static bool Visible(VisualElement element)
        {
            for (var e = element; e != null; e = e.hierarchy.parent)
                if (e.resolvedStyle.display == DisplayStyle.None) return false;
            return element.resolvedStyle.visibility == Visibility.Visible && element.worldBound.width > 0 && element.worldBound.height > 0;
        }

        static Vector2 ToScreen(VisualElement element)
        {
            var panel = element.panel.visualTree.worldBound;
            var center = element.worldBound.center;
            return Vector2.Scale(new Vector2(center.x / panel.width, 1 - center.y / panel.height), ScreenSize);
        }

        // 그 자리의 맨 위에 있는 화면 요소(없으면 빈 글 — 월드가 받는다).
        internal static string Over(Vector2 screen)
        {
            var root = GameScreens.Overlay?.parent;
            if (root?.panel == null) return "";
            var panel = root.panel.visualTree.worldBound;
            var size = ScreenSize;
            var picked = root.panel.Pick(new Vector2(screen.x / size.x * panel.width, (1 - screen.y / size.y) * panel.height));
            if (picked == null || picked == root || !root.Contains(picked)) return "";
            var named = picked;
            while (named != null && string.IsNullOrEmpty(named.name)) named = named.hierarchy.parent;
            return named?.name ?? picked.GetType().Name;
        }

        internal static string Place(Vector2 screen)
        {
            var size = ScreenSize;
            return $"{(screen.x / size.x * 100).ToString("0", Culture)}%,{((1 - screen.y / size.y) * 100).ToString("0", Culture)}%";
        }

        // 이름이 같은 물체(없으면 이름에 그 글이 든 것). 화면 가운데에 가까운 것부터, 화면 밖은 뒤에 카메라에서 가까운 차례로.
        static List<Transform> Objects(string name)
        {
#if UNITY_6000_7_OR_NEWER
            var all = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude);
#else
            var all = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
#endif
            var found = all.Where(t => t.name == name).ToList();
            if (found.Count == 0) found = all.Where(t => t.name.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            var eye = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
            return found.Select(t => (t, at: Middle(t))).Select(o => (o.t, o.at, seen: OnScreen(o.at, out var screen), screen))
                .OrderBy(o => o.seen ? 0 : 1).ThenBy(o => o.seen ? (o.screen - ScreenSize / 2).magnitude : (o.at - eye).magnitude).Select(o => o.t).ToList();
        }

        static Vector3 Middle(Transform of)
        {
            var renderers = of.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is ParticleSystemRenderer)).ToList();
            if (renderers.Count > 0)
            {
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                return bounds.center;
            }
            if (of.GetComponentInChildren<Collider>() is Collider solid) return solid.bounds.center;
            return of.GetComponentInChildren<Collider2D>() is Collider2D flat ? flat.bounds.center : of.position;
        }

        // ── 읽기 ─────────────────────────────────────────────

        // 비우면 판의 값 + 열린 화면에서 누를 수 있는 것, 글을 적으면 그 이름의 물체들.
        internal static string Look(string what, PlayHands hands)
        {
            var text = new StringBuilder();
            if (!string.IsNullOrEmpty(what))
            {
                var single = what.IndexOf('@') > 0;
                Nth(ref what, out var which);
                var found = Objects(what);
                if (single) found = found.Skip(which).Take(1).ToList();
                if (found.Count == 0) return $"'{what}'(이)라는 물체가 없음";
                text.Append($"물체 {found.Count}개");
                foreach (var one in found.Take(MostObjects))
                {
                    var at = Middle(one);
                    text.Append($"\n     {one.name} — 월드 ({at.x.ToString("0.0", Culture)},{at.y.ToString("0.0", Culture)},{at.z.ToString("0.0", Culture)}) · {(OnScreen(at, out var screen) ? "화면 " + Place(screen) : "화면 밖")}");
                }
                return text.ToString();
            }
            text.Append("마우스 ").Append(hands.Ready ? Place(hands.Pointer) : "아직 안 씀").Append(" · 누르고 있는 것 ").Append(hands.Held.Any() ? string.Join("+", hands.Held) : "없음");
            foreach (var (area, line) in Board()) text.Append($"\n     [{area}] {line}");
            foreach (var screen in GameScreens.All.Where(s => s.Root != null))
            {
                text.Append($"\n     화면 {screen.Id}");
                var names = new Dictionary<string, int>();
                var shown = 0;
                foreach (var element in screen.Root.Query<VisualElement>().ToList())
                {
                    if (string.IsNullOrEmpty(element.name)) continue;
                    names.TryGetValue(element.name, out var nth);
                    names[element.name] = nth + 1;
                    if (element.pickingMode != PickingMode.Position || element.name.StartsWith("unity-", StringComparison.Ordinal) || !Visible(element)) continue;
                    if (++shown > MostElements) continue;
                    var word = element.Query<TextElement>().ToList().Select(t => t.text).FirstOrDefault(t => !string.IsNullOrWhiteSpace(t)) ?? "";
                    word = word.Replace('\n', ' ');
                    text.Append($"\n       {element.name}@{nth}{(word.Length > 0 ? $" \"{(word.Length > 24 ? word.Substring(0, 24) + "…" : word)}\"" : "")} {Place(ToScreen(element))}{(Inside(ToScreen(element)) ? "" : " 화면 밖")}{(element is Button ? " 버튼" : "")}{(element.enabledInHierarchy ? "" : " 꺼짐")}");
                }
                if (shown > MostElements) text.Append($"\n       … {shown - MostElements}개 더");
            }
            return text.ToString();
        }

        // 통합 모니터 '지금' 칸의 줄들(공용 구역은 빼고).
        static IEnumerable<(string area, string line)> Board()
        {
            foreach (var area in HubBoard.Known.Areas)
            {
                if (area.Shared || !area.Shown) continue;
                foreach (var line in area.Words()) yield return (area.IsFlow ? "흐름" : area.Title, line);
            }
        }

        // ── 조건 ─────────────────────────────────────────────

        static readonly Regex Compare = new Regex(@"^(.+?)\s*(<=|>=|!=|<|>|=)\s*(.+)$");

        // 되었으면 true. now = 지금 값(결과에 적는다).
        //   open <화면 ID> · closed <화면 ID> · exists <물체> · gone <물체> · <모니터의 이름(앞에 구역 이름을 붙여도 된다)> < · <= · > · >= · = · != <값>
        internal static bool Is(string condition, out string now)
        {
            var space = condition.IndexOf(' ');
            var verb = space < 0 ? condition : condition.Substring(0, space);
            var arg = space < 0 ? "" : condition.Substring(space + 1).Trim();
            var compare = Compare.Match(condition);
            if (!compare.Success && arg.Length > 0)
                switch (verb)
                {
                    case "open":
                    case "closed":
                        var open = GameScreens.IsOpen(arg);
                        now = open ? "열려 있음" : "닫혀 있음";
                        return open == (verb == "open");
                    case "exists":
                    case "gone":
                        var count = Objects(arg).Count;
                        now = count + "개";
                        return count > 0 == (verb == "exists");
                }
            if (!compare.Success) throw new ArgumentException("조건은 '<이름> < 값' · open/closed <화면 ID> · exists/gone <물체>");
            var name = compare.Groups[1].Value.Trim();
            var board = Board().ToList();
            var lines = board.Select(b => b.line).ToList();
            var line = lines.FirstOrDefault(l => l.StartsWith(name, StringComparison.Ordinal)) ?? board.Select(b => b.area + " " + b.line).FirstOrDefault(l => l.StartsWith(name, StringComparison.Ordinal)) ?? lines.FirstOrDefault(l => l.Contains(name));
            if (line == null)
            {
                now = $"모니터에 '{name}'이(가) 없음";
                return false;
            }
            var rest = line.Substring(line.IndexOf(name, StringComparison.Ordinal) + name.Length).Trim();
            now = rest;
            return Holds(rest, compare.Groups[2].Value, compare.Groups[3].Value.Trim());
        }

        // 수끼리면 크기를, 아니면 그 글이 들었는지를 본다. "1:30"은 90초.
        internal static bool Holds(string now, string sign, string want)
        {
            var left = First(now);
            var right = Whole(want);
            if (left == null || right == null)
            {
                if (sign == "=") return now.Contains(want);
                if (sign == "!=") return !now.Contains(want);
                return false;
            }
            switch (sign)
            {
                case "<": return left < right;
                case "<=": return left <= right;
                case ">": return left > right;
                case ">=": return left >= right;
                case "=": return Math.Abs(left.Value - right.Value) < 1e-6;
                default: return Math.Abs(left.Value - right.Value) >= 1e-6;
            }
        }

        const string NumberPattern = @"(-?\d+):(\d\d)|-?\d[\d,]*(?:\.\d+)?";
        static double? First(string text) => Read(Regex.Match(text, NumberPattern));
        static double? Whole(string text) => Read(Regex.Match(text, "^(?:" + NumberPattern + ")$"));

        static double? Read(Match match)
        {
            if (!match.Success) return null;
            if (match.Groups[1].Success) return double.Parse(match.Groups[1].Value, Culture) * 60 + double.Parse(match.Groups[2].Value, Culture);
            return double.Parse(match.Value.Replace(",", ""), Culture);
        }
    }
}
