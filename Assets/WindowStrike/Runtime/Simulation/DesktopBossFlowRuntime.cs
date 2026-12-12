using Mirror;
using UnityEngine;
using WindowStrike.RuntimeDesktop;

namespace WindowStrike.Simulation
{
    /// <summary>
    /// Starts the survival clock when the player first reaches the upper half of the desktop.
    /// </summary>
    public sealed class DesktopBossFlowRuntime : MonoBehaviour, IDesktopRoundReset
    {
        [SerializeField]
        private GameObject bossPrefab;

        [SerializeField]
        private float survivalSeconds = 30f;

        [SerializeField]
        [Range(0f, 1f)]
        private float activationViewportHeight = 0.5f;

        private Camera _camera;
        private GameObject _boss;
        private float _survivalStartedAt = -1f;

        public bool BossActive => _boss != null;

        public void Configure(GameObject prefab)
        {
            bossPrefab = prefab;
        }

        private void Update()
        {
            if (!NetworkServer.active || bossPrefab == null || DesktopRuntimeProfile.IsPaused)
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

            if (!DesktopGameplaySession.IsPlaying)
            {
                ResetRound();
                return;
            }

            if (_boss != null)
            {
                return;
            }

            if (_survivalStartedAt < 0f)
            {
                var viewport = _camera.WorldToViewportPoint(DesktopGameplaySession.Player.Position);
                if (viewport.y >= activationViewportHeight)
                {
                    _survivalStartedAt = Time.time;
                }
            }

            if (_survivalStartedAt >= 0f
                && Time.time - _survivalStartedAt >= survivalSeconds)
            {
                SpawnBoss();
            }
        }

        private void SpawnBoss()
        {
            var cameraDepth = Mathf.Abs(_camera.transform.position.z);
            var position = _camera.ViewportToWorldPoint(
                new Vector3(0.92f, 0.49f, cameraDepth));
            position.z = 0f;

            _boss = Instantiate(bossPrefab, position, Quaternion.identity);
            NetworkServer.Spawn(_boss);
            _survivalStartedAt = -1f;
        }

        public void ResetRound()
        {
            _survivalStartedAt = -1f;
            if (_boss != null)
            {
                NetworkServer.Destroy(_boss);
                _boss = null;
            }
        }

        private void OnGUI()
        {
            if (GamePresentationVisibility.IsHidden
                || _survivalStartedAt < 0f
                || _boss != null)
            {
                return;
            }

            var remaining = Mathf.CeilToInt(
                Mathf.Max(0f, survivalSeconds - (Time.time - _survivalStartedAt)));
            var rect = new Rect((Screen.width - 300f) * 0.5f, 14f, 300f, 28f);
            GUI.Box(rect, $"SURVIVE {remaining}s — BOSS INCOMING");
        }
    }
}
