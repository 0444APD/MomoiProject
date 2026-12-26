// 통합 모니터 › 창이 함께 쓰는 것: 창이 부품에게 해 주는 일 · 알림 한 줄 · 접고 펴는 묶음.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine.UIElements;

namespace GBible.EditorTools
{
    // 값 · 목록 · 명령을 담는 창(통합 모니터 · 상세 창). 부품은 어느 창에 있는지 모른다.
    public interface IHubHost
    {
        bool Run(HubCommand command);
        void Tell(string text, bool bad = false);
        void Attach(HubAttachment attachment);
        // 그것의 상세 창을 연다. key = HubSubject, from = 누른 자리(옆에 띄운다).
        void OpenSheet(string key, VisualElement from);
    }

    // 창 아래에 잠깐 뜨는 알림. 명령도 여기서 돌려 결과를 바로 알린다.
    public sealed class HubTold : Label
    {
        double _until, _sureUntil;
        string _sure = "";

        public HubTold()
        {
            AddToClassList("hub-told");
            pickingMode = PickingMode.Ignore;
        }

        public void Tell(string said, bool bad = false)
        {
            text = said;
            EnableInClassList("hub-told--bad", bad);
            AddToClassList("hub-told--on");
            _until = EditorApplication.timeSinceStartup + (bad ? 6 : 2);
        }

        public void Tick()
        {
            if (EditorApplication.timeSinceStartup > _until) RemoveFromClassList("hub-told--on");
        }

        // 잃는 것이 있는 명령은 4초 안에 한 번 더 눌러야 한다. 실행했으면 true.
        public bool Run(HubCommand command)
        {
            var loses = command.Loses;
            if (loses.Length > 0 && (_sure != command.Name || EditorApplication.timeSinceStartup > _sureUntil))
            {
                _sure = command.Name;
                _sureUntil = EditorApplication.timeSinceStartup + 4;
                Tell($"{loses}. 한 번 더 누르면 실행합니다: {command.Name}", true);
                return false;
            }
            _sure = "";
            try
            {
                command.Run();
                Tell(command.Name);
            }
            catch (Exception e) { Tell((e.InnerException ?? e).Message, true); }
            return true;
        }
    }

    // 접고 펴는 묶음. 개발자가 접고 편 것은 key로 기억한다. 접혀 있으면 안을 읽지 않는다.
    sealed class HubFold : VisualElement
    {
        const string Folds = "Areas";
        readonly string _key;
        readonly Func<string> _brief;
        readonly Action _tick;
        readonly Label _arrow = HubUi.Text("", "hub-dim hub-tree__arrow"), _note = HubUi.Text("", "hub-dim hub-one hub-fold__brief");
        public readonly VisualElement Body = HubUi.Box("hub-fold__body");
        bool _open;

        public HubFold(string key, string title, bool open, Func<string> brief, Action tick, string look = "")
        {
            _key = key;
            _brief = brief;
            _tick = tick;
            var kept = HubStore.List(Folds, Array.Empty<string>());
            _open = open ? Array.IndexOf(kept, "-" + key) < 0 : Array.IndexOf(kept, "+" + key) >= 0;
            var head = HubUi.Button("", () => { Keep(!_open); Tick(); }, "hub-row hub-fold__head " + look);
            head.name = "hub-fold";
            head.Add(_arrow);
            head.Add(HubUi.Text(title, "hub-fold__title"));
            head.Add(_note);
            Add(head);
            Add(Body);
        }

        void Keep(bool open)
        {
            _open = open;
            HubStore.Save(Folds, HubStore.List(Folds, Array.Empty<string>()).Where(k => k.Length > 0 && k.Substring(1) != _key).Append((open ? "+" : "-") + _key).ToArray());
        }

        public void Tick()
        {
            _arrow.text = _open ? "▾" : "▸";
            _note.text = _brief == null || _open ? "" : HubArea.Safe(_brief, "");
            Body.Show(_open);
            if (_open) _tick?.Invoke();
        }
    }

    // 이름과 값이 있는 한 줄(막대가 붙기도 한다). 값이 빈 글이면 줄이 숨는다 — 지금 뜻이 없는 값.
    sealed class HubPiece
    {
        public VisualElement View, Line;
        public Action Tick;

        public static HubPiece Fact(IHubHost host, string name, Func<string> value, Func<HubValue> edit)
        {
            var line = HubUi.Box("hub-fact", HubUi.Text(name, "hub-dim hub-fact__name"));
            var view = HubUi.Box("", line);
            var put = Put(host, line, view, value, edit, "hub-fact__value");
            return new HubPiece { View = view, Line = line, Tick = () => view.Show(put().Length > 0) };
        }

        // warn = 거의 바닥나면 경고 색으로(얼마나 했는지를 보이는 막대는 끈다). 끝이 없으면(0) 수만 보인다.
        public static HubPiece Gauge(IHubHost host, string name, Func<double> now, Func<double> max, Func<HubValue> edit, bool warn)
        {
            var bar = new HubMeter { Low = warn ? 0.3f : 0 };
            var line = HubUi.Box("hub-fact", HubUi.Text(name, "hub-dim hub-fact__name"));
            var view = HubUi.Box("hub-gauge", line);
            var put = Put(host, line, view, () => GaugeText(now(), max()), edit, "hub-fact__value");
            view.Add(bar);
            return new HubPiece
            {
                View = view, Line = line,
                Tick = () =>
                {
                    put();
                    var most = HubArea.Safe(max, 0);
                    bar.Show(most > 0);
                    bar.Set(HubArea.Safe(now, 0), most);
                },
            };
        }

        public static string GaugeText(double now, double max) => HubValues.Text(Math.Round(now, 1)) + (max > 0 ? " / " + HubValues.Text(Math.Round(max, 1)) : "");

        // 값의 글을 line에 넣는다. edit가 있으면 누를 수 있는 글이 되고, 고를 것은 under에 펼쳐진다. 돌려주는 것 = 다시 읽고 그 글을 준다.
        public static Func<string> Put(IHubHost host, VisualElement line, VisualElement under, Func<string> text, Func<HubValue> edit, string look)
        {
            if (edit == null)
            {
                var label = HubUi.Text("", look);
                line.Add(label);
                return () => label.text = HubArea.Safe(text, "—") ?? "";
            }
            var box = new HubValueBox(host, edit, text, look + " hub-edit");
            line.Add(box);
            under.Add(box.Below);
            return box.Tick;
        }
    }
}
