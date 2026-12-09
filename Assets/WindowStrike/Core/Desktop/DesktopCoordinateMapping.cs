using System;

namespace WindowStrike.Desktop
{
    /// <summary>
    /// Maps top-left desktop coordinates into Unity's bottom-left render-pixel
    /// coordinates. macOS Retina displays can expose different desktop and
    /// render sizes, so gameplay must never mix these spaces directly.
    /// </summary>
    public static class DesktopCoordinateMapping
    {
        public static float ToRenderX(
            PixelRect desktopSpace,
            int renderWidth,
            float desktopX)
        {
            Validate(desktopSpace, renderWidth, 1);
            return (desktopX - desktopSpace.X)
                * renderWidth / desktopSpace.Width;
        }

        public static float ToRenderYFromTop(
            PixelRect desktopSpace,
            int renderHeight,
            float desktopY)
        {
            Validate(desktopSpace, 1, renderHeight);
            return renderHeight - (desktopY - desktopSpace.Y)
                * renderHeight / desktopSpace.Height;
        }

        private static void Validate(
            PixelRect desktopSpace,
            int renderWidth,
            int renderHeight)
        {
            if (desktopSpace.Width <= 0 || desktopSpace.Height <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(desktopSpace),
                    "Desktop coordinate space must have positive dimensions.");
            }

            if (renderWidth <= 0 || renderHeight <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(renderWidth),
                    "Render dimensions must be positive.");
            }
        }
    }
}
