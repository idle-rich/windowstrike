using System.Collections.Generic;
using WindowStrike.Desktop;

namespace WindowStrike.Platforms
{
    public sealed class WindowPlatformState
    {
        private readonly HashSet<long> _mobileEnemyIds = new HashSet<long>();

        internal WindowPlatformState(DesktopWindowSnapshot snapshot, double stableSinceSeconds)
        {
            WindowId = snapshot.WindowId;
            Bounds = snapshot.Bounds;
            Revision = snapshot.Revision;
            StableSinceSeconds = stableSinceSeconds;
        }

        public long WindowId { get; }

        public PixelRect Bounds { get; internal set; }

        public long Revision { get; internal set; }

        public double StableSinceSeconds { get; internal set; }

        public int MobileEnemyOccupancy => _mobileEnemyIds.Count;

        internal bool ContainsMobileEnemy(long actorId)
        {
            return _mobileEnemyIds.Contains(actorId);
        }

        internal bool TryAddMobileEnemy(long actorId)
        {
            return _mobileEnemyIds.Add(actorId);
        }

        internal bool RemoveMobileEnemy(long actorId)
        {
            return _mobileEnemyIds.Remove(actorId);
        }

        internal void ClearMobileEnemies()
        {
            _mobileEnemyIds.Clear();
        }
    }
}
