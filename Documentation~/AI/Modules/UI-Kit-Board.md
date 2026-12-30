# UI 키트 — 끌어서 보는 넓은 판(트리 그래프 · 타일 지도)

화면보다 넓은 것을 끌어서 옮겨 보는 요소다. 스크롤(`KitScroll`)이 아니다. **굵은 것**이 기본값이다. USS 속성(`--…`)은 프로젝트 USS의 클래스에 적는다(UXML의 `style`에 적지 않는다 — `Modules/UI-Design.md` 3절).

## 1. 트리 그래프

스킬트리 · 해금 · 연구처럼 앞의 것을 열어야 다음 것이 열리는 것. `<MomoiProject.KitGraph name="tree" rooted="true" class="my-tree" />`(넓이와 자리는 클래스가 준다).

```csharp
_tree = Q<KitGraph>("tree");
_tree.root = 캐릭터 그림;                       // rooted일 때 맨 위의 그림
_tree.Picked += id => { _picked = id; Draw(); };
// Draw — 값이나 고른 것이 바뀔 때마다. 칸의 상태는 화면이 정한다
_tree.Show(skills.Select(s => new KitGraphNode { id = s.Id, name = Texts.NameOf(s.Id), icon = s.icon, row = s.row, column = s.column, big = s.isKey, after = s.requires, state = StateOf(s) }).ToList(), _picked);
```

| 속성 | 선택지 | 쓰는 것 |
|---|---|---|
| 칸의 상태 | 열었음(채움 · 빛) · 지금 열 수 있음(테두리) · 조건은 찼지만 지금은 못 엶 · 잠김(자물쇠) | `state = Open · Ready · Waiting · Locked` |
| 칸의 자리 | 위에서 몇 줄째 · 가로 자리(0.5처럼 사이도 된다) — DB 칸으로 두어 개발자가 고친다 | `row` · `column` |
| 뜻이 큰 칸 | **보통** · 크게 | `big` |
| 맨 위의 주인 그림 | **없음** · 있음(`after`가 빈 칸이 여기서 뻗는다) | `rooted` · `root` |
| 포인트 색 | **강조 색** · 따로 | `--graph-point` · `--graph-point-ink`(그 위의 아이콘) |
| 선 | 잠긴 선 · 지금 열 수 있는 선(연 선은 포인트 색) | `--graph-line` · `--graph-line-ready` |
| 빛 | 세기(**1.6** · 0 = 없음) | `--graph-glow` |
| 크기 · 사이 | 칸(**72** · 큰 칸 **96** · 주인 **112**) · 가로 **168** · 세로 **160** | `--graph-tile` · `-tile-big` · `--graph-root` · `--graph-step-x` · `-step-y`(단위 없이 숫자) |

- 이름은 올렸거나 고른 칸 아래에만 뜬다. 설명 · 비용 · 여는 버튼은 칸 위가 아니라 한쪽의 고른 칸 정보와 우측 하단에 둔다(한 대상을 보는 씬 — `Modules/UI-Design.md` 1-4 · 1-7).
- 줄을 건너뛰어 잇는 칸은 사이의 칸과 다른 `column`에 둔다. 선이 그 칸을 지나간다.

## 2. 타일 지도

맵이 타일(격자)로 되어 있으면 미니맵은 카메라로 찍지 않고 맵 데이터로 그린다. `<MomoiProject.KitMap name="map" class="kit-fill my-map" />`. 칸의 종류마다 USS 색 하나(`--map-<종류>`)이고 종류의 이름은 프로젝트가 정한다.

```csharp
// 맵이 바뀔 때 한 번(y는 위에서 아래로 — Unity Tilemap은 뒤집는다). 빈 글이면 그리지 않는다
_map.Draw(level.width, level.height, (x, y) => level.IsWall(x, y) ? "wall" : level.IsWater(x, y) ? "water" : "floor");
// Tick — 자리는 칸 단위(왼쪽 위가 0, 칸의 가운데는 +0.5). 월드 자리를 바꾸는 함수는 하나만 둔다
var me = ToTile(hero.position);
_map.Follow(me);
_map.Mark("me", me, "kit-map-mark--me");
```

| 속성 | 선택지 | 쓰는 것 |
|---|---|---|
| 쓰임 | **전체 지도**(끌기 · 휠 확대) · HUD 구석(손대지 않고 나를 따라간다) · 맵 전체가 늘 보임 | (없음) · `still="true"` · `whole="true"` |
| 칸의 색 | 종류마다 하나(키트에 있는 것: `wall` · `floor` · `water` · `point`) | `--map-<종류>` |
| 한 칸의 크기 | 처음 **14** · 최소 **4** · 최대 **40** | `--map-tile` · `-tile-min` · `-tile-max` |
| 표시(나 · 동료 · 목표) | 점 · 안에 `KitIcon`이나 그림을 넣기 · 돌리기 | `Mark(이름, 자리, 클래스)`가 요소를 돌려준다 · 지우기 `Unmark` |
| 칸 하나만 바꾸기 | 문이 열림 · 상자를 찾음 | `Paint(x, y, 종류)` |
| 나에게 돌아가기 | 끌어 옮기면 따라가기를 멈춘다 | `Center()` |

### 2-1. 시야와 안개가 있는 프로젝트

지도에도 둘을 건다. 시야나 안개가 없는 게임이면 걸지 않는다.

- **가 보지 않은 곳을 덮는다**: 텍스처가 지도를 덮고 있다가 지나간 둘레만 지워진다. `KitMapCover`를 만들어 `map.Cover`에 넣고, 매 프레임 내 자리를 준다(HUD가 부른다 — 지도를 닫아 두어도 밝혀지게).

```csharp
_cover = new KitMapCover(level.width, level.height, radius: 6, saved: 이어 할 때 앞서 적어 둔 글);   // 맵마다 하나. 맵이 바뀌면 앞의 것은 Dispose
_map.Cover = _cover;                                       // HUD의 미니맵과 전체 지도가 같은 것을 써도 된다
if (_cover.Reveal(ToTile(hero.position))) { … }            // 처음 밟은 칸이면 참
var text = _cover.Save();                                  // 저장할 글. 규칙이 읽지 않는 보기용이면 맵의 이름과 함께 PlayerPrefs, 세이브에 남아야 하면 저장하는 행동에서 판 데이터로
```

- **지금 시야 밖을 어둡게**: `map.See((x, y) => 보이는 칸인가)`. 시야가 바뀔 때 부른다. 어두운 정도 `--map-unseen` **0.72**.
- 덮개의 그림: 비우면 붓 자국을 만들어 쓴다 · 프로젝트의 이어 붙는 그림 `--map-cover-texture: url(…)`(가져오기는 Default · Repeat). 색은 어두운 곳 · 밝은 곳 둘(`--map-cover-low` · `-high`)이고, 그림의 제 색을 쓰려면 `--map-cover-own: 1`. 한 장이 덮는 칸 수 `--map-cover-size` **60**.
- 적 · 상자의 표시는 `_cover.IsOpen(자리)`가 참일 때만 찍는다. 덮개는 칸만 가리고 표시는 가리지 않는다.
- 밝혀지는 거리는 DB › 밸런싱 값으로 둔다.
