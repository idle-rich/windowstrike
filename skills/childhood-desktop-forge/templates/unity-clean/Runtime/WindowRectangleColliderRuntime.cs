using System.Collections.Generic;
using UnityEngine;
using WindowStrike.RuntimeDesktop;

namespace ChildhoodForge
{
    /// <summary>
    /// Replaces top-edge platforms with full-window box cover for top-down
    /// recipes. The colliders follow the window rectangle and are destroyed
    /// when the window disappears.
    /// </summary>
    public sealed class WindowRectangleColliderRuntime : MonoBehaviour
    {
        private readonly Dictionary<long, BoxCollider2D> _boxes =
            new Dictionary<long, BoxCollider2D>();

        private DesktopRuntime _desktop;

        private void Awake()
        {
            _desktop = GetComponent<DesktopRuntime>();
            var edge = GetComponent<WindowStrike.Simulation.SimulatedWindowColliderRuntime>();
            if (edge != null)
            {
                edge.enabled = false;
            }
        }

        private void LateUpdate()
        {
            // The bootstrap may add the top-edge collider after this component's
            // Awake, so keep it disabled here as well. Disabling the component
            // stops updates; disabling its child edges removes their collision.
            var edge = GetComponent<WindowStrike.Simulation.SimulatedWindowColliderRuntime>();
            if (edge != null && edge.enabled)
            {
                edge.enabled = false;
            }

            var edgeColliders = GetComponentsInChildren<EdgeCollider2D>(true);
            for (var index = 0; index < edgeColliders.Length; index++)
            {
                if (edgeColliders[index].enabled)
                {
                    edgeColliders[index].enabled = false;
                }
            }

            if (_desktop == null
                || _desktop.Registry == null
                || Camera.main == null)
            {
                return;
            }

            var camera = Camera.main;
            var live = new HashSet<long>();
            foreach (var platform in _desktop.Registry.Platforms)
            {
                live.Add(platform.WindowId);

                if (!_boxes.TryGetValue(platform.WindowId, out var box))
                {
                    var cover = new GameObject($"Window Cover #{platform.WindowId}");
                    cover.transform.SetParent(transform, false);
                    var ground = LayerMask.NameToLayer("Ground");
                    if (ground >= 0)
                    {
                        cover.layer = ground;
                    }

                    box = cover.AddComponent<BoxCollider2D>();
                    _boxes.Add(platform.WindowId, box);
                }

                var rect = DesktopRectMapper.ToWorldRect(
                    _desktop, camera, platform.Bounds);
                box.transform.position = rect.center;
                box.size = rect.size;
            }

            var stale = new List<long>();
            foreach (var pair in _boxes)
            {
                if (!live.Contains(pair.Key))
                {
                    stale.Add(pair.Key);
                }
            }

            for (var index = 0; index < stale.Count; index++)
            {
                Destroy(_boxes[stale[index]].gameObject);
                _boxes.Remove(stale[index]);
            }
        }
    }
}
