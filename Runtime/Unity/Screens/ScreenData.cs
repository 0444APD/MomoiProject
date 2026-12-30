using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace GBible.Data
{
    // 화면이 뜨는 층. 위의 층이 아래 층을 덮는다.
    public enum ScreenLayer
    {
        [InspectorName("바탕(HUD)")] Base,
        [InspectorName("창(메뉴)")] Window,
        [InspectorName("팝업(위에 뜨는 창)")] Popup,
        [InspectorName("알림(입력을 막지 않음)")] Toast,
    }

    // 화면 뒤에 까는 것(AI/Modules/UI-Code.md 6절 — 뒷배경 3가지). 아래 입력을 막는 화면은 셋 모두 아래를 누를 수 없게 덮는다.
    public enum ScreenBackdrop
    {
        [InspectorName("일반 배경(뒤 장면이 그대로)")] Plain,
        [InspectorName("블러(뒤를 흐리게)")] Blur,
        [InspectorName("UI 배경(화면 전체를 덮음)")] Ui,
    }

    // 이 화면이 위에 열린 동안 아래 화면의 내용을 어떻게 하나(AI/Modules/UI-Screens.md 3-1). 숨긴 화면도 닫힌 것은 아니다 — 위를 치우면 그대로 돌아온다.
    public enum ScreenBelow
    {
        [InspectorName("뒷배경에 맞게(일반 = 그대로 · 블러 = 창을 숨김 · UI 배경 = 모두 숨김)")] Auto,
        [InspectorName("그대로 둔다")] Keep,
        [InspectorName("창 · 팝업을 숨긴다")] Windows,
        [InspectorName("HUD까지 숨긴다")] All,
    }

    // DB › 화면: UI Toolkit 화면 하나 — UXML, 뜨는 층, 아래 입력을 막나, 뒤로(Esc)로 닫히나, 어느 씬에서 저절로 열리나.
    // 코드는 [BindTo(GameIds.Screen.X)] class X : GameScreen. 값을 보이기만 하는 칸은 코드 없이 UXML의 binding-path로(ScreenBinding).
    // 여는 법: GameScreens.Open(GameIds.Screen.X) · 열 씬 · 게임이 켜지면 열기.
    [Database("화면", Group = "DB", Order = 48, IdPrefix = "screen")]
    public sealed class ScreenData : GameData
    {
        [FieldLabel("UXML"), Tooltip("이 화면의 UXML(Assets/MomoiProject/UI/Screens/…)")] public VisualTreeAsset layout;
        [FieldLabel("더할 USS"), Tooltip("이 화면에만 붙는 USS. 모든 화면에 붙는 것은 DB › 화면 설정의 테마")] public List<StyleSheet> styles = new List<StyleSheet>();
        [FieldLabel("목록 칸 UXML"), Tooltip("목록 한 칸의 UXML(Assets/MomoiProject/UI/Items/…). 코드는 Item(\"파일 이름\")으로 찾는다. 화면 UXML에 <ui:Template>로 적은 것도 찾는다")] public List<VisualTreeAsset> items = new List<VisualTreeAsset>();
        [FieldLabel("층")] public ScreenLayer layer = ScreenLayer.Window;
        [FieldLabel("뒷배경"), Tooltip("일반 배경: 뒤의 장면이 그대로 보인다. 블러: 뒤를 흐리고 아주 옅게 어둡게 한다. UI 배경: 화면 전체를 단색으로 덮는다")] public ScreenBackdrop backdrop;
        [FieldLabel("아래 화면"), Tooltip("이 화면이 위에 열린 동안 아래 화면의 내용. 숨겨도 닫히지 않고, 이 화면을 닫으면 그대로 돌아온다. 아래 화면에서 계속 보일 것에는 클래스 momoi-stay")] public ScreenBelow below;
        [FieldLabel("함께 깔 배경"), DataRef(typeof(ScreenData), Optional = true), Tooltip("이 화면의 뒤에 깔 배경 화면(그림 · 무늬만 있는 화면). 같은 배경을 쓰는 화면끼리 바뀌는 동안에는 배경이 그대로 남고, 쓰는 화면이 모두 닫히면 함께 닫힌다")] public string background = "";
        [FieldLabel("가려지면 치운다"), Tooltip("위의 화면이 이 화면을 숨길 때 닫아 두었다가, 위가 치워지면 같은 값으로 다시 연다. 칸이 아주 많거나 영상 · 3D 그림이 든 무거운 화면만 켠다(스크롤 자리 같은 화면의 상태는 잃는다)")] public bool unloadCovered;
        [FieldLabel("아래 입력 막기"), Tooltip("창: 켜면 열린 동안 아래 층 화면을 누를 수 없습니다. 팝업은 늘 막고, 바탕·알림은 막지 않습니다")] public bool blockInput = true;
        [FieldLabel("뒤로(Esc)로 닫기")] public bool closeOnBack = true;
        [FieldLabel("열린 동안 게임 시간 멈춤")] public bool pauseTime;
        [FieldLabel("열 씬"), Tooltip("이 씬이 열리면 저절로 열고, 다른 씬이 열리면 닫습니다(이름 끝의 *는 앞부분이 같은 씬 모두 — Dungeon*). 테스트 씬에서는 그 테스트 씬이 복사해 온 게임 씬 이름으로도 봅니다. 비우면 코드(GameScreens.Open)나 '게임이 켜지면 열기'로")] public List<string> scenes = new List<string>();
        [FieldLabel("게임이 켜지면 열기")] public bool openOnStart;

        public override void ValidateData(IValidationContext context)
        {
            if (layout == null) context.Error("UXML이 없습니다.");
            if (!string.IsNullOrEmpty(background) && background == Id) context.Error("'함께 깔 배경'이 자기 자신입니다.");
            if (!string.IsNullOrEmpty(background) && backdrop == ScreenBackdrop.Ui) context.Warning("뒷배경이 'UI 배경'이면 '함께 깔 배경'이 가려 보이지 않습니다. 뒷배경을 일반이나 블러로 바꾸세요.");
            if (unloadCovered && pauseTime) context.Warning("'가려지면 치운다'와 '열린 동안 게임 시간 멈춤'을 함께 켰습니다. 위에 다른 창이 열린 동안에는 시간이 흐릅니다.");
            if (openOnStart && scenes.Count > 0) context.Warning("'게임이 켜지면 열기'와 '열 씬'을 함께 켰습니다. 열 씬이 아닌 씬에 가면 닫힙니다.");
        }
    }
}
