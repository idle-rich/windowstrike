using UnityEngine;

namespace WindowStrike.RuntimeDesktop
{
    /// <summary>Draw and hit-test in the same top-left GUI coordinate space.</summary>
    public sealed class DesktopResumeControl
    {
        private static readonly Color32 Surface = new Color32(22, 26, 40, 250);
        private static readonly Color32 Accent = new Color32(255, 218, 92, 255);
        private static readonly Color32 Pressed = new Color32(255, 164, 80, 255);
        private readonly GUIContent _caption = new GUIContent();
        private GUIStyle _label;

        // Optional scene skin. The shared overlay still owns hit testing and input.
        internal static System.Action<Rect, string, bool, Color> Paint { get; set; }

        public static Rect SafeArea(float width, float height)
        {
            var safe = Screen.safeArea;
            if (Screen.width <= 0 || Screen.height <= 0 || safe.width <= 0 || safe.height <= 0)
            {
                return new Rect(0f, 0f, width, height);
            }

            var sx = width / Screen.width;
            var sy = height / Screen.height;
            return new Rect(
                safe.x * sx, (Screen.height - safe.yMax) * sy, safe.width * sx, safe.height * sy);
        }

        public static Rect Bounds(float width, float height)
        {
            return Bounds(new Rect(0f, 0f, width, height));
        }

        public static Rect Bounds(Rect topLeftSafeArea)
        {
            if (topLeftSafeArea.width <= 0f || topLeftSafeArea.height <= 0f)
            {
                return Rect.zero;
            }

            var scale = Mathf.Min(
                Mathf.Clamp(topLeftSafeArea.height / 1080f, 1f, 2f),
                Mathf.Min(topLeftSafeArea.width / 208f, topLeftSafeArea.height / 72f));
            return new Rect(
                topLeftSafeArea.xMax - 196f * scale,
                topLeftSafeArea.center.y - 24f * scale,
                184f * scale,
                48f * scale);
        }

        public bool Draw(Rect rect, string text, Font font = null, bool hovered = false)
        {
            if (rect.width <= 0f || rect.height <= 0f)
            {
                return false;
            }

            var active = hovered || rect.Contains(Event.current.mousePosition);
            var accent = active && Input.GetMouseButton(0) ? Pressed : Accent;
            var previous = GUI.color;
            var depth = GUI.depth;
            GUI.depth = -100;
            if (Paint == null)
                DrawDefault(rect, text, font, active, accent);
            else if (Event.current.type == EventType.Repaint)
                Paint(rect, text, active, accent);
            GUI.color = previous;
            GUI.depth = depth;
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        private void DrawDefault(Rect rect, string text, Font font, bool active, Color32 accent)
        {
            var scale = rect.height / 48f;
            GUI.color = active ? accent : Surface;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = active ? Surface : accent;
            GUI.DrawTexture(new Rect(rect.x, rect.y, 4f * scale, rect.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            _label ??= new GUIStyle(GUIStyle.none)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                clipping = TextClipping.Clip
            };
            _label.font = font;
            _label.normal.textColor = active ? (Color)Surface : Color.white;
            _label.fontSize = Mathf.Max(1, Mathf.RoundToInt(15f * scale));
            _caption.text = text;
            var available = rect.width - 18f * scale;
            var required = _label.CalcSize(_caption).x;
            if (required > available)
            {
                _label.fontSize = Mathf.Max(1, Mathf.FloorToInt(_label.fontSize * available / required));
            }

            GUI.Label(rect, _caption, _label);
        }
    }
}
