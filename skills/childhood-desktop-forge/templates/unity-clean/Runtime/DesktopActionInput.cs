using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace ChildhoodForge
{
    /// <summary>
    /// Sample each bound key in Update. A focused standalone overlay may miss
    /// Unity events, so also check that exact key on the OS, once per frame.
    /// Unmapped keys and the Editor use just Unity. No background polling.
    /// </summary>
    public static class DesktopActionInput
    {
        private struct KeySample
        {
            public int Frame;
            public bool Held;
            public bool Pressed;
            public bool WaitForRelease;
        }

        private static readonly Dictionary<KeyCode, KeySample> Samples =
            new Dictionary<KeyCode, KeySample>();
        private static int _resetFrame = -1;

        public static bool Held(KeyCode key) => Read(key).Held;
        public static bool Pressed(KeyCode key) => Read(key).Pressed;

        // Only the pause owner may check its own shortcuts during a manual pause.
        internal static bool ShortcutPressed(KeyCode key) => Read(key, true).Pressed;

        public static void Reset()
        {
            Samples.Clear();
            _resetFrame = Time.frameCount;
        }

        private static KeySample Read(KeyCode key, bool shortcut = false)
        {
            var focus = OverlayKeyboardFocus.Instance;
            if (key == KeyCode.None || !(focus != null ? focus.HasKeyboardFocus : Application.isFocused)
                || (!shortcut && focus != null && focus.IsPaused))
            {
                return default;
            }

            var frame = Time.frameCount;
            var previous = Samples.TryGetValue(key, out var sample);
            if (previous && sample.Frame == frame)
            {
                return sample;
            }

            var unityHeld = Input.GetKey(key);
            var unityPressed = Input.GetKeyDown(key);
            var nativeHeld = NativeDown(key);
            if (focus != null)
            {
                focus.RecordInput(unityHeld || unityPressed, nativeHeld);
            }

            // A key held across focus changes or a pause must be released
            // before it can move anything, resume the game, or trigger quit.
            var down = unityHeld || nativeHeld;
            if (!previous || sample.Frame != frame - 1)
            {
                sample.WaitForRelease = down && !unityPressed;
            }

            sample.WaitForRelease = down && (sample.WaitForRelease || frame == _resetFrame);
            sample.Pressed = !sample.WaitForRelease && frame != _resetFrame
                && (down ? !sample.Held : unityPressed);
            sample.Frame = frame;
            sample.Held = down && !sample.WaitForRelease;
            Samples[key] = sample;
            return sample;
        }

        private static bool NativeDown(KeyCode key)
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            int code = MacKey(key);
            return code >= 0 && CGEventSourceKeyState(0, (ushort)code);
#elif UNITY_STANDALONE_WIN && !UNITY_EDITOR
            int code = WindowsKey(key);
            return code >= 0 && (GetAsyncKeyState(code) & 0x8000) != 0;
#else
            return false;
#endif
        }

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        // ANSI virtual key codes, indexed by Unity's contiguous A-Z and 0-9.
        private static readonly byte[] Letters =
            { 0, 11, 8, 2, 14, 3, 5, 4, 34, 38, 40, 37, 46, 45, 31, 35, 12, 15, 1, 17, 32, 9, 13, 7, 16, 6 };
        private static readonly byte[] Digits = { 29, 18, 19, 20, 21, 23, 22, 26, 28, 25 };

        private static int MacKey(KeyCode key)
        {
            if (key >= KeyCode.A && key <= KeyCode.Z) return Letters[key - KeyCode.A];
            if (key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9) return Digits[key - KeyCode.Alpha0];
            switch (key)
            {
                case KeyCode.LeftArrow: return 123;
                case KeyCode.RightArrow: return 124;
                case KeyCode.DownArrow: return 125;
                case KeyCode.UpArrow: return 126;
                case KeyCode.Space: return 49;
                case KeyCode.Return: return 36;
                case KeyCode.Escape: return 53;
                case KeyCode.F10: return 109;
                default: return -1;
            }
        }

        [DllImport("/System/Library/Frameworks/ApplicationServices.framework/ApplicationServices")]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool CGEventSourceKeyState(int stateId, ushort keyCode);
#elif UNITY_STANDALONE_WIN && !UNITY_EDITOR
        private static int WindowsKey(KeyCode key)
        {
            if (key >= KeyCode.A && key <= KeyCode.Z) return 0x41 + (key - KeyCode.A);
            if (key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9) return 0x30 + (key - KeyCode.Alpha0);
            switch (key)
            {
                case KeyCode.LeftArrow: return 0x25;
                case KeyCode.UpArrow: return 0x26;
                case KeyCode.RightArrow: return 0x27;
                case KeyCode.DownArrow: return 0x28;
                case KeyCode.Space: return 0x20;
                case KeyCode.Return: return 0x0D;
                case KeyCode.Escape: return 0x1B;
                case KeyCode.F10: return 0x79;
                default: return -1;
            }
        }

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int virtualKey);
#endif
    }
}
