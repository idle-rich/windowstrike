using System;
using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;

namespace WindowStrike.RuntimeDesktop
{
    /// <summary>
    /// Converts Unity's normal macOS player window into a same-Space,
    /// borderless overlay. F9 toggles mouse pass-through for local diagnostics.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class MacOsOverlayWindowRuntime : DesktopOverlayWindowRuntimeBase
    {
        private const string ObjectiveCLibrary = "/usr/lib/libobjc.A.dylib";
        private const long FloatingWindowLevel = 3;
        private const ulong BorderlessWindowStyle = 0;
        private const ulong FullScreenWindowStyle = 1ul << 14;
        private const ulong CanJoinAllSpaces = 1ul;
        private const ulong Stationary = 16ul;
        private const ulong FullScreenAuxiliary = 256ul;
        private const long AccessoryActivationPolicy = 1;
        private const float TransparencyRefreshIntervalSeconds = 1f;
        private const float FullScreenExitTimeoutSeconds = 3f;

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect
        {
            public double X;
            public double Y;
            public double Width;
            public double Height;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativePoint
        {
            public double X;
            public double Y;
        }

        private IntPtr _window;
        private IntPtr _application;
        private bool _clickThrough = true;
        private bool _pointerRegionInteractive;
        private long _originalActivationPolicy;
        private bool _hasOriginalActivationPolicy;
        private float _nextTransparencyRefreshAt;

        public bool ClickThrough => _clickThrough;

        public override bool IsReady => _window != IntPtr.Zero;

        public override bool IsApplicationActive => _application != IntPtr.Zero
            && SendBool(_application, Selector("isActive"));

        private IEnumerator Start()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            // macOS can restore the last window state before Unity applies the
            // Player setting. Explicitly leave native full screen, then wait
            // for AppKit to finish the transition before changing NSWindow.
            Screen.fullScreenMode = FullScreenMode.Windowed;
            Screen.fullScreen = false;
            yield return null;
            yield return new WaitForEndOfFrame();

            var exitDeadline = Time.realtimeSinceStartup
                + FullScreenExitTimeoutSeconds;
            while (Time.realtimeSinceStartup < exitDeadline)
            {
                LocateOverlayWindow();
                if (_window != IntPtr.Zero
                    && (SendUInt64(_window, Selector("styleMask"))
                        & FullScreenWindowStyle) == 0)
                {
                    // Give Unity one more completed frame to resize the Metal
                    // backing surface after AppKit leaves native full screen.
                    yield return new WaitForEndOfFrame();
                    break;
                }

                yield return null;
            }

            ConfigureOverlayWindow();
#else
            yield break;
#endif
        }

        private void Update()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            if (_window != IntPtr.Zero
                && Time.realtimeSinceStartup >= _nextTransparencyRefreshAt)
            {
                ApplyWindowTransparency();
                _nextTransparencyRefreshAt = Time.realtimeSinceStartup
                    + TransparencyRefreshIntervalSeconds;
            }

            if (Input.GetKeyDown(KeyCode.F9))
            {
                SetClickThrough(!_clickThrough);
            }
#endif
        }

        /// <summary>
        /// Dialogs must temporarily receive mouse input. Entering interactive
        /// mode also makes the overlay key so the existing Unity GUI and input
        /// stack work without a separate native menu implementation.
        /// </summary>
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

        /// <summary>
        /// Makes only the Unity-drawn resume control clickable. The caller
        /// enables this while the global pointer is over the control and turns
        /// it off immediately after the pointer leaves.
        /// </summary>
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
            _pointerRegionInteractive = false;
            ActivateGameWindow();
            _clickThrough = true;
            ApplyMousePassthrough();
        }

        public override bool IsGlobalPointerInside(Rect unityTopLeftRect)
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            var eventClass = objc_getClass("NSEvent");
            var point = SendPoint(eventClass, Selector("mouseLocation"));
            var screenClass = objc_getClass("NSScreen");
            var nativeScreen = SendIntPtr(screenClass, Selector("mainScreen"));
            var nativeFrame = nativeScreen == IntPtr.Zero
                ? new NativeRect
                {
                    Width = Screen.width,
                    Height = Screen.height
                }
                : SendRect(nativeScreen, Selector("frame"));
            var nativeWidth = Math.Max(1d, nativeFrame.Width);
            var nativeHeight = Math.Max(1d, nativeFrame.Height);
            var unityX = (float)((point.X - nativeFrame.X)
                * Screen.width / nativeWidth);
            var unityY = Screen.height - (float)((point.Y - nativeFrame.Y)
                * Screen.height / nativeHeight);
            return unityTopLeftRect.Contains(new Vector2(unityX, unityY));
#else
            return false;
#endif
        }

        private void ConfigureOverlayWindow()
        {
            LocateOverlayWindow();
            if (_window == IntPtr.Zero)
            {
                Debug.LogWarning("Could not locate Unity's macOS NSWindow for overlay mode.");
                return;
            }

            HideDockIcon();

            var styleMask = SendUInt64(_window, Selector("styleMask"));
            if ((styleMask & FullScreenWindowStyle) == 0)
            {
                SendVoidUInt64(
                    _window,
                    Selector("setStyleMask:"),
                    BorderlessWindowStyle);
            }
            else
            {
                // Clearing NSWindowStyleMaskFullScreen outside AppKit's own
                // transition throws NSGenericException and crashes the app.
                // Keep the restored style for this launch instead of taking
                // down the entire game; the next launch starts windowed.
                Debug.LogWarning(
                    "Unity's macOS window is still leaving native full screen; " +
                    "preserving its style mask to avoid an AppKit crash.");
            }
            SendVoidInt64(_window, Selector("setLevel:"), FloatingWindowLevel);
            SendVoidUInt64(
                _window,
                Selector("setCollectionBehavior:"),
                CanJoinAllSpaces | Stationary | FullScreenAuxiliary);

            var screenBounds = MacOsScreenGeometry.TryGetPrimaryScreenBounds(
                out var nativeBounds)
                ? nativeBounds
                : new WindowStrike.Desktop.PixelRect(
                    0,
                    0,
                    Math.Max(1, Display.main.systemWidth),
                    Math.Max(1, Display.main.systemHeight));
            var width = Math.Max(1, screenBounds.Width);
            var height = Math.Max(1, screenBounds.Height);
            SendVoidRectBool(
                _window,
                Selector("setFrame:display:"),
                new NativeRect
                {
                    X = screenBounds.X,
                    Y = screenBounds.Y,
                    Width = width,
                    Height = height
                },
                true);

            SendVoidBool(_window, Selector("setHasShadow:"), false);
            SendVoidBool(_window, Selector("setHidesOnDeactivate:"), false);

            // setFrame can make Unity replace or reconfigure its CAMetalLayer
            // asynchronously after this method returns. Apply once now, then
            // keep a low-frequency watchdog in Update so one unlucky launch
            // cannot remain opaque black for the whole session.
            ApplyWindowTransparency();
            _nextTransparencyRefreshAt = Time.realtimeSinceStartup
                + TransparencyRefreshIntervalSeconds;

            ApplyMousePassthrough();
            SendVoid(_window, Selector("orderFrontRegardless"));
            Debug.Log(
                $"WindowStrike macOS overlay configured in logical points: " +
                $"{width}x{height}; Unity render surface: " +
                $"{Screen.width}x{Screen.height}; click-through={_clickThrough}.");
        }

        private void LocateOverlayWindow()
        {
            var applicationClass = objc_getClass("NSApplication");
            _application = SendIntPtr(
                applicationClass,
                Selector("sharedApplication"));
            _window = SendIntPtr(_application, Selector("mainWindow"));
            if (_window == IntPtr.Zero)
            {
                _window = SendIntPtr(_application, Selector("keyWindow"));
            }

            if (_window == IntPtr.Zero)
            {
                var windows = SendIntPtr(_application, Selector("windows"));
                if (windows != IntPtr.Zero
                    && SendUInt64(windows, Selector("count")) > 0)
                {
                    _window = SendIntPtrUInt64(
                        windows,
                        Selector("objectAtIndex:"),
                        0);
                }
            }
        }

        private void ApplyWindowTransparency()
        {
            if (_window == IntPtr.Zero)
            {
                return;
            }

            var colorClass = objc_getClass("NSColor");
            var clearColor = SendIntPtr(colorClass, Selector("clearColor"));
            SendVoidBool(_window, Selector("setOpaque:"), false);
            SendVoidIntPtr(_window, Selector("setBackgroundColor:"), clearColor);

            var contentView = SendIntPtr(_window, Selector("contentView"));
            if (contentView == IntPtr.Zero)
            {
                return;
            }

            var clearCgColor = SendIntPtr(clearColor, Selector("CGColor"));
            MakeViewTreeTransparent(contentView, clearCgColor, 0);
        }

        private static void MakeViewTreeTransparent(
            IntPtr view,
            IntPtr clearCgColor,
            int depth)
        {
            if (view == IntPtr.Zero || depth > 8)
            {
                return;
            }

            SendVoidBool(view, Selector("setWantsLayer:"), true);
            MakeLayerTreeTransparent(
                SendIntPtr(view, Selector("layer")),
                clearCgColor,
                depth);

            var subviews = SendIntPtr(view, Selector("subviews"));
            if (subviews == IntPtr.Zero)
            {
                return;
            }

            var count = SendUInt64(subviews, Selector("count"));
            for (ulong index = 0; index < count; index++)
            {
                MakeViewTreeTransparent(
                    SendIntPtrUInt64(
                        subviews,
                        Selector("objectAtIndex:"),
                        index),
                    clearCgColor,
                    depth + 1);
            }
        }

        private static void MakeLayerTreeTransparent(
            IntPtr layer,
            IntPtr clearCgColor,
            int depth)
        {
            if (layer == IntPtr.Zero || depth > 8)
            {
                return;
            }

            SendVoidBool(layer, Selector("setOpaque:"), false);
            if (clearCgColor != IntPtr.Zero)
            {
                SendVoidIntPtr(
                    layer,
                    Selector("setBackgroundColor:"),
                    clearCgColor);
            }

            var sublayers = SendIntPtr(layer, Selector("sublayers"));
            if (sublayers == IntPtr.Zero)
            {
                return;
            }

            var count = SendUInt64(sublayers, Selector("count"));
            for (ulong index = 0; index < count; index++)
            {
                MakeLayerTreeTransparent(
                    SendIntPtrUInt64(
                        sublayers,
                        Selector("objectAtIndex:"),
                        index),
                    clearCgColor,
                    depth + 1);
            }
        }

        private void ApplyMousePassthrough()
        {
            if (_window != IntPtr.Zero)
            {
                SendVoidBool(
                    _window,
                    Selector("setIgnoresMouseEvents:"),
                    _clickThrough && !_pointerRegionInteractive);
            }
        }

        private void ActivateGameWindow()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            if (_application != IntPtr.Zero)
            {
                SendVoidBool(
                    _application,
                    Selector("activateIgnoringOtherApps:"),
                    true);
            }

            if (_window != IntPtr.Zero)
            {
                SendVoidIntPtr(
                    _window,
                    Selector("makeKeyAndOrderFront:"),
                    IntPtr.Zero);
            }
#endif
        }

        private void HideDockIcon()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            if (_application == IntPtr.Zero)
            {
                return;
            }

            if (!_hasOriginalActivationPolicy)
            {
                _originalActivationPolicy = SendInt64(
                    _application,
                    Selector("activationPolicy"));
                _hasOriginalActivationPolicy = true;
            }

            if (!SendBoolInt64(
                    _application,
                    Selector("setActivationPolicy:"),
                    AccessoryActivationPolicy))
            {
                Debug.LogWarning("Could not hide WindowStrike from the macOS Dock.");
            }
#endif
        }

        private void OnDestroy()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            if (_application != IntPtr.Zero && _hasOriginalActivationPolicy)
            {
                SendBoolInt64(
                    _application,
                    Selector("setActivationPolicy:"),
                    _originalActivationPolicy);
            }
#endif
        }

        private static IntPtr Selector(string name)
        {
            return sel_registerName(name);
        }

        [DllImport(ObjectiveCLibrary)]
        private static extern IntPtr objc_getClass(string name);

        [DllImport(ObjectiveCLibrary)]
        private static extern IntPtr sel_registerName(string name);

        [DllImport(ObjectiveCLibrary, EntryPoint = "objc_msgSend")]
        private static extern IntPtr SendIntPtr(IntPtr receiver, IntPtr selector);

        [DllImport(ObjectiveCLibrary, EntryPoint = "objc_msgSend")]
        private static extern IntPtr SendIntPtrUInt64(
            IntPtr receiver,
            IntPtr selector,
            ulong value);

        [DllImport(ObjectiveCLibrary, EntryPoint = "objc_msgSend")]
        private static extern ulong SendUInt64(IntPtr receiver, IntPtr selector);

        [DllImport(ObjectiveCLibrary, EntryPoint = "objc_msgSend")]
        private static extern long SendInt64(IntPtr receiver, IntPtr selector);

        [DllImport(ObjectiveCLibrary, EntryPoint = "objc_msgSend")]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool SendBool(IntPtr receiver, IntPtr selector);

        [DllImport(ObjectiveCLibrary, EntryPoint = "objc_msgSend")]
        private static extern NativePoint SendPoint(IntPtr receiver, IntPtr selector);

        [DllImport(ObjectiveCLibrary, EntryPoint = "objc_msgSend")]
        private static extern NativeRect SendRect(IntPtr receiver, IntPtr selector);

        [DllImport(ObjectiveCLibrary, EntryPoint = "objc_msgSend")]
        private static extern void SendVoid(IntPtr receiver, IntPtr selector);

        [DllImport(ObjectiveCLibrary, EntryPoint = "objc_msgSend")]
        private static extern void SendVoidBool(
            IntPtr receiver,
            IntPtr selector,
            [MarshalAs(UnmanagedType.I1)] bool value);

        [DllImport(ObjectiveCLibrary, EntryPoint = "objc_msgSend")]
        private static extern void SendVoidIntPtr(
            IntPtr receiver,
            IntPtr selector,
            IntPtr value);

        [DllImport(ObjectiveCLibrary, EntryPoint = "objc_msgSend")]
        private static extern void SendVoidInt64(
            IntPtr receiver,
            IntPtr selector,
            long value);

        [DllImport(ObjectiveCLibrary, EntryPoint = "objc_msgSend")]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool SendBoolInt64(
            IntPtr receiver,
            IntPtr selector,
            long value);

        [DllImport(ObjectiveCLibrary, EntryPoint = "objc_msgSend")]
        private static extern void SendVoidUInt64(
            IntPtr receiver,
            IntPtr selector,
            ulong value);

        [DllImport(ObjectiveCLibrary, EntryPoint = "objc_msgSend")]
        private static extern void SendVoidRectBool(
            IntPtr receiver,
            IntPtr selector,
            NativeRect rect,
            [MarshalAs(UnmanagedType.I1)] bool display);
    }
}
