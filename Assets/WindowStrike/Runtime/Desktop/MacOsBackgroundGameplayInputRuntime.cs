using System.Runtime.InteropServices;
using UnityEngine;

namespace WindowStrike.RuntimeDesktop
{
    [DefaultExecutionOrder(-900)]
    public sealed class MacOsBackgroundGameplayInputRuntime : DesktopBackgroundGameplayInputRuntimeBase
    {
        protected override DesktopWindowSourceMode NativeMode => DesktopWindowSourceMode.NativeMacOS;
        protected override string PlatformName => "macOS";

        protected override bool IsNativeKeyDown(KeyCode key)
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            // Only the six gameplay keys. Never inspect characters or input history.
            var keyCode = key switch
            {
                KeyCode.A => 0,
                KeyCode.S => 1,
                KeyCode.D => 2,
                KeyCode.W => 13,
                KeyCode.J => 38,
                KeyCode.K => 40,
                _ => -1
            };
            return keyCode >= 0 && CGEventSourceKeyState(CombinedSessionState, (ushort)keyCode);
#else
            return false;
#endif
        }

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        private const int CombinedSessionState = 0;

        [DllImport("/System/Library/Frameworks/ApplicationServices.framework/ApplicationServices")]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool CGEventSourceKeyState(int stateId, ushort keyCode);
#endif
    }
}
