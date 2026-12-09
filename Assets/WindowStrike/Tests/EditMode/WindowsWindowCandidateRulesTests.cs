using NUnit.Framework;
using WindowStrike.Desktop;

namespace WindowStrike.Tests
{
    public sealed class WindowsWindowCandidateRulesTests
    {
        [Test]
        public void OrdinaryOtherProcessWindow_IsEligible()
        {
            Assert.That(
                WindowsWindowCandidateRules.IsEligible(
                    200,
                    100,
                    true,
                    false,
                    false,
                    false,
                    false,
                    false,
                    false,
                    false),
                Is.True);
        }

        [TestCase(100, true, false, false, false, false, false, false)]
        [TestCase(200, false, false, false, false, false, false, false)]
        [TestCase(200, true, true, false, false, false, false, false)]
        [TestCase(200, true, false, true, false, false, false, false)]
        [TestCase(200, true, false, false, true, false, false, false)]
        [TestCase(200, true, false, false, false, true, false, false)]
        [TestCase(200, true, false, false, false, false, true, false)]
        [TestCase(200, true, false, false, false, false, false, true)]
        public void UnsafeCandidate_IsRejected(
            int processId,
            bool isVisible,
            bool isMinimized,
            bool isCloaked,
            bool isChild,
            bool isToolWindow,
            bool isNoActivate,
            bool isInputTransparent)
        {
            Assert.That(
                WindowsWindowCandidateRules.IsEligible(
                    processId,
                    100,
                    isVisible,
                    isMinimized,
                    isCloaked,
                    isChild,
                    isToolWindow,
                    isNoActivate,
                    isInputTransparent,
                    false),
                Is.False);
        }

        [Test]
        public void KnownSystemSurface_IsRejected()
        {
            Assert.That(
                WindowsWindowCandidateRules.IsEligible(
                    200,
                    100,
                    true,
                    false,
                    false,
                    false,
                    false,
                    false,
                    false,
                    true),
                Is.False);
        }

        [Test]
        public void CrossScreenWindow_IsRejected()
        {
            var primary = new PixelRect(0, 0, 1920, 1080);

            Assert.That(
                WindowsWindowCandidateRules.IsFullyInsidePrimaryScreen(
                    new PixelRect(-1, 100, 500, 500),
                    primary),
                Is.False);
            Assert.That(
                WindowsWindowCandidateRules.IsFullyInsidePrimaryScreen(
                    new PixelRect(100, 100, 500, 500),
                    primary),
                Is.True);
        }
    }
}
