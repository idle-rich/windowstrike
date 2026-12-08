using NUnit.Framework;
using WindowStrike.Desktop;

namespace WindowStrike.Tests
{
    public sealed class TextInputFocusRulesTests
    {
        [TestCase("AXTextField", null)]
        [TestCase("AXTextArea", null)]
        [TestCase("AXComboBox", null)]
        [TestCase("AXGroup", "AXSearchField")]
        [TestCase("AXGroup", "AXSecureTextField")]
        public void MacOsEditableRolesAreAccepted(string role, string subrole)
        {
            Assert.That(
                TextInputFocusRules.IsMacOsEditableTextRole(role, subrole),
                Is.True);
        }

        [TestCase("AXButton")]
        [TestCase("AXWindow")]
        [TestCase("AXStaticText")]
        public void MacOsOrdinaryControlsAreRejected(string role)
        {
            Assert.That(
                TextInputFocusRules.IsMacOsEditableTextRole(role),
                Is.False);
        }

        [TestCase("Edit")]
        [TestCase("RICHEDIT50W")]
        [TestCase("RichEditD2DPT")]
        [TestCase("Scintilla")]
        [TestCase("WindowsForms10.EDIT.app.0.2bf8098_r8_ad1")]
        public void WindowsEditableClassesAreAccepted(string className)
        {
            Assert.That(
                TextInputFocusRules.IsWindowsEditableControlClass(className),
                Is.True);
        }

        [TestCase("Button")]
        [TestCase("CabinetWClass")]
        [TestCase("Chrome_WidgetWin_1")]
        [TestCase(null)]
        public void WindowsOrdinaryControlsAreRejected(string className)
        {
            Assert.That(
                TextInputFocusRules.IsWindowsEditableControlClass(className),
                Is.False);
        }
    }
}
