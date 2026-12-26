using System;
using System.Linq;
using GBible.EditorTools.UI;
using UnityEditor;
using UnityEngine;

namespace GBible.EditorTools
{
    // 스프라이트 맞춤 창. 틀 인스펙터에서 열거나, 개발자가 부탁하면 AI가 '그림 맞추기'로 연다. 맞춤이 끝나면(적용·취소) 저절로 닫힌다.
    // 도메인을 다시 읽으면 내용이 사라지므로 그 전에 닫는다(빈 창이 남지 않게).
    public sealed class SpriteFramingWindow : EditorWindow
    {
        public static void Open(Sprite source, string frame, Action applied = null)
        {
            if (source == null) return;
            var window = GsWindows.Open<SpriteFramingWindow>($"스프라이트 맞춤 · {source.name}", new Vector2(780, 680));
            window.Fill(source, frame, applied);
        }

        [EditorTask("그림 맞추기")]
        static string OpenTask(string value)
        {
            var parts = value.Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
            var frames = string.Join(", ", SpriteSpecEditor.Frames.Select(f => f.Id));
            if (parts.Length < 2) throw new ArgumentException($"'그림 맞추기 <틀 ID> <그림 경로>'로 적습니다. 틀: {(frames.Length > 0 ? frames : "없음")}");
            if (SpriteSpecEditor.FrameOf(parts[0]) == null) throw new ArgumentException($"'{parts[0]}' 틀이 없습니다. 틀: {(frames.Length > 0 ? frames : "없음")}");
            var source = AssetDatabase.LoadAssetAtPath<Sprite>(parts[1].Trim());
            if (source == null) throw new ArgumentException($"'{parts[1]}'에 스프라이트가 없습니다.");
            Open(source, parts[0]);
            return "맞춤 창을 열었습니다";
        }

        void Fill(Sprite source, string frame, Action applied)
        {
            rootVisualElement.Clear();
            var host = Gs.Col();
            Gs.Apply(host);
            host.style.flexGrow = 1;
            rootVisualElement.Add(host);
            var modal = GsSpriteFraming.Open(host, source, frame, applied);
            if (modal == null)
            {
                EditorApplication.delayCall += CloseSelf;
                return;
            }
            modal.Closed += () => EditorApplication.delayCall += CloseSelf;
        }

        void CloseSelf()
        {
            if (this != null) Close();
        }

        void OnEnable() => AssemblyReloadEvents.beforeAssemblyReload += CloseSelf;

        void OnDisable() => AssemblyReloadEvents.beforeAssemblyReload -= CloseSelf;
    }
}
