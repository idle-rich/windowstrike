using UnityEngine;

namespace WindowStrike.Simulation
{
    /// <summary>
    /// Identifies a collider backed by one simulated desktop window.
    /// </summary>
    public sealed class SimulatedWindowPlatformMarker : MonoBehaviour
    {
        public long WindowId { get; private set; }

        internal void Initialize(long windowId)
        {
            WindowId = windowId;
        }
    }
}
