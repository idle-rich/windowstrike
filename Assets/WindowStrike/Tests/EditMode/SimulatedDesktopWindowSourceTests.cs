using NUnit.Framework;
using WindowStrike.Desktop;

namespace WindowStrike.Tests
{
    public sealed class SimulatedDesktopWindowSourceTests
    {
        [Test]
        public void Upsert_UnchangedGeometryKeepsRevision()
        {
            var source = new SimulatedDesktopWindowSource();
            var bounds = new PixelRect(20, 30, 400, 300);

            var first = source.Upsert(10, bounds);
            var second = source.Upsert(10, bounds);

            Assert.That(second.Revision, Is.EqualTo(first.Revision));
            Assert.That(source.Capture().Count, Is.EqualTo(1));
        }

        [Test]
        public void Upsert_ChangedGeometryIncrementsRevision()
        {
            var source = new SimulatedDesktopWindowSource();

            var first = source.Upsert(10, new PixelRect(20, 30, 400, 300));
            var second = source.Upsert(10, new PixelRect(21, 30, 400, 300));

            Assert.That(second.Revision, Is.GreaterThan(first.Revision));
        }
    }
}
