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

Before writing the loop, read `references/play-contract.md` and fill in its five
lines: what the player is protecting, what the enemy wants, what hurts the
player incidentally, how each actor may move, and what ends the run. A remake
that compiles but gets those lines wrong is still the wrong game: enemies that
chase the player instead of the base, or tanks that drive diagonally, both read
as "这不是坦克大战" within one minute of play.

**Done when** the brief names one recipe, answers all five contract lines, and
every shipped field is free of original IP names, characters, marks and music.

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

Follow the recipe. Implement the play contract first - movement freedom and
enemy targeting - then waves, HUD and polish. Those two lines decide whether the
result is the requested game, and they are the cheapest to get right at the
start and the most expensive to notice at the end.

Then make it alive. Read `references/aliveness.md` before writing enemy AI and
treat it as part of the slice, not as polish:

- **Roll a temperament per spawn** (aggression, patience, wander) and keep the
  decisions in pure, testable rules. Identical enemies make a wave read as a
  queue.
- **Randomise only where the rules are indifferent.** Which of two equal lanes,
  a one-cell detour, a pause before committing, volley length, aim spread inside
  the lane. Never the target, the movement axes, or whether a shell can hurt the
  objective. An enemy may be unpredictable; it may never be wrong.
- **Fire while moving.** A rusher shoots down the lane it is driving whenever
  that lane is clear. Gating the trigger behind perfect alignment with the
  objective produces an enemy that walks the whole map shooting nothing.
- **Pace the threats.** Volleys with a long reload beat a metronome; staggered
  spawns beat a clump; per-wave lanes beat one solved route.

Put pure rules in `Assets/WindowStrike/Core/Gameplay/` with
EditMode tests; put Unity glue in `Assets/Forge/Runtime/`. Use the shared
`DesktopRuntime.Registry` for geometry and the pre-copied `DesktopRectMapper`
(which wraps `DesktopCoordinateMapping`) for pixel-to-world conversion. One
scene, one loop, restart from the same state.

Wire the key-window baseline through `OverlayKeyboardFocus`. A shipped overlay is
borderless and click-through, so AppKit will not make it the key window by
itself; `Input.GetKey` alone returns false forever and the game looks frozen in
the real desktop build while still passing in the editor and under
`-windowstrike-simulated`.

- `OverlayKeyboardFocus` — makes the window keyable, claims the keyboard, and
  handles losing it. Baseline for every build.
- `DesktopActionInput` — optional focus-independent wrapper that combines
  `Input.GetKey` with a `CGEventSourceKeyState` query, which needs no permission.
  Add it when the game should keep reading keys while another app is frontmost;
  the tank/arena recipe does. A focus-bound recipe can use plain `Input.GetKey`
  and pause on `PausedByFocus`.

Read `references/template.md` § *Input and pause* before wiring controls,
including who owns `Esc` and what happens on focus loss, and do not fix this with
an Accessibility (TCC) grant: an ad-hoc signed build loses it on every rebuild.

Ship an explicit quit shortcut and a heartbeat as part of the slice. The overlay
is borderless, so there is no close button - without a quit key the only way out
is force-quit, which reads as a crash. Add `ForgeDiagnostics` (pre-copied) with a
state line that includes the focus flag and both key sources; it is the only way
to tell "input broken" from "main thread hung" from "macOS suspended the app".

**Done when** the loop runs from start to win/lose and back to restart without
leaving the scene, a new player can learn the controls from the on-screen
prompt, the real desktop build responds to keys with no system permission
granted, and the quit key exits cleanly. The slice is also alive: two enemies of
the same type do not share an exact stat block, every moving enemy can fire
while its velocity is non-zero, and a wave's first ten seconds show more than one
lane and more than one shot.

### 5. Verify

Read `references/verification.md`. Record each result in `VERIFICATION.md`.

**Done when** Core tests pass, Unity compiles and builds, a GUI smoke run
completes in `-windowstrike-simulated` mode, the real desktop build takes the
keyboard on launch and stands down when another app does, the asset audit is
clean, and the privacy check confirms geometry-only capture.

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
- **Genre fidelity.** The contract in `references/play-contract.md` is a
  requirement, not a suggestion. Enemy target lists hold only what the genre
  puts there; actors move only as freely as the genre allows (a classic tank is
  four axes, never a diagonal); the objective stays under real threat. When the
  balance is off, tune numbers - fire interval, range, speed, HP, wave pacing -
  and never rewrite the rules. A faithful-but-hard build is a bug report; an
  unfaithful-but-balanced build is the wrong game.
- **One input group.** In a treaded-tank recipe the direction keys both drive
  and aim: the muzzle is a derived value, never a second input. No mouse aim, no
  turret that rotates while the hull stands still, and no auto-play bot with its
  own aiming routine (a bot that out-aims the player proves nothing about the
  shipped controls). To shoot a lane the actor has to drive into it; that
  coupling is the genre. `TankMuzzleRules` in the template is the tested
  derivation - see `references/play-contract.md` distortion 4.
- **Aliveness.** A faithful build can still be boring: one path solver and one
  stat block turn a wave into a queue. Roll per-spawn variety, randomise only
  where the rules are indifferent, and let moving enemies fire while they move.
  See `references/aliveness.md`. Fidelity and fun are both requirements; a
  correct-but-lifeless slice has failed the same way an unfaithful one has.
- **Private mode.** User-supplied assets that fail the gate may be used only in a
  local, unpublished build; mark them in `PRIVATE_ASSETS.md`, keep them out of
  git, and do not distribute. The public build still needs cleared assets.
- **Quit path.** Every build needs its own quit shortcut (`F10` recommended) that
  drops the pointer takeover and calls `Application.Quit()`. A borderless overlay
  has no close button, and "force quit to leave" is indistinguishable from a
  crash. Never register `Cmd+Q` as a global hotkey.
- **Input: key window plus OS query, never TCC.** The overlay is borderless and
  click-through, so it never becomes the key window by itself. Ship a regular
  activation policy (Dock icon) and a keyable window (`OverlayKeyboardFocus`) for
  every build. For a focus-independent recipe (tank/arena), add the OS key query
  (`DesktopActionInput`) and keep the game running while another app is focused;
  a focus-bound recipe can use plain `Input.GetKey` and pause on
  `PausedByFocus`. Do not ask for Accessibility, because an ad-hoc signed build
  loses the grant on every rebuild. Read only the recipe's own keys and never
  forward anything anywhere else.
- **Privacy.** Read window geometry and visibility only. Do not read titles,
  text, screenshots, filenames or application contents, and do not move or
  control other windows.
- **Scope.** One scene, one recipe, one 5–10 minute loop. Cut extra modes,
  progression, shops and cutscenes.

## Pointers

- `references/asset-licensing.md` — allowlist, source catalog, manifest format,
  GPL compatibility, private mode.
- `references/play-contract.md` — the five gameplay lines to write before code,
  the four distortions that shipped (enemy chases player, diagonal movement,
  harmless-to-the-objective enemies, a second aiming input), and the
  tune-numbers-not-semantics rule.
- `references/aliveness.md` — why a correct AI is still boring, the randomness
  budget, acting while moving, rhythm and telegraphs, and how to prove aliveness
  from a log when nobody can press keys.
- `references/template.md` — clean subset, scene contract, runtime API, build
  methods.
- `references/verification.md` — test, build, smoke, provenance and privacy
  checks.
- `references/recipes/` — one file per recipe.
- `scripts/audit_assets.py` — license gate and provenance generator.
- `scripts/scaffold.sh` — clean project scaffold.
- `templates/unity-clean/` — scene builder, build methods, rect mapper,
  `OverlayKeyboardFocus` (key-window input + click-to-resume), full-window
  cover colliders, `EnemyInstinctRules` (per-spawn temperament, coin-flip
  lanes, fire-while-moving), and `TankMuzzleRules` (muzzle derived from the
  drive input; lane-width firing test), both with their tests.
- `evals/` — acceptance prompts and pass criteria.
