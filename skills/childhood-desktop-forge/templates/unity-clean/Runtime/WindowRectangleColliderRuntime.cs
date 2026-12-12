using System.Collections.Generic;
using UnityEngine;
using WindowStrike.RuntimeDesktop;

namespace ChildhoodForge
{
    /// <summary>
    /// Projects registry rectangles into box colliders. The desktop profile
    /// chooses this or the edge projector. Each owns only its own children.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DesktopRuntime))]
    public sealed class WindowRectangleColliderRuntime : MonoBehaviour
    {
        public string LayerName = "Ground";

        private readonly Dictionary<long, BoxCollider2D> _boxes =
            new Dictionary<long, BoxCollider2D>();
        private readonly List<long> _removed = new List<long>();
        private DesktopRuntime _desktop;

        private void Awake()
        {
            _desktop = GetComponent<DesktopRuntime>();
        }

        private void LateUpdate()
        {
            var camera = Camera.main;
            if (_desktop == null || _desktop.Registry == null || camera == null
                || Screen.width < 1 || Screen.height < 1)
            {
                ClearBoxes();
                return;
            }

            var registry = _desktop.Registry;
            var space = _desktop.CoordinateSpaceBounds;
            var layer = LayerMask.NameToLayer(LayerName);
            foreach (var platform in registry.Platforms)
            {
                var id = platform.WindowId;
                if (!_boxes.TryGetValue(id, out var box) || box == null)
                {
                    var child = new GameObject($"Window Rectangle #{id}");
                    child.transform.SetParent(transform, false);
                    box = child.AddComponent<BoxCollider2D>();
                    _boxes[id] = box;
                }

                var rect = DesktopRectMapper.ToWorldRect(space, camera, platform.Bounds);
                if (layer >= 0 && box.gameObject.layer != layer)
                {
                    box.gameObject.layer = layer;
                }

                if (box.transform.position != (Vector3)rect.center)
                {
                    box.transform.position = rect.center;
                }

                if (box.size != rect.size)
                {
                    box.size = rect.size;
                }
            }

            if (_boxes.Count == registry.Count)
            {
                return;
            }

            _removed.Clear();
            foreach (var pair in _boxes)
            {
                if (!registry.TryGet(pair.Key, out _))
                {
                    _removed.Add(pair.Key);
                }
            }

            foreach (var id in _removed)
            {
                RemoveBox(_boxes[id]);
                _boxes.Remove(id);
            }
        }

        private void OnDisable() => ClearBoxes();

        private void ClearBoxes()
        {
            foreach (var box in _boxes.Values)
            {
                RemoveBox(box);
            }

            _boxes.Clear();
        }

        private static void RemoveBox(BoxCollider2D box)
        {
            if (box != null)
            {
                box.enabled = false;
                Destroy(box.gameObject);
            }
        }
    }
}
