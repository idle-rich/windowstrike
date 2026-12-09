using System;
using System.Runtime.InteropServices;
using System.Text;
using WindowStrike.Desktop;

namespace WindowStrike.RuntimeDesktop
{
    /// <summary>
    /// Distinguishes a Windows text caret or standard editable control from an
    /// ordinary foreground-window change. No text value is read.
    /// </summary>
    internal static class WindowsTextInputFocusDetector
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [StructLayout(LayoutKind.Sequential)]
        private struct GuiThreadInfo
        {
            public int Size;
            public int Flags;
            public IntPtr ActiveWindow;
            public IntPtr FocusWindow;
            public IntPtr CaptureWindow;
            public IntPtr MenuOwnerWindow;
            public IntPtr MoveSizeWindow;
            public IntPtr CaretWindow;
            public NativeRect CaretRect;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }
#endif

        public static bool IsEditableTextInputFocused()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            var foregroundWindow = GetForegroundWindow();
            if (foregroundWindow == IntPtr.Zero)
            {
                return false;
            }

            var threadId = GetWindowThreadProcessId(
                foregroundWindow,
                out _);
            var threadInfo = new GuiThreadInfo
            {
                Size = Marshal.SizeOf<GuiThreadInfo>()
            };
            if (threadId == 0 || !GetGUIThreadInfo(threadId, ref threadInfo))
            {
                return false;
            }

            if (threadInfo.CaretWindow != IntPtr.Zero)
            {
                return true;
            }

            if (threadInfo.FocusWindow == IntPtr.Zero)
            {
                return false;
            }

            var className = new StringBuilder(256);
            return GetClassName(
                    threadInfo.FocusWindow,
                    className,
                    className.Capacity) > 0
                && TextInputFocusRules.IsWindowsEditableControlClass(
                    className.ToString());
#else
            return false;
#endif
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(
            IntPtr window,
            out uint processId);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetGUIThreadInfo(
            uint threadId,
            ref GuiThreadInfo threadInfo);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(
            IntPtr window,
            StringBuilder className,
            int maximumCount);
#endif
    }
}
