using System;
using System.Runtime.InteropServices;
using System.Threading;
using UnityEngine;
using UnityEngine.InputSystem;

namespace WindowStrike.RuntimeDesktop
{
    /// <summary>
    /// Esc toggles a permission-free manual pause from any macOS application.
    /// Accessibility adds automatic pause when an editable text control owns
    /// focus; ordinary desktop clicks and window drags keep combat running.
    /// </summary>
    [DefaultExecutionOrder(-950)]
    public sealed class MacOsKeyboardControlModeRuntime : DesktopKeyboardControlModeRuntimeBase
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
        private const uint DirectObject = 0x2D2D2D2D; // '----'
        private const uint HotKeyIdType = 0x686B6964; // 'hkid'
        private const int EventNotHandled = -9874;

        private bool _escapeWasDown;
        private uint _resumeMouseDownCount;
        private int _pendingEscapeHotKeyPresses;
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        private bool _escapeHotKeyAttempted;
        private bool _escapeHotKeyRegistered;
        private IntPtr _escapeHotKeyReference;
        private IntPtr _escapeEventHandlerReference;
        private EventHandlerDelegate _escapeEventHandler;
#endif

        protected override RuntimePlatform PlayerPlatform => RuntimePlatform.OSXPlayer;

        protected override void OnDisable()
        {
            UnregisterEscapeHotKey();
            base.OnDisable();
        }

        protected override bool IsEditableTextInputFocused()
        {
            return MacOsTextInputFocusDetector.IsEditableTextInputFocused();
        }

        protected override bool ReadMousePress()
        {
            var count = GetLeftMouseDownCount();
            var pressed = count != _resumeMouseDownCount;
            _resumeMouseDownCount = count;
            return pressed;
        }

        protected override bool WasEscapePressed()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            // Don't register a global key for a foreground-only simulator.
            if (!_escapeHotKeyAttempted)
            {
                _escapeHotKeyAttempted = true;
                RegisterEscapeHotKey();
                if (!MacOsTextInputFocusDetector.IsAuthorized())
                {
                    Debug.Log("WindowStrike: auto-pause needs Accessibility. Use Esc to pause manually.");
                }
            }

            if (_escapeHotKeyRegistered)
            {
                return Interlocked.Exchange(
                    ref _pendingEscapeHotKeyPresses,
                    0) > 0;
            }
#endif

            var escapeIsDown = IsKeyDown(KeyEscape);
            var pressed = !_escapeWasDown && (escapeIsDown || Input.GetKeyDown(KeyCode.Escape));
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
            if (GetEventParameter(
                    eventReference, DirectObject, HotKeyIdType, IntPtr.Zero,
                    (UIntPtr)Marshal.SizeOf<EventHotKeyId>(), IntPtr.Zero, out var hotKey) != 0
                || hotKey.Signature != EscapeHotKeySignature || hotKey.Id != EscapeHotKeyId)
            {
                return EventNotHandled;
            }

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

            _escapeHotKeyAttempted = false;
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

        protected override bool IsLeftMouseButtonDown()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            return CGEventSourceButtonState(
                CombinedSessionState,
                LeftMouseButton);
#else
            return false;
#endif
        }

        protected override bool IsResumeShortcutDown()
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

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        internal static bool ShortcutHeld(Key key) => key switch
        {
            Key.F8 => IsKeyDown(100),
            Key.F9 => IsKeyDown(101),
            Key.F10 => IsKeyDown(109),
            Key.P => IsKeyDown(35),
            Key.Enter => IsKeyDown(36),
            Key.NumpadEnter => IsKeyDown(76),
            Key.R => IsKeyDown(KeyR),
            _ => false
        };
#endif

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
        private static extern int GetEventParameter(
            IntPtr eventReference,
            uint name,
            uint type,
            IntPtr actualType,
            UIntPtr bufferSize,
            IntPtr actualSize,
            out EventHotKeyId value);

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
