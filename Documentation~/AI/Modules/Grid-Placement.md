# 격자 · 큰 수 · 자리

칸 게임의 규칙을 쓰는 세 도구다. 모두 `using GBible;`, static이고 상태가 없어 행동과 화면 코드가 같은 함수를 부른다.
- **격자**(`Grid` · `Cell`, 2절): 개체가 `x`·`y`를 들고 걸어 다니는 맵(SRPG · 로그라이크 · 농장 · 보드).
- **큰 수**(`BigNumber`, 3절): double(약 1e308)을 넘는 수치(방치형)와 가격 곡선의 합·개수.
- **자리**(`Placement`, 4절): 목록 위치가 곧 칸(조커 칸 · 핸드 · 가방 · 양편 보드 · 지팡이 칸).

## 1. 핵심 규칙

- [필수] 육각 격자는 없다(`Grid`는 네모 칸 4·8방향만). 육각 맵 기획이면 만들기 전에 묻는다(데이터 모양부터 바뀐다).
- 맵은 데이터, `Grid`는 계산이다(맵을 읽는 비용·막힘 함수를 넘긴다). 범위·맞는 칸은 규칙 함수 하나(`Board.MoveRange` · `Board.HitCells(weapon, user, aim)`)에 두고 행동과 화면(미리 칠하기)이 함께 부른다.
- 플레이어 데이터에는 `int x, y`, 계산은 `Cell`(`public Cell At => new Cell(x, y);` — 속성이라 저장 안 됨).
- [필수] 맵(레벨)은 개발자가 만든다: `DeveloperAuthored` 프로젝트 DB 종류에 `rows`. 인스턴스 맵은 AI의 고정 맵(튜토리얼·시험)에만(2-4).
- [필수] 판에서 바뀌는 칸(부서진 벽·연 문·갈아 둔 밭)은 원본을 고치지 않는다. 판 데이터 `Dictionary<string, char>`(칸 키 → 바뀐 글자)에 두고 `TileAt`이 먼저 본다.
- [필수] 딕셔너리를 도는 차례에 기대지 않는다. 차례가 결과를 바꾸면(칸마다 난수·소수 합) 키를 정렬해 돈다(`OrderBy(k => k, StringComparer.Ordinal)`). 그래야 Undo·저장·멀티에서 같다.
- 칸 키는 `Grid.Key`로만 만든다(`$"{x}, {y}"`는 공백 하나로 다른 키).
- 비용 함수는 맵 밖에서 음수다(아니면 갈 수 없는 목표를 찾다 맵 밖으로 퍼져 10만 번에서 빈 목록).
- 비용·막힘 함수 안에서 `Game.Find`·`Game.All`을 부르지 않는다. 개체가 선 칸은 먼저 사전으로(`Board.Occupants`).
- 자리 = 판 데이터의 목록 하나(`List<T>`). 칸 수만큼 요소를 미리 채우고 빈 칸은 `null`(가방 34칸 = `new List<BagPiece>(new BagPiece[34])`, 늘면 `Add(null)`). 감싸는 형식·칸 객체를 만들지 않는다. 양편 보드는 편마다 목록 하나.
- 조각 목록은 고유 `id` + 원본 ID 필드(`joker`·`item`)를 가진 객체 목록이다. ID 글자 목록은 같은 ID 둘째도 첫째 자리로 센다.
- 칸이 고정인 자리(가방·보드)에서 빼면 `list[i] = null`. 당기는 자리(조커 칸·핸드)만 `Remove`.
- 차례가 중요한 보드는 그 차례대로 담는다(목록 순서 = 턴 순서 = '놓인 것마다' 순서, 4-7 와일드프로스트).
- 배치로 정해지는 값(석판 레벨·제약)은 배치를 바꾸는 행동 안에서 다시 계산해 조각 필드에 쓴다. 켜진 조각만 담은 새 목록을 만들지 않는다(쌓인 값이 사라진다).
- 큰 수는 1e308을 넘을 수 있는 필드(쿠키·생산량)에만. 레벨·개수·체력은 `int`·`double`.
- `BigNumber`의 `m`·`e`를 코드에서 직접 고치지 않는다(값 = m × 10^e라 `x.m += 5`는 e 400이면 5 × 10^400을 더한다).
- 프로젝트에 `Grid`·`Cell`·`Placement` 클래스를 만들지 않는다(`GBible.Grid`를 가려 CS0117). 장르 확장은 `TacticsRules`처럼.

## 2. 격자(Grid)

### 2-1. API

| 멤버 | 뜻 |
|---|---|
| `Cell` | 정수 (x, y) 값 구조체. `+`·`−`·`==`, 딕셔너리 키·`HashSet`. `ToString()` = `"x,y"` |
| `Grid.Key(x, y)` · `Key(cell)` · `TryParse(키, out cell)` | `"x,y"`(공백 없음, 문화권 무관) ↔ 칸. 쉼표가 없거나 정수가 아니면 거짓 |
| `Grid.Up` (0,1) · `Down` (0,−1) · `Left` (−1,0) · `Right` (1,0) | `Up`은 "y + 1"일 뿐(화면의 위는 그리는 쪽이 정한다) |
| `GridMetric.Manhattan`(기본) · `Chebyshev` | 가로 차 + 세로 차(범위 마름모) · 큰 차(범위 정사각형). (0,0)→(3,2) = 5 · 3 |
| `Distance(a, b, metric = Manhattan)` | 거리 |
| `Neighbors(cell, diagonal = false)` | 오른쪽·위·왼쪽·아래(대각선이면 오른쪽부터 반시계 8칸). **맵 밖도 준다** |
| `Direction(from, to)` | 가장 가까운 4방향. 가로 차 ≥ 세로 차면 가로(`(4,4)` → `Right`). 같은 칸 (0,0) |
| `Rotate(offset, turns)` | 시계 90° × turns, y 위 + 기준(오른쪽 → 아래 (0,−1)). 음수 반시계, 4 = 0 |
| `Reachable(start, budget, Func<Cell,int> cost, diagonal = false)` | `Dictionary<Cell,int>` 갈 수 있는 칸 → 남은 이동력(시작 칸 포함) |
| `Path(start, goal, cost, diagonal = false, maxCost = 0, minCost = 0)` | `List<Cell>` A* 가장 싼 길. 시작 칸 뺀 차례, 마지막 = 목표, 없으면 빈 목록 |
| `Line(a, b)` | 직선의 칸(양 끝 포함, Bresenham) |
| `Visible(a, b, Func<Cell,bool> blocks)` | 사이 칸(양 끝 뺀)이 막지 않으면 참 |
| `Area(center, radius, metric = Manhattan, minRadius = 0)` | 거리 minRadius~radius인 칸 |
| `Ray(origin, dir, length)` · `Cone(origin, dir, length)` | origin 다음 칸부터 직선 length칸 · dir(4방향) 앞 삼각형(거리 d에서 좌우 d−1칸) |

비용 함수 `Func<Cell, int>` = 그 칸에 **들어가는** 이동력, 음수면 못 들어간다. 막힘 함수 `Func<Cell, bool>` = 시야를 막으면 참.

### 2-2. 동작 세부

- **Reachable**: 시작 칸 비용은 세지 않는다. 쓴 비용이 budget을 넘으면 넣지 않고, 여러 길이면 가장 많이 남는 값. 비용 0 칸 된다. 대각선 걸음도 그 칸 비용 그대로(더 비싸게 못 한다). 결과는 **지나갈 수 있는** 칸 모두 — 멈출 수 없는 칸(아군 칸)은 직접 뺀다. 비용 함수는 들어가는 칸만 받아 "벽 모서리 대각선 빠져나가기"를 막지 못한다 → 4방향으로 하거나 이웃을 직접 거른다.
- **Path**: `path[0]`이 다음 걸음. 시작 = 목표면 빈 목록. **목표 칸 비용도 센다** — 적이 선 칸이 음수면 길이 없으니 목표 칸만 들어가게 한다. `maxCost`(0 = 제한 없음)보다 비싼 길은 찾지 않는다. 10만 번을 넘으면 빈 목록. 비용이 같은 길이 여럿이어도 늘 같은 길(결정론). `minCost` = 들어갈 수 있는 칸 비용의 최솟값: 0(기본)이면 늘 가장 싼 길, 모든 칸이 1 이상이면 `minCost: 1`로 빨라진다. 가장 싼 칸보다 크게 주면 가장 싼 길이 아닐 수 있다.
- **Line·Visible**: 대칭이다(x 작은 쪽, 같으면 y 작은 쪽 끝에서 긋는다 — A가 B를 보면 B도 A를 본다). 붙은 칸은 늘 보인다. 대상이 벽 칸 위여도 보인다(양 끝은 안 본다 — 막으려면 따로 검사). 대각선으로 두 벽 사이를 지나면 막지 않는다.
- **Area·Ray·Cone**: 모양만 준다. 벽에서 멈추기는 쓰는 쪽(`Grid.Ray(…).TakeWhile(c => Board.TerrainCost(Board.TileAt(map, c)) >= 0)`). `Area`는 아래 줄(y 작은 쪽)부터 왼→오, 순서가 늘 같다(맞는 차례·로그 차례도 같다). Manhattan 반지름 2 = 13칸, Chebyshev 1 = 9칸, `Cone` 3 = 9칸. `Cone`에 대각선 dir을 넣으면 비뚤어진다.

### 2-3. 공격 범위

| 무기 | 코드 |
|---|---|
| 창(직선 2칸 관통) | `Grid.Ray(at, Grid.Direction(at, aim), 2)` |
| 브레스(앞 삼각형 3) | `Grid.Cone(at, Grid.Direction(at, aim), 3)` |
| 회오리(둘레 8칸) | `Grid.Area(at, 1, GridMetric.Chebyshev, minRadius: 1)` |
| 활(거리 2~4) | `Grid.Area(at, 4, GridMetric.Manhattan, minRadius: 2)` + `Visible` |

### 2-4. 맵 원본 — `rows`

`[Serializable] public class MapData { public List<string> rows = new List<string>(); }` — 글자 하나 = 칸 하나.

- 칸 (x, y)의 글자 = `rows[y][x]`, y = 0이 첫 줄. `Grid.Up`(y + 1)은 rows로 **다음 줄(아래)**이다.
- Tilemap에는 `new Vector3Int(x, -y, 0)`로 y를 뒤집어 그린다. 그러면 `Grid.Rotate`가 화면에서 반시계로 보이므로 회전 수에 −를 붙인다.
- 줄 길이가 달라도 된다. 짧은 줄 오른쪽·맵 밖은 벽(`TileAt`이 `'#'`). 글자 예: `.` 땅 1 · `*` 숲 2 · `~` 물(못 감, 시야 안 막음) · `#` 벽 · `=` 밭 1.
- **개발자 맵(보통)**: 프로젝트 DB 종류 `[Database("맵", Group = "레벨", DeveloperAuthored = true)]`에 `rows`. 이 종류만 개발자가 추가·삭제한다. `Board.MapOf` = `Game.Entry<그 종류>(id)`(읽기만). 타일맵으로 그리게 하려면 AI가 에디터 도구 '타일맵 → 그 DB 항목의 `rows`'(타일 → 글자 표, `Assets/MomoiProject/Code/Editor`)를 만든다. 규칙(서버·규칙 테스트 포함)은 씬을 읽지 않는다.
- **AI 고정 맵**: 인스턴스(DB 창에 '+ 새로 만들기'가 없다 — 반영 스크립트로). 판 데이터에는 ID만(`[DataRef(typeof(MapData))] public string map;`), 읽기는 `game.Session.Instances?.Invoke(id) as MapData`.

```csharp
[DbSeed("1")]   // Assets/MomoiProject/Code/Editor/Seeds/MapSeeds.cs
static void Maps()
{
    if (EditorDatabase.Instance.FindById("forestMap") != null) return;   // 개발자가 고친 맵을 덮지 않는다
    var map = (InstanceData)EditorDatabase.Staging.Add(typeof(InstanceData), "forestMap");
    map.instanceType = typeof(MapData).FullName;
    map.value = new MapData { rows = { "#########", "#..**...#", "#..#~~..#", "#.......#", "#########" } };
}
```

- **CSV**: DB › 인스턴스 → CSV → `MapData 내보내기…`·`가져오기…`(→ 적용 전 → Ctrl+S). 한 줄 = 맵 하나, 칸 `rows[0]`·`rows[1]`…. 목록 길이는 값이 있는 마지막 번호까지. 공백은 그대로 읽는다(땅 글자로 쓰지 않는다). `=`·`+`·`-`·`@`로 시작하는 줄은 시트가 수식으로 읽는다 — 테두리를 `#`로.
- 모니터 데이터 탭: `x`·`y`, 칸 딕셔너리(키 `"3,4"`). 칸 하나는 필드 경로 `run:farm.crops[3,4].days`.

### 2-5. 예제 — SRPG 이동

```csharp
// Assets/MomoiProject/Code/Rules/Board.cs
[Serializable] public class Unit { public string id, side; public int x, y, hp = 20, move = 4; public Cell At => new Cell(x, y); }
[Serializable] public class Battle { [DataRef(typeof(MapData))] public string map; public List<Unit> units = new List<Unit>(); }

public static class Board
{
    public static MapData MapOf(GameApi game, string id) =>
        game.Session.Instances?.Invoke(id) as MapData ?? throw new InvalidOperationException($"없는 맵 '{id}'입니다.");
    public static char TileAt(MapData map, Cell c) =>      // 맵 밖은 벽
        c.y < 0 || c.y >= map.rows.Count || c.x < 0 || c.x >= map.rows[c.y].Length ? '#' : map.rows[c.y][c.x];
    public static int TerrainCost(char t) => t == '.' || t == '=' ? 1 : t == '*' ? 2 : -1;   // 실제 게임은 밸런싱 값(Game.Balance(GameIds.Balance.ForestCost))
    public static bool BlocksSight(char t) => t == '#';
    public static Dictionary<Cell, Unit> Occupants(Battle b) => b.units.Where(u => u.hp > 0).ToDictionary(u => u.At);
    public static Func<Cell, int> MoveCost(MapData map, Dictionary<Cell, Unit> occ, Unit mover) =>
        c => occ.TryGetValue(c, out var o) && o.side != mover.side ? -1 : TerrainCost(TileAt(map, c));   // 적 칸은 못 지나감
    public static Dictionary<Cell, int> MoveRange(MapData map, Battle b, Unit mover)    // 멈출 수 있는 칸
    {
        var occ = Occupants(b);
        var range = Grid.Reachable(mover.At, mover.move, MoveCost(map, occ, mover));
        foreach (var cell in occ.Keys) if (cell != mover.At) range.Remove(cell);
        return range;
    }
}

[Serializable, BlockInfo("유닛 이동")]
public class MoveUnit : GameAction
{
    public Unit unit; public int x, y;
    protected override void Run()
    {
        var battle = Game.Data().Run.battle; var map = Board.MapOf(Game, battle.map); var goal = new Cell(x, y);
        if (!Board.MoveRange(map, battle, unit).ContainsKey(goal)) throw Game.Fail("fail.cantReach", "갈 수 없는 칸입니다.");
        var path = Grid.Path(unit.At, goal, Board.MoveCost(map, Board.Occupants(battle), unit), maxCost: unit.move);
        unit.x = goal.x; unit.y = goal.y;
        Game.Events.Publish(new UnitMoved { unitId = unit.id, path = path.Select(c => Grid.Key(c)).ToList() });   // 화면이 따라 걷는다
    }
}
```

- 화면은 `Board.MoveRange`로 칠하고(남은 0 = 끝 칸), 마우스 칸까지 `Grid.Path(…, maxCost: selected.move)`로 미리 본다. 고를 수 없는 칸은 `Game.CanDo`로 미리 막는다. 제자리는 빈 길("대기").

### 2-6. 다른 조리법

- **활·시야**: 거리 검사 뒤 `Grid.Visible(user.At, target.At, c => Board.BlocksSight(Board.TileAt(map, c)))`가 거짓이면 `Game.Fail("fail.noSight", …)`. 유닛도 가리면 막힘 함수에 `|| occupants.ContainsKey(c)`. 쏠 수 있는 적은 적마다 `Game.CanDo` — 실패 이유가 툴팁.
- **밀쳐 내기**: `to = target.At + Grid.Direction(user.At, target.At)`. 2칸은 `Grid.Ray(target.At, dir, 2)`를 돌며 막히면(지형 < 0 또는 유닛) 멈춘다.
- **로그라이크**: 걸음 하나 = 행동 하나(주인공 걸음·공격 + 몬스터 차례 + 안개 → Undo 한 칸). 몬스터는 목록 차례로, 붙으면 공격 · 8칸 밖이거나 안 보이면 가만히 · 아니면 `Grid.Path(m.At, hero.At, c => c == hero.At ? 1 : taken.Contains(c) ? -1 : 지형, maxCost: 12, minCost: 1)`이 `Count > 1`이면 `path[0]`으로. `taken`은 몬스터마다 다시 만든다(앞 몬스터가 옮겼다). 안개는 `Grid.Area(hero.At, 6, Chebyshev)` 중 `Visible`인 칸을 `seen[Grid.Key(c)] = true`(딕셔너리 필드에 `[UnityEngine.SerializeField]`).
- **농장**: 심은 칸만 `Dictionary<string, Crop>`. 심기 = 밭 글자 확인 + `Game.Pay(GameIds.PlayerData.Run.Id, $"seeds[{seed}]", 1, what: seed + ".name")`. 물 = `Grid.Area(c, farm.canLevel, Chebyshev)`. 하루 끝은 키를 정렬해 돈다. 화면은 `Grid.TryParse(pair.Key, out var c)`로 그린다.

## 3. 큰 수(BigNumber)

### 3-1. 동작

- **담는 모양**: 1e300 아래는 double 그대로(`m` = 값, `e` = 0). 그 위는 가수(1 ≤ |m| < 10) × 10^`e`(`new BigNumber(1.5, 400)`). 0은 m 0, e 0.
- `double`·`int`·`long`에서 저절로 바뀐다(`run.cookies += 0.1`). 거꾸로는 `(double)x`·`ToDouble()` — 1e308을 넘으면 ±무한대. 연산자 `+ − × ÷`·부호·비교.
- **정밀도**: 1e300 아래는 double 셈(오차 안 쌓임, 정수는 2^53 ≈ 9e15까지 정확). 위는 유효 숫자 약 15자리, 더하기·빼기는 지수 차가 17자리를 넘으면 작은 쪽을 버린다(1.5e400 + 1 = 1.5e400). 쿠키에 1을 더해도 그대로인 것은 정상이다.
- 무한대·NaN을 넣으면 `ArgumentOutOfRangeException`("[MomoiProject] 큰 수: 무한·NaN은 담을 수 없습니다.") — double 계산이 먼저 넘쳤다(1e308을 넘은 `BalanceSum`, `x / 0.0`). 넘칠 값은 처음부터 `BigNumber`로(3-5 `PriceSum`).
- 0으로 나누면 `DivideByZeroException`("…0으로 나눌 수 없습니다.") — 나누기 전에 `IsZero`.
- `Pow`: 작은 수는 double 그대로(2^3 = 8), 음수의 거듭제곱은 예외, 0^0 = 1. `Floor`: 1e300 아래 내림(−1.5 → −2), 위는 그대로.
- `[Serializable]` 구조체 — 플레이어 데이터 필드·`List<BigNumber>`에 그냥 둔다(저장·Undo·Mirror가 따라온다).
- **비용·Block**: `Game.Pay("run", "cookies", 가격)`이 큰 수 그대로 낸다. 할인·두 배는 `CostIntent.multiplier`로(1e308을 넘으면 `amount`는 무한대). '플레이어 데이터에 주기'·'플레이어 데이터 검사'·'필드 검사'도 큰 수 칸을 숫자로 다룬다(값 글자 `1e400`·`1.5K`. 1e308 넘는 값은 '주기'의 '값'에 적어 그 값으로 정한다).

| 멤버 | 뜻 |
|---|---|
| `new BigNumber(double)` · `new BigNumber(double mantissa, long exponent)` | 만든다(무한대·NaN이면 예외) |
| `Zero` · `One` · `IsZero` · `int Sign` | |
| `double Log10()` | 절댓값의 상용로그. 정수 부분 = 자릿수 − 1. 0이면 음의 무한대 |
| `static Pow(value, double power)` · `Floor` · `Max` · `Min` | |
| `ToString()` · `ToString(format)` · `ToString(format, provider)` | 형식 `null` · `"sci"` · `"ko"` · `"full"`(3-2) |
| `static Parse(string)` | `"1.5e40"` · `"3.2K"` · `"12345"` |

### 3-2. 글로

| 형식 | 예 |
|---|---|
| 기본 `x.ToString()`(binding-path·문장 틀 `{cookies}`·`Game.Fail` 값) | `999` · `1.23K` · `45.6M` · `4.56Qa` … `999Dc`, 1e36부터 `1e36` |
| `"sci"`(`$"{x:sci}"`) | `1.23e45`. 지수 −2~2면 `12.5` 그대로. 반올림이 10에 닿으면 지수를 올린다 |
| `"ko"` | `1.23만` · `1.23억` · `5000만` … `극`(1e48)까지, 그 위는 지수 |
| `"full"` | `1,234,567`(1e15 아래, 소수는 0 쪽으로 버림), 그 위는 지수 |

- 짧은 단위 K · M · B · T · Qa · Qi · Sx · Sp · Oc · No · Dc. 숫자 10 아래는 소수 둘째 자리, 100 아래는 첫째 자리, 그 위는 정수. 1000 아래는 그 수 그대로.
- 반올림이 단위를 채우면 다음 단위로(999,600 → `1M`, 99,999,999 → `1억`). 음수도 같은 자릿수(−155,500 → `-156K`).
- `Parse`는 지수·짧은 단위·숫자만 읽는다. double 크기는 글자 그대로(`"1.13e2"` → 113). 빈 글은 0. 한국어 단위는 `FormatException`. 큰 수를 글로 바꿔 저장하지 않는다(`ToString`은 보이기용).
- binding-path의 숫자 칸(ProgressBar·Slider)과 '데이터 연결' `onNumber`는 float로 넣어 약 3.4e38을 넘으면 무한대다 → 비율을 화면 코드에서 `(float)(a / b).ToDouble()`로.

### 3-3. 가격 곡선의 합·개수

| 멤버 | 뜻 |
|---|---|
| `double Game.BalanceSum(id, double from, int count)` | 단계 from부터 count개(단계 1씩)의 합. "10개 사기" = `BalanceSum(가격, 가진 수, 10)` |
| `int Game.BalanceCount(id, double from, double budget)` | budget으로 단계 from부터 살 수 있는 개수(최대 10000) |
| `session.Balance.Sum(id, from, count)` · `MaxCount(id, from, budget, limit = 10000)` | 세션 쪽 이름 |

- 가격 곡선 = 곡선 붙은 밸런싱 값에서 단계 = 산 개수(`Modules/Progress-Balance.md`). 둘 다 double — 큰 수 예산은 `.ToDouble()`로. 곡선 반올림은 단계마다 먼저. 값이 0 이하(숫자 아님)인 단계 앞에서 멈춘다. 값을 바꾸지 않아 화면 코드도 부른다.

### 3-4. DB 칸

- 전용 칸 모양은 없다. `BigNumber` 필드는 DB·모니터에 숫자 칸 `m`·`e` 둘로 보이고 값 = m × 10^e(`m 1.5 · e 400`, `m 1500 · e 0` 어느 모양이든).
- 1e308 안의 원본 값 → `double` 칸(`1.5e40`). 넘는 원본 값 → `BigNumber` 칸, 또는 글자 칸 + `BigNumber.Parse`. 밸런싱 값·곡선은 double뿐 — 1e308을 넘는 가격은 기준·비율만 밸런싱 값에 두고 `BigNumber.Pow`로 계산한다(3-5).
- 기본 Block에 없는 개발 명령(×1000)만 `[BindTo]`: `c.Game.Data().Run.cookies *= 1000;`.

### 3-5. 예제 — 방치형

에디터(반영 스크립트): 밸런싱 값 `cursorPrice`(`value` 15, 곡선 '비율로(×단계마다)', `startX` 0, `rate` 1.15, `rounding` 올림) · 인스턴스 `cursor`(`BuildingData`, `cps` 0.1, `price` `cursorPrice`) · Bootstrap 판 저장 "N초마다 저장(실시간·방치형)".

```csharp
// RunState: public BigNumber cookies;  [UnityEngine.SerializeField] public Dictionary<string, int> buildings = …;  // 건물 ID → 가진 수
[Serializable] public class BuildingData { public double cps; [DataRef(typeof(BalanceData))] public string price; }

[Serializable, BlockInfo("건물 사기")]
public class BuyBuilding : GameAction
{
    [DataRef(typeof(BuildingData))] public string building;
    public int count = 1;                                  // 0 = 살 수 있는 만큼
    protected override void Run()
    {
        IdleRules.Settle(Game);                            // 쓰기 전에 먼저 정산
        var run = Game.Data().Run; var data = Bakery.BuildingOf(Game, building);
        run.buildings.TryGetValue(building, out var owned);
        var n = count > 0 ? count : Math.Max(1, Game.BalanceCount(data.price, owned, run.cookies.ToDouble()));
        BigNumber price = Game.BalanceSum(data.price, owned, n);
        Game.Pay("run", "cookies", price, what: "cookie.name", forId: building);
        run.buildings[building] = owned + n;
    }
}

// 가격이 1e308을 넘을 만큼 오르는 곡선 — 같은 식을 큰 수로
public static BigNumber PriceAt(double b, double r, int n) => b * BigNumber.Pow(r, n);
public static BigNumber PriceSum(double b, double r, int n, int k) => PriceAt(b, r, n) * (BigNumber.Pow(r, k) - 1) / (r - 1);
public static int Affordable(BigNumber budget, double b, double r, int n) =>                 // 하나 많을 수 있어 PriceSum으로 확인
    (int)Math.Floor((budget * (r - 1) / PriceAt(b, r, n) + 1).Log10() / Math.Log10(r));
```

- 초당 생산 합은 건물 키를 정렬해 더한다. 생산은 방치 정산 함수(`IdleRules.Settle`, `Modules/Actions-Time.md`)가 `run.cookies += Cps * (online + offline)`로 더한다. `Game.ScheduleAfter(1, …)`로 따로 구우면 두 번 더해진다.
- 화면 `<ui:Label binding-path="run:cookies@hud.cookies" />`.
- 클릭은 행동 하나, 아주 빠른 연타는 틱마다 묶는다(`Click { count }`). "할인 20%" = 비용 행동 직전 이벤트(조건 `forId`)의 `multiplier` 0.8.

## 4. 자리(Placement)

### 4-1. 칸 번호와 좌표

- 칸 번호 = 목록 위치(0부터). 줄 길이(`columns`) 0 = 한 줄(x = 번호, y = 0). 격자는 y = 번호 ÷ 열 수, x = 나머지.
- 좌표는 화면 기준: x 오른쪽 +, **y 아래 +**, "위" = 앞 줄. `Cell`은 2절 구조체(y 방향만 `Grid`와 반대).
- 마지막 줄은 덜 차도 된다. 목록 밖 칸은 어떤 계산에도 안 나온다. 빈 칸은 칸으로 남는다(뒤 번호가 밀리지 않는다).

```
줄 길이 6, 34칸     x=0  x=1  x=2  x=3  x=4  x=5
y=0(맨 위·앞 줄)      0    1    2    3    4    5
y=1                   6    7    8    9   10   11
…
y=4                  24   25   26   27   28   29
y=5(맨 아래 줄)      30   31   32   33
```

### 4-2. 방향 — `PlaceDirection`

| 화면 이름 | 코드 | 고르는 칸 |
|---|---|---|
| 왼쪽 · 오른쪽 · 위(앞 줄) · 아래(뒤 줄) | `Left` · `Right` · `Up` · `Down` | 같은 줄·열에서 거리만큼 떨어진 한 칸(한 줄이면 위·아래 없음) |
| 상하좌우 · 주변 8칸 | `Around4` · `Around8` | 위·오른쪽·아래·왼쪽 · 왼쪽 위부터 줄마다 왼→오 |
| 같은 줄 · 같은 열 | `SameRow` · `SameColumn` | 다른 칸 모두(왼쪽부터 · 위부터) |
| 같은 줄 맨 앞 · 맨 뒤 | `RowFirst` · `RowLast` | 왼쪽부터 · 오른쪽부터 처음 차 있는 칸 |
| 같은 열 맨 앞 · 맨 뒤 | `ColumnFirst` · `ColumnLast` | 위부터 · 아래부터 처음 차 있는 칸(열 우선 보드의 레인 맨 앞·뒤) |
| 목록 맨 처음 · 맨 끝 | `First` · `Last` | 목록 전체에서 처음 · 마지막 차 있는 칸 |
| 같은 칸(맞은편) · 나를 뺀 모두 | `Same` · `Others` | 기준과 같은 번호(다른 목록용) · 기준을 뺀 모든 칸 |

- `distance`는 왼·오·위·아래만. 2 = 두 칸 떨어진 칸 **하나**, 1보다 작으면 1.
- 방향은 줄을 넘지 않는다(줄 끝의 오른쪽 = 없음. 다음 칸이 필요하면 번호 + 1을 코드로).
- **같은 목록이면 기준 자신은 빠진다** — 기준이 그 줄 맨 앞이면 '같은 줄 맨 앞'은 아무도 고르지 않는다(맨 뒤·열 맨 앞·뒤·목록 맨 처음·끝도 같다).
- '자리로 고르기'·`Around`는 빈 칸을 뺀다. `Indices`는 빈 칸 번호도 준다.
- **맞은편**(`other`): 기준의 번호·좌표를 그대로 다른 목록에 댄다(두 목록 줄 길이가 같다). 같은 번호를 빼지 않는다('같은 줄'·'같은 열'·'나를 뺀 모두'에 바로 맞은편 칸도 든다).
- **기준 없음**(`origin` 없음): 목록 전체. 방향은 '목록 맨 처음'·'맨 끝'·'나를 뺀 모두'(= 차 있는 칸 모두)만, 나머지는 검증 오류. "누가 쓰든 핸드 맨 오른쪽"에 쓴다. 여러 목록이면 첫 목록.

### 4-3. 자리 — `PlaceSpot`

| 화면 이름 | 코드 | 참일 때 |
|---|---|---|
| 맨 위 줄 · 맨 아래 줄 | `TopRow` · `BottomRow` | y = 0 · 목록의 마지막 줄(덜 찬 줄이면 그 줄) |
| 맨 왼쪽 열 · 맨 오른쪽 열 | `LeftColumn` · `RightColumn` | x = 0 · x = 열 수 − 1(한 줄이면 마지막 칸 — 비어 있어도) |
| 가장자리 · 안쪽 | `Edge` · `Inner` | 붙은 4칸 중 하나라도 목록 밖(한 줄이면 모든 칸) · 모두 목록 안 |
| 목록 맨 처음 · 맨 끝 | `First` · `Last` | 차 있는 칸 중 첫 · 끝 |
| 같은 줄 맨 앞 · 같은 열 맨 앞 | `RowFirst` · `ColumnFirst` | 그 줄 · 그 열(위부터)의 차 있는 첫 칸 |
| 양옆이 빈 칸 | `SidesEmpty` | 왼·오른쪽이 비었거나 목록 밖 |
| 같은 줄에 혼자 · 같은 열에 혼자 | `RowAlone` · `ColumnAlone` | 같은 줄 · 열의 다른 칸이 모두 빔 |
| n번째 칸 | `Index` | 번호 = n |

- 덜 찬 줄도 센다: 34칸에서 28번(x4, y4)은 아래가 목록 밖이라 가장자리, 맨 아래 줄은 아니다(30~33번). 27번은 아래에 33번이 있어 안쪽.
- 빈 칸 = 목록 밖. 핸드 "맨 오른쪽 카드" = '목록 맨 끝'.
- 빈 칸 번호를 직접 물으면(`Is(목록, 번호, …)`) First·Last·RowFirst·ColumnFirst는 거짓, 나머지는 칸 모양만 본다.

### 4-4. 조각 찾기 · 여러 목록 · 무늬

- `Placement.IndexOf(목록, 조각)`: ① 그 객체 자신 ② 같은 id(조각·요소가 id 글자여도 — 앞에서부터) ③ −1. 기준이 목록에 없으면 고르기는 없음, 검사는 거짓. id로 찾으므로 계산용 사본으로도 원래 자리를 찾는다. 고른 요소가 id 글자면 `Game.Find`로 바꾼다(없으면 뺀다).
- **여러 목록**(경로의 `[]` — `players[].charms`·`wands[].slots`): **기준이 든 목록**을 쓴다(2P 참은 2P 줄). `other`도 `[]`면 같은 순번 목록(모자라면 마지막). 기준이 어디에도 없으면 없음·거짓.
- **무늬** = 기준 칸에서 본 상대 좌표(`(1,0)` 오른쪽, `(0,1)` 아래, `(-1,-1)` 왼쪽 위). `Placement.Rotate`는 화면 시계 90°(오른쪽 → 아래 → 왼쪽 → 위), 음수 반시계 — `Grid.Rotate`와 결과가 다르다.
- `Pattern(번호, 칸 수, 줄 길이, 무늬, 회전)`: 덮는 칸 번호. 목록 밖과 **줄 밖**(다음 줄로 넘기지 않음)은 뺀다. 번호가 목록 밖이면 빈 결과. 빈 칸도 낸다. 무늬 차례. 예(34칸, 8번, `(1,0)` `(2,0)`): 회전 0 → 9·10, 1 → 14·20, 2 → 7·6, 3 → 2.

### 4-5. 놓인 순서 · 빌려 쓰기

- **'놓인 것마다'**(`perElement`, `Modules/Custom-Features.md` 패시브 효과): 가진 쪽 = 요소 하나하나, 결과의 사용자 = 그 조각(자리 Block의 기준 '사용자'가 그 조각의 자리). 같은 목록(같은 `ownerKey`·`ownerPath`)끼리는 **등록 순서가 아니라 목록 순서**로 섞여 발동한다. 여러 목록이면 한 줄로 이어진 순서(첫 목록 전부 → 둘째). 도중에 앞 결과가 뺀 조각은 발동 안 함. 같은 조각 둘은 각자. 끄면 가진 쪽(`run`)마다 한 번 — 사용자가 `run`이라 기준 '사용자'가 목록에 없다.
- 메인 룰이 조각을 직접 차례로 발동하면(카운터) 행동이 칸 번호 순서로 돌며 `Game.TryUse`(4-7).
- **'빌려 쓰기'**(Blueprint·Brainstorm): 고른 조각의 패시브 효과를 지금 순간으로 한 번 더 낸다.
  - `matchField`로 찾는다 — 그 패시브 효과의 가진 목록에 그 조각 객체가 있어야 한다. 자기 자신은 뺀다.
  - 발동(트리거)을 원본 가진 쪽으로 다시 검사한다(순간이 안 맞으면 없음). 꺼진 원본(침묵·레벨 0 이하)은 못 빌린다.
  - 결과의 사용자 = **원본**(원본 값을 읽고, 빌린 결과의 자리 Block도 원본 자리로 센다).
  - '필드 바꾸기'는 빌리는 중에 원본 자신의 필드를 바꾸지 않는다(다른 대상은 바꾼다). 코드로 쌓을 때는 `TriggerContext.IsBorrowed`로 거른다.
  - 고리(서로 빌리기)는 끊는다(이미 빌리는 중인 같은 패시브·원본은 다시 안 빌림).
  - `holderField`는 빌리는 쪽 기준. 빌린 결과 안에서 또 빌리면 처음 빌린 조각 기준.

### 4-6. DB Block · 코드

| Block(코드 형식) | 칸 |
|---|---|
| 대상 **자리로 고르기**(`PlaceTarget`) | `origin`(`PlaceOrigin.User` 사용자 · `Previous` 앞의 대상 · `EventField` 이벤트의 개체 · `None` 없음) · `eventField` · `list`(`PlayerDataListRef { key, path }`) · `columns` · `direction` · `distance`(기본 1) · `other` |
| 조건 **자리 검사**(`PlaceCondition`) | `who`(`User` · `EventField`만) · `eventField` · `list` · `columns` · `spot` · `index` · `not`(아닐 때 참) |
| 결과 **빌려 쓰기**(`BorrowOutcome`) | `targets`(`List<TargetSelector>` — 보통 '자리로 고르기' 하나) |

- '자리로 고르기'는 `대상에게 효과`·`빌려 쓰기`의 `targets`에. '사용자' = 액티브 효과면 쓴 개체, 상태·패시브 효과면 가진 쪽. '앞의 대상'이면 위 Block이 낸 대상마다 센다(아니면 앞 대상을 버린다). 기준이 여럿이면 모아서 한 번씩. 이어서 '조건으로 거르기'·'무작위 n개'로 줄인다.
- '자리 검사'는 트리거 조건 칸(`조건 충족`, 또는 받기·사용과 `&& AND`)이나 패시브 효과 `modifierWhen`에. `modifierWhen`이면 보정을 읽을 때마다 그 조각으로 검사해 저절로 켜지고 꺼진다. **사용자가 목록에 없으면 `not`을 켜도 거짓이다.**
- 패시브 효과 칸: `ownerKey`·`ownerPath` · `matchField` · `matchVia`(원본에서 읽기) · `perElement` · `levelField` · `trigger` · `holderField` · `outcomes` · `rules` · `pulse` · `modifiers` · `modifierTarget` · `modifierWhen` · `stacking`. 타임라인에는 "결과: …"(출처 `Passive`)로 목록 순서대로 쌓인다.

| `Placement` 멤버 | 뜻 |
|---|---|
| `CellOf(index, columns)` · `IndexOf(Cell, count, columns)` | 번호 ↔ 좌표(`CellOf(13, 6)` = (1, 2), 밖이면 −1) |
| `IndexOf(IList list, object item)` | 조각의 번호(4-4) |
| `Rotate(offset, turns)` · `Pattern(index, count, columns, offsets, turns = 0)` | 4-4 |
| `Indices(index, count, columns, direction, distance = 1, IList list = null, bool includeSelf = false)` | 방향의 번호(빈 칸도). '맨 앞·끝'은 `list`로 차 있는 칸을 본다(비우면 모두 찬 것으로). 맞은편이면 그 목록 길이·목록 + `includeSelf` 참. `index` −1이면 First·Last·Others만 |
| `Around<T>(list, item, columns, direction, distance = 1, target = null)` | 기준 방향의 **차 있는** 요소(같은 목록이면 자기는 빠짐, `target` = 맞은편) |
| `Is(list, index, columns, spot, n = 0)` · `Is<T>(list, item, columns, spot, n = 0)` | 그 자리인가(밖·없으면 거짓) |
| `Game.BorrowPassive(passiveId, lender)` | 코드로 빌려 쓰기. 트리거·`holderField` 불일치 · 원본 꺼짐 · 이미 빌리는 중 · 지금 순간 없음(트리거 결과·`[BindTo]` 밖)이면 거짓 |
| `session.Passives.Borrow(id, lender, moment)` · `MatchingFor(element)` | 순간을 직접 줌 · 그 조각을 가진 패시브 효과들(가진 목록에 **객체 자신**이 있어야) |

### 4-7. 상황별

```csharp
[Serializable] public class Joker { public string id; [DataRef(typeof(IPassiveData))] public string joker; public int mult; }
[Serializable] public class BagPiece { public string id, item; public int turns, level; }        // turns = 돌린 횟수, level = 최종 레벨
// RunState: List<Joker> jokers(한 줄, 당김) · List<BoardUnit> board/enemies = new(new BoardUnit[6])(레인 2 × 3, 열 우선) · List<BagPiece> bag = new(new BagPiece[34])
```

**조커 칸**: 패시브 효과마다 `ownerKey` `run`, `ownerPath` `jokers`, `matchField` `joker`, `perElement` 켬, `trigger` 이벤트 받기 → `손 점수`. +4(`run` › `mult` 주기) · ×2('필드 바꾸기' 곱하기) 순이면 (1 + 4) × 2 = 10, 반대면 6. 오른쪽 키우기 = '자리로 고르기'(사용자, `run` › `jokers`, 0, 오른쪽) → '필드 바꾸기'.

```csharp
[BindTo(GameIds.Passive.Dagger)]                // 오른쪽 조커를 없앤다
static void Dagger(TriggerContext c)
{
    var run = c.Game.Data().Run;
    var right = Placement.Around(run.jokers, (Joker)c.User, 0, PlaceDirection.Right).FirstOrDefault();
    if (right != null) run.jokers.Remove(right);
}

[BindTo(GameIds.Passive.Bus)]                   // 쌓이는 조커 — Blueprint가 빌려도 한 번만 쌓인다
static void Bus(TriggerContext c)
{
    var me = (Joker)c.User;                     // 빌려 쓰는 중이면 원본
    if (!c.IsBorrowed) me.mult += 1;
    c.Game.Data().Run.mult += me.mult;
}
```

**Blueprint·Brainstorm**: 결과 '빌려 쓰기' → '자리로 고르기'(오른쪽 · 목록 맨 처음). `trigger`에는 빌려 올 조커들이 발동하는 순간을 **모두** `|| OR`로 넣는다(없으면 Blueprint가 발동하지 않는다). +4 · Blueprint · +4 = 13. Brainstorm이 맨 처음 칸이면 자기를 빼 아무것도 안 빌린다.

**와일드프로스트(열 우선 보드)**: 편마다 레인 2 × 3칸, 차례는 적 먼저, 앞 칸 위→아래 → 가운데 → 뒤. 이 차례로 담는다(줄 길이 = 레인 수 2). '줄'(y) = 앞뒤 깊이, '열'(x) = 레인 — **원작의 '같은 줄'(레인)은 여기의 '같은 열'**.

```
 적 enemies   뒤 가운데 앞            앞 가운데 뒤   board
 위 레인     [4]  [2]  [0] ← 맞은편 → [0]  [2]  [4]   x = 0
 아래 레인   [5]  [3]  [1]            [1]  [3]  [5]   x = 1
```

```csharp
protected override void Run()                                     // 턴 끝 행동
{
    var run = Game.Data().Run;
    foreach (var side in new[] { run.enemies, run.board })        // 적 먼저
        for (int i = 0; i < side.Count; i++)                      // 칸 번호 순서. ToList()로 복사하지 않는다
        {
            var unit = side[i];                                   // 그 순간의 칸(앞에서 쓰러졌으면 null)
            if (unit == null || --unit.counter > 0) continue;
            unit.counter = unit.maxCounter;
            Game.TryUse(unit.ability, unit);                      // 못 쓰면 거짓 — 턴 전체가 취소되지 않는다
        }
}
// 쓰러지면 side[side.IndexOf(unit)] = null;
```

- 공격 = '자리로 고르기'(사용자, `run` › `board`, 2, 같은 열 맨 앞, `other` `run` › `enemies`). 빈 칸은 건너뛰고 레인이 비면 아무도 안 맞는다(비면 다른 레인 = 프로젝트 대상 Block에서 `Around(…) ?? theirs.FirstOrDefault(u => u != null)`). 맨 뒤 = `같은 열 맨 뒤`, 레인 전체 = `같은 열`.
- "같은 레인에 혼자면 공격 +3" = `modifiers` + `modifierWhen` '자리 검사'(같은 열에 혼자).
- 원본에 고정된 특성은 `matchField` `unit` + `matchVia` `traits`로 원본에서 읽는다(조각의 `traits`는 판에서 붙는 것).

**가방**: `ownerPath` `bag`, `matchField` `item`, `perElement`. "맨 아래 줄일 때만" = `trigger` `&& AND`(이벤트 받기 + 조건 충족 '자리 검사'(`run` › `bag`, 6, 맨 아래 줄)). "핸드 맨 오른쪽 카드를 낼 때" = '자리 검사'(이벤트의 개체 `card`, `run` › `hand`, 0, 목록 맨 끝). **세피리아식 제약**(안 맞으면 발동·보정이 **모두** 꺼짐)은 조건을 붙이지 않고 계산 함수가 레벨 0을 쓴다.

**석판(무늬·회전)**: 원본 `SlateData { List<Cell> pattern; int bonus = 1; bool edgeOnly; }`. 아티팩트 패시브 효과는 가방 자체를 가진 목록으로, `levelField` `level`. 세피리아 ★0은 **레벨 필드 = ★ + 1(꺼지면 0)**로 두어 `byLevel` 첫 칸이 ★0.

```csharp
public static void Recalculate(GameApi game)    // 배치를 바꾸는 행동(옮기기·돌리기·넣기·빼기) 끝에서 모두 부른다
{
    var bag = game.Data().Run.bag; var bonus = new int[bag.Count];
    for (int i = 0; i < bag.Count; i++)
    {
        var slate = SlateOf(game, bag[i]);
        if (slate == null || slate.edgeOnly && !Placement.Is(bag, i, Columns, PlaceSpot.Edge)) continue;
        foreach (var at in Placement.Pattern(i, bag.Count, Columns, slate.pattern, bag[i].turns)) bonus[at] += slate.bonus;
    }
    for (int i = 0; i < bag.Count; i++)
        if (bag[i] != null) bag[i].level = SlateOf(game, bag[i]) != null ? 0 : Rules.ConstraintMet(game, bag, i) ? 1 + bonus[i] : 0;
}
```

- 돌리기 = `turns = (turns + 1) % 4` 뒤 `Recalculate`. 결과가 판 데이터라 Undo·저장이 따라온다. 새 조각은 계산 전 레벨 0. "돌리면?" 미리 보기는 `Game.Preview`.
- `stacking`(받는 쪽 하나에 가진 쪽 여럿): 기본 '레벨을 더해 한 번' · '가진 쪽마다 값을 더함' · '가장 높은 레벨 하나만'.
- 콤보(같은 태그 N개)는 계산 함수가 태그 → 개수 딕셔너리를 판 데이터에 쓰고 그것을 가진 목록으로 삼는다. 여러 칸 조각은 머리 칸만 두고 나머지는 '차지됨' 표시.

**지팡이 칸**: 지팡이마다 `List<Spell> slots`(일반 + 보조). 쏘는 행동이 일반 칸을 왼쪽부터 `Game.TryPay(…, $"wands[{wand.id}].mp", …, forId: piece.spell, user: wand)`(거짓이면 그 시전에서 멈춤)하고 `주문 시전 { wandId, pieceId }`를 쏜다. 패시브 효과 `ownerPath` `wands[].slots`: 주문은 `holderField` `pieceId`(내 칸 차례만), 메아리는 '빌려 쓰기' → 오른쪽(자기 지팡이 줄만), 마나 저장소는 `perElement` 끔(가진 쪽 = 지팡이) + `maxMp` 보정(`Game.Attribute(wand, nameof(Wand.maxMp))`). 실제 메인 룰(주문 해석기)은 `Modules/Gimmicks.md`.

**놓는 보드 → 걷는 전투 마당**(오토배틀러): 전투 시작 행동이 조각마다 **전투 유닛 사본**을 `battle › fighters`에 만든다(보드는 그대로 남는다). 사본의 `pieceId`로 결과를 보드 조각에 돌려준다.

```csharp
var at = Placement.CellOf(i, columns);   // y 아래 +  →  Grid는 y 위 +라 뒤집는다. 상대 보드는 180°: x = columns-1-at.x, y = rows+gap+at.y
fighters.Add(new Fighter { id = Game.NewId("fighter"), pieceId = piece.id, unit = piece.unit, x = at.x, y = rows - 1 - at.y });
```

## 5. 주의할 점

함정은 1절과 각 절의 동작 서술에 있다. 여기에는 원인이 여러 절에 흩어진 증상만 적는다.

- 맵이 위아래로 뒤집히거나 범위·석판이 반대로 돎 → y 방향이 셋이다: `Grid`는 y 위 +, `rows`는 다음 줄이 y + 1(Tilemap에 `-y`로 그리고 회전 수에 −, 2-4), `Placement`는 y 아래 +(목록 칸에는 `Placement.Rotate` — `Grid.Rotate`가 아니다, 4-4).
- '자리로 고르기'가 아무도 안 고름 → 기준이 목록에 없다(`perElement` 끈 패시브는 사용자 `run` — 기준 없음을 쓴다), `columns`가 다르다, 기준이 맨 앞이다, 고른 칸이 모두 비었다. 위·아래·같은 열이 비었음 → `columns` 0.
- Blueprint가 아무것도 안 함 → 발동에 그 순간이 없다, 오른쪽 조커의 발동이 안 맞는다, 오른쪽 조커의 패시브 효과가 그 조커를 가진 것으로 보지 않는다(`ownerKey`·`ownerPath`·`matchField`).
