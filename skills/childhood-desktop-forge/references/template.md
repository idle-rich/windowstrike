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
| `templates/unity-clean/Runtime/` | `DesktopRectMapper` and full-window cover colliders |
| `templates/unity-clean/Core/` | `JumpAssistState` fallback when the checkout predates it |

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

The clean template uses the legacy Input Manager (`Input.GetAxisRaw`,
`Input.GetKeyDown`). New Input System is not copied.

The clean scaffold removes `MacOsBackgroundGameplayInputRuntime` and its Windows
counterpart, and strips their `AddComponent` lines from `DesktopRuntime`. They
bind to `Contra.Player` via reflection and are not part of a clean project. Use
focused-window input for the slice.

The overlay is click-through by design, so clicking the desktop does not focus
the player window. Use `Cmd+Tab` (macOS) or `Alt+Tab` (Windows) to focus the game
for focused-window input, or copy WindowStrike's native key-polling pattern and
bind it to the recipe's own player component for seamless play while another
app is focused.

`Esc` pause, focus-aware auto-pause and mouse pass-through come from the copied
`MacOsKeyboardControlModeRuntime` / `WindowsKeyboardControlModeRuntime` and the
overlay runtimes. Keep them: they are generic and they preserve the privacy
boundary.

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
