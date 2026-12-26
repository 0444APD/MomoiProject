using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEditor;
using UnityEngine;
#if GBIBLE_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
#endif

namespace GBible.EditorTools
{
    // 게임을 스스로 조작하는 함수에 붙인다: [PlayPilot("이름")] static bool 이름(PlayHands hands). 화면 한 장마다 불리고, 더 할 것이 없으면 false.
    // 플레이 요청의 단계 'pilot <이름> [초]'가 부른다 — 싸움처럼 정해진 순서로 누를 수 없는 것을 볼 때.
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class PlayPilotAttribute : Attribute
    {
        public string Name { get; }
        public PlayPilotAttribute(string name) => Name = name;
    }

    // AI의 손: 가짜 키보드 · 마우스 · 패드를 Input System에 꽂아 게임이 진짜 입력으로 받게 한다(게임 코드는 아무것도 몰라도 된다).
    //   처음 쓸 때 꽂고 플레이가 끝나면 뺀다. 꽂혀 있는 동안 사람의 키보드 · 마우스 · 패드는 게임에 닿지 않는다(섞이면 결과를 믿을 수 없다).
    //   Unity가 다른 앱에 가려져 있어도 입력이 게임에 닿게 Input System의 설정 둘을 잠깐 바꾸고, 뺄 때 되돌린다.
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed class PlayHands
    {
        internal static readonly PlayHands Current = new PlayHands();
        internal readonly List<string> Notes = new List<string>();

        // 이 조작(pilot)을 시작한 뒤 지난 초.
        public double Elapsed { get; internal set; }

        // 결과(PlayResults.txt)에 한 줄 남긴다.
        public void Note(string text) => Notes.Add(text);

#if GBIBLE_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
        const string Mark = "MomoiHands";
        Keyboard _keyboard;
        Mouse _mouse;
        Gamepad _pad;
        KeyboardState _keys;
        MouseState _pointer;
        GamepadState _buttons;
        readonly HashSet<string> _held = new HashSet<string>();
        InputSettings.BackgroundBehavior _background;
        InputSettings.EditorInputBehaviorInPlayMode _editor;

        public bool Ready => _keyboard != null;
        public IEnumerable<string> Held => _held;
        // 마우스 자리(화면 픽셀, 왼쪽 아래가 원점).
        public Vector2 Pointer => _pointer.position;

        void Begin()
        {
            if (Ready) return;
            var settings = InputSystem.settings;
            _background = settings.backgroundBehavior;
            _editor = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.onEvent += OnlyMine;
            _keyboard = InputSystem.AddDevice<Keyboard>(Mark + "Keyboard");
            _mouse = InputSystem.AddDevice<Mouse>(Mark + "Mouse");
            _keys = default;
            _pointer = new MouseState { position = PlaySight.ScreenSize / 2 };
            _keyboard.MakeCurrent();
            _mouse.MakeCurrent();
            InputSystem.QueueStateEvent(_mouse, _pointer);
        }

        internal void End()
        {
            Notes.Clear();
            if (!Ready) return;
            InputSystem.onEvent -= OnlyMine;
            foreach (var device in InputSystem.devices.Where(d => d.name.StartsWith(Mark, StringComparison.Ordinal)).ToList()) InputSystem.RemoveDevice(device);
            InputSystem.settings.backgroundBehavior = _background;
            InputSystem.settings.editorInputBehaviorInPlayMode = _editor;
            _keyboard = null;
            _mouse = null;
            _pad = null;
            _buttons = default;
            _held.Clear();
        }

        // 사람이 만진 것은 게임에 넘기지 않는다.
        static void OnlyMine(InputEventPtr e, InputDevice device)
        {
            if (device != null && !device.name.StartsWith(Mark, StringComparison.Ordinal) && (e.IsA<StateEvent>() || e.IsA<DeltaStateEvent>() || e.IsA<TextEvent>())) e.handled = true;
        }

        // 누르고 있기 시작한다. "W+Shift" · "mouse.left" · "pad.a". 뗄 때까지 그대로다.
        public void Hold(string keys) => Set(keys, true);

        // 뗀다. 비우면 누르고 있는 것 모두(스틱도 가운데로).
        public void Release(string keys = null)
        {
            if (!string.IsNullOrWhiteSpace(keys)) { Set(keys, false); return; }
            foreach (var key in _held.ToList()) Set(key, false);
            if (_pad == null) return;
            _buttons.leftStick = _buttons.rightStick = Vector2.zero;
            InputSystem.QueueStateEvent(_pad, _buttons);
        }

        void Set(string keys, bool down)
        {
            // 먼저 모두 읽어 본다(하나라도 모르는 이름이면 아무것도 누르지 않는다).
            var names = PlayKeys.Split(keys);
            var parts = names.Select(PlayKeys.Read).ToList();
            Begin();
            if (parts.Any(p => p.kind == PlayKeys.Kind.Pad)) Pad();
            for (int i = 0; i < parts.Count; i++)
            {
                var (kind, code) = parts[i];
                if (down) _held.Add(names[i]); else _held.RemoveWhere(h => PlayKeys.Read(h) == (kind, code));
                switch (kind)
                {
                    case PlayKeys.Kind.Key: _keys.Set((Key)code, down); break;
                    case PlayKeys.Kind.Mouse: _pointer = _pointer.WithButton((MouseButton)code, down); break;
                    case PlayKeys.Kind.LeftTrigger: _buttons.leftTrigger = down ? 1 : 0; break;
                    case PlayKeys.Kind.RightTrigger: _buttons.rightTrigger = down ? 1 : 0; break;
                    default: _buttons = _buttons.WithButton((GamepadButton)code, down); break;
                }
            }
            if (parts.Any(p => p.kind == PlayKeys.Kind.Key)) InputSystem.QueueStateEvent(_keyboard, _keys);
            if (parts.Any(p => p.kind == PlayKeys.Kind.Mouse)) SendMouse();
            if (parts.Any(p => p.kind > PlayKeys.Kind.Mouse)) { Pad(); InputSystem.QueueStateEvent(_pad, _buttons); }
        }

        // 패드는 쓸 때 꽂는다(꽂혀 있기만 해도 패드용 화면으로 바뀌는 게임이 있다).
        void Pad()
        {
            if (_pad != null) return;
            _pad = InputSystem.AddDevice<Gamepad>(Mark + "Gamepad");
            _pad.MakeCurrent();
        }

        void SendMouse(Vector2 delta = default, float scroll = 0)
        {
            var state = _pointer;
            state.delta = delta;
            state.scroll = new Vector2(0, scroll);
            InputSystem.QueueStateEvent(_mouse, state);
        }

        // 마우스를 그 자리로(화면 픽셀, 왼쪽 아래가 원점).
        public void Point(Vector2 screen)
        {
            Begin();
            var delta = screen - _pointer.position;
            _pointer.position = screen;
            SendMouse(delta);
        }

        // 휠을 칸 수만큼(위 = +).
        public void Scroll(float notches)
        {
            Begin();
            SendMouse(scroll: notches);
        }

        // 패드의 스틱(-1 ~ 1). 놓을 때까지 그대로다.
        public void Stick(bool left, Vector2 to)
        {
            Begin();
            Pad();
            to = Vector2.ClampMagnitude(to, 1);
            if (left) _buttons.leftStick = to; else _buttons.rightStick = to;
            InputSystem.QueueStateEvent(_pad, _buttons);
        }
#else
        static Exception No => new InvalidOperationException("이 프로젝트는 Input System을 쓰지 않아 직접 조작할 수 없습니다(패키지 com.unity.inputsystem과 Player 설정의 Active Input Handling)");
        public bool Ready => false;
        public IEnumerable<string> Held => Array.Empty<string>();
        public Vector2 Pointer => default;
        internal void End() => Notes.Clear();
        public void Hold(string keys) => throw No;
        public void Release(string keys = null) => throw No;
        public void Point(Vector2 screen) => throw No;
        public void Scroll(float notches) => throw No;
        public void Stick(bool left, Vector2 to) => throw No;
#endif

        // 마우스를 화면의 요소나 월드의 물체로("inventory/tile@0" · "world:상자" · "50%,30%"). 못 찾으면 false.
        public bool PointAt(string target)
        {
            if (PlaySight.Aim(target, Pointer, out var screen) != null) return false;
            Point(screen);
            return true;
        }

        // 마우스를 월드의 자리로. 화면 밖이면 false.
        public bool PointAt(Vector3 world)
        {
            if (!PlaySight.OnScreen(world, out var screen)) return false;
            Point(screen);
            return true;
        }
    }

    // 키 이름을 읽는다. 키보드는 Input System의 이름(대소문자 무관)과 흔한 줄임말, 마우스는 mouse.left, 패드는 pad.a.
    internal static class PlayKeys
    {
        internal enum Kind { Key, Mouse, Pad, LeftTrigger, RightTrigger }

        internal static string[] Split(string keys)
        {
            var names = (keys ?? "").Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries).Select(k => k.Trim()).Where(k => k.Length > 0).ToArray();
            if (names.Length == 0) throw new ArgumentException("누를 키를 적으세요");
            return names;
        }

#if GBIBLE_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
        internal static (Kind kind, int code) Read(string name)
        {
            var low = name.ToLowerInvariant();
            if (low.StartsWith("mouse.", StringComparison.Ordinal))
                return Enum.TryParse<MouseButton>(low.Substring(6), true, out var button) && !char.IsDigit(low[6]) ? (Kind.Mouse, (int)button) : throw Unknown(name, "mouse.left · mouse.right · mouse.middle");
            if (low.StartsWith("pad.", StringComparison.Ordinal))
            {
                switch (low.Substring(4))
                {
                    case "a": return (Kind.Pad, (int)GamepadButton.South);
                    case "b": return (Kind.Pad, (int)GamepadButton.East);
                    case "x": return (Kind.Pad, (int)GamepadButton.West);
                    case "y": return (Kind.Pad, (int)GamepadButton.North);
                    case "lb": return (Kind.Pad, (int)GamepadButton.LeftShoulder);
                    case "rb": return (Kind.Pad, (int)GamepadButton.RightShoulder);
                    case "lt": return (Kind.LeftTrigger, 0);
                    case "rt": return (Kind.RightTrigger, 0);
                    case "ls": return (Kind.Pad, (int)GamepadButton.LeftStick);
                    case "rs": return (Kind.Pad, (int)GamepadButton.RightStick);
                    case "up": return (Kind.Pad, (int)GamepadButton.DpadUp);
                    case "down": return (Kind.Pad, (int)GamepadButton.DpadDown);
                    case "left": return (Kind.Pad, (int)GamepadButton.DpadLeft);
                    case "right": return (Kind.Pad, (int)GamepadButton.DpadRight);
                    case "start": return (Kind.Pad, (int)GamepadButton.Start);
                    case "select": return (Kind.Pad, (int)GamepadButton.Select);
                    default: throw Unknown(name, "pad.a · b · x · y · lb · rb · lt · rt · ls · rs · up · down · left · right · start · select");
                }
            }
            switch (low)
            {
                case "shift": return (Kind.Key, (int)Key.LeftShift);
                case "ctrl": return (Kind.Key, (int)Key.LeftCtrl);
                case "alt": return (Kind.Key, (int)Key.LeftAlt);
                case "esc": return (Kind.Key, (int)Key.Escape);
                case "up": return (Kind.Key, (int)Key.UpArrow);
                case "down": return (Kind.Key, (int)Key.DownArrow);
                case "left": return (Kind.Key, (int)Key.LeftArrow);
                case "right": return (Kind.Key, (int)Key.RightArrow);
            }
            if (low.Length == 1 && char.IsDigit(low[0])) return (Kind.Key, (int)Enum.Parse(typeof(Key), "Digit" + low));
            if (!char.IsDigit(low[0]) && Enum.TryParse<Key>(low, true, out var key) && key != Key.None) return (Kind.Key, (int)key);
            throw Unknown(name, "W · Space · 1 · Shift · Esc · Tab · Up · mouse.left · pad.a");
        }
#else
        internal static (Kind kind, int code) Read(string name) => throw Unknown(name, "Input System이 없음");
#endif

        static ArgumentException Unknown(string name, string like) => new ArgumentException($"모르는 키 '{name}'(예: {like})");
    }
}
