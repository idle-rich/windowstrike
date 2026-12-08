namespace WindowStrike.Desktop
{
    /// <summary>
    /// Pure eligibility rules for Win32 top-level windows. Native interop only
    /// supplies facts; this class keeps policy deterministic and testable.
    /// </summary>
    public static class WindowsWindowCandidateRules
    {
        public static bool IsEligible(
            int processId,
            int ownProcessId,
            bool isVisible,
            bool isMinimized,
            bool isCloaked,
            bool isChild,
            bool isToolWindow,
            bool isNoActivate,
            bool isInputTransparent,
            bool isKnownSystemSurface)
        {
            return processId > 0
                && processId != ownProcessId
                && isVisible
                && !isMinimized
                && !isCloaked
                && !isChild
                && !isToolWindow
                && !isNoActivate
                && !isInputTransparent
                && !isKnownSystemSurface;
        }

        public static bool IsFullyInsidePrimaryScreen(
            PixelRect windowBounds,
            PixelRect primaryScreenBounds)
        {
            return windowBounds.IsValid
                && primaryScreenBounds.Contains(windowBounds);
        }
    }
}
