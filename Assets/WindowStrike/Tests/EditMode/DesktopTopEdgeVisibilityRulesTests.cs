using System.Collections.Generic;
using NUnit.Framework;
using WindowStrike.Desktop;

namespace WindowStrike.Tests
{
    public sealed class DesktopTopEdgeVisibilityRulesTests
    {
        [Test]
        public void TryFindLargestVisibleSegment_RejectsFullyCoveredTop()
        {
            PixelRect visible;
            Assert.That(
                DesktopTopEdgeVisibilityRules.TryFindLargestVisibleSegment(
                    new PixelRect(200, 300, 600, 500),
                    new[] { new PixelRect(100, 100, 800, 400) },
                    180,
                    out visible),
                Is.False);
        }

        [Test]
        public void TryFindLargestVisibleSegment_ChoosesLargestUncoveredPiece()
        {
            PixelRect visible;
            var found = DesktopTopEdgeVisibilityRules.TryFindLargestVisibleSegment(
                new PixelRect(100, 300, 1000, 500),
                new[] { new PixelRect(400, 200, 300, 300) },
                180,
                out visible);

            Assert.That(found, Is.True);
            Assert.That(visible, Is.EqualTo(new PixelRect(700, 300, 400, 500)));
        }

        [Test]
        public void TryFindLargestVisibleSegment_IgnoresWindowBelowTopEdge()
        {
            PixelRect visible;
            var bounds = new PixelRect(100, 300, 800, 500);
            var found = DesktopTopEdgeVisibilityRules.TryFindLargestVisibleSegment(
                bounds,
                new List<PixelRect> { new PixelRect(200, 301, 600, 400) },
                180,
                out visible);

            Assert.That(found, Is.True);
            Assert.That(visible, Is.EqualTo(bounds));
        }
    }
}
