using UnityEngine;
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using PauseHost = WindowStrike.RuntimeDesktop.MacOsKeyboardControlModeRuntime;
#elif UNITY_STANDALONE_WIN && !UNITY_EDITOR
using PauseHost = WindowStrike.RuntimeDesktop.WindowsKeyboardControlModeRuntime;
#else
using PauseHost = WindowStrike.RuntimeDesktop.DesktopKeyboardControlModeRuntimeBase;
#endif

namespace ChildhoodForge
{
    /// <summary>Adapt the shared desktop pause owner to the generated game's input and diagnostics.</summary>
    [DefaultExecutionOrder(-950)]
    [DisallowMultipleComponent]
    public sealed class OverlayKeyboardFocus : PauseHost
    {
        public static OverlayKeyboardFocus Instance { get; private set; }
        public KeyCode QuitKey = KeyCode.F10;
        public bool IsPaused => IsPausedForDesktopInput;
        public bool ManualPause => IsPaused && !PausedByFocus;

        private ForgeDiagnostics _diagnostics;
        private bool _wasFocused;
        private bool _wasPaused;

#if UNITY_EDITOR || !(UNITY_STANDALONE_OSX || UNITY_STANDALONE_WIN)
        // The simulated host uses the base class's focused Esc and GUI button only.
        protected override RuntimePlatform PlayerPlatform => Application.platform;
        protected override bool WasEscapePressed() => false;
        protected override Vector2Int PointerPosition() => default;
        protected override bool IsResumeShortcutDown() => false;
        protected override bool IsLeftMouseButtonDown() => false;
        protected override bool ReadMousePress() => false;
#endif

        protected override void OnEnable()
        {
            if (Instance != null && Instance != this)
            {
                enabled = false;
                return;
            }

            Instance = this;
            base.OnEnable();
            DesktopActionInput.Reset();
            _diagnostics = ForgeDiagnostics.Start();
        }

        protected override void OnDisable()
        {
            if (Instance != this)
                return;

            base.OnDisable();
            _diagnostics?.Dispose();
            _diagnostics = null;
            DesktopActionInput.Reset();
            Instance = null;
        }

        internal void RecordInput(bool unity, bool native) => _diagnostics?.RecordInput(unity, native);

        protected override void Update()
        {
            base.Update();
            var focused = HasKeyboardFocus;
            if (_wasFocused != focused || _wasPaused != IsPaused)
            {
                DesktopActionInput.Reset();
                _wasFocused = focused;
                _wasPaused = IsPaused;
            }

            if (focused && DesktopActionInput.ShortcutPressed(QuitKey))
                Application.Quit();

            _diagnostics?.Tick(focused, ManualPause, PausedByFocus);
        }
    }
}
