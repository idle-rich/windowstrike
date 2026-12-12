using NUnit.Framework;
using UnityEngine;
using WindowStrike.RuntimeDesktop;

namespace WindowStrike.Tests
{
    [TestFixture(RuntimePlatform.OSXPlayer)]
    [TestFixture(RuntimePlatform.WindowsPlayer)]
    public sealed class DesktopOverlayInteractionTests
    {
        private readonly RuntimePlatform _platform;
        private GameObject _host;
        private DesktopOverlayWindowRuntimeBase _overlay;

        public DesktopOverlayInteractionTests(RuntimePlatform platform)
        {
            _platform = platform;
        }

        [SetUp]
        public void SetUp()
        {
            // Keep native window initialization and Update out of EditMode tests.
            _host = new GameObject("Overlay test") { hideFlags = HideFlags.HideAndDontSave };
            _host.SetActive(false);
            _overlay = _platform == RuntimePlatform.OSXPlayer
                ? (DesktopOverlayWindowRuntimeBase)_host.AddComponent<MacOsOverlayWindowRuntime>()
                : _host.AddComponent<WindowsOverlayWindowRuntime>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_host);
        }

        [Test]
        public void SwitchingSourceOrPressingF9_CannotDisableDialogClicks()
        {
            _overlay.SetSimulatorActive(true);
            _overlay.SetInteractionRequired(true);
            _overlay.SetSimulatorActive(false);
            _overlay.SetClickThrough(true);
            Assert.IsFalse(_overlay.ClickThrough);

            _overlay.SetInteractionRequired(false);
            Assert.IsTrue(_overlay.ClickThrough);
        }

        [Test]
        public void ClosingDialogInSimulator_LeavesItsControlsClickable()
        {
            _overlay.SetSimulatorActive(true);
            _overlay.SetInteractionRequired(true);
            _overlay.SetInteractionRequired(false);
            _overlay.SetClickThrough(true);
            Assert.IsFalse(_overlay.ClickThrough);

            _overlay.SetSimulatorActive(false);
            Assert.IsTrue(_overlay.ClickThrough);
        }

        [Test]
        public void PauseOverridesSimulator_OnlyHoveredControlCapturesClicks()
        {
            _overlay.SetSimulatorActive(true);
            _overlay.SetRegionOnly(true);
            Assert.IsTrue(_overlay.ClickThrough);
            _overlay.SetPointerRegionInteractive(true);
            Assert.IsFalse(_overlay.ClickThrough);
            _overlay.SetPointerRegionInteractive(false);
            Assert.IsTrue(_overlay.ClickThrough);

            _overlay.SetRegionOnly(false);
            _overlay.ResumeKeyboardControl();
            Assert.IsFalse(_overlay.ClickThrough);
        }

        [Test]
        public void F9PreferenceSurvivesDialogPauseAndSourceChanges()
        {
            _overlay.SetClickThrough(false);
            _overlay.SetInteractionRequired(true);
            _overlay.SetRegionOnly(true);
            _overlay.SetInteractionRequired(false);
            _overlay.SetClickThrough(true);
            Assert.IsTrue(_overlay.ClickThrough);

            _overlay.SetRegionOnly(false);
            _overlay.ResumeKeyboardControl();
            _overlay.SetSimulatorActive(true);
            _overlay.SetSimulatorActive(false);
            Assert.IsFalse(_overlay.ClickThrough);
            _overlay.SetClickThrough(true);
            Assert.IsTrue(_overlay.ClickThrough);
        }
    }
}
