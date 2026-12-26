using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace GBible.EditorTools
{
    // 플레이 요청의 단계 가운데 AI가 손과 눈으로 하는 것(PlayHands · PlaySight). 여러 화면에 걸친 단계는 끝난 뒤에 다음 단계로 간다.
    //   press <키> [초]          눌렀다 뗀다(기본 톡). 여럿은 W+Shift, 마우스 mouse.left, 패드 pad.a
    //   hold <키> · release [키]  누르고 있기 시작 · 떼기(비우면 모두)
    //   point <자리> [| 초]       마우스를 그 자리로(초를 주면 그동안 끌고 간다)
    //   tap <자리> [| 키]         가리키고 누른다(기본 mouse.left)
    //   drag <자리> -> <자리> [| 초]   잡아서 끌어 놓는다(기본 0.4초)
    //   scroll <칸>               휠(위 = +)
    //   stick <left|right> <x>,<y> [초]   패드 스틱(초를 주면 그 뒤 가운데로)
    //   type <화면 ID>/<칸> = <글>  글 칸에 글 넣기
    //   see [물체 이름]           판의 값과 누를 수 있는 것(또는 그 이름의 물체들)을 결과에
    //   until <조건> [| 초]       될 때까지 기다린다(기본 10초, 0이면 지금 되었는지만). 안 되면 ✗
    //   pilot <이름> [초]         [PlayPilot] 함수에게 맡긴다(기본 30초)
    //   stay [초]                게임을 멈춘 채 다음 요청을 기다린다(기본 300초). 결과를 보고 다음 단계를 정할 수 있다
    public static partial class PlayRequests
    {
        const string StayKey = "MomoiProject.Play.StayUntil";
        const double Tapped = 0.06, StayDefault = 300;

        static IEnumerator _act;
        static string _actHead, _actResult;
        static int _actFrame;

        static double Seconds(string text, double otherwise) =>
            double.TryParse((text ?? "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds) ? Math.Max(0, seconds) : otherwise;

        // "앞 | 뒤" → 앞 · 뒤(없으면 빈 글).
        static (string what, string more) Bar(string arg)
        {
            var bar = arg.LastIndexOf('|');
            return bar < 0 ? (arg.Trim(), "") : (arg.Substring(0, bar).Trim(), arg.Substring(bar + 1).Trim());
        }

        // "앞 3" → 앞 · 3. 끝이 수가 아니면 초가 없는 것이다(숫자 키는 'press 1'처럼 혼자 온다).
        static (string what, double seconds) Tail(string arg, double otherwise)
        {
            var space = arg.LastIndexOf(' ');
            return space > 0 && double.TryParse(arg.Substring(space + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds)
                ? (arg.Substring(0, space).Trim(), Math.Max(0, seconds)) : (arg.Trim(), otherwise);
        }

        // 손과 눈의 단계면 true. 바로 끝난 것은 result, 여러 화면에 걸친 것은 _act.
        static bool Act(string verb, string arg, out string result)
        {
            var hands = PlayHands.Current;
            result = null;
            switch (verb)
            {
                case "press":
                {
                    var (keys, seconds) = Tail(arg, Tapped);
                    _act = Press(hands, keys, seconds);
                    return true;
                }
                case "hold":
                    hands.Hold(arg);
                    result = "누르고 있음";
                    return true;
                case "release":
                    hands.Release(arg);
                    result = "뗌";
                    return true;
                case "point":
                {
                    var (target, more) = Bar(arg);
                    _act = Point(hands, target, Seconds(more, 0));
                    return true;
                }
                case "tap":
                {
                    var (target, key) = Bar(arg);
                    _act = Tap(hands, target, key.Length > 0 ? key : "mouse.left");
                    return true;
                }
                case "drag":
                {
                    var (way, more) = Bar(arg);
                    var arrow = way.IndexOf("->", StringComparison.Ordinal);
                    if (arrow < 0) result = "✗ drag <자리> -> <자리> 로 적으세요";
                    else _act = Drag(hands, way.Substring(0, arrow), way.Substring(arrow + 2), Seconds(more, 0.4));
                    return true;
                }
                case "scroll":
                    hands.Scroll(float.TryParse(arg, NumberStyles.Float, CultureInfo.InvariantCulture, out var notches) ? notches : 1);
                    result = "굴림";
                    return true;
                case "stick":
                    _act = Stick(hands, arg);
                    return true;
                case "type":
                    result = Type(arg);
                    return true;
                case "see":
                    result = PlaySight.Look(arg, hands);
                    return true;
                case "until":
                {
                    var (condition, more) = Bar(arg);
                    _act = Until(condition, Seconds(more, 10));
                    return true;
                }
                case "pilot":
                {
                    var (name, seconds) = Tail(arg, 30);
                    _act = Pilot(hands, name, seconds);
                    return true;
                }
            }
            return false;
        }

        // 하던 것을 화면 한 장만큼 나아간다. 끝났으면 결과를 적는다.
        static void Advance()
        {
            if (Time.frameCount == _actFrame) return;
            _actFrame = Time.frameCount;
            try
            {
                if (_act.MoveNext()) return;
            }
            catch (Exception e)
            {
                _actResult = "✗ " + (e.InnerException ?? e).Message;
                if (PlayHands.Current.Ready) PlayHands.Current.Release();
            }
            Append($"{_actHead} — {_actResult}");
            _act = null;
            _nextStep = EditorApplication.timeSinceStartup + 0.05;
        }

        // 초만큼, 그리고 게임이 적어도 화면 두 장은 볼 때까지.
        static IEnumerator Pass(double seconds)
        {
            var until = EditorApplication.timeSinceStartup + seconds;
            for (int frames = 0; frames < 2 || EditorApplication.timeSinceStartup < until; frames++) yield return null;
        }

        static IEnumerator Press(PlayHands hands, string keys, double seconds)
        {
            hands.Hold(keys);
            for (var pass = Pass(seconds); pass.MoveNext();) yield return null;
            hands.Release(keys);
            for (var pass = Pass(0); pass.MoveNext();) yield return null;
            _actResult = seconds > Tapped ? $"{seconds.ToString("0.##", CultureInfo.InvariantCulture)}초 누름" : "누름";
        }

        static Vector2 Aim(PlayHands hands, string target) =>
            PlaySight.Aim(target, hands.Ready ? hands.Pointer : PlaySight.ScreenSize / 2, out var screen) is string problem ? throw new InvalidOperationException(problem) : screen;

        static string Where(Vector2 screen)
        {
            var over = PlaySight.Over(screen);
            return PlaySight.Place(screen) + (over.Length > 0 ? $" · 맨 위의 화면 요소 {over}" : " · 월드");
        }

        static IEnumerator Move(PlayHands hands, Vector2 to, double seconds)
        {
            var from = hands.Pointer;
            var start = EditorApplication.timeSinceStartup;
            for (double part = 0; seconds > 0 && part < 1;)
            {
                part = Math.Min(1, (EditorApplication.timeSinceStartup - start) / seconds);
                hands.Point(Vector2.Lerp(from, to, (float)part));
                yield return null;
            }
            hands.Point(to);
            for (var pass = Pass(0); pass.MoveNext();) yield return null;
        }

        static IEnumerator Point(PlayHands hands, string target, double seconds)
        {
            var to = Aim(hands, target);
            for (var move = Move(hands, to, seconds); move.MoveNext();) yield return null;
            _actResult = "가리킴 " + Where(to);
        }

        static IEnumerator Tap(PlayHands hands, string target, string key)
        {
            var to = Aim(hands, target);
            for (var move = Move(hands, to, 0); move.MoveNext();) yield return null;
            var where = Where(to);   // 누르면 화면이 바뀔 수 있어 먼저 본다
            for (var press = Press(hands, key, Tapped); press.MoveNext();) yield return null;
            _actResult = "누름 " + where;
        }

        static IEnumerator Drag(PlayHands hands, string from, string to, double seconds)
        {
            var start = Aim(hands, from);
            for (var move = Move(hands, start, 0); move.MoveNext();) yield return null;
            var first = Where(start);
            hands.Hold("mouse.left");
            for (var pass = Pass(Tapped); pass.MoveNext();) yield return null;
            var end = Aim(hands, to);   // 잡은 뒤에 찾는다(잡으면 자리가 바뀌는 화면이 있다)
            for (var move = Move(hands, end, seconds); move.MoveNext();) yield return null;
            var last = Where(end);
            hands.Release("mouse.left");
            for (var pass = Pass(0); pass.MoveNext();) yield return null;
            _actResult = $"끌어 놓음 {first} → {last}";
        }

        static IEnumerator Stick(PlayHands hands, string arg)
        {
            var parts = arg.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 3 || parts[0] != "left" && parts[0] != "right" || !float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var x) || !float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var y))
                throw new ArgumentException("stick <left|right> <x>,<y> [초] 로 적으세요");
            hands.Stick(parts[0] == "left", new Vector2(x, y));
            _actResult = "기울임";
            if (parts.Length < 4) yield break;
            for (var pass = Pass(Seconds(parts[3], 0)); pass.MoveNext();) yield return null;
            hands.Stick(parts[0] == "left", Vector2.zero);
            for (var pass = Pass(0); pass.MoveNext();) yield return null;
            _actResult = "기울였다가 놓음";
        }

        static string Type(string arg)
        {
            var equals = arg.IndexOf(" = ", StringComparison.Ordinal);
            if (equals < 0) return "✗ type <화면 ID>/<칸> = <글> 로 적으세요";
            var problem = PlaySight.Element(arg.Substring(0, equals).Trim(), out var element);
            if (problem != null) return "✗ " + problem;
            var field = element as INotifyValueChanged<string>;
            if (field == null || element is Label || element is Button) return "✗ 글을 넣는 칸이 아님";
            if (!element.enabledInHierarchy) return "✗ 꺼진 칸";
            element.Focus();
            field.value = arg.Substring(equals + 3);
            return "넣음";
        }

        static IEnumerator Until(string condition, double seconds)
        {
            var start = EditorApplication.timeSinceStartup;
            var next = 0.0;
            while (true)
            {
                var now = EditorApplication.timeSinceStartup;
                if (now >= next)
                {
                    next = now + 0.1;
                    if (PlaySight.Is(condition, out var value)) { _actResult = $"됨({(now - start).ToString("0.0", CultureInfo.InvariantCulture)}초 뒤) — 지금 {value}"; yield break; }
                    if (now - start >= seconds) { _actResult = $"✗ {seconds.ToString("0.#", CultureInfo.InvariantCulture)}초 안에 되지 않음 — 지금 {value}"; yield break; }
                }
                yield return null;
            }
        }

        static IEnumerator Pilot(PlayHands hands, string name, double seconds)
        {
            var all = TypeCache.GetMethodsWithAttribute<PlayPilotAttribute>().ToList();
            var method = all.FirstOrDefault(m => m.GetCustomAttribute<PlayPilotAttribute>().Name == name);
            if (method == null) throw new ArgumentException($"'{name}' 조작이 없음(있는 것: {(all.Count == 0 ? "없음" : string.Join(" · ", all.Select(m => m.GetCustomAttribute<PlayPilotAttribute>().Name)))})");
            if (!method.IsStatic || method.ReturnType != typeof(bool) || method.GetParameters().Length != 1 || method.GetParameters()[0].ParameterType != typeof(PlayHands))
                throw new ArgumentException("[PlayPilot] 함수의 모양은 static bool 이름(PlayHands hands)");
            var step = (Func<PlayHands, bool>)Delegate.CreateDelegate(typeof(Func<PlayHands, bool>), method);
            var start = EditorApplication.timeSinceStartup;
            hands.Notes.Clear();
            hands.Elapsed = 0;
            var done = false;
            while (!done && hands.Elapsed < seconds)
            {
                done = !step(hands);
                yield return null;
                hands.Elapsed = EditorApplication.timeSinceStartup - start;
            }
            if (hands.Ready) hands.Release();
            _actResult = $"{hands.Elapsed.ToString("0.0", CultureInfo.InvariantCulture)}초 조작함({(done ? "스스로 끝냄" : "시간이 다 됨")})" + string.Concat(hands.Notes.Select(n => "\n     " + n));
        }

        // ── 이어서 하기 ───────────────────────────────────────

        // 여기까지의 결과를 쓰고 게임을 얼린다. 다음 요청이 오면 그 자리에서 이어진다.
        static void Stay(double seconds)
        {
            var log = SessionState.GetString(LogKey, "");
            SessionState.SetString(LogKey, "");
            SessionState.SetString(StayKey, (EditorApplication.timeSinceStartup + seconds).ToString(CultureInfo.InvariantCulture));
            State = "staying";
            EditorApplication.isPaused = true;
            WriteResult($"상태: 기다리는 중 — 게임을 멈춰 두었습니다. {seconds.ToString("0", CultureInfo.InvariantCulture)}초 안에 다음 단계를 요청하면 이어집니다" + (log.Contains("✗ ") ? ". 실패한 단계가 있습니다(아래 ✗)." : "."), log);
        }

        static void Staying()
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup < _nextPoll) return;
            _nextPoll = EditorApplication.timeSinceStartup + 0.25;
            if (File.Exists(RequestPath))
            {
                SessionState.SetString(StepsKey, string.Join("\n", File.ReadAllLines(RequestPath).Select(l => l.Split('#')[0].Trim()).Where(l => l.Length > 0)));
                SessionState.SetInt(IndexKey, 0);
            }
            else if (EditorApplication.timeSinceStartup > Seconds(SessionState.GetString(StayKey, ""), 0))
            {
                Append("다음 요청이 오지 않아 끝냈습니다.");
                SessionState.SetString(StepsKey, "");
                SessionState.SetInt(IndexKey, 0);
            }
            else return;
            State = "running";
            EditorApplication.isPaused = false;
            _nextStep = EditorApplication.timeSinceStartup + 0.05;
        }
    }
}
