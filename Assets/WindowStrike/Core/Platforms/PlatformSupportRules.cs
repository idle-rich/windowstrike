using WindowStrike.Desktop;

namespace WindowStrike.Platforms
{
    /// <summary>
    /// Pure top-edge support rules shared by the Mac simulator and Windows runtime.
    /// Pixel Y grows downwards.
    /// </summary>
    public static class PlatformSupportRules
    {
        public static bool HasStandingHeadroom(
            PixelRect platformBounds,
            int screenTopY,
            int actorStandingHeightPixels)
        {
            return platformBounds.IsValid
                && actorStandingHeightPixels > 0
                && platformBounds.Y - screenTopY >= actorStandingHeightPixels;
        }

        public static bool CrossesTopEdgeFromAbove(
            PixelRect platformBounds,
            int actorLeft,
            int actorRight,
            int previousFeetY,
            int nextFeetY)
        {
            return platformBounds.HorizontallyOverlaps(actorLeft, actorRight)
                && nextFeetY >= previousFeetY
                && previousFeetY <= platformBounds.Y
                && nextFeetY >= platformBounds.Y;
        }

        public static bool CanEstablishSupport(
            PixelRect platformBounds,
            int screenTopY,
            int actorStandingHeightPixels,
            int actorLeft,
            int actorRight,
            int previousFeetY,
            int nextFeetY,
            bool isMobileEnemy,
            int mobileEnemyOccupancy)
        {
            if (!HasStandingHeadroom(
                    platformBounds,
                    screenTopY,
                    actorStandingHeightPixels))
            {
                return false;
            }

            if (isMobileEnemy
                && mobileEnemyOccupancy >= WindowPlatformRegistry.MaximumMobileEnemiesPerPlatform)
            {
                return false;
            }

            return CrossesTopEdgeFromAbove(
                platformBounds,
                actorLeft,
                actorRight,
                previousFeetY,
                nextFeetY);
        }

        public static bool IsExistingSupportStillValid(
            PixelRect platformBounds,
            int actorLeft,
            int actorRight,
            int actorFeetY,
            int pixelTolerance = 1)
        {
            return platformBounds.HorizontallyOverlaps(actorLeft, actorRight)
                && actorFeetY >= platformBounds.Y - pixelTolerance
                && actorFeetY <= platformBounds.Y + pixelTolerance;
        }
    }
}
