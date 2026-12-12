# Desktop window sources

macOS Player defaults to `MacOsDesktopWindowSource`. It enumerates on-screen layer-zero windows through CoreGraphics, clips them to the primary display, and publishes geometry through the same `DesktopWindowSnapshot` contract used by gameplay. It deliberately does not read window titles, text, screenshots, or file contents.

`SimulatedDesktopRuntime` remains the Editor, diagnostic, and automatic-fallback source. Start a Player with `-windowstrike-simulated` or press `F8` while the game has focus to use it.

Current controls:

- Drag a simulated window by its title bar.
- Use `W−`, `W+`, `H−`, `H+` to resize it.
- Use `×` to close it.
- Use **Add window** to create another platform source.
- Press `P` to add a simulated platform quickly.

Green top edges have enough room for the default actor standing height. Orange top edges are too close to the top of the screen and must cause players/mobile enemies to fall through.

The macOS Player also configures Unity's native window as a same-Space, borderless, transparent floating overlay. Mouse input passes through by default; `F9` toggles pass-through while the game has focus. Combat keeps running while the left mouse button is held to drag or resize another application window. Releasing a moved or resized window returns keyboard control to the game. Otherwise losing application focus pauses combat and audio without changing player invincibility, hides every gameplay renderer/canvas/IMGUI panel, and leaves only a compact right-edge **CONTINUE GAME** control visible. `Esc` manually toggles that same pause state from any application and no Accessibility setup is needed for either path. Clicking the control, pressing `Esc` again, or pressing `Control+Option+R` globally restores the complete presentation and keyboard focus. The native adapter reads only the six physical action keys `W/A/S/D/J/K`, `Esc`, and that resume chord; it never records text or key history. Focused Unity key-down events back up `J/K` so quick taps are not lost. Death and result dialogs temporarily disable pass-through and make the game window interactive.

Native builds do not draw platform debug lines. Covered background-window top edges are removed front-to-back, so colliders and fixed enemies use only the largest visible segment of each real window top. CoreGraphics desktop points are explicitly mapped into Unity render pixels, including Retina scale, before colliders or fixed enemies are projected into world space.
