using System.Collections.Generic;
using Mirror;
using UnityEngine;
using WindowStrike.RuntimeDesktop;

namespace WindowStrike.Simulation
{
    /// <summary>
    /// Schedules carriers before the boss. Each carrier owns its drop selection.
    /// </summary>
    public sealed class DesktopFlyingAmmoBoxRuntime : MonoBehaviour, IDesktopRoundReset
    {
        [SerializeField]
        private GameObject flyAmmoBoxPrefab;

        [SerializeField]
        private Vector2 initialDelayRangeSeconds = new Vector2(3f, 5f);

        [SerializeField]
        private Vector2 repeatDelayRangeSeconds = new Vector2(14f, 24f);

        [SerializeField]
        private Vector2 viewportHeightRange = new Vector2(0.62f, 0.82f);

        [SerializeField]
        private int maximumLiveCarriers = 1;

        private readonly List<GameObject> _liveCarriers = new List<GameObject>();
        private DesktopBossFlowRuntime _bossFlow;
        private Camera _camera;
        private float _nextSpawnAt = -1f;

        public void Configure(GameObject prefab)
        {
            flyAmmoBoxPrefab = prefab;
        }

        public void ResetRound()
        {
            ClearLiveCarriers();
            _nextSpawnAt = -1f;
        }

        private void Update()
        {
            RemoveDestroyedCarriers();
            if (!NetworkServer.active || flyAmmoBoxPrefab == null || DesktopRuntimeProfile.IsPaused)
            {
                return;
            }

            if (_bossFlow == null)
            {
                _bossFlow = GetComponent<DesktopBossFlowRuntime>();
            }

            if (!DesktopGameplaySession.IsPlaying || (_bossFlow != null && _bossFlow.BossActive))
            {
                ResetRound();
                return;
            }

            if (_camera == null)
            {
                _camera = Camera.main;
            }

            if (_camera == null)
            {
                return;
            }

            if (_nextSpawnAt < 0f)
            {
                ScheduleNext(initialDelayRangeSeconds);
                return;
            }

            if (Time.time < _nextSpawnAt)
            {
                return;
            }

            if (_liveCarriers.Count >= maximumLiveCarriers)
            {
                _nextSpawnAt = Time.time + 1f;
                return;
            }

            SpawnCarrier();
            ScheduleNext(repeatDelayRangeSeconds);
        }

        private void SpawnCarrier()
        {
            var cameraDepth = Mathf.Abs(_camera.transform.position.z);
            var viewportY = UnityEngine.Random.Range(
                viewportHeightRange.x,
                viewportHeightRange.y);
            var position = _camera.ViewportToWorldPoint(
                new Vector3(-0.08f, viewportY, cameraDepth));
            position.z = 0f;

            var carrier = Instantiate(flyAmmoBoxPrefab, position, Quaternion.identity);
            var pickup = carrier.GetComponent<IDesktopPickupCarrier>();
            if (pickup == null)
            {
                Debug.LogError("FlyAmmoBox prefab requires an IDesktopPickupCarrier component.");
                Destroy(carrier);
                return;
            }

            pickup.InitializeRandomDrop();
            NetworkServer.Spawn(carrier);
            _liveCarriers.Add(carrier);
        }

        private void ScheduleNext(Vector2 delayRange)
        {
            _nextSpawnAt = Time.time
                + UnityEngine.Random.Range(delayRange.x, delayRange.y);
        }

        private void ClearLiveCarriers()
        {
            for (var index = _liveCarriers.Count - 1; index >= 0; index--)
            {
                if (_liveCarriers[index] != null)
                {
                    NetworkServer.Destroy(_liveCarriers[index]);
                }
            }

            _liveCarriers.Clear();
        }

        private void RemoveDestroyedCarriers()
        {
            for (var index = _liveCarriers.Count - 1; index >= 0; index--)
            {
                if (_liveCarriers[index] == null)
                {
                    _liveCarriers.RemoveAt(index);
                }
            }
        }
    }
}
