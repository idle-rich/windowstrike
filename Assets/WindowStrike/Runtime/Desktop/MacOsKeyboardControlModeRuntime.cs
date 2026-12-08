using System;
using System.Runtime.InteropServices;
using System.Threading;
using UnityEngine;

namespace WindowStrike.RuntimeDesktop
{
    /// <summary>
    /// Esc toggles a permission-free manual pause from any macOS application.
    /// Accessibility adds automatic pause when an editable text control owns
    /// focus; ordinary desktop clicks and window drags keep combat running.
    /// </summary>
    [DefaultExecutionOrder(-950)]
    public sealed class MacOsKeyboardControlModeRuntime : MonoBehaviour
    {
        private const string ApplicationServices =
            "/System/Library/Frameworks/ApplicationServices.framework/ApplicationServices";
        private const string Carbon =
            "/System/Library/Frameworks/Carbon.framework/Carbon";
        private const int CombinedSessionState = 0;
        private const uint EventClassKeyboard = 0x6B657962;
        private const uint EventHotKeyPressed = 5;
        private const uint EscapeHotKeySignature = 0x57534543;
        private const uint EscapeHotKeyId = 1;
        private const int LeftMouseButton = 0;
        private const int LeftMouseDownEventType = 1;
        private const ushort KeyEscape = 53;
        private const ushort KeyR = 15;
        private const ushort KeyLeftOption = 58;
        private const ushort KeyLeftControl = 59;
        private const ushort KeyRightOption = 61;
        private const ushort KeyRightControl = 62;
        private const float FocusDetectionArmDelaySeconds = 1f;
        private const float TextInputCheckIntervalSeconds = 0.1f;
        private const float ControlWidth = 196f;
        private const float ControlHeight = 58f;
        private const float ControlRightMargin = 12f;

        private MacOsOverlayWindowRuntime _overlay;
        private readonly GamePresentationVisibility _presentation =
            new GamePresentationVisibility();
        private float _focusDetectionArmedAt;
        private float _nextTextInputCheckAt;
        private float _timeScaleBeforePause = 1f;
        private bool _audioWasPaused;
        private bool _escapeWasDown;
        private bool _pointerOverControl;
        private bool _resumeShortcutWasDown;
        private uint _resumeMouseDownCount;
        private int _pendingEscapeHotKeyPresses;
        private bool _escapeHotKeyRegistered;
        private IntPtr _escapeHotKeyReference;
        private IntPtr _escapeEventHandlerReference;
        private EventHandlerDelegate _escapeEventHandler;

        public bool IsPausedForDesktopInput { get; private set; }

        private void Awake()
        {
            _overlay = GetComponent<MacOsOverlayWindowRuntime>();
            _focusDetectionArmedAt = Time.realtimeSinceStartup
                + FocusDetectionArmDelaySeconds;
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            RegisterEscapeHotKey();
            if (!MacOsTextInputFocusDetector.RequestAuthorizationIfNeeded())
            {
                Debug.LogWarning(
                    "WindowStrike needs macOS Accessibility permission to " +
                    "auto-pause on editable text controls. Manual Esc pause " +
                    "and resume remains available without this permission.");
            }
#endif
        }

        private void Update()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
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
                    && !IsLeftMouseButtonDown())
                {
                    _nextTextInputCheckAt = Time.realtimeSinceStartup
                        + TextInputCheckIntervalSeconds;
                    if (MacOsTextInputFocusDetector.IsEditableTextInputFocused())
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

            var resumeMouseDownCount = GetLeftMouseDownCount();
            if (pointerOverControl
                && resumeMouseDownCount != _resumeMouseDownCount)
            {
                ResumeKeyboardControl();
                return;
            }

            _resumeMouseDownCount = resumeMouseDownCount;
#endif
        }

        private void OnGUI()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            if (!IsPausedForDesktopInput)
            {
                return;
            }

            var rect = GetControlRect();
            GUI.Box(rect, GUIContent.none);
            if (GUI.Button(
                    new Rect(rect.x + 7f, rect.y + 7f, rect.width - 14f, rect.height - 14f),
                    "CONTINUE GAME"))
            {
                ResumeKeyboardControl();
            }
#endif
        }

        private Rect GetControlRect()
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
            _resumeMouseDownCount = GetLeftMouseDownCount();
            _resumeShortcutWasDown = IsResumeShortcutDown();
            _escapeWasDown = IsKeyDown(KeyEscape);
            Debug.Log(causedByEditableTextFocus
                ? "WindowStrike paused because an editable macOS text control owns focus."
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
            _escapeWasDown = IsKeyDown(KeyEscape);
            _focusDetectionArmedAt = Time.realtimeSinceStartup + 0.5f;
            Debug.Log("WindowStrike keyboard control resumed.");
        }

        private void OnDestroy()
        {
            UnregisterEscapeHotKey();
            if (IsPausedForDesktopInput)
            {
                _overlay?.SetPointerRegionInteractive(false);
                _presentation.Restore();
                Time.timeScale = _timeScaleBeforePause;
                AudioListener.pause = _audioWasPaused;
                IsPausedForDesktopInput = false;
            }
        }

        private bool WasEscapePressed()
        {
            if (_escapeHotKeyRegistered)
            {
                return Interlocked.Exchange(
                    ref _pendingEscapeHotKeyPresses,
                    0) > 0;
            }

            var escapeIsDown = IsKeyDown(KeyEscape);
            var pressed = Input.GetKeyDown(KeyCode.Escape)
                || (escapeIsDown && !_escapeWasDown);
            _escapeWasDown = escapeIsDown;
            return pressed;
        }

        private void RegisterEscapeHotKey()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            var target = GetApplicationEventTarget();
            if (target == IntPtr.Zero)
            {
                Debug.LogWarning(
                    "WindowStrike could not obtain the macOS application event target; " +
                    "Esc will use key-state polling.");
                return;
            }

            _escapeEventHandler = HandleEscapeHotKeyEvent;
            var eventTypes = new[]
            {
                new EventTypeSpec
                {
                    EventClass = EventClassKeyboard,
                    EventKind = EventHotKeyPressed
                }
            };
            var installStatus = InstallEventHandler(
                target,
                _escapeEventHandler,
                (uint)eventTypes.Length,
                eventTypes,
                IntPtr.Zero,
                out _escapeEventHandlerReference);
            if (installStatus != 0)
            {
                _escapeEventHandler = null;
                Debug.LogWarning(
                    $"WindowStrike could not install the Esc event handler " +
                    $"(status {installStatus}); key-state polling remains active.");
                return;
            }

            var hotKeyId = new EventHotKeyId
            {
                Signature = EscapeHotKeySignature,
                Id = EscapeHotKeyId
            };
            var registerStatus = RegisterEventHotKey(
                KeyEscape,
                0u,
                hotKeyId,
                target,
                0u,
                out _escapeHotKeyReference);
            if (registerStatus != 0)
            {
                RemoveEventHandler(_escapeEventHandlerReference);
                _escapeEventHandlerReference = IntPtr.Zero;
                _escapeEventHandler = null;
                Debug.LogWarning(
                    $"WindowStrike could not register Esc as a macOS hotkey " +
                    $"(status {registerStatus}); key-state polling remains active.");
                return;
            }

            _escapeHotKeyRegistered = true;
            Debug.Log(
                "WindowStrike registered Esc as a permission-free macOS pause hotkey.");
#endif
        }

        private int HandleEscapeHotKeyEvent(
            IntPtr nextHandler,
            IntPtr eventReference,
            IntPtr userData)
        {
            Interlocked.Increment(ref _pendingEscapeHotKeyPresses);
            return 0;
        }

        private void UnregisterEscapeHotKey()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            if (_escapeHotKeyReference != IntPtr.Zero)
            {
                UnregisterEventHotKey(_escapeHotKeyReference);
                _escapeHotKeyReference = IntPtr.Zero;
            }

            if (_escapeEventHandlerReference != IntPtr.Zero)
            {
                RemoveEventHandler(_escapeEventHandlerReference);
                _escapeEventHandlerReference = IntPtr.Zero;
            }

            _escapeHotKeyRegistered = false;
            _escapeEventHandler = null;
            Interlocked.Exchange(ref _pendingEscapeHotKeyPresses, 0);
#endif
        }

        private static uint GetLeftMouseDownCount()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            return CGEventSourceCounterForEventType(
                CombinedSessionState,
                LeftMouseDownEventType);
#else
            return 0u;
#endif
        }

        private static bool IsLeftMouseButtonDown()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            return CGEventSourceButtonState(
                CombinedSessionState,
                LeftMouseButton);
#else
            return false;
#endif
        }

        private static bool IsResumeShortcutDown()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            var controlIsDown = IsKeyDown(KeyLeftControl)
                || IsKeyDown(KeyRightControl);
            var optionIsDown = IsKeyDown(KeyLeftOption)
                || IsKeyDown(KeyRightOption);
            return controlIsDown && optionIsDown && IsKeyDown(KeyR);
#else
            return false;
#endif
        }

        private static bool IsKeyDown(ushort keyCode)
        {
            return CGEventSourceKeyState(CombinedSessionState, keyCode);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct EventTypeSpec
        {
            public uint EventClass;
            public uint EventKind;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct EventHotKeyId
        {
            public uint Signature;
            public uint Id;
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int EventHandlerDelegate(
            IntPtr nextHandler,
            IntPtr eventReference,
            IntPtr userData);

        [DllImport(Carbon)]
        private static extern IntPtr GetApplicationEventTarget();

        [DllImport(Carbon)]
        private static extern int InstallEventHandler(
            IntPtr target,
            EventHandlerDelegate handler,
            uint eventTypeCount,
            [In] EventTypeSpec[] eventTypes,
            IntPtr userData,
            out IntPtr eventHandlerReference);

        [DllImport(Carbon)]
        private static extern int RemoveEventHandler(
            IntPtr eventHandlerReference);

        [DllImport(Carbon)]
        private static extern int RegisterEventHotKey(
            uint hotKeyCode,
            uint hotKeyModifiers,
            EventHotKeyId hotKeyId,
            IntPtr target,
            uint options,
            out IntPtr hotKeyReference);

        [DllImport(Carbon)]
        private static extern int UnregisterEventHotKey(
            IntPtr hotKeyReference);

        [DllImport(ApplicationServices)]
        private static extern uint CGEventSourceCounterForEventType(
            int stateId,
            int eventType);

        [DllImport(ApplicationServices)]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool CGEventSourceButtonState(
            int stateId,
            int button);

        [DllImport(ApplicationServices)]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool CGEventSourceKeyState(
            int stateId,
            ushort keyCode);
    }
}
