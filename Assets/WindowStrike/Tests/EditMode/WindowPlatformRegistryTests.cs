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
            source.Upsert(
                1,
                new PixelRect(100, 200, 400, 300),
                visibility: DesktopWindowVisibility.Minimized);
            registry.ApplySnapshot(source.Capture(), 2.0);

            Assert.That(registry.Count, Is.Zero);
        }

        [Test]
        public void MobileEnemyOccupancy_AllowsThreeAndRejectsFourth()
        {
            var source = new SimulatedDesktopWindowSource();
            var registry = new WindowPlatformRegistry();
            source.Upsert(1, new PixelRect(100, 200, 400, 300));
            registry.ApplySnapshot(source.Capture(), 1.0);

            Assert.That(registry.TryAcquireMobileEnemy(1, 101), Is.True);
            Assert.That(registry.TryAcquireMobileEnemy(1, 102), Is.True);
            Assert.That(registry.TryAcquireMobileEnemy(1, 103), Is.True);
            Assert.That(registry.TryAcquireMobileEnemy(1, 104), Is.False);

            WindowPlatformState platform;
            Assert.That(registry.TryGet(1, out platform), Is.True);
            Assert.That(platform.MobileEnemyOccupancy, Is.EqualTo(3));
        }

        [Test]
        public void MobileEnemyOccupancy_DuplicateAcquireIsIdempotentAndReleaseFreesSlot()
        {
            var source = new SimulatedDesktopWindowSource();
            var registry = new WindowPlatformRegistry();
            source.Upsert(1, new PixelRect(100, 200, 400, 300));
            registry.ApplySnapshot(source.Capture(), 1.0);

            Assert.That(registry.TryAcquireMobileEnemy(1, 101), Is.True);
            Assert.That(registry.TryAcquireMobileEnemy(1, 101), Is.True);
            Assert.That(registry.TryAcquireMobileEnemy(1, 102), Is.True);
            Assert.That(registry.TryAcquireMobileEnemy(1, 103), Is.True);
            Assert.That(registry.TryAcquireMobileEnemy(1, 104), Is.False);
            Assert.That(registry.ReleaseMobileEnemy(1, 102), Is.True);
            Assert.That(registry.TryAcquireMobileEnemy(1, 104), Is.True);
        }
    }
}
