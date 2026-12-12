using NUnit.Framework;
using WindowStrike.Gameplay;

namespace WindowStrike.Tests
{
    public sealed class GameSessionStateTests
    {
        [Test]
        public void Classic_RespawnsUntilFinalDeathThenAllowsFreshAttempt()
        {
            var rules = WindowStrikeModeRules.For(WindowStrikeGameMode.Classic);
            var lives = rules.InitialReserveLives;
            Assert.AreEqual(GameSessionState.WaitingForPlayer, rules.ResolveState(false, lives, false, false));
            while (lives > 0)
            {
                Assert.AreEqual(GameSessionState.Playing, rules.ResolveState(false, lives, false, true));
                lives = rules.ApplyLifeLoss(lives);
                Assert.AreEqual(GameSessionState.Respawning, rules.ResolveState(true, lives, false, false));
            }

            Assert.AreEqual(GameSessionState.Playing, rules.ResolveState(false, 0, false, true));
            Assert.AreEqual(GameSessionState.Defeat, rules.ResolveState(true, rules.ApplyLifeLoss(0), false, false));
            Assert.AreEqual(GameSessionState.Playing, rules.ResolveState(false, rules.InitialReserveLives, false, true));
        }

        [Test]
        public void Unlimited_DeathNeverOpensDefeat()
        {
            var rules = WindowStrikeModeRules.For(WindowStrikeGameMode.Cheat);
            Assert.AreEqual(GameSessionState.Respawning, rules.ResolveState(true, -1, false, false));
        }

        [Test]
        public void Victory_DoesNotNeedControlButCannotOverrideFinalDeath()
        {
            var rules = WindowStrikeModeRules.For(WindowStrikeGameMode.Hard);
            Assert.AreEqual(GameSessionState.Victory, rules.ResolveState(false, 0, true, false));
            Assert.AreEqual(GameSessionState.Defeat, rules.ResolveState(true, -1, true, false));
        }
    }
}
