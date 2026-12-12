using System;
using System.Collections.Generic;
using WindowStrike.Desktop;

namespace WindowStrike.Platforms
{
    /// <summary>
    /// Chooses fixed-enemy positions in desktop pixels. Keeping this geometry
    /// outside Unity makes the global separation rule deterministic and testable.
    /// </summary>
    public static class FixedEnemyPlacementRules
    {
        private const float MinimumScreenWidthFraction = 0.25f;
        private const float StrictSeparationEpsilonPixels = 1f;

        private readonly struct HorizontalInterval
        {
            public HorizontalInterval(float left, float right)
            {
                Left = left;
                Right = right;
            }

            public float Left { get; }

            public float Right { get; }

            public float Length => Math.Max(0f, Right - Left);
        }

        public static float MinimumHorizontalSeparation(int screenWidth)
        {
            return Math.Max(0, screenWidth) * MinimumScreenWidthFraction;
        }

        // Deltas from the actor's centre to the enemy's feet in world units.
        // Reserve the entire fall from the respawn marker, not just its start.
        public static bool IsClearOfPlayer(float spawnDx, float spawnDy, float playerDx, float playerDy)
        {
            const float horizontalClearance = 3.5f;
            const float headroom = 1.5f;
            const float enemyHeightWithMargin = 6f;
            return (Math.Abs(spawnDx) >= horizontalClearance || spawnDy > headroom)
                && (Math.Abs(playerDx) >= horizontalClearance
                    || playerDy > headroom || playerDy < -enemyHeightWithMargin);
        }

        public static bool CanAddToSourceWindow(
            int windowWidth,
            int screenWidth,
            int existingSourceEnemyCount)
        {
            return existingSourceEnemyCount <= 0
                || windowWidth >= MinimumHorizontalSeparation(screenWidth);
        }

        public static bool TryChooseSpawnX(
            PixelRect platformBounds,
            int screenWidth,
            IReadOnlyList<float> occupiedScreenXs,
            float edgePaddingPixels,
            float random01,
            out float screenX)
        {
            screenX = 0f;
            if (!platformBounds.IsValid || screenWidth <= 0)
            {
                return false;
            }

            var padding = Math.Max(0f, edgePaddingPixels);
            var left = Math.Max(0f, platformBounds.X + padding);
            var right = Math.Min(screenWidth, platformBounds.Right - padding);
            if (right <= left)
            {
                return false;
            }

            var legalIntervals = new List<HorizontalInterval>
            {
                new HorizontalInterval(left, right)
            };
            var minimumSeparation = MinimumHorizontalSeparation(screenWidth);

            if (occupiedScreenXs != null)
            {
                for (var occupiedIndex = 0;
                     occupiedIndex < occupiedScreenXs.Count;
                     occupiedIndex++)
                {
                    var forbiddenLeft = occupiedScreenXs[occupiedIndex]
                        - minimumSeparation;
                    var forbiddenRight = occupiedScreenXs[occupiedIndex]
                        + minimumSeparation;
                    var nextIntervals = new List<HorizontalInterval>();

                    for (var intervalIndex = 0;
                         intervalIndex < legalIntervals.Count;
                         intervalIndex++)
                    {
                        var interval = legalIntervals[intervalIndex];
                        if (forbiddenRight < interval.Left
                            || forbiddenLeft > interval.Right)
                        {
                            nextIntervals.Add(interval);
                            continue;
                        }

                        var leftRemainderRight = forbiddenLeft
                            - StrictSeparationEpsilonPixels;
                        if (leftRemainderRight > interval.Left)
                        {
                            nextIntervals.Add(
                                new HorizontalInterval(
                                    interval.Left,
                                    Math.Min(interval.Right, leftRemainderRight)));
                        }

                        var rightRemainderLeft = forbiddenRight
                            + StrictSeparationEpsilonPixels;
                        if (rightRemainderLeft < interval.Right)
                        {
                            nextIntervals.Add(
                                new HorizontalInterval(
                                    Math.Max(interval.Left, rightRemainderLeft),
                                    interval.Right));
                        }
                    }

                    legalIntervals = nextIntervals;
                    if (legalIntervals.Count == 0)
                    {
                        return false;
                    }
                }
            }

            var totalLength = 0f;
            for (var index = 0; index < legalIntervals.Count; index++)
            {
                totalLength += legalIntervals[index].Length;
            }

            if (totalLength <= 0f)
            {
                return false;
            }

            var clampedRandom = Math.Max(0f, Math.Min(0.999999f, random01));
            var distance = clampedRandom * totalLength;
            for (var index = 0; index < legalIntervals.Count; index++)
            {
                var interval = legalIntervals[index];
                if (distance <= interval.Length)
                {
                    screenX = interval.Left + distance;
                    return true;
                }

                distance -= interval.Length;
            }

            screenX = legalIntervals[legalIntervals.Count - 1].Right;
            return true;
        }
    }
}
