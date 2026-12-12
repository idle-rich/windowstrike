using NUnit.Framework;
using WindowStrike.Desktop;

namespace WindowStrike.Tests
{
    public sealed class DesktopFocusGestureTests
    {
        private DesktopFocusGesture _focus;
        private (long Id, PixelRect Bounds)[] _frames;

        [SetUp]
        public void SetUp()
        {
            _focus = default;
            _frames = new[] { (1L, new PixelRect(10, 10, 300, 200)), (2L, new PixelRect(0, 0, 600, 400)) };
        }

        private DesktopFocusAction Sample(float time, bool active = false, bool press = false,
            bool held = false, int x = 20, int y = 20, bool dragged = false) =>
            _focus.Sample(time, active, press, held, dragged, x, y, _frames);

        [Test]
        public void SwitchWithoutMousePausesImmediately()
        {
            Assert.AreEqual(DesktopFocusAction.None, Sample(1, active: true));
            Assert.AreEqual(DesktopFocusAction.Pause, Sample(2));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ClickPausesOnReleaseWhetherFocusTransfersOnDownOrUp(bool active)
        {
            Assert.AreEqual(DesktopFocusAction.None, Sample(1, active, press: true, held: true));
            Assert.AreEqual(DesktopFocusAction.None, Sample(1.4f, held: true));
            Assert.AreEqual(DesktopFocusAction.Pause, Sample(2));
        }

        [Test]
        public void ClickBetweenFramesPausesAndNewClickCancelsPendingActivation()
        {
            _focus.AwaitActivation(1);
            Assert.AreEqual(DesktopFocusAction.None, Sample(1.03f));
            Assert.AreEqual(DesktopFocusAction.Pause, Sample(1.07f, press: true));
        }

        [TestCase(60, 300)]
        [TestCase(10, 350)]
        public void MoveOrResizeReclaimsOnceOnlyAfterRelease(int left, int width)
        {
            Assert.AreEqual(DesktopFocusAction.None, Sample(1, press: true, held: true, x: 312));
            _frames[0] = (1, new PixelRect(left, 10, width, 200));
            Assert.AreEqual(DesktopFocusAction.None, Sample(2, held: true, x: 362));
            Assert.AreEqual(DesktopFocusAction.Reclaim, Sample(3, x: 362));
            Assert.AreEqual(DesktopFocusAction.None, Sample(3.02f));
            Assert.AreEqual(DesktopFocusAction.None, Sample(3.04f, active: true));
            Assert.AreEqual(DesktopFocusAction.Pause, Sample(3.05f));
        }

        [Test]
        public void DelayedSnapshotAndLateFocusChangeStillCountAsADrag()
        {
            Sample(1, active: true, press: true, held: true);
            Assert.AreEqual(DesktopFocusAction.None, Sample(1.01f, active: true, dragged: true));
            _frames[0] = (1, new PixelRect(12, 10, 300, 200));
            Assert.AreEqual(DesktopFocusAction.Reclaim, Sample(1.12f));
        }

        [Test]
        public void SelectingTextOrMovingAnotherWindowDoesNotReclaimFocus()
        {
            Sample(1, press: true, held: true);
            _frames[1] = (2, new PixelRect(20, 20, 600, 400));
            Sample(2, x: 140);
            Assert.AreEqual(DesktopFocusAction.Pause, Sample(2.2f));
        }

        [Test]
        public void BlockedActivationFallsBackToPauseInsteadOfRunningWithoutControl()
        {
            _focus.AwaitActivation(1);
            Assert.AreEqual(DesktopFocusAction.Pause, Sample(1.5f));
        }
    }
}
