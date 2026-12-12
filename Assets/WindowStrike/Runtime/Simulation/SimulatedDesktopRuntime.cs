using System.Collections.Generic;
using UnityEngine;
using WindowStrike.Desktop;
using WindowStrike.Platforms;
using WindowStrike.RuntimeDesktop;

namespace WindowStrike.Simulation
{
    // AppKit can briefly publish a zero-sized or one-point (2px Retina)
    // surface while changing spaces. Keep the last valid layout and colliders
    // until both Unity and the active camera have a usable viewport again.
    internal static class DesktopRenderSurface
    {
        internal static bool IsReady => Screen.width > 2 && Screen.height > 2;

        internal static bool TryGetCamera(ref Camera camera)
        {
            if (camera == null)
                camera = Camera.main;

            return IsReady && camera != null && camera.pixelWidth > 2 && camera.pixelHeight > 2;
        }
    }

    /// <summary>
    /// In-game geometry editor used when native desktop capture is unavailable
    /// or explicitly selected with F8/-windowstrike-simulated.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class SimulatedDesktopRuntime : MonoBehaviour
    {
        private const int MinimumWindowWidth = 196;
        private const int MinimumWindowHeight = 100;
        private const int ResizeStep = 40;
        private static int StandingHeight => DesktopRuntimeProfile.StandingHeightPixels;
        // Keep the title and close control above the Dock, including on Retina.
        // A fraction of the viewport also keeps the first ledge within one jump.
        private static float ControlScale => Mathf.Clamp(Screen.height / 960f, 1f, 2.5f);
        private static float LowestPlatformGap => Screen.height * 0.125f;
        private static readonly Color Surface = new Color32(22, 26, 40, 245);
        private static readonly Color ButtonFace = new Color32(53, 63, 89, 255);
        private static readonly Color Accent = new Color32(255, 218, 92, 255);
        private static readonly Color Ink = new Color32(242, 246, 255, 255);
        private static readonly Color Outline = new Color32(144, 167, 205, 218);

        private sealed class SimulatedWindowModel
        {
            public long WindowId;
            public Rect Rect;
            public string Label;
            public string DragLabel;
            public string ToolbarLabel;
            public PixelRect Bounds => new PixelRect(
                Mathf.RoundToInt(Rect.x), Mathf.RoundToInt(Rect.y),
                Mathf.RoundToInt(Rect.width), Mathf.RoundToInt(Rect.height));
        }

        // The last window is selected and painted in front. Geometry always
        // stays in render pixels; only the controls use a display scale.
        private readonly List<SimulatedWindowModel> _windows = new List<SimulatedWindowModel>();
        private SimulatedWindowModel Selected => _windows.Count == 0 ? null : _windows[_windows.Count - 1];
        private SimulatedWindowModel _pressed;
        private Vector2 _grabOffset;
        private bool _closing;
        private GUIStyle _label;
        private readonly GUIContent _caption = new GUIContent();

        public bool InteractionBlocked { get; set; }

        private DesktopRuntime _desktop;
        private SimulatedDesktopWindowSource Source => _desktop?.SimulationSource;
        private long _nextWindowId = 1;

        private void Awake()
        {
            _desktop = GetComponent<DesktopRuntime>();
            if (Source == null)
            {
                enabled = false;
            }
        }

        private void OnEnable()
        {
            // Switching back from the native desktop creates a fresh source.
            if (Source != null && DesktopRenderSurface.IsReady)
            {
                SynchronizeSource();
            }
        }

        private void OnDisable() => _pressed = null;

        private void Update()
        {
            if (Source == null || DesktopRuntimeProfile.IsPaused || InteractionBlocked || !DesktopRenderSurface.IsReady)
            {
                _pressed = null;
                return;
            }

            if (DesktopRuntimeProfile.AddWindowPressed)
            {
                AddDefaultWindow();
            }

            SynchronizeSource();
        }

        private void OnGUI()
        {
            if (Source == null || DesktopRuntimeProfile.IsPaused || !DesktopRenderSurface.IsReady)
            {
                return;
            }

            var previousColor = GUI.color;
            var previousDepth = GUI.depth;
            GUI.depth = 100;
            var scale = ControlScale;
            var toolbar = ToolbarBounds(scale);
            if (!InteractionBlocked)
            {
                HandleWindowInput(toolbar, scale);
            }

            if (Event.current.type == EventType.Repaint)
            {
                foreach (var window in _windows)
                {
                    DrawWindow(window, scale);
                }
            }

            if (!InteractionBlocked)
            {
                DrawToolbar(toolbar, scale);
            }

            GUI.depth = previousDepth;
            GUI.color = previousColor;
        }

        private static Rect ToolbarBounds(float scale)
        {
            var safe = DesktopResumeControl.SafeArea(Screen.width, Screen.height);
            var inset = 12f * scale;
            var room = Mathf.Max(1f, safe.width - 2f * inset);
            var belowHud = room < 600f * scale;
            var width = Mathf.Min(526f * scale, belowHud ? room : room - 290f * scale);
            var top = Mathf.Max(safe.y, 44f * scale);
            if (belowHud)
            {
                top += 80f * scale;
            }

            var height = 36f * scale;
            return new Rect(safe.xMax - inset - width,
                Mathf.Clamp(top, safe.y, Mathf.Max(safe.y, safe.yMax - height)), width, height);
        }

        private void DrawToolbar(Rect bar, float scale)
        {
            var window = Selected;
            var wide = bar.width >= 460f * scale;
            Fill(bar, Surface);
            var gap = 3f * scale;
            var add = new Rect(bar.x + gap, bar.y + gap,
                Mathf.Min(wide ? 132f * scale : 100f * scale, bar.width * 0.34f), bar.height - gap * 2);
            if (Button(add, wide ? "+ Add window [P]" : "+ Add [P]", scale, true))
            {
                AddDefaultWindow();
            }

            var info = new Rect(add.xMax + gap, add.y, bar.xMax - add.xMax - gap * 2, add.height);
            if (window == null)
            {
                Label(info, wide ? "Simulator    /    Drag a title to move    /    F8 Desktop" : "Simulator   F8 Desktop", scale, Ink);
                return;
            }

            // A low top-edge platform can be only 30 logical pixels high.
            // Keep its resize targets here, without lifting or widening it.
            var width = Mathf.Min(wide ? 68f * scale : 36f * scale, info.width * 0.19f);
            info.width -= (width + gap) * 4;
            Label(info, wide ? window.ToolbarLabel : window.Label, scale, Accent);
            var box = new Rect(info.xMax + gap, info.y, width, info.height);
            var rect = window.Rect;
            if (Button(box, wide ? "Width -" : "W-", scale)) rect.width -= ResizeStep;
            box.x += width + gap;
            if (Button(box, wide ? "Width +" : "W+", scale)) rect.width += ResizeStep;
            box.x += width + gap;
            if (Button(box, wide ? "Height -" : "H-", scale)) rect.height -= ResizeStep;
            box.x += width + gap;
            if (Button(box, wide ? "Height +" : "H+", scale)) rect.height += ResizeStep;
            if (rect != window.Rect)
            {
                window.Rect = ClampToScreen(rect);
                UpsertSource(window);
            }
        }

        private void AddDefaultWindow()
        {
            if (!DesktopRuntimeProfile.UseTopEdges)
            {
                var index = (int)((_nextWindowId - 1) % 6);
                AddWindow(new Rect(
                    Screen.width * (0.06f + index % 3 * 0.3f),
                    Screen.height * (0.22f + index / 3 * 0.4f),
                    Screen.width * 0.24f, Screen.height * 0.3f));
                return;
            }

            var stairStep = (int)((_nextWindowId - 1) % 3);
            var firstPlatformY = Mathf.Max(
                StandingHeight,
                Screen.height * 0.85f);
            AddWindow(
                new Rect(
                    Screen.width * (0.13f + stairStep * 0.3f),
                    firstPlatformY - stairStep * Screen.height * 0.09f,
                    340,
                    180 + (stairStep * 30)));
        }

        private static Rect Header(Rect rect, float scale)
        {
            rect.height = Mathf.Min(34f * scale, Mathf.Min(rect.height, Screen.height - rect.y));
            return rect;
        }

        private static Rect CloseButton(Rect header)
        {
            return new Rect(header.xMax - header.height, header.y, header.height, header.height);
        }

        private void HandleWindowInput(Rect toolbar, float scale)
        {
            var e = Event.current;
            if (e.button != 0 || e.type == EventType.Used)
            {
                return;
            }

            var point = e.mousePosition;
            if (e.type == EventType.MouseDown)
            {
                _pressed = null;
                if (toolbar.Contains(point)) return;
                for (var i = _windows.Count - 1; i >= 0; i--)
                {
                    var window = _windows[i];
                    var header = Header(window.Rect, scale);
                    if (!header.Contains(point)) continue;
                    _pressed = window;
                    _closing = CloseButton(header).Contains(point);
                    _grabOffset = point - window.Rect.position;
                    _windows.RemoveAt(i);
                    _windows.Add(window);
                    e.Use();
                    break;
                }
            }
            else if (_pressed != null && e.type == EventType.MouseDrag)
            {
                if (!_closing)
                {
                    var rect = _pressed.Rect;
                    rect.position = point - _grabOffset;
                    _pressed.Rect = ClampToScreen(rect);
                    UpsertSource(_pressed);
                }
                e.Use();
            }
            else if (_pressed != null && e.type == EventType.MouseUp)
            {
                if (_closing && CloseButton(Header(_pressed.Rect, scale)).Contains(point))
                {
                    Source.Remove(_pressed.WindowId);
                    _windows.Remove(_pressed);
                }
                _pressed = null;
                e.Use();
            }
        }

        private void DrawWindow(SimulatedWindowModel window, float scale)
        {
            var rect = window.Rect;
            var header = Header(rect, scale);
            var close = CloseButton(header);
            var selected = window == Selected;
            var edge = selected ? Accent : Outline;
            var stroke = Mathf.Max(1f, Mathf.Round(scale));
            Fill(rect, new Color32(46, 58, 83, 40));
            Fill(new Rect(rect.x, rect.y, stroke, rect.height), Outline);
            Fill(new Rect(rect.xMax - stroke, rect.y, stroke, rect.height), Outline);
            Fill(new Rect(rect.x, rect.yMax - stroke, rect.width, stroke), Outline);
            var dragging = window == _pressed && !_closing;
            var tint = Surface;
            tint.a = dragging ? 0.36f : 0.78f;
            Fill(header, tint);
            var title = new Rect(header.x, header.y, close.x - header.x, header.height);
            Label(title, title.width > 96f * scale && !InteractionBlocked
                ? window.DragLabel : window.Label, scale, edge);
            if (!InteractionBlocked && !dragging)
            {
                var over = close.Contains(Event.current.mousePosition);
                Fill(close, over ? Accent : ButtonFace);
                Label(close, "X", scale, over ? Surface : Ink);
            }

            if (DesktopRuntimeProfile.UseTopEdges
                && !PlatformSupportRules.HasStandingHeadroom(window.Bounds, 0, StandingHeight))
            {
                edge = new Color32(255, 139, 80, 255);
            }

            Fill(new Rect(header.x, header.y, header.width, 2f * stroke), edge);
        }

        private static void Fill(Rect rect, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
        }

        private void Label(Rect rect, string text, float scale, Color color)
        {
            if (Event.current.type != EventType.Repaint || rect.width <= 0) return;
            _label ??= new GUIStyle(GUIStyle.none)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                clipping = TextClipping.Clip
            };
            _caption.text = text;
            _label.fontSize = Mathf.RoundToInt(13f * scale);
            var measured = _label.CalcSize(_caption).x;
            if (measured > rect.width - 6f * scale)
            {
                _label.fontSize = Mathf.Max(1, Mathf.FloorToInt(_label.fontSize * (rect.width - 6f * scale) / measured));
            }

            GUI.color = Color.white;
            _label.normal.textColor = color;
            GUI.Label(rect, _caption, _label);
        }

        private bool Button(Rect rect, string caption, float scale, bool primary = false)
        {
            var over = rect.Contains(Event.current.mousePosition);
            Fill(rect, over ? Ink : primary ? Accent : ButtonFace);
            Label(rect, caption, scale, over || primary ? Surface : Ink);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        private void AddWindow(Rect rect)
        {
            var label = "#" + _nextWindowId;
            var model = new SimulatedWindowModel
            {
                Label = label,
                DragLabel = "Drag  " + label,
                ToolbarLabel = "Window " + label,
                WindowId = _nextWindowId++,
                Rect = ClampToScreen(rect)
            };

            _windows.Add(model);
            UpsertSource(model);
        }

        private void SynchronizeSource()
        {
            foreach (var window in _windows)
            {
                window.Rect = ClampToScreen(window.Rect);
                UpsertSource(window);
            }
        }

        private void UpsertSource(SimulatedWindowModel model)
        {
            Source.Upsert(model.WindowId, model.Bounds);
        }

        private static Rect ClampToScreen(Rect rect)
        {
            rect.width = Mathf.Clamp(rect.width, MinimumWindowWidth, Screen.width);
            rect.height = Mathf.Clamp(rect.height, MinimumWindowHeight, Screen.height);
            rect.x = Mathf.Clamp(rect.x, 0, Mathf.Max(0, Screen.width - rect.width));
            // A title hidden by the toolbar cannot receive another drag or close.
            var toolbar = ToolbarBounds(ControlScale);
            var minTop = rect.xMax > toolbar.xMin && rect.xMin < toolbar.xMax
                ? toolbar.yMax + 4f * ControlScale : 44f * ControlScale;
            var maxTop = Mathf.Max(0f, Screen.height - (DesktopRuntimeProfile.UseTopEdges
                ? LowestPlatformGap : rect.height));
            rect.y = Mathf.Clamp(rect.y, Mathf.Min(minTop, maxTop), maxTop);
            return rect;
        }
    }
}
