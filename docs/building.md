# Building WindowStrike

## Requirements

- Unity `2021.3.19f1` (see [ProjectVersion.txt](../ProjectSettings/ProjectVersion.txt)).
- Unity Hub.
- .NET 8 SDK for the Core tests.
- Unity **Windows Build Support** if you want the Windows player.
- A valid Unity license for player builds. GitHub Actions secrets are not
  available to forks, so forks must build locally or configure their own secrets.

## Open the project

1. Install Unity `2021.3.19f1` and the Windows Build Support module.
2. Add this folder as a project in Unity Hub.
3. Open the project and let Unity import packages.

## Tests

Core tests do not require a Unity license:

```bash
dotnet test Tests/WindowStrike.Core.Tests/WindowStrike.Core.Tests.csproj \
  --configuration Release
```

Unity EditMode tests:

1. Open **Window → General → Test Runner**.
2. Select **EditMode** and run all tests.

To exercise scene loading, delayed Retry and Play Again with the local Mirror
host, close the editor for this checkout and run the following from the project
root. The smoke test uses the simulator, selects Hard, forces a fall, waits for
deactivation, retries, signals victory and verifies a new player. It does not
exercise native windows, real keyboard focus or the Boss encounter. Do not pass
`-quit`: the test exits with code 0 on success or nonzero on failure.

```bash
/Applications/Unity/Hub/Editor/2021.3.19f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -projectPath "$PWD" -windowstrike-simulated \
  -executeMethod WindowStrike.EditorTools.DesktopSessionSmoke.Run \
  -logFile -
```

## Local build and release (recommended)

Release builds run on the local self-hosted runner (`windowstrike-macos`) or via
`scripts/build-local.sh`. Hosted Actions remain disabled by the organization's
Actions budget. Build and package both platforms locally:

```bash
./scripts/build-local.sh --version 1.0.0
./scripts/build-local.sh --version 1.0.0 --release
```

- `--clean` removes `Library/` and `Builds/` first; use it after dependency changes.
- `--release` creates/updates `v<version>` on `GH_REPO` (default
  `idle-rich/windowstrike`).
- Core tests run automatically when `dotnet` is available; set `DOTNET` if it is
  not on `PATH`.
- Windows Build Support must be installed for the Windows player.

The GitHub Actions workflow targets the same self-hosted runner and invokes the
Unity CLI directly; tag pushes run locally when the runner is online.

## Manual batch commands

Use the editor build methods:

- `WindowStrike.EditorTools.WindowStrikeBuild.BuildMacPrototype`
- `WindowStrike.EditorTools.WindowStrikeBuild.BuildWindowsPrototype`

Editor menu entries exist under the `WindowStrike/` menu.

Batch examples:

```bash
/Applications/Unity/Hub/Editor/2021.3.19f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -quit \
  -projectPath /path/to/windowstrike \
  -buildTarget StandaloneOSX \
  -windowstrikeVersion 1.0.0 \
  -windowstrikeRelease \
  -executeMethod WindowStrike.EditorTools.WindowStrikeBuild.BuildMacPrototype
```

```bash
/Applications/Unity/Hub/Editor/2021.3.19f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -quit \
  -projectPath /path/to/windowstrike \
  -buildTarget StandaloneWindows64 \
  -windowstrikeVersion 1.0.0 \
  -windowstrikeRelease \
  -executeMethod WindowStrike.EditorTools.WindowStrikeBuild.BuildWindowsPrototype
```

- Omit `-windowstrikeRelease` to produce a Development build.
- Outputs:
  - `Builds/macOS/WindowStrike.app`
  - `Builds/Windows/WindowStrike.exe`

## CI

The desktop workflow is
[.github/workflows/build-desktop.yml](../.github/workflows/build-desktop.yml),
with the shared Unity build steps in
[build-platform.yml](../.github/workflows/build-platform.yml).

- Pull requests run **Core tests** only.
- Builds run on `workflow_dispatch` or a `v*` tag.
- `build_type=development` produces packages with a `-dev` suffix.
- `sign_macos=true` enables ad-hoc macOS signing for manual builds.
- A `v*` tag creates a private GitHub Release and signs macOS automatically.

## Troubleshooting

- **Unity license errors**: activate a license locally or configure the
  `UNITY_*` repository secrets.
- **Disk full during import**: the CI workflow frees runner disk space before
  building; locally, clear `Library/` and Unity's package cache.
- **macOS cannot open the app**: the package is ad-hoc signed, not notarized.
  Use right-click → Open, or System Settings → Privacy & Security → Open Anyway.
- **Windows build missing**: install the Unity Windows Build Support module.
