using UnityEngine;
using WindowStrike.Gameplay;

namespace WindowStrike.Simulation
{
    /// <summary>Read-only, compact status for the transparent surface. Never draws a click target.</summary>
    internal sealed class DesktopStatusStrip
    {
        private static readonly Color Accent = new Color32(255, 218, 92, 255);
        private static readonly Color Surface = new Color32(16, 21, 34, 244);
        private GUIStyle _text;
        private int _lastLives = -1;
        private int _lastSeconds = -1;
        private string _lives;
        private string _timer;

        internal static Rect Bounds(Rect safe)
        {
            // A borderless macOS surface includes the menu bar even when Screen.safeArea
            // covers the full display. Leave space for the simulator on the right.
            var scale = Mathf.Min(Mathf.Clamp(safe.height / 960f, 1f, 2.5f),
                Mathf.Min(safe.width / 304f, safe.height / 142f));
            return new Rect(safe.x + 14f * scale, safe.y + 44f * scale, 176f * scale, 32f * scale);
        }

        public void Draw(Rect safe, WindowStrikeModeRules rules, int lives, int seconds, bool respawning)
        {
            if (Event.current.type != EventType.Repaint || safe.width <= 0 || safe.height <= 0)
                return;

            var rect = Bounds(safe);
            var scale = rect.height / 32f;
            _text ??= new GUIStyle(GUIStyle.none)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                clipping = TextClipping.Clip
            };
            _text.fontSize = Mathf.Max(1, Mathf.RoundToInt(14f * scale));
            var oldColor = GUI.color;
            if (respawning)
            {
                Block(rect, "RESPAWNING...", Accent, Surface);
            }
            else
            {
                if (_lastLives != lives || _lives == null)
                {
                    _lastLives = lives;
                    _lives = rules.HasUnlimitedLives ? "UNLIMITED" : lives == 1 ? "1 LIFE" : $"{lives} LIVES";
                }
                Block(new Rect(rect.x, rect.y, 82 * scale, rect.height), rules.DisplayName, Surface, Accent);
                Block(new Rect(rect.x + 82 * scale, rect.y, 94 * scale, rect.height), _lives, Color.white, Surface);
            }

            if (seconds > 0)
            {
                if (_lastSeconds != seconds)
                {
                    _lastSeconds = seconds;
                    _timer = $"BOSS IN   {seconds}s";
                }
                rect.y += 36 * scale;
                Block(rect, _timer, Accent, Surface);
            }
            GUI.color = oldColor;
        }

        private void Block(Rect rect, string caption, Color foreground, Color background)
        {
            GUI.color = background;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
            _text.normal.textColor = foreground;
            GUI.Label(rect, caption, _text);
        }
    }
}
