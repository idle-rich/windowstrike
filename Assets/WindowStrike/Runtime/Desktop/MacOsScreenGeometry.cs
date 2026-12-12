using System;
using System.Runtime.InteropServices;
using WindowStrike.Desktop;

namespace WindowStrike.RuntimeDesktop
{
    /// <summary>
    /// Reads the macOS primary screen in Cocoa logical points. Unity's
    /// Display.systemWidth/systemHeight can switch from logical points to
    /// backing pixels while leaving native full screen on Retina displays.
    /// NSWindow frames and CoreGraphics window bounds both use logical points,
    /// so desktop projection must never use that transient Unity value.
    /// </summary>
    public static class MacOsScreenGeometry
    {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        private const string ObjectiveCLibrary = "/usr/lib/libobjc.A.dylib";

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect
        {
            public double X;
            public double Y;
            public double Width;
            public double Height;
        }
#endif

        // A previous desktop overlay can leave Unity remembering a full-display
        // content size. A titled menu also needs room for the menu bar and Dock.
        public static void FitTitleWindow()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            var screen = SendIntPtr(objc_getClass("NSScreen"), Selector("mainScreen"));
            if (screen == IntPtr.Zero)
                return;

            var visible = SendRect(screen, Selector("visibleFrame"));
            var scale = SendDouble(screen, Selector("backingScaleFactor"));
            var maxWidth = visible.Width * scale * 0.90;
            var maxHeight = visible.Height * scale * 0.84;
            if (maxWidth < 480 || maxHeight < 300)
                return;

            var width = UnityEngine.Screen.width;
            var height = UnityEngine.Screen.height;
            var ratio = Math.Min(maxWidth / width, maxHeight / height);
            if (ratio < 1 || UnityEngine.Screen.fullScreen)
            {
                ratio = Math.Min(1, ratio);
                UnityEngine.Screen.SetResolution((int)(width * ratio), (int)(height * ratio),
                    UnityEngine.FullScreenMode.Windowed);
            }
#endif
        }

        public static bool TryGetPrimaryScreenBounds(out PixelRect bounds)
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            var screenClass = objc_getClass("NSScreen");
            var screen = SendIntPtr(screenClass, Selector("mainScreen"));
            if (screen == IntPtr.Zero)
            {
                bounds = default;
                return false;
            }

            var frame = SendRect(screen, Selector("frame"));
            var width = (int)Math.Round(frame.Width);
            var height = (int)Math.Round(frame.Height);
            if (width <= 0 || height <= 0)
            {
                bounds = default;
                return false;
            }

            // The primary display is the origin of the desktop coordinate
            // space consumed by the current single-display prototype.
            bounds = new PixelRect(0, 0, width, height);
            return true;
#else
            bounds = default;
            return false;
#endif
        }

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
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
        private static extern NativeRect SendRect(IntPtr receiver, IntPtr selector);

        [DllImport(ObjectiveCLibrary, EntryPoint = "objc_msgSend")]
        private static extern double SendDouble(IntPtr receiver, IntPtr selector);
#endif
    }
}
