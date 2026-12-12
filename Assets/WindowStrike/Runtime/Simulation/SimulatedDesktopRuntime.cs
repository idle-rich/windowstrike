using System.Collections.Generic;
using UnityEngine;
using WindowStrike.Desktop;
using WindowStrike.Platforms;
using WindowStrike.RuntimeDesktop;

namespace WindowStrike.Simulation
{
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
        private const int LowestPlatformGapFromFloorPixels = 76;
        private const int DefaultFirstPlatformGapFromFloorPixels = 88;
        private const int StairRisePixels = 84;
        private const int GuiWindowIdBase = 4100;

        private sealed class SimulatedWindowModel
        {
            public long WindowId;
            public Rect Rect;
            public bool CloseRequested;
            public Vector2 ResizeDelta;
        }

        private readonly List<SimulatedWindowModel> _windows =
            new List<SimulatedWindowModel>();
        private readonly Dictionary<int, SimulatedWindowModel> _guiWindows =
            new Dictionary<int, SimulatedWindowModel>();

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

        private void Update()
        {
            if (Source == null || DesktopRuntimeProfile.IsPaused)
            {
                return;
            }

            if (Input.GetKeyDown(KeyCode.P))
            {
                AddDefaultWindow();
            }

            SynchronizeSource();
        }

        private void OnGUI()
        {
            if (Source == null || DesktopRuntimeProfile.IsPaused)
            {
                return;
            }

            DrawToolbar();

            var previousColor = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.42f);
            _guiWindows.Clear();
            for (var index = 0; index < _windows.Count; index++)
            {
                var model = _windows[index];
                model.ResizeDelta = Vector2.zero;

                var guiWindowId = GuiWindowIdBase + index;
                _guiWindows.Add(guiWindowId, model);
                var nextRect = GUI.Window(
                    guiWindowId,
                    model.Rect,
                    DrawDesktopWindow,
                    $"SIMULATED WINDOW {model.WindowId}");

                nextRect.width = Mathf.Max(
                    MinimumWindowWidth,
                    nextRect.width + model.ResizeDelta.x);
                nextRect.height = Mathf.Max(
                    MinimumWindowHeight,
                    nextRect.height + model.ResizeDelta.y);
                model.Rect = ClampToScreen(nextRect);
            }
            GUI.color = previousColor;

            for (var index = _windows.Count - 1; index >= 0; index--)
            {
                if (!_windows[index].CloseRequested)
                {
                    continue;
                }

                Source.Remove(_windows[index].WindowId);
                _windows.RemoveAt(index);
            }

            SynchronizeSource();
            if (DesktopRuntimeProfile.UseTopEdges)
            {
                DrawPlatformEdges();
            }
        }

        private void DrawToolbar()
        {
            var width = Mathf.Min(368, Screen.width - 16);
            GUI.Box(new Rect(8, 8, width, 38), GUIContent.none);
            if (GUI.Button(new Rect(14, 14, 126, 26), "Add window [P]"))
            {
                AddDefaultWindow();
            }

            var summary = width >= 330 ? "Simulator   F8: desktop   " : "Sim   ";
            GUI.Label(new Rect(150, 17, width - 148, 21), summary + _windows.Count);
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
                Screen.height - DefaultFirstPlatformGapFromFloorPixels);
            AddWindow(
                new Rect(
                    Screen.width * (0.06f + stairStep * 0.3f),
                    firstPlatformY - (stairStep * StairRisePixels),
                    340,
                    180 + (stairStep * 30)));
        }

        private void DrawDesktopWindow(int guiWindowId)
        {
            if (!_guiWindows.TryGetValue(guiWindowId, out var model))
            {
                return;
            }

            if (GUI.Button(new Rect(model.Rect.width - 24, 2, 20, 18), "×"))
            {
                model.CloseRequested = true;
            }

            var visibleHeight = Mathf.Min(model.Rect.height, Screen.height - model.Rect.y);
            var controlsY = visibleHeight - 28;
            if (GUI.Button(new Rect(8, controlsY, 42, 20), "W−"))
            {
                model.ResizeDelta += Vector2.left * ResizeStep;
            }

            if (GUI.Button(new Rect(54, controlsY, 42, 20), "W+"))
            {
                model.ResizeDelta += Vector2.right * ResizeStep;
            }

            if (GUI.Button(new Rect(100, controlsY, 42, 20), "H−"))
            {
                model.ResizeDelta += Vector2.down * ResizeStep;
            }

            if (GUI.Button(new Rect(146, controlsY, 42, 20), "H+"))
            {
                model.ResizeDelta += Vector2.up * ResizeStep;
            }

            if (visibleHeight >= 92)
            {
                GUI.Label(
                    new Rect(10, 30, model.Rect.width - 20, 24),
                    DesktopRuntimeProfile.UseTopEdges ? "Top edge only" : "Window region");
            }

            GUI.DragWindow(new Rect(0, 0, model.Rect.width - 28, 24));
        }

        private void DrawPlatformEdges()
        {
            var previousColor = GUI.color;
            foreach (var platform in _desktop.Registry.Platforms)
            {
                var isSafe = PlatformSupportRules.HasStandingHeadroom(
                    platform.Bounds,
                    0,
                    StandingHeight);
                GUI.color = isSafe ? Color.green : new Color(1f, 0.45f, 0.1f, 1f);
                GUI.DrawTexture(
                    new Rect(
                        platform.Bounds.X,
                        platform.Bounds.Y,
                        platform.Bounds.Width,
                        4),
                    Texture2D.whiteTexture);
            }

            GUI.color = previousColor;
        }

        private void AddWindow(Rect rect)
        {
            var model = new SimulatedWindowModel
            {
                WindowId = _nextWindowId++,
                Rect = ClampToScreen(rect)
            };

            _windows.Add(model);
            UpsertSource(model);
        }

        private void SynchronizeSource()
        {
            for (var index = 0; index < _windows.Count; index++)
            {
                if (!_windows[index].CloseRequested)
                {
                    UpsertSource(_windows[index]);
                }
            }
        }

        private void UpsertSource(SimulatedWindowModel model)
        {
            Source.Upsert(
                model.WindowId,
                new PixelRect(
                    Mathf.RoundToInt(model.Rect.x),
                    Mathf.RoundToInt(model.Rect.y),
                    Mathf.RoundToInt(model.Rect.width),
                    Mathf.RoundToInt(model.Rect.height)));
        }

        private static Rect ClampToScreen(Rect rect)
        {
            rect.width = Mathf.Clamp(rect.width, MinimumWindowWidth, Screen.width);
            rect.height = Mathf.Clamp(rect.height, MinimumWindowHeight, Screen.height);
            rect.x = Mathf.Clamp(rect.x, 0, Mathf.Max(0, Screen.width - rect.width));
            rect.y = Mathf.Clamp(
                rect.y,
                0,
                Mathf.Max(0, Screen.height - (DesktopRuntimeProfile.UseTopEdges
                    ? LowestPlatformGapFromFloorPixels : rect.height)));
            return rect;
        }
    }
}
