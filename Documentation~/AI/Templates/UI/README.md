# UI 키트 (AI용 템플릿)

화면을 짜는 USS · UXML · 코드 틀이다(프리팹이 아니다). 프로젝트에 복사해 쓴다.

**설치 · 요소 표 · 견본 설명은 `../../Modules/UI-Design.md` 5절에 있다** — 설치 5-2 · 요소 5-3 · 견본 5-4.

키트와 견본에 든 크기 · 위치 · 모양(둥글림 · 자름) · 색은 **예시 값**이다. 지침이 아니며 프로젝트마다 바뀐다 — 화면을 짤 때 그 값을 규칙처럼 지키지 않는다. 글 단계(`kit-t-…`의 글 크기 · 굵기 · 자간)만 예외로 그대로 쓴다(`UI-Design.md` 3-3).

| 폴더 · 파일 | 무엇 |
|---|---|
| `Kit.uss` | 키트 모양. 맨 위 변수 블록(`--kit-…`)이 프로젝트 색 |
| `Code/*.cs.txt` | `KitPanel` · `KitOutline` · `KitAccent` · `KitLine` · `KitFx` · `KitIcon` · `KitGauge` — 7개를 모두 들인다 |
| `Samples/` | 보고 베끼는 견본 화면(UXML) · 견본 코드(`*Sample.cs.txt`) · 견본 전용 모양 `Samples.uss` |
| `Textures/` | 그라데이션 판용 그림(`gradient_up.png`) |
