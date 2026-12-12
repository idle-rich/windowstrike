#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
VERSION="1.0.0"
RELEASE=0
CLEAN=0
GH_REPO="${GH_REPO:-idle-rich/windowstrike}"
UNITY_EDITOR="${UNITY_EDITOR:-/Applications/Unity/Hub/Editor/2021.3.19f1/Unity.app/Contents/MacOS/Unity}"

usage() {
  cat <<'EOF'
Usage: scripts/build-local.sh [options]

Options:
  --version <version>   Package version (default: 1.0.0)
  --release             Create/update a GitHub Release after building
  --clean               Remove Library/ and Builds/ before building
  -h, --help            Show this help

Environment:
  UNITY_EDITOR   Path to the Unity editor binary
  DOTNET         Path to dotnet (default: dotnet); skipped if unavailable
  GH_REPO        GitHub repository (default: idle-rich/windowstrike)
  WINDOWSTRIKE_MAC_SIGN_IDENTITY  Keychain signing fingerprint (required for --release)
EOF
}

while [[ $# -gt 0 ]]; do
  case "$1" in
    --version)
      [[ $# -ge 2 ]] || { echo "Missing value for --version"; exit 1; }
      VERSION="$2"
      shift 2
      ;;
    --release)
      RELEASE=1
      shift
      ;;
    --clean)
      CLEAN=1
      shift
      ;;
    -h|--help)
      usage
      exit 0
      ;;
    *)
      echo "Unknown option: $1"
      usage
      exit 1
      ;;
  esac
done

[[ -x "$UNITY_EDITOR" ]] || {
  echo "Unity editor not found: $UNITY_EDITOR"
  echo "Set UNITY_EDITOR to the correct Unity binary."
  exit 1
}

cd "$ROOT"

if [[ "$RELEASE" == 1 ]]; then
  export WINDOWSTRIKE_REQUIRE_MAC_SIGNING=1
  if [[ ! "${WINDOWSTRIKE_MAC_SIGN_IDENTITY:-}" =~ ^[[:xdigit:]]{40}$ ]] ||
    ! security find-identity -v -p codesigning | grep -iqF "$WINDOWSTRIKE_MAC_SIGN_IDENTITY"; then
    echo "A release needs a signing identity in the publisher's keychain. See docs/building.md." >&2
    exit 1
  fi
fi

if [[ "$CLEAN" == 1 ]]; then
  echo "Removing Library/ and Builds/ for a clean build..."
  rm -rf Library Builds
fi

DOTNET_BIN="${DOTNET:-dotnet}"
if command -v "$DOTNET_BIN" >/dev/null 2>&1; then
  echo "Running Core tests..."
  "$DOTNET_BIN" test Tests/WindowStrike.Core.Tests/WindowStrike.Core.Tests.csproj \
    --configuration Release --nologo
else
  echo "warning: dotnet not found; skipping Core tests"
fi

echo "Building macOS ($VERSION)..."
"$UNITY_EDITOR" -batchmode -nographics -quit \
  -projectPath "$ROOT" \
  -buildTarget StandaloneOSX \
  -windowstrikeVersion "$VERSION" \
  -windowstrikeRelease \
  -executeMethod WindowStrike.EditorTools.WindowStrikeBuild.BuildMacPrototype \
  -logFile "$ROOT/build-macos.log"

echo "Building Windows x64 ($VERSION)..."
"$UNITY_EDITOR" -batchmode -nographics -quit \
  -projectPath "$ROOT" \
  -buildTarget StandaloneWindows64 \
  -windowstrikeVersion "$VERSION" \
  -windowstrikeRelease \
  -executeMethod WindowStrike.EditorTools.WindowStrikeBuild.BuildWindowsPrototype \
  -logFile "$ROOT/build-windows.log"

MAC_ARCHIVE="WindowStrike-$VERSION-macOS.tar.gz"
WIN_ARCHIVE="WindowStrike-$VERSION-Windows-x64.zip"

tar -czf "$MAC_ARCHIVE" -C Builds/macOS WindowStrike.app
(cd Builds && zip -qr "../$WIN_ARCHIVE" Windows)
shasum -a 256 "$MAC_ARCHIVE" "$WIN_ARCHIVE" > SHA256SUMS.txt

echo "Built:"
ls -lh "$MAC_ARCHIVE" "$WIN_ARCHIVE" SHA256SUMS.txt

if [[ "$RELEASE" == 1 ]]; then
  NOTES="$(mktemp)"
  cat > "$NOTES" <<EOF
WindowStrike $VERSION — desktop-native single-screen action game prototype.

## Downloads

- \`$MAC_ARCHIVE\` — extract and open \`WindowStrike.app\`. The app is certificate-signed but not notarized. Focus-based pause requires no Accessibility setup.
- \`$WIN_ARCHIVE\` — extract and run \`Windows/WindowStrike.exe\`. Windows 11 real-machine validation is still pending; treat it as a preview.
- \`SHA256SUMS.txt\` — verify the downloads.

## License

- Source code: GPL-3.0; see \`LICENSE\`.
- Contra-related assets: used under a license from KONAMI DIGITAL ENTERTAINMENT CO., LTD. to 王杨不劳, term 2025-01-01 through 2029-12-31, including open-source distribution. These assets are not GPL-3.0; see \`LICENSE-ASSETS.md\`. Reusing them outside this project requires separate permission from KONAMI.
- Third-party components (Mirror, DOTween, Unity packages): see \`THIRD_PARTY_NOTICES.md\`.

This is an open-source prototype; use at your own risk.
EOF

  if gh release view "v$VERSION" -R "$GH_REPO" >/dev/null 2>&1; then
    gh release upload "v$VERSION" -R "$GH_REPO" \
      "$MAC_ARCHIVE" "$WIN_ARCHIVE" SHA256SUMS.txt --clobber
    gh release edit "v$VERSION" -R "$GH_REPO" --notes-file "$NOTES"
  elif git rev-parse --verify "refs/tags/v$VERSION" >/dev/null 2>&1; then
    gh release create "v$VERSION" -R "$GH_REPO" \
      --verify-tag \
      --title "WindowStrike $VERSION" \
      --notes-file "$NOTES" \
      "$MAC_ARCHIVE" "$WIN_ARCHIVE" SHA256SUMS.txt
  else
    gh release create "v$VERSION" -R "$GH_REPO" \
      --target main \
      --title "WindowStrike $VERSION" \
      --notes-file "$NOTES" \
      "$MAC_ARCHIVE" "$WIN_ARCHIVE" SHA256SUMS.txt
  fi

  rm -f "$NOTES"
fi
