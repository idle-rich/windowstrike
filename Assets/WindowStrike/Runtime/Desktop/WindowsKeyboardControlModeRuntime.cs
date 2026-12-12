using System.Runtime.InteropServices;
using UnityEngine;

namespace WindowStrike.RuntimeDesktop
{
    /// <summary>
    /// Esc toggles manual pause from any Windows application. Editable-control
    /// focus also pauses automatically, while ordinary interactions keep combat
    /// running.
    /// </summary>
    [DefaultExecutionOrder(-950)]
    public sealed class WindowsKeyboardControlModeRuntime : DesktopKeyboardControlModeRuntimeBase
    {
        private const int VkLeftMouseButton = 0x01;
        private const int VkEscape = 0x1B;
        private const int VkControl = 0x11;
        private const int VkAlt = 0x12;
        private const int VkR = 0x52;
        private bool _leftMouseWasDown;
        private bool _escapeWasDown;

        protected override RuntimePlatform PlayerPlatform => RuntimePlatform.WindowsPlayer;

        protected override bool IsEditableTextInputFocused()
        {
            return WindowsTextInputFocusDetector.IsEditableTextInputFocused();
        }

        protected override bool IsLeftMouseButtonDown()
        {
            return IsKeyDown(VkLeftMouseButton);
        }

        protected override bool ReadMousePress()
        {
            var down = IsLeftMouseButtonDown();
            var pressed = down && !_leftMouseWasDown;
            _leftMouseWasDown = down;
            return pressed;
        }

        protected override bool IsResumeShortcutDown()
        {
            return IsKeyDown(VkControl)
                && IsKeyDown(VkAlt)
                && IsKeyDown(VkR);
        }

        protected override bool WasEscapePressed()
        {
            var state = GetAsyncKeyState(VkEscape);
            var isDown = (state & 0x8000) != 0;
            var wasPressedSinceLastCheck = (state & 0x0001) != 0;
            var pressed = !_escapeWasDown
                && (Input.GetKeyDown(KeyCode.Escape) || wasPressedSinceLastCheck || isDown);
            _escapeWasDown = isDown;
            return pressed;
        }

        private static bool IsKeyDown(int virtualKey)
        {
            return (GetAsyncKeyState(virtualKey) & 0x8000) != 0;
        }

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int virtualKey);
    }
}
