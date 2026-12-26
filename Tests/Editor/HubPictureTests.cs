using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GBible.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using UnityEngine.UIElements.Experimental;

namespace GBible.Tests
{
    // 통합 모니터의 붙인 그림: 어떤 비율이든 제 칸을 넘지 않는다.
    public class HubPictureTests
    {
        string _folder;
        EditorWindow _window;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "hub-picture-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
            _window = ScriptableObject.CreateInstance<EditorWindow>();
            _window.position = new Rect(60, 60, 460, 190);
            Unseen(_window);
        }

        // 자리를 잡고 그리는 것까지 시험하므로 창은 띄우되, 사람에게는 보이지 않게(투명) 하고 쓰던 창을 빼앗지 않는다.
        internal static void Unseen(EditorWindow window)
        {
            const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            var show = typeof(EditorWindow).GetMethods(any).FirstOrDefault(m => m.Name == "ShowPopupWithMode" && m.GetParameters().Length == 2);
            if (show != null) show.Invoke(window, new[] { System.Enum.Parse(show.GetParameters()[0].ParameterType, "Tooltip"), false }); else window.ShowPopup();
            var view = typeof(EditorWindow).GetField("m_Parent", any)?.GetValue(window);
            var box = view?.GetType().GetProperty("window", any)?.GetValue(view);
            box?.GetType().GetMethod("SetInvisible", any, null, System.Type.EmptyTypes, null)?.Invoke(box, null);
        }

        [TearDown]
        public void TearDown()
        {
            _window.Close();
            Directory.Delete(_folder, true);
        }

        [Test]
        public void 코드_모양으로_적힌_파일도_있는_것이면_링크다()
        {
            var file = Path.Combine(_folder, "있음.txt").Replace('\\', '/');
            File.WriteAllText(file, "");
            string Drawn(string word) => HubMarkdown.Inline($"앞 `{word}` 뒤");
            foreach (var word in new[] { file, file + ":12", _folder.Replace('\\', '/') + "/", "Packages/manifest.json" })
                StringAssert.Contains($"<link=\"{word}\">", Drawn(word));
            foreach (var word in new[] { file + "x", "Packages/없음.json", "Assets", "HubUi.IsFile", "/", "rm Packages/manifest.json", "<command-name>/x", "a|b/c" })
                StringAssert.DoesNotContain("<link", Drawn(word));
        }

        // 긁어서 복사할 수 있는 글이어도 링크를 누르면 그 링크가 눌린다.
        [UnityTest]
        public IEnumerator 글_속의_링크를_누르면_눌린다()
        {
            var text = new HubMarkdown("`Packages/manifest.json`과 [둘째](Packages/packages-lock.json)");
            _window.rootVisualElement.Add(text);
            var pressed = new List<string>();
            _window.rootVisualElement.RegisterCallback<PointerUpLinkTagEvent>(e => { pressed.Add(e.linkID.Substring(e.linkID.IndexOf('|') + 1)); e.StopImmediatePropagation(); }, TrickleDown.TrickleDown);   // 정말로 열지는 않는다
            yield return null;
            yield return null;
            var area = text.Q<Label>().worldBound;
            for (var x = area.x + 4; x < area.xMax; x += 8)
                foreach (var type in new[] { EventType.MouseMove, EventType.MouseDown, EventType.MouseUp })
                    _window.SendEvent(new Event { type = type, mousePosition = new Vector2(x, area.center.y), button = 0, clickCount = 1 });
            CollectionAssert.AreEqual(new[] { "Packages/manifest.json", "Packages/packages-lock.json" }, pressed.Distinct());
        }

        [UnityTest]
        public IEnumerator 명령_단추는_글_길이가_달라도_양_끝이_맞는다()
        {
            var grid = new HubGrid();
            var names = new[] { "회복", "상태 효과를 오래 걸기", "문 열기", "적 모두 처치", "다음 스테이지로 바로 넘기기", "무적", "되감기", "끝" };
            var root = HubUi.Box("hub", grid);
            HubWindow.Dress(root);
            _window.rootVisualElement.Add(root);
            grid.Fill(names.Select(n => HubUi.Button(n, null)));
            yield return null;
            yield return null;
            var buttons = grid.Query<Button>().ToList();
            Assert.AreEqual(names.Length, buttons.Count);
            var rows = buttons.GroupBy(b => Mathf.RoundToInt(b.layout.y)).OrderBy(r => r.Key).ToList();
            Assert.Greater(rows.Count, 1);
            foreach (var row in rows)
            {
                Assert.AreEqual(0, row.Min(b => b.layout.xMin), 1.5f, "왼쪽 끝");
                if (row != rows[rows.Count - 1]) Assert.AreEqual(grid.layout.width, row.Max(b => b.layout.xMax), 1.5f, "오른쪽 끝");
            }
            foreach (var b in buttons) Assert.GreaterOrEqual(b.contentRect.width + 1, b.MeasureTextSize(b.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x, b.text + "이 잘리지 않는다");
        }

        [UnityTest]
        public IEnumerator 링크의_밑줄은_연하다가_마우스를_올린_것만_진해진다()
        {
            const string strong = "<color=#8FC7FF><u>";
            var root = _window.rootVisualElement;
            root.Add(new HubMarkdown("[처음](Packages/manifest.json) 그리고 [다음](Packages/manifest.json) 끝"));
            yield return null;
            yield return null;
            var label = root.Q<Label>();
            var drawn = label.text;
            Assert.AreEqual(2, System.Text.RegularExpressions.Regex.Matches(drawn, "<color=#8FC7FF66><u>").Count);
            var seen = new List<string> { drawn };
            void Point(float x)
            {
                _window.SendEvent(new Event { type = EventType.MouseMove, mousePosition = new Vector2(x, label.worldBound.center.y) });
                if (seen.Last() != label.text) seen.Add(label.text);
            }
            for (var x = label.worldBound.x + 1; x < label.worldBound.x + 200; x += 5)
            {
                Point(x);
                yield return null;   // 바뀐 글은 다음 화면에 다시 자리를 잡는다
            }
            Point(label.worldBound.x + 300);
            Assert.AreEqual(5, seen.Count, string.Join("\n", seen));   // 연함 · 처음 진함 · 연함 · 다음 진함 · 연함
            StringAssert.Contains("<link=\"0|Packages/manifest.json\">" + strong, seen[1]);
            StringAssert.Contains("<link=\"1|Packages/manifest.json\">" + strong, seen[3]);
            Assert.IsFalse(seen[3].Substring(0, seen[3].IndexOf("<link=\"1|")).Contains(strong), "같은 곳을 가리켜도 다른 링크는 연한 채다");
            Assert.AreEqual(drawn, label.text);
        }

        string Picture(int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.SetPixels32(Enumerable.Range(0, width * height).Select(i => Color32.Lerp(new Color32(250, 150, 90, 255), new Color32(70, 40, 130, 255), (float)(i / width) / height)).ToArray());
            var path = Path.Combine(_folder, $"{width}x{height}.png");
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            return path;
        }

        [UnityTest]
        public IEnumerator 붙인_그림은_비율이_어떻든_같은_네모이고_칸을_넘지_않는다()
        {
            var root = HubUi.Box("hub");
            root.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>("Packages/com.momoi.gbible/Editor/Hub/Hub.uss"));
            var chips = HubUi.Box("hub-chips");
            var below = HubUi.Text("무엇을 할까요?");
            root.Add(chips);
            root.Add(below);
            _window.rootVisualElement.Add(root);
            var dropped = new List<string>();
            chips.Add(HubUi.Chip(new HubAttachment { title = "Readme.cs", text = "글" }, () => dropped.Add("글")));
            foreach (var (width, height) in new[] { (300, 900), (900, 300), (12, 12) })
                chips.Add(HubUi.Chip(new HubAttachment { title = $"그림 {width}", image = Picture(width, height) }, () => dropped.Add($"{width}")));
            for (int i = 0; i < 6; i++) { _window.Repaint(); yield return null; }

            var tiles = chips.Query(className: "hub-tile").ToList();
            Assert.AreEqual(3, tiles.Count);
            foreach (var tile in tiles)
            {
                Assert.AreEqual(new Vector2(58, 58), tile.worldBound.size, tile.tooltip);
                Assert.AreEqual(tile.contentRect.size, tile.Q<HubPicture>().worldBound.size, tile.tooltip);
                Assert.LessOrEqual(tile.worldBound.yMax, below.worldBound.yMin, "아래의 쓰는 칸을 가리지 않는다");
            }
            StringAssert.StartsWith("그림 300", tiles[0].tooltip, "이름은 마우스를 올리면 보인다");
            Assert.AreEqual(26, chips.Q(className: "hub-chip").worldBound.height);
        }

        [UnityTest]
        public IEnumerator 보낸_말의_긴_그림은_높이를_넘지_않고_비율을_지킨다()
        {
            var tall = HubPicture.FromFile(Picture(300, 1500), 280, 360);
            var wide = HubPicture.FromFile(Picture(900, 300), 280, 360);
            _window.rootVisualElement.style.alignItems = Align.FlexStart;
            _window.rootVisualElement.Add(tall);
            _window.rootVisualElement.Add(wide);
            tall.style.flexShrink = wide.style.flexShrink = 0;
            for (int i = 0; i < 4; i++) { _window.Repaint(); yield return null; }
            Assert.AreEqual(360, tall.layout.height, 1);
            Assert.AreEqual(72, tall.layout.width, 1);
            Assert.AreEqual(280, wide.layout.width, 1);
            Assert.AreEqual(93, wide.layout.height, 1);
        }

        VisualElement Hub()
        {
            var root = HubUi.Box("hub");
            root.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>("Packages/com.momoi.gbible/Editor/Hub/Hub.uss"));
            _window.rootVisualElement.Add(root);
            return root;
        }

        static void Press(VisualElement on, KeyCode key)
        {
            using var e = KeyDownEvent.GetPooled('\0', key, EventModifiers.None);
            e.target = on;
            on.SendEvent(e);
        }

        [Test]
        public void 붙인_뒤_사라진_파일을_알아챈다()
        {
            var picture = new HubAttachment { title = "씬 화면", image = Picture(20, 20) };
            var file = new HubAttachment { title = "a.cs", text = HubSay.FileMark + Path.Combine(_folder, "a.cs") };
            File.WriteAllText(Path.Combine(_folder, "a.cs"), "");
            var text = new HubAttachment { title = "오류 1개", text = "파일: 이라는 글이 든\n오류" };
            var folder = new HubAttachment { title = "폴더", text = HubSay.FileMark + _folder };
            foreach (var a in new[] { picture, file, text, folder }) Assert.IsFalse(HubSay.Gone(a), a.title);
            Assert.IsTrue(HubUi.Chip(picture, () => { }).ClassListContains("hub-tile"));
            File.Delete(picture.image);
            File.Delete(Path.Combine(_folder, "a.cs"));
            Assert.IsTrue(HubSay.Gone(picture) && HubSay.Gone(file));
            var chip = HubUi.Chip(picture, () => { });
            Assert.IsNotNull(chip.Q<Label>(className: "hub-bad"), "그림 대신 붉은 이름으로 보인다");
            Assert.IsFalse(picture.Same(new HubAttachment { title = "씬 화면", image = Picture(30, 20) }), "이름이 같은 다른 그림도 붙는다");
        }

        [UnityTest]
        public IEnumerator 붙인_그림을_크게_열고_닫는다()
        {
            var root = Hub();
            var chip = HubUi.Chip(new HubAttachment { title = "그림", image = Picture(300, 900) }, () => { });
            root.Add(chip);
            yield return null;
            HubViewer.Open(chip, Picture(300, 900), "그림");
            var viewer = HubViewer.Open(chip, Picture(40, 30), "작은 그림");
            for (int i = 0; i < 4; i++) { _window.Repaint(); yield return null; }
            Assert.AreEqual(1, root.Query<HubViewer>().ToList().Count, "하나만 뜬다");
            Assert.AreEqual(root.worldBound, viewer.worldBound, "창 전체를 덮는다");
            Assert.AreEqual(new Vector2(40, 30), viewer.Q<HubPicture>().layout.size, "원래 크기보다 키우지 않는다");
            Press(viewer, KeyCode.Escape);
            yield return null;
            Assert.IsNull(root.Q<HubViewer>());
        }

        [UnityTest]
        public IEnumerator 붙인_영상을_창_안에서_틀고_닫으면_남는_것이_없다()
        {
            var path = Path.Combine(_folder, "녹화.mp4");
            using (var encoder = new UnityEditor.Media.MediaEncoder(path, new UnityEditor.Media.VideoTrackAttributes { frameRate = new UnityEditor.Media.MediaRational(30), width = 320, height = 180, includeAlpha = false }))
            {
                var frame = new Texture2D(320, 180, TextureFormat.RGBA32, false);
                for (int i = 0; i < 60; i++) { frame.SetPixels32(Enumerable.Repeat(new Color32((byte)(i * 4), 90, 160, 255), 320 * 180).ToArray()); encoder.AddFrame(frame); }
                Object.DestroyImmediate(frame);
            }
            var attached = new HubAttachment { title = "녹화.mp4", text = HubSay.FileMark + path };
            Assert.AreEqual(path, HubSay.VideoOf(attached));
            Assert.AreEqual("", HubSay.VideoOf(new HubAttachment { text = HubSay.FileMark + path + ".mp4" }), "없는 파일");
            Assert.AreEqual("", HubSay.VideoOf(new HubAttachment { text = "녹화.mp4를 봐 주세요" }));

            var root = Hub();
            var chip = HubUi.Chip(attached, () => { });
            root.Add(chip);
            Assert.IsTrue(chip.ClassListContains("hub-tile"));
            var before = Resources.FindObjectsOfTypeAll<UnityEngine.Video.VideoPlayer>().Length;
            var viewer = HubViewer.Open(chip, path, "녹화.mp4");
            var video = Resources.FindObjectsOfTypeAll<UnityEngine.Video.VideoPlayer>().Single(v => v.url == path);
            var until = EditorApplication.timeSinceStartup + 10;   // 컴퓨터가 바쁘면 첫 장면이 늦게 나온다
            while (EditorApplication.timeSinceStartup < until && video.frame < 5) yield return null;
            if (UnityEditorInternal.InternalEditorUtility.isApplicationActive) Assert.GreaterOrEqual(video.frame, 5, "게임을 켜지 않아도 돈다");
            Press(viewer, KeyCode.Space);
            Assert.IsFalse(video.isPlaying);
            viewer.Close();
            yield return null;
            Assert.AreEqual(before, Resources.FindObjectsOfTypeAll<UnityEngine.Video.VideoPlayer>().Length);
        }
    }
}
