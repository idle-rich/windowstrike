using System;
using System.Collections.Generic;

namespace WindowStrike.Desktop
{
    /// <summary>
    /// Cross-platform mutable source used by the Mac/Editor desktop simulator
    /// and deterministic tests. It follows the same coordinate contract as Win32.
    /// </summary>
    public sealed class SimulatedDesktopWindowSource : IDesktopWindowSource
    {
        private readonly Dictionary<long, DesktopWindowSnapshot> _windows =
            new Dictionary<long, DesktopWindowSnapshot>();

        private long _nextRevision = 1;

        public DesktopWindowSnapshot Upsert(
            long windowId,
            PixelRect bounds,
            int processId = 0,
            DesktopWindowVisibility visibility = DesktopWindowVisibility.Visible)
        {
            if (windowId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(windowId));
            }

            DesktopWindowSnapshot current;
            if (_windows.TryGetValue(windowId, out current)
                && current.ProcessId == processId
                && current.Bounds == bounds
                && current.Visibility == visibility)
            {
                return current;
            }

            var snapshot = new DesktopWindowSnapshot(
                windowId,
                processId,
                bounds,
                visibility,
                _nextRevision++);

            _windows[windowId] = snapshot;
            return snapshot;
        }

        public bool Remove(long windowId)
        {
            return _windows.Remove(windowId);
        }

        public void Clear()
        {
            _windows.Clear();
        }

        public IReadOnlyList<DesktopWindowSnapshot> Capture()
        {
            var result = new List<DesktopWindowSnapshot>(_windows.Values);
            result.Sort((left, right) => left.WindowId.CompareTo(right.WindowId));
            return result;
        }
    }
}
