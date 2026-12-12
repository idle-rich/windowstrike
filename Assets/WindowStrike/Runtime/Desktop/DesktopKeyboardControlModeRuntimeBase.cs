using UnityEngine;
using WindowStrike.Desktop;

namespace WindowStrike.RuntimeDesktop
{
    /// <summary>Owns pause, presentation and resume target for both desktop players.</summary>
    public abstract class DesktopKeyboardControlModeRuntimeBase : MonoBehaviour
    {
        private readonly GamePresentationVisibility _presentation = new GamePresentationVisibility();
        private readonly DesktopResumeControl _resume = new DesktopResumeControl();
        private DesktopRuntime _desktop;
        private DesktopOverlayWindowRuntimeBase _overlay;
        private float _previousTimeScale;
        private bool _previousAudioPause;
        private bool _resumeShortcutWasDown;
        private bool _pointerOverControl;
        private DesktopFocusGesture _focus;
        private static int _resumeFrame = -1;
        private static float _ignoreRetryUntil;
        internal static bool BlocksRetryShortcut => Time.unscaledTime < _ignoreRetryUntil;

        public bool IsPausedForDesktopInput { get; private set; }

        public bool PausedByFocus { get; private set; }
        public bool HasKeyboardFocus => _overlay != null && _overlay.IsReady
            ? _overlay.IsApplicationActive : Application.isFocused;
        public string ResumeLabel { get; set; } = "CONTINUE GAME\nESC";
        public Font ResumeFont { get; set; }

        // The resume chord contains R. It must not also trigger a retry.
        internal static bool BlocksDialogInput =>
            GamePresentationVisibility.IsHidden || Time.frameCount == _resumeFrame;

        protected abstract RuntimePlatform PlayerPlatform { get; }
        protected abstract bool WasEscapePressed();
        protected abstract Vector2Int PointerPosition();
        protected abstract bool IsResumeShortcutDown();
        protected abstract bool IsLeftMouseButtonDown();
        protected abstract bool ReadMousePress();
        protected virtual bool ReadMouseDrag() => false;
        protected virtual void SetResumeShortcutActive(bool active) { }

        protected virtual void OnEnable()
        {
            if (Application.platform != PlayerPlatform)
            {
                enabled = false;
                return;
            }

            _desktop = GetComponent<DesktopRuntime>();
            _overlay = GetComponent<DesktopOverlayWindowRuntimeBase>();
            _focus = default;
            ReadMousePress();
            ReadMouseDrag();
        }

        public void SetManualPause(bool paused)
        {
            if (!isActiveAndEnabled || paused == IsPausedForDesktopInput)
                return;

            if (paused)
                Pause(false, _overlay != null && _overlay.IsReady);
            else
                Resume();
        }

        protected virtual void Update()
        {
            // F8 may attach the overlay after a simulator-first launch.
            if (_overlay == null && _desktop != null
                && _desktop.SourceMode != DesktopWindowSourceMode.Simulated)
            {
                TryGetComponent(out _overlay);
            }

            var native = _overlay != null && _overlay.IsReady;
            if (native ? WasEscapePressed() : Application.isFocused && Input.GetKeyDown(KeyCode.Escape))
            {
                SetManualPause(!IsPausedForDesktopInput);
                return;
            }

            if (!native)
            {
                return;
            }

            if (IsPausedForDesktopInput)
            {
                var resumePress = ReadMousePress();
                CheckResume(!ReadMouseDrag() && resumePress, IsLeftMouseButtonDown());
                return;
            }

            var pressed = ReadMousePress();
            var held = IsLeftMouseButtonDown();
            var dragged = ReadMouseDrag();
            if (!_overlay.AllowsDesktopInteraction || !DesktopRuntimeProfile.CanAutoPause)
            {
                _focus = default;
                return;
            }

            var pointer = pressed || held || _focus.Tracking ? PointerPosition() : default;
            var action = _focus.Sample(Time.unscaledTime, _overlay.IsApplicationActive,
                pressed, held, dragged, pointer.x, pointer.y, _desktop.WindowFrames);
            if (action == DesktopFocusAction.Reclaim)
            {
                _overlay.ResumeKeyboardControl();
                Debug.Log("WindowStrike restored keyboard after desktop window drag.");
            }
            else if (action == DesktopFocusAction.Pause)
            {
                Pause(true, true);
            }
        }

        private void Pause(bool lostFocus, bool native)
        {
            _previousTimeScale = Time.timeScale;
            _previousAudioPause = AudioListener.pause;
            PausedByFocus = lostFocus;
            IsPausedForDesktopInput = true;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            _presentation.Hide();
            if (_overlay != null)
            {
                _overlay.SetRegionOnly(true);
            }
            if (native)
            {
                SetResumeShortcutActive(true);
                _resumeShortcutWasDown = IsResumeShortcutDown();
                ReadMousePress(); // Discard the click that moved focus.
            }
            Debug.Log(lostFocus
                ? "WindowStrike paused after losing desktop focus."
                : "WindowStrike paused manually with Esc.");
        }

        private void CheckResume(bool pressed, bool held)
        {
            var shortcut = IsResumeShortcutDown();
            var shortcutPressed = shortcut && !_resumeShortcutWasDown;
            _resumeShortcutWasDown = shortcut;

            // Never start capturing mid-drag, including drags into this control.
            var hovered = (!held || _pointerOverControl || pressed)
                && _overlay.IsGlobalPointerInside(ControlRect());
            if (_pointerOverControl != hovered)
            {
                _pointerOverControl = hovered;
                _overlay.SetPointerRegionInteractive(hovered);
            }

            if (shortcutPressed || (hovered && pressed))
                Resume();
        }

        private static Rect ControlRect()
        {
            return DesktopResumeControl.Bounds(DesktopResumeControl.SafeArea(Screen.width, Screen.height));
        }

        protected void OnGUI()
        {
            if (IsPausedForDesktopInput
                && _resume.Draw(ControlRect(), ResumeLabel, ResumeFont, _pointerOverControl))
            {
                Resume();
            }
        }

        private void Resume()
        {
            _resumeFrame = Time.frameCount;
            // A native resume can happen before Unity delivers the R in Ctrl+Alt+R.
            // Suppress only retry, not the dialog or mouse, while focus settles.
            if (_resumeShortcutWasDown)
                _ignoreRetryUntil = Time.unscaledTime + 0.35f;
            Restore();
            _focus.AwaitActivation(Time.unscaledTime);
            ReadMousePress();
            ReadMouseDrag();
            if (_overlay != null)
            {
                _overlay.ResumeKeyboardControl();
            }

            Debug.Log("WindowStrike keyboard control resumed.");
        }

        private void Restore()
        {
            SetResumeShortcutActive(false);
            _pointerOverControl = false;
            if (_overlay != null)
            {
                _overlay.SetPointerRegionInteractive(false);
                _overlay.SetRegionOnly(false);
            }

            _presentation.Restore();
            Time.timeScale = _previousTimeScale;
            AudioListener.pause = _previousAudioPause;
            PausedByFocus = false;
            IsPausedForDesktopInput = false;
        }

        protected virtual void OnDisable()
        {
            if (IsPausedForDesktopInput)
            {
                Restore();
            }
        }
    }
}
