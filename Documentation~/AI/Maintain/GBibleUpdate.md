# GBible 업데이트 — 버전 확인 · 수정 요청 · 대화로 고치기 · 배포 · 메뉴얼 고치기

GBible은 모든 프로젝트가 함께 쓰는 라이브러리라 프로젝트 도중에도 바뀐다. 세션을 시작하면 2절, GBible에 고칠 것이 생기면 3~5절, 메뉴얼을 고치라는 지시는 6절.

- 고치는 쪽은 바꿀 내용을 **업데이트 기록** `Packages/com.momoi.gbible/CHANGELOG.md`에 먼저 적고 → 고치고 → 버전을 붙여 GitHub `master`에 올린다(5절). 받는 프로젝트의 AI는 세션마다 받고 버전을 비교한다(2절).
- 고치는 곳은 둘이다: 라이브러리 세션(GBible 저장소 자체 — `Maintain/LibraryDev.md`. 2절 · 3절을 건너뛴다), 또는 깃 관계자가 게임 프로젝트 세션에서 대화로 업데이트를 말한 때 그 세션(4절).

## 1. 설치 방식

- GBible은 게임 프로젝트의 `Packages/com.momoi.gbible`에 서브모듈(게임 저장소가 git이 아니면 `git clone https://github.com/0444APD/MomoiProject.git Packages/com.momoi.gbible`)로 들인 내장 패키지여야 한다(README '설치'). 내장 패키지라야 AI가 CLAUDE.md를 따라 `Packages/com.momoi.gbible/Documentation~`를 읽는다.
- Package Manager의 git URL로 들어와 있으면(`Packages/manifest.json`에 `"com.momoi.gbible": "https://…"`, 파일은 `Library/PackageCache/com.momoi.gbible@…`) 받기 · 고치기를 할 수 없다(2절의 0).
- 바꾸는 순서: 게임 저장소 폴더에서 `git submodule add https://github.com/0444APD/MomoiProject.git Packages/com.momoi.gbible` → `Packages/manifest.json`의 `"com.momoi.gbible"` 줄을 지운다 → Unity가 새로 읽은 뒤 `Packages/packages-lock.json`의 그 항목이 `"source": "embedded"`인지, CLAUDE.md의 문서 경로가 `Packages/com.momoi.gbible/…`인지 확인한다.

## 2. 세션 시작 확인

[필수] 세션을 시작하면 결정 기록(`Docs/Decisions.md` — `Start/Flow.md` 5절)을 읽은 다음, 세션 일을 시작하기 전에:

0. **설치 확인**: GBible이 git URL 설치(1절)면 받기를 하지 않고 '이슈'에 한 줄 남긴 뒤, 서브모듈로 바꾸기를 질문으로 올린다(내려받기 · 게임 저장소 커밋이 들어가므로 승인받아 바꾼다 — 순서는 1절). 버전 비교는 `Packages/packages-lock.json`의 그 해시와 `git ls-remote https://github.com/0444APD/MomoiProject.git master`로 최신인지만 본다.
1. **받기**: `Packages/com.momoi.gbible`에서 `git fetch` → 원격 `master`가 앞서 있으면 `git pull --ff-only`. 서브모듈이면 게임 저장소에서 `git submodule update --remote Packages/com.momoi.gbible`(커밋은 개발자가 커밋을 맡길 때). 결정 기록 'GBible' 절의 받기가 **고정**이면 받지 않고 새 버전이 있다고만 알린다. 받기가 막히면(그 폴더에 고친 것이 있음 · 빨리 감기가 안 됨 · 네트워크) 받지 않고 '이슈'에 한 줄 남긴 뒤 지금 버전으로 일한다.
2. **비교**: 결정 기록 'GBible' 절의 **적용한 버전**과 `Packages/com.momoi.gbible/package.json`의 `version`을 비교한다. 'GBible' 절이 없으면 0.1.0으로 본다. 새 프로젝트(시작 설정 직후 — 적용한 버전 칸이 비어 있음)는 지금 버전을 적고 3으로.
3. **같으면** 바로 세션 일을 이어 간다.
4. **다르면** 업데이트 기록에서 적용한 버전보다 새 항목을 오래된 것부터 읽는다:
   - **알아 둘 것**: 적힌 문서 · 절을 다시 읽는다(이 세션에서 이미 읽은 문서여도).
   - **프로젝트에서 할 일**: 이 프로젝트에 적용한다(다시 만들 것 · 고칠 코드 · 반영 스크립트 버전). 개발자가 정할 것(기획 · 저장 모양에 닿는 것, 항목에 "개발자에게 묻는다")은 적용하지 않고 질문으로 올린다.
   - 컴파일 · 규칙 테스트로 확인한다(Unity가 열려 있으면 `RunTests.request` — 받은 GBible도 이때 새로 읽힌다). Unity가 닫혀 있으면 받기 · 숙지까지만 하고, 컴파일이 필요한 할 일은 Unity를 연 뒤에(열어 달라고 한다).
   - 결정 기록 'GBible' 절의 적용한 버전을 새 버전으로 고친다. 답의 '알릴 것'에 GBible a → b와 한 일 · 개발자가 할 일을 알린다.

- '이슈' · '알릴 것'은 답의 양식의 제목이다(`Start/Flow.md` 7절). 'GBible' 절의 모양은 `Templates/Decisions.md`(적용한 버전 · 받기 — 따라감 / 고정).

## 3. GBible 수정 요청 — `Docs/GBibleRequests.md`

프로젝트를 하다 GBible에 없는 범용 기능 · 고칠 것을 찾았거나, 개발자가 GBible 문서(모듈 문서 · 바로잡은 이름 표 · UI 디자인 …)를 고치라고 했는데 깃 관계자의 업데이트(4절)가 아닐 때(푸시 권한이 없음 · 개발자가 "요청으로 남겨"라고 함). [필수] 게임 프로젝트 세션에서는 `Packages/com.momoi.gbible`을 코드도 문서도 혼자 고치지 않는다(고친 것이 남으면 2절의 받기가 막히고, 다른 프로젝트에는 가지 않는다).

1. 기능이면 프로젝트 코드로 우회할 수 있을 때 우회한다. 문서 지시면 이 프로젝트에는 바로 따르고 결정 기록에 적는다(그 규칙이 GBible에 들어올 때까지 결정 기록이 이 프로젝트의 규칙이다).
2. `Docs/GBibleRequests.md`에 한 줄 더한다: 날짜 · 종류(기능 · 고침 · 문서) · 무엇이 필요한가(문서면 어느 문서 · 절에 무엇을) · 왜 · 우회한 곳(나중에 걷어 낼 곳).
3. 답의 '알릴 것'에 알린다. 깃 관계자가 그 요청으로 업데이트를 말하면 4절대로 이 세션에서 고쳐 배포하고, 아니면 라이브러리 세션에 그 파일을 넘긴다.
4. 이 프로젝트는 다음 세션의 2절로 받는다. 받은 뒤 요청 줄에 '반영됨 v버전'을 적고, 우회 코드는 업데이트 기록의 '프로젝트에서 할 일'대로 걷어 낸다(결정 기록에 적어 둔 문서 규칙은 GBible 문서로 옮겨졌다고 한 줄 남긴다).

- 화면 쪽 도구(입력 · 카메라 · 이동)는 GBible에 요청하지 않고 프로젝트에 만든다(`Modules/Core.md`의 화면 쪽 도구). UI · 시각 효과는 모양을 뺀 기법만 틀로 넣을지 개발자에게 묻고, 넣기로 하면 위 순서로 요청한다(`Modules/UI-Design.md` 2-1).

## 4. 깃 관계자의 GBible 업데이트 — 대화로 고치고 서브모듈에서 커밋 · 푸시

이 절은 모두 [필수]다. 깃 관계자가 GBible에 업데이트할 것을 말하면, 대화로 전부 고친 뒤 서브모듈에서 커밋 · 푸시한다.

1. **누가**: GBible 저장소(`https://github.com/0444APD/MomoiProject`)에 푸시할 수 있는 개발자(깃 관계자)가 게임 프로젝트 세션에서 GBible 업데이트(기능 · 고침 · 문서 · 규칙)를 말할 때. 확인: `gh api repos/0444APD/MomoiProject --jq .permissions.push`가 참(gh가 없으면 고친 뒤 푸시가 되는지로). 권한이 없으면 3절(수정 요청 파일)로 남긴다. 그 말이 곧 커밋 · 푸시의 승인이다(따로 다시 묻지 않는다).
2. **준비**: GBible이 서브모듈 내장 패키지(`Packages/com.momoi.gbible`)인지 본다 — git URL 설치면 2절의 0을 먼저(승인받아 바꾼다). 서브모듈에서 `git fetch` → 작업 브랜치 `rebuild`를 원격 `master`에 맞춘다(없으면 `git switch -c rebuild origin/master`, 있으면 빨리 감기). 그 폴더에 이번 일과 상관없는 고친 것이 있으면 멈추고 묻는다.
3. **그동안은 라이브러리 세션이다**: 게임 프로젝트의 일을 멈추고(결정 기록 '지금 단계'는 그대로), `Maintain/LibraryDev.md`와 이 문서 6절(문서를 고칠 때)을 따른다.
4. **고치는 순서**: 5절 그대로 — '다음 배포'에 먼저 적기 → 고치기 → 확인(이 게임 프로젝트의 Unity로 컴파일 — `RunTests.request`에 `all`이면 GBible 테스트까지, 응답 끝의 컴파일 검사) → 버전(`0.가.나`) · 날짜 · `package.json`.
5. **커밋 · 푸시**: 대화로 정한 수정을 **전부 마친 뒤** 한 번에 한다(중간에 올리면 다른 프로젝트가 반쯤 고친 것을 받는다). 서브모듈 안에서 커밋한다. **작성자는 업데이트를 하는 깃 사용자의 이름** — 그 PC의 git `user.name` · `user.email` 그대로(예: hatobato. 메시지는 `Maintain/LibraryDev.md` 2절). 그다음 `git push origin rebuild:master`(빨리 감기만 — 거절되면 받아서 맞춘 뒤 다시) → 태그 `git tag v버전` · `git push origin v버전`.
6. **게임 프로젝트로 돌아오기**: 결정 기록 'GBible' 절의 적용한 버전을 새 버전으로 고친다. 게임 저장소에는 서브모듈 포인터가 바뀐 것으로 남는다 — 게임 저장소 커밋은 개발자가 맡길 때.
7. **보고**: 바뀐 것 · 새 버전 · 커밋 해시와 원격 `master`가 그 해시인지 · 다른 프로젝트가 받을 때 할 일(업데이트 기록의 '프로젝트에서 할 일').

## 5. 업데이트 기록 쓰는 법 · 배포(고치는 쪽)

라이브러리 세션이든 4절이든 순서는 같다.

1. **먼저 적는다**: 고치기 전에 업데이트 기록 맨 위 '다음 배포'에 무엇을 왜 바꾸는지 적는다(게임 프로젝트의 수정 요청이면 그 요청 줄을 옮긴다).
2. **고친다**: 코드 · 문서 · 테스트. 실험실(UITemplateLab) 또는 그 게임 프로젝트의 Unity로 확인한다.
3. **배포한다**: '다음 배포'를 실제로 한 것과 맞추고 버전 · 날짜를 붙인다 → `package.json`의 `version`을 같은 값으로 → 커밋(작성자 = 그 PC의 git `user.name`) → `git push origin rebuild:master` → 태그 `v버전`을 붙여 올린다(`git tag v0.2.0` · `git push origin v0.2.0`). 라이브러리 세션의 푸시는 개발자가 요청할 때만이다(`Maintain/LibraryDev.md` 2절). 4절은 업데이트를 말한 것이 요청이다.

- 버전은 `0.가.나`. **가**를 올리는 것: 프로젝트에서 할 일이 생기는 변경(규칙 · API 이름 · 템플릿 · 데이터 모양 · CLAUDE.md 칸). **나**를 올리는 것: 프로젝트에서 할 일이 없는 고침 · 문서 보충.
- 항목마다 세 칸을 쓴다. 없는 칸은 "없음".
  - **바뀐 것**: 한 줄씩.
  - **알아 둘 것**: 바뀐 규칙과 다시 읽을 문서 · 절(받는 AI가 그 절을 다시 읽는다).
  - **프로젝트에서 할 일**: AI가 읽고 그대로 할 수 있게 — 무엇을 · 어디서 · 어떻게 확인. 개발자가 정할 것(기획 · 저장 모양)은 "개발자에게 묻는다"로.
- 지난 항목은 고치지 않는다(빠진 것은 다음 항목에 '보충'으로 적는다).

## 6. 메뉴얼을 고치라는 지시를 받으면 — 어디에 넣나

개발자가 "메뉴얼을 업데이트해라 / 이 부분 · 이 지시를 추가해라"라고 하면 알맞은 곳(여러 곳일 수 있다)을 골라 고쳐, 지금 프로젝트와 앞으로의 모든 프로젝트가 따르게 한다.

- **라이브러리 세션**: 바로 고치고 업데이트 기록 '다음 배포'에도 적는다.
- **게임 프로젝트 세션**: 지시한 개발자가 깃 관계자면 서브모듈에서 고치고 커밋 · 푸시까지 한다(4절). 아니면 지금 프로젝트는 결정 기록으로 바로 따르고, 고칠 곳은 요청 파일에 적는다(3절).

### 6-1. 지시 → 새 파일

모두 `Documentation~/AI/` 아래다. 어느 일이 어느 문서인지는 `Index.md`의 표를 따르고, 함께 고칠 곳은 아래다.

| 지시의 내용 | 고칠 곳 |
|---|---|
| 결정 기록 · 질문 규칙 · 답의 양식 | `Start/Flow.md` 5~7절 (+ 스킬 틀 `Templates/think-momoi.SKILL.md`) |
| 명세서 칸 → GBible · 비었을 때의 추천 · 시스템 목록 양식 | `Start/SpecGuide.md` + 빈 양식 `Templates/PlanningSpec.md` |
| 모든 코드 작업의 공통 규칙 · "하고 싶은 일 → 쓸 것" 지도 · 정해진 숫자 · 자주 틀리는 것 | `Modules/Core.md` (+ CLAUDE 틀 `Templates/CLAUDE.block.md`에 요약 줄이 있으면 그것도) |
| GBible 기능 하나의 쓰는 법 · API · 함정 | 그 기능의 `Modules/<기능>.md`. 새 기능이면 `Modules/Core.md`의 지도에도 한 줄 |
| 화면 디자인 · 레이아웃 · 씬 구성 | `Modules/UI-Design.md` (+ UI 키트 `Templates/UI/`) |
| 화면 시스템의 기술(DB › 화면 · 열기·닫기 · 층 · 값 잇기) | `Modules/UI-Screens.md` |
| 선택 요소(상태 효과 · 패시브 효과 · 액티브 효과)의 DB 종류 틀 | `Templates/Elements/` |
| 프로젝트로 복사되는 틀(CLAUDE.md 칸 · 스킬 · 결정 기록 · 어렵게 푼 문제 · 명세서) | `Templates/` |
| 지바이블 개발 상태 · 앞으로의 안건 · 미해결 | 패키지 루트 `HANDOVER.md` |
| 사람(개발자)이 읽을 운영 안내 | `Documentation~/Guide/` |
| 다른 프로젝트가 받아서 해야 할 일이 생기는 변경(규칙 · API · 템플릿 · CLAUDE.md 칸) | 위의 곳 + 업데이트 기록 '다음 배포'(5절). 게임 프로젝트 세션에서 고쳤어도 같다 |

### 6-2. 고칠 때 지킬 것

- 한 규칙은 한 곳에만 쓴다. 다른 문서에서는 `Modules/Data.md 3절`처럼 `AI/` 아래 경로 + 절 번호로 가리킨다. 절에는 번호를 붙인다.
- 규칙의 세기(`Modules/Core.md` 머리)대로 적는다 — `[필수]`는 예외 없는 것만, 고르는 여지가 있는 것은 표시 없이 권장("기본은 …")으로, 조립 예는 `예:`로. 명세서 양식의 `[필수]` · `[선택]`은 칸 표시라 다른 뜻이다.
- 문체: 평서문 "~한다". 용어는 `Modules/Naming.md` 그대로. 날짜 · 출처 꼬리표 · 바뀐 이력은 쓰지 않는다(이력은 git과 업데이트 기록이 가진다). 예제 코드는 기능마다 대표 1~2개.
- 틀(`Templates/CLAUDE.block.md` · `Templates/think-momoi.SKILL.md`)을 고쳤으면 지금 프로젝트의 `CLAUDE.md` 칸과 `.claude/skills/think-momoi/SKILL.md` 사본도 같은 줄로 맞춘다. 틀 경로를 바꿨으면 프로젝트에 맞추는 코드(`Editor/Data/ClaudeFiles.cs`)도 본다.
- 새 문서를 만들면 `Index.md`에 한 줄 더한다.
