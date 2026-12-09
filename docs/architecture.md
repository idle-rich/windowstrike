# Architecture Overview

WindowStrike is a Unity 2D action prototype that uses real desktop windows as
level geometry. The game reads only window geometry and focus metadata; it never
controls or modifies other applications.

## Data flow

```mermaid
flowchart LR
    OS["CoreGraphics / Win32 + DWM"] --> Source["IDesktopWindowSource"]
    Source --> Registry["WindowPlatformRegistry"]
    Registry --> Colliders["Top-edge colliders / support"]
    Colliders --> Actors["Player + enemies"]
    Registry --> Deploy["Fixed enemy deployment"]
    Flow["Round / Boss flow"] --> Actors
    Flow --> Deploy
    Input["Action input + pause"] --> Actors
    Input --> Flow
```

## Layers

| Layer | Location | Responsibility |
| --- | --- | --- |
| Core | `Assets/WindowStrike/Core` | Pure C#: snapshots, coordinate mapping, filtering, platform rules, placement, game modes. No UnityEngine/Win32. |
| Runtime | `Assets/WindowStrike/Runtime` | Unity behaviours and platform adapters: macOS CoreGraphics, Windows User32/DWM, overlay window, input, pause, round/enemy/Boss flow. |
| Tests | `Assets/WindowStrike/Tests/EditMode` | Pure-logic NUnit tests. |
| Editor | `Assets/WindowStrike/Editor` | Build scripts and prototype scene generation. |
| Upstream/reference | `Assets/Data`, `Assets/Scenes`, `Assets/Mirror` | Internal-reference baseline; not cleared for public release. |

## Desktop boundary

1. The platform adapter captures window snapshots at a low frequency.
2. `WindowPlatformRegistry` reconciles snapshots into platforms.
3. Each platform exposes only its top edge as a one-way support.
4. Actors keep screen-space coordinates; moving a window does not carry them.
5. Fixed enemies detach from their source window after deployment.

See [docs/architecture/windowstrike.md](architecture/windowstrike.md) for the
detailed internal design and [PRIVACY.md](../PRIVACY.md) for the read boundary.

## Build and release

- [`build-desktop.yml`](../.github/workflows/build-desktop.yml) coordinates
  tests, independent macOS/Windows builds, optional signing and release.
- [`build-platform.yml`](../.github/workflows/build-platform.yml) contains the
  reusable Unity build steps.
- Tags matching `v*` create a private release.

## Known architecture debt

- The runtime still references Mirror and binds to `Contra.Player` through
  reflection.
- macOS and Windows control/input runtimes duplicate significant code.
- Gameplay timings and limits are hardcoded.
- The documented `GameSessionState` is not yet an explicit type.
- Windows 11 real-machine validation is incomplete.

These are tracked in
[docs/plans/open-source-readiness.md](plans/open-source-readiness.md).
