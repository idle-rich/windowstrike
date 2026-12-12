using System;
using System.Collections.Generic;

namespace WindowStrike.Desktop
{
    /// <summary>
    /// Normalizes native window geometry to the primary desktop without
    /// inspecting titles, thumbnails or application content.
    /// </summary>
    public static class DesktopWindowFilterRules
    {
        // A top-edge platform needs exposed support. A region retains the whole
        // screen-clipped footprint, even where other windows overlap it.
        public static bool TryProjectWindow(
            PixelRect bounds,
            IReadOnlyList<PixelRect> foreground,
            int minimumWidth,
            int minimumHeight,
            bool useTopEdges,
            out PixelRect projected)
        {
            projected = default;
            if (minimumWidth <= 0 || minimumHeight <= 0
                || bounds.Width < minimumWidth || bounds.Height < minimumHeight)
            {
                return false;
            }

            if (useTopEdges)
            {
                return DesktopTopEdgeVisibilityRules.TryFindLargestVisibleSegment(
                    bounds, foreground, minimumWidth, out projected);
            }

            projected = bounds;
            return true;
        }

        public static bool TryClipToScreen(
            PixelRect rawBounds,
            PixelRect screenBounds,
            int minimumVisibleWidth,
            int minimumVisibleHeight,
            out PixelRect clippedBounds)
        {
            clippedBounds = default;
            if (!rawBounds.IsValid
                || !screenBounds.IsValid
                || minimumVisibleWidth <= 0
                || minimumVisibleHeight <= 0)
            {
                return false;
            }

            var left = Math.Max(rawBounds.X, screenBounds.X);
            var top = Math.Max(rawBounds.Y, screenBounds.Y);
            var right = Math.Min(rawBounds.Right, screenBounds.Right);
            var bottom = Math.Min(rawBounds.Bottom, screenBounds.Bottom);
            var width = right - left;
            var height = bottom - top;

            if (width < minimumVisibleWidth || height < minimumVisibleHeight)
            {
                return false;
            }

            clippedBounds = new PixelRect(left, top, width, height);
            return true;
        }
    }
}
