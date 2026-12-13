using System;
using System.Collections.Generic;

namespace GBible.Dialogue
{
    public enum ScenePhase
    {
        Idle,
        // 대사에 들어왔지만 '대사 시작' 신호를 기다린다(연출 중).
        Staging,
        Typing,
        // 글이 다 나왔고 클릭(또는 자동 · 시간 진행)을 기다린다.
        Shown,
        Choosing,
        Ended,
        // 트리거 사이의 트윈만 도는 중(시작 · 넘긴 뒤 · 고른 뒤). 그 토막이 끝나면 흐름이 이어진다. 앞 대사는 화면에 남아 있다.
        Playing,
    }

    public enum SceneEndReason
    {
        // 결과 노드에 닿았다.
        Result,
        // 이어지지 않은 흐름 점에서 끝났다(결과 이름은 기본 이름). Node · Port가 끊긴 곳이다.
        DanglingFlow,
        // Stop으로 멈췄다(결과 없음).
        Stopped,
        // 첫 대사 · 선택 전의 값 바꾸기가 실패해 열지 못했다(결과 없음).
        Failed,
    }

    public readonly struct SceneEnd
    {
        public readonly SceneEndReason Reason;
        // 결과 이름(스토리 지도에 넘길 것). 멈춤 · 실패면 null.
        public readonly string Result;
        public readonly string Node;
        public readonly string Port;

        public SceneEnd(SceneEndReason reason, string result, string node, string port)
        {
            Reason = reason;
            Result = result;
            Node = node;
            Port = port;
        }

        public bool HasResult => Reason == SceneEndReason.Result || Reason == SceneEndReason.DanglingFlow;
    }

    public enum ChoiceLock
    {
        None,
        // 보일 조건이 안 맞는다.
        Condition,
        // 비용이 모자란다.
        Cost,
    }

    // 지금 떠 있는 고를 것 하나.
    public readonly struct StoryChoice
    {
        // 선택 노드의 options에서의 자리.
        public readonly int Index;
        public readonly ChoiceOption Option;
        public readonly string Text;
        public readonly ChoiceLock Lock;

        public StoryChoice(int index, ChoiceOption option, string text, ChoiceLock lockedBy)
        {
            Index = index;
            Option = option;
            Text = text;
            Lock = lockedBy;
        }

        public string OptionId => Option.id;
        // 거짓이면 흐리게 보이고 고를 수 없다.
        public bool Enabled => Lock == ChoiceLock.None;
    }

    // 대화 로그 한 줄(대사 또는 플레이어가 고른 것).
    public sealed class StoryLogEntry
    {
        public string Speaker;
        public string SpeakerName;
        public string Text;
        public bool Thought;
        public bool IsChoice;
        // 글의 원본(언어가 바뀌면 다시 만든다).
        public LineNode Line;
        public ChoiceOption Option;
    }

    // 장면 진행 기록(저장용): 어디서 시작했고, 분기 · 선택 · 프로젝트 흐름 노드에서 어느 쪽으로 갔고, 몇 번 멈췄는지.
    // 이어 할 때는 같은 길을 조용히 다시 밟아(값 바꾸기 · 신호 · 한 번짜리 연출은 다시 하지 않고, 조건도 다시 보지 않는다) 그때의 화면을 만든다.
    [Serializable]
    public sealed class SceneProgress
    {
        public string scene = "";
        public string entry = "";
        // 일어난 순서대로: 분기 결과("true"/"false") · 고른 것의 ID("ID" 또는 "ID/확률 결과 ID") · 고를 것이 없어 지나간 선택("noChoice")
        // · 프로젝트 흐름 노드가 고른 점("flow:점").
        public List<string> decisions = new List<string>();
        // 멈춘 곳(대사 · 선택)의 수. 지금 멈춘 곳까지 센다.
        public int stops;
        // 지금 멈춘 노드(대사 · 선택. 첫 멈춤 전이면 빈 값).
        public string node = "";

        public SceneProgress Clone() => new SceneProgress { scene = scene, entry = entry, decisions = new List<string>(decisions), stops = stops, node = node };
    }

    // 읽은 대사 기록(대사 키). 세이브 칸과 상관없이 남길 것이라 게임 쪽이 따로 저장한다(JsonUtility로 저장할 수 있는 모양).
    [Serializable]
    public sealed class StoryReadRecord
    {
        public List<string> lines = new List<string>();

        [NonSerialized] Dictionary<string, bool> _lookup;

        public bool Contains(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            return Lookup().ContainsKey(key);
        }

        // 새로 읽은 것이면 참.
        public bool Add(string key)
        {
            if (string.IsNullOrEmpty(key) || Lookup().ContainsKey(key)) return false;
            lines.Add(key);
            _lookup[key] = true;
            return true;
        }

        public void Clear()
        {
            lines.Clear();
            _lookup = null;
        }

        // 목록을 밖에서 고쳤으면(불러오기) 다시 센다.
        Dictionary<string, bool> Lookup()
        {
            if (_lookup != null && _lookup.Count == lines.Count) return _lookup;
            _lookup = new Dictionary<string, bool>(StringComparer.Ordinal);
            foreach (var line in lines)
                if (!string.IsNullOrEmpty(line))
                    _lookup[line] = true;
            return _lookup;
        }
    }

    // 리치 텍스트 글자 수: 화면 글자가 태그로 먹는 것만 태그로 본다("<주인공>"처럼 태그가 아닌 꺾쇠 글은 글자다).
    public static class RichTextLength
    {
        static readonly string[] TagNames =
        {
            "a", "align", "allcaps", "alpha", "b", "br", "color", "cspace", "font", "font-weight", "gradient", "i", "indent",
            "line-height", "line-indent", "link", "lowercase", "margin", "margin-left", "margin-right", "mark", "material", "mspace",
            "nobr", "noparse", "page", "pos", "rotate", "s", "size", "smallcaps", "space", "sprite", "strikethrough", "style",
            "sub", "sup", "u", "uppercase", "voffset", "width",
        };

        // 태그를 뺀 글자 수(타이핑이 세는 글자).
        public static int Visible(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            var count = 0;
            var noparse = false;
            for (var i = 0; i < text.Length; i++)
            {
                var tag = text[i] == '<' ? TagLength(text, i, noparse) : 0;
                if (tag == 0)
                {
                    count++;
                    continue;
                }
                var name = TagName(text, i);
                if (name == "noparse") noparse = text[i + 1] != '/';
                i += tag - 1;
            }
            return count;
        }

        // 보이는 글자 count개가 끝나는 자리(문자열 위치). 바로 뒤에 붙은 태그는 앞쪽에 넣는다(닫는 태그가 숨는 쪽으로 가지 않게).
        // 타이핑 표시: text.Substring(0, at) + "<alpha=#00>" + text.Substring(at).
        public static int IndexAfterVisible(string text, int count)
        {
            if (string.IsNullOrEmpty(text) || count <= 0) return 0;
            var seen = 0;
            var noparse = false;
            for (var i = 0; i < text.Length; i++)
            {
                var tag = text[i] == '<' ? TagLength(text, i, noparse) : 0;
                if (tag == 0)
                {
                    if (seen == count) return i;
                    seen++;
                    continue;
                }
                var name = TagName(text, i);
                if (name == "noparse") noparse = text[i + 1] != '/';
                i += tag - 1;
            }
            return text.Length;
        }

        // text[index]에서 시작하는 태그의 길이(태그가 아니면 0). <noparse> 안이면 </noparse>만 태그다.
        static int TagLength(string text, int index, bool noparse)
        {
            var name = TagName(text, index);
            if (name == null) return 0;
            if (noparse && !(name == "noparse" && text[index + 1] == '/')) return 0;
            var quote = '\0';
            for (var i = index + 1; i < text.Length; i++)
            {
                var c = text[i];
                if (quote != '\0')
                {
                    if (c == quote) quote = '\0';
                    continue;
                }
                if (c == '"' || c == '\'') quote = c;
                else if (c == '>') return i - index + 1;
                else if (c == '<') return 0;
            }
            return 0;
        }

        // 알려진 태그 이름(소문자). 아니면 null.
        static string TagName(string text, int index)
        {
            var i = index + 1;
            if (i < text.Length && text[i] == '/') i++;
            var start = i;
            while (i < text.Length && text[i] != '>' && text[i] != '=' && text[i] != ' ' && text[i] != '<') i++;
            if (i >= text.Length || text[i] == '<' || i == start) return null;
            var name = text.Substring(start, i - start).ToLowerInvariant();
            if (name[0] == '#') return IsHexColor(name) ? "color" : null;
            return Array.IndexOf(TagNames, name) >= 0 ? name : null;
        }

        static bool IsHexColor(string name)
        {
            if (name.Length != 4 && name.Length != 5 && name.Length != 7 && name.Length != 9) return false;
            for (var i = 1; i < name.Length; i++)
                if (!Uri.IsHexDigit(name[i]))
                    return false;
            return true;
        }
    }
}
