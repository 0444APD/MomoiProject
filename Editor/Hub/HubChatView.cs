// 통합 모니터 › 대화 화면: 대화 줄 · 지금 하는 일 · 말 쓰는 칸.
// 이어진 도구 일은 한 줄로 접고(고친 파일만 보인다), 누르면 하나씩 펼친다.
// 허락 · AI가 띄운 선택지 · 멈추기 · 모델과 노력 · 사용량은 HubLine으로 앱과 주고받는다. 이어져 있지 않으면 보이지 않는다(옛 값을 지금 값처럼 보이지 않게).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace GBible.EditorTools
{
    public sealed class HubChatView : VisualElement
    {
        sealed class Row
        {
            public string Key;
            public int Stamp;
            public VisualElement Element;   // 아직 드러내지 않았으면 null일 수 있다
            public List<HubItem> Group;
            public bool Shown;
            public HubItem First => Group[0];
            public int Weight => 60 * Group.Count + Group[0].Text.Length + 300 * Group[0].Attached.Count;   // 자리를 잡고 그리는 데 드는 품(글자 수쯤)
        }

        readonly HubWindow _window;
        readonly ScrollView _scroll;
        readonly VisualElement _column;
        readonly HubSelect _select;      // 끌어서 고르기 · 복사 · 인용
        readonly VisualElement _status;
        readonly Label _statusText;
        Label _note;                     // 새 대화의 빈 칸에 보이는 안내(그 칸이 아니면 null)
        readonly VisualElement _dot;
        readonly VisualElement _composer;
        readonly VisualElement _chips;
        readonly TextField _input;
        readonly Button _send;
        readonly Button _plus;
        readonly VisualElement _plusMenu;
        readonly VisualElement _palette;
        readonly VisualElement _foot, _picker, _limits, _full;
        readonly Button _model, _stop;
        readonly List<Row> _rows = new List<Row>();
        readonly HashSet<string> _open = new HashSet<string>();   // 펼친 것

        HubChat _chat;
        List<HubCommand> _found = new List<HubCommand>();
        int _foundAt;
        bool _follow = true;
        bool _empty, _opening;

        public HubChatView(HubWindow window)
        {
            _window = window;
            AddToClassList("hub-chat");

            _scroll = new ScrollView(ScrollViewMode.Vertical);
            _scroll.AddToClassList("hub-chat__scroll");
            _column = HubUi.Box("hub-column");
            _earlier = HubUi.Text("앞의 대화를 불러오는 중입니다.", "hub-dim hub-chat__earlier");
            _earlier.Show(false);
            _scroll.Add(_earlier);
            _scroll.Add(_column);
            _scroll.verticalScroller.valueChanged += v => { _follow = v >= _scroll.verticalScroller.highValue - 40; Ahead(); };
            _select = new HubSelect(_scroll, _column, Copy, Quote);
            _column.RegisterCallback<GeometryChangedEvent>(_ => { Hold(); if (_follow && !_select.Any) ToEnd(); });   // 글을 고르는 동안에는 새 글이 와도 그 자리에 있다
            _scroll.contentViewport.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                // 폭을 숫자로 정해 준다 — 비율로 두면 글의 높이가 좁은 폭으로 한 번 재어져 대화 끝에 빈 자리가 남는다.
                _column.style.width = Mathf.Min(780, _scroll.contentViewport.layout.width);
                if (_follow) ToEnd();
            });
            Add(_scroll);

            var bottom = HubUi.Box("hub-column hub-bottom");
            Add(bottom);

            _dot = HubUi.Box("hub-dot hub-dot--live");
            _statusText = HubUi.Text("", "hub-dim");
            _stop = HubUi.Button("멈추기", Stop, "hub-button--quiet hub-stop", "지금 하는 일을 멈춥니다. 돌던 명령도 끕니다.");
            _stop.name = "hub-stop";
            _status = HubUi.Box("hub-status", HubUi.Box("hub-status__now", _dot, _statusText), _stop);
            bottom.Add(_status);
            _full = HubUi.Box("hub-card hub-full");
            bottom.Add(_full);

            _palette = HubUi.Box("hub-palette");
            bottom.Add(_palette);
            _chips = HubUi.Box("hub-chips");
            _input = new TextField { multiline = true, value = window.Draft };
            _input.name = "hub-input";
            _input.AddToClassList("hub-input");
            _input.verticalScrollerVisibility = ScrollerVisibility.Auto;
            _input.textEdition.placeholder = "무엇을 할까요?   /를 치면 명령을 바로 실행합니다";
            _input.RegisterValueChangedCallback(e => { window.Draft = e.newValue; Suggest(); Refresh(); Fit(); });
            _input.RegisterCallback<KeyDownEvent>(OnKey, TrickleDown.TrickleDown);

            _send = Human(HubUi.Button("↑", Send, "hub-send", "보내기(Enter) · 줄 바꾸기(Shift+Enter)"), "hub-send");   // AI가 제게 개발자의 말로 말하지 못하게
            // 한 줄: [+] 글 [보내기]. 글이 길어지면 글이 윗줄로 넓어지고 두 단추는 제자리에 남는다.
            // (칸을 옮겨 붙이면 글 쓰던 자리를 잃으므로, 단추를 모서리에 고정하고 글의 여백만 바꾼다.)
            _plus = HubUi.Button("+", () => _plusMenu.Show(_plusMenu.style.display == DisplayStyle.None), "hub-plus", "파일이나 화면을 붙입니다.");
            _plus.name = "hub-plus";
            _plusMenu = HubUi.Box("hub-palette hub-plus__menu",
                HubUi.Button("파일 선택", () => { _plusMenu.Show(false); window.PickFile(); }, "hub-row"),
                HubUi.Button("캡처", () => { _plusMenu.Show(false); window.AttachScreen(); }, "hub-row", "게임 화면을 찍습니다. 게임이 꺼져 있으면 씬 화면을 찍습니다."));
            _plusMenu.Show(false);
            _composer = HubUi.Box("hub-composer", _chips, _input, _plus, _send, _plusMenu);
            _composer.RegisterCallback<GeometryChangedEvent>(_ => Fit());
            RegisterCallback<GeometryChangedEvent>(_ => Fit());
            _composer.RegisterCallback<PointerDownEvent>(e => { if (e.target == _composer) _input.Focus(); });
            void Shut() { _plusMenu.Show(false); _picker.Show(false); }
            _input.RegisterCallback<FocusInEvent>(_ => Shut());
            _scroll.RegisterCallback<PointerDownEvent>(_ => Shut(), TrickleDown.TrickleDown);
            bottom.Add(_composer);

            // 쓰는 칸 아래 얇은 줄: 모델과 노력 · 남은 사용량.
            _picker = HubUi.Box("hub-palette hub-picker");
            _picker.Show(false);
            _model = HubUi.Button("", () => { _picker.Show(_picker.style.display == DisplayStyle.None); DrawPicker(); }, "hub-button--quiet", "이 대화의 모델과 노력을 바꿉니다.");
            _model.name = "hub-model";
            _limits = HubUi.Box("hub-limits");
            _foot = HubUi.Box("hub-foot", _model, HubUi.Box("hub-grow"), _limits);
            _composer.Add(_picker);   // 쓰는 칸 위로 펼친다
            bottom.Add(_foot);

            Suggest();
        }

        public void Bind(HubChat chat)
        {
            _chat = chat;
            _select.Clear();
            _rows.Clear();
            _column.Clear();
            _open.Clear();
            _empty = false;
            _note = null;
            _follow = true;
            _anchor = null;
            Sync();
        }

        // ── 앞뒤로 이어 읽기 ──────────────────────────────────

        readonly Label _earlier;
        VisualElement _anchor;   // 앞에 더 붙는 동안 제자리에 있어야 할 줄
        float _anchorAt;         // 그 줄이 창의 어디에 있나

        float Window => _scroll.contentViewport.layout.height;

        // 위로 올려 앞부분에 가까워지면 다 닿기 전에 미리 읽는다(짧은 덩어리로).
        void Ahead()
        {
            if (_chat != null && !Late && _chat.Top > 0 && Window > 0 && _column.layout.height > 0 && _anchor == null && _scroll.scrollOffset.y < Window * 1.5f) _chat.Older();
        }

        // 앞에 줄이 붙어도 보던 글이 움직이지 않게 한다.
        void Hold()
        {
            if (_anchor == null) return;
            var at = _column.layout.y + _anchor.layout.y - _anchorAt;
            _anchor = null;
            _scroll.verticalScroller.highValue = Mathf.Max(_scroll.verticalScroller.highValue, at);   // 막대의 끝은 배치보다 늦게 맞는다
            _scroll.scrollOffset = new Vector2(0, at);
        }

        // 맨 아래를 보고 있고 위로 여덟 창보다 길어지면 네 창만 남기고 내려놓는다 — 오래 켜 두어도 무거워지지 않는다.
        void Shed()
        {
            if (!_follow || _select.Any || Late || Window <= 0 || _chat.Items.Count < 200 || _column.layout.height < Window * 8) return;
            var keep = _column.layout.height - Window * 4;
            var row = _rows.FirstOrDefault(r => r.Shown && r.Element.layout.y > keep && r.First.At >= 0 && (r.First.Kind == HubItemKind.User || r.First.Kind == HubItemKind.Text));
            if (row != null) _chat.Trim(row.First);
        }

        // 스크롤 막대의 끝은 배치가 끝난 다음에야 맞는다 — 한 박자 뒤에 내린다.
        void ToEnd() => _scroll.schedule.Execute(() =>
        {
            var end = Mathf.Max(0, _scroll.verticalScroller.highValue);   // 글이 짧으면 끝값이 0보다 작다
            // 답을 기다리는 상자가 창보다 길면 끝이 아니라 그 상자의 머리를 보인다(첫 선택지가 가려지지 않게).
            var last = _rows.Count > 0 ? _rows[_rows.Count - 1].Element : null;
            if (last != null && last.ClassListContains("hub-card") && last.layout.height > _scroll.contentViewport.layout.height)
                end = Mathf.Min(end, last.layout.y);
            _scroll.scrollOffset = new Vector2(0, end);
        });

        // ── 대화 줄 ───────────────────────────────────────────

        public void Sync()
        {
            if (_chat == null || _window.Hidden) return;   // 가려져 있으면 다시 보일 때 그린다
            Shed();
            var groups = new List<List<HubItem>>();
            foreach (var item in _chat.Items)
            {
                if (item.Kind == HubItemKind.Ask && item.Answer == HubAnswer.Waiting && _chat.Items.Any(i => i.Kind == HubItemKind.Card && i.Tool == item.Tool)) continue;   // 같은 물음이 답할 수 있는 카드로 있다
                if (item.Kind == HubItemKind.Tool)
                {
                    var last = groups.Count > 0 ? groups[groups.Count - 1] : null;
                    if (last != null && last[0].Kind == HubItemKind.Tool) { last.Add(item); continue; }
                }
                groups.Add(new List<HubItem> { item });
            }

            if (_empty != (groups.Count == 0) || _opening != _chat.Opening)
            {
                _empty = groups.Count == 0;
                _opening = _chat.Opening;
                _column.Clear();
                _rows.Clear();
                if (_empty) _column.Add(Start());
            }
            var had = _rows.ToDictionary(r => r.Key);
            _rows.Clear();
            foreach (var group in groups)
            {
                var key = group[0].Kind + ":" + group[0].Id;
                var stamp = group.Sum(g => g.Version + 1) * 2 + (group[0].Kind == HubItemKind.Tool && _open.Contains(key) ? 1 : 0);
                if (!had.Remove(key, out var row)) row = new Row { Key = key };
                else if (row.Stamp != stamp && row.Element != null)
                {
                    if (group[0].Kind == HubItemKind.Text && row.Element is HubMarkdown text) text.Set(group[0].Text);
                    else { row.Element.RemoveFromHierarchy(); row.Element = row.Shown ? Make(group, key) : null; }
                }
                row.Stamp = stamp;
                row.Group = group;
                _rows.Add(row);
            }
            foreach (var gone in had.Values) gone.Element?.RemoveFromHierarchy();
            Reveal(_rows.Any(r => r.Shown) ? Slice : Screenful);
            _earlier.Show(_chat.Top > 0);
            _select.Renew();
            Refresh();
        }

        void Copy(string text)
        {
            EditorGUIUtility.systemCopyBuffer = text;
            _window.Tell("복사했습니다.");
        }

        // 고른 글을 쓰는 칸에 붙인다. 누가 언제 한 말인지와 기록의 자리도 함께 간다.
        void Quote(List<(HubItem item, string text)> pieces)
        {
            _select.Clear();
            if (pieces.Count > 0) _window.Attach(HubSay.Quote(pieces, _chat.Session));
        }

        // 글의 자리를 잡고 그리는 일은 글자 수만큼 걸린다(수천 자면 0.1초쯤 게임까지 멈춘다).
        // 그래서 줄은 끝(지금 보이는 쪽)부터 한 화면만큼 드러내고, 그 위는 조금씩 잇는다. 남았으면 Late이고 창이 이어서 Sync를 부른다.
        const int Slice = 700, Screenful = 1400;
        public bool Late { get; private set; }
        bool Away => style.display == DisplayStyle.None;   // 다른 칸을 보고 있다

        void Reveal(int most)
        {
            Late = false;
            if (Away) return;
            var held = false;
            for (int i = _rows.Count - 1; i >= 0; i--)
            {
                var row = _rows[i];
                if (row.Shown) continue;
                if (most <= 0) { Late = true; break; }
                if (!held) Grip();
                held = true;
                row.Element ??= Make(row.Group, row.Key);
                row.Element.Show(true);
                row.Shown = true;
                most -= row.Weight;
            }
            var at = 0;
            foreach (var row in _rows)
            {
                if (row.Element == null) continue;
                if (at >= _column.childCount || _column[at] != row.Element) _column.Insert(at, row.Element);
                at++;
            }
        }

        // 다른 칸을 보다가 돌아왔다: 끝을 보고 있었으면 한 화면만 먼저 보이고 위는 잇는다.
        public void Return()
        {
            if (_follow)
                foreach (var row in _rows)
                {
                    row.Shown = false;
                    row.Element?.Show(false);
                }
            Reveal(_follow ? Screenful : int.MaxValue);
        }

        // 위에 줄이 붙어도 움직이지 않게 지금 보이는 첫 줄을 붙잡는다.
        void Grip()
        {
            if (_anchor != null) return;
            var y = _scroll.scrollOffset.y - _column.layout.y;
            _anchor = _rows.FirstOrDefault(r => r.Shown && r.Element.parent == _column && r.Element.layout.yMax > y)?.Element;
            if (_anchor != null) _anchorAt = _column.layout.y + _anchor.layout.y - _scroll.scrollOffset.y;
        }

        // 빈 대화: 무엇과 이어져 있는지, 그리고 이어 갈 수 있는 것.
        VisualElement Start()
        {
            if (_chat.Opening) return HubUi.Text("대화를 불러오는 중입니다.", "hub-dim hub-chat__earlier");
            if (_window.Fresh.Showing) return HubUi.Box("hub-start", HubUi.Text("새 대화", "hub-start__title"), _note = HubUi.Text("", "hub-dim hub-start__note"));
            var box = HubUi.Box("hub-start", HubUi.Text("이어진 대화가 없습니다", "hub-start__title"), HubUi.Text("Claude 앱에서 이 프로젝트 폴더로 대화를 시작하면 여기에 보입니다.", "hub-dim hub-start__note"));
            void Rows(string label, IEnumerable<(string title, string note, Action open)> rows)
            {
                var any = false;
                foreach (var (title, note, open) in rows)
                {
                    if (!any) box.Add(HubUi.Text(label, "hub-dim hub-start__label"));
                    any = true;
                    var row = HubUi.Button("", open, "hub-row");
                    row.Add(HubUi.Text(title, "hub-grow hub-one"));
                    row.Add(HubUi.Text(note, "hub-dim"));
                    box.Add(row);
                }
            }
            Rows("이어 갈 세션", HubOrigins.List(8).Select(o => (o.title, $"{o.place} · {Ago(o.At)}", (Action)(() => _window.Open(o.id)))));
            return box;
        }

        public static string Ago(DateTime at)
        {
            var past = DateTime.Now - at;
            return past.TotalMinutes < 1 ? "방금" : past.TotalHours < 1 ? $"{(int)past.TotalMinutes}분 전" : past.TotalDays < 1 ? $"{(int)past.TotalHours}시간 전" : at.ToString("M월 d일");
        }

        // userData = 그 줄에 든 대화의 토막(인용할 때 누구의 말인지 안다).
        VisualElement Make(List<HubItem> group, string key)
        {
            var made = Draw(group, key);
            made.userData = group[0];
            return made;
        }

        VisualElement Draw(List<HubItem> group, string key)
        {
            var item = group[0];
            switch (item.Kind)
            {
                case HubItemKind.User: return UserRow(item);
                case HubItemKind.Text:
                    var text = new HubMarkdown(item.Text);
                    text.EnableInClassList("hub-md--bad", item.Bad);
                    return text;
                case HubItemKind.Tool: return Work(group, key);
                case HubItemKind.Ask: return Ask(item);
                case HubItemKind.Card: return item.Tool == "AskUserQuestion" ? Choose(item) : Permission(item);
                default: return HubUi.Text(item.Text, "hub-notice", true);
            }
        }

        VisualElement UserRow(HubItem item)
        {
            var bubble = HubUi.Box("hub-user");
            foreach (var a in item.Attached)
            {
                var picture = a.image.Length > 0 ? HubPicture.FromFile(a.image, 280, 360) : HubPicture.FromBytes(a.Bytes, 280, 360);
                var video = HubSay.VideoOf(a);
                if (picture != null)
                {
                    picture.AddToClassList("hub-picture--small");
                    picture.tooltip = a.title + "\n누르면 크게 봅니다.";
                    picture.AddManipulator(new Clickable(() => HubViewer.Open(picture, a.image, a.title, a.Bytes)));
                    bubble.Add(picture);
                }
                else if (video.Length > 0)
                {
                    var one = new HubVideo(video, a.title);
                    one.AddToClassList("hub-video--small");
                    bubble.Add(one);
                }
                else bubble.Add(HubSay.IsQuote(a) ? HubUi.Quote(a) : HubUi.Box("hub-chip", HubUi.Text(a.title, "hub-one")));
            }
            if (item.Text.Length > 0) bubble.Add(HubUi.Text("<line-height=138%>" + item.Text.Replace("<", "<\u200B"), "hub-user__text", true));
            var row = HubUi.Box("hub-user-row", bubble);
            if (item.Word != null) row.Add(Pending(item));
            return row;
        }

        // 아직 대화에 들어가지 않은 말: 언제 들어가는지와 거두기.
        VisualElement Pending(HubItem item)
        {
            var lost = Lost(item.Word);
            var line = HubUi.Box("hub-pending", HubUi.Text(When(item.Word), "hub-dim"));
            if (lost) line.Add(HubUi.Button("다시 보내기", () => { _chat.Again(item); Sync(); }, "hub-button--quiet hub-pending__now", "앱의 대화에 이 말이 보이지 않을 때 누릅니다."));
            if (lost || item.Word.held != 0 || item.Word.State == HubWordState.Waiting) line.Add(HubUi.Button("취소", () => Cancel(item, lost), "hub-button--quiet", "보내지 않고 쓰는 칸에 되돌립니다."));
            return line;
        }

        // 가져간 뒤 30초가 지나도 기록에 없거나, 앱이 받지 않았다. 다시 보낼지는 개발자가 정한다.
        static bool Lost(HubWord word) => word.State == HubWordState.Taken && word.For > 30 || word.State == HubWordState.Refused;

        string When(HubWord word)
        {
            var host = _chat.Host;
            if (word.State == HubWordState.Refused) return "앱이 이 말을 받지 않았습니다. 앱이 댄 까닭은 Console에 적었습니다";
            if (Lost(word)) return "대화에 들어갔는지 확인되지 않습니다";
            if (word.held != 0) return "앱에서 멈춘 대화입니다. 앱이나 휴대폰에서 아무 말이나 한 번 보내면 이어서 들어갑니다";
            if (host == null) return "Claude 앱에서 이 대화를 열면 들어갑니다";
            if (word.State == HubWordState.Stuck || word.file.Length > 0 && !host.Busy && !_chat.Listening && word.State == HubWordState.Waiting && word.For > 3) return $"{host.Place}에서 말을 한 번 하면 함께 읽습니다";
            return host.Waits ? _chat.Asking ? "AI의 물음에 답하면 이어서 읽습니다" : $"{host.Place}에서 AI의 물음에 답하면 이어서 읽습니다" : host.Busy ? "지금 하는 작업 하나가 끝나면 읽습니다" : "보내는 중";
        }

        void Cancel(HubItem item, bool lost)
        {
            if (!_chat.Take(item, lost)) { _window.Tell("이미 대화에 들어갔습니다."); return; }
            _window.Attached.InsertRange(0, item.Attached);
            _input.value = _input.value.Trim().Length > 0 ? item.Text + "\n\n" + _input.value : item.Text;
            Sync();
        }

        // 도구 일 묶음: "읽음 3 · 고침 2" 한 줄 + 고친 파일.
        VisualElement Work(List<HubItem> group, string key)
        {
            var open = _open.Contains(key);
            var box = HubUi.Box("hub-work");
            var words = string.Join(" · ", group.GroupBy(g => HubWords.Kind(g.Tool)).Select(g => $"{g.Key} {g.Count()}"));
            var bad = group.Count(g => g.Bad);
            var head = HubUi.Button("", () =>
            {
                if (!_open.Remove(key)) _open.Add(key);
                Sync();
            }, "hub-work__head");
            head.Add(HubUi.Text(open ? "▾" : "▸", "hub-dim hub-work__arrow"));
            head.Add(HubUi.Text(words, "hub-dim"));
            if (bad > 0) head.Add(HubUi.Text($"실패 {bad}", "hub-bad hub-work__bad"));
            box.Add(head);

            if (!open)
            {
                var files = group.Where(g => HubWords.Kind(g.Tool) == "고침" && g.Done && !g.Bad).GroupBy(g => g.Arg("file_path")).Where(g => g.Key.Length > 0).ToList();
                if (files.Count == 0) return box;
                var list = HubUi.Box("hub-work__files");
                foreach (var file in files.Take(6)) list.Add(FileChip(file.Key, file.Sum(f => HubWords.Lines(f).added), file.Sum(f => HubWords.Lines(f).removed)));
                if (files.Count > 6) list.Add(HubUi.Text($"외 {files.Count - 6}개", "hub-dim"));
                box.Add(list);
                return box;
            }
            foreach (var item in group)
            {
                var detail = HubUi.Box("hub-work__detail");
                detail.userData = item;
                detail.Show(false);
                var line = HubUi.Button("", () =>
                {
                    var show = detail.style.display == DisplayStyle.None;
                    if (show && detail.childCount == 0) Fill(detail, item);
                    detail.Show(show);
                }, "hub-row hub-work__line");
                line.Add(HubUi.Text(HubWords.Kind(item.Tool), "hub-dim hub-work__kind"));
                line.Add(HubUi.Text(HubWords.Target(item), "hub-grow hub-one"));
                var (added, removed) = HubWords.Lines(item);
                if (added > 0) line.Add(HubUi.Text("+" + added, "hub-good"));
                if (removed > 0) line.Add(HubUi.Text("−" + removed, "hub-bad hub-gap-left"));
                if (item.Bad) line.Add(HubUi.Text("실패", "hub-bad hub-gap-left"));
                box.Add(line);
                box.Add(detail);
            }
            return box;
        }

        static VisualElement FileChip(string path, int added, int removed)
        {
            var chip = HubUi.Button("", () => HubUi.OpenFile(path), "hub-chip hub-chip--file", HubChat.Relative(path) + "\n누르면 엽니다.");
            chip.Add(HubUi.Text(Path.GetFileName(path), "hub-one"));
            if (added > 0) chip.Add(HubUi.Text("+" + added, "hub-good hub-gap-left"));
            if (removed > 0) chip.Add(HubUi.Text("−" + removed, "hub-bad hub-gap-left"));
            return chip;
        }

        static void Fill(VisualElement box, HubItem item)
        {
            if (item.Tool == "Edit") box.Add(HubUi.Diff(item.Arg("old_string"), item.Arg("new_string"), 30));
            else if (item.Tool == "Write") box.Add(HubUi.Diff("", item.Arg("content"), 30));
            else if (item.Arg("command").Length > 0) box.Add(HubUi.Code(item.Arg("command"), 12));
            if (item.Text.Length > 0 && (item.Bad || HubWords.Kind(item.Tool) != "고침")) box.Add(HubUi.Code(item.Text, 30));
            if (box.childCount == 0) box.Add(HubUi.Text("남은 내용이 없습니다.", "hub-dim"));
        }

        // ── 답할 것: 허락 · 선택지 ────────────────────────────

        // 사람만 누를 수 있는 단추(도구로 누르기는 거절된다).
        static Button Human(Button button, string name) { button.name = name; button.AddToClassList(HubLine.HumanOnly); return button; }

        void Answered(bool sent)
        {
            if (!sent) _window.Tell("앱에서 이미 답한 물음입니다.");
            _follow = true;
            _chat.Ask(HubLine.Asked(_chat.Session));
            Sync();
        }

        VisualElement Permission(HubItem item)
        {
            var plan = item.Tool == "ExitPlanMode";
            var kind = HubWords.Kind(item.Tool);
            var path = item.Arg("file_path");
            var title = plan ? "이 계획대로 할까요?"
                : kind == "고침" ? $"{Path.GetFileName(path)} 파일을 {(item.Tool == "Write" ? "쓸까요?" : "고칠까요?")}"
                : kind == "명령" ? (item.Arg("description").Length > 0 ? item.Arg("description") : "명령을 돌릴까요?")
                : kind == "웹" ? "웹을 열까요?" : $"도구 '{item.Tool}'를 써도 될까요?";
            var card = HubUi.Box("hub-card", HubUi.Text("허락이 필요합니다", "hub-card__label"), HubUi.Text(title, "hub-card__title", true));
            if (path.Length > 0) card.Add(HubUi.Text(HubChat.Relative(path), "hub-dim", true));
            if (plan) card.Add(new HubMarkdown(item.Arg("plan")));
            else if (item.Tool == "Edit") card.Add(HubUi.Diff(item.Arg("old_string"), item.Arg("new_string")));
            else if (item.Tool == "Write") card.Add(HubUi.Diff("", item.Arg("content")));
            else if (item.Arg("command").Length > 0) card.Add(HubUi.Code(item.Arg("command"), 30));
            else if (item.Input.Count > 0) card.Add(HubUi.Code(string.Join("\n", item.Input.Select(p => $"{p.Key}: {(p.Value is string s ? s : MiniJson.Serialize(p.Value))}")), 30));
            var buttons = HubUi.Box("hub-card__buttons", Human(HubUi.Button(plan ? "이대로 하기" : "허용", () => Answered(HubLine.Permit(item.Asked, true)), "hub-button--main"), "hub-allow"));
            if (!plan && item.Asked.Rules.Count > 0)
                buttons.Add(Human(HubUi.Button("이 대화 동안 허용", () => Answered(HubLine.Permit(item.Asked, true, true)), "", "이 대화가 끝날 때까지 같은 일은 묻지 않습니다."), "hub-allow-session"));
            buttons.Add(Human(HubUi.Button(plan ? "더 고치기" : "거절", () => Answered(HubLine.Permit(item.Asked, false))), "hub-deny"));
            card.Add(buttons);
            return card;
        }

        VisualElement Choose(HubItem item)
        {
            var questions = HubChat.List(item.Input, "questions").OfType<Dictionary<string, object>>().ToList();
            var card = HubUi.Box("hub-card", HubUi.Text("골라 주세요", "hub-card__label"));
            var picked = questions.ToDictionary(q => HubChat.Str(q, "question"), _ => new List<string>());
            var own = questions.ToDictionary(q => HubChat.Str(q, "question"), _ => "");
            // 하나만 고르는 질문 하나면 선택지를 누르는 순간 보낸다. 그 밖에는 다 채우고 '보내기'.
            var single = questions.Count == 1 && !HubChat.Flag(questions[0], "multiSelect");
            string Text(string ask) => string.Join(", ", picked[ask].Concat(own[ask].Length > 0 ? new[] { own[ask] } : Array.Empty<string>()));
            bool Ready() => picked.Keys.All(ask => Text(ask).Length > 0);
            void Answer() { if (Ready()) Answered(HubLine.Reply(item.Asked, picked.Keys.ToDictionary(ask => ask, Text))); }
            var send = Human(HubUi.Button("보내기", Answer, "hub-button--main"), "hub-ask-send");
            var buttons = HubUi.Box("hub-card__buttons", send);
            void Changed()
            {
                send.SetEnabled(Ready());
                buttons.Show(!single || Ready());   // 하나짜리는 직접 썼을 때만 단추가 필요하다
            }
            foreach (var question in questions)
            {
                var ask = HubChat.Str(question, "question");
                var many = HubChat.Flag(question, "multiSelect");
                card.Add(HubUi.Text(ask, "hub-card__title" + (card.childCount > 1 ? " hub-ask__next" : ""), true));
                if (many) card.Add(HubUi.Text("여럿 고를 수 있습니다.", "hub-dim"));
                var options = HubUi.Box("hub-options");
                var other = new TextField();
                void Unpick()
                {
                    picked[ask].Clear();
                    options.Query<Button>().ForEach(b => b.RemoveFromClassList("hub-option--on"));
                }
                foreach (var option in HubChat.List(question, "options").OfType<Dictionary<string, object>>())
                {
                    var label = HubChat.Str(option, "label");
                    // Claude는 추천을 이름 끝의 '(추천)' · '(Recommended)'로 적는다 — 표시로 바꿔 보이고, 답은 원래 이름으로 보낸다.
                    var name = Advised.Replace(label, "");
                    Button row = null;
                    row = Human(HubUi.Button("", () =>
                    {
                        var on = picked[ask].Contains(label);
                        if (!many) { Unpick(); other.value = ""; }
                        if (on) picked[ask].Remove(label); else picked[ask].Add(label);
                        row.EnableInClassList("hub-option--on", !on);
                        Changed();
                        if (single && !on) Answer();
                    }, "hub-option"), "hub-option");
                    var line = HubUi.Box("hub-line", HubUi.Text(name, "hub-option__name"));
                    if (name != label) line.Add(HubUi.Text("추천", "hub-option__advised"));
                    row.Add(line);
                    if (HubChat.Str(option, "description").Length > 0) row.Add(HubUi.Text(HubChat.Str(option, "description"), "hub-dim"));
                    options.Add(row);
                }
                card.Add(options);
                other.name = "hub-ask-own";
                other.AddToClassList("hub-field");
                other.textEdition.placeholder = many ? "직접 쓰기(고른 것에 더합니다)" : "직접 쓰기";
                other.RegisterValueChangedCallback(e =>
                {
                    own[ask] = e.newValue.Trim();
                    if (!many && own[ask].Length > 0) Unpick();
                    Changed();
                });
                other.RegisterCallback<KeyDownEvent>(e =>
                {
                    if (e.keyCode != KeyCode.Return && e.keyCode != KeyCode.KeypadEnter || Composing) return;
                    Eat(e);
                    Answer();
                }, TrickleDown.TrickleDown);
                card.Add(other);
            }
            card.Add(buttons);
            Changed();
            return card;
        }

        // 답이 끝났거나, 앱에서만 답할 수 있는 선택지.
        static VisualElement Ask(HubItem item)
        {
            var box = HubUi.Box("hub-asked");
            var said = item.Text.Split('\n');
            var at = 0;
            foreach (var question in HubChat.List(item.Input, "questions").OfType<Dictionary<string, object>>())
            {
                box.Add(HubUi.Text(HubChat.Str(question, "question"), "hub-dim" + (at > 0 ? " hub-asked__next" : ""), true));
                box.Add(HubUi.Text(item.Answer == HubAnswer.Waiting ? "앱에서 답을 기다리는 중" : item.Answer != HubAnswer.Answered ? "답하지 않음" : at < said.Length ? Advised.Replace(said[at], "") : "", "hub-asked__answer", true));
                at++;
            }
            return box;
        }

        static readonly System.Text.RegularExpressions.Regex Advised =
            new System.Text.RegularExpressions.Regex(@"\s*[(（]\s*(추천|recommended)\s*[)）]", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        // ── 말 쓰는 칸 ────────────────────────────────────────

        public void FocusInput() => _input.Focus();

        void OnKey(KeyDownEvent e)
        {
            var enter = e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter;
            if (_found.Count > 0)
            {
                if (e.keyCode == KeyCode.DownArrow || e.keyCode == KeyCode.UpArrow)
                {
                    _foundAt = (_foundAt + (e.keyCode == KeyCode.DownArrow ? 1 : _found.Count - 1)) % _found.Count;
                    ShowFound();
                    Eat(e);
                    return;
                }
                if (enter && !Composing) { RunFound(_foundAt); Eat(e); return; }
                if (e.keyCode == KeyCode.Escape) { _found.Clear(); ShowFound(); Eat(e); return; }
            }
            // Enter = 보내기, Shift+Enter = 줄 바꾸기. 한글을 짓는 중의 Enter는 글자를 맺는 것이라 보내지 않는다.
            if (enter && !e.shiftKey && !Composing) { Send(); Eat(e); }
            else if (e.keyCode == KeyCode.None && e.character == '\n' && !e.shiftKey) Eat(e);
        }

        void Eat(KeyDownEvent e)
        {
            e.StopImmediatePropagation();
            focusController?.IgnoreEvent(e);
        }

        // 한글을 짓는 중인가. 공개된 길(Input)은 새 입력 방식만 켠 프로젝트에서 막혀, 창이 쓰는 안쪽 값을 읽는다.
        static readonly System.Reflection.PropertyInfo Composition =
            typeof(GUIUtility).GetProperty("compositionString", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        static bool Composing => !string.IsNullOrEmpty(Composition?.GetValue(null) as string);

        void Send()
        {
            if (_input.value.Trim().Length == 0 && _window.Attached.Count == 0) return;
            var gone = _window.Attached.Where(HubSay.Gone).ToList();
            if (gone.Count > 0)
            {
                Refresh();   // 사라진 것을 붉은 이름으로 보인다
                _window.Tell($"붙인 파일이 사라져 보내지 않았습니다: {string.Join(", ", gone.Select(a => a.title))}. 빼거나 다시 붙인 뒤 보내 주세요.", true);
                return;
            }
            if (_chat.Session.Length == 0) { _window.Begin(); return; }   // 새 대화의 첫말
            if (!Say(_input.value.Trim(), _window.Attached)) return;
            _window.Attached.Clear();
            _input.value = "";
            Refresh();
        }

        // 쓰던 글이 새 대화로 갔다. 그 뒤에 고쳐 쓴 것이 있으면 그대로 둔다.
        public void Emptied(string given) { if (_input.value == given) _input.value = ""; }

        // 말을 넣는다. 적지 못했으면 false.
        public bool Say(string text, List<HubAttachment> attached = null)
        {
            try { _chat.Say(text, attached ?? new List<HubAttachment>()); }
            catch (IOException e) { _window.Tell("보내지 못했습니다. " + e.Message, true); return false; }
            _follow = true;
            _select.Clear();
            HubLine.Order(_chat.Session, "usage");
            Sync();
            return true;
        }

        // ── 멈추기 · 모델과 노력 · 사용량 ─────────────────────

        void Stop()
        {
            var now = HubLine.Of(_chat.Session);
            if (now == null || now.Turn.Length == 0) return;
            HubLine.Order(_chat.Session, "stop", now.Turn);
            Tick();
        }

        void Change(string what, string to)
        {
            HubLine.Order(_chat.Session, what, to);
            DrawFoot();
        }

        // 바꾸는 중이면 바뀔 값도. 답이 도는 동안 시킨 것은 그 답이 끝난 뒤에 바뀐다.
        void DrawPicker()
        {
            _picker.Clear();
            var now = HubLine.Of(_chat.Session);
            if (now == null || _picker.style.display == DisplayStyle.None) { _picker.Show(false); return; }
            var model = HubLine.Ordered(_chat.Session, "model")?.To ?? HubModels.Kind(now.Model);
            _picker.Add(HubUi.Text("모델", "hub-dim hub-picker__label"));
            foreach (var kind in HubModels.Kinds)
            {
                var row = HubUi.Button("", () => Change("model", kind), "hub-row" + (kind == model ? " hub-row--on" : ""));
                row.name = "hub-model-" + kind;
                row.Add(HubUi.Text(HubModels.Kind(now.Model) == kind ? HubModels.NameOf(now.Model) : HubModels.NameOf(kind), "hub-grow"));
                var full = now.Limits.FirstOrDefault(l => l.Full && l.For(kind));
                var own = now.Limits.FirstOrDefault(l => l.Scope.Length > 0 && l.For(kind));
                if (full != null) row.Add(HubUi.Text("다 씀 · " + Until(full), "hub-bad"));
                else if (own != null) row.Add(HubUi.Text($"이번 주 {own.Percent:0}%", "hub-dim"));
                _picker.Add(row);
            }
            _picker.Add(HubUi.Text("노력", "hub-dim hub-picker__label"));
            var effort = HubLine.Ordered(_chat.Session, "effort")?.To ?? now.Effort;
            var line = HubUi.Box("hub-efforts");
            foreach (var (id, name) in HubModels.Efforts)
            {
                var button = HubUi.Button(name, () => Change("effort", id), "hub-effort" + (id == effort ? " hub-effort--on" : ""));
                button.name = "hub-effort-" + id;
                line.Add(button);
            }
            _picker.Add(line);
            if (now.Turn.Length > 0) _picker.Add(HubUi.Text("지금 하는 답이 끝나면 바뀝니다.", "hub-dim hub-picker__note"));
        }

        static string Until(HubLimit limit) => limit.Resets == DateTime.MaxValue ? "" : (limit.Resets.Date == DateTime.Today ? limit.Resets.ToString("H:mm") : limit.Resets.ToString("M월 d일 H:mm")) + "에 초기화";

        string _footed = "";   // 지금 그려 둔 것(바뀔 때만 다시 그린다)
        double _heard;         // 앱의 소식을 마지막으로 본 때
        string _turn = "";     // 바로 앞에 본, 도는 답

        void DrawFoot()
        {
            var now = HubLine.Of(_chat.Session);
            var host = _chat.Host;
            var (model, effort) = (HubLine.Ordered(_chat.Session, "model"), HubLine.Ordered(_chat.Session, "effort"));
            // 사용량은 보이는 동안 1분마다, 그리고 답이 끝날 때마다 새로 확인한다(토큰을 쓰지 않는다).
            if (now != null && (now.LimitsAge > 60 || _turn.Length > 0 && now.Turn != _turn)) HubLine.Order(_chat.Session, "usage");
            _turn = now?.Turn ?? "";
            var unread = now == null || now.LimitsAt == DateTime.MinValue;
            var age = !unread && now.LimitsAge > 150 ? (int)(now.LimitsAge / 60) : 0;
            if (now != null || host == null) _heard = EditorApplication.timeSinceStartup;
            var lost = EditorApplication.timeSinceStartup - _heard > 6;   // 막 켜졌을 때는 잠깐 기다린다
            var look = $"{host != null}|" + (now == null ? $"none|{lost}" : $"{unread}|{now.Model}|{now.Effort}|{now.Turn.Length > 0}|{model?.To}|{effort?.To}|{age}|" + string.Join("|", now.Limits.Select(l => $"{l.Name}{l.Percent}{l.Over}{l.Resets.Ticks}")));
            if (look == _footed) return;
            _footed = look;
            _limits.Clear();
            _full.Clear();
            _full.Show(false);
            _foot.style.visibility = host == null ? Visibility.Hidden : Visibility.Visible;
            _model.Show(now != null);
            if (now == null)
            {
                _picker.Show(false);
                if (host != null) _limits.Add(HubUi.Text(lost ? "모델과 사용량을 읽지 못하고 있습니다. 앱을 껐다 켜면 이어집니다." : "앱과 잇는 중", "hub-dim"));
                return;
            }
            var strength = effort != null ? HubModels.EffortName(effort.To) : now.Effort.Length > 0 ? HubModels.EffortName(now.Effort) : "";
            _model.text = HubModels.NameOf(now.Model) + (model != null ? " → " + HubModels.NameOf(model.To) : "") + (strength.Length > 0 ? " · " + strength : "") + (model != null || effort != null ? "(바꾸는 중)" : "") + " ▾";
            DrawPicker();

            var shown = now.Limits.Where(l => l.For(now.Model)).ToList();
            if (unread || now.Limits.Count == 0) _limits.Add(HubUi.Text(unread ? "사용량 확인 중" : "사용량을 읽지 못했습니다", "hub-dim"));
            if (age > 0) _limits.Add(HubUi.Text($"{age}분 전 값", "hub-dim"));
            foreach (var limit in shown)
            {
                var percent = limit.Over ? 0 : limit.Percent;
                var bar = HubUi.Box("hub-limit__bar", HubUi.Box("hub-limit__fill"));
                bar[0].style.width = Length.Percent(Mathf.Clamp((float)percent, 0, 100));
                _limits.Add(HubUi.Box("hub-limit" + (limit.Full ? " hub-limit--full" : percent >= 80 ? " hub-limit--near" : ""), HubUi.Box("hub-line", HubUi.Text(limit.Name, "hub-dim"), HubUi.Text($"{percent:0}%", "hub-limit__value")), bar));
            }
            _limits.tooltip = unread ? "" : string.Join("\n", now.Limits.Select(l => $"{l.Name} {l.Percent:0}% 사용" + (Until(l).Length > 0 ? " · " + Until(l) : ""))) + $"\n{now.LimitsAt.ToLocalTime():H:mm:ss}에 확인";

            // 이 모델을 다 썼으면, 아직 쓸 수 있는 다른 하나를 권한다.
            var stop = shown.FirstOrDefault(l => l.Full);
            if (stop == null) return;
            var other = HubModels.Kinds.FirstOrDefault(k => k != HubModels.Kind(now.Model) && !now.Limits.Any(l => l.Full && l.For(k)));
            _full.Show(true);
            _full.Add(HubUi.Text(other == null ? "모두 소진되었습니다" : $"{HubModels.NameOf(now.Model)}을 다 썼습니다", "hub-card__title"));
            _full.Add(HubUi.Text(Until(stop) + "됩니다.", "hub-dim"));
            if (other != null) _full.Add(HubUi.Box("hub-card__buttons", HubUi.Button($"{HubModels.NameOf(other)} 쓰기", () => Change("model", other), "hub-button--main")));
        }

        // 한 줄에 들어가나. 넓힌 뒤의 폭이 아니라 '한 줄일 때의 폭'으로 재어, 넓혔다 좁혔다를 되풀이하지 않는다.
        void Fit()
        {
            var width = _composer.layout.width;
            var letters = _input.Q<TextElement>(className: "unity-text-element--inner-input-field-component") ?? _input.Q<TextElement>();
            if (float.IsNaN(width) || width <= 0 || letters == null) return;
            var text = _input.value;
            var tall = text.Contains("\n") || letters.MeasureTextSize(text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x > width - 112;
            _composer.EnableInClassList("hub-composer--tall", tall);
            // 늘어나는 끝: 11줄쯤(210), 창이 낮으면 창 높이의 3분의 1. 그 뒤로는 칸 안에서 스크롤된다.
            var field = _input.Q(className: "unity-base-text-field__input");
            if (field != null && layout.height > 0) field.style.maxHeight = Mathf.Clamp(layout.height * 0.36f, 56, 210);
        }

        // "/몹" = 이름에 '몹'이 든 명령을 바로 실행(토큰을 쓰지 않는다). 맞는 명령이 없으면 그대로 Claude에게 간다.
        void Suggest()
        {
            var text = _input.value;
            _found.Clear();
            _foundAt = 0;
            if (text.StartsWith("/", StringComparison.Ordinal) && !text.Contains("\n"))
            {
                var query = text.Substring(1).Trim();
                _found = HubCommands.Find(query).Take(7).ToList();
            }
            ShowFound();
        }

        void ShowFound()
        {
            _palette.Clear();
            _palette.Show(_found.Count > 0);
            for (int i = 0; i < _found.Count; i++)
            {
                var at = i;
                var row = HubUi.Button("", () => RunFound(at), "hub-row" + (i == _foundAt ? " hub-row--on" : ""));
                row.Add(HubUi.Text(_found[i].Name, "hub-grow hub-one"));
                row.Add(HubUi.Text(_found[i].Group, "hub-dim"));
                _palette.Add(row);
            }
        }

        void RunFound(int at)
        {
            if (at >= _found.Count) return;
            var command = _found[at];
            if (_window.Run(command)) _input.value = "";
        }

        // 붙인 것 · 단추 · 상태 줄.
        public void Refresh()
        {
            if (_chat == null) return;
            _chips.Clear();
            _chips.Show(_window.Attached.Count > 0);
            foreach (var a in _window.Attached.ToList()) _chips.Add(HubUi.Chip(a, () => { _window.Attached.Remove(a); Refresh(); }));
            _send.SetEnabled((_input.value.Trim().Length > 0 || _window.Attached.Count > 0) && !(_chat.Session.Length == 0 && _window.Fresh.Starting));
            Tick();
        }

        static string Span(double seconds) => seconds < 3 ? "" : seconds < 60 ? $" · {(int)seconds}초" : seconds < 3600 ? $" · {(int)(seconds / 60)}분 {(int)(seconds % 60)}초" : $" · {(int)(seconds / 3600)}시간 {(int)(seconds % 3600 / 60)}분";

        string _whens = "";   // 지금 보이고 있는, 기다리는 말들의 안내

        // 자주 불린다: 상태 줄만.
        public void Tick()
        {
            if (_chat == null) return;
            Ahead();
            var whens = _chat.Holding ? string.Join("|", _chat.Items.Where(i => i.Word != null).Select(i => When(i.Word))) : "";
            if (whens != _whens) { _whens = whens; _chat.Repaint(); Sync(); return; }
            var host = _chat.Host;
            var text = _chat.Session.Length == 0 ? _window.Fresh.Status
                : host == null ? "이 대화는 지금 켜져 있지 않습니다. 앱에서 열면 이어집니다."
                : host.Waits ? _chat.Asking ? "답을 기다리고 있습니다. 앱이나 휴대폰에서 답해도 됩니다." : $"{host.Place}에서 답을 기다리고 있습니다. 앱이나 휴대폰에서 답해 주세요."
                : host.Busy ? $"{_chat.Doing}{Span((DateTime.UtcNow - host.Turned).TotalSeconds)}"
                : _chat.Hosts > 1 ? "이 대화가 두 곳에 켜져 있습니다. 말이 갈라지지 않게 한 곳은 닫아 주세요." : "";
            _status[0].style.visibility = text.Length > 0 ? Visibility.Visible : Visibility.Hidden;
            _statusText.text = text;
            if (_note != null) _note.text = _window.Fresh.Note;
            _dot.Show(host != null && host.Busy);
            var turn = HubLine.Of(_chat.Session)?.Turn ?? "";
            var stopping = HubLine.Ordered(_chat.Session, "stop");
            _stop.Show(turn.Length > 0);
            _stop.SetEnabled(stopping == null || stopping.To != turn);
            _stop.text = _stop.enabledSelf ? "멈추기" : "멈추는 중";
            DrawFoot();
            _dot.style.opacity = _chat.Working ? 0.45f + 0.55f * Mathf.Abs(Mathf.Sin((float)EditorApplication.timeSinceStartup * 2.4f)) : 1;
        }
    }
}
