# Clean template contract

The clean project is a subset of WindowStrike, not the Contra baseline. It
contains the window-geometry runtime and the Core tests, and nothing that
carries original assets or Mirror networking.

## What the scaffold copies

| Copied | Why |
| --- | --- |
| `Assets/WindowStrike/Core/` | Pure C# geometry, filtering, platform and jump-assist rules |
| `Assets/WindowStrike/Runtime/Desktop/` | macOS CoreGraphics, Windows User32/DWM, overlay window, pause and focus adapters |
| `Assets/WindowStrike/Runtime/Simulation/SimulatedDesktopRuntime.cs` | Editor and `-windowstrike-simulated` window editor |
| `Assets/WindowStrike/Runtime/Simulation/SimulatedWindowColliderRuntime.cs` | Projects each window's top edge as a one-way collider |
| `Assets/WindowStrike/Runtime/Simulation/SimulatedWindowPlatformMarker.cs` | Identity marker for generated platform objects |
| `Assets/WindowStrike/Tests/EditMode/` | Existing pure-logic NUnit tests |
| `Tests/WindowStrike.Core.Tests/` | Runs Core tests without a Unity license |
| `templates/unity-clean/Editor/` | Scene builder and macOS/Windows build methods |
| `templates/unity-clean/Runtime/` | `DesktopRectMapper`, `OverlayKeyboardFocus` (key-window input + click-to-resume), `ForgeDiagnostics` (heartbeat), optional `DesktopActionInput` and full-window cover colliders |
| `templates/unity-clean/Core/` | `JumpAssistState` fallback when the checkout predates it, and `EnemyInstinctRules` (per-spawn temperament, coin-flip lanes, fire-while-moving) with its tests |

Not copied: `Assets/Data`, `Assets/Scenes`, `Assets/Mirror`,
`Assets/ThirdParty/ContraUnity`, the Contra simulation runtimes
(`DesktopEnemySpawnerRuntime`, `DesktopBossFlowRuntime`, round flow, ammo boxes,
fixed enemy deployment), the Contra-bound background input adapters and the
upstream build script.

The scaffold rewrites `WindowStrike.Runtime.asmdef` to reference only
`WindowStrike.Core`; the original file references `Mirror` for the Contra
simulation runtimes.

## Project layout

```text
<output>/
  Assets/
    WindowStrike/
      Core/                  # pure rules; add new rules here
      Runtime/Desktop/       # desktop adapters (shared)
      Runtime/Simulation/    # simulator + top-edge collider
      Tests/EditMode/        # add tests for new Core rules
    Forge/
      Assets/                # downloaded art/audio/fonts
      Runtime/               # the game's Unity glue
      Editor/                # ForgeSceneBuilder, ForgeBuild
      Scenes/DesktopPrototype.unity
  Packages/manifest.json
  ProjectSettings/ProjectVersion.txt
  Tests/WindowStrike.Core.Tests/
```

## Scene contract

The runtime bootstraps itself when a scene named **exactly** `DesktopPrototype`
loads. `DesktopRuntime.HandleSceneLoaded` checks `scene.name`, creates a
`DontDestroyOnLoad` host, adds `DesktopRuntime`, `SimulatedWindowColliderRuntime`
and, in simulation, `SimulatedDesktopRuntime`.

`ForgeSceneBuilder` creates the minimum scene:

- `Main Camera`, tagged `MainCamera`, orthographic, at `z = -10`.
- `Screen Bottom Floor`, a `BoxCollider2D` whose top edge sits at the camera's
  lower bound, on the `Ground` layer.
- The scene added to Build Settings.

Add the game root either in the scene or with
`[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]`.
The latter keeps the scene minimal and survives scene rebuilds.

Do not rename the scene. If a recipe needs a different scene name, patch
`DesktopRuntime.HandleSceneLoaded` in the same change.

## Runtime API

`DesktopRuntime` owns the active source and the registry:

```csharp
var desktop = FindObjectOfType<WindowStrike.RuntimeDesktop.DesktopRuntime>();
var space = desktop.CoordinateSpaceBounds;       // PixelRect, top-left origin
foreach (var platform in desktop.Registry.Platforms)
{
    PixelRect bounds = platform.Bounds;          // physical desktop pixels
    long id = platform.WindowId;
    // platform.StableSinceSeconds tells you how long the window has settled.
}
```

`PixelRect` uses top-left origin, right/bottom exclusive, Y growing downwards.
`DesktopCoordinateMapping` converts desktop pixels into Unity render pixels;
never mix the two spaces.

`Assets/Forge/Runtime/DesktopRectMapper.cs` is pre-copied in namespace
`ChildhoodForge` (add `using ChildhoodForge;`). It converts a `PixelRect` into a
world-space `Rect`:

```csharp
var rect = DesktopRectMapper.ToWorldRect(desktop, camera, platform.Bounds);
```

The file is the single source of truth; do not reimplement the projection in a
recipe.

## Top-edge vs full-rectangle recipes

`SimulatedWindowColliderRuntime` creates one one-way `EdgeCollider2D` per window
top edge. It is correct for `platformer` and `bubble-ricochet`.

`topdown-arena` and `vertical-shooter` need the whole window rectangle as a
solid obstacle. `Assets/Forge/Runtime/WindowRectangleColliderRuntime.cs` is
pre-copied; it disables the edge collider, creates a `BoxCollider2D` per window,
follows the rectangle and destroys cover when the window disappears.

`SimulatedWindowColliderRuntime` is added by the bootstrap after `DesktopRuntime`
is created. If your component runs in `Awake`, find it on the same host object;
if it is not there yet, disable it from `Start` or `LateUpdate` instead.

Add the rectangle component from a scene bootstrap:

```csharp
var desktop = FindObjectOfType<DesktopRuntime>();
desktop.gameObject.AddComponent<WindowRectangleColliderRuntime>();
```

The original top-edge colliders remain in the scene but disabled; the rectangle
component owns the cover for this recipe.

## Layers and physics

`ForgeSceneBuilder` ensures a `Ground` layer exists at the first free user layer
(index 8+). Top-edge colliders and the screen floor use it. A player ground check
can then use:

```csharp
private static readonly int GroundMask = LayerMask.GetMask("Ground");
```

The scaffold writes a `TimeManager.asset` with a fixed timestep of
`0.0166666667` (60 Hz), regardless of the source checkout's setting.
`JumpAssistState`'s 6-frame jump buffer and 5-frame coyote time assume that
rate; keep 60 Hz or rescale the constants.

`WindowPlatformRegistry` only accepts windows that are `Visible` and have a
valid rectangle. Minimized, hidden and cloaked windows disappear from the
registry; actors are never parented to windows, so a moving window invalidates
support instead of carrying the player.

## Input and pause

**The keyboard problem has exactly one correct fix: make the overlay a key
window.**

A shipped overlay is borderless and click-through. AppKit answers NO to
`canBecomeKeyWindow` for a borderless window, and a click-through window is never
activated by a click, so the app never holds a key window. macOS then delivers no
key events to the Unity view at all: without the key-window fix, `Input.GetKey`
returns false forever and the game looks frozen while it is in fact running at a
steady 60 fps. The editor and `-windowstrike-simulated` hide the bug, because
there the window does take focus.

`MacOsOverlayWindowRuntime` now swaps the window onto a
`canBecomeKeyWindow = YES` subclass and exposes `ClaimKeyboard()`. Add the
pre-copied `Assets/Forge/Runtime/OverlayKeyboardFocus.cs` to the game root:

```csharp
private OverlayKeyboardFocus _focus;

private void Start()
{
    // Claims the keyboard on launch: the player can drive the game at once.
    _focus = gameObject.AddComponent<OverlayKeyboardFocus>();
}

private void Update()
{
    _focus.Tick(UiWidth, UiHeight);            // click-to-resume strip
    if (_paused || _focus.PausedByFocus)
    {
        return;                                // stand down while another app owns keys
    }

    // plain Input.GetKey / Input.GetAxisRaw gameplay here
}

private void OnGUI()
{
    _focus.DrawResumeStrip(UiWidth, UiHeight);
}
```

That produces the behaviour players expect from any desktop game:

| Moment | Result |
| --- | --- |
| Launch | the overlay is the key window; `WASD`/`J` work immediately |
| another app, or a text field in it, takes the keyboard | the game pauses itself and shows a "click to resume" strip |
| `Cmd+Tab`, Dock click, or a click on that strip | the game resumes by itself |

The strip text in `OverlayKeyboardFocus` is Chinese. If the build ships CJK UI,
include an OFL CJK font (for example Noto Sans SC) and assign it to
`GUI.skin.font`; the built-in Arial is not guaranteed to carry the glyphs.
Otherwise replace the two strings with English.

Keep the Dock icon: `MacOsOverlayWindowRuntime.KeepDockIcon` defaults to true so
`Cmd+Tab` and a Dock click are valid ways back. A hidden (accessory) app leaves
the strip as the only exit from the paused state.

**Do not reach for Accessibility (TCC) as the fix.** An ad-hoc signed build
changes its CDHash on every rebuild, so macOS treats each build as a different
app and the grant silently dies; asking the player to re-authorise never
converges. `CGEventSourceKeyState` can answer without a TCC grant once the app is
regular and the window keyable (WindowStrike measures `os=2 unity=0` with no
grant), but whether the OS answers for a non-focused process is version
dependent: verify it on the target machine instead of assuming it. If it does
not answer, keep the game focus-bound and pause on focus loss; do not fall back
to TCC for a distributed build.

`DesktopActionInput` is the focus-independent wrapper for that path: it combines
`Input.GetKey` and the OS query, so the game keeps reading its own keys while
another app is focused. Use it for the tank/arena recipe; a platformer can stay
focus-bound and pause on `PausedByFocus`. It gives up knowing whether the player
is typing elsewhere, so only use it when the README states that the game swallows
typing globally.

The scaffold strips `MacOsBackgroundGameplayInputRuntime` and its Windows
counterpart: they bind `Contra.Player` through reflection. Bind your own player
component instead.

### The game needs its own quit shortcut

The overlay is borderless, so there is **no close button and no window chrome**
at all. Without an explicit quit key the player can only force-quit, and it will
read as a crash. Ship one, and say so in the on-screen hint:

```csharp
if (ForgeInput.QuitPressed)      // F10, plus Cmd+Q while the game has focus
{
    if (_overlay != null && _overlay.IsReady)
    {
        _overlay.SetPointerRegionInteractive(false);   // drop the mouse takeover
    }

    Application.Quit();
}
```

`F10` is the recommended single key: macOS leaves it unbound, and it is not a
modifier combination that another app wants. Do not register `Cmd+Q` as a global
hotkey - that steals the system shortcut from every other application. Handling
`Cmd+Q` only while the game holds focus is enough.

### Reading keys without focus: what actually works

There are three mechanisms. WindowStrike's own build uses the second one; the
tank/arena recipe uses both of the first two:

| Mechanism | Permission | Works without focus | Verdict |
| --- | --- | --- | --- |
| Window becomes key window (`OverlayKeyboardFocus`) | none | no, by design | required baseline |
| `CGEventSourceKeyState` polling (`DesktopActionInput`) | none | yes, once the app is a regular app | optional focus-independent path; use for tank/arena; verify on target |
| Accessibility / Input Monitoring grant | TCC | yes | unusable for ad-hoc builds |

`CGEventSourceKeyState` is exactly what WindowStrike does:
`MacOsBackgroundGameplayInputRuntime` polls `A/S/D/W/J/K` every frame and pushes
them into the player component through reflection. Measured on macOS 26.6.2 with
**no** TCC grant: `os=2 unity=0` while keys were held, i.e. the OS answered and
Unity's own stack did not. So the permission-free path is real - but only after
two other things are fixed:

1. an **ad-hoc signed** app cannot keep a TCC grant (the CDHash changes on every
   rebuild), so never design around Accessibility;
2. a borderless, click-through window is never the key window, and while the app
   sits on `NSApplicationActivationPolicyAccessory` a naive `held=0` is what you
   get - which is easy to misread as "the OS refuses to answer".

For a focus-independent recipe, ship all three together: regular activation
policy (Dock icon), keyable window, and the `CGEventSourceKeyState` query. A
focus-bound recipe can ship the key window alone and pause when `PausedByFocus`
is true. Do not skip the keyable window in either case. Report `os=` and
`unity=` separately in the heartbeat; the pair tells you instantly which one is
answering, instead of guessing from "nothing responds".

Because the OS query keeps answering while another app is frontmost, decide
explicitly what should happen on focus loss:

```csharp
// Global keyboard: the game keeps running when the player switches away, and
// losing focus must therefore NOT pause it.
private bool PausedNow => _paused || editableTextHasFocus;

// Focus-bound fallback (OS query unavailable): losing focus pauses the game and
// a resume strip brings it back.
private bool PausedNow => _paused || (!HasKeyboardFocus && !NativeQueryLooksBroken);
```

Prefer the first when the query works: it is what makes an overlay game feel
like it belongs on the desktop. Add `Esc` pause as the escape hatch, because a
global keyboard also eats `WASD` while the player types elsewhere, and say so in
the README.

### Write a heartbeat before you need one

"Do nothing responds" cannot be debugged from a `Player.log` that ends at
startup. Add the pre-copied `Assets/Forge/Runtime/ForgeDiagnostics.cs`:

```csharp
ForgeDiagnostics.Start();                       // once, at bootstrap

// every frame
ForgeDiagnostics.Tick();
ForgeDiagnostics.Report(
    $"move={move} fire={fire} held={held} os={heldNative} unity={heldUnity} "
    + $"focus={(HasKeyboardFocus ? 1 : 0)} paused={paused} run={runState}");
```

It writes a line every five seconds to `Application.persistentDataPath/forge-diag.log`
from a background thread, so the four failure modes separate cleanly:

| What the log shows | Cause |
| --- | --- |
| `delta=300/5s ok`, `held=0`, keys are physically down | the OS and Unity both refuse to report keys |
| `delta=300/5s ok`, `held>0`, nothing moves | game logic or run state, not input |
| `focus=0` | another app owns the keyboard; the game paused itself |
| `MAIN THREAD STALLED` | the main thread hung |
| heartbeat stops too | macOS suspended the app |

Turn it on by default for macOS standalone builds. `open --args <flag>` does not
reach a Unity build, so a flag-gated diagnostic is usually missing exactly when
it is needed; gate it off with `-forgeNoDiag` instead, and launch the inner
executable directly (`.../Contents/MacOS/<productName>`) when a flag must arrive.

### Who owns Esc

`MacOsKeyboardControlModeRuntime` registers **Esc as a global macOS hotkey** and
pauses by hiding the presentation and setting `Time.timeScale = 0`. If the game
also toggles pause on `Esc`, the two states disagree, and while the framework
pause is active the overlay is hidden and every key looks dead. Pick one owner.

- **The game owns Esc (default for these recipes).** Destroy the helper from the
  game bootstrap so the hotkey is released and `Esc` keeps working for the rest
  of the desktop:

  ```csharp
  var helper = FindObjectOfType<
      WindowStrike.RuntimeDesktop.MacOsKeyboardControlModeRuntime>();
  if (helper != null)
  {
      Destroy(helper);   // OnDestroy unregisters the global hotkey
  }
  ```

- **The framework owns Esc.** Do not read `Escape` yourself, draw a visible
  `CONTINUE GAME` target, and document `Ctrl+Option+R`. Accept that the global
  hotkey swallows `Esc` from every other app for the session.

Only keep the helper when you actually want its focus-aware auto-pause; it needs
macOS Accessibility permission, which a fresh build usually has not been granted,
so it silently does nothing but keep the Esc hotkey.

## Build methods

`templates/unity-clean/Editor/ForgeSceneBuilder.cs` and `ForgeBuild.cs` are
copied to `Assets/Forge/Editor/`. Batch commands:

```bash
UNITY=/Applications/Unity/Hub/Editor/2021.3.19f1/Unity.app/Contents/MacOS/Unity

"$UNITY" -batchmode -quit -projectPath <output> \
  -executeMethod ChildhoodForge.EditorTools.ForgeSceneBuilder.Rebuild -logFile -

"$UNITY" -batchmode -quit -projectPath <output> \
  -buildTarget StandaloneOSX \
  -forgeName "Tank Arena" -forgeCompany "Forge" \
  -executeMethod ChildhoodForge.EditorTools.ForgeBuild.BuildMac -logFile -

"$UNITY" -batchmode -quit -projectPath <output> \
  -buildTarget StandaloneWindows64 \
  -executeMethod ChildhoodForge.EditorTools.ForgeBuild.BuildWindows -logFile -
```

Outputs are `Builds/macOS/ForgeGame.app` and `Builds/Windows/ForgeGame.exe`.
The build method changes the active target when needed; Windows builds require
the Unity Windows Build Support module. `-forgeName` and `-forgeCompany` set
`PlayerSettings.productName` and `companyName`, so the shipped build uses the
neutral title; set the same values in Player Settings for editor builds.

## What stays out

- `Assets/Data`, `Assets/Scenes`, `Assets/Mirror`: Contra baseline and
  networking; not cleared for a new project.
- `WindowStrikeBuild.cs`: depends on upstream scenes, Addressables and the
  Contra prefabs.
- Addressables, Cinemachine, DOTween, Odin, URP: the clean runtime does not need
  them. Add a package only when the recipe uses it, and record its license.
