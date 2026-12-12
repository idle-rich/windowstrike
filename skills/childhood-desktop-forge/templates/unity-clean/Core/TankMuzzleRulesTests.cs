using NUnit.Framework;
using WindowStrike.Gameplay;

namespace WindowStrike.Tests
{
    public sealed class TankMuzzleRulesTests
    {
        [Test]
        public void DrivingPointsTheMuzzle()
        {
            TankMuzzleRules.MuzzleAfter(0f, 1f, 1f, 0f, out var x, out var y);
            Assert.That(x, Is.EqualTo(1f), "press right, the barrel turns right");
            Assert.That(y, Is.EqualTo(0f));
        }

        [Test]
        public void StandingStillKeepsTheLastHeading()
        {
            // Release the key and the gun keeps pointing where the tank last
            // drove - the player keeps shooting that way without re-aiming.
            TankMuzzleRules.MuzzleAfter(-1f, 0f, 0f, 0f, out var x, out var y);
            Assert.That(x, Is.EqualTo(-1f));
            Assert.That(y, Is.EqualTo(0f));

            TankMuzzleRules.MuzzleAfter(0f, 0f, 0f, -1f, out x, out y);
            Assert.That(x, Is.EqualTo(0f));
            Assert.That(y, Is.EqualTo(-1f));
        }

        [Test]
        public void FreshTankFacesUp()
        {
            TankMuzzleRules.MuzzleAfter(0f, 0f, 0f, 0f, out var x, out var y);
            Assert.That(x, Is.EqualTo(0f));
            Assert.That(y, Is.EqualTo(1f));
        }

        [Test]
        public void MuzzleIsNeverDiagonal()
        {
            var inputs = new[] { -1f, 0f, 1f };
            foreach (var mx in inputs)
            {
                foreach (var my in inputs)
                {
                    foreach (var dx in inputs)
                    {
                        foreach (var dy in inputs)
                        {
                            TankMuzzleRules.MuzzleAfter(
                                mx, my, dx, dy, out var x, out var y);

                            Assert.That(
                                x == 0f || y == 0f,
                                Is.True,
                                $"muzzle({mx},{my}) drive({dx},{dy}) gave ({x},{y})");
                            Assert.That(
                                x != 0f || y != 0f,
                                Is.True,
                                "the barrel always points somewhere");
                        }
                    }
                }
            }
        }

        [Test]
        public void OnlyTheDriveCanTurnTheMuzzle()
        {
            // The muzzle is a pure function of (old muzzle, drive). There is no
            // third argument through which a mouse or a second key set could
            // turn the gun, which is what keeps it a one-input game.
            var headings = new[]
            {
                new[] { 0f, 1f }, new[] { 1f, 0f }, new[] { 0f, -1f }, new[] { -1f, 0f }
            };

            foreach (var heading in headings)
            {
                TankMuzzleRules.MuzzleAfter(
                    heading[0], heading[1], 0f, 0f, out var x, out var y);
                Assert.That(x, Is.EqualTo(heading[0]));
                Assert.That(y, Is.EqualTo(heading[1]));
            }
        }

        [Test]
        public void PointsAtAcceptsWhatIsInFrontOnly()
        {
            Assert.That(TankMuzzleRules.PointsAt(1f, 0f, 5f, 0f), Is.True);
            Assert.That(TankMuzzleRules.PointsAt(1f, 0f, 5f, 0.4f), Is.True,
                "a target a little off the barrel is still in the lane");
            Assert.That(TankMuzzleRules.PointsAt(1f, 0f, 0f, 5f), Is.False,
                "straight to the side is not in front of the gun");
            Assert.That(TankMuzzleRules.PointsAt(1f, 0f, -5f, 0f), Is.False,
                "behind the tank is behind the tank");
            Assert.That(TankMuzzleRules.PointsAt(1f, 0f, 1f, 1f), Is.False,
                "a diagonal is not a lane, so the bot must drive first");
            Assert.That(TankMuzzleRules.PointsAt(1f, 0f, 0f, 0f), Is.False);
        }

        [Test]
        public void LaneCoversTheWidthOfAShell()
        {
            // The firing test a tank actually uses: a shell with a finite width
            // down a lane, not an angle measurement.
            Assert.That(TankMuzzleRules.LaneCovers(1f, 0f, 6f, 0.35f, 0.5f), Is.True,
                "slightly off the centre line still gets hit");
            Assert.That(TankMuzzleRules.LaneCovers(1f, 0f, 6f, 0.7f, 0.5f), Is.False,
                "a hull width off the lane is a clean miss");
            Assert.That(TankMuzzleRules.LaneCovers(1f, 0f, -6f, 0.1f, 0.5f), Is.False,
                "same lane, opposite direction: behind the muzzle");
            Assert.That(TankMuzzleRules.LaneCovers(0f, 1f, 0.2f, 4f, 0.5f), Is.True);
            Assert.That(TankMuzzleRules.LaneCovers(0f, 1f, 3f, 4f, 0.5f), Is.False);
            Assert.That(TankMuzzleRules.LaneCovers(0f, 0f, 1f, 0f, 0.5f), Is.False);
            Assert.That(TankMuzzleRules.LaneCovers(1f, 0f, 0f, 0f, 0.5f), Is.False);
        }
    }
}
