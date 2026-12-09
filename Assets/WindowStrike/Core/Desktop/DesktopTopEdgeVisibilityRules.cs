using System;
using System.Collections.Generic;

namespace WindowStrike.Desktop
{
    /// <summary>
    /// Removes portions of a window top edge hidden by windows in front of it.
    /// Native window lists are expected in front-to-back order.
    /// </summary>
    public static class DesktopTopEdgeVisibilityRules
    {
        private readonly struct HorizontalSegment
        {
            public HorizontalSegment(int left, int right)
            {
                Left = left;
                Right = right;
            }

            public int Left { get; }

            public int Right { get; }

            public int Width => Right - Left;
        }

        public static bool TryFindLargestVisibleSegment(
            PixelRect windowBounds,
            IReadOnlyList<PixelRect> frontWindowBounds,
            int minimumVisibleWidth,
            out PixelRect visibleBounds)
        {
            visibleBounds = default;
            if (!windowBounds.IsValid
                || frontWindowBounds == null
                || minimumVisibleWidth <= 0)
            {
                return false;
            }

            var segments = new List<HorizontalSegment>
            {
                new HorizontalSegment(windowBounds.X, windowBounds.Right)
            };

            for (var occluderIndex = 0;
                 occluderIndex < frontWindowBounds.Count;
                 occluderIndex++)
            {
                var occluder = frontWindowBounds[occluderIndex];
                if (!occluder.IsValid
                    || occluder.Y > windowBounds.Y
                    || occluder.Bottom <= windowBounds.Y)
                {
                    continue;
                }

                var coveredLeft = Math.Max(windowBounds.X, occluder.X);
                var coveredRight = Math.Min(windowBounds.Right, occluder.Right);
                if (coveredRight <= coveredLeft)
                {
                    continue;
                }

                var remaining = new List<HorizontalSegment>(segments.Count + 1);
                for (var segmentIndex = 0;
                     segmentIndex < segments.Count;
                     segmentIndex++)
                {
                    var segment = segments[segmentIndex];
                    if (coveredRight <= segment.Left || coveredLeft >= segment.Right)
                    {
                        remaining.Add(segment);
                        continue;
                    }

                    if (coveredLeft > segment.Left)
                    {
                        remaining.Add(
                            new HorizontalSegment(
                                segment.Left,
                                Math.Min(coveredLeft, segment.Right)));
                    }

                    if (coveredRight < segment.Right)
                    {
                        remaining.Add(
                            new HorizontalSegment(
                                Math.Max(coveredRight, segment.Left),
                                segment.Right));
                    }
                }

                segments = remaining;
                if (segments.Count == 0)
                {
                    return false;
                }
            }

            var largest = default(HorizontalSegment);
            for (var index = 0; index < segments.Count; index++)
            {
                if (segments[index].Width > largest.Width)
                {
                    largest = segments[index];
                }
            }

            if (largest.Width < minimumVisibleWidth)
            {
                return false;
            }

            visibleBounds = new PixelRect(
                largest.Left,
                windowBounds.Y,
                largest.Width,
                windowBounds.Height);
            return true;
        }
    }
}
