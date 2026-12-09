using UnityEngine;

namespace WindowStrike.RuntimeDesktop
{
    /// <summary>
    /// Shared contract used by gameplay UI without knowing whether the native
    /// overlay is backed by Cocoa or Win32.
    /// </summary>
    public abstract class DesktopOverlayWindowRuntimeBase : MonoBehaviour
    {
        public abstract bool IsReady { get; }

        public abstract bool IsApplicationActive { get; }

        public abstract void SetInteractionRequired(bool required);

        public abstract void SetPointerRegionInteractive(bool interactive);

        public abstract void ResumeKeyboardControl();

        public abstract bool IsGlobalPointerInside(Rect unityTopLeftRect);
    }
}
