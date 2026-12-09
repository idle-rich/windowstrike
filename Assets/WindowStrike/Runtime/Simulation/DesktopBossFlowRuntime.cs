using System;
using System.Reflection;
using Mirror;
using UnityEngine;
using WindowStrike.RuntimeDesktop;

namespace WindowStrike.Simulation
{
    /// <summary>
    /// Starts the boss survival clock when the real Contra player first reaches
    /// the upper half of the desktop battlefield, then deploys the upstream boss.
    /// Reflection keeps the desktop adapter isolated from the upstream assembly.
    /// </summary>
    public sealed class DesktopBossFlowRuntime : MonoBehaviour
    {
        [SerializeField]
        private GameObject bossPrefab;

        [SerializeField]
        private float survivalSeconds = 30f;

        [SerializeField]
        [Range(0f, 1f)]
        private float activationViewportHeight = 0.5f;

        private Camera _camera;
        private MonoBehaviour _player;
        private PropertyInfo _isDeadProperty;
        private GameObject _boss;
        private float _survivalStartedAt = -1f;

        public bool BossActive => _boss != null;

        public void Configure(GameObject prefab)
        {
            bossPrefab = prefab;
        }

        private void Update()
        {
            if (!NetworkServer.active || bossPrefab == null)
            {
                return;
            }

            if (_camera == null)
            {
                _camera = Camera.main;
            }

            if (_player == null)
            {
                FindPlayer();
            }

            if (_camera == null || _player == null || _isDeadProperty == null)
            {
                return;
            }

            if (IsPlayerDead())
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
                var viewport = _camera.WorldToViewportPoint(_player.transform.position);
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

        private void FindPlayer()
        {
            var behaviours = FindObjectsOfType<MonoBehaviour>();
            for (var index = 0; index < behaviours.Length; index++)
            {
                var type = behaviours[index].GetType();
                if (!string.Equals(type.FullName, "Contra.Player", StringComparison.Ordinal))
                {
                    continue;
                }

                var isDead = type.GetProperty(
                    "IsDead",
                    BindingFlags.Instance | BindingFlags.Public);
                if (isDead == null || isDead.PropertyType != typeof(bool))
                {
                    continue;
                }

                _player = behaviours[index];
                _isDeadProperty = isDead;
                return;
            }
        }

        private bool IsPlayerDead()
        {
            try
            {
                return (bool)_isDeadProperty.GetValue(_player, null);
            }
            catch (TargetException)
            {
                _player = null;
                _isDeadProperty = null;
                return true;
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
