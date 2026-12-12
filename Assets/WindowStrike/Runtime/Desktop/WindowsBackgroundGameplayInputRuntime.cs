using System.Runtime.InteropServices;
using UnityEngine;

namespace WindowStrike.RuntimeDesktop
{
    [DefaultExecutionOrder(-900)]
    public sealed class WindowsBackgroundGameplayInputRuntime : DesktopBackgroundGameplayInputRuntimeBase
    {
        protected override DesktopWindowSourceMode NativeMode => DesktopWindowSourceMode.NativeWindows;
        protected override string PlatformName => "Windows";

        protected override bool IsNativeKeyDown(KeyCode key)
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            // Read only the current state of the six gameplay keys.
            var virtualKey = key switch
            {
                KeyCode.A => 0x41,
                KeyCode.S => 0x53,
                KeyCode.D => 0x44,
                KeyCode.W => 0x57,
                KeyCode.J => 0x4A,
                KeyCode.K => 0x4B,
                _ => -1
            };
            return virtualKey >= 0 && (GetAsyncKeyState(virtualKey) & 0x8000) != 0;
#else
            return false;
#endif
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int virtualKey);
#endif
    }
}
