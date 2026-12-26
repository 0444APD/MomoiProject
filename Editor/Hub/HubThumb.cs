// 통합 모니터 › 앱에 보일 작은 그림: 붙인 그림을 줄여 thumb/에 둔다. 앱의 말풍선 아래에 모드(Tools~/hub-link)가 그린다 — 앱은 한 말풍선에 그림을 모두 합쳐 2MB까지만 받는다.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace GBible.EditorTools
{
    public static class HubThumb
    {
        const int Most = 150000;   // 점의 수. 가장 무거운 그림도 0.5MB를 넘지 않는다

        static string Folder => Path.Combine(HubLink.Root, "thumb");

        // 이름은 말에 적히는 경로에서 나온다(모드가 같은 셈으로 찾는다).
        public static string PathOf(string image)
        {
            var hash = 0x811c9dc5;
            foreach (var letter in HubChat.Relative(image)) hash = unchecked((hash ^ letter) * 0x01000193);
            return Path.Combine(Folder, hash.ToString("x8") + ".png");
        }

        // 만들지 못해도 말은 보낸다(앱에는 이름만 보인다).
        public static void Make(List<HubAttachment> attached)
        {
            foreach (var image in attached.Select(a => a.image).Where(i => i.Length > 0 && File.Exists(i)))
                try { Make(image); }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }

        static void Make(string image)
        {
            Directory.CreateDirectory(Folder);
            foreach (var old in Directory.GetFiles(Folder).Where(f => DateTime.UtcNow - File.GetLastWriteTimeUtc(f) > TimeSpan.FromDays(30))) File.Delete(old);
            var whole = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Texture2D small = null;
            RenderTexture canvas = null;
            var before = RenderTexture.active;
            try
            {
                if (!whole.LoadImage(File.ReadAllBytes(image))) return;
                var scale = Mathf.Min(1, Mathf.Sqrt((float)Most / ((float)whole.width * whole.height)));
                var (width, height) = (Mathf.Max(1, (int)(whole.width * scale)), Mathf.Max(1, (int)(whole.height * scale)));
                canvas = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                whole.filterMode = FilterMode.Bilinear;
                Graphics.Blit(whole, canvas);
                RenderTexture.active = canvas;
                small = new Texture2D(width, height, TextureFormat.RGB24, false);
                small.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                File.WriteAllBytes(PathOf(image), small.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = before;
                if (canvas != null) RenderTexture.ReleaseTemporary(canvas);
                UnityEngine.Object.DestroyImmediate(whole);
                if (small != null) UnityEngine.Object.DestroyImmediate(small);
            }
        }
    }
}
