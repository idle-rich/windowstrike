using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.SceneManagement;
using WindowStrike.Desktop;
using WindowStrike.Platforms;
using WindowStrike.Simulation;

namespace WindowStrike.RuntimeDesktop
{
    public enum DesktopWindowSourceMode
    {
        Simulated,
        NativeMacOS,
        NativeWindows
    }

    /// <summary>
    /// Owns the active privacy-safe desktop source and the shared platform
    /// registry. Gameplay code consumes this component without knowing whether
    /// geometry came from the simulator, CoreGraphics or the Win32 adapter.
    /// </summary>
    [DefaultExecutionOrder(-1100)]
    public sealed class DesktopRuntime : MonoBehaviour
    {
        private const float CaptureIntervalSeconds = 0.1f;
        // Front to back, before top-edge projection or occlusion. A focus
        // change can reorder windows without moving or resizing any of them.
        internal readonly List<(long Id, PixelRect Bounds)> WindowFrames =
            new List<(long, PixelRect)>();
        private IDesktopWindowSource _source;
        private IDisposable _disposableSource;
        private float _nextCaptureAt;
        private string _lastCaptureError;
        private bool _hasLoggedCapture;

        public WindowPlatformRegistry Registry { get; private set; }

        public DesktopWindowSourceMode SourceMode { get; private set; }

        public PixelRect CoordinateSpaceBounds =>
            SourceMode == DesktopWindowSourceMode.Simulated
                ? new PixelRect(
                    0,
                    0,
                    Mathf.Max(1, Screen.width),
                    Mathf.Max(1, Screen.height))
                : GetPrimaryScreenBounds();

        internal SimulatedDesktopWindowSource SimulationSource { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "DesktopPrototype"
                || FindObjectOfType<DesktopRuntime>() != null)
            {
                return;
            }

            var host = new GameObject("WindowStrike Desktop Runtime");
            DontDestroyOnLoad(host);
            var desktop = host.AddComponent<DesktopRuntime>();
            desktop.AttachSourceComponents();
            DesktopRuntimeProfile.Attach(host);
        }

        private void AttachSourceComponents()
        {
            var overlay = GetComponent<DesktopOverlayWindowRuntimeBase>();
            var simulator = GetComponent<SimulatedDesktopRuntime>();
            var simulated = SourceMode == DesktopWindowSourceMode.Simulated;
            if (simulator != null)
            {
                // Disable rather than destroy so F8 preserves the user's window layout.
                simulator.enabled = simulated;
            }
            else if (simulated)
            {
                gameObject.AddComponent<SimulatedDesktopRuntime>();
            }

            if (simulated || overlay != null)
            {
                overlay?.SetSimulatorActive(simulated);
                return;
            }

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            gameObject.AddComponent<MacOsOverlayWindowRuntime>();
#elif UNITY_STANDALONE_WIN && !UNITY_EDITOR
            gameObject.AddComponent<WindowsOverlayWindowRuntime>();
#endif
            DesktopRuntimeProfile.AttachNative(gameObject);
        }

        private void Awake()
        {
            Application.runInBackground = true;
            Registry = new WindowPlatformRegistry();

            if (!ShouldForceSimulation() && TryUseNativeDesktopSource())
            {
                return;
            }

            // A failed initial capture may already have installed the fallback.
            if (SimulationSource == null)
            {
                UseSimulationSource();
            }
        }

        private void Update()
        {
            if (DesktopRuntimeProfile.IsPaused)
            {
                return;
            }

            if (DesktopRuntimeProfile.ToggleSourcePressed)
            {
                ToggleSourceForDiagnostics();
            }

            if (Time.realtimeSinceStartup < _nextCaptureAt)
            {
                return;
            }

            _nextCaptureAt = Time.realtimeSinceStartup + CaptureIntervalSeconds;
            CaptureNow();
        }

        private void CaptureNow()
        {
            try
            {
                var snapshots = _source.Capture();
                Registry.ApplySnapshot(
                    snapshots,
                    Time.realtimeSinceStartupAsDouble);
                _lastCaptureError = null;
                if (!_hasLoggedCapture)
                {
                    _hasLoggedCapture = true;
                    UnityEngine.Debug.Log(
                        $"WindowStrike desktop source {SourceMode} captured " +
                        $"{snapshots.Count} eligible windows.");
                }
            }
            catch (Exception exception)
            {
                _lastCaptureError = exception.Message;
                UnityEngine.Debug.LogWarning(
                    $"Desktop source {SourceMode} failed; using simulator. {exception}");
                UseSimulationSource();
                AttachSourceComponents();
            }
        }

        private bool TryUseNativeMacOsSource()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            try
            {
                SetSource(
                    new MacOsDesktopWindowSource(
                        Process.GetCurrentProcess().Id,
                        GetPrimaryScreenBounds, WindowFrames),
                    DesktopWindowSourceMode.NativeMacOS);
                CaptureNow();
                return SourceMode == DesktopWindowSourceMode.NativeMacOS;
            }
            catch (Exception exception)
            {
                _lastCaptureError = exception.Message;
                UnityEngine.Debug.LogWarning(
                    $"Could not initialize macOS desktop windows: {exception}");
            }
#endif
            return false;
        }

        private bool TryUseNativeWindowsSource()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            try
            {
                var source = new WindowsDesktopWindowSource(
                    Process.GetCurrentProcess().Id,
                    GetPrimaryScreenBounds, WindowFrames);
                // The source logs its own hook installation diagnostics.
                SetSource(source, DesktopWindowSourceMode.NativeWindows);
                CaptureNow();
                return SourceMode == DesktopWindowSourceMode.NativeWindows;
            }
            catch (Exception exception)
            {
                _lastCaptureError = exception.Message;
                UnityEngine.Debug.LogWarning(
                    $"Could not initialize Windows desktop windows: {exception}");
            }
#endif
            return false;
        }

        private bool TryUseNativeDesktopSource()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            return TryUseNativeMacOsSource();
#elif UNITY_STANDALONE_WIN && !UNITY_EDITOR
            return TryUseNativeWindowsSource();
#else
            return false;
#endif
        }

        private void UseSimulationSource()
        {
            SimulationSource = new SimulatedDesktopWindowSource();
            SetSource(SimulationSource, DesktopWindowSourceMode.Simulated);
        }

        private void SetSource(
            IDesktopWindowSource source,
            DesktopWindowSourceMode mode)
        {
            _disposableSource?.Dispose();
            WindowFrames.Clear();
            _source = source;
            _disposableSource = source as IDisposable;
            SourceMode = mode;
            if (mode != DesktopWindowSourceMode.Simulated)
            {
                SimulationSource = null;
            }

            Registry.Clear();
            _nextCaptureAt = 0f;
            _hasLoggedCapture = false;
        }

        private void ToggleSourceForDiagnostics()
        {
            if (SourceMode != DesktopWindowSourceMode.Simulated)
            {
                UseSimulationSource();
                AttachSourceComponents();
                return;
            }

            if (TryUseNativeDesktopSource())
            {
                AttachSourceComponents();
            }
        }

        private static bool ShouldForceSimulation()
        {
            var arguments = Environment.GetCommandLineArgs();
            for (var index = 0; index < arguments.Length; index++)
            {
                if (string.Equals(
                        arguments[index],
                        "-windowstrike-simulated",
                        StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static PixelRect GetPrimaryScreenBounds()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            if (MacOsScreenGeometry.TryGetPrimaryScreenBounds(out var macOsBounds))
            {
                return macOsBounds;
            }
#endif

            var width = Display.main.systemWidth;
            var height = Display.main.systemHeight;
            if (width <= 0 || height <= 0)
            {
                width = Screen.currentResolution.width;
                height = Screen.currentResolution.height;
            }

            return new PixelRect(0, 0, width, height);
        }

        private void OnDestroy()
        {
            _disposableSource?.Dispose();
            _disposableSource = null;
            Registry?.Clear();
        }
    }
}
