using System.Collections.Generic;
using UnityEngine;

namespace WindowStrike.RuntimeDesktop
{
    /// <summary>
    /// Hides and restores the Unity-drawn game while desktop text input owns
    /// focus. Only objects that were enabled by the game are restored.
    /// </summary>
    public sealed class GamePresentationVisibility
    {
        private readonly List<Renderer> _hiddenRenderers = new List<Renderer>();
        private readonly List<Canvas> _hiddenCanvases = new List<Canvas>();

        public static bool IsHidden { get; private set; }

        public void Hide()
        {
            if (IsHidden)
            {
                return;
            }

            IsHidden = true;
            _hiddenRenderers.Clear();
            _hiddenCanvases.Clear();

            var renderers = Object.FindObjectsOfType<Renderer>();
            for (var index = 0; index < renderers.Length; index++)
            {
                var renderer = renderers[index];
                if (!renderer.enabled)
                {
                    continue;
                }

                renderer.enabled = false;
                _hiddenRenderers.Add(renderer);
            }

            var canvases = Object.FindObjectsOfType<Canvas>();
            for (var index = 0; index < canvases.Length; index++)
            {
                var canvas = canvases[index];
                if (!canvas.enabled)
                {
                    continue;
                }

                canvas.enabled = false;
                _hiddenCanvases.Add(canvas);
            }
        }

        public void Restore()
        {
            for (var index = 0; index < _hiddenRenderers.Count; index++)
            {
                var renderer = _hiddenRenderers[index];
                if (renderer != null)
                {
                    renderer.enabled = true;
                }
            }

            for (var index = 0; index < _hiddenCanvases.Count; index++)
            {
                var canvas = _hiddenCanvases[index];
                if (canvas != null)
                {
                    canvas.enabled = true;
                }
            }

            _hiddenRenderers.Clear();
            _hiddenCanvases.Clear();
            IsHidden = false;
        }
    }
}
