using System;
using System.Collections.Generic;
using NUnit.Framework;
using WindowStrike.Desktop;
using WindowStrike.Platforms;

namespace WindowStrike.Tests
{
    public sealed class FixedEnemyPlacementRulesTests
    {
        [TestCase(1f, -8f, 9f, 0f, false)]
        [TestCase(5f, -8f, -1f, -3f, false)]
        [TestCase(0f, 2f, 0f, 2f, true)]
        [TestCase(5f, -8f, 0f, -8f, true)]
        public void DeploymentReservesRespawnPathAndCurrentPlayer(
            float spawnX, float spawnY, float playerX, float playerY, bool expected)
        {
            Assert.That(FixedEnemyPlacementRules.IsClearOfPlayer(spawnX, spawnY, playerX, playerY),
                Is.EqualTo(expected));
        }

        [Test]
        public void TryChooseSpawnX_AlwaysExceedsQuarterScreenSeparation()
        {
            var existing = new List<float> { 300f };
            var platform = new PixelRect(0, 200, 1000, 300);

            for (var index = 0; index < 100; index++)
            {
                float spawnX;
                var chosen = FixedEnemyPlacementRules.TryChooseSpawnX(
                    platform,
                    1000,
                    existing,
                    0f,
                    index / 100f,
                    out spawnX);

                Assert.That(chosen, Is.True);
                Assert.That(Math.Abs(spawnX - existing[0]), Is.GreaterThan(250f));
            }
        }

        [Test]
        public void TryChooseSpawnX_RejectsFullyBlockedOverlappingWindow()
        {
            var existing = new List<float> { 300f };
            var overlappingPlatform = new PixelRect(200, 200, 200, 300);

            float spawnX;
            Assert.That(
                FixedEnemyPlacementRules.TryChooseSpawnX(
                    overlappingPlatform,
                    1000,
                    existing,
                    0f,
                    0.5f,
                    out spawnX),
                Is.False);
        }

        [Test]
        public void CanAddToSourceWindow_NarrowWindowAllowsOnlyOne()
        {
            Assert.That(
                FixedEnemyPlacementRules.CanAddToSourceWindow(249, 1000, 0),
                Is.True);
            Assert.That(
                FixedEnemyPlacementRules.CanAddToSourceWindow(249, 1000, 1),
                Is.False);
            Assert.That(
                FixedEnemyPlacementRules.CanAddToSourceWindow(250, 1000, 1),
                Is.True);
        }
    }
}
