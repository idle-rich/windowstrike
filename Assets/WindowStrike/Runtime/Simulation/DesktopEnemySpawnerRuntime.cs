using System.Collections.Generic;
using Mirror;
using UnityEngine;
using WindowStrike.RuntimeDesktop;

namespace WindowStrike.Simulation
{
    /// <summary>
    /// Spawns the real Contra Enemy0 prefab from alternating upper corners.
    /// Enemy0's upstream AI, animator, death and water-fall behavior remain active.
    /// </summary>
    public sealed class DesktopEnemySpawnerRuntime : MonoBehaviour, IDesktopRoundReset
    {
        [SerializeField]
        private GameObject enemyPrefab;

        [SerializeField]
        private float firstSpawnDelaySeconds = 10f;

        [SerializeField]
        private float spawnIntervalSeconds = 6f;

        [SerializeField]
        private int maximumLiveEnemies = 8;

        private readonly List<GameObject> _liveEnemies = new List<GameObject>();

        private Camera _camera;
        private float _nextSpawnAt;
        private bool _spawnFromLeft = true;

        public void Configure(GameObject prefab)
        {
            enemyPrefab = prefab;
        }

        public void ResetRound()
        {
            for (var index = _liveEnemies.Count - 1; index >= 0; index--)
            {
                if (_liveEnemies[index] != null)
                {
                    NetworkServer.Destroy(_liveEnemies[index]);
                }
            }

            _liveEnemies.Clear();
            _spawnFromLeft = true;
            _nextSpawnAt = Time.time + firstSpawnDelaySeconds;
        }

        private void Start()
        {
            _camera = Camera.main;
            _nextSpawnAt = Time.time + firstSpawnDelaySeconds;
        }

        private void Update()
        {
            for (var index = _liveEnemies.Count - 1; index >= 0; index--)
            {
                if (_liveEnemies[index] == null)
                {
                    _liveEnemies.RemoveAt(index);
                }
            }

            if (enemyPrefab == null
                || !NetworkServer.active
                || !DesktopGameplaySession.IsPlaying
                || Time.time < _nextSpawnAt
                || _liveEnemies.Count >= maximumLiveEnemies)
            {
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

            var viewportX = _spawnFromLeft ? 0.03f : 0.97f;
            var cameraDepth = Mathf.Abs(_camera.transform.position.z);
            var spawnPosition = _camera.ViewportToWorldPoint(
                new Vector3(viewportX, 1.08f, cameraDepth));
            spawnPosition.z = 0f;

            var enemy = Instantiate(enemyPrefab, spawnPosition, Quaternion.identity);
            enemy.AddComponent<MobileEnemyPlatformOccupancyRuntime>();
            NetworkServer.Spawn(enemy);
            _liveEnemies.Add(enemy);

            _spawnFromLeft = !_spawnFromLeft;
            _nextSpawnAt = Time.time + spawnIntervalSeconds;
        }
    }
}
