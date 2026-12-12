using NUnit.Framework;
using WindowStrike.Desktop;
using WindowStrike.Platforms;

namespace WindowStrike.Tests
{
    public sealed class PlatformSupportRulesTests
    {
        [Test]
        public void HasStandingHeadroom_ExactHeightIsSafe()
        {
            var platform = new PixelRect(100, 80, 400, 300);

            Assert.That(
                PlatformSupportRules.HasStandingHeadroom(platform, 0, 80),
                Is.True);
            Assert.That(
                PlatformSupportRules.HasStandingHeadroom(platform, 0, 81),
                Is.False);
        }

        [Test]
        public void CanEstablishSupport_RequiresDownwardTopEdgeCrossing()
        {
            var platform = new PixelRect(100, 200, 400, 300);

            Assert.That(
                PlatformSupportRules.CanEstablishSupport(
                    platform,
                    0,
                    60,
                    150,
                    190,
                    180,
                    205),
                Is.True);

            Assert.That(
                PlatformSupportRules.CanEstablishSupport(
                    platform,
                    0,
                    60,
                    150,
                    190,
                    205,
                    180),
                Is.False);
        }

        [Test]
        public void CanEstablishSupport_RequiresHeadroomAndHorizontalOverlap()
        {
            var platform = new PixelRect(100, 200, 400, 300);

            Assert.That(PlatformSupportRules.CanEstablishSupport(
                platform, 0, 201, 150, 190, 180, 205), Is.False);
            Assert.That(PlatformSupportRules.CanEstablishSupport(
                platform, 0, 60, 500, 540, 180, 205), Is.False);
        }

        [Test]
        public void IsExistingSupportStillValid_MovingWindowDoesNotCarryActor()
        {
            var original = new PixelRect(100, 200, 400, 300);
            var moved = new PixelRect(120, 160, 400, 300);

            Assert.That(
                PlatformSupportRules.IsExistingSupportStillValid(
                    original,
                    150,
                    190,
                    200),
                Is.True);
            Assert.That(
                PlatformSupportRules.IsExistingSupportStillValid(
                    moved,
                    150,
                    190,
                    200),
                Is.False);
        }
    }
}
