# Unity host setup

Run from the installed skill directory. A distribution zip includes its own
`host/`. A repository skill resolves the checkout automatically. For a raw
copy without either, pass `--from "$CHECKOUT"` using the same revision of
[WindowStrike](https://github.com/idle-rich/windowstrike). Prefer the bundled
zip to guessing a branch. Use `python3 -I scripts/scaffold.py --help` for flags.
Choose a fresh output directory outside the installed skill:

```sh
python3 -I scripts/scaffold.py "$NEW_PROJECT" --geometry query
```

Choose one projection. `query` exposes eligible primary-screen rectangles, including
overlap, for game-defined relationships and collision. Windows excludes
cross-screen windows; macOS clips to the primary display. `top` exposes the
largest visible top segment per native window with one-way edges. Set
`DesktopRuntimeProfile.StandingHeightPixels` in desktop units for the intended
clearance. `solid` adds full-rectangle colliders. For layouts needing filtering,
scaling or mixed rules, select `query` and implement the projection once in
the game. No implicit floor. Add `--jump-assist` only for buffered jumping
and `--cardinal-heading` only for retained four-way heading. Each supplies
tested math, not an automatic binding.

## Preserve the transparent overlay

Keep the generated windowed player, framebuffer alpha and native overlay.
The active on-screen MainCamera clears to a solid color with alpha zero.
Use depth-only or no clear for extra overlay cameras. Keep native mouse
pass-through enabled outside game controls. The simulator is a development
fallback. A camera check cannot detect an opaque UI panel or verify OS compositing.

## Connect the loop

1. Put deterministic rules in `Assets/WindowStrike/Core/Gameplay` and NUnit
   cases in `Assets/WindowStrike/Tests/EditMode`. Keep Unity types in adapters.
2. Create `Assets/Forge/Runtime/ForgeGame.cs` with a concrete `ForgeGame :
   MonoBehaviour`. The scene builder attaches it once. Bind in `Start`, after
   `DesktopPrototype` loads. Read `DesktopRuntime.Registry.Platforms` and
   `ChildhoodForge.DesktopRectMapper.ToWorldRect(desktop, camera, bounds)`.
   Recalculate on window revisions, removal and render/coordinate-space changes.
   Read only geometry and visibility. Leave other apps' contents and windows alone.
3. In `Update`, use `ChildhoodForge.OverlayKeyboardFocus.Instance`. Gate
   presentation and game simulation with `IsPaused`. Sample each bound key
   every active frame with `DesktopActionInput.Held(KeyCode)` or `Pressed(KeyCode)`.
   Buffer edges for physics ticks. Focused common bindings have native fallback.
   Document the actual bindings and reserve the host shortcuts shown in the
   generated README. The default pauses on focus loss. If simulation must
   continue during layout edits, set `PauseOnFocusLoss=false` and define a safe
   no-input state. Otherwise reconcile geometry before accepting the next action
   after resume. Never let a focus change silently discard a layout edit.
   The host owns pause and quit. Localize `ResumeLabel`, `RefocusLabel` and `ResumeFont`.
4. Launch the generated project's tests and build using its README. Rebuild
   the scene after entry or builder changes. The builder **replaces** the
   generated scene, so preserve manual edits before using it. Keep the scene
   name and the single persistent desktop host. The player build requires a
   connected entry point. Give each project its own product identity.

Use Unity 2021.3.19f1 and .NET 8 when available. Check installed editors, the
license and target module early. If a prerequisite is unavailable, finish safe
source and test work, report the exact missing step and leave reproducible
commands. Never report a build for an untested target as working.
