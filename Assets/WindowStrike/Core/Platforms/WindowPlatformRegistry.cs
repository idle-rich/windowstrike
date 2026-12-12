using System;
using System.Collections.Generic;
using WindowStrike.Desktop;

namespace WindowStrike.Platforms
{
    /// <summary>
    /// Reconciles privacy-safe desktop snapshots into gameplay platforms.
    /// Geometry tracks window identity. Games opt into slots for limited occupants.
    /// </summary>
    public sealed class WindowPlatformRegistry
    {
        private readonly Dictionary<long, WindowPlatformState> _platforms =
            new Dictionary<long, WindowPlatformState>();
        private readonly HashSet<long> _eligibleWindowIds = new HashSet<long>();
        private readonly List<long> _removedWindowIds = new List<long>();

        public int Count => _platforms.Count;

        public Dictionary<long, WindowPlatformState>.ValueCollection Platforms =>
            _platforms.Values;

        public void ApplySnapshot(
            IReadOnlyList<DesktopWindowSnapshot> windows,
            double nowSeconds)
        {
            if (windows == null)
            {
                throw new ArgumentNullException(nameof(windows));
            }

            _eligibleWindowIds.Clear();

            for (var index = 0; index < windows.Count; index++)
            {
                var window = windows[index];
                if (!IsEligible(window))
                {
                    continue;
                }

                _eligibleWindowIds.Add(window.WindowId);

                WindowPlatformState platform;
                if (!_platforms.TryGetValue(window.WindowId, out platform))
                {
                    _platforms.Add(
                        window.WindowId,
                        new WindowPlatformState(window, nowSeconds));
                    continue;
                }

                if (window.Revision <= platform.Revision)
                {
                    continue;
                }

                var boundsChanged = platform.Bounds != window.Bounds;
                platform.Bounds = window.Bounds;
                platform.Revision = window.Revision;

                if (boundsChanged)
                {
                    platform.StableSinceSeconds = nowSeconds;
                }
            }

            _removedWindowIds.Clear();
            foreach (var pair in _platforms)
            {
                if (!_eligibleWindowIds.Contains(pair.Key))
                {
                    _removedWindowIds.Add(pair.Key);
                }
            }

            for (var index = 0; index < _removedWindowIds.Count; index++)
            {
                var windowId = _removedWindowIds[index];
                _platforms[windowId].ClearSlots();
                _platforms.Remove(windowId);
            }
        }

        public bool TryGet(long windowId, out WindowPlatformState platform)
        {
            return _platforms.TryGetValue(windowId, out platform);
        }

        /// <summary>
        /// Capacity limits new claims. An existing claim remains valid until
        /// release or removal of the window, even if capacity has decreased.
        /// </summary>
        public bool TryAcquireSlot(long windowId, long actorId, int capacity)
        {
            if (actorId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(actorId));
            }

            if (capacity < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity));
            }

            return _platforms.TryGetValue(windowId, out var platform)
                && platform.TryAcquireSlot(actorId, capacity);
        }

        public bool ReleaseSlot(long windowId, long actorId)
        {
            return _platforms.TryGetValue(windowId, out var platform)
                && platform.ReleaseSlot(actorId);
        }

        public void Clear()
        {
            foreach (var platform in _platforms.Values)
            {
                platform.ClearSlots();
            }

            _platforms.Clear();
        }

        private static bool IsEligible(DesktopWindowSnapshot window)
        {
            return window.WindowId > 0
                && window.Visibility == DesktopWindowVisibility.Visible
                && window.Bounds.IsValid;
        }
    }
}
