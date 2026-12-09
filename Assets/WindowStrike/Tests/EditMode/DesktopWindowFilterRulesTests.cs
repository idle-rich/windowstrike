using NUnit.Framework;
using WindowStrike.Desktop;

namespace WindowStrike.Tests
{
    public sealed class DesktopWindowFilterRulesTests
    {
        [Test]
        public void TryClipToScreen_ClipsPartiallyVisibleWindow()
        {
            PixelRect clipped;
            var visible = DesktopWindowFilterRules.TryClipToScreen(
                new PixelRect(-120, 200, 500, 400),
                new PixelRect(0, 0, 1920, 1080),
                180,
                80,
                out clipped);

            Assert.That(visible, Is.True);
            Assert.That(clipped, Is.EqualTo(new PixelRect(0, 200, 380, 400)));
        }

        [Test]
        public void TryClipToScreen_RejectsWindowOnAnotherDisplay()
        {
            PixelRect clipped;
            Assert.That(
                DesktopWindowFilterRules.TryClipToScreen(
                    new PixelRect(-1400, 100, 1200, 700),
                    new PixelRect(0, 0, 1920, 1080),
                    180,
                    80,
                    out clipped),
                Is.False);
        }

        [Test]
        public void TryClipToScreen_RejectsTinyUtilitySurface()
        {
            PixelRect clipped;
            Assert.That(
                DesktopWindowFilterRules.TryClipToScreen(
                    new PixelRect(400, 200, 120, 40),
                    new PixelRect(0, 0, 1920, 1080),
                    180,
                    80,
                    out clipped),
                Is.False);
        }
    }
}
