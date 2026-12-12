using System;
using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;

namespace WindowStrike.RuntimeDesktop
{
    /// <summary>
    /// Converts the Unity Windows player HWND into a transparent, topmost and
    /// normally click-through desktop overlay.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class WindowsOverlayWindowRuntime : DesktopOverlayWindowRuntimeBase
    {
        private const int GwlStyle = -16;
        private const int GwlExStyle = -20;
        private const long WsPopup = unchecked((long)0x80000000);
        private const long WsVisible = 0x10000000;
        private const long WsExTransparent = 0x00000020;
        private const long WsExToolWindow = 0x00000080;
        private const long WsExLayered = 0x00080000;
        private const long WsExAppWindow = 0x00040000;
        private const long WsExNoActivate = 0x08000000;
        private const uint SwpNoActivate = 0x0010;
        private const uint SwpFrameChanged = 0x0020;
        private const uint SwpShowWindow = 0x0040;
        private const uint SwpNoSize = 0x0001;
        private const uint SwpNoMove = 0x0002;
        private const uint SwpNoZOrder = 0x0004;
        private const int SwShow = 5;
        private const uint GwOwner = 4;
        private const int SmCxScreen = 0;
        private const int SmCyScreen = 1;
        private const float OverlayRefreshIntervalSeconds = 1f;
        private static readonly IntPtr HwndTopmost = new IntPtr(-1);

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;

            public int Width => Right - Left;

            public int Height => Bottom - Top;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativePoint
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Margins
        {
            public int Left;
            public int Right;
            public int Top;
            public int Bottom;
        }

        private delegate bool EnumWindowsCallback(IntPtr window, IntPtr parameter);

        private IntPtr _window;
        private NativeRect _originalBounds;
        private long _originalStyle;
        private long _originalExStyle;
        private bool _hasOriginalWindowState;
        private bool _clickThrough = true;
        private bool _pointerRegionInteractive;
        private bool _hasLoggedStyleError;
        private float _nextOverlayRefreshAt;

        public bool ClickThrough => _clickThrough;

        public override bool IsReady => _window != IntPtr.Zero;

        public override bool IsApplicationActive
        {
            get
            {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                if (_window == IntPtr.Zero)
                {
                    return false;
                }

                var foreground = GetForegroundWindow();
                if (foreground == _window)
                {
                    return true;
                }

                GetWindowThreadProcessId(foreground, out var processId);
                return processId == (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
#else
                return false;
#endif
            }
        }

        private IEnumerator Start()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            yield return null;
            yield return new WaitForEndOfFrame();

            for (var attempt = 0; attempt < 120 && _window == IntPtr.Zero; attempt++)
            {
                _window = FindUnityPlayerWindow();
                if (_window == IntPtr.Zero)
                {
                    yield return null;
                }
            }

            if (_window == IntPtr.Zero)
            {
                Debug.LogError("Could not locate Unity's Windows HWND for overlay mode.");
                yield break;
            }

            CaptureOriginalWindowState();
            ConfigureOverlayWindow();
#else
            yield break;
#endif
        }

        private void Update()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (_window != IntPtr.Zero
                && Time.realtimeSinceStartup >= _nextOverlayRefreshAt)
            {
                ApplyOverlayWindowState();
                _nextOverlayRefreshAt = Time.realtimeSinceStartup
                    + OverlayRefreshIntervalSeconds;
            }

            if (!RegionOnly && Input.GetKeyDown(KeyCode.F9))
            {
                SetClickThrough(!_clickThrough);
            }
#endif
        }

        public override void SetInteractionRequired(bool required)
        {
            SetClickThrough(!required);
        }

        public void SetClickThrough(bool clickThrough)
        {
            _clickThrough = clickThrough;
            ApplyMousePassthrough();
            if (!clickThrough)
            {
                ActivateGameWindow();
            }
        }

        public override void SetPointerRegionInteractive(bool interactive)
        {
            if (_pointerRegionInteractive == interactive)
            {
                return;
            }

            _pointerRegionInteractive = interactive;
            ApplyMousePassthrough();
        }

        public override void ResumeKeyboardControl()
        {
            var previousClickThrough = _clickThrough;
            _pointerRegionInteractive = false;
            _clickThrough = false;
            ApplyMousePassthrough();
            ActivateGameWindow();
            _clickThrough = previousClickThrough;
            ApplyMousePassthrough();
        }

        public override bool IsGlobalPointerInside(Rect unityTopLeftRect)
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (!GetCursorPos(out var pointer))
            {
                return false;
            }

            var nativeWidth = Math.Max(1, GetSystemMetrics(SmCxScreen));
            var nativeHeight = Math.Max(1, GetSystemMetrics(SmCyScreen));
            if (pointer.X < 0
                || pointer.Y < 0
                || pointer.X >= nativeWidth
                || pointer.Y >= nativeHeight)
            {
                return false;
            }

            var unityPoint = new Vector2(
                pointer.X * Screen.width / (float)nativeWidth,
                pointer.Y * Screen.height / (float)nativeHeight);
            return unityTopLeftRect.Contains(unityPoint);
#else
            return false;
#endif
        }

        private void CaptureOriginalWindowState()
        {
            _originalStyle = ReadWindowLong(_window, GwlStyle);
            _originalExStyle = ReadWindowLong(_window, GwlExStyle);
            _hasOriginalWindowState = GetWindowRect(_window, out _originalBounds);
        }

        private void ConfigureOverlayWindow()
        {
            ApplyOverlayWindowState();
            _nextOverlayRefreshAt = Time.realtimeSinceStartup
                + OverlayRefreshIntervalSeconds;
            Debug.Log(
                $"WindowStrike Windows overlay configured: " +
                $"{GetSystemMetrics(SmCxScreen)}x{GetSystemMetrics(SmCyScreen)}, " +
                $"click-through={_clickThrough}.");
        }

        private void ApplyOverlayWindowState()
        {
            if (_window == IntPtr.Zero)
            {
                return;
            }

            SetWindowLongChecked(_window, GwlStyle, WsPopup | WsVisible);
            ApplyMousePassthrough();

            var margins = new Margins
            {
                Left = -1,
                Right = -1,
                Top = -1,
                Bottom = -1
            };
            var result = DwmExtendFrameIntoClientArea(_window, ref margins);
            if (result != 0)
            {
                Debug.LogWarning(
                    $"DwmExtendFrameIntoClientArea failed with HRESULT 0x{result:X8}.");
            }

            SetWindowPos(
                _window,
                HwndTopmost,
                0,
                0,
                Math.Max(1, GetSystemMetrics(SmCxScreen)),
                Math.Max(1, GetSystemMetrics(SmCyScreen)),
                SwpNoActivate | SwpFrameChanged | SwpShowWindow);
        }

        protected override void ApplyMousePassthrough()
        {
            if (_window == IntPtr.Zero)
            {
                return;
            }

            var exStyle = ReadWindowLong(_window, GwlExStyle);
            exStyle |= WsExLayered | WsExToolWindow;
            exStyle &= ~WsExAppWindow;
            if ((_clickThrough || RegionOnly) && !_pointerRegionInteractive)
            {
                exStyle |= WsExTransparent | WsExNoActivate;
            }
            else
            {
                exStyle &= ~WsExTransparent;
                exStyle &= ~WsExNoActivate;
            }

            SetWindowLongChecked(_window, GwlExStyle, exStyle);

            // WS_EX_LAYERED and WS_EX_TRANSPARENT changes are not guaranteed to
            // affect hit-testing until the non-client frame is recalculated.
            SetWindowPos(
                _window,
                IntPtr.Zero,
                0,
                0,
                0,
                0,
                SwpNoMove | SwpNoSize | SwpNoZOrder | SwpNoActivate
                    | SwpFrameChanged);
        }

        private void ActivateGameWindow()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (_window == IntPtr.Zero)
            {
                return;
            }

            ShowWindow(_window, SwShow);
            BringWindowToTop(_window);
            SetForegroundWindow(_window);
            SetActiveWindow(_window);
#endif
        }

        private static IntPtr FindUnityPlayerWindow()
        {
            var process = System.Diagnostics.Process.GetCurrentProcess();
            if (process.MainWindowHandle != IntPtr.Zero)
            {
                return process.MainWindowHandle;
            }

            var ownProcessId = (uint)process.Id;
            var bestWindow = IntPtr.Zero;
            long bestArea = 0;
            EnumWindowsCallback callback = (window, parameter) =>
            {
                GetWindowThreadProcessId(window, out var processId);
                if (processId != ownProcessId
                    || !IsWindowVisible(window)
                    || GetWindow(window, GwOwner) != IntPtr.Zero
                    || !GetWindowRect(window, out var bounds))
                {
                    return true;
                }

                var area = (long)Math.Max(0, bounds.Width)
                    * Math.Max(0, bounds.Height);
                if (area > bestArea)
                {
                    bestArea = area;
                    bestWindow = window;
                }

                return true;
            };
            EnumWindows(callback, IntPtr.Zero);
            return bestWindow;
        }

        private void OnDestroy()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (!_hasOriginalWindowState || _window == IntPtr.Zero)
            {
                return;
            }

            SetWindowLong(_window, GwlStyle, _originalStyle);
            SetWindowLong(_window, GwlExStyle, _originalExStyle);
            SetWindowPos(
                _window,
                IntPtr.Zero,
                _originalBounds.Left,
                _originalBounds.Top,
                Math.Max(1, _originalBounds.Width),
                Math.Max(1, _originalBounds.Height),
                SwpNoActivate | SwpFrameChanged);
#endif
        }

        private static long ReadWindowLong(IntPtr window, int index)
        {
            return IntPtr.Size == 8
                ? GetWindowLongPtr64(window, index).ToInt64()
                : GetWindowLong32(window, index);
        }

        private static long SetWindowLong(IntPtr window, int index, long value)
        {
            if (IntPtr.Size == 8)
            {
                return SetWindowLongPtr64(window, index, new IntPtr(value))
                    .ToInt64();
            }

            return SetWindowLong32(window, index, unchecked((int)value));
        }

        private void SetWindowLongChecked(IntPtr window, int index, long value)
        {
            // A zero return value can be valid, so distinguish real failures by
            // clearing the last error first, as the Win32 documentation requires.
            SetLastError(0);
            var previous = SetWindowLong(window, index, value);
            if (previous != 0 || _hasLoggedStyleError)
            {
                return;
            }

            var error = Marshal.GetLastWin32Error();
            if (error == 0)
            {
                return;
            }

            _hasLoggedStyleError = true;
            Debug.LogWarning(
                $"WindowStrike could not update window style {index}: " +
                $"Win32 error {error}.");
        }

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool EnumWindows(
            EnumWindowsCallback callback,
            IntPtr parameter);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsWindowVisible(IntPtr window);

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindow(IntPtr window, uint command);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(
            IntPtr window,
            out uint processId);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetWindowRect(
            IntPtr window,
            out NativeRect bounds);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetCursorPos(out NativePoint point);

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int index);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        private static extern int GetWindowLong32(IntPtr window, int index);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
        private static extern IntPtr GetWindowLongPtr64(IntPtr window, int index);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongW", SetLastError = true)]
        private static extern int SetWindowLong32(
            IntPtr window,
            int index,
            int value);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
        private static extern IntPtr SetWindowLongPtr64(
            IntPtr window,
            int index,
            IntPtr value);

        [DllImport("kernel32.dll")]
        private static extern void SetLastError(uint errorCode);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetWindowPos(
            IntPtr window,
            IntPtr insertAfter,
            int x,
            int y,
            int width,
            int height,
            uint flags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool ShowWindow(IntPtr window, int command);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool BringWindowToTop(IntPtr window);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetForegroundWindow(IntPtr window);

        [DllImport("user32.dll")]
        private static extern IntPtr SetActiveWindow(IntPtr window);

        [DllImport("dwmapi.dll")]
        private static extern int DwmExtendFrameIntoClientArea(
            IntPtr window,
            ref Margins margins);
    }
}
