using System;
using System.Runtime.InteropServices;
using System.Threading;
using UnityEngine;

namespace WindowStrike.RuntimeDesktop
{
    /// <summary>Native mouse state and pause/resume hotkeys for macOS.</summary>
    [DefaultExecutionOrder(-950)]
    public class MacOsKeyboardControlModeRuntime : DesktopKeyboardControlModeRuntimeBase
    {
        private const string ApplicationServices =
            "/System/Library/Frameworks/ApplicationServices.framework/ApplicationServices";
        private const string Carbon =
            "/System/Library/Frameworks/Carbon.framework/Carbon";
        private const int CombinedSessionState = 0;
        private const uint EventClassKeyboard = 0x6B657962;
        private const uint EventHotKeyPressed = 5;
        private const uint HotKeySignature = 0x57534543;
        private const uint EscapeHotKeyId = 1;
        private const uint ResumeHotKeyId = 2;
        private const uint ControlOption = (1u << 12) | (1u << 11);
        private const int LeftMouseDraggedEventType = 6;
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
        private uint _leftMouseDownCount;
        private int _pendingEscapeHotKeyPresses;
        private int _pendingResumeHotKeyPresses;
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        private uint _leftMouseDragCount;
        private IntPtr _resumeHotKeyReference;
        private bool _escapeHotKeyAttempted;
        private bool _escapeHotKeyRegistered;
        private IntPtr _escapeHotKeyReference;
        private IntPtr _hotKeyEventHandlerReference;
        private EventHandlerDelegate _hotKeyEventHandler;
#endif

        protected override RuntimePlatform PlayerPlatform => RuntimePlatform.OSXPlayer;

        protected override void OnDisable()
        {
            base.OnDisable();
            UnregisterEscapeHotKey();
        }

        protected override bool ReadMouseDrag()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            var count = CGEventSourceCounterForEventType(CombinedSessionState, LeftMouseDraggedEventType);
            var dragged = count != _leftMouseDragCount;
            _leftMouseDragCount = count;
            return dragged;
#else
            return false;
#endif
        }

        protected override bool ReadMousePress()
        {
            var count = GetLeftMouseDownCount();
            var pressed = count != _leftMouseDownCount;
            _leftMouseDownCount = count;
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

            _hotKeyEventHandler = HandleControlHotKeyEvent;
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
                _hotKeyEventHandler,
                (uint)eventTypes.Length,
                eventTypes,
                IntPtr.Zero,
                out _hotKeyEventHandlerReference);
            if (installStatus != 0)
            {
                _hotKeyEventHandler = null;
                Debug.LogWarning(
                    $"WindowStrike could not install the Esc event handler " +
                    $"(status {installStatus}); key-state polling remains active.");
                return;
            }

            var hotKeyId = new EventHotKeyId
            {
                Signature = HotKeySignature,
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
                // Keep the shared handler for the independent resume chord.
                _escapeHotKeyReference = IntPtr.Zero;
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

        private int HandleControlHotKeyEvent(
            IntPtr nextHandler,
            IntPtr eventReference,
            IntPtr userData)
        {
            if (GetEventParameter(
                    eventReference, DirectObject, HotKeyIdType, IntPtr.Zero,
                    (UIntPtr)Marshal.SizeOf<EventHotKeyId>(), IntPtr.Zero, out var hotKey) != 0
                || hotKey.Signature != HotKeySignature)
            {
                return EventNotHandled;
            }

            if (hotKey.Id == EscapeHotKeyId)
                Interlocked.Increment(ref _pendingEscapeHotKeyPresses);
            else if (hotKey.Id == ResumeHotKeyId)
                Interlocked.Increment(ref _pendingResumeHotKeyPresses);
            else
                return EventNotHandled;
            return 0;
        }

        // Reserve only the explicit chord, and only while the control is visible.
        protected override void SetResumeShortcutActive(bool active)
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            if (!active)
            {
                if (_resumeHotKeyReference != IntPtr.Zero)
                    UnregisterEventHotKey(_resumeHotKeyReference);
                _resumeHotKeyReference = IntPtr.Zero;
                Interlocked.Exchange(ref _pendingResumeHotKeyPresses, 0);
                return;
            }

            if (_resumeHotKeyReference != IntPtr.Zero || _hotKeyEventHandlerReference == IntPtr.Zero)
                return;

            var id = new EventHotKeyId { Signature = HotKeySignature, Id = ResumeHotKeyId };
            if (RegisterEventHotKey(KeyR, ControlOption, id, GetApplicationEventTarget(), 0u,
                    out _resumeHotKeyReference) != 0)
            {
                _resumeHotKeyReference = IntPtr.Zero;
                Debug.LogWarning("WindowStrike: Control+Option+R unavailable; using key state.");
            }
#endif
        }

        private void UnregisterEscapeHotKey()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            if (_escapeHotKeyReference != IntPtr.Zero)
            {
                UnregisterEventHotKey(_escapeHotKeyReference);
                _escapeHotKeyReference = IntPtr.Zero;
            }

            if (_hotKeyEventHandlerReference != IntPtr.Zero)
            {
                RemoveEventHandler(_hotKeyEventHandlerReference);
                _hotKeyEventHandlerReference = IntPtr.Zero;
            }

            _escapeHotKeyAttempted = false;
            _escapeHotKeyRegistered = false;
            _hotKeyEventHandler = null;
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

        protected override Vector2Int PointerPosition() => MacOsOverlayWindowRuntime.PointerPosition();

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
            if (_resumeHotKeyReference != IntPtr.Zero)
                return Interlocked.Exchange(ref _pendingResumeHotKeyPresses, 0) > 0;

            var controlIsDown = IsKeyDown(KeyLeftControl)
                || IsKeyDown(KeyRightControl);
            var optionIsDown = IsKeyDown(KeyLeftOption)
                || IsKeyDown(KeyRightOption);
            return controlIsDown && optionIsDown && IsKeyDown(KeyR);
#else
            return false;
#endif
        }

        internal static bool IsKeyDown(ushort keyCode)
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
