using System.Runtime.InteropServices;
using UnityEngine;

namespace WindowStrike.RuntimeDesktop
{
    /// <summary>
    /// Esc toggles manual pause from any Windows application. Editable-control
    /// focus also pauses automatically, while ordinary interactions keep combat
    /// running.
    /// </summary>
    [DefaultExecutionOrder(-950)]
    public sealed class WindowsKeyboardControlModeRuntime : MonoBehaviour
    {
        private const int VkLeftMouseButton = 0x01;
        private const int VkEscape = 0x1B;
        private const int VkControl = 0x11;
        private const int VkAlt = 0x12;
        private const int VkR = 0x52;
        private const float FocusDetectionArmDelaySeconds = 1f;
        private const float TextInputCheckIntervalSeconds = 0.1f;
        private const float ControlWidth = 196f;
        private const float ControlHeight = 58f;
        private const float ControlRightMargin = 12f;

        private readonly GamePresentationVisibility _presentation =
            new GamePresentationVisibility();
        private WindowsOverlayWindowRuntime _overlay;
        private float _focusDetectionArmedAt;
        private float _nextTextInputCheckAt;
        private float _timeScaleBeforePause = 1f;
        private bool _audioWasPaused;
        private bool _escapeWasDown;
        private bool _pointerOverControl;
        private bool _resumeShortcutWasDown;
        private bool _leftMouseWasDown;

        public bool IsPausedForDesktopInput { get; private set; }

        private void Awake()
        {
            _overlay = GetComponent<WindowsOverlayWindowRuntime>();
            _focusDetectionArmedAt = Time.realtimeSinceStartup
                + FocusDetectionArmDelaySeconds;
        }

        private void Update()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (_overlay == null || !_overlay.IsReady)
            {
                return;
            }

            if (WasEscapePressed())
            {
                if (IsPausedForDesktopInput)
                {
                    ResumeKeyboardControl();
                }
                else
                {
                    PauseForDesktopInput(false);
                }

                return;
            }

            if (!IsPausedForDesktopInput)
            {
                if (Time.realtimeSinceStartup >= _focusDetectionArmedAt
                    && Time.realtimeSinceStartup >= _nextTextInputCheckAt
                    && !_overlay.IsApplicationActive
                    && !IsKeyDown(VkLeftMouseButton))
                {
                    _nextTextInputCheckAt = Time.realtimeSinceStartup
                        + TextInputCheckIntervalSeconds;
                    if (WindowsTextInputFocusDetector.IsEditableTextInputFocused())
                    {
                        PauseForDesktopInput(true);
                    }
                }

                return;
            }

            var resumeShortcutIsDown = IsResumeShortcutDown();
            if (resumeShortcutIsDown && !_resumeShortcutWasDown)
            {
                ResumeKeyboardControl();
                return;
            }

            _resumeShortcutWasDown = resumeShortcutIsDown;

            var pointerOverControl = _overlay.IsGlobalPointerInside(GetControlRect());
            if (pointerOverControl != _pointerOverControl)
            {
                _pointerOverControl = pointerOverControl;
                _overlay.SetPointerRegionInteractive(pointerOverControl);
            }

            var leftMouseIsDown = IsKeyDown(VkLeftMouseButton);
            if (pointerOverControl && leftMouseIsDown && !_leftMouseWasDown)
            {
                ResumeKeyboardControl();
                return;
            }

            _leftMouseWasDown = leftMouseIsDown;
#endif
        }

        private void OnGUI()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (!IsPausedForDesktopInput)
            {
                return;
            }

            var rect = GetControlRect();
            GUI.Box(rect, GUIContent.none);
            if (GUI.Button(
                    new Rect(
                        rect.x + 7f,
                        rect.y + 7f,
                        rect.width - 14f,
                        rect.height - 14f),
                    "CONTINUE GAME"))
            {
                ResumeKeyboardControl();
            }
#endif
        }

        private static Rect GetControlRect()
        {
            return new Rect(
                Mathf.Max(8f, Screen.width - ControlWidth - ControlRightMargin),
                Mathf.Max(80f, (Screen.height - ControlHeight) * 0.5f),
                ControlWidth,
                ControlHeight);
        }

        private void PauseForDesktopInput(bool causedByEditableTextFocus)
        {
            if (IsPausedForDesktopInput)
            {
                return;
            }

            IsPausedForDesktopInput = true;
            _presentation.Hide();
            _timeScaleBeforePause = Time.timeScale;
            _audioWasPaused = AudioListener.pause;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            _leftMouseWasDown = IsKeyDown(VkLeftMouseButton);
            _resumeShortcutWasDown = IsResumeShortcutDown();
            _escapeWasDown = IsKeyDown(VkEscape);
            Debug.Log(causedByEditableTextFocus
                ? "WindowStrike paused because an editable Windows control owns focus."
                : "WindowStrike paused manually with Esc.");
        }

        private void ResumeKeyboardControl()
        {
            if (!IsPausedForDesktopInput)
            {
                return;
            }

            _pointerOverControl = false;
            _overlay.SetPointerRegionInteractive(false);
            _overlay.ResumeKeyboardControl();
            _presentation.Restore();
            Time.timeScale = _timeScaleBeforePause;
            AudioListener.pause = _audioWasPaused;
            IsPausedForDesktopInput = false;
            _resumeShortcutWasDown = false;
            _escapeWasDown = IsKeyDown(VkEscape);
            _leftMouseWasDown = false;
            _focusDetectionArmedAt = Time.realtimeSinceStartup + 0.5f;
            Debug.Log("WindowStrike Windows keyboard control resumed.");
        }

        private void OnDestroy()
        {
            if (!IsPausedForDesktopInput)
            {
                return;
            }

            _overlay?.SetPointerRegionInteractive(false);
            _presentation.Restore();
            Time.timeScale = _timeScaleBeforePause;
            AudioListener.pause = _audioWasPaused;
            IsPausedForDesktopInput = false;
        }

        private static bool IsResumeShortcutDown()
        {
            return IsKeyDown(VkControl)
                && IsKeyDown(VkAlt)
                && IsKeyDown(VkR);
        }

        private bool WasEscapePressed()
        {
            var state = GetAsyncKeyState(VkEscape);
            var isDown = (state & 0x8000) != 0;
            var wasPressedSinceLastCheck = (state & 0x0001) != 0;
            var pressed = Input.GetKeyDown(KeyCode.Escape)
                || wasPressedSinceLastCheck
                || (isDown && !_escapeWasDown);
            _escapeWasDown = isDown;
            return pressed;
        }

        private static bool IsKeyDown(int virtualKey)
        {
            return (GetAsyncKeyState(virtualKey) & 0x8000) != 0;
        }

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int virtualKey);
    }
}
