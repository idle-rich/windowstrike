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
        private const int MinimumWindowWidth = 180;
        private const int MinimumWindowHeight = 100;
        private const int ResizeStep = 40;
        private const int DefaultStandingHeightPixels = 72;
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
        private SimulatedDesktopWindowSource _source;
        private long _nextWindowId = 1;

        private void Awake()
        {
            _desktop = GetComponent<DesktopRuntime>();
            _source = _desktop?.SimulationSource;
            if (_desktop == null || _source == null)
            {
                enabled = false;
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.P))
            {
                AddStairWindow();
            }

            SynchronizeSource();
        }

        private void OnGUI()
        {
            if (GamePresentationVisibility.IsHidden)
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

                _source.Remove(_windows[index].WindowId);
                _windows.RemoveAt(index);
            }

            SynchronizeSource();
            DrawPlatformEdges();
            DrawDiagnostics();
        }

        private void DrawToolbar()
        {
            GUI.Box(new Rect(10, 10, 430, 96), GUIContent.none);
            GUI.Label(new Rect(20, 16, 390, 22), "WindowStrike — simulated desktop fallback");
            GUI.Label(new Rect(20, 36, 390, 20), "F8: try real desktop; P: add a simulated window.");
            GUI.Label(new Rect(20, 56, 390, 20), "Drag title bars; window bodies may extend below the screen.");

            if (GUI.Button(new Rect(20, 78, 110, 22), "Add window [P]"))
            {
                AddStairWindow();
            }

            GUI.Label(
                new Rect(145, 79, 180, 20),
                $"Platforms: {_desktop.Registry.Count}");
        }

        private void AddStairWindow()
        {
            var stairStep = (int)((_nextWindowId - 1) % 3);
            var firstPlatformY = Mathf.Max(
                DefaultStandingHeightPixels,
                Screen.height - DefaultFirstPlatformGapFromFloorPixels);
            AddWindow(
                new Rect(
                    100 + (stairStep * 400),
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

            var controlsY = model.Rect.height - 28;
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

            GUI.Label(
                new Rect(12, 34, model.Rect.width - 24, 44),
                "Only this window's TOP edge becomes a platform.\n" +
                "The body and side edges have no gameplay collision.");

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
                    DefaultStandingHeightPixels);
                GUI.color = isSafe ? Color.green : new Color(1f, 0.45f, 0.1f, 1f);
                GUI.DrawTexture(
                    new Rect(
                        platform.Bounds.X,
                        platform.Bounds.Y,
                        platform.Bounds.Width,
                        4),
                    Texture2D.whiteTexture);
            }

            GUI.color = new Color(1f, 0.3f, 0.3f, 0.8f);
            GUI.DrawTexture(
                new Rect(0, DefaultStandingHeightPixels, Screen.width, 1),
                Texture2D.whiteTexture);
            GUI.color = previousColor;
        }

        private void DrawDiagnostics()
        {
            var height = 32 + (_desktop.Registry.Count * 22);
            var left = Mathf.Max(10, Screen.width - 390);
            GUI.Box(new Rect(left, 10, 380, height), GUIContent.none);
            GUI.Label(
                new Rect(left + 10, 16, 360, 20),
                "Green=safe platform, orange=insufficient headroom");

            var line = 0;
            foreach (var platform in _desktop.Registry.Platforms)
            {
                GUI.Label(
                    new Rect(left + 10, 38 + (line * 22), 360, 20),
                    $"#{platform.WindowId} {platform.Bounds} " +
                    $"enemies {platform.MobileEnemyOccupancy}/3");
                line++;
            }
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
            _source.Upsert(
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
                Mathf.Max(0, Screen.height - LowestPlatformGapFromFloorPixels));
            return rect;
        }
    }
}
