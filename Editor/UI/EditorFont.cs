// 에디터 도구 창의 글꼴: Pretendard(GBible에 든 원본 — Regular · SemiBold · Bold). Gs.Apply가 입힌다(디자인 시스템을 쓰는 창은 모두).
// 글꼴을 정하지 않은 에디터 창은 Unity 기본 글꼴(영문 Inter)에 한글만 OS의 대체 글꼴이 섞여 그려진다.
// 프로젝트의 글꼴 에셋(게임 화면용 — 새 글자를 그릴 때마다 파일이 바뀐다)을 건드리지 않게, 원본 글꼴로 메모리에만 있는 글꼴 에셋을 만들어 쓴다.
using System.Collections.Generic;
using GBible.EditorTools;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace GBible.EditorTools.UI
{
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class EditorFont
    {
        static FontAsset _regular;
        static readonly List<FontAsset> _made = new List<FontAsset>();

        // 그 창(뿌리)과 그 안의 모든 글자에 글꼴을 입힌다. 글꼴 파일이 없으면 Unity 기본 글꼴 그대로.
        public static void Apply(VisualElement root)
        {
            var font = Regular();
            if (font != null && root != null) root.style.unityFontDefinition = FontDefinition.FromSDFFont(font);
        }

        // 굵기 표가 이어진 Regular(굵게 쓴 글 = 진짜 Bold, 600 = SemiBold).
        public static FontAsset Regular()
        {
            if (_regular != null) return _regular;
            var regular = Make("Pretendard-Regular");
            if (regular == null) return null;
            var semiBold = Make("Pretendard-SemiBold");
            var bold = Make("Pretendard-Bold");
            if (semiBold != null) regular.fontWeightTable[6].regularTypeface = semiBold;
            if (bold != null)
            {
                regular.fontWeightTable[7].regularTypeface = bold;
                if (semiBold != null) semiBold.fontWeightTable[7].regularTypeface = bold;
            }
            return _regular = regular;
        }

        static FontAsset Make(string name)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>($"{FontSetup.PackageFonts}/{name}.otf");
            if (font == null) return null;
            var asset = FontAsset.CreateFontAsset(font, 64, 6, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
            if (asset == null) return null;
            asset.name = name + " (에디터 창)";
            asset.hideFlags = HideFlags.HideAndDontSave;
            if (asset.material != null) asset.material.hideFlags = HideFlags.HideAndDontSave;
            foreach (var texture in asset.atlasTextures)
                if (texture != null) texture.hideFlags = HideFlags.HideAndDontSave;
            _made.Add(asset);
            return asset;
        }

        // 코드를 다시 읽을 때 만든 것을 지운다(저장하지 않는 에셋은 저절로 사라지지 않는다).
        [InitializeOnLoadMethod]
        static void Hook() => AssemblyReloadEvents.beforeAssemblyReload += Release;

        static void Release()
        {
            foreach (var asset in _made)
            {
                if (asset == null) continue;
                foreach (var texture in asset.atlasTextures)
                    if (texture != null) Object.DestroyImmediate(texture);
                if (asset.material != null) Object.DestroyImmediate(asset.material);
                Object.DestroyImmediate(asset);
            }
            _made.Clear();
            _regular = null;
        }
    }
}
