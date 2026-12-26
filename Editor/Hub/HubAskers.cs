// 통합 모니터 › 물은 대화 찾기: 질문 문서에 그 질문을 가장 먼저 적은 대화를 Claude Code의 대화 기록에서 찾는다. 그 대화를 보고 있을 때만 그 질문이 보인다.
// AI가 누가 물었는지 따로 적지 않아도 되고, Unity가 꺼져 있던 동안 올린 질문도 찾는다.
// 기록은 수백 MB까지 커진다 — 뒤에서(다른 스레드) 읽고, 한 번 읽은 곳은 다시 읽지 않는다.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace GBible.EditorTools
{
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class HubAskers
    {
        // 대화 하나에서 질문 문서를 도구로 건드린 줄들. To = 여기까지 읽었다.
        sealed class Touched
        {
            public long To;
            public DateTime Used;
            public readonly List<(string at, byte[] line)> Lines = new List<(string, byte[])>();
        }

        static readonly Dictionary<string, Touched> Known = new Dictionary<string, Touched>();
        static readonly byte[] Tool = Encoding.UTF8.GetBytes("\"type\":\"tool_use\""), Said = Encoding.UTF8.GetBytes("\"type\":\"assistant\""), Time = Encoding.UTF8.GetBytes("\"timestamp\":\"");
        static string _of = "";

        // 질문의 제목 → 대화. 못 찾은 제목은 들어 있지 않다. 읽기만 하거나 나중에 고친 대화가 아니라 가장 먼저 적은 대화다.
        public static Dictionary<string, string> Find(string folder, string document, IReadOnlyList<string> titles)
        {
            var found = new Dictionary<string, string>();
            lock (Known)
            {
                if (_of != folder + "|" + document) Known.Clear();
                _of = folder + "|" + document;
                if (!Directory.Exists(folder)) return found;
                var name = Encoding.UTF8.GetBytes(Path.GetFileName(document));
                var files = new DirectoryInfo(folder).GetFiles("*.jsonl");
                foreach (var gone in Known.Keys.Except(files.Select(f => f.FullName)).ToList()) Known.Remove(gone);
                foreach (var file in files)
                {
                    if (!Known.TryGetValue(file.FullName, out var touched)) Known[file.FullName] = touched = new Touched();
                    touched.Used = file.LastWriteTimeUtc;
                    try { Read(file.FullName, name, touched); }
                    catch (IOException) { }   // 지금 지워졌거나 잠긴 것은 건너뛴다
                }
                foreach (var title in titles)
                {
                    var text = Encoding.UTF8.GetBytes(title.Replace("\\", "\\\\").Replace("\"", "\\\""));
                    var (first, used) = ("", DateTime.MinValue);
                    foreach (var (file, touched) in Known)
                    {
                        var line = touched.Lines.FindIndex(l => l.line.AsSpan().IndexOf(text) >= 0);
                        if (line < 0) continue;
                        // 대화를 복사해 이어 갔으면 같은 줄이 두 곳에 있다: 나중에 쓴 쪽이 이어 가는 대화다.
                        var at = touched.Lines[line].at;
                        var order = first.Length == 0 ? -1 : string.CompareOrdinal(at, first);
                        if (order > 0 || order == 0 && touched.Used <= used) continue;
                        (first, used) = (at, touched.Used);
                        found[title] = Path.GetFileNameWithoutExtension(file);
                    }
                }
            }
            return found;
        }

        // 지난번에 읽은 데부터 다 적힌 줄까지.
        static void Read(string file, byte[] name, Touched touched)
        {
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            if (stream.Length < touched.To) { touched.To = 0; touched.Lines.Clear(); }
            if (stream.Length == touched.To) return;
            stream.Seek(touched.To, SeekOrigin.Begin);
            var bytes = new byte[Math.Min(4 * 1024 * 1024, stream.Length - touched.To + 1)];
            var held = 0;
            for (int got; (got = stream.Read(bytes, held, bytes.Length - held)) > 0;)
            {
                held += got;
                var whole = Array.LastIndexOf(bytes, (byte)'\n', held - 1, held) + 1;
                if (whole == 0)
                {
                    if (held == bytes.Length) Array.Resize(ref bytes, held * 2);   // 한 줄이 이보다 길다
                    continue;
                }
                Pick(bytes.AsSpan(0, whole), name, touched);
                Buffer.BlockCopy(bytes, whole, bytes, 0, held - whole);
                held -= whole;
                touched.To += whole;
            }
        }

        static void Pick(ReadOnlySpan<byte> lines, byte[] name, Touched touched)
        {
            for (int from = 0, at; from < lines.Length && (at = lines.Slice(from).IndexOf(name)) >= 0;)
            {
                at += from;
                var start = lines.Slice(0, at).LastIndexOf((byte)'\n') + 1;
                from = at + lines.Slice(at).IndexOf((byte)'\n') + 1;
                var line = lines.Slice(start, from - start);
                if (line.IndexOf(Tool) < 0 || line.IndexOf(Said) < 0) continue;
                var time = line.LastIndexOf(Time);
                var when = time < 0 ? "~" : Encoding.UTF8.GetString(line.Slice(time + Time.Length, Math.Min(24, line.Length - time - Time.Length)));
                touched.Lines.Add((when, line.ToArray()));
            }
        }
    }
}
