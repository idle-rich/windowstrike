using NUnit.Framework;
using WindowStrike.Desktop;

namespace WindowStrike.Tests
{
    public sealed class PixelRectTests
    {
        [Test]
        public void Contains_UsesExclusiveRightAndBottomEdges()
        {
            var screen = new PixelRect(0, 0, 1920, 1080);

            Assert.That(screen.Contains(new PixelRect(100, 100, 500, 400)), Is.True);
            Assert.That(screen.Contains(new PixelRect(1900, 100, 21, 100)), Is.False);
            Assert.That(screen.Contains(new PixelRect(0, 0, 1920, 1080)), Is.True);
        }

        [Test]
        public void HorizontallyOverlaps_TouchingEdgeIsNotOverlap()
        {
            var platform = new PixelRect(100, 200, 300, 200);

            Assert.That(platform.HorizontallyOverlaps(50, 100), Is.False);
            Assert.That(platform.HorizontallyOverlaps(400, 450), Is.False);
            Assert.That(platform.HorizontallyOverlaps(399, 450), Is.True);
        }
    }
}
