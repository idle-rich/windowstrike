# Verification

Run every check and record the command, result and date in `VERIFICATION.md`.
A skipped check is a known limitation, not a pass.

## 1. Core tests without Unity

```bash
dotnet test Tests/WindowStrike.Core.Tests/WindowStrike.Core.Tests.csproj \
  --configuration Release --nologo
```

If `dotnet` is not on `PATH`, use the SDK's absolute path (for example
`~/.dotnet/dotnet`) or add it to `PATH`.

All tests must pass. New pure rules belong in `Assets/WindowStrike/Core/Gameplay/`
with EditMode tests; the .NET project compiles both source trees directly.

## 2. Unity compile and EditMode tests

Rebuild the scene, which also forces a script compile:

```bash
UNITY=/Applications/Unity/Hub/Editor/2021.3.19f1/Unity.app/Contents/MacOS/Unity
"$UNITY" -batchmode -quit -projectPath <output> \
  -executeMethod ChildhoodForge.EditorTools.ForgeSceneBuilder.Rebuild \
  -logFile -
```

Then run EditMode tests:

```bash
"$UNITY" -batchmode -projectPath <output> \
  -runTests -testPlatform EditMode \
  -testResults <output>/TestResults/EditMode.xml \
  -logFile -
```

Do not add `-quit` to the test command: `-quit` can exit before the test run
writes results. Unity exits by itself when the run finishes. `-executeMethod`
returns a non-zero exit code on compile errors or an exception; check the XML
for failures because Unity can exit 0 while reporting failed tests.

## 3. Player build

```bash
"$UNITY" -batchmode -quit -projectPath <output> \
  -buildTarget StandaloneOSX \
  -forgeName "Tank Arena" -forgeCompany "Forge" \
  -executeMethod ChildhoodForge.EditorTools.ForgeBuild.BuildMac -logFile -
```

Windows, when the module is installed:

```bash
"$UNITY" -batchmode -quit -projectPath <output> \
  -buildTarget StandaloneWindows64 \
  -executeMethod ChildhoodForge.EditorTools.ForgeBuild.BuildWindows -logFile -
```

A build is done when the app/binary exists and the log contains no compile
errors. A development build is acceptable for the slice; a release build needs
the macOS signing decision recorded.

**Re-sign after every incremental build.** Unity only swaps the script assembly
inside an existing bundle, which leaves the bundle's signature stale; macOS then
kills the process at launch with `CODESIGNING / Taskgated Invalid Signature`. The
symptom is "double-click, nothing happens, no log" - it looks like a build bug
and is not one:

```bash
codesign --force --deep --sign - <output>/Builds/macOS/ForgeGame.app
codesign -v <output>/Builds/macOS/ForgeGame.app && echo SIGNED_OK
```

A full (non-incremental) build signs itself, so this only bites the second run
onwards.

## 4. GUI smoke run

The desktop runtime needs a logged-in GUI session. In CI, use a self-hosted
runner with an active console session; `-batchmode -nographics` cannot exercise
overlay, input or window geometry.

Launch in simulation so the run does not depend on a clean desktop:

```bash
"<output>/Builds/macOS/ForgeGame.app/Contents/MacOS/<productName>" \
  -windowstrike-simulated -screen-width 1280 -screen-height 720 \
  -logFile <output>/smoke.log
```

The inner binary is named after `PlayerSettings.productName` (for example
`Tank Arena`), not `ForgeGame`; the `.app` keeps the `ForgeGame.app` folder name.

Confirm:

- The window opens and the game loop is visible.
- `P` adds a simulated window; `F8` switches to the real desktop source.
- The recipe's start → win/lose → restart path completes.
- No unhandled exception or repeated warning in `smoke.log`.
- Closing and reopening the build still starts cleanly.

If no GUI session is available, record that limitation and do not claim a smoke
pass.

A simulated-mode pass says nothing about keyboard input: in simulation the window
holds focus, in the shipped overlay it does not. Run section 5 before claiming the
game is playable.

## 5. Desktop input check

This is the check that catches "the game does nothing when I press keys". Run the
real desktop build, not the simulator, and do it with **no Accessibility grant**:

```bash
open "<output>/Builds/macOS/ForgeGame.app"
tail -f ~/Library/Logs/<company>/<productName>/Player.log
```

Confirm, in this order:

1. The log shows the overlay can become the key window, e.g.
   `WindowStrike overlay can now become the macOS key window`. If it does not,
   the shared runtime is stale: the borderless window cannot take focus and no
   key will ever arrive.
2. `WASD` moves the character immediately after launch, with no `Cmd+Tab` and no
   permission prompt. Before you press anything, the process must already be the
   active app.
3. **Focus-bound recipe** (platformer, vertical shooter): switching to another
   app pauses the game by itself and shows the resume strip; the rest of the
   overlay stays click-through, so the other app keeps working.
4. **Focus-independent recipe** (tank/arena): switching away does **not** pause.
   The heartbeat shows `focus=0` while `os=`/`held=` still answer, and the README
   states that the game keeps reading its own keys while another app is focused.
5. Coming back — `Cmd+Tab`, a Dock click, or a click on the strip — resumes or
   refocuses the game without restarting it.
6. `Esc` behaves the way the README says (one owner only — either the game pause
   or the framework's `CONTINUE GAME`, never both fighting).
7. `F10` quits the game cleanly (process gone, no crash dialog), and the log shows
   the quit line. A borderless overlay has no close button, so this is the player's
   only normal exit.
8. No `EntryPointNotFoundException` and no per-frame exception spam.

If the build writes `forge-diag.log`, read the last lines before touching anything
else - the `focus=`, `os=`, `unity=` and `held=` fields plus `delta=` separate the
four ways this can fail:

| Log | Meaning |
| --- | --- |
| `delta=300/5s ok`, `held=0`, keys physically down | neither the OS nor Unity reports keys |
| `delta=300/5s ok`, `held>0`, nothing moves | game logic or run state, not input |
| `focus=0` | another app owns the keyboard; a focus-bound game paused itself, a focus-independent game kept reading its own keys |
| `MAIN THREAD STALLED` / heartbeat stops | main thread hung / app suspended |

If a build only responds after `Cmd+Tab`, or needs the player to enable
Accessibility / Input Monitoring, it failed this check. An ad-hoc signed app
loses a TCC grant on every rebuild, so that path cannot be shipped.

Automation cannot press keys: synthesized key events need Accessibility
permission, which a sandboxed agent does not have (`osascript ... key code` fails
with `-10004`). Steps 2 and 5 therefore need human confirmation, but 1, 3, 4 and
7 can be verified from the log alone: focus the app, activate another app with
`osascript -e 'tell application "Finder" to activate'`, and watch the state line
flip between `focus=1` and `focus=0`.

## 5b. Play contract check

A build can pass every input, build and asset check and still be the wrong game.
This is the cheap experiment that catches it, and it needs no human input at all.

Run the simulator with the bot **off** and press nothing:

```bash
"<output>/Builds/macOS/ForgeGame.app/Contents/MacOS/<productName>" \
  -windowstrike-simulated -screen-width 1280 -screen-height 720 \
  -forgeShotQuit -forgeShotDelay 20 -forgeShotCount 1 -logFile <output>/idle.log
```

Read the log for the recipe's tell. For a base-defense recipe:

| Log | Meaning |
| --- | --- |
| `enemy reached core`, `core damage -> hp=4` | enemies drive at the objective — contract holds |
| `run over won=False ... hearts=5 core=0` | the objective lost while the player was untouched: nobody is chasing the player — contract holds |
| `run over ... hearts=0 core=5` with no input | enemies are targeting the player — contract broken, the base is scenery |
| `run over won=True` with no input | the objective is not under real threat — contract broken, enemy shells are harmless |
| Nothing reaches the core for a whole wave | enemies are stuck: lanes or enemy-versus-enemy collisions |

Add the live enemies to the heartbeat line with their temperament and velocity,
plus the shot counters (`foes=3x(1.2,-3.4,bold)v(0.0,2.2) ... shots=14moving=11`),
and a wave that stops progressing becomes diagnosable at a glance:

| Heartbeat | Meaning |
| --- | --- |
| `v(0,0)` and the counters frozen | the enemy has no lane at all — the decision logic gave up |
| `v(0,2.2)` but the position never changes | something physical is in the way: cover, the player, or another tank |
| `v` flips between axes every tick | the decision is recomputed too often and the tank jitters in place |

Then run once with the bot on (`-forgeBot`) as the other half of the pair: if the
idle run loses and the bot run wins, the loop is both losable and winnable. If
the bot wins with `core=5` every time, the difficulty is loose — tighten fire
interval, range or base HP, and do not touch who the enemy is after.

Movement freedom is checked in two places, because it is the line most often
lost by accident:

- **By test:** the pure axis rule (`TankLaneRules` or the recipe's equivalent)
  is covered in `## 1` and must assert that a two-axis input never produces two
  non-zero components.
- **By hand:** hold two direction keys at once and confirm the tank *turns*
  instead of sliding at 45°. Nothing in a log can show this.

## 5c. Aliveness check

Section 5b proves the game is *the right game*. This one proves it is *not
boring*, and it is the check that a bot run cannot make: a bot wins against a
wave of sleepwalkers just as happily as against a real fight.

Run one wave with the bot on and read the same log:

```bash
"<output>/Builds/macOS/ForgeGame.app/Contents/MacOS/<productName>" \
  -windowstrike-simulated -screen-width 1280 -screen-height 720 \
  -forgeBot -forgeShotQuit -forgeShotDelay 12 -forgeShotInterval 12 \
  -forgeShotCount 8 -logFile <output>/alive.log
```

| Evidence | Passes when | Fails when |
| --- | --- | --- |
| temperament labels in `foes=` | at least two different labels appear in one wave | every label is identical: the roll is not reaching the runtime |
| tracked positions | the listed enemies are on different lanes within ~5 s | they move as a column, one cell apart |
| `shots=<n>` | non-zero by the end of wave 1 | zero for a whole wave: the trigger is unsatisfiable (sleeping AI) |
| `moving=<m>` vs `shots` | `moving` is most of `shots` | `moving=0`: the AI stops to shoot instead of acting while moving |
| `enemy shot #n ... v(x,y)` | most of the sampled shots have a non-zero `v` | every sampled shot is from `v(0.0,0.0)` |
| the shot lanes | the first ten seconds contain shots from more than one direction | every shell comes from the same lane, wave after wave |

Two things a log cannot show, so they must be felt once by a human: whether the
escorting shells *read* as aimed at the base rather than at the player, and
whether the wave's first ten seconds feel like a fight instead of a queue. Ask
for one play-test on exactly those two questions; do not ask "is it fun".

If `shots` is fine but the wave still feels like a queue, the problem is
uniformity, not silence: widen the temperament ranges and stagger the spawn
intervals (see `references/aliveness.md`), and never relax the contract to make
the wave feel busier.

## 5d. One input group check

The aiming rule is the easiest one to lose without noticing, because a second
aiming device never crashes anything - it just makes the game easier and less
like the reference. Two of the three checks below are greps, so run them before
asking a human to play.

| Check | Command | Passes when |
| --- | --- | --- |
| no second aim device | `grep -RniE "GetMouseButton\|mousePosition\|ScreenToWorld" Assets/Forge Assets/WindowStrike/Runtime` | no hit feeds a muzzle or rotation (a click-through overlay never gets clicks anyway) |
| muzzle derived from drive | `grep -Rn "TankMuzzleRules.MuzzleAfter" Assets` | the only place the muzzle is assigned is the call site, plus its initialiser |
| no independent turret | `grep -RniE "turret.*rotation\|aimAt\|AimMode" Assets/Forge` | nothing rotates a barrel while the hull stands still |

The first grep also hits `DesktopRectMapper` (`ScreenToWorldPoint` for geometry)
and `OverlayKeyboardFocus` (`GetMouseButtonDown` for the resume strip). Inspect
the hit: pass when it is geometry or UI, fail when it feeds a muzzle, hull
rotation or aim state.

Then the part a log cannot prove, one play-test with three questions only:

1. Hold `D`: does the tank drive right **and** shoot right, with the barrel
   visibly leading?
2. Stop firing nothing, keep holding nothing: does the last heading persist, so
   a player can hold a lane and keep shooting down it?
3. Try to shoot a target behind you: does it require driving in that direction
   (a turn), rather than swinging the gun around on the spot?

If any answer is "it aims separately", the build has distortion 4 from
`references/play-contract.md` and the contract is broken no matter how well the
waves behave.

## 6. Asset audit

```bash
python3 -I <skill-dir>/scripts/audit_assets.py \
  --assets Assets/Forge/Assets \
  --manifest Assets/Forge/Assets/asset-manifest.json \
  --out . --check
```

Add `--allow-license-ref` only when the manifest uses a documented
`LicenseRef-*` grant with a non-empty `license_file`.

The first run writes `ASSET-LICENSES.md` and `provenance.json`; `--check` fails
if either is stale. A clean audit exits 0. Confirm:

- Every shipped media file has a license and source.
- No rejected license (NC, ND, GPL-2.0-only, unknown).
- `LICENSES/` contains the upstream license texts.
- The shipped build does not include unused assets that lack a license.

## 7. Privacy check

Read the diff, not just the tests:

- The desktop adapters receive only window ID, process ID, bounds, visibility
  and revision. No title, text, screenshot, filename or content.
- No code moves, resizes, closes or controls another application's window.
- Logs do not print window titles or user content.
- Simulated windows are clearly labeled and only run in the editor or with
  `-windowstrike-simulated`.

## 8. IP check

Search the shipped project and build strings for the reference game's marks:

```bash
grep -RniE "\bmario\b|\bsuper mario\b|\bcontra\b|超级玛丽|魂斗罗|赤色要塞|\bjackal\b|\bbattle city\b|坦克大战|\bbomberman\b|泡泡龙|雷电" \
  Assets README.md Builds 2>/dev/null
```

The reference may appear in `GAME-BRIEF.md` and in internal design notes. It
must not appear in the shipped UI, README, build name, executable name, asset
names or store text. Replace it with the neutral title before building.

## 9. Delivery check

- `README.md` covers controls, build/run, known limitations and licenses.
- `LICENSE` is GPL-3.0; `NOTICE` credits WindowStrike.
- `ASSET-LICENSES.md` and `provenance.json` are current.
- `PRIVATE_ASSETS.md` exists only for an unpublished local build, and the asset
  directory is git-ignored.
- A fresh clone can run the README steps without asking a question.
