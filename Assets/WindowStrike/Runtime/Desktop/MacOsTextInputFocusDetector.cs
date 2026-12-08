using System;
using System.Runtime.InteropServices;
using System.Text;
using WindowStrike.Desktop;

namespace WindowStrike.RuntimeDesktop
{
    /// <summary>
    /// Uses macOS Accessibility to distinguish an actual editable text control
    /// from ordinary focus changes such as clicking or dragging a window.
    /// It reads only role metadata and never reads the control's text value.
    /// </summary>
    public static class MacOsTextInputFocusDetector
    {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        private const string ApplicationServices =
            "/System/Library/Frameworks/ApplicationServices.framework/ApplicationServices";
        private const string CoreFoundation =
            "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
        private const string ObjectiveCLibrary = "/usr/lib/libobjc.A.dylib";
        private const uint Utf8Encoding = 0x08000100;
        private const int AxSuccess = 0;

        private static readonly IntPtr FocusedElementAttribute =
            CreateString("AXFocusedUIElement");
        private static readonly IntPtr RoleAttribute = CreateString("AXRole");
        private static readonly IntPtr SubroleAttribute = CreateString("AXSubrole");
        private static readonly IntPtr SelectedTextRangeAttribute =
            CreateString("AXSelectedTextRange");
        private static bool _authorizationPromptRequested;
#endif

        public static bool RequestAuthorizationIfNeeded()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            if (AXIsProcessTrusted())
            {
                return true;
            }

            if (_authorizationPromptRequested)
            {
                return false;
            }

            _authorizationPromptRequested = true;
            var promptKey = CreateString("AXTrustedCheckOptionPrompt");
            var numberClass = objc_getClass("NSNumber");
            var promptValue = SendIntPtrBool(
                numberClass,
                Selector("numberWithBool:"),
                true);
            var dictionaryClass = objc_getClass("NSDictionary");
            var options = SendIntPtrIntPtrIntPtr(
                dictionaryClass,
                Selector("dictionaryWithObject:forKey:"),
                promptValue,
                promptKey);
            var trusted = AXIsProcessTrustedWithOptions(options);
            CFRelease(promptKey);
            return trusted;
#else
            return false;
#endif
        }

        public static bool IsAuthorized()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            return AXIsProcessTrusted();
#else
            return true;
#endif
        }

        public static bool IsEditableTextInputFocused()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            if (!AXIsProcessTrusted())
            {
                return false;
            }

            var systemElement = AXUIElementCreateSystemWide();
            if (systemElement == IntPtr.Zero)
            {
                return false;
            }

            IntPtr focusedElement = IntPtr.Zero;
            try
            {
                if (AXUIElementCopyAttributeValue(
                        systemElement,
                        FocusedElementAttribute,
                        out focusedElement) != AxSuccess
                    || focusedElement == IntPtr.Zero)
                {
                    return false;
                }

                var role = CopyStringAttribute(focusedElement, RoleAttribute);
                var subrole = CopyStringAttribute(focusedElement, SubroleAttribute);
                if (TextInputFocusRules.IsMacOsEditableTextRole(role, subrole))
                {
                    return true;
                }

                // Custom editors may expose a non-standard role. A writable
                // selected-text range is the accessibility contract for an
                // editable text element. This checks metadata only and never
                // asks the target application for selected or entered text.
                return AXUIElementIsAttributeSettable(
                    focusedElement,
                    SelectedTextRangeAttribute,
                    out var selectedTextRangeIsSettable) == AxSuccess
                    && selectedTextRangeIsSettable;
            }
            finally
            {
                if (focusedElement != IntPtr.Zero)
                {
                    CFRelease(focusedElement);
                }

                CFRelease(systemElement);
            }
#else
            return false;
#endif
        }

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        private static string CopyStringAttribute(
            IntPtr element,
            IntPtr attribute)
        {
            if (AXUIElementCopyAttributeValue(
                    element,
                    attribute,
                    out var value) != AxSuccess
                || value == IntPtr.Zero)
            {
                return null;
            }

            try
            {
                var length = CFStringGetLength(value);
                var maximumBytes = CFStringGetMaximumSizeForEncoding(
                    length,
                    Utf8Encoding) + 1;
                if (maximumBytes <= 1 || maximumBytes > 4096)
                {
                    return null;
                }

                var buffer = new StringBuilder((int)maximumBytes);
                return CFStringGetCString(
                    value,
                    buffer,
                    maximumBytes,
                    Utf8Encoding)
                    ? buffer.ToString()
                    : null;
            }
            finally
            {
                CFRelease(value);
            }
        }

        private static IntPtr CreateString(string value)
        {
            return CFStringCreateWithCString(
                IntPtr.Zero,
                value,
                Utf8Encoding);
        }

        private static IntPtr Selector(string name)
        {
            return sel_registerName(name);
        }

        [DllImport(ApplicationServices)]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool AXIsProcessTrusted();

        [DllImport(ApplicationServices)]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool AXIsProcessTrustedWithOptions(IntPtr options);

        [DllImport(ApplicationServices)]
        private static extern IntPtr AXUIElementCreateSystemWide();

        [DllImport(ApplicationServices)]
        private static extern int AXUIElementCopyAttributeValue(
            IntPtr element,
            IntPtr attribute,
            out IntPtr value);

        [DllImport(ApplicationServices)]
        private static extern int AXUIElementIsAttributeSettable(
            IntPtr element,
            IntPtr attribute,
            [MarshalAs(UnmanagedType.I1)] out bool settable);

        [DllImport(CoreFoundation)]
        private static extern IntPtr CFStringCreateWithCString(
            IntPtr allocator,
            string value,
            uint encoding);

        [DllImport(CoreFoundation)]
        private static extern long CFStringGetLength(IntPtr value);

        [DllImport(CoreFoundation)]
        private static extern long CFStringGetMaximumSizeForEncoding(
            long length,
            uint encoding);

        [DllImport(CoreFoundation)]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool CFStringGetCString(
            IntPtr value,
            StringBuilder buffer,
            long bufferSize,
            uint encoding);

        [DllImport(CoreFoundation)]
        private static extern void CFRelease(IntPtr value);

        [DllImport(ObjectiveCLibrary)]
        private static extern IntPtr objc_getClass(string name);

        [DllImport(ObjectiveCLibrary)]
        private static extern IntPtr sel_registerName(string name);

        [DllImport(ObjectiveCLibrary, EntryPoint = "objc_msgSend")]
        private static extern IntPtr SendIntPtrBool(
            IntPtr receiver,
            IntPtr selector,
            [MarshalAs(UnmanagedType.I1)] bool value);

        [DllImport(ObjectiveCLibrary, EntryPoint = "objc_msgSend")]
        private static extern IntPtr SendIntPtrIntPtrIntPtr(
            IntPtr receiver,
            IntPtr selector,
            IntPtr firstValue,
            IntPtr secondValue);
#endif
    }
}
