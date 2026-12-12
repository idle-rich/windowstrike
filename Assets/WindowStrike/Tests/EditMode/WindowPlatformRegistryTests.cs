using NUnit.Framework;
using WindowStrike.Desktop;
using WindowStrike.Platforms;

namespace WindowStrike.Tests
{
    public sealed class WindowPlatformRegistryTests
    {
        [Test]
        public void ApplySnapshot_AddsUpdatesAndRemovesPlatforms()
        {
            var source = new SimulatedDesktopWindowSource();
            var registry = new WindowPlatformRegistry();

            source.Upsert(1, new PixelRect(100, 200, 400, 300));
            source.Upsert(2, new PixelRect(600, 300, 300, 200));
            registry.ApplySnapshot(source.Capture(), 1.0);

            Assert.That(registry.Count, Is.EqualTo(2));

            source.Upsert(1, new PixelRect(120, 220, 400, 300));
            source.Remove(2);
            registry.ApplySnapshot(source.Capture(), 2.0);

            WindowPlatformState platform;
            Assert.That(registry.Count, Is.EqualTo(1));
            Assert.That(registry.TryGet(1, out platform), Is.True);
            Assert.That(platform.Bounds, Is.EqualTo(new PixelRect(120, 220, 400, 300)));
            Assert.That(platform.StableSinceSeconds, Is.EqualTo(2.0));
        }

        [Test]
        public void ApplySnapshot_HiddenWindowRemovesPlatform()
        {
            var source = new SimulatedDesktopWindowSource();
            var registry = new WindowPlatformRegistry();

            source.Upsert(1, new PixelRect(100, 200, 400, 300));
            registry.ApplySnapshot(source.Capture(), 1.0);
            Assert.That(registry.TryGet(1, out var removed), Is.True);
            Assert.That(registry.TryAcquireSlot(1, 101, 1), Is.True);
            source.Upsert(
                1,
                new PixelRect(100, 200, 400, 300),
                visibility: DesktopWindowVisibility.Minimized);
            registry.ApplySnapshot(source.Capture(), 2.0);

            Assert.That(registry.Count, Is.Zero);
            Assert.That(removed.Occupancy, Is.Zero);
            Assert.That(registry.TryAcquireSlot(1, 101, 1), Is.False);
            Assert.That(registry.ReleaseSlot(1, 101), Is.False);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(3)]
        [TestCase(8)]
        public void TryAcquireSlot_LimitsNewClaimsToProvidedCapacity(int capacity)
        {
            var source = new SimulatedDesktopWindowSource();
            var registry = new WindowPlatformRegistry();
            source.Upsert(1, new PixelRect(100, 200, 400, 300));
            registry.ApplySnapshot(source.Capture(), 1.0);

            for (var actor = 1; actor <= capacity; actor++)
                Assert.That(registry.TryAcquireSlot(1, actor, capacity), Is.True);

            Assert.That(registry.TryAcquireSlot(1, capacity + 1, capacity), Is.False);
            Assert.That(registry.TryGet(1, out var platform), Is.True);
            Assert.That(platform.Occupancy, Is.EqualTo(capacity));
            // Geometry stays usable by actors who do not reserve slots.
            Assert.That(PlatformSupportRules.CanEstablishSupport(
                platform.Bounds, 0, 60, 150, 190, 180, 205), Is.True);
        }

        [Test]
        public void TryAcquireSlot_DuplicatesAreIdempotentAndReleaseFreesSlot()
        {
            var source = new SimulatedDesktopWindowSource();
            var registry = new WindowPlatformRegistry();
            source.Upsert(1, new PixelRect(100, 200, 400, 300));
            registry.ApplySnapshot(source.Capture(), 1.0);

            Assert.That(registry.TryAcquireSlot(1, 101, 2), Is.True);
            Assert.That(registry.TryAcquireSlot(1, 101, 2), Is.True);
            Assert.That(registry.TryAcquireSlot(1, 102, 2), Is.True);
            Assert.That(registry.TryAcquireSlot(1, 102, 1), Is.True);
            Assert.That(registry.TryAcquireSlot(1, 103, 2), Is.False);
            Assert.That(registry.ReleaseSlot(1, 102), Is.True);
            Assert.That(registry.ReleaseSlot(1, 102), Is.False);
            Assert.That(registry.TryAcquireSlot(1, 103, 2), Is.True);
        }

        [Test]
        public void Clear_DropsAllClaimsAndAllowsFreshPlatformWithSameId()
        {
            var source = new SimulatedDesktopWindowSource();
            var registry = new WindowPlatformRegistry();
            source.Upsert(1, new PixelRect(100, 200, 400, 300));
            registry.ApplySnapshot(source.Capture(), 1.0);
            Assert.That(registry.TryGet(1, out var original), Is.True);
            Assert.That(registry.TryAcquireSlot(1, 101, 1), Is.True);

            registry.Clear();
            Assert.That(original.Occupancy, Is.Zero);
            Assert.That(registry.Platforms, Is.Empty);
            registry.ApplySnapshot(source.Capture(), 2.0);
            Assert.That(registry.TryAcquireSlot(1, 102, 1), Is.True);
        }

        [Test]
        public void TryAcquireSlot_RejectsInvalidArguments()
        {
            var registry = new WindowPlatformRegistry();
            Assert.Throws<System.ArgumentOutOfRangeException>(() => registry.TryAcquireSlot(1, 0, 1));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => registry.TryAcquireSlot(1, 101, -1));
        }
    }
}
