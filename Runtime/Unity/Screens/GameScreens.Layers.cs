using System;
using System.Collections.Generic;
using System.Linq;
using GBible.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace GBible
{
    // 화면의 층(AI/Modules/UI-Screens.md 3-1): 화면을 바꾸는 것은 맨 위의 층만 바꾸는 것이다. 뒤의 층은 살아 있고 배경은 그대로다.
    //   쌓기   Open(id)  — 위에 연다. 아래 화면은 닫히지 않고 내용만 숨는다(DB › 화면 '아래 화면'). 닫으면 스크롤 · 고르던 것까지 그대로 돌아온다.
    //   바꾸기 Swap(id)  — 맨 위의 화면만 치우고 그 자리에 연다. 이미 아래에 열려 있는 화면이면 그 위의 것만 치운다.
    //   배경   DB › 화면 '함께 깔 배경' — 같은 배경을 쓰는 화면끼리 바뀌는 동안 배경 화면은 닫히지 않는다.
    //   뒷배경 같은 종류의 뒷배경(블러 · UI 배경)이 겹치거나 이어지면 하나를 함께 쓴다 — 깜빡이지 않고, 블러를 두 번 하지 않는다.
    //   치우기 DB › 화면 '가려지면 치운다' — 무거운 화면은 가려질 때 닫고 드러날 때 같은 값으로 다시 연다.
    public static partial class GameScreens
    {
        // 아래 화면이 가려져도 계속 보일 요소(배경 그림 · 피격 표시). 그 요소를 품은 부모도 남는다.
        public const string StayClass = "momoi-stay";

        sealed class Suspended
        {
            public string Id;
            public object Argument;
            public ScreenLayer Layer;
            public int Turn;
            public List<Suspended> Resume;

            public bool Under(Entry entry) => Layer < entry.Layer || (Layer == entry.Layer && Turn < entry.Turn);
        }

        static VisualElement _spare;            // 이 프레임에 닫힌 화면의 뒷배경 — 이어서 여는 화면이 물려받는다
        static ScreenBackdrop _spareKind;
        static int _spareFrame = -1;
        static int _turn;
        static int _hold;                       // 0보다 크면 층 맞추기를 미룬다(바꾸는 도중)
        static string _openingBackground;

        // 맨 위의 화면을 치우고 그 자리에 연다: 여는 화면의 층에서 맨 위의 것 하나와, 그보다 위의 층의 것이 치워진다(알림은 그대로).
        // 이미 열려 있는 화면이면 그 위의 것만 치우고 그 화면으로 돌아간다(이때 argument는 쓰지 않는다).
        public static GameScreen Swap(string id, object argument = null)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("화면 ID가 비었습니다.", nameof(id));
            if (!Data.TryGetValue(id, out var data)) throw new InvalidOperationException($"[MomoiProject] 없는 화면 '{id}'입니다(DB › 화면).");
            var order = Order();
            var open = EntryOf(id);
            var layer = open?.Layer ?? data.layer;
            var last = order.LastOrDefault(e => e.Layer == layer && !e.IsBackground);
            var from = open != null ? order.IndexOf(open) + 1 : last != null ? order.IndexOf(last) : order.FindIndex(e => e.Layer > layer);
            var gone = from < 0 ? new List<Entry>() : order.Skip(from).Where(e => !e.IsBackground).Reverse().ToList();
            var resume = new List<Suspended>();
            GameScreen screen;
            _hold++;
            try
            {
                foreach (var entry in gone)
                {
                    // 치워 둔 화면은 그 자리의 화면이 이어받는다(열려 있던 화면으로 돌아가는 것이면 그 아래의 것만).
                    resume.AddRange(entry.Resume);
                    entry.Resume.Clear();
                    CloseEntry(entry);
                }
                screen = Open(id, argument);
                var now = EntryOf(id);
                now?.Resume.AddRange(resume.Where(s => s.Id != id && s.Under(now)));
            }
            finally { _hold--; }
            Arrange();
            return screen;
        }

        // ── 안쪽 ────────────────────────────────────────────────

        // 아래에서 위로(알림 층은 빼고). 배경 화면이 맨 아래.
        static List<Entry> Order() => OpenEntries.Where(e => e.Layer != ScreenLayer.Toast).OrderBy(e => e.IsBackground ? -1 : (int)e.Layer).ToList();

        // 화면을 여닫을 때마다: 위에서부터 보며 아래의 내용을 숨기고 되살리고, 겹친 뒷배경을 하나로 모은다.
        static void Arrange()
        {
            if (_hold > 0 || _layers == null) return;
            var order = Order();
            var reach = 0;                      // 위의 화면들이 숨기는 범위: 1 = 창 · 팝업, 2 = HUD까지, 3 = 배경까지(통째로 덮음)
            Entry above = null;
            var unload = new List<(Entry entry, Entry by)>();
            for (var i = order.Count - 1; i >= 0; i--)
            {
                var entry = order[i];
                var covered = reach >= (entry.IsBackground ? 3 : entry.Layer == ScreenLayer.Base ? 2 : 1);
                if (covered && !entry.IsBackground && entry.Screen.Data.unloadCovered) unload.Add((entry, above));
                Cover(entry, covered);
                var own = Reach(entry.Screen.Data);
                if (own <= 0) continue;
                if (own >= reach || above == null) above = entry;
                reach = Mathf.Max(reach, own);
            }

            Entry root = null;                  // 바로 아래에서 뒷배경을 내주는 화면
            foreach (var entry in order)
            {
                if (entry.Kind != ScreenBackdrop.Plain && !entry.IsBackground)
                {
                    Share(entry, root != null && root.Kind == entry.Kind ? root : null);
                    if (entry.SharedFrom == null) root = entry;
                }
                if (!entry.Screen.IsCovered) root = null;   // 내용이 보이는 화면 위에서는 제 뒷배경이 그것까지 흐려야 한다
            }

            foreach (var (entry, by) in unload)
            {
                if (by == null || !OpenEntries.Contains(entry) || !OpenEntries.Contains(by)) continue;
                by.Resume.Add(new Suspended { Id = entry.Screen.Id, Argument = entry.Screen.Argument, Layer = entry.Layer, Turn = entry.Turn, Resume = entry.Resume.ToList() });
                entry.Resume.Clear();
                CloseEntry(entry);
            }
        }

        static int Reach(ScreenData data) => data.below switch
        {
            ScreenBelow.Keep => 0,
            ScreenBelow.Windows => 1,
            ScreenBelow.All => 2,
            _ => data.backdrop == ScreenBackdrop.Ui ? 3 : data.backdrop == ScreenBackdrop.Blur ? 1 : 0,
        };

        static void Cover(Entry entry, bool covered)
        {
            var screen = entry.Screen;
            if (screen.IsCovered == covered) return;
            screen.IsCovered = covered;
            if (covered)
            {
                // 가려진 버튼이 Enter로 눌리지 않게 고르던 것을 놓았다가, 드러나면 되돌린다.
                entry.Focused = screen.Root.focusController?.focusedElement;
                if (entry.Focused is VisualElement focused && screen.Root.Contains(focused)) focused.Blur();
                else entry.Focused = null;
                Collect(screen.Root, entry.Hidden);
            }
            foreach (var element in entry.Hidden) ScreenMotion.Cover(element, covered);
            if (!covered)
            {
                entry.Hidden.Clear();
                if (entry.Dirty) DrawEntry(entry);
                // 되살아난 스타일이 적용된 뒤에야 고를 수 있다.
                if (entry.Focused is VisualElement back)
                    back.schedule.Execute(() =>
                    {
                        if (!screen.IsCovered && back.focusController != null && back.focusController.focusedElement == null) back.Focus();
                    }).StartingIn(50);
                entry.Focused = null;
            }
            try { screen.OnCover(covered); }
            catch (Exception e) { Debug.LogException(e); }
        }

        // 숨길 요소: 남길 것(momoi-stay)이 없으면 통째로, 있으면 그것을 품은 줄기만 두고 나머지를.
        static void Collect(VisualElement element, List<VisualElement> into)
        {
            if (element.ClassListContains(StayClass)) return;
            if (element.Q(className: StayClass) == null)
            {
                into.Add(element);
                return;
            }
            foreach (var child in element.hierarchy.Children()) Collect(child, into);
        }

        // 뒷배경을 아래 화면과 함께 쓴다(제 것은 비운다 — 아래를 누르지 못하게 막는 일은 그대로).
        static void Share(Entry entry, Entry from)
        {
            if (entry.SharedFrom == from || entry.Backdrop == null) return;
            entry.SharedFrom = from;
            entry.Backdrop.style.backgroundColor = from != null ? new StyleColor(Color.clear) : new StyleColor(StyleKeyword.Null);
            entry.Backdrop.style.backdropFilter = from != null ? new StyleList<FilterFunction>(new List<FilterFunction>()) : new StyleList<FilterFunction>(StyleKeyword.Null);
        }

        // 닫히는 화면의 뒷배경: 함께 쓰던 위의 화면이 있으면 그 화면으로 옮기고, 없으면 이 프레임에 이어 열 화면이 물려받게 둔다.
        static void HandOver(Entry entry)
        {
            if (entry.Backdrop == null || entry.Kind == ScreenBackdrop.Plain || entry.SharedFrom != null || !ScreenMotion.Enabled) return;
            var heirs = Order().Where(e => e.SharedFrom == entry).ToList();
            if (heirs.Count == 0)
            {
                (_spare, _spareKind, _spareFrame) = (entry.Backdrop, entry.Kind, Time.frameCount);
                return;
            }
            var heir = heirs[0];
            entry.Backdrop.pickingMode = heir.Backdrop.pickingMode;
            heir.Backdrop.RemoveFromHierarchy();
            heir.Backdrop = entry.Backdrop;
            heir.Backdrop.AddToClassList("momoi-backdrop--kept");
            heir.Host.Insert(0, heir.Backdrop);
            heir.SharedFrom = null;
            foreach (var other in heirs.Skip(1)) other.SharedFrom = heir;
        }

        static VisualElement TakeSpare(ScreenBackdrop kind)
        {
            if (_spare == null || _spareFrame != Time.frameCount || _spareKind != kind) return null;
            var spare = _spare;
            _spare = null;
            spare.RemoveFromHierarchy();
            spare.AddToClassList("momoi-backdrop--kept");
            return spare;
        }

        // ── 배경 화면 ────────────────────────────────────────

        static void OpenBackground(ScreenData data)
        {
            var id = data.background;
            if (string.IsNullOrEmpty(id) || id == data.Id || EntryOf(id) != null) return;
            if (!Data.TryGetValue(id, out _))
            {
                Debug.LogWarning($"[MomoiProject] 화면 '{data.Id}'의 '함께 깔 배경' '{id}'이(가) DB › 화면에 없습니다.");
                return;
            }
            var before = _openingBackground;
            _openingBackground = id;
            try { Open(id); }
            finally { _openingBackground = before; }
        }

        // 프레임 끝에 본다 — 닫고 이어서 여는 사이에 배경이 치워지지 않게.
        static void CloseUnusedBackgrounds()
        {
            for (var i = OpenEntries.Count - 1; i >= 0; i--)
                if (i < OpenEntries.Count && OpenEntries[i].IsBackground && !Uses(OpenEntries[i].Screen.Id)) CloseEntry(OpenEntries[i]);
        }

        // 열려 있거나 치워 둔 화면 가운데 이 배경을 쓰는 것이 있는가.
        static bool Uses(string background)
        {
            foreach (var entry in OpenEntries)
                if (entry.Screen.Data.background == background || Uses(entry.Resume, background)) return true;
            return false;
        }

        static bool Uses(List<Suspended> list, string background)
        {
            foreach (var item in list)
                if ((Data.TryGetValue(item.Id, out var data) && data.background == background) || Uses(item.Resume, background)) return true;
            return false;
        }

        // ── 치워 둔 화면 ─────────────────────────────────────

        // 이 화면에 가려져 치워 둔 것을 있던 자리(더 나중에 연 화면의 아래)에 다시 연다.
        static void Bring(Entry closed)
        {
            if (closed.Resume.Count == 0) return;
            _hold++;
            try { Restore(closed.Resume.ToList()); }
            finally { _hold--; }
            closed.Resume.Clear();
        }

        static void Restore(List<Suspended> items)
        {
            foreach (var item in items)
            {
                if (EntryOf(item.Id) != null) continue;
                Open(item.Id, item.Argument);
                var entry = EntryOf(item.Id);
                if (entry == null) continue;
                entry.Resume.AddRange(item.Resume);
                entry.Turn = item.Turn;
                var over = OpenEntries.Find(e => e != entry && e.Layer == entry.Layer && !e.IsBackground && e.Turn > entry.Turn);
                if (over == null) continue;
                OpenEntries.Remove(entry);
                OpenEntries.Insert(OpenEntries.IndexOf(over), entry);
                entry.Host.PlaceBehind(over.Host);
            }
        }

        // 치워 둔 화면을 닫으라는 것이면 다시 열지 않게 잊는다.
        static bool Forget(string id) => id != null && OpenEntries.Count(e => e.Resume.RemoveAll(s => s.Id == id) > 0) > 0;
    }
}
