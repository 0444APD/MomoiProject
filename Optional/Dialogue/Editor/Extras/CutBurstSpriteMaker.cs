using System.IO;
using UnityEditor;
using UnityEngine;

namespace GBible.Dialogue
{
    // 폭발 컷 모양 그림: 없으면 코드로 칠해 PNG로 저장하고, 알파 있는 Sprite로 들인다.
    [InitializeOnLoad]
    public static class CutBurstSpriteMaker
    {
        public const string Folder = "Assets/MomoiProject/Art/StoryExtras";
        public const string AssetPath = Folder + "/CutBurst.png";
        const int Size = 512;
        const int Spikes = 16;

        static CutBurstSpriteMaker()
        {
            EditorApplication.delayCall += Ensure;
        }

        public static void Ensure()
        {
            if (!File.Exists(AssetPath))
            {
                MakeFolder(Folder);
                File.WriteAllBytes(AssetPath, Paint().EncodeToPNG());
                AssetDatabase.ImportAsset(AssetPath, ImportAssetOptions.ForceUpdate);
                return;
            }
            var importer = AssetImporter.GetAtPath(AssetPath) as TextureImporter;
            if (importer != null && !CutBurstImport.IsReady(importer))
                AssetDatabase.ImportAsset(AssetPath, ImportAssetOptions.ForceUpdate);
        }

        static void MakeFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            MakeFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        // 들쭉날쭉한 별 모양 — 고정 씨앗이라 늘 같은 그림
        static Texture2D Paint()
        {
            var random = new System.Random(7);
            var count = Spikes * 2;
            var points = new Vector2[count];
            for (var i = 0; i < count; i++)
            {
                var spike = i % 2 == 0;
                var angle = (i + (float)(random.NextDouble() - 0.5) * 0.5f) / count * Mathf.PI * 2f;
                var radius = spike ? 0.43f + 0.06f * (float)random.NextDouble() : 0.29f + 0.06f * (float)random.NextDouble();
                points[i] = new Vector2(0.5f + Mathf.Cos(angle) * radius, 0.5f + Mathf.Sin(angle) * radius) * Size;
            }

            var pixels = new Color32[Size * Size];
            for (var y = 0; y < Size; y++)
            for (var x = 0; x < Size; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                var d = Distance(points, p);
                var a = Mathf.Clamp01(Inside(points, p) ? 0.5f + d : 0.5f - d);    // 가장자리 1픽셀 부드럽게
                pixels[y * Size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        static bool Inside(Vector2[] poly, Vector2 p)
        {
            var inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                var a = poly[i];
                var b = poly[j];
                if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)
                    inside = !inside;
            }
            return inside;
        }

        static float Distance(Vector2[] poly, Vector2 p)
        {
            var best = float.MaxValue;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                var a = poly[j];
                var ab = poly[i] - a;
                var t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, (a + ab * t - p).magnitude);
            }
            return best;
        }
    }

    // 들일 때마다 Sprite(알파) 설정을 지킨다.
    public sealed class CutBurstImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (assetPath != CutBurstSpriteMaker.AssetPath) return;
            var importer = (TextureImporter)assetImporter;
            if (IsReady(importer)) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
        }

        public static bool IsReady(TextureImporter importer) =>
            importer.textureType == TextureImporterType.Sprite
            && importer.spriteImportMode == SpriteImportMode.Single
            && importer.alphaIsTransparency
            && !importer.mipmapEnabled;
    }
}
