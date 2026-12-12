using System.Collections.Generic;
using UnityEngine;
using WindowStrike.Desktop;
using WindowStrike.Platforms;
using WindowStrike.RuntimeDesktop;

namespace WindowStrike.Simulation
{
    /// <summary>
    /// Projects desktop window top edges into the active 2D camera.
    /// Colliders are updated in place and actors are never parented or translated,
    /// so moving a window invalidates support instead of carrying the actor.
    /// </summary>
    [DefaultExecutionOrder(-850)]
    public sealed class SimulatedWindowColliderRuntime : MonoBehaviour
    {
        private const string PlatformLayerName = "Ground";
        private const double PlatformColliderSettleSeconds = 0.08;

        private readonly Dictionary<long, EdgeCollider2D> _colliders =
            new Dictionary<long, EdgeCollider2D>();

        private readonly HashSet<long> _visibleIds = new HashSet<long>();

        private readonly List<long> _removedIds = new List<long>();
        private readonly Vector2[] _points = new Vector2[2];
        private DesktopRuntime _desktop;
        private Camera _camera;

        private void Awake()
        {
            _desktop = GetComponent<DesktopRuntime>();
        }

        private void LateUpdate()
        {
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

            var coordinateSpace = _desktop.CoordinateSpaceBounds;
            var cameraDepth = Mathf.Abs(_camera.transform.position.z);
            _visibleIds.Clear();
            foreach (var platform in _desktop.Registry.Platforms)
            {
                _visibleIds.Add(platform.WindowId);
                var edge = GetOrCreateCollider(platform.WindowId);
                var hasHeadroom = PlatformSupportRules.HasStandingHeadroom(
                    platform.Bounds,
                    0,
                    DesktopRuntimeProfile.StandingHeightPixels);
                var hasSettled = Time.realtimeSinceStartupAsDouble
                    - platform.StableSinceSeconds
                    >= PlatformColliderSettleSeconds;

                edge.enabled = hasHeadroom && hasSettled;
                if (!edge.enabled)
                {
                    continue;
                }

                var screenY = DesktopCoordinateMapping.ToRenderYFromTop(
                    coordinateSpace,
                    Screen.height,
                    platform.Bounds.Y);
                var screenLeft = DesktopCoordinateMapping.ToRenderX(
                    coordinateSpace,
                    Screen.width,
                    platform.Bounds.X);
                var screenRight = DesktopCoordinateMapping.ToRenderX(
                    coordinateSpace,
                    Screen.width,
                    platform.Bounds.Right);
                var left = _camera.ScreenToWorldPoint(
                    new Vector3(screenLeft, screenY, cameraDepth));
                var right = _camera.ScreenToWorldPoint(
                    new Vector3(screenRight, screenY, cameraDepth));

                _points[0] = new Vector2(left.x, left.y);
                _points[1] = new Vector2(right.x, right.y);
                edge.points = _points;
            }

            _removedIds.Clear();
            foreach (var pair in _colliders)
            {
                if (!_visibleIds.Contains(pair.Key))
                {
                    _removedIds.Add(pair.Key);
                }
            }

            for (var index = 0; index < _removedIds.Count; index++)
            {
                var id = _removedIds[index];
                Destroy(_colliders[id].gameObject);
                _colliders.Remove(id);
            }
        }

        private EdgeCollider2D GetOrCreateCollider(long windowId)
        {
            EdgeCollider2D edge;
            if (_colliders.TryGetValue(windowId, out edge))
            {
                return edge;
            }

            var platformObject = new GameObject($"Window Platform #{windowId}");
            platformObject.transform.SetParent(transform, false);
            platformObject.AddComponent<SimulatedWindowPlatformMarker>()
                .Initialize(windowId);
            var platformLayer = LayerMask.NameToLayer(PlatformLayerName);
            if (platformLayer >= 0)
            {
                platformObject.layer = platformLayer;
            }

            edge = platformObject.AddComponent<EdgeCollider2D>();
            edge.edgeRadius = 0.03f;
            edge.usedByEffector = true;

            var effector = platformObject.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 165f;

            _colliders.Add(windowId, edge);
            return edge;
        }

        private void OnDestroy()
        {
            foreach (var edge in _colliders.Values)
            {
                if (edge != null)
                {
                    Destroy(edge.gameObject);
                }
            }

            _colliders.Clear();
        }
    }
}
