using System.Collections.Generic;
using WindowStrike.Desktop;

namespace WindowStrike.Platforms
{
    public sealed class WindowPlatformState
    {
        private HashSet<long> _occupants;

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

        public int Occupancy => _occupants?.Count ?? 0;

        internal bool TryAcquireSlot(long actorId, int capacity)
        {
            if (Occupancy >= capacity)
            {
                return _occupants != null && _occupants.Contains(actorId);
            }

            // Geometry-only games never allocate an occupancy set.
            _occupants ??= new HashSet<long>();
            _occupants.Add(actorId);
            return true;
        }

        internal bool ReleaseSlot(long actorId)
        {
            return _occupants != null && _occupants.Remove(actorId);
        }

        internal void ClearSlots()
        {
            _occupants = null;
        }
    }
}
