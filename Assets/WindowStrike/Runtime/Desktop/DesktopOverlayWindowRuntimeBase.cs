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

        // Pausing must release full-screen capture even in simulator/debug mode.
        // Preserve the underlying preference so resume restores it.
        private bool _regionOnly;
        protected bool RegionOnly => _regionOnly;

        public void SetRegionOnly(bool active)
        {
            if (_regionOnly == active)
            {
                return;
            }

            _regionOnly = active;
            ApplyMousePassthrough();
        }

        protected abstract void ApplyMousePassthrough();

        public abstract void SetPointerRegionInteractive(bool interactive);

        public abstract void ResumeKeyboardControl();

        public abstract bool IsGlobalPointerInside(Rect unityTopLeftRect);
    }
}
