using System;
using System.Collections.Generic;
using WindowStrike.Desktop;

namespace WindowStrike.Platforms
{
    /// <summary>
    /// Reconciles privacy-safe desktop snapshots into gameplay platforms.
    /// It owns platform identity and mobile-enemy occupancy, but never actor transforms.
    /// </summary>
    public sealed class WindowPlatformRegistry
    {
        public const int MaximumMobileEnemiesPerPlatform = 3;

        private readonly Dictionary<long, WindowPlatformState> _platforms =
            new Dictionary<long, WindowPlatformState>();
        private readonly HashSet<long> _eligibleWindowIds = new HashSet<long>();
        private readonly List<long> _removedWindowIds = new List<long>();

        public int Count => _platforms.Count;

        public IEnumerable<WindowPlatformState> Platforms => _platforms.Values;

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
                _platforms[windowId].ClearMobileEnemies();
                _platforms.Remove(windowId);
            }
        }

        public bool TryGet(long windowId, out WindowPlatformState platform)
        {
            return _platforms.TryGetValue(windowId, out platform);
        }

        public bool TryAcquireMobileEnemy(long windowId, long actorId)
        {
            if (actorId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(actorId));
            }

            WindowPlatformState platform;
            if (!_platforms.TryGetValue(windowId, out platform))
            {
                return false;
            }

            if (platform.ContainsMobileEnemy(actorId))
            {
                return true;
            }

            if (platform.MobileEnemyOccupancy >= MaximumMobileEnemiesPerPlatform)
            {
                return false;
            }

            return platform.TryAddMobileEnemy(actorId);
        }

        public bool ReleaseMobileEnemy(long windowId, long actorId)
        {
            WindowPlatformState platform;
            return _platforms.TryGetValue(windowId, out platform)
                && platform.RemoveMobileEnemy(actorId);
        }

        public void Clear()
        {
            foreach (var platform in _platforms.Values)
            {
                platform.ClearMobileEnemies();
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
