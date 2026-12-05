using System.Collections.Generic;
using System.IO;
using System.Linq;
using GBible.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace GBible.EditorTools
{
    // 화면(UI Toolkit) 준비: Assets/UI에 기본 테마(.tss)·Panel Settings·프로젝트 테마 USS·GBible 기본 글꼴 에셋(FontSetup)을 만들고, DB › 화면 설정 항목을 적용 전으로 만든다.
    // 이미 있는 파일·항목은 건너뛴다(사람이 고친 것을 덮지 않는다). AI의 DB 반영 스크립트 · 에디터 정리(Upkeep)가 부른다(ScreenSetup.Ensure()).
    // 폴더: Assets/MomoiProject/UI/Screens(화면 UXML·USS), Assets/MomoiProject/UI/Items(목록 한 칸 UXML). 화면 코드는 Assets/MomoiProject/Code/Client/Screens.
    public static class ScreenSetup
    {
        public const string Folder = ProjectFolders.UI;
        public const string ThemeFile = Folder + "/DefaultTheme.tss";
        public const string PanelFile = Folder + "/PanelSettings.asset";
        public const string ProjectThemeFile = Folder + "/Theme.uss";


        // 만든 것의 목록을 돌려준다(없으면 빈 목록). commit: DB 항목을 작업본이 아니라 바로 저장한다(에디터가 저절로 만들 때 — EditorDatabase.Upkeep).
        public static List<string> Ensure(bool commit = false)
        {
            var made = new List<string>();
            EditorDatabase.EnsureFolder(Folder);
            EditorDatabase.EnsureFolder(Folder + "/Screens");
            EditorDatabase.EnsureFolder(Folder + "/Items");

            if (!File.Exists(ThemeFile))
            {
                File.WriteAllText(ThemeFile, "@import url(\"unity-theme://default\");\n");
                AssetDatabase.ImportAsset(ThemeFile);
                made.Add(ThemeFile + " (UI Toolkit 기본 테마)");
            }
            if (!File.Exists(ProjectThemeFile))
            {
                File.WriteAllText(ProjectThemeFile, ProjectTheme);
                AssetDatabase.ImportAsset(ProjectThemeFile);
                made.Add(ProjectThemeFile + " (프로젝트 테마: 색·글자 크기)");
            }
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelFile);
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemeFile);
                panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                panel.referenceResolution = new Vector2Int(1920, 1080);
                panel.match = 0.5f;
                AssetDatabase.CreateAsset(panel, PanelFile);
                AssetDatabase.SaveAssets();
                made.Add(PanelFile + " (1920×1080 기준으로 맞춤)");
            }

            var theme = AssetDatabase.LoadAssetAtPath<StyleSheet>(ProjectThemeFile);
            var settings = EditorDatabase.Instance.OfType<ScreenSettingsData>().FirstOrDefault();
            // 글꼴: 칸이 비었으면 GBible 기본 글꼴(Pretendard — FontSetup). 프로젝트가 넣은 글꼴은 건드리지 않는다.
            var noFont = settings == null || (settings.font == null && settings.fontAsset == null);
            var font = noFont ? FontSetup.Defaults(made)?.regular : null;
            if (settings == null && commit)
            {
                settings = (ScreenSettingsData)EditorDatabase.Instance.Create(typeof(ScreenSettingsData), "screenSettings");
                settings.panelSettings = panel;
                if (theme != null) settings.theme.Add(theme);
                settings.fontAsset = font;
                EditorUtility.SetDirty(settings);
                AssetDatabase.SaveAssetIfDirty(settings);
                made.Add("DB › 화면 설정 'screenSettings'");
            }
            else if (settings == null)
            {
                settings = (ScreenSettingsData)EditorDatabase.Staging.Add(typeof(ScreenSettingsData), "screenSettings");
                settings.panelSettings = panel;
                if (theme != null) settings.theme.Add(theme);
                settings.fontAsset = font;
                EditorDatabase.Staging.Touch();
                made.Add("DB › 화면 설정 'screenSettings'(적용 전)");
            }
            else if (settings.panelSettings == null || (theme != null && !settings.theme.Contains(theme)) || font != null)
            {
                var work = (ScreenSettingsData)EditorDatabase.Staging.Work(settings);
                if (work.panelSettings == null) work.panelSettings = panel;
                if (theme != null && !work.theme.Contains(theme)) work.theme.Add(theme);
                if (font != null && work.font == null && work.fontAsset == null) work.fontAsset = font;
                EditorDatabase.Staging.Touch();
                made.Add($"DB › 화면 설정 '{settings.Id}'에 Panel Settings·테마·글꼴 연결(적용 전)");
            }
            return made;
        }

        const string ProjectTheme =
@"/* 프로젝트 테마: 모든 화면에 붙는다(DB › 화면 설정 › 테마 USS). 기본 화면(고르기·설정·슬롯·일시정지·확인·알림)도 이 변수를 쓴다.
   값을 바꾸면 모든 화면의 색·크기가 바뀐다. 클래스(.momoi-panel · .momoi-button · .momoi-title …)를 여기서 덮어써도 된다.
   기본 화면의 지금 모양(예시 값 — 프로젝트에서 바꾼다. GBible AI/Modules/UI-Design.md 5절): 차가운 검정 + 종이 흰색, 매트·플랫(테두리 강조·그림자 없음). 패널 면은 단색 + 아주 옅은 조각(UI 키트 KitPanel).
   뒷배경은 DB › 화면의 '뒷배경'(일반 · 블러 = 알림만 · UI 배경). 프로젝트의 색은 아래 변수로만. */

:root {
    --momoi-paper: rgb(244, 243, 240);
    --momoi-paper-text: rgb(38, 38, 42);
    --momoi-paper-dim: rgb(128, 128, 134);
    --momoi-folder: rgb(222, 221, 218);
    --momoi-folder-text: rgb(52, 52, 56);
    --momoi-cover: rgb(36, 37, 41);
    --momoi-cover-text: rgb(236, 236, 238);
    --momoi-stone: rgb(54, 56, 61);
    --momoi-stone-text: rgb(220, 222, 226);
    --momoi-colorpaper: rgb(206, 196, 178);
    --momoi-colorpaper-text: rgb(48, 42, 34);

    --momoi-text: rgb(236, 236, 238);
    --momoi-dim: rgb(150, 152, 158);
    --momoi-panel: rgb(244, 243, 240);
    --momoi-panel-text: rgb(38, 38, 42);
    --momoi-button: rgb(36, 37, 41);
    --momoi-button-text: rgb(236, 236, 238);
    --momoi-button-hover: rgb(58, 60, 66);
    --momoi-accent: rgb(204, 184, 146);
    --momoi-accent-text: rgb(34, 30, 24);
    --momoi-backdrop: rgba(12, 12, 16, 0.22);
    --momoi-ui-backdrop: rgb(222, 220, 214);
    --momoi-radius: 6px;
    --momoi-font-size: 18px;
}
";
    }
}
