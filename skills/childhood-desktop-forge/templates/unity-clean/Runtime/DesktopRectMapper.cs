using UnityEngine;
using WindowStrike.Desktop;
using WindowStrike.RuntimeDesktop;

namespace ChildhoodForge
{
    /// <summary>
    /// Converts privacy-safe desktop rectangles into world-space rectangles.
    /// </summary>
    public static class DesktopRectMapper
    {
        public static Rect ToWorldRect(
            DesktopRuntime desktop,
            Camera camera,
            PixelRect bounds)
        {
            return ToWorldRect(desktop.CoordinateSpaceBounds, camera, bounds);
        }

        internal static Rect ToWorldRect(PixelRect space, Camera camera, PixelRect bounds)
        {
            var depth = Mathf.Abs(camera.transform.position.z);

            var topLeft = camera.ScreenToWorldPoint(new Vector3(
                DesktopCoordinateMapping.ToRenderX(
                    space, Screen.width, bounds.X),
                DesktopCoordinateMapping.ToRenderYFromTop(
                    space, Screen.height, bounds.Y),
                depth));
            var bottomRight = camera.ScreenToWorldPoint(new Vector3(
                DesktopCoordinateMapping.ToRenderX(
                    space, Screen.width, bounds.Right),
                DesktopCoordinateMapping.ToRenderYFromTop(
                    space, Screen.height, bounds.Bottom),
                depth));

            return Rect.MinMaxRect(
                topLeft.x,
                bottomRight.y,
                bottomRight.x,
                topLeft.y);
        }
    }
}
