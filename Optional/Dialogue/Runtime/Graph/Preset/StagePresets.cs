// 연출 프리셋의 부품: 속도(길이 단) · 대상을 한 모양으로 다루기 · 딤 · 되풀이 모션.
//   프리셋 노드(등장 · 퇴장 · 모션)는 PresetNodes.cs. 여기 있는 것은 그 노드들이 무대의 모습(StageState)에 적고 읽는 도구다.
//   거리의 단위는 화면 높이 비율이다(0.012 = 화면 높이의 1.2%). 가로로 옮길 때는 화면 비율(PresetUnits.Aspect)로 나눠 가로 비율로 바꾼다.
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace GBible.Dialogue
{
    // 속도 = 주 트윈의 길이 단. '직접'은 길이 칸의 값.
    public enum PresetFeel
    {
        [InspectorName("빠르게")] Short,
        [InspectorName("보통")] Normal,
        [InspectorName("느리게")] Slow,
        [InspectorName("직접")] Custom,
    }

    public static class PresetFeels
    {
        // 길이 단: 0.05 · 0.2 · 0.35초.
        public const float Short = 0.05f;
        public const float Normal = 0.2f;
        public const float Slow = 0.35f;

        // 주 트윈의 길이.
        public static float Seconds(PresetFeel feel, float custom)
        {
            switch (feel)
            {
                case PresetFeel.Short: return Short;
                case PresetFeel.Normal: return Normal;
                case PresetFeel.Slow: return Slow;
                default: return Mathf.Max(0f, custom);
            }
        }

        // 팝은 0.05초로는 튐이 보이지 않아 한 단씩 길다: 짧게 0.2 · 보통 0.35 · 느리게 0.5.
        public static float Pop(PresetFeel feel, float custom)
        {
            switch (feel)
            {
                case PresetFeel.Short: return Normal;
                case PresetFeel.Normal: return Slow;
                case PresetFeel.Slow: return 0.5f;
                default: return Mathf.Max(0f, custom);
            }
        }

        // 주 트윈 뒤 · 곁에 붙는 가라앉음(들썩 · 급브레이크)의 길이: 0.2초, 느리게면 0.35초, 직접이면 그 값.
        public static float Settle(PresetFeel feel, float custom)
        {
            switch (feel)
            {
                case PresetFeel.Slow: return Slow;
                case PresetFeel.Custom: return Mathf.Max(0f, custom);
                default: return Normal;
            }
        }
    }

    public enum StageSide
    {
        [InspectorName("위")] Up,
        [InspectorName("아래")] Down,
        [InspectorName("왼쪽")] Left,
        [InspectorName("오른쪽")] Right,
    }

    // 프리셋이 쓰는 정해진 값(참고작의 연출을 재어 뽑은 값).
    public static class PresetUnits
    {
        // 가로 거리(화면 높이 비율)를 가로 비율로 바꿀 때의 화면 비율.
        public const float Aspect = 16f / 9f;
        // 잰 px은 1280×720 화면 기준이다 — 화면 높이 비율 = px ÷ 720.
        // 들썩: 1.07배에서 1배로, 15px 위에서 제자리로.
        public const float BumpScale = 1.07f;
        public const float BumpRise = 15f / 720f;
        // 방식 이동으로 들어올 때 떨어져 있는 거리.
        public const float MoveIn = 0.08f;
        // 급브레이크: 들어오는 쪽으로 17px 물러난 데서 시작해 제자리를 37px 지나쳤다 돌아온다(54px 가서 37px 되돌아옴). 길이 비 0.07 : 0.08.
        public const float ReboundFrom = 17f / 720f;
        public const float ReboundPast = 37f / 720f;
        public const float ReboundFirst = 0.07f / 0.15f;
        // 부착: 1.5배에서 1배로.
        public const float FromLarge = 1.5f;
        // 팝: 0 → 1.1배 → 1배. 길이 비 0.17 : 0.13.
        public const float PopPeak = 1.1f;
        public const float PopFirst = 0.17f / 0.3f;
        // 다가옴: 1.1배 · −2°.
        public const float ApproachScale = 1.1f;
        public const float ApproachTilt = -2f;
        // 화면 밖(가로 비율 · 세로로 옮기는 만큼).
        public const float OffLeft = -0.3f;
        public const float OffRight = 1.3f;
        public const float OffVertical = 1.3f;

        public static Vector2 Toward(StageSide side)
        {
            switch (side)
            {
                case StageSide.Up: return Vector2.up;
                case StageSide.Down: return Vector2.down;
                case StageSide.Left: return Vector2.left;
                default: return Vector2.right;
            }
        }

        // 그 구간(start부터 length초)의 진행도에 곡선을 먹인 값(0~1). 길이가 0이면 시작하는 순간 1.
        public static float Tween(float time, float start, float length, Ease ease)
        {
            if (length <= 0f) return time >= start ? 1f : 0f;
            return Easing.Apply(ease, Mathf.Clamp01((time - start) / length));
        }
    }

    // 무대의 대상 하나(인물 · 소품 · 카툰 프레임 · 컷 안 일러)를 한 모양으로 다룬다 — 프리셋은 대상의 종류를 가리지 않는다.
    // 찾는 차례는 트윈 노드와 같다: 인물 → 소품 → 컷 안 일러("프레임/이름") → 프레임.
    public struct StageTarget
    {
        public ActorState Actor;
        public PropState Prop;
        public CutFrameState Frame;
        public CutContentState Content;
        // 컷 안 일러가 든 프레임.
        public CutFrameState Owner;

        public bool Found => Actor != null || Prop != null || Frame != null || Content != null;

        public static StageTarget Find(StageState state, string id)
        {
            var found = new StageTarget();
            if (state == null || string.IsNullOrEmpty(id)) return found;
            found.Actor = state.Actor(id);
            if (found.Actor != null) return found;
            found.Prop = state.Prop(id);
            if (found.Prop != null) return found;
            if (StageState.SplitCut(id, out var frame, out var content))
            {
                found.Owner = state.Frame(frame);
                found.Content = found.Owner?.Content(content);
                if (found.Content != null) return found;
                found.Owner = null;
            }
            found.Frame = state.Frame(id);
            return found;
        }

        public float X
        {
            get => Actor != null ? Actor.x : Prop != null ? Prop.x : Frame != null ? Frame.x : Content != null ? Content.x : 0f;
            set
            {
                if (Actor != null) Actor.x = value;
                else if (Prop != null) Prop.x = value;
                else if (Frame != null) Frame.x = value;
                else if (Content != null) Content.x = value;
            }
        }

        public float Y
        {
            get => Actor != null ? Actor.y : Prop != null ? Prop.y : Frame != null ? Frame.y : Content != null ? Content.y : 0f;
            set
            {
                if (Actor != null) Actor.y = value;
                else if (Prop != null) Prop.y = value;
                else if (Frame != null) Frame.y = value;
                else if (Content != null) Content.y = value;
            }
        }

        public float Scale
        {
            get => Actor != null ? Actor.scale : Prop != null ? Prop.scale : Frame != null ? Frame.scale : Content != null ? Content.scale : 1f;
            set
            {
                if (Actor != null) Actor.scale = value;
                else if (Prop != null) Prop.scale = value;
                else if (Frame != null) Frame.scale = value;
                else if (Content != null) Content.scale = value;
            }
        }

        public float Rotation
        {
            get => Actor != null ? Actor.rotation : Prop != null ? Prop.rotation : Frame != null ? Frame.rotation : Content != null ? Content.rotation : 0f;
            set
            {
                if (Actor != null) Actor.rotation = value;
                else if (Prop != null) Prop.rotation = value;
                else if (Frame != null) Frame.rotation = value;
                else if (Content != null) Content.rotation = value;
            }
        }

        public float Alpha
        {
            get => Actor != null ? Actor.alpha : Prop != null ? Prop.alpha : Frame != null ? Frame.alpha : Content != null ? Content.alpha : 0f;
            set
            {
                if (Actor != null) Actor.alpha = value;
                else if (Prop != null) Prop.alpha = value;
                else if (Frame != null) Frame.alpha = value;
                else if (Content != null) Content.alpha = value;
            }
        }

        public Color Tint
        {
            get => Actor != null ? Actor.tint : Prop != null ? Prop.tint : Frame != null ? Frame.tint : Content != null ? Content.tint : Color.white;
            set
            {
                if (Actor != null) Actor.tint = value;
                else if (Prop != null) Prop.tint = value;
                else if (Frame != null) Frame.tint = value;
                else if (Content != null) Content.tint = value;
            }
        }

        // 제자리에서 옮긴다(화면 높이 비율 — 가로는 가로 비율로 바꿔 더한다. 컷 안 일러는 프레임 안 비율 그대로).
        public void Nudge(Vector2 offset)
        {
            if (offset.x != 0f) X += Content != null ? offset.x : offset.x / PresetUnits.Aspect;
            if (offset.y != 0f) Y += offset.y;
        }

        // 무대에서 뺀다.
        public void Remove(StageState state)
        {
            if (Actor != null) state.actors.Remove(Actor);
            else if (Prop != null) state.props.Remove(Prop);
            else if (Frame != null) state.frames.Remove(Frame);
            else if (Content != null) Owner?.contents.Remove(Content);
        }
    }

    public enum BackDimRange
    {
        // 대상 바로 뒤의 것 전부(배경 · 스탠딩 · 뒤 컷).
        [InspectorName("뒤 전부")] Behind,
        // 배경만(스탠딩 · 컷은 그대로).
        [InspectorName("배경만")] Background,
    }

    // 딤: 대상 뒤의 것을 어둡게 한다. 무대에 하나만 걸린다(나중에 건 것이 이어받는다) — 프로젝트 값 "backDim"에 적고 무대 층이 그린다.
    //   number = 어두운 정도(0~1), text = "범위|대상 ID".
    public static class StageBackDim
    {
        public const string Key = "backDim";

        public static float DepthOf(StageState state) => state?.Custom(Key)?.number ?? 0f;

        public static void Set(StageState state, string target, BackDimRange range, float depth)
        {
            var value = state.Custom(Key, true);
            value.number = Mathf.Clamp01(depth);
            value.text = (range == BackDimRange.Background ? "bg|" : "all|") + (target ?? "");
        }

        // 걸린 딤의 어두운 정도만 바꾼다(없으면 아무것도 하지 않는다).
        public static void Fade(StageState state, float depth)
        {
            var value = state.Custom(Key);
            if (value != null) value.number = Mathf.Clamp01(depth);
        }

        public static void Clear(StageState state) => state.custom.RemoveAll(v => v.key == Key);

        // 무대 층이 읽는다. 걸린 딤이 없으면 거짓.
        public static bool Read(StageState state, out string target, out BackDimRange range, out float depth)
        {
            target = "";
            range = BackDimRange.Behind;
            depth = 0f;
            var value = state?.Custom(Key);
            if (value == null || value.number <= 0f) return false;
            depth = Mathf.Clamp01(value.number);
            var text = value.text ?? "";
            var at = text.IndexOf('|');
            if (at >= 0)
            {
                range = text.Substring(0, at) == "bg" ? BackDimRange.Background : BackDimRange.Behind;
                target = text.Substring(at + 1);
            }
            return true;
        }
    }

    public enum LoopKind
    {
        // 폭 안에서 잘게 떤다(주기마다 자리가 바뀐다).
        Tremble,
        // 위아래로 느리게 오간다.
        Float,
        // 한쪽으로 끝없이 흐른다.
        Flow,
    }

    // 되풀이 모션(떨림 · 둥실 · 흐름): 유지되는 모습에는 '돌고 있다'(프로젝트 값 "loop:종류:대상")만 남고, 그리는 순간에 시계(TweenFrame.Clock)로 자리를 얹는다.
    //   그래서 플레이어를 기다리는 동안에도 돌고, 건너뛰기 · 이어 하기에도 따라간다. 푸는 것은 '모션 풀기'나 그 대상의 '퇴장'.
    //   number = 세기(폭 또는 초당 빠르기 — 0이면 멈춘 것), text = "시작한 시각|주기|방향 x|방향 y".
    public static class StageLoops
    {
        public const string Prefix = "loop:";

        public static string Key(LoopKind kind, string target) => Prefix + (int)kind + ":" + (target ?? "");

        public static float AmountOf(StageState state, LoopKind kind, string target) => state?.Custom(Key(kind, target))?.number ?? 0f;

        public static void Set(StageState state, LoopKind kind, string target, float amount, float period, Vector2 direction, float since)
        {
            var value = state.Custom(Key(kind, target), true);
            value.number = amount;
            value.text = string.Join("|", Text(since), Text(period), Text(direction.x), Text(direction.y));
        }

        static string Text(float number) => number.ToString("R", CultureInfo.InvariantCulture);

        static float Number(string[] parts, int index) =>
            index < parts.Length && float.TryParse(parts[index], NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : 0f;

        // 그 대상에 걸린 되풀이 모션의 키들(kind가 null이면 모두). 프레임이면 그 안의 일러에 걸린 것도 든다.
        public static List<string> KeysOf(StageState state, string target, LoopKind? kind = null)
        {
            var keys = new List<string>();
            if (state == null || string.IsNullOrEmpty(target)) return keys;
            foreach (var value in state.custom)
            {
                if (!Parse(value.key, out var found, out var id)) continue;
                if (kind.HasValue && found != kind.Value) continue;
                if (id == target || id.StartsWith(target + StageState.CutSeparator, StringComparison.Ordinal)) keys.Add(value.key);
            }
            return keys;
        }

        public static void Release(StageState state, string target, LoopKind? kind = null)
        {
            var keys = KeysOf(state, target, kind);
            if (keys.Count > 0) state.custom.RemoveAll(v => keys.Contains(v.key));
        }

        static bool Parse(string key, out LoopKind kind, out string target)
        {
            kind = LoopKind.Tremble;
            target = "";
            if (key == null || !key.StartsWith(Prefix, StringComparison.Ordinal)) return false;
            var at = key.IndexOf(':', Prefix.Length);
            if (at < 0 || !int.TryParse(key.Substring(Prefix.Length, at - Prefix.Length), out var number)) return false;
            kind = (LoopKind)number;
            target = key.Substring(at + 1);
            return true;
        }

        // 그 시각의 자리를 얹는다(그리는 모습에만 — 유지되는 모습에는 부르지 않는다).
        public static void Apply(StageState state, float clock)
        {
            if (state == null || state.custom.Count == 0) return;
            foreach (var value in state.custom)
            {
                if (value.number == 0f || !Parse(value.key, out var kind, out var id)) continue;
                var target = StageTarget.Find(state, id);
                if (!target.Found) continue;
                var parts = (value.text ?? "").Split('|');
                var elapsed = Mathf.Max(0f, clock - Number(parts, 0));
                var period = Number(parts, 1);
                target.Nudge(Offset(kind, value.number, period, new Vector2(Number(parts, 2), Number(parts, 3)), elapsed));
            }
        }

        // 시작한 뒤 elapsed초의 자리(화면 높이 비율).
        public static Vector2 Offset(LoopKind kind, float amount, float period, Vector2 direction, float elapsed)
        {
            switch (kind)
            {
                case LoopKind.Tremble:
                {
                    // 주기마다 폭 안의 다른 자리로 뛴다(같은 시각이면 늘 같은 자리 — 고정 해시).
                    var step = period > 0f ? Mathf.Floor(elapsed / period) : 0f;
                    return new Vector2(Hash(step * 2f + 1f), Hash(step * 2f + 2f)) * amount;
                }
                case LoopKind.Float:
                    return period > 0f ? new Vector2(0f, Mathf.Sin(elapsed / period * Mathf.PI * 2f) * amount) : Vector2.zero;
                default:
                    return direction * (amount * elapsed);
            }
        }

        // −1 ~ 1의 고정 값.
        static float Hash(float seed)
        {
            var value = Mathf.Sin(seed * 12.9898f) * 43758.5453f;
            return (value - Mathf.Floor(value)) * 2f - 1f;
        }
    }
}
