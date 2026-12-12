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
            held |= MacOsKeyboardControlModeRuntime.ShortcutHeld(key);
#endif
            return _edge.Sample(held, control?.wasPressedThisFrame == true);
        }
    }
}
