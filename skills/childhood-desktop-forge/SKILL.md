---
name: childhood-desktop-forge
description: Turn a childhood game reference (坦克大战, 超级玛丽, 赤色要塞, 泡泡龙, 雷电) into a playable single-player desktop-interactive Unity mini-game. Use when the user wants a classic game remade for the desktop, a mini-game built on WindowStrike's window geometry, or license-cleared assets for one.
---

# Childhood Desktop Forge

Build a 5–10 minute single-player vertical slice in which the level is the user's
real desktop: window top edges are platforms, or full window rectangles are
cover, depending on the recipe. The reference game supplies genre and feel only.
The build ships with a neutral name, original or license-cleared assets, and no
original characters, art, music, or levels.

Paths in this skill are relative to the skill's base directory, which the
harness prints when the skill loads.

## Inputs

| Input | Default | Meaning |
| --- | --- | --- |
| reference | required | The game the user names, e.g. 坦克大战 |
| recipe | inferred | `platformer`, `topdown-arena`, `vertical-shooter`, `bubble-ricochet` |
| output | `./forge/<slug>` | New project directory |
| assets | none | Optional directory of user-supplied assets; passes the same gate |
| platform | macOS | Primary build target; Windows is optional |
| name | neutral | Shipped title, e.g. `Tank Arena`, `Sky Hopper` |

Ask only when the answer changes the core loop. Otherwise infer it, record the
assumption in `GAME-BRIEF.md`, and continue. Write the brief, README and in-game
text in the user's language; keep code identifiers, manifest fields and SPDX
identifiers in English.

## Recipe map

| Reference | Recipe | Desktop mechanic |
| --- | --- | --- |
| 超级玛丽, Sonic-like | `platformer` | Window top edges are one-way platforms; climb and collect |
| 坦克大战, Battle City | `topdown-arena` | Full window rectangles are cover; waves attack a base |
| 赤色要塞, Jackal | `topdown-arena` (run-and-gun variant) | Windows block movement and bullets; rescue and extract |
| 雷电, 1942, Tyrian | `vertical-shooter` | Windows block bullets; move them to open lanes |
| 泡泡龙, Puzzle Bobble | `bubble-ricochet` | Window edges reflect projectiles; match-3 |

Read the recipe file before implementing. When the reference is close to a
recipe, reuse it; do not invent a second recipe.

## Workflow

### 1. Classify and write the brief

Create `GAME-BRIEF.md` with: recipe, neutral title, core loop, desktop mechanic,
controls, win/lose, 5–10 minute scope, and the reference in a clearly marked
**reference only** field. The shipped UI, README, build name and store text use
the neutral title.

**Done when** the brief names one recipe and every shipped field is free of
original IP names, characters, marks and music.

### 2. Run the license gate

Read `references/asset-licensing.md`. Search the catalog (Kenney, OpenGameArt,
itch.io, and GPL-3.0 projects) for a pack that fits the recipe. Pick assets from
the allowlisted sources; record source, author, URL, license and modification
for every file. If the pack has no manifest, generate a skeleton with
`--manifest-template`, fill every `source` and `license`, then run the gate:

```bash
python3 -I <skill-dir>/scripts/audit_assets.py \
  --assets <asset-dir> \
  --manifest <asset-dir>/asset-manifest.json \
  --out .
```

**Done when** the audit exits 0, `ASSET-LICENSES.md` and `provenance.json` exist,
and no file is unknown. If no compliant asset set exists, stop and report the
gap; a placeholder is not a license.

### 3. Scaffold the clean project

```bash
<skill-dir>/scripts/scaffold.sh <output> [--from <windowstrike-root>]
```

Pass `--from` when the skill is installed outside the WindowStrike checkout;
the script otherwise derives the repository root from its own location.

The scaffold copies only `Assets/WindowStrike/Core`, the desktop runtime, the
simulator, the Core tests, and the scene/build helpers. It never copies
`Assets/Data`, `Assets/Mirror`, `Assets/Scenes`, or
`Assets/ThirdParty/ContraUnity`. Read `references/template.md` for the scene
contract and runtime API.

**Done when** the project opens in Unity `2021.3.19f1`, the `DesktopPrototype`
scene exists, and `dotnet test` passes.

### 4. Implement one vertical slice

Follow the recipe. Put pure rules in `Assets/WindowStrike/Core/Gameplay/` with
EditMode tests; put Unity glue in `Assets/Forge/Runtime/`. Use the shared
`DesktopRuntime.Registry` for geometry and the pre-copied `DesktopRectMapper`
(which wraps `DesktopCoordinateMapping`) for pixel-to-world conversion. One
scene, one loop, restart from the same state.

**Done when** the loop runs from start to win/lose and back to restart without
leaving the scene, and a new player can learn the controls from the on-screen
prompt.

### 5. Verify

Read `references/verification.md`. Record each result in `VERIFICATION.md`.

**Done when** Core tests pass, Unity compiles and builds, a GUI smoke run
completes in `-windowstrike-simulated` mode, the asset audit is clean, and the
privacy check confirms geometry-only capture.

### 6. Deliver

Write `README.md` with controls, build/run steps, known limitations, license
summary, and the asset manifest. Include `LICENSE` (GPL-3.0), `NOTICE`,
`ASSET-LICENSES.md`, `provenance.json`, and the upstream license texts under
`LICENSES/`.

**Done when** a fresh clone can build and run from the README alone.

## Guardrails

- **Single-player.** No versus, co-op, networking, matchmaking, leaderboards or
  accounts. A local score is the maximum.
- **Neutral IP.** The reference is a design input, not a shipping asset. Do not
  use original names, logos, characters, sprites, music, sound effects, levels
  or UI. Only a documented written grant covering the exact assets and
  distribution scope can override this; record it as `LicenseRef-*`.
- **License gate.** The allowlist lives in `references/asset-licensing.md`.
  Unknown, no-license, ripped, NC/ND and GPL-2.0-only assets stop the build. A
  documented written grant can be recorded as `LicenseRef-*` and audited with
  `--allow-license-ref`; it must name the exact assets and redistribution scope.
- **Private mode.** User-supplied assets that fail the gate may be used only in a
  local, unpublished build; mark them in `PRIVATE_ASSETS.md`, keep them out of
  git, and do not distribute. The public build still needs cleared assets.
- **Privacy.** Read window geometry and visibility only. Do not read titles,
  text, screenshots, filenames or application contents, and do not move or
  control other windows.
- **Scope.** One scene, one recipe, one 5–10 minute loop. Cut extra modes,
  progression, shops and cutscenes.

## Pointers

- `references/asset-licensing.md` — allowlist, source catalog, manifest format,
  GPL compatibility, private mode.
- `references/template.md` — clean subset, scene contract, runtime API, build
  methods.
- `references/verification.md` — test, build, smoke, provenance and privacy
  checks.
- `references/recipes/` — one file per recipe.
- `scripts/audit_assets.py` — license gate and provenance generator.
- `scripts/scaffold.sh` — clean project scaffold.
- `templates/unity-clean/` — scene builder, build methods, rect mapper and
  full-window cover colliders.
- `evals/` — acceptance prompts and pass criteria.
