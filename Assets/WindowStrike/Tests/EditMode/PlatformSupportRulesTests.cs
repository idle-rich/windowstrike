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
                    205,
                    false,
                    0),
                Is.True);

            Assert.That(
                PlatformSupportRules.CanEstablishSupport(
                    platform,
                    0,
                    60,
                    150,
                    190,
                    205,
                    180,
                    false,
                    0),
                Is.False);
        }

        [Test]
        public void CanEstablishSupport_FourthMobileEnemyFallsThroughButPlayerDoesNot()
        {
            var platform = new PixelRect(100, 200, 400, 300);

            var mobileEnemySupported = PlatformSupportRules.CanEstablishSupport(
                platform,
                0,
                60,
                150,
                190,
                180,
                205,
                true,
                3);
            var playerSupported = PlatformSupportRules.CanEstablishSupport(
                platform,
                0,
                60,
                150,
                190,
                180,
                205,
                false,
                3);

            Assert.That(mobileEnemySupported, Is.False);
            Assert.That(playerSupported, Is.True);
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
