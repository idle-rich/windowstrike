using UnityEngine;
using UnityEngine.InputSystem;
using WindowStrike.Gameplay;

namespace WindowStrike.RuntimeDesktop
{
    // Foreground only. On macOS a borderless, click-through player can have
    // application focus without a Unity key event until its first mouse click.
    internal struct DesktopShortcut
    {
        private ActionPressState _edge;

        public bool Pressed(Key key)
        {
            if (!Application.isFocused)
            {
                _edge.RequireRelease();
                return false;
            }

            var control = Keyboard.current?[key];
            var held = control?.isPressed == true;
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            held |= ShortcutHeld(key);
#endif
            return _edge.Sample(held, control?.wasPressedThisFrame == true);
        }

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        private static bool ShortcutHeld(Key key) => key switch
        {
            Key.F8 => MacOsKeyboardControlModeRuntime.IsKeyDown(100),
            Key.F9 => MacOsKeyboardControlModeRuntime.IsKeyDown(101),
            Key.F10 => MacOsKeyboardControlModeRuntime.IsKeyDown(109),
            Key.P => MacOsKeyboardControlModeRuntime.IsKeyDown(35),
            Key.Enter => MacOsKeyboardControlModeRuntime.IsKeyDown(36),
            Key.NumpadEnter => MacOsKeyboardControlModeRuntime.IsKeyDown(76),
            Key.R => MacOsKeyboardControlModeRuntime.IsKeyDown(15),
            _ => false
        };
#endif
    }
}
