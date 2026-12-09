using System;

namespace WindowStrike.Desktop
{
    /// <summary>
    /// Normalizes native window geometry to the primary desktop without
    /// inspecting titles, thumbnails or application content.
    /// </summary>
    public static class DesktopWindowFilterRules
    {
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
