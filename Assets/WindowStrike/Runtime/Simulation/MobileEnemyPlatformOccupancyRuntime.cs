using System;
using UnityEngine;
using WindowStrike.RuntimeDesktop;

namespace WindowStrike.Simulation
{
    /// <summary>
    /// Enforces the three-mobile-enemies-per-window rule on an upstream enemy.
    /// An over-capacity enemy ignores that window's top edge and keeps falling.
    /// </summary>
    public sealed class MobileEnemyPlatformOccupancyRuntime : MonoBehaviour
    {
        private DesktopRuntime _desktop;
        private Collider2D[] _enemyColliders;
        private long _actorId;
        private long _occupiedWindowId;

        private void Awake()
        {
            _actorId = Math.Abs((long)GetInstanceID());
            _enemyColliders = GetComponentsInChildren<Collider2D>(true);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            var marker = collision.collider.GetComponent<SimulatedWindowPlatformMarker>();
            if (marker == null)
            {
                return;
            }

            if (_desktop == null)
            {
                _desktop = FindObjectOfType<DesktopRuntime>();
            }

            if (_desktop == null || _desktop.Registry == null)
            {
                return;
            }

            if (_occupiedWindowId == marker.WindowId)
            {
                return;
            }

            ReleaseCurrentPlatform();
            if (_desktop.Registry.TryAcquireMobileEnemy(marker.WindowId, _actorId))
            {
                _occupiedWindowId = marker.WindowId;
                return;
            }

            for (var index = 0; index < _enemyColliders.Length; index++)
            {
                if (_enemyColliders[index] != null)
                {
                    Physics2D.IgnoreCollision(
                        _enemyColliders[index],
                        collision.collider,
                        true);
                }
            }
        }

        private void OnCollisionExit2D(Collision2D collision)
        {
            var marker = collision.collider.GetComponent<SimulatedWindowPlatformMarker>();
            if (marker != null && marker.WindowId == _occupiedWindowId)
            {
                ReleaseCurrentPlatform();
            }
        }

        private void OnDisable()
        {
            ReleaseCurrentPlatform();
        }

        private void OnDestroy()
        {
            ReleaseCurrentPlatform();
        }

        private void ReleaseCurrentPlatform()
        {
            if (_occupiedWindowId == 0)
            {
                return;
            }

            if (_desktop != null && _desktop.Registry != null)
            {
                _desktop.Registry.ReleaseMobileEnemy(_occupiedWindowId, _actorId);
            }

            _occupiedWindowId = 0;
        }
    }
}
