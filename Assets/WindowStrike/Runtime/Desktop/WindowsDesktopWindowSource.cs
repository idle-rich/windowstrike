using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using WindowStrike.Desktop;

namespace WindowStrike.RuntimeDesktop
{
    /// <summary>
    /// Captures privacy-safe Win32/DWM geometry. It never requests titles,
    /// thumbnails, screenshots, control text or file paths.
    /// </summary>
    internal sealed class WindowsDesktopWindowSource : IDesktopWindowSource, IDisposable
    {
        private const int DwmwaExtendedFrameBounds = 9;
        private const int DwmwaCloaked = 14;
        private const int GwlStyle = -16;
        private const int GwlExStyle = -20;
        private const long WsChild = 0x40000000L;
        private const long WsExTransparent = 0x00000020L;
        private const long WsExToolWindow = 0x00000080L;
        private const long WsExNoActivate = 0x08000000L;
        private const uint EventSystemForeground = 0x0003;
        private const uint EventSystemMinimizeStart = 0x0016;
        private const uint EventSystemMinimizeEnd = 0x0017;
        private const uint EventObjectDestroy = 0x8001;
        private const uint EventObjectShow = 0x8002;
        private const uint EventObjectHide = 0x8003;
        private const uint EventObjectLocationChange = 0x800B;
        private const uint WineventOutOfContext = 0x0000;
        private const uint WineventSkipOwnProcess = 0x0002;
        private const int MinimumVisibleWindowWidth = 180;
        private const int MinimumVisibleWindowHeight = 80;
        private const int ExpectedEventHookCount = 7;
        private static readonly long ReconciliationTicks = Stopwatch.Frequency;

        private static readonly HashSet<string> SystemSurfaceClasses =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "Progman",
                "WorkerW",
                "Shell_TrayWnd",
                "Shell_SecondaryTrayWnd",
                "DV2ControlHost",
                "MsgrIMEWindowClass",
                "SysShadow",
                "tooltips_class32",
                "#32768"
            };

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        private delegate bool EnumWindowsCallback(IntPtr window, IntPtr parameter);

        private delegate void WinEventCallback(
            IntPtr hook,
            uint eventType,
            IntPtr window,
            int objectId,
            int childId,
            uint eventThread,
            uint eventTime);

        private readonly List<(long Id, PixelRect Bounds)> _frames;
        private readonly int _ownProcessId;
        private readonly Func<PixelRect> _screenBoundsProvider;
        private readonly Dictionary<long, DesktopWindowSnapshot> _previous =
            new Dictionary<long, DesktopWindowSnapshot>();
        private readonly List<DesktopWindowSnapshot> _cached =
            new List<DesktopWindowSnapshot>();
        private readonly List<IntPtr> _eventHooks = new List<IntPtr>();
        private readonly WinEventCallback _eventCallback;
        private long _nextRevision = 1;
        private long _lastCaptureTimestamp;
        private long _dirtySignalCount;
        private int _captureCalls;
        private double _lastFullCaptureMilliseconds;
        private int _captureDirty = 1;
        private bool _disposed;

        public WindowsDesktopWindowSource(
            int ownProcessId,
            Func<PixelRect> screenBoundsProvider,
            List<(long Id, PixelRect Bounds)> frames)
        {
            _frames = frames;
            _ownProcessId = ownProcessId;
            _screenBoundsProvider = screenBoundsProvider
                ?? throw new ArgumentNullException(nameof(screenBoundsProvider));
            _eventCallback = OnWinEvent;
            InstallEventHooks();
            if (_eventHooks.Count != ExpectedEventHookCount)
            {
                UnityEngine.Debug.LogWarning(
                    $"WindowStrike WinEvent hooks: {_eventHooks.Count}/" +
                    $"{ExpectedEventHookCount} installed; desktop capture will " +
                    "fall back to 10 Hz polling.");
            }
        }

        public bool WinEventHookAvailable =>
            _eventHooks.Count == ExpectedEventHookCount;

        public int InstalledEventHookCount => _eventHooks.Count;

        public IReadOnlyList<DesktopWindowSnapshot> Capture()
        {
            ThrowIfDisposed();
            _captureCalls++;
            if (_captureCalls == 50)
            {
                LogCaptureDiagnostics();
            }

            var now = Stopwatch.GetTimestamp();
            var wasDirty = Interlocked.Exchange(ref _captureDirty, 0) != 0;
            if (WinEventHookAvailable
                && !wasDirty
                && _cached.Count > 0
                && now - _lastCaptureTimestamp < ReconciliationTicks)
            {
                return _cached;
            }

            CaptureAllWindows();
            _lastCaptureTimestamp = Stopwatch.GetTimestamp();
            return _cached;
        }

        private void CaptureAllWindows()
        {
            var startedAt = Stopwatch.GetTimestamp();
            var screenBounds = _screenBoundsProvider();
            var current = new Dictionary<long, DesktopWindowSnapshot>();
            _frames.Clear();
            var frontWindowBounds = new List<PixelRect>();
            EnumWindowsCallback callback = (window, parameter) =>
            {
                if (!TryReadWindow(
                        window,
                        screenBounds,
                        out var windowId,
                        out var processId,
                        out var fullBounds))
                {
                    return true;
                }

                _frames.Add((windowId, fullBounds));
                if (DesktopWindowFilterRules.TryProjectWindow(
                        fullBounds, frontWindowBounds,
                        MinimumVisibleWindowWidth, MinimumVisibleWindowHeight,
                        DesktopRuntimeProfile.UseTopEdges, out var visibleBounds))
                {
                    var snapshot = CreateSnapshot(
                        windowId,
                        processId,
                        visibleBounds);
                    current[snapshot.WindowId] = snapshot;
                }

                if (DesktopRuntimeProfile.UseTopEdges)
                {
                    frontWindowBounds.Add(fullBounds);
                }
                return true;
            };

            if (!EnumWindows(callback, IntPtr.Zero))
            {
                throw new Win32Exception(
                    Marshal.GetLastWin32Error(),
                    "EnumWindows failed while capturing desktop geometry.");
            }

            _previous.Clear();
            foreach (var pair in current)
            {
                _previous.Add(pair.Key, pair.Value);
            }

            _cached.Clear();
            _cached.AddRange(current.Values);
            _cached.Sort((left, right) => left.WindowId.CompareTo(right.WindowId));
            _lastFullCaptureMilliseconds =
                (Stopwatch.GetTimestamp() - startedAt) * 1000d
                / Stopwatch.Frequency;
        }

        private void LogCaptureDiagnostics()
        {
            UnityEngine.Debug.Log(
                $"WindowStrike Windows desktop capture: " +
                $"{_eventHooks.Count}/{ExpectedEventHookCount} WinEvent hooks, " +
                $"{Interlocked.Read(ref _dirtySignalCount)} dirty signals, " +
                $"last full enumeration {_lastFullCaptureMilliseconds:F1} ms.");
        }

        private bool TryReadWindow(
            IntPtr window,
            PixelRect screenBounds,
            out long windowId,
            out int processId,
            out PixelRect bounds)
        {
            windowId = 0;
            processId = 0;
            bounds = default;
            if (window == IntPtr.Zero)
            {
                return false;
            }

            GetWindowThreadProcessId(window, out var nativeProcessId);
            var style = ReadWindowLong(window, GwlStyle);
            var exStyle = ReadWindowLong(window, GwlExStyle);
            var isCloaked = !TryGetCloaked(window, out var cloaked) || cloaked;
            var className = GetWindowClassName(window);
            var knownSystemSurface = SystemSurfaceClasses.Contains(className);

            if (!WindowsWindowCandidateRules.IsEligible(
                    (int)nativeProcessId,
                    _ownProcessId,
                    IsWindowVisible(window),
                    IsIconic(window),
                    isCloaked,
                    (style & WsChild) != 0,
                    (exStyle & WsExToolWindow) != 0,
                    (exStyle & WsExNoActivate) != 0,
                    (exStyle & WsExTransparent) != 0,
                    knownSystemSurface)
                || !TryGetExtendedFrameBounds(window, out bounds)
                || !WindowsWindowCandidateRules.IsFullyInsidePrimaryScreen(
                    bounds,
                    screenBounds))
            {
                return false;
            }

            windowId = window.ToInt64();
            processId = (int)nativeProcessId;
            return windowId != 0;
        }

        private DesktopWindowSnapshot CreateSnapshot(
            long windowId,
            int processId,
            PixelRect visibleBounds)
        {
            long revision;
            if (_previous.TryGetValue(windowId, out var previous)
                && previous.ProcessId == processId
                && previous.Bounds == visibleBounds)
            {
                revision = previous.Revision;
            }
            else
            {
                revision = _nextRevision++;
            }

            return new DesktopWindowSnapshot(
                windowId,
                processId,
                visibleBounds,
                DesktopWindowVisibility.Visible,
                revision);
        }

        private void InstallEventHooks()
        {
            AddEventHook(EventSystemForeground);
            AddEventHook(EventSystemMinimizeStart);
            AddEventHook(EventSystemMinimizeEnd);
            AddEventHook(EventObjectDestroy);
            AddEventHook(EventObjectShow);
            AddEventHook(EventObjectHide);
            AddEventHook(EventObjectLocationChange);
        }

        private void AddEventHook(uint eventType)
        {
            var hook = SetWinEventHook(
                eventType,
                eventType,
                IntPtr.Zero,
                _eventCallback,
                0,
                0,
                WineventOutOfContext | WineventSkipOwnProcess);
            if (hook != IntPtr.Zero)
            {
                _eventHooks.Add(hook);
            }
        }

        private void OnWinEvent(
            IntPtr hook,
            uint eventType,
            IntPtr window,
            int objectId,
            int childId,
            uint eventThread,
            uint eventTime)
        {
            if (window != IntPtr.Zero)
            {
                Interlocked.Increment(ref _dirtySignalCount);
                Interlocked.Exchange(ref _captureDirty, 1);
            }
        }

        private static bool TryGetExtendedFrameBounds(
            IntPtr window,
            out PixelRect bounds)
        {
            bounds = default;
            var result = DwmGetWindowAttributeRect(
                window,
                DwmwaExtendedFrameBounds,
                out var nativeBounds,
                Marshal.SizeOf(typeof(NativeRect)));
            var width = nativeBounds.Right - nativeBounds.Left;
            var height = nativeBounds.Bottom - nativeBounds.Top;
            if (result != 0 || width <= 0 || height <= 0)
            {
                return false;
            }

            bounds = new PixelRect(
                nativeBounds.Left,
                nativeBounds.Top,
                width,
                height);
            return true;
        }

        private static bool TryGetCloaked(IntPtr window, out bool isCloaked)
        {
            var result = DwmGetWindowAttributeUInt(
                window,
                DwmwaCloaked,
                out var cloaked,
                sizeof(uint));
            isCloaked = cloaked != 0;
            return result == 0;
        }

        private static string GetWindowClassName(IntPtr window)
        {
            var value = new StringBuilder(256);
            return GetClassName(window, value, value.Capacity) > 0
                ? value.ToString()
                : string.Empty;
        }

        private static long ReadWindowLong(IntPtr window, int index)
        {
            return IntPtr.Size == 8
                ? GetWindowLongPtr64(window, index).ToInt64()
                : GetWindowLong32(window, index);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            for (var index = 0; index < _eventHooks.Count; index++)
            {
                UnhookWinEvent(_eventHooks[index]);
            }

            _eventHooks.Clear();
            _cached.Clear();
            _previous.Clear();
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(WindowsDesktopWindowSource));
            }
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
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsIconic(IntPtr window);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(
            IntPtr window,
            out uint processId);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(
            IntPtr window,
            StringBuilder className,
            int maximumCount);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        private static extern int GetWindowLong32(IntPtr window, int index);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
        private static extern IntPtr GetWindowLongPtr64(IntPtr window, int index);

        [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")]
        private static extern int DwmGetWindowAttributeRect(
            IntPtr window,
            int attribute,
            out NativeRect value,
            int valueSize);

        [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")]
        private static extern int DwmGetWindowAttributeUInt(
            IntPtr window,
            int attribute,
            out uint value,
            int valueSize);

        [DllImport("user32.dll")]
        private static extern IntPtr SetWinEventHook(
            uint eventMinimum,
            uint eventMaximum,
            IntPtr eventHookModule,
            WinEventCallback callback,
            uint processId,
            uint threadId,
            uint flags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWinEvent(IntPtr eventHook);
    }
}
