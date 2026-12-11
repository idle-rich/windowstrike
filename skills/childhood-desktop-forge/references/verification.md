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

## 4. GUI smoke run

The desktop runtime needs a logged-in GUI session. In CI, use a self-hosted
runner with an active console session; `-batchmode -nographics` cannot exercise
overlay, input or window geometry.

Launch in simulation so the run does not depend on a clean desktop:

```bash
"<output>/Builds/macOS/ForgeGame.app/Contents/MacOS/ForgeGame" \
  -windowstrike-simulated -screen-width 1280 -screen-height 720 \
  -logFile <output>/smoke.log
```

Confirm:

- The window opens and the game loop is visible.
- `P` adds a simulated window; `F8` switches to the real desktop source.
- The recipe's start → win/lose → restart path completes.
- No unhandled exception or repeated warning in `smoke.log`.
- Closing and reopening the build still starts cleanly.

If no GUI session is available, record that limitation and do not claim a smoke
pass.

## 5. Asset audit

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

## 6. Privacy check

Read the diff, not just the tests:

- The desktop adapters receive only window ID, process ID, bounds, visibility
  and revision. No title, text, screenshot, filename or content.
- No code moves, resizes, closes or controls another application's window.
- Logs do not print window titles or user content.
- Simulated windows are clearly labeled and only run in the editor or with
  `-windowstrike-simulated`.

## 7. IP check

Search the shipped project and build strings for the reference game's marks:

```bash
grep -RniE "\bmario\b|\bsuper mario\b|\bcontra\b|超级玛丽|魂斗罗|赤色要塞|\bjackal\b|\bbattle city\b|坦克大战|\bbomberman\b|泡泡龙|雷电" \
  Assets README.md Builds 2>/dev/null
```

The reference may appear in `GAME-BRIEF.md` and in internal design notes. It
must not appear in the shipped UI, README, build name, executable name, asset
names or store text. Replace it with the neutral title before building.

## 8. Delivery check

- `README.md` covers controls, build/run, known limitations and licenses.
- `LICENSE` is GPL-3.0; `NOTICE` credits WindowStrike.
- `ASSET-LICENSES.md` and `provenance.json` are current.
- `PRIVATE_ASSETS.md` exists only for an unpublished local build, and the asset
  directory is git-ignored.
- A fresh clone can run the README steps without asking a question.
