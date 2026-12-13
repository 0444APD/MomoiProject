// 씬 모니터를 요청 파일로 조작하고 찍는다 — AI가 플레이 중인 씬 모니터를 직접 눌러 보고 그림으로 확인 · 보고하려고 둔다(GBible의 플레이 요청은 게임 화면만 찍는다).
// 요청: Logs/MomoiProject/Monitor.request(한 줄에 단계 하나, # 뒤는 주석) → 결과: Logs/MomoiProject/MonitorResults.txt, 그림: Logs/MomoiProject/Captures/<이름>.png
// 플레이 중일 때만 돈다(플레이는 GBible의 Play.request가 연다 — 그 안에 wait를 넉넉히 적어 이 단계들이 돌 시간을 준다).
// 첫 줄이 design이면 플레이 전의 창(플로우 화면)을 조작하고 찍는다(node · flow · shot · wait).
//   focus <입력 칸 제목>            그 제목의 입력 칸에 초점을 준다(강조된 모양을 찍을 때)
//   view flow | view monitor        플로우 화면 · 모니터링 화면(창은 플로우 화면으로 시작한다 — 판을 찍으려면 먼저 view monitor)
//   wait <초>
//   stop                            플레이를 끈다(개발자가 직접 켠 플레이를 AI가 꺼야 할 때 — 고친 코드는 플레이가 끝나야 컴파일된다)
//   press <버튼>                    쪽의 기능 버튼
//   press <표>/<줄>/<버튼>          줄 끝의 버튼(줄 = 첫 칸의 글)
//   edit <표>/<줄>/<칸 번호> <값>   지금 값 고치기(칸 번호는 0부터, 값은 숫자 또는 on · off)
//   amount <양>                     기능 버튼이 쓰는 양
//   rewind <글자>                   그 글자가 든 흐름 지점으로 되감기(새것부터 찾는다)
//   undo                            한 행동 되돌리기
//   fire <이벤트 형식 이름> [필드=값 …] [x횟수]
//   scroll <표 이름>                그 표가 맨 위에 오게 스크롤(비우면 맨 위로). side <패널 이름>은 오른쪽 줄
//   select <표>/<줄>                그 카드를 고른다(인스펙터에 뜬다)
//   pile <더미 이름>                '스킬' 표(확장 쪽이 단 표 — 예: 전투)의 더미 팝업을 연다. 비우면 닫는다
//   pick <표>/<도감 ID>             그 표의 '+ 추가'(도감에서 꺼내기)에서 하나를 고른다
//   pick <표>/<버튼>/<고를 것>      그 표의 고르는 버튼(확장 쪽이 단 것)으로 하나를 고른다(고를 것 = 그 버튼 목록의 글 · 도감 ID)
//   fpick <칸> | <칸> …             플로우 화면: 지금 창의 칸들을 고른다('종류 · 대상' · '폴더 · 이름'). 비우면 고르기 풀기
//   group new <이름>|free|fold <이름>|unfold <이름>|tab <이름>|pane <이름>   고른 것을 폴더로 묶기 · 고른 폴더 풀기 · 접기 · 펴기 · 새 탭 · 아래 창에서 열기
//   fmove <칸>/<길> | fmove loose   고른 것을 그 칸의 그 길 뒤로 옮긴다(길을 비우면 선이 빈 점). loose = 선 없이 둔다
//   fcut <칸>/<길>                  그 선을 끊는다
//   fadd node|folder <칸>/<길>      그 칸의 그 길 뒤에 새 노드 · 새 폴더를 만든다(길을 비우면 줄을 따라가는 길)
//   fkind <칸> > <종류>             그 노드의 종류를 정한다(전투 · 장면 · 이벤트 · 분기 · 엔딩)
//   finto <폴더 이름>               고른 것을 그 폴더에 담는다
//   fdel                            고른 것을 지운다
//   fhover <칸>/<길> | fhover off <칸>/<길>   그 자리에 마우스를 올린 것처럼 보인다(＋ · 미리보기) · 거둔다. 폴더 칸만 적으면 그 폴더에 담는 곳
//   fpress <칸>/<길>                그 자리의 ＋를 누른다(고른 것이 없으면 '새 노드 · 새 폴더' 메뉴, 있으면 옮긴다). fpress off = 메뉴 닫기
//   fmenu <줄 이름>                 열린 메뉴(새 노드 · 새 폴더 · 선 끊기)의 그 줄을 누른다
//   fdrag start <칸> | over <칸>/<길> | drop | cancel   끌어 놓기를 흉내 낸다: 집기 · 그 자리 위로 · 놓기 · 그만두기
//   fmouse move|down|rdown|drag|up <칸>[/<길>]   마우스 이벤트를 만들어 보낸다: 그 칸의 한가운데(길까지 적으면 그 뒤의 자리 — '칸/'만 적으면 줄을 따라가는 길). 칸을 비우면 마지막 자리, '+x,y'는 마지막 자리에서 그만큼 옮긴 자리. rdown = 오른쪽 누름
//   fmode graph|timeline            지금 창을 그래프식 · 타임라인식으로 본다. 그래프식에서 fmouse의 '칸/길'은 그 나가는 점이다('시작' = 시작 상자)
//   glink <칸>/<길> > <칸>          그래프식: 그 나가는 점에서 그 칸으로 선을 잇는다(길을 비우면 첫 점. '시작/' = 시작 상자)
//   gmove <칸> > <x>,<y>            그래프식: 그 칸을 그 자리로 옮긴다
//   gadd node|folder <x>,<y>        그래프식: 그 자리에 새 노드 · 새 폴더
//   gauto | gpan <x>,<y> | ghome    그래프식: 자동 정렬 · 화면 자리 · 원점으로
//   topen <칸>                      그 칸(장면 · 이벤트 노드)의 연출(트윈) 탭을 연다. 아래 t… 단계는 연출 탭에서 쓴다 — 노드 이름 = 종류('위치' · 같은 종류의 둘째부터 '위치 2'), 트리거 = T1 · T2 …
//   tadd <종류> [@<줄>] [< <이름>/<점>]   노드를 더한다(줄을 비우면 종류가 정한다 · '< 이름/점'이면 그 점에 잇는다 — 점을 비우면 노드는 '완료', 트리거는 첫 순간)
//   tlink <이름>/<점> > <이름>      선을 잇는다
//   tpreview on|off                 미리보기 무대를 켜고 끈다(노드를 가리지 않게 찍을 때)
//   ttracks on|off                  트랙 보기(등장 ~ 퇴장 구간 · 가변 이름 · 줄 접기)를 켜고 끈다 — off면 전의 그림
//   tinherit on|off | tcarry        이 장면의 지도 노드에 '앞 장면의 무대 이어받기'를 켜고 끈다 · 지금 이어받은 것을 적는다
//   trecord <이름> [세로 픽셀]      지금 연 연출 탭의 장면을 영상으로 굽는다(Captures/<이름>.mp4 · 기다리는 곳마다 잠깐 멈춤 · 자막 = 대사 글 · 소리 없음)
//   twarn                           무대에 없는 대상을 가리키는 노드들을 적는다
//   tnew prop|cut <그림 에셋 경로>   그 그림으로 새 소품 · 새 컷의 줄과 '등장' 노드를 만든다
//   tnudge <가로>,<세로> [휠]       미리보기에서 그만큼(화면 비율) 끈 것처럼 고른 노드를 옮긴다 · 휠 칸 수(+ 키움)
//   tpoint <가로>,<세로>            미리보기의 그 점(0~1, 아래가 0)을 누른 것처럼 — 고른 '바닥 자리로' 모션의 바닥 자리 · 고른 배경의 지평선을 정한다
//   tfold <줄> [on|off]             그 줄을 접거나 편다(on · off를 비우면 뒤집는다)
//   tmenu [<줄>] [@ <x>,<y>]        노드를 더하는 메뉴를 그 줄의 것으로 띄운다(창 안의 그 자리에 — 메뉴를 찍을 때). 닫기는 fpress off
//   tset <이름>/<칸> = <값>         노드 안의 칸을 고친다(칸 = 보이는 이름: 가로 · 지연 · 시간 · 곡선 …)
//   ttype <이름>/<칸> = <값>        같은 일을 화면의 입력 칸을 거쳐 한다(칸에 값을 넣는다)
//   tlane <이름> > <줄> | tnewlane <줄>   노드를 그 줄로 옮긴다 · 빈 줄을 더한다
//   tdel <이름> | tpick <이름>      노드를 지운다 · 고른다(비우면 고르기 풀기)
//   tclick add|del <트리거>         그 트리거 뒤에 클릭 대기를 넣는다 · 그 클릭 대기를 지운다(트리거 상자의 오른쪽 메뉴와 같다)
//   tplay play|back|pause|pass|click|home|seek <초>|speed <배>|from <이름>   재생 막대(back = 되감기, pass = 바리게이트 넘기기, click = 플레이어의 클릭 — 건너뛰기 · 넘기기)
//   tfollow <트리거>/<길>           갈림길에서 그 길을 따라가 본다
//   tstate                          지금 시각 · 그 순간의 인물 값을 결과에 적는다
//   fremember                       이 창도 보기 상태 파일(UserSettings/MomoiProject/FlowView.json)을 읽고 적게 한다(평소 찍는 창은 안 한다)
//   fundo <횟수>                    지도 고친 것을 되돌린다(Ctrl/Cmd + Z와 같다)
//   fzoom <배율>                    지금 창의 확대 배율(0.4 ~ 1.6)
//   fpane <번호>|split|close|main   지금 창을 바꾼다 · 창 나누기 · 창 닫기 · 지금 창을 첫 탭(메인 플로우)으로
//   picker <버튼>                   '스킬' 표의 고르는 팝업(확장 쪽이 단 버튼)을 연다. 비우면 닫는다
//   node <노드 이름>                플로우 줄의 노드를 고른다(이름 = '종류 · 대상', 예: 장면 · intro)
//   flow line | all | follow on|off 플로우 줄: 한 줄로 · 모두 펼치기 · 지금 길 따라가기
//   flow solo|add|fold <노드 이름>/<길 이름>   갈림길의 그 길만 펴기 · 함께 펴기 · 접기
//   shot <이름>                     씬 모니터 창을 PNG로
//   stage demo|extras|cast|next|slow|state|shot|preview   게임 무대 시험: 시험 장면 열기 · 클릭 한 번 · 시간 배율 · 지금 모습 · 찍기(StageDemos)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using GBible;
using GBible.EditorTools.UI;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace GBible.Dialogue
{
    [InitializeOnLoad]
    static class SceneMonitorRemote
    {
        const string Request = "Logs/MomoiProject/Monitor.request";
        const string Results = "Logs/MomoiProject/MonitorResults.txt";
        const string Captures = "Logs/MomoiProject/Captures";
        const float ShotWidth = 1440;
        const float ShotHeight = 1000;

        // 찍을 때만 쓰는 창(개발자가 열어 둔 창 · 배치는 건드리지 않는다). 요청이 끝나면 닫는다.
        static SceneMonitorWindow _own;

        static Queue<string> _steps;
        static StringBuilder _report;
        static double _nextAt;
        static double _checkAt;
        static int _number;
        static string _shot;
        // 플레이 전의 창을 찍는 요청(첫 줄 design).
        static bool _design;

        static SceneMonitorRemote()
        {
            EditorApplication.update += Update;
        }

        static void Update()
        {
            var now = EditorApplication.timeSinceStartup;
            if (_steps == null)
            {
                if (now < _checkAt) return;
                _checkAt = now + 0.5;
                if (!File.Exists(Request)) return;
                var lines = File.ReadAllLines(Request).Select(l => (l.Contains('#') ? l.Substring(0, l.IndexOf('#')) : l).Trim()).Where(l => l.Length > 0).ToList();
                _design = lines.Count > 0 && lines[0] == "design";
                if (_design ? EditorApplication.isPlayingOrWillChangePlaymode : !EditorApplication.isPlaying || GBibleRuntime.Session == null) return;
                if (_design) lines.RemoveAt(0);
                _steps = new Queue<string>(lines);
                _report = new StringBuilder($"# 씬 모니터 요청 결과 — {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n");
                _number = 0;
                _nextAt = now + 0.8;
                Window();
                return;
            }

            if (now < _nextAt) return;
            if (!EditorApplication.isPlaying && !_design)
            {
                _report.AppendLine("✗ 플레이가 끝나 남은 단계를 돌리지 못했습니다: " + string.Join(" | ", _steps));
                Finish();
                return;
            }
            if (_shot != null)
            {
                var name = _shot;
                _shot = null;
                Note(Capture(Window(), name));
                _nextAt = now + 0.2;
                return;
            }
            if (_steps.Count == 0)
            {
                Finish();
                return;
            }

            var step = _steps.Dequeue();
            _number++;
            _report.Append($"{_number}. {step} — ");
            _nextAt = now + 0.35;
            try
            {
                Run(step, now);
            }
            catch (Exception exception)
            {
                Note("✗ " + exception.Message);
            }
        }

        static void Finish()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Results));
            File.WriteAllText(Results, _report.ToString());
            File.Delete(Request);
            _steps = null;
            _report = null;
            if (_own != null) _own.Close();
            _own = null;
        }

        static Vector2 _mouse;

        static void Note(string text) => _report.AppendLine(text);

        static bool Point(string text, out Vector2 point)
        {
            point = default;
            var parts = (text ?? "").Split(',');
            if (parts.Length != 2 || !float.TryParse(parts[0].Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var x) || !float.TryParse(parts[1].Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var y)) return false;
            point = new Vector2(x, y);
            return true;
        }

        static SceneMonitorWindow Window()
        {
            if (_own != null) return _own;
            _own = ScriptableObject.CreateInstance<SceneMonitorWindow>();
            // 찍는 창은 개발자의 보기 상태(탭 · 펴짐 · 화면 자리)를 읽지도 고치지도 않는다.
            _own.RemembersView = false;
            _own.titleContent = new GUIContent("씬 모니터(캡처)");
            var place = new Rect(40, 60, ShotWidth, ShotHeight);
            _own.position = place;
            _own.Show();
            _own.position = place;
            return _own;
        }

        static void Run(string step, double now)
        {
            var space = step.IndexOf(' ');
            var verb = space < 0 ? step : step.Substring(0, space);
            var rest = space < 0 ? "" : step.Substring(space + 1).Trim();
            var window = Window();
            // 올린 상태 · 끄는 중의 표시는 다시 그리면 사라진다 — 그 단계들과 기다림 · 찍기 앞에서는 다시 그리지 않는다.
            if (verb != "wait" && verb != "shot" && verb != "fhover" && verb != "fpress" && verb != "fdrag" && verb != "fmouse" && verb != "fmenu" && verb != "tmenu" && verb != "tstate") window.RefreshNow();
            var page = window.Shown;
            switch (verb)
            {
                case "wait":
                    _nextAt = now + (double.TryParse(rest, NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds) ? seconds : 1);
                    Note("기다림");
                    return;
                case "stop":
                    Note("플레이를 끕니다");
                    EditorApplication.ExitPlaymode();
                    return;
                case "shot":
                    // 다시 그린 뒤 한 박자 쉬고 찍는다.
                    window.Repaint();
                    _shot = rest.Length > 0 ? rest : DateTime.Now.ToString("HHmmss");
                    _nextAt = now + 0.6;
                    return;
                case "amount":
                    window.Options.amount = double.Parse(rest, CultureInfo.InvariantCulture);
                    window.RefreshNow();
                    Note("양 = " + rest);
                    return;
                case "undo":
                    window.UndoOnce();
                    Note(Result(window));
                    return;
                case "view":
                    // view flow | view monitor — 플로우 화면 · 모니터링 화면.
                    window.ShowView(rest == "monitor");
                    Note(window.Monitoring ? "모니터링 화면" : "플로우 화면");
                    return;
                case "focus":
                    Note(window.FocusField(rest) ? "됨" : "✗ 없는 입력 칸");
                    return;
                case "side":
                    Note(window.ScrollTo(rest, true) ? "됨" : "✗ 없는 패널");
                    return;
                case "scroll":
                {
                    // scroll <표 이름> — 그 표가 맨 위에 오게. 비우면 맨 위로.
                    Note(window.ScrollTo(rest) ? "됨" : "✗ 없는 표");
                    return;
                }
                case "stage":
                    // stage demo | next | state | shot <이름> — 게임 무대 시험(StageDemos).
                    Note(StageDemos.Run(rest));
                    return;
            }
            if (page == null)
            {
                Note("✗ 지금 그려진 쪽이 없습니다(세션 없음)");
                return;
            }
            switch (verb)
            {
                case "press":
                {
                    var parts = rest.Split('/');
                    var act = parts.Length == 1 ? page.FindAct(rest) : parts.Length == 3 ? page.Table(parts[0])?.Find(parts[1])?.FindAct(parts[2]) : null;
                    if (act == null)
                    {
                        Note($"✗ 없는 버튼(쪽 '{page.title}': {string.Join(", ", page.acts.Select(a => a.label))})");
                        return;
                    }
                    window.PressAct(act);
                    Note(Result(window));
                    return;
                }
                case "edit":
                {
                    var cut = rest.LastIndexOf(' ');
                    var parts = rest.Substring(0, cut).Split('/');
                    var value = rest.Substring(cut + 1);
                    var edit = parts.Length == 3 ? page.Table(parts[0])?.Find(parts[1])?.EditOf(int.Parse(parts[2])) : null;
                    if (edit == null)
                    {
                        Note("✗ 고칠 수 있는 칸이 아닙니다");
                        return;
                    }
                    if (edit.kind == MonitorEditKind.Flag) edit.flag = value == "on" || value == "true";
                    else edit.number = double.Parse(value, CultureInfo.InvariantCulture);
                    window.CommitEdit(edit);
                    Note(Result(window));
                    return;
                }
                case "rewind":
                {
                    var point = page.flow.FirstOrDefault(f => !f.current && f.label.Contains(rest));
                    if (point == null)
                    {
                        Note($"✗ 없는 지점({string.Join(" | ", page.flow.Select(f => f.label))})");
                        return;
                    }
                    window.PressAct(point.rewind);
                    Note(Result(window) + " ← " + point.label);
                    return;
                }
                case "fire":
                {
                    var words = rest.Split(' ').Where(w => w.Length > 0).ToList();
                    var type = SceneMonitor.EventTypes().FirstOrDefault(t => t.Name == words[0]);
                    if (type == null)
                    {
                        Note("✗ 없는 이벤트");
                        return;
                    }
                    var values = new Dictionary<string, string>();
                    var count = 1;
                    foreach (var word in words.Skip(1))
                    {
                        if (word.StartsWith("x") && int.TryParse(word.Substring(1), out var times)) count = times;
                        else if (word.Contains('=')) values[word.Substring(0, word.IndexOf('='))] = word.Substring(word.IndexOf('=') + 1);
                    }
                    window.FireEvent(type, values, count);
                    Note(Result(window));
                    return;
                }
                case "pile":
                    Note(window.OpenPile(SceneMonitor.SkillTable, rest) ? "됨" : "✗ 없는 더미");
                    return;
                case "pick":
                {
                    var parts = rest.Split('/');
                    var pick = parts.Length == 2 ? page.FindPick(parts[0]) : parts.Length == 3 ? page.FindPick(parts[0], parts[1]) : null;
                    if (pick == null)
                    {
                        Note("✗ 고르는 버튼이 없는 표");
                        return;
                    }
                    window.PickFrom(pick, parts[parts.Length - 1]);
                    Note(Result(window));
                    return;
                }
                case "picker":
                    Note(window.OpenPicker(SceneMonitor.SkillTable, rest) ? "됨" : "✗ 없는 버튼");
                    return;
                case "fpick":
                    Note(window.PickFlow(rest.Length == 0 ? new string[0] : rest.Split('|').Select(k => k.Trim()).ToArray()) ? "됨" : "✗ 없는 칸");
                    return;
                case "group":
                {
                    var gap = rest.IndexOf(' ');
                    var what = gap < 0 ? rest : rest.Substring(0, gap);
                    var groupName = gap < 0 ? "" : rest.Substring(gap + 1).Trim();
                    switch (what)
                    {
                        case "new": Note(window.GroupPicked(groupName) ?? "됨"); break;
                        case "free": Note(window.UngroupPicked() ?? "됨"); break;
                        case "fold": Note(window.FoldGroup(groupName, true) ? "됨" : "✗ 없는 폴더"); break;
                        case "unfold": Note(window.FoldGroup(groupName, false) ? "됨" : "✗ 없는 폴더"); break;
                        case "tab": Note(window.OpenGroup(groupName, false) ? "됨" : "✗ 없는 폴더"); break;
                        case "pane": Note(window.OpenGroup(groupName, true) ? "됨" : "✗ 없는 폴더"); break;
                        default: Note("✗ group new|free|fold|unfold|tab|pane"); break;
                    }
                    window.RefreshNow();
                    return;
                }
                case "fmove":
                {
                    var parts = rest.Split('/');
                    var key = parts[0].Trim();
                    Note(window.MovePickedAfter(key == "loose" ? "" : key, parts.Length > 1 ? parts[1].Trim() : "") ?? "됨");
                    window.RefreshNow();
                    return;
                }
                case "fcut":
                {
                    var parts = rest.Split('/');
                    Note(parts.Length == 2 ? window.CutAfter(parts[0].Trim(), parts[1].Trim()) ?? "됨" : "✗ fcut <칸>/<길>");
                    window.RefreshNow();
                    return;
                }
                case "fadd":
                {
                    var gap = rest.IndexOf(' ');
                    var what = gap < 0 ? rest : rest.Substring(0, gap);
                    var parts = (gap < 0 ? "" : rest.Substring(gap + 1)).Split('/');
                    if (what != "node" && what != "folder") Note("✗ fadd node|folder <칸>/<길>");
                    else Note(window.AddAfter(parts[0].Trim(), parts.Length > 1 ? parts[1].Trim() : "", what == "folder") ?? "됨");
                    window.RefreshNow();
                    return;
                }
                case "fkind":
                {
                    var parts = rest.Split('>');
                    Note(parts.Length == 2 ? window.SetKindOf(parts[0].Trim(), parts[1].Trim()) ?? "됨" : "✗ fkind <칸> > <종류>");
                    window.RefreshNow();
                    return;
                }
                case "finto":
                    Note(window.IntoGroup(rest) ?? "됨");
                    window.RefreshNow();
                    return;
                case "fdel":
                    Note(window.DeletePicked() ?? "됨");
                    window.RefreshNow();
                    return;
                case "fhover":
                {
                    var off = rest.StartsWith("off", StringComparison.Ordinal);
                    var parts = (off ? rest.Substring(3) : rest).Split('/');
                    Note(window.HoverSpot(parts[0].Trim(), parts.Length > 1 ? parts[1].Trim() : "", !off) ?? "됨");
                    return;
                }
                case "fpress":
                {
                    if (rest == "off")
                    {
                        window.CloseMenu();
                        Note("됨");
                        return;
                    }
                    var parts = rest.Split('/');
                    Note(window.PressSpot(parts[0].Trim(), parts.Length > 1 ? parts[1].Trim() : "") ?? "됨");
                    return;
                }
                case "fmenu":
                    Note(window.PressMenu(rest) ?? "됨");
                    return;
                case "fdrag":
                {
                    var gap = rest.IndexOf(' ');
                    var what = gap < 0 ? rest : rest.Substring(0, gap);
                    var parts = (gap < 0 ? "" : rest.Substring(gap + 1)).Split('/');
                    switch (what)
                    {
                        case "start": Note(window.DragFrom(parts[0].Trim()) ?? "됨"); break;
                        case "over": Note(window.DragTo(parts[0].Trim(), parts.Length > 1 ? parts[1].Trim() : "") ?? "됨"); break;
                        case "drop":
                            if (!window.Dragging) Note("✗ 끌고 있는 것이 없습니다.");
                            else
                            {
                                window.DragEnd();
                                Note("됨");
                            }
                            break;
                        case "cancel":
                            window.DragCancel();
                            window.RefreshNow();
                            Note("됨");
                            break;
                        default: Note("✗ fdrag start|over|drop|cancel"); break;
                    }
                    return;
                }
                case "fmouse":
                {
                    // 마우스 이벤트를 만들어 창에 보낸다(올리기 · 누르기 · 끌기가 진짜 이벤트로도 도는지 본다).
                    var gap = rest.IndexOf(' ');
                    var what = gap < 0 ? rest : rest.Substring(0, gap);
                    var where = gap < 0 ? "" : rest.Substring(gap + 1).Trim();
                    var slash = where.IndexOf('/');
                    // '+x,y' = 마지막 자리에서 그만큼 옮긴 자리(빈 곳으로 끌 때).
                    var point = where.StartsWith("+") && Point(where.Substring(1), out var offset)
                        ? _mouse + offset
                        : window.PointOf(slash < 0 ? where : where.Substring(0, slash).Trim(), slash < 0 ? "" : where.Substring(slash + 1).Trim(), slash >= 0);
                    if (point == null && where.Length > 0)
                    {
                        Note("✗ 없는 칸 · 자리");
                        return;
                    }
                    if (point != null) _mouse = point.Value;
                    var type = what == "down" || what == "rdown" ? EventType.MouseDown : what == "up" ? EventType.MouseUp : what == "drag" ? EventType.MouseDrag : what == "move" ? EventType.MouseMove : EventType.Ignore;
                    if (type == EventType.Ignore)
                    {
                        Note("✗ fmouse move|down|rdown|drag|up <칸>[/<길>]");
                        return;
                    }
                    var made = new Event { type = type, mousePosition = _mouse, button = what == "rdown" ? 1 : 0, clickCount = type == EventType.MouseDown || type == EventType.MouseUp ? 1 : 0 };
                    var tree = window.rootVisualElement.panel.visualTree;
                    if (type == EventType.MouseDown)
                        using (var sent = UnityEngine.UIElements.PointerDownEvent.GetPooled(made))
                            tree.SendEvent(sent);
                    else if (type == EventType.MouseUp)
                        using (var sent = UnityEngine.UIElements.PointerUpEvent.GetPooled(made))
                            tree.SendEvent(sent);
                    else
                        using (var sent = UnityEngine.UIElements.PointerMoveEvent.GetPooled(made))
                            tree.SendEvent(sent);
                    Note($"됨 — ({_mouse.x:0}, {_mouse.y:0})");
                    return;
                }
                case "fmode":
                    window.SetGraphMode(rest == "graph");
                    Note("됨");
                    return;
                case "glink":
                {
                    var sides = rest.Split('>');
                    var from = sides[0].Trim();
                    var cut = from.IndexOf('/');
                    Note(sides.Length != 2 ? "✗ glink <칸>/<길> > <칸>" : window.LinkCells(cut < 0 ? from : from.Substring(0, cut).Trim(), cut < 0 ? "" : from.Substring(cut + 1).Trim(), sides[1].Trim()) ?? "됨");
                    window.RefreshNow();
                    return;
                }
                case "gmove":
                {
                    var sides = rest.Split('>');
                    Note(sides.Length == 2 && Point(sides[1], out var spot) ? window.MoveCellTo(sides[0].Trim(), spot) ?? "됨" : "✗ gmove <칸> > <x>,<y>");
                    window.RefreshNow();
                    return;
                }
                case "gadd":
                {
                    var gap = rest.IndexOf(' ');
                    Note(gap > 0 && Point(rest.Substring(gap + 1), out var spot) ? window.AddAtPoint(rest.Substring(0, gap) == "folder", spot) ?? "됨" : "✗ gadd node|folder <x>,<y>");
                    window.RefreshNow();
                    return;
                }
                case "ghome":
                    Note(window.HomeActive() ?? "됨");
                    return;
                case "gauto":
                    Note(window.ArrangeActive() ?? "됨");
                    window.RefreshNow();
                    return;
                case "gpan":
                    if (Point(rest, out var pan)) window.PanActive(pan);
                    Note("됨");
                    return;
                case "topen":
                    Note(window.OpenTweenOf(rest) ?? "됨");
                    window.RefreshNow();
                    return;
                case "tadd":
                {
                    // tadd <종류> [@<줄>] [< <이름>/<점>]
                    var source = "";
                    var text = rest;
                    var arrow = text.IndexOf('<');
                    if (arrow >= 0)
                    {
                        source = text.Substring(arrow + 1).Trim();
                        text = text.Substring(0, arrow).Trim();
                    }
                    var lane = "";
                    var mark = text.IndexOf('@');
                    if (mark >= 0)
                    {
                        lane = text.Substring(mark + 1).Trim();
                        text = text.Substring(0, mark).Trim();
                    }
                    var cut = source.IndexOf('/');
                    Note(window.TweenAddNode(text, lane, cut < 0 ? source : source.Substring(0, cut).Trim(), cut < 0 ? "" : source.Substring(cut + 1).Trim()) ?? "됨");
                    window.RefreshNow();
                    return;
                }
                case "tpreview":
                    Note(window.TweenPreview(rest != "off") ?? "됨");
                    window.RefreshNow();
                    return;
                case "ttracks":
                    Note(window.TweenTracksSet(rest != "off") ?? "됨");
                    window.RefreshNow();
                    return;
                case "tinherit":
                    Note(window.TweenInherit(rest != "off") ?? "됨");
                    window.RefreshNow();
                    return;
                case "tcarry":
                    Note(window.TweenCarryReport());
                    return;
                case "tnew":
                {
                    // tnew prop|cut <그림 에셋 경로>: 아래 패널의 '새 소품 · 새 컷'에서 그 그림을 고른 것과 같다.
                    var cut = rest.IndexOf(' ');
                    var kind = cut < 0 ? rest : rest.Substring(0, cut);
                    var picture = AssetDatabase.LoadAssetAtPath<Sprite>(cut < 0 ? "" : rest.Substring(cut + 1).Trim());
                    Note(window.TweenNewTarget(picture, kind == "cut" ? GBible.Dialogue.EnterWhat.Cut : GBible.Dialogue.EnterWhat.Prop) ?? "됨");
                    window.RefreshNow();
                    return;
                }
                case "trecord":
                {
                    // trecord <이름> [세로 픽셀]: 지금 연 연출 탭의 장면을 영상으로 굽는다.
                    var parts = rest.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    var tall = parts.Length > 1 && int.TryParse(parts[1], out var asked) ? asked : 720;
                    Note(window.TweenRecord(parts.Length > 0 ? parts[0] : "", tall));
                    return;
                }
                case "twarn":
                    Note(window.TweenWarnings());
                    return;
                case "tnudge":
                {
                    // tnudge <가로>,<세로> [휠]: 미리보기에서 그만큼 끈 것처럼 고른 노드를 옮긴다.
                    var parts = rest.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
                    float F(int i) => parts.Length > i && float.TryParse(parts[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : 0f;
                    Note(window.TweenNudge(new Vector2(F(0), F(1)), Mathf.RoundToInt(F(2))) ?? "됨");
                    window.RefreshNow();
                    return;
                }
                case "tpoint":
                {
                    var parts = rest.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
                    float F(int i) => parts.Length > i && float.TryParse(parts[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : 0f;
                    Note(window.TweenPointAt(new Vector2(F(0), F(1))));
                    window.RefreshNow();
                    return;
                }
                case "tfold":
                {
                    var lane = rest;
                    bool? to = null;
                    if (rest.EndsWith(" on") || rest.EndsWith(" off"))
                    {
                        to = rest.EndsWith(" on");
                        lane = rest.Substring(0, rest.LastIndexOf(' ')).Trim();
                    }
                    Note(window.TweenFold(lane, to) ?? "됨");
                    window.RefreshNow();
                    return;
                }
                case "tmenu":
                {
                    // tmenu [<줄>] [@ <x>,<y>]
                    var at = new Vector2(320f, 150f);
                    var lane = rest;
                    var mark = rest.LastIndexOf('@');
                    if (mark >= 0)
                    {
                        var xy = rest.Substring(mark + 1).Split(',');
                        if (xy.Length == 2 && float.TryParse(xy[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var x) && float.TryParse(xy[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var y)) at = new Vector2(x, y);
                        lane = rest.Substring(0, mark).Trim();
                    }
                    Note(window.TweenOpenAddMenu(lane, at) ?? "됨");
                    return;
                }
                case "tlink":
                {
                    var sides = rest.Split('>');
                    var from = sides[0].Trim();
                    var cut = from.IndexOf('/');
                    Note(sides.Length != 2 ? "✗ tlink <이름>/<점> > <이름>" : window.TweenLink(cut < 0 ? from : from.Substring(0, cut).Trim(), cut < 0 ? "" : from.Substring(cut + 1).Trim(), sides[1].Trim()) ?? "됨");
                    window.RefreshNow();
                    return;
                }
                case "tset":
                {
                    var equal = rest.IndexOf('=');
                    var cut = rest.IndexOf('/');
                    Note(equal < 0 || cut < 0 || cut > equal ? "✗ tset <이름>/<칸> = <값>" : window.TweenSet(rest.Substring(0, cut).Trim(), rest.Substring(cut + 1, equal - cut - 1).Trim(), rest.Substring(equal + 1).Trim()) ?? "됨");
                    window.RefreshNow();
                    return;
                }
                case "ttype":
                {
                    var equal = rest.IndexOf('=');
                    var cut = rest.IndexOf('/');
                    Note(equal < 0 || cut < 0 || cut > equal ? "✗ ttype <이름>/<칸> = <값>" : window.TweenType(rest.Substring(0, cut).Trim(), rest.Substring(cut + 1, equal - cut - 1).Trim(), rest.Substring(equal + 1).Trim()) ?? "됨");
                    return;
                }
                case "tlane":
                {
                    var sides = rest.Split('>');
                    Note(sides.Length != 2 ? "✗ tlane <이름> > <줄>" : window.TweenMoveLane(sides[0].Trim(), sides[1].Trim()) ?? "됨");
                    window.RefreshNow();
                    return;
                }
                case "tnewlane":
                    Note(window.TweenAddLane(rest) ?? "됨");
                    window.RefreshNow();
                    return;
                case "tdel":
                    Note(window.TweenRemove(rest) ?? "됨");
                    window.RefreshNow();
                    return;
                case "tclick":
                {
                    var gap = rest.IndexOf(' ');
                    Note(gap < 0 ? "✗ tclick add|del <트리거>" : window.TweenClickWait(rest.Substring(0, gap), rest.Substring(gap + 1).Trim()) ?? "됨");
                    window.RefreshNow();
                    return;
                }
                case "tpick":
                    Note(window.TweenPick(rest) ?? "됨");
                    window.RefreshNow();
                    return;
                case "tplay":
                {
                    var gap = rest.IndexOf(' ');
                    Note(window.TweenControl(gap < 0 ? rest : rest.Substring(0, gap), gap < 0 ? "" : rest.Substring(gap + 1).Trim()) ?? window.TweenReport());
                    return;
                }
                case "tfollow":
                {
                    var cut = rest.IndexOf('/');
                    Note(cut < 0 ? "✗ tfollow <트리거>/<길>" : window.TweenFollow(rest.Substring(0, cut).Trim(), rest.Substring(cut + 1).Trim()) ?? "됨");
                    window.RefreshNow();
                    return;
                }
                case "tstate":
                    Note(window.TweenReport());
                    return;
                case "fremember":
                    // 이 창도 보기 상태를 읽고 적게 한다(기록이 되살아나는지 볼 때).
                    window.RemembersView = true;
                    window.RefreshNow();
                    Note("됨");
                    return;
                case "fundo":
                {
                    // 지도 고친 것을 되돌린다(Ctrl/Cmd + Z와 같다).
                    var times = int.TryParse(rest, out var count) ? count : 1;
                    for (int i = 0; i < times; i++) Undo.PerformUndo();
                    window.RefreshNow();
                    Note("됨");
                    return;
                }
                case "fzoom":
                    if (float.TryParse(rest, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var zoom))
                    {
                        window.SetZoom(window.ActivePaneIndex, zoom);
                        Note("됨");
                    }
                    else Note("✗ fzoom <배율>");
                    return;
                case "fpane":
                    if (rest == "main") window.ShowMainTab();
                    else if (rest == "split") window.SplitPane(window.ActivePaneIndex);
                    else if (rest == "close") window.ClosePane(window.ActivePaneIndex);
                    else if (!int.TryParse(rest, out var number) || !window.ActivatePane(number - 1))
                    {
                        Note("✗ fpane <번호>|split|close");
                        return;
                    }
                    Note("됨");
                    return;
                case "node":
                    Note(window.SelectCard(SceneMonitor.FlowTable, rest) ? Result(window) : $"✗ 없는 노드({string.Join(" | ", page.map?.nodes.Select(n => n.key) ?? new string[0])})");
                    return;
                case "flow":
                {
                    var map = page.map;
                    var folds = window.Folds;
                    var cut = rest.IndexOf(' ');
                    var what = cut < 0 ? rest : rest.Substring(0, cut);
                    var arg = cut < 0 ? "" : rest.Substring(cut + 1).Trim();
                    if (map == null)
                    {
                        Note("✗ 지도가 없습니다");
                        return;
                    }
                    if (what == "line") folds.Reset();
                    else if (what == "all") folds.ExpandAll(map);
                    else if (what == "follow") folds.follow = arg != "off";
                    else
                    {
                        var parts = arg.Split('/');
                        var fork = parts.Length == 2 ? map.nodes.FirstOrDefault(n => n.key == parts[0]) : null;
                        var branch = fork?.outs.FirstOrDefault(o => o.label == parts[1] && o.Wired);
                        if (branch == null)
                        {
                            Note("✗ 없는 갈림길 · 길");
                            return;
                        }
                        if (what == "solo") folds.Solo(fork, branch.port);
                        else if (what == "add") folds.Add(map, fork, branch.port);
                        else if (what == "fold") folds.Fold(map, fork, branch.port);
                        else
                        {
                            Note("✗ 모르는 단계");
                            return;
                        }
                    }
                    window.RefreshNow();
                    Note("됨");
                    return;
                }
                case "select":
                {
                    // select <표>/<줄> — 그 카드를 고른다(인스펙터에 뜬다).
                    var parts = rest.Split('/');
                    Note(parts.Length == 2 && window.SelectCard(parts[0], parts[1]) ? Result(window) : "✗ 없는 카드");
                    return;
                }
                default:
                    Note("✗ 모르는 단계");
                    return;
            }
        }

        static string Result(SceneMonitorWindow window)
        {
            var message = window.LastMessage;
            var page = window.Shown;
            return (string.IsNullOrEmpty(message) ? "됨" : "✗ " + message) + (page != null ? $" → 쪽 '{page.title}' · {page.status}" : "");
        }

        // ── 창 찍기 ──────────────────────────────────────────────

        // 창이 그린 것을 그대로 받아 PNG로 쓴다. 안 되면 화면에서 읽는다(창이 다른 창에 가려 있으면 가린 것이 찍힌다).
        static string Capture(EditorWindow window, string name)
        {
            if (window == null) return "✗ 창이 없습니다";
            Directory.CreateDirectory(Captures);
            var path = $"{Captures}/{name}.png";
            var scale = EditorGUIUtility.pixelsPerPoint;
            var width = Mathf.RoundToInt(window.position.width * scale);
            var height = Mathf.RoundToInt(window.position.height * scale);
            Texture2D image = null;
            var how = "";
            try
            {
                image = Grab(window, width, height);
                how = "창에서 받음";
            }
            catch (Exception exception)
            {
                how = "창에서 받지 못함(" + (exception.InnerException ?? exception).Message + ")";
            }
            if (image == null)
            {
                var pixels = InternalEditorUtility.ReadScreenPixel(window.position.position, width, height);
                image = new Texture2D(width, height, TextureFormat.RGBA32, false);
                image.SetPixels(pixels);
                image.Apply();
                how += " → 화면에서 읽음";
            }
            File.WriteAllBytes(path, image.EncodeToPNG());
            var size = $"{image.width}×{image.height}";
            UnityEngine.Object.DestroyImmediate(image);
            return $"{path} ({size}, {how})";
        }

        // 그려진 곳만 남긴다(받은 그림은 화면 배율에 따라 왼쪽 위에만 그려지고 나머지는 비어 있다).
        static Texture2D Crop(Color32[] pixels, int width, int height, Texture2D image)
        {
            int right = 0, bottom = 0;
            for (int y = 0; y < height; y += 4)
                for (int x = width - 1; x > right; x--)
                    if (pixels[y * width + x].a != 0)
                    {
                        right = x;
                        break;
                    }
            // 그림은 위에서부터 그려졌다(뒤집은 뒤의 배열은 아래 줄이 먼저다).
            for (int y = 0; y < height; y++)
            {
                var row = y * width;
                var any = false;
                for (int x = 0; x <= right && !any; x += 4) any = pixels[row + x].a != 0;
                if (any)
                {
                    bottom = y;
                    break;
                }
            }
            int w = right + 1, h = height - bottom;
            if (w < 8 || h < 8)
            {
                image.SetPixels32(pixels);
                image.Apply();
                return image;
            }
            var cropped = new Color32[w * h];
            for (int y = 0; y < h; y++) Array.Copy(pixels, (bottom + y) * width, cropped, y * w, w);
            UnityEngine.Object.DestroyImmediate(image);
            var result = new Texture2D(w, h, TextureFormat.RGBA32, false);
            result.SetPixels32(cropped);
            result.Apply();
            return result;
        }

        static Texture2D Grab(EditorWindow window, int width, int height)
        {
            var parent = typeof(EditorWindow).GetField("m_Parent", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(window);
            if (parent == null) throw new InvalidOperationException("창의 뷰가 없습니다");
            MethodInfo grab = null;
            for (var type = parent.GetType(); type != null && grab == null; type = type.BaseType)
                grab = type.GetMethod("GrabPixels", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
            if (grab == null) throw new InvalidOperationException("GrabPixels가 없습니다");
            var target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var before = RenderTexture.active;
            try
            {
                grab.Invoke(parent, new object[] { target, new Rect(0, 0, width, height) });
                RenderTexture.active = target;
                var image = new Texture2D(width, height, TextureFormat.RGBA32, false);
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                // 받은 그림은 위아래가 뒤집혀 있다.
                var pixels = image.GetPixels32();
                var flipped = new Color32[pixels.Length];
                for (int y = 0; y < height; y++) Array.Copy(pixels, y * width, flipped, (height - 1 - y) * width, width);
                return Crop(flipped, width, height, image);
            }
            finally
            {
                RenderTexture.active = before;
                RenderTexture.ReleaseTemporary(target);
            }
        }
    }
}
