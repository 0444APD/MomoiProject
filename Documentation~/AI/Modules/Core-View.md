# Core-View — 화면 코드와 씬 코드

`Client`의 화면 코드 · 씬 코드 · 입력 · 카메라를 만들거나 고칠 때 세션에 한 번 끝까지 읽는다(먼저 `Modules/Core.md`).

## 1. 규칙과 화면의 경계

화면 코드(Client)는 세 가지만 한다.
- **읽기**: `Game.Data()`·`Find`로 그릴 때마다 다시 꺼낸다(쥐고 있던 객체는 불러오기 뒤 옛 인스턴스일 수 있다 — 행동에 넣는 것은 괜찮다). 값만 보이는 칸은 UXML `binding-path`. 화면 코드에 규칙 계산을 복사하지 않는다 — 예상 값·"낼 수 없음" 이유는 `Game.Preview(행동, g => 읽기)`·`Game.CanDo(행동, out 이유)`(행동 밖에서, 그릴 때 한 번).
- **보내기**: 입력을 행동 하나로 바꿔 `OnClick("이름", () => new 행동())`·`GameScreens.Do(() => …)`(MonoBehaviour면 `Game.Do`)로 넘기는 데까지. `GameView.Busy`(연출 중·선택 대기·대사가 열려 있음·`GameView.AddBusy`로 더한 때)면 받지 않는다. Undo 버튼은 `Game.Session.Undo()`(행동이 아니라 화면 일).
- **받기**: 연출은 `session.Events.SubscribeAfterAction<이벤트>(e => GameView.Present(연출(e)))`. 받은 `IDisposable`은 화면 코드면 `Own(…)`, MonoBehaviour면 `OnDisable`에서 `Dispose`한다(세션은 씬보다 오래 산다). 연결은 `Bootstrap.Started`나 화면 코드에(규칙 등록 `RegisterRules`와 나눈다 — `Modules/Core-Rules.md` 4절). 연출 시간은 `GameView.Wait`·`GameView.DeltaTime`(손으로 만든 대기열·`WaitForSeconds`를 쓰지 않는다). [필수] `done()` 콜백 연출은 `done`을 부른다(안 부르면 연출 대기열이 제한 시간(기본 30초)까지 멈춘다).

그 밖의 경계:
- 화면의 모양은 `Modules/UI-Design.md`, 화면 시스템(UXML·DB › 화면·화면 코드·binding-path)은 `Modules/UI-Screens.md`를 따른다. UXML·USS·화면 코드는 AI가 쓰고 프리팹·인스펙터 연결은 쓰지 않는다. 다른 UI 방식(UGUI 프리팹·UI 에셋)은 들이지 않는다.
- 씬에 놓이는 것(캐릭터·카드 오브젝트)은 `GameView.Redraw(그리기, 키…)`·`ViewList`·컴포넌트 '데이터 연결'로 프레임 끝에 한 번 그린다(값이 바뀔 때마다·`Update`에서 그리지 않는다). 데이터 id로 찾을 때는 `GameView.Find<T>(id)`(오브젝트)·`GameView.FindElement(id)`(UI 칸), 잠깐 띄우는 요소는 `GameScreens.Overlay`에.
- **씬 전환**은 화면이 직접 하지 않는다(`SceneManager.LoadScene`을 부르지 않는다): 행동이 판 데이터의 씬 필드(`run.scene = "Battle"`)를 바꾸고 Bootstrap '씬 흐름'이 연다(반영 스크립트에서 `EditorSetSceneFlow(GameIds.PlayerData.Run.Id, "scene", "Title")`). 매칭큐의 로비 ↔ 방은 접속 상태라 씬 흐름으로 바꾸지 않는다(`Modules/Multiplayer.md`).
- **프리팹은 AI가 만든다**: 개발자가 말로 준 양식(스프라이트·애니메이션·충돌체·크기)대로 반영 스크립트에서 `PrefabUtility.SaveAsPrefabAsset`(애니메이션은 `AnimatorController`에 개발자가 둔 클립을 연결)으로 `Assets/MomoiProject/Prefabs/`에 만들고 DB › 프리팹(`PrefabData`)에 등록한다. 화면 코드는 `Game.Entry<PrefabData>(GameIds.Prefab.X).prefab`로 읽는다(인스펙터 연결 없음). 개발자는 프리팹을 만지지 않고 리소스만 준다(`Modules/Testing-Assets.md` 7-2). 양식이 바뀌면 반영 스크립트 버전을 올려 같은 경로에 다시 만든다(GUID 그대로). 리소스가 없으면 임시로(`Modules/Testing-Assets.md` 7-3).
- **시스템 오브젝트**(판 그리기·끌기 입력·카메라)는 DB › 프리팹으로 만들고 씬이 열릴 때 코드가 만든다: `Bootstrap.Started`에서 지금 씬을 보고, 그 뒤는 `SceneManager.sceneLoaded`로 그 씬일 때 `Instantiate(Game.Entry<PrefabData>(GameIds.Prefab.X).prefab)`(다르게 하면 보고). 테스트 씬은 `TestScene.sourceScene`으로 어느 게임 씬인지 안다.

## 2. 화면 쪽 도구

UI·입력·카메라·이동은 프로젝트의 `Client`에 만든다. GBible 코드에 넣지 않는다 — 입력·카메라·이동은 수정 요청도 하지 않고, UI·시각 효과 가운데 일반화할 만한 기법만 틀로 넣을지 묻는다(`Modules/UI-Kit.md` 4절).

- 입력: 키·패드는 Input System 동작(선택 기능 '입력'을 켰으면 `GameInput.Use(동작 에셋)`), 화면 버튼은 UI Toolkit.
- 월드를 누르기 전에 화면 칸 위인지 본다(화면 칸 위에서 누른 것은 월드로 보내지 않는다):
  ```csharp
  public static bool OverScreen(Vector2 screen)   // Pointer.current.position(왼쪽 아래가 원점) — 입력을 켜지 않았으면 Input.mousePosition
  {
      var root = GameScreens.Overlay?.parent;
      if (root?.panel == null) return false;
      var picked = root.panel.Pick(RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screen.x, Screen.height - screen.y)));
      return picked != null && picked != root && root.Contains(picked);
  }
  ```
- 누른 오브젝트 → 데이터: 오브젝트를 만들 때(`ViewList`의 bind) 데이터 id를 담는 프로젝트 컴포넌트(`Client/DataTag.cs` — `public string id`)를 채워 두고, 맞은 것(`Physics.Raycast`·`Physics2D.GetRayIntersection` — 2D·3D를 섞으면 가까운 것, `Modules/View-Scenes.md`의 `WorldPointer.Pick`)에서 `GetComponentInParent<DataTag>()` → `Game.Find<T>(id)`로 찾은 객체를 행동 필드에 넣는다.
- 이동: 위치가 규칙 데이터인 게임(칸·턴제)은 행동이 칸을 바꾸고 화면은 연출로 옮긴다(`GameView.Present`). 실시간 액션은 위치가 화면 쪽이고 규칙에는 판정 보고 행동만 보낸다. 멀티면 `NetTransformSync`.
- 카메라: 보통 Client의 컴포넌트 하나(따라가기·경계·확대). 흔들기·확대 연출은 `GameView.Present`·`Play` 안에서.
- 3D 배경 위에 2D 스프라이트를 세우는 필드: 기법은 `Modules/Field-3D.md`, 셰이더·메시 만들기는 3D 필드 키트(`Templates/Field3D/`)를 복사해 고쳐 쓴다(GBible 런타임에는 없다).
- 인벤토리·슬롯 UI: 데이터는 인벤토리·자리, UI는 `List<T>` 목록 칸. 선택 기능 인벤토리는 같은 원본을 개수로 겹치는 것(슬롯 = 원본 ID + 개수)이다 — **아이템이 하나하나 다르면**(무작위 접사·내구도·강화 수치) 판 데이터의 객체 목록(고유 `id` + 원본 ID + 바뀌는 값) + 규칙 함수(슬롯 수·겹치기·나누기). 옮기기(끌어 놓기·두 번 누르기)는 놓는 순간 행동 하나, 끄는 동안에는 화면만 움직인다. 놓을 수 있는지는 `Game.CanDo`로 미리 보인다.
