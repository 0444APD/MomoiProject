// 통합 모니터 › 지금 › 소리: 채널마다 어떤 소리가 들어오고 빠지는지. 게임이 내는 소리(GameAudio)를 켜져 있는 동안 적어 두고 지난 몇 초를 그린다.
// 막대 하나가 소리 하나이고 높이가 크기다 — 페이드로 들어오면 비스듬히 커지고 빠지면 비스듬히 작아진다. 겹쳐 나는 소리는 위아래로 놓인다.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace GBible.EditorTools
{
    // 난 소리의 기록.
    public sealed class HubTape
    {
        public const double Span = 12;   // 보이는 시간(초)

        public sealed class Note
        {
            public AudioNow Last;              // 마지막으로 본 상태
            public string Name;
            public int Row;                    // 채널 안에서 위아래로 몇 번째
            public double From, To;
            public bool On;                    // 아직 난다
            public readonly List<(double at, float level)> Levels = new List<(double, float)>();
        }

        public readonly List<Note> Notes = new List<Note>();   // 난 차례
        public bool Any { get; private set; }                  // 게임을 켠 뒤로 난 소리가 있나
        public double Now { get; private set; }

        public static int Most(AudioChannel channel) => channel == AudioChannel.Bgm || channel == AudioChannel.Voice ? 2 : 4;

        public void Clear() { Notes.Clear(); Any = false; }

        // 지금 나는 소리를 적는다. now는 기록의 시계(초).
        public void Hear(double now, List<AudioNow> sounds)
        {
            Now = now;
            foreach (var note in Notes) note.On = note.On && sounds.Any(s => s.Same(note.Last));
            foreach (var sound in sounds)
            {
                var note = Notes.FindLast(n => n.On && n.Last.Same(sound));
                if (note == null)
                {
                    Any = true;
                    var busy = Notes.Where(n => n.Last.Channel == sound.Channel && (n.On || n.To > now - 0.1)).Select(n => n.Row).ToList();
                    var most = Most(sound.Channel);
                    note = new Note { Name = sound.Clip.name, From = now, On = true, Row = Enumerable.Range(0, most).FirstOrDefault(r => !busy.Contains(r)) };
                    Notes.Add(note);
                }
                var level = Mathf.Clamp01(sound.Level * sound.Base);
                var levels = note.Levels;
                if (levels.Count == 0 || Mathf.Abs(levels[levels.Count - 1].level - level) > 0.01f)
                {
                    if (levels.Count > 0 && note.To > levels[levels.Count - 1].at) levels.Add((note.To, levels[levels.Count - 1].level));   // 그대로이다가 바뀌기 시작한 자리
                    levels.Add((now, level));
                }
                (note.Last, note.To) = (sound, now);
                while (levels.Count > 1 && levels[1].at < now - Span) levels.RemoveAt(0);
            }
            Notes.RemoveAll(n => !n.On && n.To < now - Span);
        }

        // 그림이 움직이나: 크기가 바뀌는 중이거나, 시작이나 끝이 보이는 곳에 있다.
        public bool Moving => Notes.Any(n => !n.On || n.Last.Fading != 0 || n.From > Now - Span || n.Levels.Count > 1);

        public static string State(Note note, double now)
        {
            var sound = note.Last;
            if (!note.On) return now - note.To < 1 ? "끝남" : $"끝남 · {(int)(now - note.To)}초 전";
            if (sound.Fading != 0) return $"{(sound.Fading > 0 ? "들어오는 중" : "빠지는 중")} {sound.Level * 100:0}%";
            return $"{(sound.Loop ? "되풀이 · " : "")}{HubUi.Clock(sound.Time)} / {HubUi.Clock(sound.Length)}";
        }

        // 접었을 때 보일 한마디.
        public string Brief()
        {
            var on = Notes.Where(n => n.On).ToList();
            var names = on.Where(n => Most(n.Last.Channel) == 2).Select(n => n.Name).ToList();
            var others = on.Count - names.Count;
            if (others > 0) names.Add(names.Count > 0 ? $"그 밖에 {others}개" : $"{others}개");
            return names.Count > 0 ? string.Join(" · ", names) : "조용함";
        }
    }

#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed class HubSound : VisualElement
    {
        public static readonly HubTape Tape = new HubTape();
        static readonly List<AudioNow> Sounds = new List<AudioNow>();
        static double _clock, _last;
        static int _views;

        static readonly (AudioChannel channel, string name)[] Channels =
        {
            (AudioChannel.Bgm, "브금"), (AudioChannel.Voice, "목소리"), (AudioChannel.Sfx, "효과음"), (AudioChannel.Ui, "UI"),
        };

        readonly List<Action> _ticks = new List<Action>();

        public HubSound(IHubHost host)
        {
            AddToClassList("hub-sound");
            foreach (var (channel, name) in Channels)
            {
                var volume = HubPiece.Fact(host, name, () => Loud(channel), () => Volume(name + " 음량", channel));
                var lane = new Lane(channel);
                var rows = new VisualElement();
                Add(HubUi.Box("hub-sound__channel", volume.View, lane, rows));
                _ticks.Add(() => { volume.Tick(); Names(rows, channel); lane.Show(rows.childCount > 0); });
            }
            RegisterCallback<AttachToPanelEvent>(_ => { if (_views++ == 0) EditorApplication.update += Listen; });
            RegisterCallback<DetachFromPanelEvent>(_ => { if (--_views == 0) EditorApplication.update -= Listen; });
            // 크기가 바뀌거나 흘러가는 것이 있을 때만 다시 그린다.
            schedule.Execute(() => { if (contentRect.width > 0 && Tape.Notes.Count > 0 && Tape.Moving && HubScreen.Visible()) this.Query<Lane>().ForEach(l => l.MarkDirtyRepaint()); }).Every(100);
        }

        public void Tick() { foreach (var tick in _ticks) tick(); }

        public static string Loud(AudioChannel channel) => $"{GameAudio.Volume(channel) * 100:0}%" + (GameAudio.IsMuted(channel) ? " · 음소거" : "");
        public static HubValue Volume(string name, AudioChannel channel) => HubValues.Of(name, () => Math.Round(GameAudio.Volume(channel) * 100), v => GameAudio.SetVolume(channel, Mathf.Clamp01((float)v / 100)));

        // 창이 떠 있고 게임이 켜져 있는 동안, 프레임마다. 멈춰 두면 기록의 시계도 멈춘다.
        static void Listen()
        {
            var now = EditorApplication.timeSinceStartup;
            var passed = now - _last;
            _last = now;
            if (!EditorApplication.isPlaying) { if (Tape.Any) Tape.Clear(); return; }
            if (EditorApplication.isPaused) return;
            _clock += Math.Min(passed, 1);
            GameAudio.Sounding(Sounds);
            Tape.Hear(_clock, Sounds);
        }

        // 나는 것과 막 끝난 것, 새것부터 셋. 누르면 그 소리 파일을 가리킨다.
        static void Names(VisualElement rows, AudioChannel channel)
        {
            var notes = Tape.Notes.Where(n => n.Last.Channel == channel).Reverse().OrderByDescending(n => n.On).Take(3).ToList();
            while (rows.childCount > notes.Count) rows.RemoveAt(rows.childCount - 1);
            while (rows.childCount < notes.Count)
            {
                Button row = null;
                row = HubUi.Button("", () => { if (row.userData is AudioClip clip) EditorGUIUtility.PingObject(clip); }, "hub-row hub-sound__row", "누르면 이 소리 파일이 어디에 있는지 보입니다.");
                row.Add(HubUi.Text("", "hub-grow hub-one"));
                row.Add(HubUi.Text("", "hub-dim"));
                rows.Add(row);
            }
            for (int i = 0; i < notes.Count; i++)
            {
                rows[i].userData = notes[i].Last.Clip;
                ((Label)rows[i][0]).text = notes[i].Name;
                ((Label)rows[i][1]).text = HubTape.State(notes[i], Tape.Now);
                rows[i].EnableInClassList("hub-sound__row--off", !notes[i].On);
            }
        }

        // 채널 하나의 지난 몇 초. 오른쪽 끝이 지금이다.
        sealed class Lane : VisualElement
        {
            readonly AudioChannel _channel;

            public Lane(AudioChannel channel)
            {
                _channel = channel;
                AddToClassList("hub-sound__lane");
                generateVisualContent += Draw;
            }

            void Draw(MeshGenerationContext context)
            {
                var r = contentRect;
                var p = context.painter2D;
                var tall = r.height / HubTape.Most(_channel);
                float X(double at) => Mathf.Clamp((float)(1 - (Tape.Now - at) / HubTape.Span), 0, 1) * r.width;
                foreach (var note in Tape.Notes.Where(n => n.Last.Channel == _channel))
                {
                    if (note.Levels.Count == 0) continue;
                    var floor = (note.Row + 1) * tall - 1;
                    float Y(float level) => floor - Mathf.Max(0.06f, level) * (tall - 2);
                    var end = Mathf.Max(X(note.To), X(note.From) + 2);   // 아주 짧은 소리도 보이게
                    p.fillColor = note.On ? resolvedStyle.color : new Color(1, 1, 1, 0.28f);
                    p.BeginPath();
                    p.MoveTo(new Vector2(X(note.Levels[0].at), floor));
                    foreach (var (at, level) in note.Levels) p.LineTo(new Vector2(X(at), Y(level)));
                    p.LineTo(new Vector2(end, Y(note.Levels[note.Levels.Count - 1].level)));
                    p.LineTo(new Vector2(end, floor));
                    p.ClosePath();
                    p.Fill();
                }
            }
        }
    }
}
