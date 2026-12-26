// 통합 모니터 › 새 대화: 빈 대화를 보이고 있다가 첫말을 보내면 시작한다.
//   Unity는 Claude를 돌리지 않는다. 켜져 있는 대화의 모드(hub-link)가 앱에 새 대화를 시키고, 창은 그 대화로 옮겨 간다.
//   그럴 수 없으면(켜 둔 대화가 없다 · 모드가 옛것이다 · 앱이 받지 않는다) 까닭을 보이고 앱의 새 대화 화면을 쓴 글로 연다.
//   시작하기 전까지 쓴 글은 쓰는 칸에 그대로 있다.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace GBible.EditorTools
{
    [Serializable]
    public sealed class HubFresh
    {
        [Serializable]
        sealed class Kept   // 코드를 다시 읽어도 남는 것
        {
            public bool showing, inApp;
            public string before = "", given = "", made = "", cause = "";
            public long asked;
        }

        [SerializeField] Kept _now = new Kept();
        const string None = "이어진 대화가 없어 여기서 바로 시작할 수 없습니다.";
        const string Old = "Claude 앱을 껐다 켜야 여기서 바로 시작할 수 있습니다. 지금 켜 둔 대화는 새 기능이 들어오기 전에 열렸습니다.";
        const string Away = "휴대폰이나 브라우저 등 다른 곳에서 말한 대화라서, 앱이 여기서 시작하는 것을 받지 않았습니다. 이 컴퓨터의 Claude 앱에서 그 대화에 한마디 하면 다음부터 바로 시작됩니다.";
        const string Refused = "앱이 여기서 시작하는 것을 받지 않았습니다. 앱이 댄 까닭은 Console에 적었습니다.";

        HubOrder _start;                 // 앱에 시킨 것(끝나면 null)
        string _cannot = "";             // 지금 보내도 여기서 바로 시작되지 않는 까닭(된다면 "")
        string _body = "";
        List<HubAttachment> _with = new List<HubAttachment>();

        public Action<string> ToApp = HubLink.NewInApp;             // 시험에서 바꿔 끼운다
        public Func<string, string> NameOf = HubLink.InApp;

        public bool Showing => _now.showing;                        // 아직 시작하지 않은 새 대화를 보고 있다
        public bool Starting => _start != null || _now.made.Length > 0;
        public string Given => _now.given;                          // 보낼 때 쓰는 칸에 있던 글
        public bool Took(HubAttachment one) => _with.Contains(one);
        public string Status => Starting ? "새 대화를 시작하고 있습니다." : "";
        public string Note => _now.inApp ? _now.cause + "\n\n앱에 열린 화면에서 보내기를 누르면 시작되고, 여기도 그 대화로 바뀝니다."
            : _cannot.Length > 0 && !Starting ? _cannot + "\n\n지금 보내면 앱의 새 대화 화면이 쓴 글로 열립니다."
            : "첫말을 보내면 새 대화가 시작됩니다.";

        public void Show(string before)
        {
            if (!Starting) _now = new Kept { showing = true, before = Showing ? _now.before : before };
        }

        // 다른 대화로 갔다. 시켜 둔 것이 있으면 그 끝은 계속 본다.
        public void Leave()
        {
            _now.showing = false;
            if (!Starting) Settle();
        }

        public void Settle() => (_now, _with) = (new Kept(), new List<HubAttachment>());

        // 새 대화를 시킬 대화: 앞에 보던 것이 먼저, 그것이 할 수 없으면 켜져 있는 다른 것.
        HubHolder By(List<HubHolder> all)
        {
            var on = all.Where(h => HubLine.Of(h.Session) != null).ToList();
            var by = on.OrderByDescending(h => h.Session == _now.before).FirstOrDefault(h => HubLine.Of(h.Session)?.Can.Contains("new") == true);
            _cannot = by != null ? "" : on.Count > 0 ? Old : None;
            return by;
        }

        // 첫말을 보낸다.
        public void Begin(string given, List<HubAttachment> attached, List<HubHolder> all)
        {
            if (Starting) return;
            (_now.showing, _now.inApp, _now.given, _now.asked) = (true, false, given, DateTime.UtcNow.Ticks);
            _with = attached.ToList();
            _body = HubSay.Body(given.Trim(), _with);
            var by = By(all);
            if (by == null) Give(_cannot);
            else _start = HubLine.Order(by.Session, "new", MiniJson.Serialize(HubSay.First(given.Trim(), _with)));
        }

        void Give(string cause)
        {
            (_now.inApp, _now.cause) = (true, cause);
            ToApp(_body);
        }

        // 자주 불린다. 시작된 대화의 세션(아직이면 ""). told = 알릴 말.
        public string Look(List<HubHolder> all, out string told)
        {
            told = "";
            if (_start != null)
            {
                if (!_start.Done) return "";
                var start = _start;
                _start = null;
                _now.made = start.Made;
                if (start.Made.Length > 0) { }
                else if (start.Lost) told = "앱과 끊겨 새 대화가 시작됐는지 알 수 없습니다. '지난 대화'를 먼저 봐 주세요.";
                else if (!Showing) told = "새 대화를 시작하지 못했습니다. 쓴 글은 쓰는 칸에 있습니다.";
                else
                {
                    var away = start.Why.Contains("Remote Control");   // 앱은 원격으로 말하는 중이라 거절할 때 늘 이 말로 시작한다
                    if (!away) Debug.Log("통합 모니터: 앱이 새 대화를 받지 않았습니다.\n" + start.Why);
                    Give(away ? Away : Refused);
                    told = "앱의 새 대화 화면을 열었습니다.";
                }
            }
            if (Showing && !Starting) By(all);
            if (_now.asked == 0) return "";
            var asked = new DateTime(_now.asked, DateTimeKind.Utc);
            var waited = (DateTime.UtcNow - asked).TotalSeconds;
            // 앱이 알려 준 이름으로 찾는다. 이름을 끝내 알 수 없으면 그 뒤에 켜진 것으로 본다.
            bool Mine(HubHolder h)
            {
                var name = _now.made.Length > 0 ? NameOf(h.Session) : "";
                return name.Length > 0 ? name == _now.made : h.Since > asked && (_now.made.Length == 0 || waited > 20);
            }
            var begun = all.Where(h => File.Exists(HubOrigins.FileOf(h.Session)) && Mine(h)).OrderBy(h => h.Since).FirstOrDefault()?.Session ?? "";
            if (begun.Length == 0 && _now.made.Length > 0 && waited > 60)
            {
                told = "새 대화가 시작됐지만 찾지 못했습니다. '지난 대화'나 앱에서 열어 주세요.";
                (_now.made, _now.asked) = ("", 0);
            }
            return begun;
        }
    }
}
