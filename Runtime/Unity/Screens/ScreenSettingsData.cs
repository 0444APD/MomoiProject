using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace GBible.Data
{
    // DB › 화면 설정(항목 하나): 모든 화면이 함께 쓰는 Panel Settings·테마 USS·글꼴, 때가 되면 저절로 열 화면(고르기 · 일시정지).
    // ScreenSetup.Ensure(AI의 DB 반영 스크립트 · 에디터를 열 때의 정리)가 Panel Settings·테마 파일과 이 항목을 만든다.
    [Database("화면 설정", Group = "개발", Order = 30, IdPrefix = "screens", Single = true)]
    public sealed class ScreenSettingsData : GameData
    {
        [FieldLabel("Panel Settings"), Tooltip("UI Toolkit 패널 설정(화면 크기 맞춤·기본 테마). 에디터가 Assets/MomoiProject/UI/PanelSettings.asset을 저절로 만든다")] public PanelSettings panelSettings;
        [FieldLabel("테마 USS"), Tooltip("모든 화면에 붙는 USS(뒷배경 색·기본 글자 크기 변수)")] public List<StyleSheet> theme = new List<StyleSheet>();
        [FieldLabel("글꼴"), Tooltip("모든 화면의 글꼴(TTF·OTF). 한글이 든 글꼴을 넣는다. 굵은 글을 진짜 굵은 글꼴로 그리려면 아래 '글꼴 에셋'을 쓴다(이 칸은 가짜 굵게)")] public Font font;
        [FieldLabel("글꼴 에셋"), Tooltip("UI Toolkit 글꼴 에셋(TextCore Font Asset — Create › Text Core › Font Asset). 굵기 표(Font Weights)에 굵은 글꼴 에셋을 이어 두면 굵은 글이 진짜 굵은 글꼴로 나온다. 넣으면 위 '글꼴'보다 먼저 쓴다")] public FontAsset fontAsset;
        [FieldLabel("고르기 화면"), DataRef(typeof(ScreenData), Optional = true), Tooltip("선택 대기(Game.Ask·선택 요구·가중치 표에서 고르기)가 생기면 저절로 열고 답하면 닫는 화면. 비우면 저절로 열지 않는다")] public string choiceScreen = "";
        [FieldLabel("실패를 알림으로"), Tooltip("화면 버튼이 보낸 행동이 플레이어용 실패(Game.Fail·비용 모자람 …)로 끝나면 그 글을 알림(GameScreens.Toast)으로 보냅니다")] public bool failureToast = true;
        [FieldLabel("일시정지 화면"), DataRef(typeof(ScreenData), Optional = true), Tooltip("닫을 화면이 없을 때 뒤로(Esc)를 누르면 여는 화면. 비우면 아무것도 열지 않는다")] public string pauseScreen = "";

        public override void ValidateData(IValidationContext context)
        {
            if (panelSettings == null) context.Warning("Panel Settings가 없습니다. 게임이 켜질 때 테마 없는 임시 설정을 만듭니다(에디터를 다시 열면 저절로 만들어진다).");
            if (theme.Contains(null)) context.Error("테마 USS에 빈 칸이 있습니다.");
            if (font == null && fontAsset == null) context.Warning("글꼴이 비어 있습니다. 한글이 든 글꼴(TTF·OTF)이나 글꼴 에셋을 넣지 않으면 기기에 따라 한글이 빈 네모로 보입니다.");
        }
    }
}
