namespace WindowStrike.Desktop
{
    public enum DesktopWindowVisibility
    {
        Visible,
        Hidden,
        Minimized,
        Cloaked
    }

    /// <summary>
    /// Privacy-safe geometry produced by a desktop adapter. Window titles,
    /// thumbnails and application contents are deliberately absent.
    /// </summary>
    public readonly struct DesktopWindowSnapshot
    {
        public DesktopWindowSnapshot(
            long windowId,
            int processId,
            PixelRect bounds,
            DesktopWindowVisibility visibility,
            long revision)
        {
            WindowId = windowId;
            ProcessId = processId;
            Bounds = bounds;
            Visibility = visibility;
            Revision = revision;
        }

        public long WindowId { get; }

        public int ProcessId { get; }

        public PixelRect Bounds { get; }

        public DesktopWindowVisibility Visibility { get; }

        public long Revision { get; }
    }
}
