using UnityEngine;
using WindowStrike.RuntimeDesktop;

namespace ChildhoodForge
{
    /// <summary>
    /// Single owner of focused shortcuts, pause and the resume target. The
    /// desktop profile adds this to the same persistent host as the overlay.
    /// </summary>
    [DefaultExecutionOrder(-950)]
    [DisallowMultipleComponent]
    public sealed class OverlayKeyboardFocus : MonoBehaviour
    {
        public static OverlayKeyboardFocus Instance { get; private set; }

        public bool PauseOnFocusLoss = true;
        public KeyCode PauseKey = KeyCode.Escape;
        public KeyCode QuitKey = KeyCode.F10;
        public string ResumeLabel = "Resume";
        public string RefocusLabel = "Take control";
        public Font ResumeFont;

        public bool HasKeyboardFocus { get; private set; }
        public bool ManualPause { get; private set; }
        public bool PausedByFocus => PauseOnFocusLoss && !HasKeyboardFocus;
        public bool IsPaused { get; private set; }

        private DesktopOverlayWindowRuntimeBase _overlay;
        private ForgeDiagnostics _diagnostics;
        // A live simulation still needs a way back to a click-through window.
        private bool NeedsControl => IsPaused || !HasKeyboardFocus;
        private bool _interactive;
        private float _savedTimeScale;
        private bool _savedAudioPause;
        private readonly DesktopResumeControl _resumeControl = new DesktopResumeControl();

        private void OnEnable()
        {
            if (Instance != null && Instance != this)
            {
                enabled = false;
                return;
            }

            Instance = this;
            DesktopActionInput.Reset();
            _diagnostics = ForgeDiagnostics.Start();
            RefreshFocus();
        }

        private void OnDisable()
        {
            if (Instance != this)
            {
                return;
            }

            SetStripInteractive(false);
            if (_overlay != null)
            {
                _overlay.SetRegionOnly(false);
            }
            SetPaused(false);
            ManualPause = false;
            _diagnostics?.Dispose();
            _diagnostics = null;
            DesktopActionInput.Reset();
            Instance = null;
        }

        public void SetManualPause(bool paused)
        {
            ManualPause = paused;
            SetPaused(isActiveAndEnabled && (ManualPause || PausedByFocus));
        }

        internal void RecordInput(bool unity, bool native) => _diagnostics?.RecordInput(unity, native);

        private void Update()
        {
            RefreshFocus();
            if (HasKeyboardFocus)
            {
                if (DesktopActionInput.ShortcutPressed(QuitKey))
                {
                    SetStripInteractive(false);
                    Application.Quit();
                    return;
                }

                if (DesktopActionInput.ShortcutPressed(PauseKey))
                {
                    SetManualPause(!ManualPause);
                }
            }

            if (_overlay != null)
            {
                _overlay.SetRegionOnly(NeedsControl);
            }
            SetStripInteractive(NeedsControl && _overlay != null && _overlay.IsReady
                && _overlay.IsGlobalPointerInside(ResumeRect()));
            if (_interactive && Input.GetMouseButtonDown(0))
            {
                Resume();
            }

            _diagnostics?.Tick(HasKeyboardFocus, ManualPause, PausedByFocus);
        }

        private void RefreshFocus()
        {
            // F8 can add the native backend after starting in simulation.
            if (_overlay == null)
            {
                _interactive = false;
                TryGetComponent(out _overlay);
            }

            var focused = _overlay != null && _overlay.IsReady
                ? _overlay.IsApplicationActive
                : Application.isFocused;
            if (HasKeyboardFocus != focused)
            {
                HasKeyboardFocus = focused;
                DesktopActionInput.Reset();
            }

            SetPaused(ManualPause || PausedByFocus);
        }

        private void SetPaused(bool paused)
        {
            if (IsPaused == paused)
            {
                return;
            }

            IsPaused = paused;
            DesktopActionInput.Reset();
            if (paused)
            {
                _savedTimeScale = Time.timeScale;
                _savedAudioPause = AudioListener.pause;
                Time.timeScale = 0f;
                AudioListener.pause = true;
            }
            else
            {
                SetStripInteractive(false);
                Time.timeScale = _savedTimeScale;
                AudioListener.pause = _savedAudioPause;
            }
        }

        private void SetStripInteractive(bool interactive)
        {
            if (_interactive == interactive)
            {
                return;
            }

            _interactive = interactive;
            if (_overlay != null && _overlay.IsReady)
            {
                _overlay.SetPointerRegionInteractive(interactive);
            }
        }

        private void Resume()
        {
            SetStripInteractive(false);
            if (_overlay != null)
            {
                _overlay.SetRegionOnly(false);
            }
            if (!HasKeyboardFocus && _overlay != null && _overlay.IsReady)
            {
                _overlay.ResumeKeyboardControl();
            }

            ManualPause = false;
            RefreshFocus();
        }

        // Both OnGUI and native hit testing use top-left render pixels.
        private static Rect ResumeRect()
        {
            return DesktopResumeControl.Bounds(
                DesktopResumeControl.SafeArea(Screen.width, Screen.height));
        }

        private void OnGUI()
        {
            if (!NeedsControl)
            {
                return;
            }

            var label = IsPaused ? ResumeLabel : RefocusLabel;
            if (string.IsNullOrWhiteSpace(label))
            {
                label = IsPaused ? "Resume" : "Take control";
            }
            if (_resumeControl.Draw(ResumeRect(), label, ResumeFont, _interactive))
            {
                Resume();
            }
        }
    }
}
