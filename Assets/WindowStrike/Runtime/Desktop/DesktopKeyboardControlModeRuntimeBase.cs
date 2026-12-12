using UnityEngine;

namespace WindowStrike.RuntimeDesktop
{
    /// <summary>Owns the combat pause, presentation and resume target for both desktop players.</summary>
    public abstract class DesktopKeyboardControlModeRuntimeBase : MonoBehaviour
    {
        private const float FocusCheckSeconds = 0.1f;
        private readonly GamePresentationVisibility _presentation = new GamePresentationVisibility();
        private readonly DesktopResumeControl _resume = new DesktopResumeControl();
        private DesktopOverlayWindowRuntimeBase _overlay;
        private float _nextFocusCheck;
        private float _previousTimeScale;
        private bool _previousAudioPause;
        private bool _resumeShortcutWasDown;
        private bool _pointerOverControl;
        private static int _resumeFrame = -1;

        public bool IsPausedForDesktopInput { get; private set; }

        // The resume chord contains R. It must not also trigger a retry.
        internal static bool BlocksDialogInput =>
            GamePresentationVisibility.IsHidden || Time.frameCount == _resumeFrame;

        protected abstract RuntimePlatform PlayerPlatform { get; }
        protected abstract bool WasEscapePressed();
        protected abstract bool IsEditableTextInputFocused();
        protected abstract bool IsResumeShortcutDown();
        protected abstract bool IsLeftMouseButtonDown();
        protected abstract bool ReadMousePress();

        protected virtual void OnEnable()
        {
            if (Application.platform != PlayerPlatform)
            {
                enabled = false;
                return;
            }

            _overlay = GetComponent<DesktopOverlayWindowRuntimeBase>();
            _nextFocusCheck = Time.unscaledTime + 1f;
        }

        protected void Update()
        {
            if (_overlay == null || !_overlay.IsReady)
            {
                return;
            }

            if (WasEscapePressed())
            {
                if (IsPausedForDesktopInput)
                {
                    Resume();
                }
                else
                {
                    Pause(false);
                }

                return;
            }

            if (IsPausedForDesktopInput)
            {
                CheckResume();
                return;
            }

            if (Time.unscaledTime >= _nextFocusCheck && !_overlay.IsApplicationActive
                && !IsLeftMouseButtonDown())
            {
                _nextFocusCheck = Time.unscaledTime + FocusCheckSeconds;
                if (IsEditableTextInputFocused())
                {
                    Pause(true);
                }
            }
        }

        private void Pause(bool editing)
        {
            _previousTimeScale = Time.timeScale;
            _previousAudioPause = AudioListener.pause;
            IsPausedForDesktopInput = true;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            _presentation.Hide();
            _overlay.SetRegionOnly(true);
            _resumeShortcutWasDown = IsResumeShortcutDown();
            ReadMousePress(); // Discard the click that put focus in an editor.
            Debug.Log(editing
                ? "WindowStrike paused because an editable text control owns focus."
                : "WindowStrike paused manually with Esc.");
        }

        private void CheckResume()
        {
            var shortcut = IsResumeShortcutDown();
            var shortcutPressed = shortcut && !_resumeShortcutWasDown;
            _resumeShortcutWasDown = shortcut;

            // Sample on every frame so dragging into the button does not count as a click.
            var pressed = ReadMousePress();
            var hovered = _overlay.IsGlobalPointerInside(ControlRect());
            if (_pointerOverControl != hovered)
            {
                _pointerOverControl = hovered;
                _overlay.SetPointerRegionInteractive(hovered);
            }

            if (shortcutPressed || (hovered && pressed))
            {
                Resume();
            }
        }

        private static Rect ControlRect()
        {
            return DesktopResumeControl.Bounds(DesktopResumeControl.SafeArea(Screen.width, Screen.height));
        }

        protected void OnGUI()
        {
            if (IsPausedForDesktopInput
                && _resume.Draw(ControlRect(), "CONTINUE GAME  [ESC]", hovered: _pointerOverControl))
            {
                Resume();
            }
        }

        private void Resume()
        {
            _resumeFrame = Time.frameCount;
            _nextFocusCheck = Time.unscaledTime + 0.5f;
            Restore();
            if (_overlay != null)
            {
                _overlay.ResumeKeyboardControl();
            }

            Debug.Log("WindowStrike keyboard control resumed.");
        }

        private void Restore()
        {
            _pointerOverControl = false;
            if (_overlay != null)
            {
                _overlay.SetPointerRegionInteractive(false);
                _overlay.SetRegionOnly(false);
            }

            _presentation.Restore();
            Time.timeScale = _previousTimeScale;
            AudioListener.pause = _previousAudioPause;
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
