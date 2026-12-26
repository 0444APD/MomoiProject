# 텍스트와 현지화

플레이어에게 보이는 모든 글은 텍스트 키로 찾고 문장 틀에 값을 채워 만든다. 어디서든 `Texts.Get(키, 값…)` 한 줄이면 현재 언어의 최종 글이 나온다. 한국어 조사와 언어별 복수형은 틀의 문법이 처리하므로 게임 코드는 언어마다 분기하지 않는다.

말: **텍스트 키**(문장 하나의 이름 — `ui.start`, DB 항목 이름은 `<ID>.name`) · **문장 틀**(키에 든 글 — ICU MessageFormat의 주요 부분 + 한국어 조사 + 용어) · **원문 언어**(작가가 쓰는 언어, 기본 `ko` — 모든 언어의 마지막 대체 언어) · **텍스트 표**(한 언어의 키 → 틀, `TextTable` 에셋) · **시트**(모든 언어 표를 한 장으로 주고받는 CSV) · **용어**(틀 속 `[[id]]`).

구성: `Runtime/Core`의 `TextFormat`(틀 해석) · `TextCatalog`(언어별 표 · 현재 언어 · 대체 순서) · `Texts`(입구) · `KoreanParticles` · `PluralRules` · `Csv` · `TextSheet`는 Unity 없이 돈다(서버 · 테스트). `Runtime/Unity/Localization`의 `LocalizationSettings` · `TextTable` · `GameLanguage` · `LocalizedText`가 Unity 쪽이다.

## 1. 핵심 규칙

- 플레이어에게 보일 글은 코드 · UXML에 적지 않고 텍스트 키로 쓴다. DB 항목 이름은 `<ID>.name`이다(값에 ID를 넣으면 그 이름으로 바뀐다).
- [필수] AI가 원문 키 · 출시 언어를 더할 때는 DB 반영 스크립트에서 **없는 키 · 없는 언어만** 더한다. 이미 있는 것은 덮지 않는다(개발자가 고친 글 · 대체 언어 · 이름 — 2절).
- 값 이름은 원문과 번역이 같아야 한다(`{item}`을 번역에서 `{아이템}`으로 바꾸지 않는다).
- 플레이어가 언어를 고르는 곳은 DB › 설정의 적용 대상 `언어` 칸이다(프로젝트의 설정 화면이 그린다). `GameLanguage.Set`을 직접 부르지 않는다(4절).
- 원문은 에디터(원문 표 · 다이얼로그 그래프)가 기준이다. 시트로 원문을 고칠 때만 가져오기에서 '모든 언어'를 고른다.

## 2. 설정과 텍스트 표

- 설정은 시작 설정이 만든다: `Assets/MomoiProject/Data/Resources/MomoiProject/LocalizationSettings.asset`과 원문 표 `Assets/MomoiProject/Data/Texts/Texts_ko.asset`(코드 `TextSheetTools.EnsureSettings()`). 설정 이름 · 위치(`Resources/MomoiProject/LocalizationSettings`)를 바꾸면 런타임이 못 찾아 원문 언어만으로 돈다.
- 설정 칸: **termStyles**(용어 모양, 3-3) · **sourceLanguage**(기본 `ko`) · **languages** — 언어마다 **code**(BCP-47: `ko` · `en` · `ja` · `zh-Hans` · `zh-Hant` · `pt-BR` …) · **nativeName**(언어 선택에 보일 그 언어의 이름: 한국어 · English · 日本語) · **fallbacks**(이 언어에 없는 문장을 찾을 언어들, 쉼표로. 비우면 원문 언어로) · **table**.
- 언어를 더하고 표를 비워 두면 시트 내보내기 · 가져오기 때 `Texts_<code>.asset`이 저절로 만들어져 연결된다. 표(`TextTable`)는 **language**와 **entries**(key · text). 먼저 만들어 두려면 반영 스크립트에서 `ScriptableObject.CreateInstance<TextTable>()` · `AssetDatabase.CreateAsset`.
- 표는 그 언어를 처음 쓸 때 읽는다.
- DB 이름 키 채우기(AI가 반영 스크립트에서 `TextSheetTools.FillCodexNames(TextSheetTools.EnsureSettings())`): DB 항목마다 `<ID>.name` 키를 원문 표에 더한다(값은 ID). 그다음 원문 표에서 실제 이름으로 고친다.
- 텍스트 표 · 다국어 설정은 DB 항목이 아니라 '적용 전'을 거치지 않고 바로 저장된다.

```csharp
[DbSeed("1")]
static void HudTexts()      // 원문 키 더하기 — 없는 키만
{
    var table = TextSheetTools.EnsureTable(TextSheetTools.EnsureSettings().sourceLanguage);
    var have = table.ToDictionary();
    var add = new Dictionary<string, string>();
    foreach (var (key, text) in new[] { ("hud.gold", "골드 {value}"), ("fail.bagFull", "인벤토리에 자리가 없습니다.") })
        if (!have.ContainsKey(key)) add[key] = text;
    if (add.Count == 0) return;
    table.SetAll(add, removeOthers: false);   // 새 키는 뒤에, 다른 키는 그대로
    EditorUtility.SetDirty(table);
    AssetDatabase.SaveAssetIfDirty(table);
}

[DbSeed("1")]
static void Languages()     // 출시 언어 더하기 — 없는 언어만
{
    var settings = TextSheetTools.EnsureSettings();
    var changed = false;
    foreach (var (code, name) in new[] { ("en", "English"), ("ja", "日本語") })
    {
        if (settings.Find(code) != null) continue;
        settings.languages.Add(new LocalizationSettings.Language { code = code, nativeName = name, table = TextSheetTools.EnsureTable(code) });
        changed = true;
    }
    if (!changed) return;
    EditorUtility.SetDirty(settings);
    AssetDatabase.SaveAssetIfDirty(settings);
}
```

- enum 값을 화면에 보이면 `<enum 형식 이름>.<값>` 키도 이 스크립트로 더한다(`Modules/UI-Screens.md` 4절).

## 3. 글 가져오기와 문장 틀

### 3-1. `Texts`

```csharp
Texts.Get("ui.start");                                                     // "시작하기"
Texts.Get("reward.gain", ("item", "dragonArmor"), ("count", 3));           // 튜플 — 가장 가볍다
// 틀 "{item:을} {count}개 얻었습니다." + dragonArmor.name = "용의 비늘 갑옷" → "용의 비늘 갑옷을 3개 얻었습니다."
Texts.Get("popup.damage", hit);                                            // [Serializable] · [GameEvent] 객체를 값 묶음으로(생성 코드 — 리플렉션 없음)
Texts.Get("log.gain", ("what", new TextKey("ui.gold")), ("count", 50));    // TextKey: 그 키의 현재 언어 글이 들어간다
Texts.NameOf("potion");                                                    // <id>.name, 없으면 ID 그대로
```

| 멤버 | 뜻 |
|---|---|
| `Get(키)` · `Get(키, (이름, 값), …)` · `Get(키, 객체)` · `Get(키, IReadOnlyDictionary<string, object>)` | 글. 값이 `object`가 아닌 딕셔너리(`Dictionary<string, int>`)도 읽는다. 익명 객체(`new { … }`)는 게임이 도는 동안 쓰지 않는다(`Modules/Core-Rules.md` 1절) |
| `NameOf(id)` · `Has(키)` | DB ID의 이름 · 키가 대체 순서 어디에든 있나 |
| `Language` | 현재 언어 코드. Unity 게임에서는 `GameLanguage.Set`(4절) |

- 키가 어디에도 없으면 `[키]`. 개발 빌드에서는 경고 "[다국어] 'en'에 텍스트 'shop.title'가 없습니다."
- 틀에 쓴 값이 빠지면 그 자리가 `{name}` 그대로 보인다.
- **플레이어용 실패**: 행동 안에서 `throw Game.Fail("fail.frozen", "얼어 있어 {turns}턴 동안 움직일 수 없습니다.", ("turns", 2))` — 행동이 취소되고, 예외의 `Message`가 읽을 때마다 그 키의 지금 언어 글이다(표에 있으면 그 틀, 없으면 기본 문장 — 번역 전에도 한국어 기본 문장이 보인다). 라이브러리 실패(`FailureKeys`, `momoi.fail.*` — 예: `momoi.fail.notEnough` = `{what:이} 모자랍니다 ({have}/{need}).`)도 표에 넣으면 번역된다. `Game.Pay`의 `what`에는 늘 텍스트 키(`gold.name`)를 넘긴다(비우면 "판 › battle.energy"처럼 데이터 경로가 보인다). 자세히는 `Modules/Progress-Balance.md`.

### 3-2. 문장 틀 문법

| 틀 | 값 | 결과(ko) |
|---|---|---|
| `{name}님 환영합니다` | `name = "아린"` | 아린님 환영합니다 |
| `골드 {gold}` | `1234567.5` | 골드 1,234,567.5 |
| `{item} 획득` | `"dragonArmor"` | 용의 비늘 갑옷 획득 |
| `{hero.hp}` | 객체 `hero` | 점으로 객체 안의 필드 |
| `{n, number}` | 1234.5678 | 1,234.568 |
| `{n, number, integer}` | 2.6 | 3(반올림, .5는 0에서 먼 쪽) |
| `{p, number, percent}` | 0.5 | 50% |
| `{n, number, 0.0}` | 3.14159 | 3.1(.NET 서식 문자열) |
| `{d, date}` · `{d, date, long}` | `DateTime` | 짧은 날짜 · 긴 날짜(`long` · `full`) |
| `{t, time}` · `{t, time, long}` | `DateTime` | 짧은 시각 · 긴 시각(`long` · `medium`) |

- 숫자는 **문장을 찾은 언어**의 천 단위 표기(ko · en `1,234,567.5`, de `1.234.567,5`), 소수 셋째 자리까지. 0으로 반올림되는 음수는 `-0`이 아니라 `0`.
- 값이 **ID 형식의 글자**이고 그 언어에 `<값>.name`이 있으면 이름으로 바뀐다. 이름 텍스트에도 같은 값들이 넘어가 이름이 `{count, plural, …}`로 단수 · 복수를 가를 수 있다.
- 참거짓은 `true`/`false`, 날짜는 짧은 날짜.

**복수형** `{n, plural, =0 {메시지 없음} one {# message} other {# messages}}`
- `#`은 그 숫자(천 단위 표기). 큰 수(`BigNumber`)면 규칙은 그 값으로 고르고 `#`은 `{n}`과 같은 큰 수 모양(`1.5K`).
- `=숫자`가 먼저, 그다음 언어별 규칙(zero · one · two · few · many · other). 한국어 · 일본어 · 중국어 등은 늘 `other`. 영어는 정수 1만 `one`. `pt` · `pt-BR`은 0 · 1(정수 부분), `pt-PT`는 정수 1만 `one`. 러시아어 one/few/many, 아랍어 zero/one/two/few/many/other.
- `offset:1`이면 `#`과 규칙 판단에 숫자 − 1(`=숫자`는 원래 숫자로 맞춘다).
- `selectordinal`: 영어 `one`(1st · 21st) · `two`(2nd) · `few`(3rd) · `other`(4th · 11th …), 프랑스어 `one`(1er) · `other`, 그 밖(한국어 등)은 `other`.

**선택** `{gender, select, male {his} female {her} other {their}}` — 값을 글자로 바꿔 같은 이름의 경우, 없으면 `other`. plural · select 모두 **`other`가 반드시 있어야 한다**(없으면 문법 오류).

**한국어 조사** `{name:을}` — 받침에 맞는 조사가 붙는다. 쌍의 어느 쪽을 써도 된다(`{x:을}` = `{x:를}`).
- 쌍: 을/를 · 이/가 · 은/는 · 과/와 · 으로/로(ㄹ 받침은 로) · 으로서/로서 · 으로써/로써 · 아/야 · 이여/여 · 이시여/시여 · 이에요/예요 · 이었다/였다 · 이라/라 · 이라고/라고 · 이라는/라는 · 이라면/라면 · 이나/나 · 이랑/랑 · 이며/며 · 이다/다 · 이고/고 · 이란/란 · 이든/든 · 이야/야 · 이면/면 · 이지만/지만.
- 받침은 **읽는 소리**로: 한글은 마지막 글자. 숫자는 끝자리 소리(`3` 삼 → 을, `2` 이 → 를, `1` 일 → (ㄹ) 로), 0으로 끝나면 단위(`10` 십 → 을, `1000` 천 → 을). 영문 약어(모두 대문자 또는 한 글자)는 알파벳 이름(`HTML` 엘 → 이, `PC` 씨 → 를 — L · M · N · R만 받침). 영문 단어는 끝소리가 분명할 때만(…ng · m · n · l → 받침, 모음 · s · x · z · f · v · r · w · y → 없음) — 애매하면 `을(를)`처럼 둘 다 적는다. 태그(`<b>검</b>`)와 끝의 따옴표 · 괄호 · 문장부호는 판단에서 빠진다.
- 서식과 함께: `{n, number, integer:을}`.
- 틀리는 단어는 고정한다(대소문자 무시, `true` = 받침 있음): `KoreanParticles.Overrides["HP"] = false;`. 코드에서 바로: `KoreanParticles.Pick("고블린", "가")` → `"이"`, `KoreanParticles.Attach("포션", "을")` → `"포션을"`.

**용어** `[[id]]`
- `[[burn:이]] 번졌다.` → 화상이 번졌다. 이름은 `<id>.name`(없으면 ID).
- 값 넘기기 `[[potion, count]]`(같은 이름의 값을 이름 텍스트에) · `[[potion, count=2]]`. 글자 바꾸기 `:cap`(첫 글자 대문자) · `:upper` · `:lower`, 조사와 함께 `[[burn:cap:이]]`.
- 조사는 꾸밈(태그) **밖**, 글자 바로 뒤에 붙는다: `<link="term:burn">…</link>이`.

**글자 그대로 · 태그**: `It''s` → It's · `'{literal}'` → {literal} · `\[[x]]` → [[x]] · `<color=red>{n}</color>` 같은 태그는 해석하지 않고 통과한다(번역에도 같은 태그가 있어야 한다).

- 틀 문법 오류(짝 없는 `}`, `other` 없음, 닫히지 않은 `[[`)가 있으면 틀 글자가 그대로 보인다. 번역 검사(6절)가 찾는다.
- 틀 안에서 다른 키를 부르는 깊이는 8단계까지(넘으면 틀 글자 그대로).

### 3-3. 용어 모양 — `termStyles`

다국어 설정의 **termStyles**에 용어마다 **id**(키워드 ID 등) · **style**(TextMeshPro 스타일 시트의 스타일 이름) · **icon**(TextMeshPro 스프라이트 애셋의 스프라이트 이름)을 적는다. 하나라도 있으면 `<link="term:burn"><sprite name="burnIcon"><style="Term">화상</style></link>`으로 꾸며진다. 툴팁은 `TMP_TextUtilities.FindIntersectingLink`로 링크 ID를 찾고 `GameLanguage.TermOfLink("term:burn")` → `"burn"`.

## 4. 현재 언어 — `GameLanguage`

- 켤 때 언어를 정한다: 저장된 언어 → 기기 언어 → 원문 언어. 저장된 언어가 지원 목록에서 빠졌으면 기기 언어, 그것도 없으면 원문 언어.
- 대체 순서: 현재 언어 → 설정의 대체 언어들(그 대체의 대체까지) → 기본 언어(`pt-BR` → `pt`) → 원문 언어. 복수 규칙과 숫자 표기는 **실제로 문장을 찾은 언어**를 따른다.
- 플레이어가 고르는 `언어` 설정(1절)은 선택지가 지원 언어로 저절로 채워지고, 값은 설정 파일에 남고, 켤 때 설정에 저장된 언어가 이긴다(`Modules/Save-Settings.md`). 직접 그리는 메뉴라면 `Available`의 `nativeName`을 보이고 고른 `code`를 넘긴다.

| 멤버 | 뜻 |
|---|---|
| `Set(코드)` · `Set(코드, remember: false)` | 바꾸고 PlayerPrefs에 저장(지원 언어 중 가장 가까운 것 — `en-US` → `en`) · 저장하지 않고 |
| `HasSavedChoice` | `Set(remember: true)`로 남긴 언어가 있나(없으면 기기 · Steam 언어를 따라도 된다 — `Modules/Steam.md`) |
| `Current` · `Available` · `Settings` | 지금 코드 · 지원 언어 `(code, nativeName)` 목록 · 읽은 설정 에셋(없으면 `null`) |
| `Changed` | 언어가 바뀌었거나 표를 다시 읽었을 때. 플레이어 데이터를 함께 보이는 화면은 이것 대신 `GameView.Redraw` |
| `Reload()` | 설정 · 표를 다시 읽는다(시트를 가져오면 저절로) |
| `SystemCode(SystemLanguage)` | 기기 언어 → BCP-47(`Korean` → `ko`, `ChineseTraditional` → `zh-Hant`, 모르면 `null`) |
| `TermOfLink(link)` | 용어 링크 → 용어 ID |

## 5. 화면에 넣기

- **UI Toolkit 화면**: UXML `binding-path="@텍스트키"`(번역 글) · `"run:gold@hud.gold"`(값 + 틀 — 값은 `{value}`로 들어간다). 값 둘 이상(체력/최대)은 코드에서 `Texts.Get`(`Modules/UI-Screens.md` 4절).
- **데이터 · 언어를 함께 따르는 직접 그리는 글**: `GameView.Redraw(draw, 키…)`(`Modules/View-Scenes.md` 4-1). 값 없이 언어만 따르는 글에는 `Redraw`를 쓰지 않는다(키 없이 걸면 아무 값이 바뀔 때도 다시 그린다).
- **씬 오브젝트의 글자**(TextMeshPro 등 `text` 속성이 있는 것): 컴포넌트 **다국어 텍스트**(`LocalizedText`, AI가 프리팹 · 씬을 만드는 코드에서 붙인다). UI Toolkit 화면에는 쓰지 않는다. 언어가 바뀔 때마다 다시 넣고 편집 모드에서도 동작한다.

| 칸 · 멤버 | 뜻 |
|---|---|
| `key` · `Key` | 텍스트 키(코드로 바꾸면 바로 다시 넣는다). 비면 아무것도 안 한다 |
| `args`(name · value) | 값 목록. 숫자로 읽히면 숫자(복수형 · 천 단위), 아니면 글자(DB ID면 이름) |
| `target` | 글을 넣을 컴포넌트. 비우면 같은 오브젝트에서 `text` 속성이 있는 것. 못 찾으면 넣지 않는다(`onText`는 불린다) |
| `onText` | 글이 바뀔 때마다 부르는 이벤트 |
| `SetArg(이름, 값)` · `Text` · `Refresh()` | 값을 바꾸고 다시 넣기(인스펙터 값보다 우선) · 마지막 글 · 다시 만들기 |

- `GameView` · 화면을 쓰지 않는 코드라면 `GameLanguage.Changed`를 직접 받는다.

## 6. 시트(CSV)와 번역 검사

개발자가 말하면 AI가 `Modules/Testing-Assets.md` 2-7의 길로 한다. 파일은 개발자가 말한 자리에 두고, 말하지 않았으면 프로젝트 폴더의 `Docs/`에 둔다.

**내보내기** — `시트 내보내기 <경로>`(이름 `texts.csv`, UTF-8 BOM 포함).

```
#gbible-text,1
key,dialogue,speaker,ko,en,note
ui.start,,,시작하기,Start,
line.3f9a0c1b2d,shopIntro,상인,어서 오세요!,,반가운 말투
```

- 첫 줄 `#gbible-text,1`은 형식 · 버전 표시. 머리줄 위에서 첫 칸이 `#`인 줄, 머리줄 아래에서 `key` 칸이 `#`으로 시작하는 줄은 설명이라 건너뛴다.
- 머리줄: `key`, 문맥 열(다이얼로그를 켰으면 `dialogue`(장면) · `speaker`), 언어 열(원문 언어가 첫 언어 열), `note`. 행은 원문 표 순서, 그 뒤에 모듈이 더하는 행(다이얼로그: 장면마다 흐름 순서대로 대사 · 다른 화자 이름 · 선택의 물음 · 고를 것, 대사의 '메모'가 `note`).

**가져오기** — `시트 가져오기 <경로>`는 번역 언어만(원문 열은 건너뜀), `시트 원문까지 가져오기 <경로>`는 원문 열도 덮어쓴다. 원문까지는 개발자가 시트에서 원문을 고쳤다고 했을 때만 쓴다. 결과에 "가져옴: en 120개, ja 98개"와 경고가 적힌다.
- 파일은 UTF-8이어야 한다. 아니면(엑셀 기본 CSV = CP949) 아무것도 바꾸지 않고 멈춘다(Excel은 'CSV UTF-8'로 저장).
- 열은 머리줄 **이름**으로 찾는다(대소문자 · 앞뒤 공백 무시). 열 순서를 바꾸거나 메모 열을 더해도 된다. 앞으로 옮긴 열의 칸이 `#`으로 시작해도 그 줄을 읽는다.
- **빈 칸은 기존 값을 지우지 않는다**(번역 없음).
- 문맥 열은 읽기 전용이라 무시한다. 다이얼로그 대사의 원문은 그래프가 기준이라 원문까지 가져와도 원문 표에 넣지 않는다. 원문 표에 이미 있는 이름(`<ID>.name`)은 원문 열로 덮어쓴다(원문 표에 없어 ID를 넣어 내보낸 이름 줄은 넣지 않는다).
- 같은 키가 두 번 나오면 뒤의 값을 쓰고 경고한다. 시트 형식 버전이 도구보다 높으면 경고.

**번역 검사** — `번역 검사`. 결과가 "문제 없음"이거나 목록이다: 원문 문법 오류 · 언어별 번역 없음 수 · 원문에 없는 키 · 원문과 다른 값 · 용어 · 태그.
- 복수형 · 선택의 경우마다 되풀이한 태그는 한 벌로 센다(태그마다 가장 많이 쓴 경우의 개수).
- 용어에 넘기는 값(`[[potion, count]]`의 `count`)도 코드가 넘기는 값이다. 원문이 용어에만 쓴 값을 번역이 `{count}`로 보여도 되고, 번역의 용어가 원문에 없는 값을 쓰면 "원문에 없는 값"이다.

**코드로**(에디터 밖 — 서버 · 도구):

| 멤버 | 뜻 |
|---|---|
| `TextSheet.Export(언어들, 표들)` | CSV 글(표들 = 언어 → 키 → 틀) |
| `TextSheet.Import(csv, 가져올 언어들)` | `ImportResult` — `Tables`(언어 → 키 → 문장) · `Warnings` · `Version` |
| `TextSheet.Check(원문, 번역)` | 문제 문장 목록(비면 통과). 예: `Check("{item:을} {count}개", "{count} items")` → "원문의 값 {item}이(가) 없습니다." |
| `Csv.Read(text)` · `Csv.Write(rows)` | RFC 4180(따옴표 안 쉼표 · 줄바꿈, BOM, `\r\n` · `\n`). 따옴표 칸은 칸 맨 앞(공백 뒤)의 `"`로만 시작한다 — 칸 가운데의 `"`(`5" blade`)는 글자다 |

## 7. 테스트 · 도구 — `TextCatalog`

`Texts`가 쓰는 카탈로그. 테스트 · 도구는 따로 만들어 쓴다.

```csharp
var texts = new TextCatalog { SourceLanguage = "ko", Language = "ko" };
texts.SetTable("ko", new Dictionary<string, string> { ["enemy.appear"] = "{enemy:이} 나타났다!", ["goblin.name"] = "고블린" });
string line = texts.Get("enemy.appear", ("enemy", "goblin"));   // "고블린이 나타났다!"
```

| 멤버 | 뜻 |
|---|---|
| `SetTable(언어, 표)` · `Merge(언어, 표)` · `Set(언어, 키, 틀)` | 통째 바꾸기 · 더하기 · 한 줄(아직 읽지 않은 언어면 `Loader`의 표를 먼저 읽고 더한다) |
| `Fallbacks["zh-Hant"] = new[] { "zh-Hans" }` · `Chain(언어)` | 언어별 대체 순서 · 찾는 순서(예: `pt-BR` → `en` → `pt` → `ko`) |
| `Loader` · `DecorateTerm` | 없는 언어 표를 처음 찾을 때 부르는 함수 · 용어 꾸밈 `(id, 이름) → 글` |
| `Missing` · `LanguageChanged` | 키를 못 찾았을 때 · 언어가 바뀌었을 때 |
| `Pseudo` | 가짜 번역: 영문 글자를 악센트 글자로 바꾸고 `[…~~]`로 감싸 길이를 30% 늘린다(`Texts.Catalog.Pseudo = true` — "Start" → "[Šţåŕţ~~]"). 번역 안 된 글과 길이 넘침을 찾는다 |
| `FormatTemplate(틀, 값)` | 표에 없는 틀을 바로 채운다(미리보기) |

- `Texts.Catalog`는 앱 전체에 하나다(언어는 세션이 아니라 앱 단위). 테스트에서 바꿨으면 되돌린다. 플레이를 시작할 때 `GameLanguage`가 새 카탈로그로 바꾼다.

## 8. 주의할 점

- 화면에 `[키]` · `{name}` · 틀 글자가 그대로 보임 → 차례로 없는 키 · 넘기지 않은 값 · 틀 문법 오류다(3-1 · 3-2).
- 번역한 언어에서 숫자 표기 · 복수가 이상함 → 그 문장이 대체 언어에서 찾아졌다(표기는 찾은 언어를 따른다).
