using NUnit.Framework;
using WindowStrike.Gameplay;

namespace WindowStrike.Tests
{
    public class WindowStrikeGameModeTests
    {
        [TestCase(WindowStrikeGameMode.Hard, 0, 1)]
        [TestCase(WindowStrikeGameMode.Classic, 2, 3)]
        [TestCase(WindowStrikeGameMode.Classic, 1, 2)]
        [TestCase(WindowStrikeGameMode.Classic, -1, 0)]
        [TestCase(WindowStrikeGameMode.Cheat, 3, 0)]
        public void RemainingLivesIncludesCurrentLife(WindowStrikeGameMode mode, int reserves, int expected)
        {
            Assert.AreEqual(expected, WindowStrikeModeRules.For(mode).RemainingLives(reserves));
        }

        [Test]
        public void HardModeEndsAfterFirstDeath()
        {
            var rules = WindowStrikeModeRules.For(WindowStrikeGameMode.Hard);

            Assert.AreEqual(1, rules.TotalLives);
            Assert.AreEqual(0, rules.InitialReserveLives);
            Assert.IsTrue(rules.IsGameOver(rules.ApplyLifeLoss(rules.InitialReserveLives)));
        }

        [Test]
        public void ClassicModeProvidesThreeTotalLives()
        {
            var rules = WindowStrikeModeRules.For(WindowStrikeGameMode.Classic);
            var reserves = rules.InitialReserveLives;

            Assert.AreEqual(3, rules.TotalLives);
            Assert.AreEqual(2, reserves);

            reserves = rules.ApplyLifeLoss(reserves);
            Assert.IsFalse(rules.IsGameOver(reserves));
            reserves = rules.ApplyLifeLoss(reserves);
            Assert.IsFalse(rules.IsGameOver(reserves));
            reserves = rules.ApplyLifeLoss(reserves);
            Assert.IsTrue(rules.IsGameOver(reserves));
        }

        [Test]
        public void CheatModeNeverConsumesItsLifeMarker()
        {
            var rules = WindowStrikeModeRules.For(WindowStrikeGameMode.Cheat);
            var reserves = rules.InitialReserveLives;

            for (var death = 0; death < 100; death++)
            {
                reserves = rules.ApplyLifeLoss(reserves);
            }

            Assert.IsTrue(rules.HasUnlimitedLives);
            Assert.AreEqual(rules.InitialReserveLives, reserves);
            Assert.IsFalse(rules.IsGameOver(reserves));
        }
    }
}
