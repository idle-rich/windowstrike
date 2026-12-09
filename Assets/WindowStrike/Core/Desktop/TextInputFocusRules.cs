using System;

namespace WindowStrike.Desktop
{
    /// <summary>
    /// Pure platform-name rules used after the native accessibility layer has
    /// resolved the currently focused control. Keeping these rules in Core
    /// makes the pause decision testable without a live desktop session.
    /// </summary>
    public static class TextInputFocusRules
    {
        public static bool IsMacOsEditableTextRole(
            string role,
            string subrole = null)
        {
            return IsOneOf(
                    role,
                    "AXTextField",
                    "AXTextArea",
                    "AXComboBox",
                    "AXDateField",
                    "AXTimeField")
                || IsOneOf(
                    subrole,
                    "AXSearchField",
                    "AXSecureTextField");
        }

        public static bool IsWindowsEditableControlClass(string className)
        {
            if (string.IsNullOrEmpty(className))
            {
                return false;
            }

            return string.Equals(className, "Edit", StringComparison.OrdinalIgnoreCase)
                || className.StartsWith("RichEdit", StringComparison.OrdinalIgnoreCase)
                || string.Equals(className, "Scintilla", StringComparison.OrdinalIgnoreCase)
                || className.StartsWith(
                    "WindowsForms10.EDIT",
                    StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsOneOf(string value, params string[] candidates)
        {
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            for (var index = 0; index < candidates.Length; index++)
            {
                if (string.Equals(value, candidates[index], StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
