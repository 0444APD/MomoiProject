using System.Collections.Generic;
using GBible.EditorTools;
using NUnit.Framework;
using UnityEngine;

namespace GBible.Tests
{
    // 오디오 채널: 브금·목소리는 하나씩(교차 페이드), 효과음·UI는 동시에. 재생 여부는 오디오 시계로 판단하므로 오디오 장치 없이도 검사된다.
    public sealed class GameAudioTests
    {
        AudioClip _a;
        AudioClip _b;
        AudioClip _short;
        float _savedMaster;
        float _savedBgm;

        [SetUp]
        public void SetUp()
        {
            GameAudio.Shutdown();
            _a = AudioClip.Create("a", 44100 * 10, 1, 44100, false);
            _b = AudioClip.Create("b", 44100 * 10, 1, 44100, false);
            _short = AudioClip.Create("short", 44100, 1, 44100, false);
            _savedMaster = GameAudio.Volume(AudioChannel.Master);
            _savedBgm = GameAudio.Volume(AudioChannel.Bgm);
        }

        [TearDown]
        public void TearDown()
        {
            GameAudio.Shutdown();
            GameAudio.SetVolume(AudioChannel.Master, _savedMaster, save: false);
            GameAudio.SetVolume(AudioChannel.Bgm, _savedBgm, save: false);
            Object.DestroyImmediate(_a);
            Object.DestroyImmediate(_b);
            Object.DestroyImmediate(_short);
        }

        static AudioSource Source(AudioHandle handle) => handle.Source;

        [Test]
        public void 브금은_하나씩_바뀔_때_교차_페이드()
        {
            var first = GameAudio.PlayBgm(_a, 1f, fade: 0f);
            Assert.AreEqual(_a, GameAudio.CurrentBgm);
            var second = GameAudio.PlayBgm(_b, 1f, fade: 1f);
            Assert.AreEqual(_b, GameAudio.CurrentBgm);
            GameAudio.Tick(0.5f);
            var effective = GameAudio.Effective(AudioChannel.Bgm);
            Assert.AreEqual(0.5f * effective, Source(first).volume, 0.02f, "이전 곡은 줄어드는 중");
            Assert.AreEqual(0.5f * effective, Source(second).volume, 0.02f, "새 곡은 커지는 중");
            GameAudio.Tick(0.6f);
            Assert.IsFalse(first.IsPlaying, "페이드 아웃이 끝나면 멈춘다");
            Assert.IsTrue(second.IsPlaying);
            Assert.AreEqual(1, GameAudio.Playing(AudioChannel.Bgm));

            var same = GameAudio.PlayBgm(_b, 0.5f, fade: 0f);
            Assert.AreSame(Source(second), Source(same), "같은 곡이면 이어서(음량만)");
            GameAudio.StopBgm(0f);
            Assert.IsNull(GameAudio.CurrentBgm);
        }

        [Test]
        public void 효과음과_UI는_튼_만큼_동시에_끝나면_빠진다()
        {
            var one = GameAudio.PlaySfx(_short);
            var two = GameAudio.PlaySfx(_short);
            GameAudio.PlayUi(_short);
            Assert.AreEqual(2, GameAudio.Playing(AudioChannel.Sfx));
            Assert.AreEqual(1, GameAudio.Playing(AudioChannel.Ui));
            Assert.AreNotSame(Source(one), Source(two));
            GameAudio.Tick(1.1f);
            Assert.AreEqual(0, GameAudio.Playing(AudioChannel.Master), "1초짜리는 1초 뒤 끝");
            var again = GameAudio.PlaySfx(_short);
            Assert.AreSame(Source(one), Source(again), "빈 자리를 다시 쓴다");
            Assert.IsFalse(one.IsPlaying, "옛 손잡이는 다른 소리를 멈추지 못한다");
        }

        [Test]
        public void 목소리는_새_목소리가_나오면_이전을_끊는다()
        {
            var first = GameAudio.PlayVoice(_a, fade: 0f);
            var second = GameAudio.PlayVoice(_b, fade: 0f);
            Assert.IsFalse(first.IsPlaying);
            Assert.AreEqual(_b, GameAudio.CurrentVoice);
            Assert.IsTrue(GameAudio.IsVoicePlaying);
            second.Stop();
            Assert.IsFalse(GameAudio.IsVoicePlaying);
        }

        [Test]
        public void 음량은_전체와_채널을_곱한다()
        {
            GameAudio.SetVolume(AudioChannel.Master, 0.5f, save: false);
            GameAudio.SetVolume(AudioChannel.Bgm, 0.4f, save: false);
            var bgm = GameAudio.PlayBgm(_a, 0.5f, fade: 0f);
            Assert.AreEqual(0.1f, Source(bgm).volume, 1e-4, "0.5 × 0.4 × 0.5");
            GameAudio.SetMuted(AudioChannel.Master, true);
            Assert.AreEqual(0f, Source(bgm).volume, 1e-4);
            GameAudio.SetMuted(AudioChannel.Master, false);
        }

        [Test]
        public void 지금_나는_소리를_들어오고_빠지는_것까지_알려_준다()
        {
            var sounds = new List<AudioNow>();
            GameAudio.Sounding(sounds);
            Assert.AreEqual(0, sounds.Count, "아무것도 틀지 않았다");
            GameAudio.PlayBgm(_a, 0.5f, fade: 0f);
            GameAudio.PlayBgm(_b, 1f, fade: 1f);
            GameAudio.PlaySfx(_short);
            GameAudio.Tick(0.25f);
            GameAudio.Sounding(sounds);
            var (first, second, third) = (sounds.Find(s => s.Clip == _a), sounds.Find(s => s.Clip == _b), sounds.Find(s => s.Clip == _short));
            Assert.AreEqual((3, -1, 1, 0), (sounds.Count, first.Fading, second.Fading, third.Fading), "빠지는 중 · 들어오는 중 · 그대로");
            Assert.AreEqual(0.75f, first.Level, 0.02f);
            Assert.AreEqual(0.25f, second.Level, 0.02f);
            Assert.AreEqual((0.5f, true, AudioChannel.Bgm), (first.Base, first.Loop, first.Channel));
            Assert.AreEqual((AudioChannel.Sfx, false, 1f), (third.Channel, third.Loop, third.Length));
            Assert.AreEqual(0.25f, third.Time, 0.02f);
            Assert.IsFalse(first.Same(second));
            GameAudio.Tick(1f);
            GameAudio.Sounding(sounds);
            Assert.AreEqual(new[] { "b" }, sounds.ConvertAll(s => s.Clip.name).ToArray(), "다 빠진 것과 끝난 것은 없다");
        }

        [Test]
        public void 소리의_기록은_들어온_때와_빠진_때를_남긴다()
        {
            var tape = new HubTape();
            var sounds = new List<AudioNow>();
            var now = 0.0;
            void Pass(float seconds)
            {
                for (var t = 0f; t < seconds - 0.001f; t += 0.05f) { GameAudio.Tick(0.05f); now += 0.05; GameAudio.Sounding(sounds); tape.Hear(now, sounds); }
            }
            Pass(0.1f);
            Assert.AreEqual((false, "조용함"), (tape.Any, tape.Brief()));
            GameAudio.PlayBgm(_a, 1f, fade: 0f);
            Pass(1f);
            GameAudio.PlayBgm(_b, 1f, fade: 0.5f);
            GameAudio.PlaySfx(_short);
            GameAudio.PlaySfx(_short, 0.5f);
            Pass(0.25f);
            Assert.AreEqual("a · b · 그 밖에 2개", tape.Brief());
            var (first, second) = (tape.Notes.Find(n => n.Name == "a"), tape.Notes.Find(n => n.Name == "b"));
            Assert.AreEqual((0, 1), (first.Row, second.Row), "겹치는 둘은 위아래로 놓인다");
            StringAssert.StartsWith("빠지는 중", HubTape.State(first, now));
            StringAssert.StartsWith("들어오는 중", HubTape.State(second, now));
            Assert.AreEqual(new[] { 0, 1 }, tape.Notes.FindAll(n => n.Name == "short").ConvertAll(n => n.Row).ToArray());
            Pass(1f);
            Assert.AreEqual((false, true), (first.On, second.On));
            Assert.AreEqual(1.6, first.To, 0.11, "다 빠진 때");
            Assert.AreEqual(0, first.Levels[first.Levels.Count - 1].level, 0.15f);
            Assert.Less(tape.Notes.Find(n => n.Name == "short").Levels.Count, 3, "크기가 그대로면 점을 더하지 않는다");
            Assert.AreEqual("b", tape.Brief());
            Pass((float)HubTape.Span + 1);
            Assert.AreEqual(new[] { "b" }, tape.Notes.ConvertAll(n => n.Name).ToArray(), "오래된 것은 잊는다");
            StringAssert.StartsWith("되풀이", HubTape.State(second, now));
            Assert.IsFalse(tape.Moving, "그대로 나는 소리 하나뿐이면 다시 그리지 않는다");
        }
    }
}
