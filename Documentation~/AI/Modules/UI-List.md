# UI — 목록 · 그림 자리

**굵은 것**이 기본값이다. 색은 `--kit-…` 역할 변수만 쓴다(이름 모음과 바꾸는 법은 `Modules/UI-Kit.md` 3절 — 색을 새로 줄 때만 읽는다). USS 속성(`--…`)은 프로젝트 USS의 클래스에 적는다(UXML의 `style`에 적지 않는다 — `Modules/UI-Design.md` 3절).

## 1. 목록 요소

아이템 · 캐릭터 · 카드처럼 늘어서는 것은 `kit-frame`. 안에 차례로: 그림 자리 `kit-frame-art` → 아래 영역 → 고름 고리 `kit-frame-ring`. 바탕은 테마와 상관없이 어둡다. 격자 사이는 8px 이상(고리가 4px 바깥으로 나온다).

| 속성 | 선택지 | 쓰는 것 |
|---|---|---|
| 크기 | 한 화면에 20개 내외 **112 × 132** · 그보다 많으면 69 × 80 | (없음) · `--small` |
| 아래 영역 | **없음** · 글 · 그라데이션 위의 글 | `kit-frame-foot`(오른쪽 맞춤 `--end`) · 그 앞에 `<MomoiProject.KitFade fade="up" class="kit-frame-shade" />` |
| 등급 띠(아이템만) | **없음** · 등급 색 | `kit-grade-1`~`5` |
| 상태 | 누름 · 고름 · 빈 칸 · 잠김 | `--button` · `--on` · `--empty` · `--off` |

## 2. 목록 코드

- `List<T>(컨테이너, Item("칸"), () => 항목들, (칸, 항목) => …)`, 클릭은 `OnCreate`에서 한 번 잇는다. 칸 번호가 필요하면 그릴 때 `element.userData`에.
- 목록 칸의 뿌리는 **TemplateContainer**다 — 절대 위치로 놓을 칸은 그 뿌리의 `position` · `left` · `top` · `width`를 정하고, 안쪽 요소는 `flex-grow: 1`로 채운다.

## 3. 그림 자리

- 그림 칸은 `background-image` + `-unity-background-scale-mode`(일러 `scale-to-fit`, 카드 · 칸 `scale-and-crop`). 그림 자리 `kit-art`(움푹 색 상자 — 크기는 화면 USS)를 두고 코드가 DB 원본의 그림 칸(`Sprite`)을 넣는다 — 비어 있으면 색 상자 그대로.
- 화면 고정 그림(로비 배경 등)은 USS가 경로를 바로 쓴다(`url("/Assets/Dev/Art/…")`). 아직 없으면 그 줄을 두지 않고 색 상자로 둔다. 받으면 AI가 정리해 잇는다(`Modules/Testing-Assets.md` 7절).
- 캐릭터가 서는 큰 자리는 DB 원본에 그림이 없어도 비지 않게 USS 기본값으로 임시 그림을 둔다.
- 아이콘 자리는 `KitIcon.Fill(칸, 그림, ID)` — 그림이 없으면 단색 샘플 아이콘. 진짜 아이콘 · 캐릭터 SD · 일러는 개발자가 준 것을 쓴다.
- **참고 그림의 반투명은 보정해 옮긴다.** 그림에서 잰 알파는 감마 값으로 섞은 것이라 Linear 색 공간(Unity 기본)에 그대로 적으면 옅어 보인다.
- 부드러운 그라데이션 그림은 알파에 ±1/255 디더를 섞어 16비트(EXR · Half)로 굽는다 — 어두운 쪽의 계단을 흩뜨린다.
