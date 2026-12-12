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

Local and GitHub Actions builds use the same [player packager](../scripts/build_player.py).
On macOS with Python 3.9+ and the Unity modules installed:

```bash
./scripts/build-local.sh --version 1.0.0
./scripts/build-local.sh --version 1.0.0 --release
```

- Each platform gets a fresh project in `/private/tmp` with only `Assets`, `Packages`
  and `ProjectSettings`. This avoids embedding checkout paths from a shared
  Unity Library. `--clean` is accepted for compatibility and no longer deletes local builds.
- Only the verified archives, checksums and build logs are written to the project root.
  Windows packages include runtime files only. Mac archives omit local ownership.
  Debug files and embedded build account or checkout paths fail verification.
  Run `python3 -I scripts/test_build_player.py` to test these checks without Unity.
- `--release` creates/updates `v<version>` on `GH_REPO` (default
  `idle-rich/windowstrike`).
- Core tests run automatically when `dotnet` is available; set `DOTNET` if it is
  not on `PATH`.
- Windows Build Support must be installed for the Windows player.

The GitHub Actions workflow targets the same self-hosted runner and invokes the
Unity CLI directly; tag pushes run locally when the runner is online.

## macOS signing and updates

Anyone can build and test the open-source project. Without a local signing
identity the player uses ad-hoc signing. There is no shared signing key in the
source tree. Automatic pause uses application focus and does not depend on
Accessibility authorization or a particular signing identity.

For builds distributed under a stable publisher identity:

1. On a **trusted publishing machine**, install a signing identity with its
   private key in the publisher's Keychain. For distribution outside the App Store
   use **Developer ID Application**. Keep the same publisher and bundle ID
   (`dev.windowstrike.prototype`) across versions. Signing is separate from
   notarization; this workflow does not notarize the app.
2. Run `security find-identity -v -p codesigning`. Set the full 40-character
   hexadecimal identity fingerprint as `WINDOWSTRIKE_MAC_SIGN_IDENTITY` in
   the environment of the Unity editor or build script, for example:
   `WINDOWSTRIKE_MAC_SIGN_IDENTITY=YOUR_40_HEX_FINGERPRINT ./scripts/build-local.sh --version 1.0.1`.
   This also works for local iterations. The fingerprint is a selector, not a
   certificate or private key. The player build signs nested code first and
   checks both the identifier and the signing certificate on every architecture.
3. For Actions, use a repository **variable** with the same name. Keep the key
   outside the checkout on a protected publishing runner. Do not run untrusted
   pull requests or arbitrary forks in that account. Tag builds use ad-hoc signing
   when the variable is unset. Once configured, a missing or invalid identity
   fails the tag build. Local `--release` and manual `sign_macos=true` always
   require the identity. Release notes report the packaged signature.
4. Before shipping, compare two different versions in both directions using
   [Apple TN3127](https://developer.apple.com/documentation/technotes/tn3127-inside-code-signing-requirements/):

```bash
bash scripts/verify-macos-update.sh /path/to/old/WindowStrike.app /path/to/new/WindowStrike.app
```

On a test Mac, launch the new build, switch applications and verify that
combat pauses and hides. Resume, then move and resize another window.
Keyboard control should return on release without an authorization prompt.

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

- Pull requests run the hosted **Core tests** workflow including packaging and scaffold tests.
- Manual builds upload artifacts only. Only a `v*` tag push can publish a release.
- `build_type=development` produces packages with a `-dev` suffix.
- `sign_macos=true` requires the configured identity for a manual Mac build.
- A `v*` tag creates a GitHub Release only after both builds and the macOS signature check succeed.

## Troubleshooting

- **Unity license errors**: activate a license locally or configure the
  `UNITY_*` repository secrets.
- **Disk full during import**: check free space on the volume hosting `/private/tmp`.
  Each platform imports into a fresh, temporary project.
- **macOS cannot open the app**: local builds are ad-hoc by default. Verify
  the publisher and package integrity. Notarization is a separate release step.
- **Windows build missing**: install the Unity Windows Build Support module.
