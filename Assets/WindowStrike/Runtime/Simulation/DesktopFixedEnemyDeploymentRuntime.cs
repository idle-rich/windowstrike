using System.Collections.Generic;
using Mirror;
using UnityEngine;
using WindowStrike.Desktop;
using WindowStrike.Platforms;
using WindowStrike.RuntimeDesktop;

namespace WindowStrike.Simulation
{
    /// <summary>
    /// Deploys the upstream Battery0/Battery1 and stationary Enemy1/Enemy2
    /// prefabs onto newly observed window platforms. Once deployed, a fixed
    /// enemy owns a world position rather than following the source window.
    /// </summary>
    public sealed class DesktopFixedEnemyDeploymentRuntime : MonoBehaviour, IDesktopRoundReset
    {
        private const int FixedEnemyKindCount = 4;
        private const int MaximumFixedEnemiesPerSourceWindow = 2;
        private const float PlatformSurfaceClearance = 0.02f;
        private const float FixedEnemyEdgePaddingPixels = 72f;
        private const int FixedEnemyStandingHeightPixels = 72;

        private sealed class FixedEnemyRecord
        {
            public GameObject Instance;
            public int Kind;
            public long SourceWindowId;
            public float DesktopX;
        }

        [SerializeField]
        private GameObject battery0Prefab;

        [SerializeField]
        private GameObject battery1Prefab;

        [SerializeField]
        private GameObject enemy1Prefab;

        [SerializeField]
        private GameObject enemy2Prefab;

        [SerializeField]
        [Range(1f, 20f)]
        private float maximumDeploymentDelaySeconds = 8f;

        [SerializeField]
        private int maximumSameKindOnScreen = 2;

        private readonly Dictionary<long, float> _deployAtByWindow =
            new Dictionary<long, float>();

        private readonly Dictionary<long, int> _deploymentCountByWindow =
            new Dictionary<long, int>();
        private readonly List<FixedEnemyRecord> _liveEnemies =
            new List<FixedEnemyRecord>();

        private readonly HashSet<long> _visibleWindowIds = new HashSet<long>();
        private readonly List<long> _cancelledIds = new List<long>();
        private readonly List<float> _occupiedDesktopXs = new List<float>();
        private DesktopRuntime _desktop;
        private Camera _camera;
        private int _nextKind;

        public void Configure(
            GameObject battery0,
            GameObject battery1,
            GameObject stationaryEnemy1,
            GameObject stationaryEnemy2)
        {
            battery0Prefab = battery0;
            battery1Prefab = battery1;
            enemy1Prefab = stationaryEnemy1;
            enemy2Prefab = stationaryEnemy2;
        }

        public void ResetRound()
        {
            for (var index = _liveEnemies.Count - 1; index >= 0; index--)
            {
                if (_liveEnemies[index].Instance != null)
                {
                    NetworkServer.Destroy(_liveEnemies[index].Instance);
                }
            }

            _liveEnemies.Clear();
            _deployAtByWindow.Clear();
            _deploymentCountByWindow.Clear();
            _nextKind = 0;
        }

        private void Update()
        {
            RemoveDestroyedEnemies();

            if (!NetworkServer.active
                || !DesktopGameplaySession.IsPlaying
                || battery0Prefab == null
                || battery1Prefab == null
                || enemy1Prefab == null
                || enemy2Prefab == null)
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

            if (_camera == null)
            {
                _camera = Camera.main;
            }

            if (_camera == null)
            {
                return;
            }

            _visibleWindowIds.Clear();
            foreach (var platform in _desktop.Registry.Platforms)
            {
                _visibleWindowIds.Add(platform.WindowId);
                _deploymentCountByWindow.TryGetValue(
                    platform.WindowId,
                    out var deploymentCount);
                if (deploymentCount >= MaximumFixedEnemiesPerSourceWindow
                    || !FixedEnemyPlacementRules.CanAddToSourceWindow(
                        platform.Bounds.Width,
                        _desktop.CoordinateSpaceBounds.Width,
                        deploymentCount)
                    || !PlatformSupportRules.HasStandingHeadroom(
                        platform.Bounds,
                        0,
                        FixedEnemyStandingHeightPixels))
                {
                    continue;
                }

                float deployAt;
                if (!_deployAtByWindow.TryGetValue(platform.WindowId, out deployAt))
                {
                    var deterministicDelay = 2f + ((platform.WindowId * 5) % 6);
                    deployAt = Time.time
                        + Mathf.Min((float)deterministicDelay, maximumDeploymentDelaySeconds);
                    _deployAtByWindow.Add(platform.WindowId, deployAt);
                }

                if (Time.time >= deployAt)
                {
                    // Successful deployments remove this entry. Don't roll again every
                    // frame while a player or another emplacement blocks the ledge.
                    _deployAtByWindow[platform.WindowId] = Time.time + 0.5f;
                    TryDeploy(platform);
                }
            }

            _cancelledIds.Clear();
            foreach (var pair in _deployAtByWindow)
            {
                if (!_visibleWindowIds.Contains(pair.Key))
                {
                    _cancelledIds.Add(pair.Key);
                }
            }

            for (var index = 0; index < _cancelledIds.Count; index++)
            {
                _deployAtByWindow.Remove(_cancelledIds[index]);
            }
        }

        private void TryDeploy(WindowPlatformState platform)
        {
            var kind = SelectAvailableKind();
            if (kind < 0)
            {
                return;
            }

            var sourceEnemyCount = 0;
            _occupiedDesktopXs.Clear();
            for (var index = 0; index < _liveEnemies.Count; index++)
            {
                var record = _liveEnemies[index];
                _occupiedDesktopXs.Add(record.DesktopX);
                if (record.SourceWindowId == platform.WindowId)
                {
                    sourceEnemyCount++;
                }
            }

            var coordinateSpace = _desktop.CoordinateSpaceBounds;
            if (!FixedEnemyPlacementRules.CanAddToSourceWindow(
                    platform.Bounds.Width,
                    coordinateSpace.Width,
                    sourceEnemyCount))
            {
                return;
            }

            float desktopX;
            if (!FixedEnemyPlacementRules.TryChooseSpawnX(
                    platform.Bounds,
                    coordinateSpace.Width,
                    _occupiedDesktopXs,
                    FixedEnemyEdgePaddingPixels,
                    UnityEngine.Random.value,
                    out desktopX))
            {
                return;
            }

            var cameraDepth = Mathf.Abs(_camera.transform.position.z);
            var screenX = DesktopCoordinateMapping.ToRenderX(
                coordinateSpace,
                Screen.width,
                desktopX);
            var screenY = DesktopCoordinateMapping.ToRenderYFromTop(
                coordinateSpace,
                Screen.height,
                platform.Bounds.Y);
            var position = _camera.ScreenToWorldPoint(
                new Vector3(screenX, screenY, cameraDepth));
            position.z = 0f;

            var player = DesktopGameplaySession.Player;
            var spawn = player.RespawnPosition;
            var actor = player.Position;
            if (!FixedEnemyPlacementRules.IsClearOfPlayer(
                    position.x - spawn.x, position.y - spawn.y,
                    position.x - actor.x, position.y - actor.y))
            {
                return;
            }

            var prefab = GetPrefab(kind);
            var enemy = Instantiate(prefab, position, Quaternion.identity);
            AlignVisibleBoundsToPlatform(enemy, position.x, position.y);
            NetworkServer.Spawn(enemy);

            _liveEnemies.Add(
                new FixedEnemyRecord
                {
                    Instance = enemy,
                    Kind = kind,
                    SourceWindowId = platform.WindowId,
                    DesktopX = desktopX
                });
            _deploymentCountByWindow.TryGetValue(
                platform.WindowId,
                out var deploymentCount);
            _deploymentCountByWindow[platform.WindowId] = deploymentCount + 1;
            _deployAtByWindow.Remove(platform.WindowId);
            _nextKind = (kind + 1) % FixedEnemyKindCount;
            Debug.Log(
                $"WindowStrike fixed enemy kind {kind} deployed on " +
                $"visible window top #{platform.WindowId} at ({desktopX:0}, " +
                $"{platform.Bounds.Y}).");
        }

        private GameObject GetPrefab(int kind)
        {
            return kind switch
            {
                0 => battery0Prefab,
                1 => battery1Prefab,
                2 => enemy1Prefab,
                3 => enemy2Prefab,
                _ => null
            };
        }

        private static void AlignVisibleBoundsToPlatform(
            GameObject enemy,
            float platformCenterX,
            float platformSurfaceY)
        {
            var spriteRenderers = enemy.GetComponentsInChildren<SpriteRenderer>(true);
            var hasVisibleBounds = false;
            var visibleBounds = new Bounds();

            for (var index = 0; index < spriteRenderers.Length; index++)
            {
                var spriteRenderer = spriteRenderers[index];
                if (!spriteRenderer.enabled || spriteRenderer.sprite == null)
                {
                    continue;
                }

                if (!hasVisibleBounds)
                {
                    visibleBounds = spriteRenderer.bounds;
                    hasVisibleBounds = true;
                }
                else
                {
                    visibleBounds.Encapsulate(spriteRenderer.bounds);
                }
            }

            if (!hasVisibleBounds)
            {
                Debug.LogWarning(
                    $"Fixed enemy {enemy.name} has no visible sprite bounds for platform alignment.");
                return;
            }

            var alignment = new Vector3(
                platformCenterX - visibleBounds.center.x,
                platformSurfaceY - visibleBounds.min.y + PlatformSurfaceClearance,
                0f);
            enemy.transform.position += alignment;
        }

        private int SelectAvailableKind()
        {
            for (var offset = 0; offset < FixedEnemyKindCount; offset++)
            {
                var candidateKind = (_nextKind + offset) % FixedEnemyKindCount;
                var sameKindCount = 0;
                for (var index = 0; index < _liveEnemies.Count; index++)
                {
                    if (_liveEnemies[index].Kind == candidateKind)
                    {
                        sameKindCount++;
                    }
                }

                if (sameKindCount < maximumSameKindOnScreen)
                {
                    return candidateKind;
                }
            }

            return -1;
        }

        private void RemoveDestroyedEnemies()
        {
            for (var index = _liveEnemies.Count - 1; index >= 0; index--)
            {
                if (_liveEnemies[index].Instance == null)
                {
                    _liveEnemies.RemoveAt(index);
                }
            }
        }
    }
}
