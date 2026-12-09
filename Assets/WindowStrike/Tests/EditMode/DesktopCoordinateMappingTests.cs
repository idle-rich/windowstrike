using NUnit.Framework;
using WindowStrike.Desktop;

namespace WindowStrike.Tests
{
    public sealed class DesktopCoordinateMappingTests
    {
        [Test]
        public void MapsRetinaDesktopPointsIntoRenderPixels()
        {
            var desktop = new PixelRect(0, 0, 1920, 1080);

            Assert.That(
                DesktopCoordinateMapping.ToRenderX(desktop, 3840, 480f),
                Is.EqualTo(960f));
            Assert.That(
                DesktopCoordinateMapping.ToRenderYFromTop(desktop, 2160, 270f),
                Is.EqualTo(1620f));
        }

        [Test]
        public void MapsDesktopEdgesToRenderEdges()
        {
            var desktop = new PixelRect(0, 0, 1920, 1080);

            Assert.That(
                DesktopCoordinateMapping.ToRenderX(desktop, 3840, desktop.Right),
                Is.EqualTo(3840f));
            Assert.That(
                DesktopCoordinateMapping.ToRenderYFromTop(
                    desktop,
                    2160,
                    desktop.Bottom),
                Is.EqualTo(0f));
        }
    }
}
