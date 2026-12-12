using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace ChildhoodForge
{
    /// <summary>
    /// Optional focus-independent action keys for a desktop overlay game.
    ///
    /// `OverlayKeyboardFocus` is the baseline: it makes the window keyable and
    /// handles focus loss without any permission. This class is the additional
    /// path for a game that must keep reading its own keys while another
    /// application is focused. It combines Unity's key state with the OS query,
    /// so either source can answer.
    ///
    /// It asks the OS for the state of the game's own keys and only ever reads
    /// the handful a recipe uses; nothing is captured, recorded or forwarded,
    /// and no key is posted. Whether the OS answers for a non-focused process is
    /// version dependent, so verify it on the target machine instead of assuming
    /// it.
    ///
    /// Call <see cref="Sample"/> once per frame (it is frame-guarded, so extra
    /// calls are harmless) before reading any of the values below.
    /// </summary>
    public static class DesktopActionInput
    {
        // macOS virtual key codes for exactly the keys the recipes use.
        public const ushort MacA = 0;
        public const ushort MacS = 1;
        public const ushort MacD = 2;
        public const ushort MacW = 13;
        public const ushort MacR = 15;
        public const ushort MacP = 35;
        public const ushort MacJ = 38;
        public const ushort MacK = 40;
        public const ushort MacSpace = 49;
        public const ushort MacEscape = 53;
        public const ushort MacLeftArrow = 123;
        public const ushort MacRightArrow = 124;
        public const ushort MacDownArrow = 125;
        public const ushort MacUpArrow = 126;

        private const string ApplicationServices =
            "/System/Library/Frameworks/ApplicationServices.framework/ApplicationServices";
        private const int CombinedSessionState = 0;

        private static readonly Dictionary<ushort, bool> Previous = new Dictionary<ushort, bool>();
        private static int _sampledFrame = -1;
        private static bool _loggedFirstInput;

        /// <summary>WASD and the arrow keys, normalized; the shared move scheme.</summary>
        public static Vector2 MoveAxis { get; private set; }

        /// <summary>`J` or `Space`, held.</summary>
        public static bool Fire { get; private set; }

        /// <summary>`Esc`, edge-triggered.</summary>
        public static bool PausePressed { get; private set; }

        /// <summary>`R`, edge-triggered.</summary>
        public static bool RestartPressed { get; private set; }

        /// <summary>`P`, edge-triggered; the simulator's "add a window" key.</summary>
        public static bool AddWindowPressed { get; private set; }

        /// <summary>
        /// Samples the standard action keys for this frame and updates
        /// <see cref="MoveAxis"/>, <see cref="Fire"/> and the edge flags.
        /// </summary>
        public static void Sample()
        {
            if (_sampledFrame == Time.frameCount)
            {
                return;
            }

            _sampledFrame = Time.frameCount;

            var x = 0f;
            var y = 0f;

            if (Held(KeyCode.A, MacA) || Held(KeyCode.LeftArrow, MacLeftArrow))
            {
                x -= 1f;
            }

            if (Held(KeyCode.D, MacD) || Held(KeyCode.RightArrow, MacRightArrow))
            {
                x += 1f;
            }

            if (Held(KeyCode.S, MacS) || Held(KeyCode.DownArrow, MacDownArrow))
            {
                y -= 1f;
            }

            if (Held(KeyCode.W, MacW) || Held(KeyCode.UpArrow, MacUpArrow))
            {
                y += 1f;
            }

            var move = new Vector2(x, y);
            MoveAxis = move.sqrMagnitude > 1f ? move.normalized : move;

            Fire = Held(KeyCode.J, MacJ) || Held(KeyCode.Space, MacSpace);

            PausePressed = Pressed(KeyCode.Escape, MacEscape);
            RestartPressed = Pressed(KeyCode.R, MacR);
            AddWindowPressed = Pressed(KeyCode.P, MacP);

            LogFirstInput();
        }

        /// <summary>Held this frame, focused or not.</summary>
        public static bool Held(KeyCode unityKey, ushort macKey)
        {
            return Input.GetKey(unityKey) || NativeDown(macKey);
        }

        /// <summary>
        /// Went down since the previous call. Call once per frame; `Sample`
        /// already does and exposes the stable properties above.
        /// </summary>
        public static bool Pressed(KeyCode unityKey, ushort macKey)
        {
            var isDown = Held(unityKey, macKey);
            Previous.TryGetValue(macKey, out var wasDown);
            Previous[macKey] = isDown;
            return Input.GetKeyDown(unityKey) || (isDown && !wasDown);
        }

        /// <summary>Clears edge state; call after a pause or scene reload.</summary>
        public static void Reset()
        {
            Previous.Clear();
            MoveAxis = Vector2.zero;
            Fire = false;
            PausePressed = false;
            RestartPressed = false;
            AddWindowPressed = false;
        }

        private static bool NativeDown(ushort macKey)
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            return CGEventSourceKeyState(CombinedSessionState, macKey);
#else
            return false;
#endif
        }

        /// <summary>
        /// One log line the first time a key is seen, so "nothing responds" can
        /// be told apart from "no key was pressed" without a debugger.
        /// </summary>
        private static void LogFirstInput()
        {
            if (_loggedFirstInput)
            {
                return;
            }

            if (MoveAxis.sqrMagnitude <= 0f
                && !Fire
                && !PausePressed
                && !RestartPressed
                && !AddWindowPressed)
            {
                return;
            }

            _loggedFirstInput = true;
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            Debug.Log("[Forge] native keyboard input detected (focus-independent).");
#else
            Debug.Log("[Forge] keyboard input detected.");
#endif
        }

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        [DllImport(ApplicationServices)]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool CGEventSourceKeyState(int stateId, ushort keyCode);
#endif
    }
}
