using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.UIElements;

namespace GBible.EditorTools
{
    // 에디터 창(DB · 모니터 · 프로젝트 도구 창)을 AI가 요청 파일로 찍고 누르는 길 — 플레이 요청(PlayRequests)의 창 단계와 씬 모니터 원격이 쓴다.
    //   창은 제목(titleContent)으로 찾고, 요소는 이름(name) → 글(버튼 · 이름표 · 칸 이름표)의 차례로 찾는다.
    //   찍기는 창이 그린 것을 그대로 받는다(Unity 내부 GUIView.GrabPixels — 개발 도구라 리플렉션). 안 되면 화면에서 읽는다(가린 창이 찍힌다).
    public static class EditorWindowShots
    {
        // 열린 창 중 제목이 같은 것(없으면 제목에 그 글이 든 것).
        public static EditorWindow Find(string title)
        {
            var windows = Resources.FindObjectsOfTypeAll<EditorWindow>().Where(w => w != null && w.titleContent != null).ToList();
            return windows.FirstOrDefault(w => w.titleContent.text == title)
                ?? windows.FirstOrDefault(w => w.titleContent.text.IndexOf(title, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        // 창의 요소: 이름이 같은 것, 없으면 글(버튼 · 이름표)이나 칸 이름표가 같은 것. nth = 같은 것 중 몇 번째(0부터).
        public static VisualElement FindElement(EditorWindow window, string nameOrText, int nth = 0)
        {
            var root = window?.rootVisualElement;
            if (root == null) return null;
            var named = root.Query<VisualElement>(nameOrText).ToList();
            if (named.Count > 0) return named.ElementAtOrDefault(nth);
            return root.Query<VisualElement>().Where(e => TextOf(e) == nameOrText).ToList().ElementAtOrDefault(nth);
        }

        static string TextOf(VisualElement element)
        {
            switch (element)
            {
                case TextElement text: return text.text;
                case BaseField<string> field: return field.label;
                case BaseField<bool> field: return field.label;
                case BaseField<int> field: return field.label;
                case BaseField<float> field: return field.label;
                case BaseField<double> field: return field.label;
                default: return null;
            }
        }

        // 누르기: 버튼은 '제출', 그 밖은 클릭 이벤트(게임 화면의 click 단계와 같다).
        public static string Click(VisualElement element)
        {
            if (element == null) return "✗ 요소가 없음";
            if (element.resolvedStyle.display == DisplayStyle.None || !element.enabledInHierarchy) return "✗ 보이지 않거나 꺼진 요소";
            if (element is Button)
            {
                using (var submit = NavigationSubmitEvent.GetPooled())
                {
                    submit.target = element;
                    element.SendEvent(submit);
                }
            }
            else
            {
                using (var click = ClickEvent.GetPooled())
                {
                    click.target = element;
                    element.SendEvent(click);
                }
            }
            return "누름";
        }

        // 칸에 값 넣기: 글 · 켜고 끄기(on · off) · 정수 · 실수 칸. 값이 바뀐 것처럼 알린다(창이 받아 저장 · 다시 그리기를 한다).
        public static string SetValue(VisualElement element, string value)
        {
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            var number = System.Globalization.NumberStyles.Float;
            switch (element)
            {
                case null:
                    return "✗ 칸이 없음";
                case INotifyValueChanged<string> text:
                    text.value = value;
                    return "넣음";
                case INotifyValueChanged<bool> toggle:
                    if (value != "on" && value != "off" && value != "true" && value != "false") return "✗ on · off로 적으세요";
                    toggle.value = value == "on" || value == "true";
                    return "넣음";
                case INotifyValueChanged<int> whole when int.TryParse(value, out var i):
                    whole.value = i;
                    return "넣음";
                case INotifyValueChanged<float> real when float.TryParse(value, number, culture, out var f):
                    real.value = f;
                    return "넣음";
                case INotifyValueChanged<double> real when double.TryParse(value, number, culture, out var d):
                    real.value = d;
                    return "넣음";
                default:
                    return "✗ 값을 넣을 수 없는 요소(글 · 켜고 끄기 · 숫자 칸만)";
            }
        }

        // 창이 그린 것을 PNG로 쓴다. 결과 글(경로 · 크기 · 받은 방법)을 돌려준다.
        public static string Capture(EditorWindow window, string path)
        {
            if (window == null) return "✗ 창이 없습니다";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var scale = EditorGUIUtility.pixelsPerPoint;
            var width = Mathf.RoundToInt(window.position.width * scale);
            var height = Mathf.RoundToInt(window.position.height * scale);
            Texture2D image = null;
            string how;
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
    }
}
