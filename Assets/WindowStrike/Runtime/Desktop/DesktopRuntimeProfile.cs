using UnityEngine;
using WindowStrike.Simulation;

namespace WindowStrike.RuntimeDesktop
{
    // Composition root for this game. DesktopRuntime owns source selection only.
    public static class DesktopRuntimeProfile
    {
        public static bool UseTopEdges => true;
        public static int StandingHeightPixels => 72;
        public static bool IsPaused => GamePresentationVisibility.IsHidden;

        internal static void Attach(GameObject host)
        {
            host.AddComponent<SimulatedWindowColliderRuntime>();
        }

        internal static void AttachNative(GameObject host)
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            host.AddComponent<MacOsKeyboardControlModeRuntime>();
            host.AddComponent<MacOsBackgroundGameplayInputRuntime>();
#elif UNITY_STANDALONE_WIN && !UNITY_EDITOR
            host.AddComponent<WindowsKeyboardControlModeRuntime>();
            host.AddComponent<WindowsBackgroundGameplayInputRuntime>();
#endif
        }
    }
}
