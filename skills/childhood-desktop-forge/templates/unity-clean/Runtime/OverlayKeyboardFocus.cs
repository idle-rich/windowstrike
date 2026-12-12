using System;
using UnityEngine;
using WindowStrike.RuntimeDesktop;

namespace ChildhoodForge
{
    /// <summary>
    /// Gives the game a working keyboard without any macOS permission.
    ///
    /// Two facts collide in an overlay build. The player window is borderless,
    /// so AppKit answers NO to `canBecomeKeyWindow`; and the overlay ignores
    /// mouse events on purpose, so clicking it never activates it either. With
    /// no key window macOS delivers no key events to the Unity view, and every
    /// gameplay key reads as released however hard the player presses. The game
    /// looks frozen while it is in fact running at 60 fps.
    ///
    /// `MacOsOverlayWindowRuntime` now swaps the window onto a subclass that can
    /// become key, so the keyboard arrives the normal way: this component just
    /// claims it, stands down when another app takes it, and hands it back on a
    /// click.
    ///
    /// Why not poll the keyboard globally instead? That needs Accessibility
    /// (TCC), which is unusable for a distributed build: an ad-hoc signed app
    /// changes its CDHash on every rebuild, so the grant is invalidated each
    /// time and the player is asked again forever. Key-window focus needs no
    /// grant and survives rebuilds.
    /// </summary>
    [DefaultExecutionOrder(-950)]
    public sealed class OverlayKeyboardFocus : MonoBehaviour
    {
        private const float StripWidth = 520f;
        private const float StripHeight = 64f;
        private const float StripBottomMargin = 96f;

        private MacOsOverlayWindowRuntime _overlay;
        private bool _claimed;
        private float _nextOverlaySearchAt;
        private bool _stripInteractive;
        private GUIStyle _titleStyle;
        private GUIStyle _hintStyle;

        /// <summary>
        /// True when this process owns the keyboard. Everything else - another
        /// app, a text field inside it - means the game must stand down.
        /// </summary>
        public bool HasKeyboardFocus =>
            _overlay == null || !_overlay.IsReady || _overlay.IsApplicationActive;

        /// <summary>True when the game had to stand down because another app won.</summary>
        public bool PausedByFocus => !HasKeyboardFocus;

        private void Start()
        {
            EnsureOverlay();
            if (_overlay != null && _overlay.IsReady)
            {
                // Starting focused is the whole point: the player should be able
                // to drive the game the moment it opens.
                _overlay.ClaimKeyboard();
                _claimed = true;
            }
        }

        private void EnsureOverlay()
        {
            if (_overlay != null || Time.unscaledTime < _nextOverlaySearchAt)
            {
                return;
            }

            _nextOverlaySearchAt = Time.unscaledTime + 0.5f;
            _overlay = FindObjectOfType<MacOsOverlayWindowRuntime>();
        }

        /// <summary>
        /// Call once per frame before reading gameplay input. Handles the
        /// "click the strip to take the keyboard back" path.
        /// </summary>
        public void Tick(float uiWidth, float uiHeight)
        {
            // The overlay may be created by DesktopRuntime after this component's
            // Start, so keep looking until it exists.
            EnsureOverlay();
            if (_overlay == null || !_overlay.IsReady)
            {
                return;
            }

            if (!_claimed)
            {
                _overlay.ClaimKeyboard();
                _claimed = true;
            }

            if (HasKeyboardFocus)
            {
                ReleaseStrip();
                return;
            }

            var pixels = ToPixels(StripRect(uiWidth, uiHeight), uiWidth, uiHeight);
            var pointerOverStrip = _overlay.IsGlobalPointerInside(pixels);
            if (pointerOverStrip && !_stripInteractive)
            {
                // Only the strip accepts the mouse; the rest of the overlay
                // stays click-through so the app underneath is still usable.
                _stripInteractive = true;
                _overlay.SetPointerRegionInteractive(true);
            }
            else if (!pointerOverStrip && _stripInteractive)
            {
                ReleaseStrip();
            }

            if (_stripInteractive && Input.GetMouseButtonDown(0))
            {
                ReleaseStrip();
                _overlay.ResumeKeyboardControl();
                Debug.Log("[Forge] keyboard reclaimed by a click on the resume strip.");
            }
        }

        /// <summary>
        /// Draws the "click here to continue" strip. Call from OnGUI only while
        /// <see cref="PausedByFocus"/> is true; it draws nothing when focused.
        /// </summary>
        public void DrawResumeStrip(float uiWidth, float uiHeight)
        {
            if (!PausedByFocus)
            {
                return;
            }

            var rect = StripRect(uiWidth, uiHeight);
            var hovered = _stripInteractive;

            var previous = GUI.color;
            GUI.color = hovered
                ? new Color(0.22f, 0.85f, 1f, 0.95f)
                : new Color(0.02f, 0.07f, 0.12f, 0.82f);
            GUI.Box(rect, GUIContent.none);
            GUI.color = previous;

            _titleStyle ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false
            };
            _hintStyle ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 17,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false
            };

            _titleStyle.normal.textColor = new Color(1f, 0.88f, 0.6f);
            _hintStyle.normal.textColor = new Color(0.85f, 0.95f, 1f);

            GUI.Label(
                new Rect(rect.x, rect.y + 6f, rect.width, 28f),
                "其他应用正在使用键盘 · 游戏已待命",
                _titleStyle);
            GUI.Label(
                new Rect(rect.x, rect.y + 32f, rect.width, 28f),
                hovered ? "点一下这里继续" : "把鼠标移到这里",
                _hintStyle);
        }

        private void ReleaseStrip()
        {
            if (!_stripInteractive)
            {
                return;
            }

            _stripInteractive = false;
            if (_overlay != null && _overlay.IsReady)
            {
                _overlay.SetPointerRegionInteractive(false);
            }
        }

        private static Rect StripRect(float uiWidth, float uiHeight)
        {
            return new Rect(
                (uiWidth - StripWidth) * 0.5f,
                uiHeight - StripHeight - StripBottomMargin,
                StripWidth,
                StripHeight);
        }

        /// <summary>
        /// `IsGlobalPointerInside` speaks real pixels, while an OnGUI layout may
        /// run in a scaled space; convert so both agree about where the strip is.
        /// </summary>
        private static Rect ToPixels(Rect rect, float uiWidth, float uiHeight)
        {
            var scaleX = uiWidth > 0f ? Screen.width / uiWidth : 1f;
            var scaleY = uiHeight > 0f ? Screen.height / uiHeight : 1f;
            return new Rect(
                rect.x * scaleX,
                rect.y * scaleY,
                rect.width * scaleX,
                rect.height * scaleY);
        }
    }
}
