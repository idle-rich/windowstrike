using UnityEngine;
using UnityEngine.InputSystem;
using WindowStrike.Simulation;

namespace WindowStrike.RuntimeDesktop
{
    // Composition root for this game. DesktopRuntime owns source selection only.
    public static class DesktopRuntimeProfile
    {
        public static bool UseTopEdges => true;
        public static int StandingHeightPixels => 72;
        public static bool IsPaused => GamePresentationVisibility.IsHidden;

        internal static bool CanAutoPause => DesktopGameplaySession.Player != null;

        private static DesktopShortcut _source, _passthrough, _add, _quit;
        internal static bool ToggleSourcePressed => _source.Pressed(Key.F8);
        internal static bool TogglePassthroughPressed => _passthrough.Pressed(Key.F9);
        internal static bool AddWindowPressed => _add.Pressed(Key.P);
        public static bool QuitPressed => _quit.Pressed(Key.F10);

        internal static void Attach(GameObject host)
        {
            host.AddComponent<SimulatedWindowColliderRuntime>();
            // One pause owner, including launches that start with the simulator.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            host.AddComponent<MacOsKeyboardControlModeRuntime>();
#elif UNITY_STANDALONE_WIN && !UNITY_EDITOR
            host.AddComponent<WindowsKeyboardControlModeRuntime>();
#endif
        }

        internal static void AttachNative(GameObject host)
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            host.AddComponent<MacOsBackgroundGameplayInputRuntime>();
#elif UNITY_STANDALONE_WIN && !UNITY_EDITOR
            host.AddComponent<WindowsBackgroundGameplayInputRuntime>();
#endif
        }
    }
}
