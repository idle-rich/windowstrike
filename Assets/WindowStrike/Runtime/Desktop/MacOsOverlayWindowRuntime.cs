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
        private const long RegularActivationPolicy = 0;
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

        private IntPtr _window = IntPtr.Zero;
        private IntPtr _application = IntPtr.Zero;
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        private IntPtr _originalWindowClass;
        private IntPtr _keyableWindowClass;
        private long _originalActivationPolicy;
        private bool _hasOriginalActivationPolicy;
        private bool _originalIgnoresMouseEvents;
        private ulong _originalStyleMask;
        private float _nextTransparencyRefreshAt;
#endif
        private bool _clickThrough = true;
        private bool _pointerRegionInteractive;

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
                var candidate = LocateOverlayWindow();
                if (candidate != IntPtr.Zero
                    && (SendUInt64(candidate, Selector("styleMask"))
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

            if (!RegionOnly && Input.GetKeyDown(KeyCode.F9))
            {
                SetClickThrough(!_clickThrough);
            }
#endif
        }

        /// <summary>
        /// Dialogs accept clicks even when another app owns keyboard focus.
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
                ClaimKeyboard();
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
            // Only a user-requested resume may bring an inactive app forward.
            if (!IsReady)
            {
                return;
            }

            if (!IsApplicationActive)
            {
                SendVoidBool(_application, Selector("activateIgnoringOtherApps:"), true);
            }

            SendVoidIntPtr(_window, Selector("makeKeyAndOrderFront:"), IntPtr.Zero);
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

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        private void ConfigureOverlayWindow()
        {
            var candidate = LocateOverlayWindow();
            if (candidate == IntPtr.Zero)
            {
                Debug.LogWarning("Could not locate Unity's macOS NSWindow for overlay mode.");
                return;
            }

            // Keep the instance valid until its original class is restored, even
            // if Unity closes the window before disposing this component.
            _window = SendIntPtr(candidate, Selector("retain"));
            _originalIgnoresMouseEvents = SendBool(_window, Selector("ignoresMouseEvents"));
            ApplyActivationPolicy();

            var styleMask = SendUInt64(_window, Selector("styleMask"));
            if ((styleMask & FullScreenWindowStyle) == 0)
            {
                _originalStyleMask = styleMask;
                SendVoidUInt64(
                    _window,
                    Selector("setStyleMask:"),
                    BorderlessWindowStyle);
                if (!TryEnableKeyWindow())
                {
                    SendVoidUInt64(_window, Selector("setStyleMask:"), styleMask);
                    Debug.LogWarning(
                        "Could not enable keyboard focus on the borderless overlay. " +
                        "Restored the player's original window style.");
                }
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
            ClaimKeyboard();
            Debug.Log(
                $"WindowStrike macOS overlay configured in logical points: " +
                $"{width}x{height}; Unity render surface: " +
                $"{Screen.width}x{Screen.height}; click-through={_clickThrough}.");
        }

        private IntPtr LocateOverlayWindow()
        {
            var applicationClass = objc_getClass("NSApplication");
            _application = SendIntPtr(
                applicationClass,
                Selector("sharedApplication"));
            var candidate = SendIntPtr(_application, Selector("mainWindow"));
            if (candidate == IntPtr.Zero)
            {
                candidate = SendIntPtr(_application, Selector("keyWindow"));
            }

            if (candidate == IntPtr.Zero)
            {
                var windows = SendIntPtr(_application, Selector("windows"));
                if (windows != IntPtr.Zero
                    && SendUInt64(windows, Selector("count")) > 0)
                {
                    candidate = SendIntPtrUInt64(
                        windows,
                        Selector("objectAtIndex:"),
                        0);
                }
            }

            return candidate;
        }
#endif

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

        protected override void ApplyMousePassthrough()
        {
            if (_window != IntPtr.Zero)
            {
                SendVoidBool(
                    _window,
                    Selector("setIgnoresMouseEvents:"),
                    (_clickThrough || RegionOnly) && !_pointerRegionInteractive);
            }
        }

        /// <summary>
        /// Gives a foreground player keyboard focus without taking the mouse
        /// or interrupting another app during a delayed overlay setup.
        /// </summary>
        public void ClaimKeyboard()
        {
            if (!IsReady || !IsApplicationActive)
            {
                return;
            }

            var current = SendIntPtr(_application, Selector("keyWindow"));
            if (current == IntPtr.Zero)
            {
                SendVoid(_window, Selector("makeKeyWindow"));
            }
        }

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        // NSWindow's borderless default may reject keyboard focus. Preserve
        // Unity's actual subclass (including its event handlers and ivars).
        private bool TryEnableKeyWindow()
        {
            var canBecomeKey = Selector("canBecomeKeyWindow");
            var canBecomeMain = Selector("canBecomeMainWindow");
            if (SendBool(_window, canBecomeKey) && SendBool(_window, canBecomeMain))
            {
                return true;
            }

            var nativeClass = object_getClass(_window);
            if (nativeClass == IntPtr.Zero)
            {
                return false;
            }

            var subclass = GetKeyableClass(nativeClass, canBecomeKey, canBecomeMain);
            if (subclass == IntPtr.Zero || object_getClass(_window) != nativeClass)
            {
                return false;
            }

            _originalWindowClass = object_setClass(_window, subclass);
            if (_originalWindowClass == IntPtr.Zero)
            {
                return false;
            }

            _keyableWindowClass = subclass;
            return true;
        }

        // AppKit setup and teardown run on the main thread. Registered classes
        // and their callback must remain alive across scene reloads.
        private static readonly BoolGetter CanBecomeKey = CanBecomeKeyWindow;

        private static IntPtr GetKeyableClass(
            IntPtr nativeClass, IntPtr canBecomeKey, IntPtr canBecomeMain)
        {
            var name = "WindowStrikeKeyable_" + nativeClass.ToInt64().ToString("X");
            var existing = objc_getClass(name);
            if (existing != IntPtr.Zero)
            {
                return class_getSuperclass(existing) == nativeClass ? existing : IntPtr.Zero;
            }

            var callback = Marshal.GetFunctionPointerForDelegate(CanBecomeKey);
            var subclass = objc_allocateClassPair(nativeClass, name, UIntPtr.Zero);
            if (subclass == IntPtr.Zero)
            {
                return IntPtr.Zero;
            }

            if (!AddFocusOverride(nativeClass, subclass, canBecomeKey, callback)
                || !AddFocusOverride(nativeClass, subclass, canBecomeMain, callback))
            {
                objc_disposeClassPair(subclass);
                return IntPtr.Zero;
            }

            objc_registerClassPair(subclass);
            return subclass;
        }

        private static bool AddFocusOverride(
            IntPtr nativeClass, IntPtr subclass, IntPtr selector, IntPtr callback)
        {
            // Use the inherited Objective-C BOOL encoding on both Intel and ARM.
            var method = class_getInstanceMethod(nativeClass, selector);
            var types = method == IntPtr.Zero ? IntPtr.Zero : method_getTypeEncoding(method);
            return types != IntPtr.Zero && class_addMethod(subclass, selector, callback, types);
        }

        [AOT.MonoPInvokeCallback(typeof(BoolGetter))]
        private static bool CanBecomeKeyWindow(IntPtr self, IntPtr command)
        {
            return true;
        }
#endif

        /// <summary>
        /// Whether this build keeps a Dock icon. A hidden (accessory) app cannot
        /// be reached with Cmd+Tab or a Dock click, which leaves the overlay's
        /// own resume strip as the only way back once focus is lost - fine for
        /// an ambient overlay, wrong for a game the player switches away from.
        /// </summary>
        public bool KeepDockIcon { get; set; } = true;

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        private void ApplyActivationPolicy()
        {
            if (_application == IntPtr.Zero)
            {
                return;
            }

            var policy = KeepDockIcon
                ? RegularActivationPolicy
                : AccessoryActivationPolicy;
            _originalActivationPolicy = SendInt64(_application, Selector("activationPolicy"));
            if (policy == _originalActivationPolicy)
            {
                return;
            }

            _hasOriginalActivationPolicy = SendBoolInt64(
                _application, Selector("setActivationPolicy:"), policy);
            if (!_hasOriginalActivationPolicy)
            {
                Debug.LogWarning(
                    "Could not set the macOS activation policy to " + policy + ".");
            }
        }
#endif

        private void OnDestroy()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            if (_window != IntPtr.Zero)
            {
                SendVoidBool(
                    _window, Selector("setIgnoresMouseEvents:"), _originalIgnoresMouseEvents);
                if (_originalStyleMask != BorderlessWindowStyle
                    && SendBool(_window, Selector("isVisible"))
                    && SendUInt64(_window, Selector("styleMask")) == BorderlessWindowStyle)
                {
                    SendVoidUInt64(_window, Selector("setStyleMask:"), _originalStyleMask);
                }

                // Preserve any newer subclass installed by Unity or AppKit.
                if (_originalWindowClass != IntPtr.Zero
                    && object_getClass(_window) == _keyableWindowClass)
                {
                    object_setClass(_window, _originalWindowClass);
                }

                SendVoid(_window, Selector("release"));
                _window = IntPtr.Zero;
            }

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

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        private delegate bool BoolGetter(IntPtr self, IntPtr command);

        [DllImport(ObjectiveCLibrary)]
        private static extern IntPtr objc_getClass(string name);

        [DllImport(ObjectiveCLibrary)]
        private static extern IntPtr object_getClass(IntPtr instance);

        [DllImport(ObjectiveCLibrary)]
        private static extern IntPtr class_getSuperclass(IntPtr cls);

        [DllImport(ObjectiveCLibrary)]
        private static extern IntPtr class_getInstanceMethod(IntPtr cls, IntPtr selector);

        [DllImport(ObjectiveCLibrary)]
        private static extern IntPtr method_getTypeEncoding(IntPtr method);

        [DllImport(ObjectiveCLibrary)]
        private static extern IntPtr objc_allocateClassPair(
            IntPtr superclass,
            string name,
            UIntPtr extraBytes);

        [DllImport(ObjectiveCLibrary)]
        private static extern void objc_registerClassPair(IntPtr cls);

        [DllImport(ObjectiveCLibrary)]
        private static extern void objc_disposeClassPair(IntPtr cls);

        [DllImport(ObjectiveCLibrary)]
        private static extern IntPtr object_setClass(IntPtr instance, IntPtr cls);

        [DllImport(ObjectiveCLibrary)]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool class_addMethod(
            IntPtr cls,
            IntPtr name,
            IntPtr implementation,
            IntPtr types);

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
