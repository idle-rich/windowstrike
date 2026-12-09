using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using WindowStrike.Desktop;

namespace WindowStrike.RuntimeDesktop
{
    /// <summary>
    /// Reads privacy-safe window geometry from CoreGraphics. No title, owner
    /// name, thumbnail or window content is requested or retained.
    /// </summary>
    internal sealed class MacOsDesktopWindowSource : IDesktopWindowSource, IDisposable
    {
        private const string CoreGraphics =
            "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
        private const string CoreFoundation =
            "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
        private const uint WindowListOptionOnScreenOnly = 1u;
        private const uint WindowListExcludeDesktopElements = 16u;
        private const uint NullWindowId = 0u;
        private const uint CfStringEncodingUtf8 = 0x08000100u;
        private const int CfNumberSInt64Type = 4;
        private const int CfNumberDoubleType = 13;
        private const int MinimumVisibleWindowWidth = 180;
        private const int MinimumVisibleWindowHeight = 80;

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect
        {
            public double X;
            public double Y;
            public double Width;
            public double Height;
        }

        private readonly int _ownProcessId;
        private readonly Func<PixelRect> _screenBoundsProvider;
        private readonly Dictionary<long, DesktopWindowSnapshot> _previous =
            new Dictionary<long, DesktopWindowSnapshot>();
        private readonly IntPtr _windowNumberKey;
        private readonly IntPtr _ownerProcessIdKey;
        private readonly IntPtr _windowLayerKey;
        private readonly IntPtr _windowAlphaKey;
        private readonly IntPtr _windowBoundsKey;
        private long _nextRevision = 1;
        private bool _disposed;

        public MacOsDesktopWindowSource(
            int ownProcessId,
            Func<PixelRect> screenBoundsProvider)
        {
            _ownProcessId = ownProcessId;
            _screenBoundsProvider = screenBoundsProvider
                ?? throw new ArgumentNullException(nameof(screenBoundsProvider));
            _windowNumberKey = CreateKey("kCGWindowNumber");
            _ownerProcessIdKey = CreateKey("kCGWindowOwnerPID");
            _windowLayerKey = CreateKey("kCGWindowLayer");
            _windowAlphaKey = CreateKey("kCGWindowAlpha");
            _windowBoundsKey = CreateKey("kCGWindowBounds");
        }

        public IReadOnlyList<DesktopWindowSnapshot> Capture()
        {
            ThrowIfDisposed();
            var array = CGWindowListCopyWindowInfo(
                WindowListOptionOnScreenOnly | WindowListExcludeDesktopElements,
                NullWindowId);
            if (array == IntPtr.Zero)
            {
                throw new InvalidOperationException(
                    "CoreGraphics did not return the visible window list.");
            }

            try
            {
                var screenBounds = _screenBoundsProvider();
                var current = new Dictionary<long, DesktopWindowSnapshot>();
                var frontWindowBounds = new List<PixelRect>();
                var count = CFArrayGetCount(array).ToInt64();
                for (long index = 0; index < count; index++)
                {
                    var dictionary = CFArrayGetValueAtIndex(array, new IntPtr(index));
                    if (!TryReadWindow(
                            dictionary,
                            screenBounds,
                            out var windowId,
                            out var processId,
                            out var fullBounds))
                    {
                        continue;
                    }

                    // CoreGraphics returns windows front-to-back. A platform is
                    // only useful where its top edge is actually visible; using
                    // the full bounds of covered background windows made fixed
                    // enemies appear to float over unrelated applications.
                    if (fullBounds.Height >= MinimumVisibleWindowHeight
                        && DesktopTopEdgeVisibilityRules.TryFindLargestVisibleSegment(
                            fullBounds,
                            frontWindowBounds,
                            MinimumVisibleWindowWidth,
                            out var visibleBounds))
                    {
                        var snapshot = CreateSnapshot(
                            windowId,
                            processId,
                            visibleBounds);
                        current[snapshot.WindowId] = snapshot;
                    }

                    frontWindowBounds.Add(fullBounds);
                }

                _previous.Clear();
                foreach (var pair in current)
                {
                    _previous.Add(pair.Key, pair.Value);
                }

                var result = new List<DesktopWindowSnapshot>(current.Values);
                result.Sort((left, right) => left.WindowId.CompareTo(right.WindowId));
                return result;
            }
            finally
            {
                CFRelease(array);
            }
        }

        private bool TryReadWindow(
            IntPtr dictionary,
            PixelRect screenBounds,
            out long windowId,
            out int processId,
            out PixelRect clippedBounds)
        {
            windowId = 0;
            processId = 0;
            clippedBounds = default;
            if (dictionary == IntPtr.Zero
                || !TryGetLong(dictionary, _windowNumberKey, out windowId)
                || !TryGetLong(dictionary, _ownerProcessIdKey, out var nativeProcessId)
                || !TryGetLong(dictionary, _windowLayerKey, out var layer)
                || windowId <= 0
                || nativeProcessId <= 0
                || nativeProcessId == _ownProcessId
                || layer != 0)
            {
                return false;
            }

            if (TryGetDouble(dictionary, _windowAlphaKey, out var alpha)
                && alpha <= 0.01d)
            {
                return false;
            }

            var boundsDictionary = CFDictionaryGetValue(dictionary, _windowBoundsKey);
            if (boundsDictionary == IntPtr.Zero
                || !CGRectMakeWithDictionaryRepresentation(
                    boundsDictionary,
                    out var nativeBounds))
            {
                return false;
            }

            var rawBounds = new PixelRect(
                (int)Math.Round(nativeBounds.X),
                (int)Math.Round(nativeBounds.Y),
                (int)Math.Round(nativeBounds.Width),
                (int)Math.Round(nativeBounds.Height));
            if (!DesktopWindowFilterRules.TryClipToScreen(
                    rawBounds,
                    screenBounds,
                    1,
                    1,
                    out clippedBounds))
            {
                return false;
            }

            processId = (int)nativeProcessId;
            return true;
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

        private static IntPtr CreateKey(string value)
        {
            var key = CFStringCreateWithCString(
                IntPtr.Zero,
                value,
                CfStringEncodingUtf8);
            if (key == IntPtr.Zero)
            {
                throw new InvalidOperationException(
                    $"Could not create CoreFoundation key {value}.");
            }

            return key;
        }

        private static bool TryGetLong(
            IntPtr dictionary,
            IntPtr key,
            out long value)
        {
            value = 0;
            var number = CFDictionaryGetValue(dictionary, key);
            return number != IntPtr.Zero
                && CFNumberGetValueInt64(number, CfNumberSInt64Type, out value);
        }

        private static bool TryGetDouble(
            IntPtr dictionary,
            IntPtr key,
            out double value)
        {
            value = 0d;
            var number = CFDictionaryGetValue(dictionary, key);
            return number != IntPtr.Zero
                && CFNumberGetValueDouble(number, CfNumberDoubleType, out value);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            CFRelease(_windowNumberKey);
            CFRelease(_ownerProcessIdKey);
            CFRelease(_windowLayerKey);
            CFRelease(_windowAlphaKey);
            CFRelease(_windowBoundsKey);
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(MacOsDesktopWindowSource));
            }
        }

        [DllImport(CoreGraphics)]
        private static extern IntPtr CGWindowListCopyWindowInfo(
            uint option,
            uint relativeToWindow);

        [DllImport(CoreGraphics)]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool CGRectMakeWithDictionaryRepresentation(
            IntPtr dictionary,
            out NativeRect rect);

        [DllImport(CoreFoundation)]
        private static extern IntPtr CFArrayGetCount(IntPtr array);

        [DllImport(CoreFoundation)]
        private static extern IntPtr CFArrayGetValueAtIndex(IntPtr array, IntPtr index);

        [DllImport(CoreFoundation)]
        private static extern IntPtr CFDictionaryGetValue(IntPtr dictionary, IntPtr key);

        [DllImport(CoreFoundation)]
        private static extern IntPtr CFStringCreateWithCString(
            IntPtr allocator,
            string value,
            uint encoding);

        [DllImport(CoreFoundation, EntryPoint = "CFNumberGetValue")]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool CFNumberGetValueInt64(
            IntPtr number,
            int numberType,
            out long value);

        [DllImport(CoreFoundation, EntryPoint = "CFNumberGetValue")]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool CFNumberGetValueDouble(
            IntPtr number,
            int numberType,
            out double value);

        [DllImport(CoreFoundation)]
        private static extern void CFRelease(IntPtr value);
    }
}
