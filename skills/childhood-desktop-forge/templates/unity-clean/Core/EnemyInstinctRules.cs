using System;

namespace WindowStrike.Gameplay
{
    /// <summary>One of the four axles a tank may drive on.</summary>
    public enum EnemyLaneStep
    {
        None = 0,
        Left = 1,
        Right = 2,
        Down = 3,
        Up = 4
    }

    /// <summary>
    /// The part of an enemy that is rolled once, at spawn, and then kept.
    ///
    /// Identical enemies are the fastest way to make a wave feel like a
    /// conveyor belt: every tank picks the same lane, fires on the same beat
    /// and dies in the same order. Rolling a temperament per spawn gives the
    /// same rules a different rhythm without weakening them - the enemy still
    /// only ever wants the base.
    /// </summary>
    public readonly struct EnemyTemperament
    {
        /// <summary>0..1. How eagerly it shoots: drives fire rate and burst size.</summary>
        public readonly float Aggression;

        /// <summary>0..1. How often it stops for a deliberate shot instead of rolling on.</summary>
        public readonly float Patience;

        /// <summary>0..1. How often it takes the scenic lane when two are equal.</summary>
        public readonly float Wander;

        /// <summary>Short label for logs and the heartbeat.</summary>
        public readonly string Label;

        /// <summary>The seed this temperament was rolled from.</summary>
        public readonly int Seed;

        public EnemyTemperament(
            float aggression,
            float patience,
            float wander,
            string label,
            int seed)
        {
            Aggression = aggression;
            Patience = patience;
            Wander = wander;
            Label = label;
            Seed = seed;
        }

        /// <summary>
        /// Rolls a temperament from a seed. Deterministic: the same seed always
        /// produces the same enemy, which is what makes a replay or a bug
        /// report worth anything.
        /// </summary>
        public static EnemyTemperament FromSeed(int seed)
        {
            var state = unchecked((uint)seed * 2654435761u) + 1013904223u;
            if (state == 0u)
            {
                state = 0x9E3779B9u;
            }

            var aggression = 0.15f + NextUnit(ref state) * 0.85f;
            var patience = NextUnit(ref state);
            var wander = NextUnit(ref state);

            return new EnemyTemperament(
                aggression,
                patience,
                wander,
                LabelFor(aggression, patience, wander),
                seed);
        }

        public override string ToString()
        {
            return Label;
        }

        private static string LabelFor(float aggression, float patience, float wander)
        {
            if (wander >= 0.66f)
            {
                return "cagey";
            }

            if (patience >= 0.66f)
            {
                return "ambusher";
            }

            return aggression >= 0.66f ? "bold" : "steady";
        }

        private static float NextUnit(ref uint state)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (state & 0xFFFFFFu) / (float)0x1000000;
        }
    }

    /// <summary>
    /// How an enemy decides, in pure math so it can be tested without Unity.
    ///
    /// The base is still the only objective. What is added here is *variety*:
    /// two lanes of equal length are a coin flip, a tank occasionally takes the
    /// long way round, and a tank fires while it drives instead of waiting for
    /// the one frame where it is perfectly lined up with the base.
    /// </summary>
    public static class EnemyInstinctRules
    {
        public const int Blocked = int.MaxValue;

        /// <summary>
        /// Picks the axle to drive, given the four neighbour distances of the
        /// shared distance field.
        ///
        /// Distance to the base only ever shrinks by one per cell, so the four
        /// neighbours contain at most one or two "correct" answers. Those ties
        /// are where the randomness goes: the enemy is never wrong, it is
        /// merely not always predictable.
        /// </summary>
        /// <param name="left">Field distance of the cell to the left, or <see cref="Blocked"/>.</param>
        /// <param name="right">Field distance of the cell to the right, or <see cref="Blocked"/>.</param>
        /// <param name="down">Field distance of the cell below, or <see cref="Blocked"/>.</param>
        /// <param name="up">Field distance of the cell above, or <see cref="Blocked"/>.</param>
        /// <param name="lastStep">The axle it is driving right now.</param>
        /// <param name="wander">0..1 chance of accepting one step of detour.</param>
        /// <param name="roll">Uniform 0..1 sample, one per decision.</param>
        public static EnemyLaneStep ChooseStep(
            int left,
            int right,
            int down,
            int up,
            EnemyLaneStep lastStep,
            float wander,
            float roll)
        {
            var best = Min4(left, right, down, up);
            if (best == Blocked)
            {
                return EnemyLaneStep.None;
            }

            // Still on a shortest lane: keep driving it. Re-deciding every
            // tick makes the tank flip between two equal-length lanes and
            // tremble in place, which reads as "the AI is broken".
            if (DistanceOf(lastStep, left, right, down, up) == best)
            {
                return lastStep;
            }

            var limit = roll < wander ? best + 1 : best;

            // A tank that instantly turns 180 degrees reads as a bug, not a
            // decision, so a reversal is only allowed when it is the only move.
            var count = CountEligible(left, right, down, up, lastStep, limit, false);
            var allowReverse = count == 0;
            if (allowReverse)
            {
                count = CountEligible(left, right, down, up, lastStep, limit, true);
            }

            if (count == 0)
            {
                return EnemyLaneStep.None;
            }

            // Decorrelate from the detour roll: reusing it would bias every
            // detour towards the same direction and the variety would vanish.
            var pick = roll * 7.31f;
            pick -= (float)Math.Floor(pick);
            var index = (int)(pick * count);
            if (index >= count)
            {
                index = count - 1;
            }

            return NthEligible(
                left, right, down, up, lastStep, limit, allowReverse, index);
        }

        /// <summary>
        /// Whether a driving tank should pull the trigger this frame.
        ///
        /// The old rule was "fire only when exactly lined up with the base",
        /// which for a tank that also has to navigate means almost never. A
        /// lane is clear or it is not: if the lane ahead is open and it points
        /// towards the objective's side of the map, keep firing while driving.
        /// Whatever is standing in that lane - including the player - takes the
        /// hit, which is exactly the incidental damage the contract allows.
        /// </summary>
        /// <param name="aligned">Muzzle is lined up with the objective.</param>
        /// <param name="laneClear">The lane ahead is free for the full range.</param>
        /// <param name="headingTowardsTarget">
        /// The lane points at the objective's side of the map, not away from it.
        /// </param>
        public static bool WantsShot(
            bool aligned,
            bool laneClear,
            bool headingTowardsTarget,
            float aggression,
            float roll)
        {
            if (!laneClear || !headingTowardsTarget)
            {
                return false;
            }

            if (aligned)
            {
                return true;
            }

            // Suppressive fire along the heading. It is aimed at the base's
            // side of the map, never at the player, so a shell that kills the
            // player is still an accident of standing in the lane.
            return roll < 0.12f + aggression * 0.5f;
        }

        /// <summary>
        /// The stop-and-shoot beat: a short pause before the next lane, so a
        /// wave does not advance like a marching band.
        /// </summary>
        public static bool ShouldHold(float patience, float roll)
        {
            return roll < patience * 0.14f;
        }

        /// <summary>
        /// How many shells a stationary gun sends per volley, 1..2. Three was
        /// enough to delete a base in one reload cycle and left the player no
        /// moment to answer the gun.
        /// </summary>
        public static int BurstLength(float aggression)
        {
            return 1 + (int)(aggression * 1.4f);
        }

        public static EnemyLaneStep Opposite(EnemyLaneStep step)
        {
            switch (step)
            {
                case EnemyLaneStep.Left:
                    return EnemyLaneStep.Right;
                case EnemyLaneStep.Right:
                    return EnemyLaneStep.Left;
                case EnemyLaneStep.Down:
                    return EnemyLaneStep.Up;
                case EnemyLaneStep.Up:
                    return EnemyLaneStep.Down;
                default:
                    return EnemyLaneStep.None;
            }
        }

        private static int DistanceOf(
            EnemyLaneStep step,
            int left,
            int right,
            int down,
            int up)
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

        private static bool IsEligible(
            EnemyLaneStep step,
            int distance,
            EnemyLaneStep lastStep,
            int limit,
            bool allowReverse)
        {
            if (distance > limit)
            {
                return false;
            }

            return allowReverse || step != Opposite(lastStep);
        }

        private static int CountEligible(
            int left,
            int right,
            int down,
            int up,
            EnemyLaneStep lastStep,
            int limit,
            bool allowReverse)
        {
            var count = 0;
            if (IsEligible(EnemyLaneStep.Left, left, lastStep, limit, allowReverse))
            {
                count++;
            }

            if (IsEligible(EnemyLaneStep.Right, right, lastStep, limit, allowReverse))
            {
                count++;
            }

            if (IsEligible(EnemyLaneStep.Down, down, lastStep, limit, allowReverse))
            {
                count++;
            }

            if (IsEligible(EnemyLaneStep.Up, up, lastStep, limit, allowReverse))
            {
                count++;
            }

            return count;
        }

        private static EnemyLaneStep NthEligible(
            int left,
            int right,
            int down,
            int up,
            EnemyLaneStep lastStep,
            int limit,
            bool allowReverse,
            int index)
        {
            var seen = 0;

            if (IsEligible(EnemyLaneStep.Left, left, lastStep, limit, allowReverse))
            {
                if (seen == index)
                {
                    return EnemyLaneStep.Left;
                }

                seen++;
            }

            if (IsEligible(EnemyLaneStep.Right, right, lastStep, limit, allowReverse))
            {
                if (seen == index)
                {
                    return EnemyLaneStep.Right;
                }

                seen++;
            }

            if (IsEligible(EnemyLaneStep.Down, down, lastStep, limit, allowReverse))
            {
                if (seen == index)
                {
                    return EnemyLaneStep.Down;
                }

                seen++;
            }

            if (IsEligible(EnemyLaneStep.Up, up, lastStep, limit, allowReverse))
            {
                if (seen == index)
                {
                    return EnemyLaneStep.Up;
                }
            }

            return EnemyLaneStep.None;
        }

        private static int Min4(int left, int right, int down, int up)
        {
            var best = left;
            if (right < best)
            {
                best = right;
            }

            if (down < best)
            {
                best = down;
            }

            if (up < best)
            {
                best = up;
            }

            return best;
        }
    }
}
