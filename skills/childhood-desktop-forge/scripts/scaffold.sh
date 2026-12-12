#!/usr/bin/env bash
# Scaffold a clean Unity project from WindowStrike's desktop runtime.
#
# Usage:
#   scaffold.sh <output-dir> [--from <windowstrike-root>]
#
# The output directory must not exist or must be empty. The script copies only
# the clean subset; it never copies Assets/Data, Assets/Scenes, Assets/Mirror,
# Assets/ThirdParty or the Contra simulation runtimes.

set -euo pipefail

usage() {
    sed -n '2,10p' "$0" | sed 's/^# \{0,1\}//'
    exit "${1:-0}"
}

OUTPUT=""
SOURCE=""

while [ "$#" -gt 0 ]; do
    case "$1" in
        --from)
            [ "$#" -ge 2 ] || usage 1
            SOURCE="$2"
            shift 2
            ;;
        -h|--help)
            usage 0
            ;;
        -*)
            echo "unknown option: $1" >&2
            usage 1
            ;;
        *)
            if [ -n "$OUTPUT" ]; then
                echo "output directory specified twice" >&2
                usage 1
            fi
            OUTPUT="$1"
            shift
            ;;
    esac
done

[ -n "$OUTPUT" ] || usage 1

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
SKILL_DIR="$(cd "$SCRIPT_DIR/.." && pwd)"

if [ -z "$SOURCE" ]; then
    # scripts/ -> skill/ -> skills/ -> repository root
    SOURCE="$(cd "$SCRIPT_DIR/../../.." && pwd)"
fi

SOURCE="$(cd "$SOURCE" && pwd)"

require_file() {
    if [ ! -f "$1" ]; then
        echo "missing expected file: $1" >&2
        echo "pass --from <windowstrike-root> if the skill is outside the repository" >&2
        exit 1
    fi
}

require_file "$SOURCE/Assets/WindowStrike/Core/WindowStrike.Core.asmdef"
require_file "$SOURCE/Assets/WindowStrike/Runtime/Desktop/DesktopRuntime.cs"
require_file "$SOURCE/Assets/WindowStrike/Runtime/Simulation/SimulatedDesktopRuntime.cs"
require_file "$SOURCE/Assets/WindowStrike/Runtime/Simulation/SimulatedWindowColliderRuntime.cs"
require_file "$SOURCE/Assets/WindowStrike/Runtime/Simulation/SimulatedWindowPlatformMarker.cs"
require_file "$SOURCE/Tests/WindowStrike.Core.Tests/WindowStrike.Core.Tests.csproj"

OUTPUT_ABS="$(mkdir -p "$OUTPUT" && cd "$OUTPUT" && pwd)"
if [ -n "$(ls -A "$OUTPUT_ABS")" ]; then
    echo "output directory is not empty: $OUTPUT_ABS" >&2
    echo "choose a new directory or empty it first" >&2
    exit 1
fi

copy_tree() {
    local src="$1"
    local dst="$2"
    mkdir -p "$dst"
    rsync -a --exclude='*.meta' --exclude='obj/' --exclude='bin/' "$src/" "$dst/"
}

echo "source: $SOURCE"
echo "output: $OUTPUT_ABS"

mkdir -p \
    "$OUTPUT_ABS/Assets/WindowStrike/Runtime" \
    "$OUTPUT_ABS/Assets/Forge/Editor" \
    "$OUTPUT_ABS/Assets/Forge/Runtime" \
    "$OUTPUT_ABS/Assets/Forge/Assets" \
    "$OUTPUT_ABS/Assets/Forge/Scenes" \
    "$OUTPUT_ABS/Packages" \
    "$OUTPUT_ABS/ProjectSettings" \
    "$OUTPUT_ABS/Tests"

copy_tree "$SOURCE/Assets/WindowStrike/Core" "$OUTPUT_ABS/Assets/WindowStrike/Core"
copy_tree "$SOURCE/Assets/WindowStrike/Runtime/Desktop" "$OUTPUT_ABS/Assets/WindowStrike/Runtime/Desktop"
copy_tree "$SOURCE/Assets/WindowStrike/Tests/EditMode" "$OUTPUT_ABS/Assets/WindowStrike/Tests/EditMode"
copy_tree "$SOURCE/Tests/WindowStrike.Core.Tests" "$OUTPUT_ABS/Tests/WindowStrike.Core.Tests"

# The Contra mode rules and the Contra-bound background input adapters are not
# part of the clean template.
rm -f "$OUTPUT_ABS/Assets/WindowStrike/Core/Gameplay/WindowStrikeGameMode.cs"
rm -f "$OUTPUT_ABS/Assets/WindowStrike/Tests/EditMode/WindowStrikeGameModeTests.cs"
rm -f "$OUTPUT_ABS/Assets/WindowStrike/Runtime/Desktop/MacOsBackgroundGameplayInputRuntime.cs"
rm -f "$OUTPUT_ABS/Assets/WindowStrike/Runtime/Desktop/WindowsBackgroundGameplayInputRuntime.cs"

# The jump-assist helper landed after the v1.0.1 baseline. Keep the skill usable
# on main and on a checkout that already contains it.
JUMP_ASSIST="$OUTPUT_ABS/Assets/WindowStrike/Core/Gameplay/JumpAssistState.cs"
if [ ! -f "$JUMP_ASSIST" ]; then
    cp "$SKILL_DIR/templates/unity-clean/Core/JumpAssistState.cs" "$JUMP_ASSIST"
fi

JUMP_ASSIST_TESTS="$OUTPUT_ABS/Assets/WindowStrike/Tests/EditMode/JumpAssistStateTests.cs"
if [ ! -f "$JUMP_ASSIST_TESTS" ]; then
    cp "$SKILL_DIR/templates/unity-clean/Core/JumpAssistStateTests.cs" "$JUMP_ASSIST_TESTS"
fi

# Enemy variety rules: pure, tested, and shared by every recipe that has
# enemies. A recipe without enemies can delete both files; nothing else
# references them.
ENEMY_RULES="$OUTPUT_ABS/Assets/WindowStrike/Core/Gameplay/EnemyInstinctRules.cs"
if [ ! -f "$ENEMY_RULES" ]; then
    cp "$SKILL_DIR/templates/unity-clean/Core/EnemyInstinctRules.cs" "$ENEMY_RULES"
    cp "$SKILL_DIR/templates/unity-clean/Core/EnemyInstinctRulesTests.cs" \
       "$OUTPUT_ABS/Assets/WindowStrike/Tests/EditMode/EnemyInstinctRulesTests.cs"
fi

# The muzzle is derived from the drive input, which is what keeps a treaded tank
# a one-input game. Every topdown/arena recipe needs it; other recipes can leave
# the file unused or delete it.
MUZZLE_RULES="$OUTPUT_ABS/Assets/WindowStrike/Core/Gameplay/TankMuzzleRules.cs"
if [ ! -f "$MUZZLE_RULES" ]; then
    cp "$SKILL_DIR/templates/unity-clean/Core/TankMuzzleRules.cs" "$MUZZLE_RULES"
    cp "$SKILL_DIR/templates/unity-clean/Core/TankMuzzleRulesTests.cs" \
       "$OUTPUT_ABS/Assets/WindowStrike/Tests/EditMode/TankMuzzleRulesTests.cs"
fi

DESKTOP_RUNTIME="$OUTPUT_ABS/Assets/WindowStrike/Runtime/Desktop/DesktopRuntime.cs"
python3 -I - "$DESKTOP_RUNTIME" <<'PY'
import re
import sys

path = sys.argv[1]
text = open(path, encoding="utf-8").read()
text = re.sub(
    r"\n[ \t]*if \(GetComponent<(?:MacOs|Windows)BackgroundGameplayInputRuntime>\(\) == null\)\n"
    r"[ \t]*\{\n"
    r"[ \t]*(?:gameObject|host)\.AddComponent<(?:MacOs|Windows)BackgroundGameplayInputRuntime>\(\);\n"
    r"[ \t]*\}",
    "",
    text,
)
text = re.sub(
    r"\n[ \t]*(?:gameObject|host)\.AddComponent<(?:MacOs|Windows)BackgroundGameplayInputRuntime>\(\);",
    "",
    text,
)
open(path, "w", encoding="utf-8").write(text)
PY

if grep -q "BackgroundGameplayInputRuntime" "$DESKTOP_RUNTIME"; then
    echo "failed to strip the Contra-bound background input adapters" >&2
    exit 1
fi

if grep -RniE "\bcontra\b|\bsuper mario\b|\bmario\b|\bbattle city\b|\bbomberman\b|\bjackal\b" \
    "$OUTPUT_ABS/Assets/WindowStrike" >/dev/null; then
    echo "clean subset still contains an original-IP reference" >&2
    grep -RniE "\bcontra\b|\bsuper mario\b|\bmario\b|\bbattle city\b|\bbomberman\b|\bjackal\b" \
        "$OUTPUT_ABS/Assets/WindowStrike" >&2
    exit 1
fi

mkdir -p "$OUTPUT_ABS/Assets/WindowStrike/Runtime/Simulation"
for file in \
    SimulatedDesktopRuntime.cs \
    SimulatedWindowColliderRuntime.cs \
    SimulatedWindowPlatformMarker.cs
do
    cp "$SOURCE/Assets/WindowStrike/Runtime/Simulation/$file" \
       "$OUTPUT_ABS/Assets/WindowStrike/Runtime/Simulation/$file"
done

# Clean Runtime assembly: no Mirror, no Contra simulation runtimes.
cat > "$OUTPUT_ABS/Assets/WindowStrike/Runtime/WindowStrike.Runtime.asmdef" <<'JSON'
{
    "name": "WindowStrike.Runtime",
    "rootNamespace": "WindowStrike",
    "references": [
        "WindowStrike.Core"
    ],
    "includePlatforms": [],
    "excludePlatforms": [],
    "allowUnsafeCode": false,
    "overrideReferences": false,
    "precompiledReferences": [],
    "autoReferenced": true,
    "defineConstraints": [],
    "versionDefines": [],
    "noEngineReferences": false
}
JSON

cat > "$OUTPUT_ABS/ProjectSettings/ProjectVersion.txt" <<'TXT'
m_EditorVersion: 2021.3.19f1
TXT

# 60 Hz is part of the template contract: JumpAssistState's 6/5-frame windows
# assume it, regardless of the source checkout's timestep.
cat > "$OUTPUT_ABS/ProjectSettings/TimeManager.asset" <<'TXT'
%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!5 &1
TimeManager:
  m_ObjectHideFlags: 0
  Fixed Timestep: 0.0166666667
  Maximum Allowed Timestep: 0.33333334
  m_TimeScale: 1
  Maximum Particle Timestep: 0.03
TXT

cat > "$OUTPUT_ABS/Packages/manifest.json" <<'JSON'
{
  "dependencies": {
    "com.unity.test-framework": "1.1.31",
    "com.unity.ugui": "1.0.0",
    "com.unity.modules.animation": "1.0.0",
    "com.unity.modules.audio": "1.0.0",
    "com.unity.modules.imgui": "1.0.0",
    "com.unity.modules.jsonserialize": "1.0.0",
    "com.unity.modules.particlesystem": "1.0.0",
    "com.unity.modules.physics2d": "1.0.0",
    "com.unity.modules.ui": "1.0.0",
    "com.unity.modules.uielements": "1.0.0"
  }
}
JSON

cp "$SKILL_DIR/templates/unity-clean/Editor/ForgeSceneBuilder.cs" \
   "$OUTPUT_ABS/Assets/Forge/Editor/ForgeSceneBuilder.cs"
cp "$SKILL_DIR/templates/unity-clean/Editor/ForgeBuild.cs" \
   "$OUTPUT_ABS/Assets/Forge/Editor/ForgeBuild.cs"
cp "$SKILL_DIR/templates/unity-clean/Runtime/DesktopRectMapper.cs" \
   "$OUTPUT_ABS/Assets/Forge/Runtime/DesktopRectMapper.cs"
cp "$SKILL_DIR/templates/unity-clean/Runtime/DesktopActionInput.cs" \
   "$OUTPUT_ABS/Assets/Forge/Runtime/DesktopActionInput.cs"
cp "$SKILL_DIR/templates/unity-clean/Runtime/OverlayKeyboardFocus.cs" \
   "$OUTPUT_ABS/Assets/Forge/Runtime/OverlayKeyboardFocus.cs"
cp "$SKILL_DIR/templates/unity-clean/Runtime/ForgeDiagnostics.cs" \
   "$OUTPUT_ABS/Assets/Forge/Runtime/ForgeDiagnostics.cs"
cp "$SKILL_DIR/templates/unity-clean/Runtime/WindowRectangleColliderRuntime.cs" \
   "$OUTPUT_ABS/Assets/Forge/Runtime/WindowRectangleColliderRuntime.cs"

if [ -f "$SOURCE/LICENSE" ]; then
    cp "$SOURCE/LICENSE" "$OUTPUT_ABS/LICENSE"
fi

cat > "$OUTPUT_ABS/NOTICE" <<'TXT'
<PROJECT NAME>
Copyright (C) <YEAR> <AUTHORS>

This project contains source code from WindowStrike
(https://github.com/idle-rich/windowstrike), licensed under the GNU General
Public License, version 3 (GPL-3.0). See LICENSE.

Art, audio and fonts keep their own licenses; see ASSET-LICENSES.md,
provenance.json and LICENSES/. They are not relicensed by GPL-3.0.
TXT

cat > "$OUTPUT_ABS/README.md" <<'MD'
# <PROJECT NAME>

A single-player desktop mini-game forged from a childhood game reference.
Window geometry is the level: the game reads only window rectangles and
visibility, never titles, text or screenshots.

## Controls

- `A/D` or `Left/Right`: move
- `K` or `Space`: jump
- `J` or `Space`: action / fire (keyboard; the overlay is click-through)
- `R`: restart
- `F10`: quit
- `Esc`: pause
- `F8`: switch between the real desktop and the simulator
- `P`: add a simulated window (simulator only)

The key-window and input contract is in `references/template.md` § *Input and
pause*. A focus-independent recipe keeps responding while another app is focused;
a focus-bound recipe pauses and shows the resume strip. Fill in the
recipe-specific controls before shipping.

## Build

Requirements: Unity `2021.3.19f1`, .NET 8 SDK, and Unity Windows Build Support
for a Windows player.

```bash
# If dotnet is not on PATH, use the SDK path, e.g. ~/.dotnet/dotnet.
dotnet test Tests/WindowStrike.Core.Tests/WindowStrike.Core.Tests.csproj \
  --configuration Release

UNITY=/Applications/Unity/Hub/Editor/2021.3.19f1/Unity.app/Contents/MacOS/Unity
"$UNITY" -batchmode -quit -projectPath . \
  -executeMethod ChildhoodForge.EditorTools.ForgeSceneBuilder.Rebuild -logFile -
"$UNITY" -batchmode -quit -projectPath . \
  -buildTarget StandaloneOSX \
  -forgeName "<PROJECT NAME>" -forgeCompany "<COMPANY>" \
  -executeMethod ChildhoodForge.EditorTools.ForgeBuild.BuildMac -logFile -
```

## Assets

Run the license gate before adding art/audio/fonts; see `ASSET-LICENSES.md` and
`provenance.json`. Do not commit assets with unknown licenses.

## License

Source code is GPL-3.0; see `LICENSE` and `NOTICE`. Assets keep their own
licenses; see `ASSET-LICENSES.md`.
MD

cat > "$OUTPUT_ABS/GAME-BRIEF.md" <<'MD'
# Game brief

- **Reference (design input only):** <childhood game>
- **Recipe:** <platformer | topdown-arena | vertical-shooter | bubble-ricochet>
- **Shipped title:** <neutral name>
- **Core loop:** <start -> action -> win/lose -> restart>
- **Desktop mechanic:** <top edges as platforms | full rectangles as cover | edges as reflectors>
- **Controls:** <keys>
- **Win condition:** <condition>
- **Lose condition:** <condition>
- **Scope:** 5-10 minutes, one scene, single-player

The shipped UI, README, build name and asset names use the neutral title. The
reference is never a shipped name, character, logo, sprite, music cue or level.
MD

cat > "$OUTPUT_ABS/.gitignore" <<'TXT'
[Ll]ibrary/
[Tt]emp/
[Oo]bj/
[Bb]uild/
[Bb]uilds/
[Ll]ogs/
[Uu]ser[Ss]ettings/
[Mm]emoryCaptures/
[Rr]ecordings/
.idea/
.vs/
.vscode/
*.csproj
*.sln
!Tests/**/*.csproj
.DS_Store
TXT

cat <<'DONE'

Scaffold complete.

Next:
1. Read references/template.md and the chosen recipe.
2. Run the scene builder and open the project in Unity 2021.3.19f1.
3. Fill GAME-BRIEF.md, add assets through the license gate, implement the slice.
4. Run references/verification.md and record results in VERIFICATION.md.

DONE
