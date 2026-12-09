using System;
using System.Collections.Generic;
using System.Reflection;
using Mirror;
using UnityEngine;

namespace WindowStrike.Simulation
{
    /// <summary>
    /// Sends the upstream Contra flying weapon carrier across the desktop at
    /// random intervals before the boss. The carrier itself owns hit, drop and
    /// pickup behaviour; reflection only selects its weapon type.
    /// </summary>
    public sealed class DesktopFlyingAmmoBoxRuntime : MonoBehaviour
    {
        private static readonly string[] WeaponTypeNames =
        {
            "Machine",
            "Fireball",
            "Laser",
            "Shotgun",
            "Rifle"
        };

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
        private MonoBehaviour _player;
        private PropertyInfo _isDeadProperty;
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
            if (!NetworkServer.active || flyAmmoBoxPrefab == null)
            {
                return;
            }

            if (_bossFlow == null)
            {
                _bossFlow = GetComponent<DesktopBossFlowRuntime>();
            }

            if (_bossFlow != null && _bossFlow.BossActive)
            {
                ClearLiveCarriers();
                _nextSpawnAt = -1f;
                return;
            }

            if (_player == null)
            {
                FindPlayer();
            }

            if (_player == null || _isDeadProperty == null || IsPlayerDead())
            {
                ClearLiveCarriers();
                _nextSpawnAt = -1f;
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
            var ammoTypeProperty = FindAmmoTypeProperty(carrier);
            if (ammoTypeProperty == null || !ammoTypeProperty.PropertyType.IsEnum)
            {
                Debug.LogError("FlyAmmoBox prefab does not expose its upstream AmmoType property.");
                Destroy(carrier);
                return;
            }

            var weaponName = WeaponTypeNames[
                UnityEngine.Random.Range(0, WeaponTypeNames.Length)];
            var weaponType = Enum.Parse(ammoTypeProperty.PropertyType, weaponName);
            var carrierBehaviour = FindCarrierBehaviour(carrier);
            ammoTypeProperty.SetValue(carrierBehaviour, weaponType, null);

            NetworkServer.Spawn(carrier);
            _liveCarriers.Add(carrier);
            Debug.Log($"WindowStrike flying carrier spawned with {weaponName} ammo.");
        }

        private static MonoBehaviour FindCarrierBehaviour(GameObject carrier)
        {
            var behaviours = carrier.GetComponents<MonoBehaviour>();
            for (var index = 0; index < behaviours.Length; index++)
            {
                if (string.Equals(
                        behaviours[index].GetType().FullName,
                        "Contra.AI.FlyAmmoBox",
                        StringComparison.Ordinal))
                {
                    return behaviours[index];
                }
            }

            return null;
        }

        private static PropertyInfo FindAmmoTypeProperty(GameObject carrier)
        {
            var behaviour = FindCarrierBehaviour(carrier);
            return behaviour?.GetType().GetProperty(
                "AmmoType",
                BindingFlags.Instance | BindingFlags.Public);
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
