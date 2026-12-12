using NUnit.Framework;
using WindowStrike.Gameplay;

namespace WindowStrike.Tests
{
    public sealed class EnemyInstinctRulesTests
    {
        private const int Blocked = EnemyInstinctRules.Blocked;

        [Test]
        public void NoOpenLaneProducesNoStep()
        {
            var step = EnemyInstinctRules.ChooseStep(
                Blocked, Blocked, Blocked, Blocked,
                EnemyLaneStep.None, 0f, 0.5f);
            Assert.That(step, Is.EqualTo(EnemyLaneStep.None));
        }

        [Test]
        public void DrivesTheOnlyShorterLane()
        {
            var step = EnemyInstinctRules.ChooseStep(
                5, 4, 9, Blocked,
                EnemyLaneStep.None, 0f, 0.99f);
            Assert.That(step, Is.EqualTo(EnemyLaneStep.Right));
        }

        [Test]
        public void KeepsItsLaneWhileThatLaneIsStillShortest()
        {
            // Two equally short lanes: a tank already driving one of them must
            // not re-roll the decision every tick, or it trembles in place.
            for (var roll = 0f; roll < 1f; roll += 0.05f)
            {
                var step = EnemyInstinctRules.ChooseStep(
                    3, 3, 8, Blocked,
                    EnemyLaneStep.Left, 0.9f, roll);
                Assert.That(step, Is.EqualTo(EnemyLaneStep.Left), $"roll={roll}");
            }
        }

        [Test]
        public void EqualLanesAreARealCoinFlip()
        {
            // Variety is the whole point: the same board must produce more than
            // one answer across decisions, or a wave looks like a conveyor belt.
            var seen = new System.Collections.Generic.HashSet<EnemyLaneStep>();
            for (var roll = 0.01f; roll < 1f; roll += 0.02f)
            {
                seen.Add(EnemyInstinctRules.ChooseStep(
                    3, 3, 3, Blocked,
                    EnemyLaneStep.None, 0f, roll));
            }

            Assert.That(seen.Count, Is.GreaterThan(1));
        }

        [Test]
        public void NeverTakesAWorseLaneWithoutWander()
        {
            for (var roll = 0f; roll < 1f; roll += 0.01f)
            {
                var step = EnemyInstinctRules.ChooseStep(
                    5, 4, 9, Blocked,
                    EnemyLaneStep.None, 0f, roll);
                var distance = DistanceOf(step, 5, 4, 9, Blocked);
                Assert.That(distance, Is.EqualTo(4), $"roll={roll}");
            }
        }

        [Test]
        public void WanderMayTakeOneStepOfDetourButNeverTwo()
        {
            var detoured = false;
            for (var roll = 0f; roll < 1f; roll += 0.01f)
            {
                var step = EnemyInstinctRules.ChooseStep(
                    3, 4, 9, Blocked,
                    EnemyLaneStep.None, 0.9f, roll);
                var distance = DistanceOf(step, 3, 4, 9, Blocked);
                Assert.That(distance, Is.LessThanOrEqualTo(4), $"roll={roll}");
                if (distance == 4)
                {
                    detoured = true;
                }
            }

            Assert.That(detoured, Is.True, "wander must show up sometimes");
        }

        [Test]
        public void NeverReversesWhileAnotherLaneIsOpen()
        {
            // lastStep is Right, Left is one shorter, Down equally short: a
            // three-point turn here would look like a bug, so it takes Down.
            for (var roll = 0f; roll < 1f; roll += 0.02f)
            {
                var step = EnemyInstinctRules.ChooseStep(
                    1, 9, 1, Blocked,
                    EnemyLaneStep.Right, 0f, roll);
                Assert.That(step, Is.EqualTo(EnemyLaneStep.Down), $"roll={roll}");
            }
        }

        [Test]
        public void ReversesOnlyWhenItIsTheOnlyMove()
        {
            var step = EnemyInstinctRules.ChooseStep(
                1, 9, Blocked, Blocked,
                EnemyLaneStep.Right, 0f, 0.5f);
            Assert.That(step, Is.EqualTo(EnemyLaneStep.Left));
        }

        [Test]
        public void TemperamentIsDeterministicAndBounded()
        {
            var first = EnemyTemperament.FromSeed(12345);
            var second = EnemyTemperament.FromSeed(12345);

            Assert.That(second.Aggression, Is.EqualTo(first.Aggression));
            Assert.That(second.Patience, Is.EqualTo(first.Patience));
            Assert.That(second.Wander, Is.EqualTo(first.Wander));
            Assert.That(second.Label, Is.EqualTo(first.Label));

            foreach (var seed in new[] { 1, 7, 999, 12345, int.MaxValue })
            {
                var rolled = EnemyTemperament.FromSeed(seed);
                Assert.That(rolled.Aggression, Is.InRange(0.15f, 1f), $"seed={seed}");
                Assert.That(rolled.Patience, Is.InRange(0f, 1f), $"seed={seed}");
                Assert.That(rolled.Wander, Is.InRange(0f, 1f), $"seed={seed}");
                Assert.That(rolled.Label, Is.Not.Empty);
            }
        }

        [Test]
        public void DifferentSeedsProduceDifferentEnemies()
        {
            var labels = new System.Collections.Generic.HashSet<string>();
            var aggressions = new System.Collections.Generic.HashSet<int>();
            for (var seed = 1; seed <= 200; seed++)
            {
                var rolled = EnemyTemperament.FromSeed(seed);
                labels.Add(rolled.Label);
                aggressions.Add((int)(rolled.Aggression * 100f));
            }

            Assert.That(labels.Count, Is.GreaterThan(1));
            Assert.That(aggressions.Count, Is.GreaterThan(10));
        }

        [Test]
        public void FiresWhileDrivingWhenTheLaneIsClear()
        {
            Assert.That(
                EnemyInstinctRules.WantsShot(true, true, true, 0f, 0.5f),
                Is.True,
                "lined up: always shoot");
            Assert.That(
                EnemyInstinctRules.WantsShot(false, true, true, 1f, 0.1f),
                Is.True,
                "not lined up but an open lane towards the base: still shoot");
        }

        [Test]
        public void DoesNotWasteShellsIntoACoverOrAwayFromTheBase()
        {
            for (var roll = 0f; roll < 1f; roll += 0.05f)
            {
                Assert.That(
                    EnemyInstinctRules.WantsShot(true, false, true, 1f, roll),
                    Is.False,
                    "a shell into the window cover is a wasted shot");
                Assert.That(
                    EnemyInstinctRules.WantsShot(true, true, false, 1f, roll),
                    Is.False,
                    "never fire away from the base while detouring");
            }
        }

        [Test]
        public void BurstLengthStaysInTheOneToTwoRange()
        {
            Assert.That(EnemyInstinctRules.BurstLength(0f), Is.EqualTo(1));
            Assert.That(EnemyInstinctRules.BurstLength(1f), Is.EqualTo(2));
            Assert.That(EnemyInstinctRules.BurstLength(0.5f), Is.InRange(1, 2));
        }

        private static int DistanceOf(EnemyLaneStep step, int left, int right, int down, int up)
        {
            switch (step)
            {
                case EnemyLaneStep.Left:
                    return left;
                case EnemyLaneStep.Right:
                    return right;
                case EnemyLaneStep.Down:
                    return down;
                case EnemyLaneStep.Up:
                    return up;
                default:
                    return Blocked;
            }
        }
    }
}
