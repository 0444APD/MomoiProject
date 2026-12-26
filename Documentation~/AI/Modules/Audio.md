# 오디오

모든 게임에 쓰는 코어 기능이다. 게임이 시작되면 오디오 오브젝트(`[오디오]`)가 저절로 만들어져 씬이 바뀌어도 계속 돈다. 프리팹을 둘 필요가 없다.
게임 코드는 어디서든 `GameAudio.PlayBgm(clip)`처럼 부른다(네임스페이스 `GBible`, 어셈블리 `GBible.Unity`). 배경 음악 · 효과음 · 목소리 · 음량 설정을 만들 때 읽는다.

말: **채널**(`AudioChannel` — 전체 `Master` · 브금 `Bgm` · 목소리 `Voice` · 효과음 `Sfx` · UI `Ui`. 음량을 채널마다 따로) · **직렬 채널**(한 번에 하나 — 새 소리가 나오면 이전 소리가 페이드 아웃, 새 소리가 페이드 인) · **병렬 채널**(튼 만큼 동시에 — 끝난 자리는 다시 쓰고, 최대 수를 넘으면 가장 오래된 소리를 멈춘다) · **손잡이**(`AudioHandle` — 재생 중인 소리 하나).

## 1. 핵심 규칙

- [필수] **규칙에서 부르지 않는다**: `GameAudio`는 화면 쪽 기능이다. 행동 · Block · `[BindTo]` 안에서 부르지 않고 Client 코드에서 부른다. 행동 결과의 효과음(맞음 · 획득)은 행동이 끝난 뒤의 연출(`SubscribeAfterAction` → `GameView.Present` · `Play`) 안에서 튼다 — 그러면 실패한 행동 · 미리보기에서는 소리가 나지 않고, 피해 숫자와 같은 차례에 난다(`Modules/View-Scenes.md` 3절).
- **클립 자리**: 소리는 개발자가 주고, AI가 `Assets/Dev/Audio`에 정리해 DB 칸에 잇는다(`Modules/Testing-Assets.md` 7절 — 그림과 같다). 코드는 DB 칸의 클립을 읽는다. 칸이 비어 있으면 그 소리만 나지 않으므로 무음 파일을 만들지 않는다.
- [필수] **`handle.Source`의 `clip` · `loop` · `pitch`를 바꾸지 않는다**: 자리가 끝나는 시점은 재생을 시작할 때 클립 길이 · 피치로 정해진다. 바꾸면 소리가 끊기거나 자리가 다른 소리에 넘어간다. 3D 거리 같은 공간 설정만 만진다.
- 음량 설정(DB › 설정)을 둔 채널은 설정(`GameSettings.Set`)으로만 바꾼다 — `SetVolume`으로 바꾸면 다음 실행 때 설정 값으로 돌아간다(3-2).

## 2. 채널과 설정

| 채널 | 방식 | 기본 페이드 |
|---|---|---|
| 전체 | 모든 채널에 곱해지는 음량 | — |
| 브금 | 직렬. 같은 곡을 다시 틀면 이어서 음량만 맞춘다(`restart`면 처음부터). 반복 재생이 기본 | 1초 |
| 목소리 | 직렬. 새 목소리가 나오면 이전 목소리가 짧게 사라진다 | 0.15초 |
| 효과음 | 병렬(기본 최대 32). 위치가 있는 3D 효과음도 된다 | — |
| UI | 병렬, 음량만 따로 | — |

- 페이드와 재생은 `Time.unscaledDeltaTime`으로 흐른다(5절). 재생 여부는 자체 시계로 판단한다(오디오 장치 없는 테스트에서도 같게).
- **오디오 설정**(선택): `Assets/MomoiProject/Data/Resources/MomoiProject/GameAudioSettings.asset`(`GameAudioSettings` 에셋 — 반영 스크립트로 만든다). 없으면 기본값으로 동작한다.

| 칸 | 뜻 | 기본 |
|---|---|---|
| master · bgm · voice · sfx · ui | 채널별 기본 음량(플레이어가 바꾼 값이 저장돼 있으면 그것) | 1 · 0.8 · 1 · 1 · 1 |
| bgmFade · voiceFade | 직렬 채널이 바뀔 때 페이드(초) | 1 · 0.15 |
| maxParallel | 병렬 채널의 최대 동시 소리 수 | 32 |
| bgmGroup · voiceGroup · sfxGroup · uiGroup | 채널별 믹서 그룹(이펙트 · 덕킹) | 없음 |
| saveVolumes | 플레이어가 바꾼 채널 음량을 기기에 저장(PlayerPrefs) | 켬 |

- **지금 나는 소리 보기**: 통합 모니터 › 지금 › `소리`(게임을 켠 뒤 소리가 한 번이라도 나면 나온다). 채널마다 소리 하나가 막대 하나로 지난 12초를 흐른다 — 높이가 크기라, 페이드로 들어오고 빠지는 모양과 겹치는 때가 그대로 보인다. 옆에는 이름과 `들어오는 중` · `빠지는 중` · 남은 시간이 있고, 이름을 누르면 그 파일이 표시된다. 채널 음량과 `음소거` · `소리 모두 멈추기`도 여기 있다. 코드로는 `GameAudio.Sounding(목록)`이 지금 나는 소리(`AudioNow` — 채널 · 클립 · 크기 · 들어오는지 빠지는지 · 시간)를 준다.
- 소리를 틀어 보려면 그 소리가 나는 일을 통합 모니터의 명령으로 시킨다. 클립만 따로 듣는 창은 없다.

## 3. 쓰는 법

```csharp
using GBible;

// 브금 — PlayBgm(AudioClip clip, float volume = 1f, float fade = -1f, bool loop = true, bool restart = false). fade가 음수면 설정값
GameAudio.PlayBgm(clip);                                   // 기본 페이드, 반복
GameAudio.PlayBgm(clip, volume: 0.7f, fade: 2f);           // 2초 교차 페이드
GameAudio.PlayBgm(clip, loop: false, restart: true);       // 한 번만, 같은 곡이어도 처음부터
GameAudio.StopBgm();                                       // 기본 페이드로 / StopBgm(0f) 바로

// 목소리
GameAudio.PlayVoice(voiceClip);                            // 이전 목소리는 voiceFade 동안 사라진다
bool speaking = GameAudio.IsVoicePlaying;
GameAudio.StopVoice();

// 효과음 · UI
GameAudio.PlaySfx(hitClip, volume: 0.8f, pitch: 1.1f);
GameAudio.PlaySfxAt(explosionClip, transform.position);    // 3D
GameAudio.PlayUi(clickClip);
GameAudio.Play(clip, AudioChannel.Voice);                  // 채널을 값으로(Bgm · Voice · Ui · 그 밖은 Sfx)

// 멈추기
GameAudio.Stop(AudioChannel.Sfx);                          // 채널의 소리 모두
GameAudio.Stop(AudioChannel.Bgm, 1f);                      // 페이드 1초
GameAudio.StopAll();                                       // = Stop(AudioChannel.Master)
```

### 3-1. 손잡이

재생 함수는 `AudioHandle`을 돌려준다(클립이 `null`이면 아무것도 하지 않고 `null` — `?.`로 받는다). 멤버: `Channel` · `Clip` · `IsPlaying`(같은 자리가 다른 소리에 다시 쓰이면 `false`) · `Source`(`AudioSource` — 공간 설정만) · `Stop(fade)`.

```csharp
public sealed class ChargeSound : MonoBehaviour          // 긴 효과음을 중간에 멈추기
{
    [SerializeField] AudioClip chargeClip;
    AudioHandle _charge;

    public void BeginCharge() => _charge = GameAudio.PlaySfx(chargeClip);
    public void Release() => _charge?.Stop(0.2f);         // 이미 끝났으면 아무 일도 없다
}
```

### 3-2. 음량 · 음소거

- **플레이어가 바꾸는 음량은 음량을 바꾸는 코드 없이 DB › 설정**: 종류 `숫자(슬라이더)`(0~1), 적용 대상 `브금 음량`(또는 전체 · 목소리 · 효과음 · UI 음량)인 칸을 둔다. 슬라이더는 프로젝트의 설정 화면이 그린다(`Modules/UI-Screens.md` 8절). 값을 바꾸면 라이브러리가 `GameAudio.SetVolume(채널, 값, save: false)`로 바로 적용하고, 값은 PlayerPrefs가 아니라 설정 파일(`settings.json`)에 남는다(`Modules/Save-Settings.md`). 게임이 켜질 때 설정 값으로 맞춰지고 저장된 PlayerPrefs 음량은 쓰이지 않는다.
- 설정 칸이 없는 채널을 직접 만든 슬라이더로 바꿀 때만 아래를 쓴다.

```csharp
GameAudio.SetVolume(AudioChannel.Master, 0.8f);           // 0~1, 저장(saveVolumes가 켜져 있으면)
GameAudio.SetVolume(AudioChannel.Bgm, 0.5f, save: false); // 저장하지 않고
float bgm = GameAudio.Volume(AudioChannel.Bgm);
GameAudio.SetMuted(AudioChannel.Voice, true);
bool muted = GameAudio.IsMuted(AudioChannel.Voice);
float real = GameAudio.Effective(AudioChannel.Sfx);      // 전체 × 채널(음소거면 0)
```

- `GameAudio.VolumeChanged`(`Action<AudioChannel>`) — 음량 · 음소거가 바뀌면 쏜다. 직접 만든 설정 화면이 받아 슬라이더를 맞춘다.
- **음소거는 저장되지 않는다**: `SetMuted`는 기기에 남지 않는다. 남기려면 DB › 설정에 켜기/끄기 칸(적용 대상 없음)을 두고 `GameSettings.Changed`에서 `SetMuted`를 부른다.

### 3-3. 상태 읽기 · 테스트

`GameAudio.CurrentBgm` · `CurrentVoice`(`AudioClip`) · `Playing(채널)`(지금 나는 소리 수, `Master`면 전체) · `Settings`(설정 에셋, 없으면 `null`). `GameAudio.Tick(초)`는 시간을 직접 흘린다(오디오 오브젝트가 매 프레임 부른다 — 테스트는 직접). `GameAudio.Shutdown()`은 오디오 오브젝트를 없앤다.

## 4. 상황별

- **한 쓰임에 소리 여럿**(발소리 넷 · 맞는 소리 셋): DB 칸을 `List<AudioClip>`으로 두고, 낼 때 화면 코드가 하나를 고른다. 바로 앞의 것은 피한다. 소리는 규칙이 아니므로 `Game.Random`이 아니라 `UnityEngine.Random`을 쓴다.

```csharp
static readonly Dictionary<List<AudioClip>, int> _last = new Dictionary<List<AudioClip>, int>();
static void PlayOne(List<AudioClip> clips)
{
    if (clips == null || clips.Count == 0) return;
    var last = _last.TryGetValue(clips, out var l) ? l : -1;
    var next = clips.Count == 1 ? 0 : (last + UnityEngine.Random.Range(1, clips.Count) + clips.Count) % clips.Count;   // last를 뺀 나머지에서
    _last[clips] = next;
    GameAudio.PlaySfx(clips[next]);
}
```

- **다이얼로그**(`Modules/Dialogue.md` 5-2): '배경 음악' 연출 → 브금 채널(소리를 비우면 멈춤, 연출의 시간 = 페이드). '효과음' 연출 → 효과음 채널. 대사의 '목소리' → 목소리 채널 — 목소리 없는 대사에서 이전 목소리가 멈추고, 자동 진행은 목소리가 끝날 때까지 기다린다. 미리보기(씬 모니터)는 소리를 내지 않는다.

## 5. 주의할 점

- **게임 시간과 무관**: 일시정지(`GameTime.Pause`) · 배속 · 다이얼로그 · 메뉴로 게임이 멈춰도 소리는 계속 난다. 멈추려면 `Stop` · 음소거.
- **끝없이 도는 효과음은 없다**: 효과음 · UI 채널은 반복 재생을 지원하지 않는다(반복 인자가 없고, 자리는 클립 길이가 지나면 끝난 것으로 본다). 브금 채널(`PlayBgm`, 기본 반복)을 쓰거나 그 오브젝트에 직접 `AudioSource`를 둔다.
