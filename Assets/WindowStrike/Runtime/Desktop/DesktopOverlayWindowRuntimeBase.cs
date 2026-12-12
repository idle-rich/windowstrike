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

        // F9 is a preference, not a replacement for simulator or dialog input.
        // While paused only the hovered resume control may capture a click.
        private bool _prefersClickThrough = true;
        private bool _simulatorActive;
        private bool _interactionRequired;
        private bool _regionOnly;
        private bool _pointerRegionInteractive;

        // Hovering the control temporarily blocks passthrough, not its own eligibility.
        public bool AllowsDesktopInteraction =>
            !_regionOnly && !_simulatorActive && !_interactionRequired && _prefersClickThrough;

        public bool ClickThrough => !_pointerRegionInteractive && (_regionOnly || AllowsDesktopInteraction);

        public void SetSimulatorActive(bool active)
        {
            if (_simulatorActive != active)
            {
                _simulatorActive = active;
                ApplyMousePassthrough();
            }
        }

        public void SetInteractionRequired(bool required)
        {
            if (_interactionRequired != required)
            {
                _interactionRequired = required;
                ApplyMousePassthrough();
                if (required && !_regionOnly)
                {
                    FocusInteractiveWindow();
                }
            }
        }

        protected void CheckPassthroughShortcut()
        {
            if (DesktopRuntimeProfile.TogglePassthroughPressed)
            {
                SetClickThrough(!_prefersClickThrough);
            }
        }

        public void SetClickThrough(bool clickThrough)
        {
            if (_regionOnly || _simulatorActive || _interactionRequired)
            {
                return;
            }

            _prefersClickThrough = clickThrough;
            ApplyMousePassthrough();
            if (!clickThrough)
            {
                FocusInteractiveWindow();
            }
        }

        public void SetRegionOnly(bool active)
        {
            if (_regionOnly == active)
            {
                return;
            }

            _regionOnly = active;
            _pointerRegionInteractive = false;
            ApplyMousePassthrough();
        }

        public void SetPointerRegionInteractive(bool interactive)
        {
            if (_pointerRegionInteractive != interactive)
            {
                _pointerRegionInteractive = interactive;
                ApplyMousePassthrough();
            }
        }

        protected abstract void ApplyMousePassthrough();

        protected abstract void FocusInteractiveWindow();

        public abstract void ResumeKeyboardControl();

        public abstract bool IsGlobalPointerInside(Rect unityTopLeftRect);
    }
}
