"""Compose a clean Unity desktop host from explicit, reviewed files."""
import argparse
from pathlib import Path
from shutil import copyfile
from string import Template
import sys

SKILL = Path(__file__).resolve().parent.parent
BUNDLED = SKILL / "host"
DEFAULT_SOURCE = BUNDLED if BUNDLED.is_dir() else SKILL.parent.parent
TEMPLATE = SKILL / "templates/unity-clean"
WS = Path("Assets/WindowStrike")
CORE_TEST = Path("Tests/WindowStrike.Core.Tests/WindowStrike.Core.Tests.csproj")

# New game files in the checkout are never implicitly exported.
CORE = {
    "Desktop": (
        "DesktopCoordinateMapping", "DesktopFocusGesture", "DesktopTopEdgeVisibilityRules", "DesktopWindowFilterRules",
        "DesktopWindowSnapshot", "IDesktopWindowSource", "PixelRect",
        "SimulatedDesktopWindowSource", "WindowsWindowCandidateRules",
    ),
    "Platforms": ("WindowPlatformRegistry", "WindowPlatformState", "PlatformSupportRules"),
}
TESTS = (
    "DesktopCoordinateMapping", "DesktopFocusGesture", "DesktopTopEdgeVisibilityRules", "DesktopWindowFilterRules",
    "PixelRect", "SimulatedDesktopWindowSource", "WindowsWindowCandidateRules",
    "WindowPlatformRegistry", "PlatformSupportRules",
)
NATIVE = (
    "DesktopRuntime", "DesktopOverlayWindowRuntimeBase", "DesktopResumeControl",
    "DesktopKeyboardControlModeRuntimeBase", "GamePresentationVisibility",
    "MacOsKeyboardControlModeRuntime", "WindowsKeyboardControlModeRuntime",
    "MacOsDesktopWindowSource", "MacOsOverlayWindowRuntime", "MacOsScreenGeometry",
    "WindowsDesktopWindowSource", "WindowsOverlayWindowRuntime",
)
COLLIDERS = {
    "query": None,
    "top": "WindowStrike.Simulation.SimulatedWindowColliderRuntime",
    "solid": "WindowRectangleColliderRuntime",
}


def plan(args):
    source = args.source.expanduser().resolve()
    for path in (Path("LICENSE"), CORE_TEST, WS / "Core/WindowStrike.Core.asmdef",
                 WS / "Tests/EditMode/WindowStrike.Tests.EditMode.asmdef"):
        yield source / path, path
    for folder, names in CORE.items():
        for name in names:
            path = WS / "Core" / folder / (name + ".cs")
            yield source / path, path
    for name in TESTS:
        path = WS / "Tests/EditMode" / (name + "Tests.cs")
        yield source / path, path
    for name in NATIVE:
        path = WS / "Runtime/Desktop" / (name + ".cs")
        yield source / path, path
    simulation = ["SimulatedDesktopRuntime"]
    if args.geometry == "top":
        simulation += ["SimulatedWindowColliderRuntime", "SimulatedWindowPlatformMarker"]
    for name in simulation:
        path = WS / "Runtime/Simulation" / (name + ".cs")
        yield source / path, path

    runtime = ["DesktopActionInput", "DesktopRectMapper", "ForgeDiagnostics", "OverlayKeyboardFocus"]
    if args.geometry == "solid":
        runtime.append("WindowRectangleColliderRuntime")
    for name in runtime:
        yield TEMPLATE / "Runtime" / (name + ".cs"), WS / "Runtime/Forge" / (name + ".cs")
    for enabled, name in ((args.jump_assist, "JumpAssistState"),
                          (args.cardinal_heading, "CardinalHeading")):
        if enabled:
            yield TEMPLATE / "Core" / (name + ".cs"), WS / "Core/Gameplay" / (name + ".cs")
            tests = name + "Tests.cs"
            yield TEMPLATE / "Core" / tests, WS / "Tests/EditMode" / tests

    for name in ("ForgeBuild.cs", "ForgeSceneBuilder.cs"):
        yield TEMPLATE / "Editor" / name, Path("Assets/Forge/Editor") / name
    for path in ("ProjectSettings/TimeManager.asset", "ProjectSettings/ProjectVersion.txt",
                 "Packages/manifest.json", "Assets/WindowStrike/Runtime/WindowStrike.Runtime.asmdef",
                 "NOTICE", "README.md", "GAME-BRIEF.md"):
        yield TEMPLATE / Path(path).name, Path(path)
    yield TEMPLATE / "gitignore", Path(".gitignore")


def scaffold(args):
    output = args.output.expanduser().resolve()
    if output.exists() and (not output.is_dir() or any(output.iterdir())):
        raise ValueError(f"choose an empty output directory: {output}")

    files = list(plan(args))
    for src, _ in files:
        if not src.is_file():
            raise ValueError(f"missing {src}; use the standalone skill zip or --from with the matching checkout")
    desktop = (args.source.expanduser() / WS / "Runtime/Desktop/DesktopRuntime.cs").read_text(encoding="utf-8")
    if "DesktopRuntimeProfile.Attach(" not in desktop:
        raise ValueError("incompatible desktop host; use --from with a matching checkout")

    collider = COLLIDERS[args.geometry]
    profile = Template((TEMPLATE / "DesktopRuntimeProfile.cs.in").read_text(encoding="utf-8")).substitute(
        top=str(args.geometry == "top").lower(),
        colliders=str(bool(collider)).lower(),
        attach=f"            host.AddComponent<{collider}>();" if collider else "",
    )
    for src, relative in files:
        target = output / relative
        target.parent.mkdir(parents=True, exist_ok=True)
        copyfile(src, target)
    (output / WS / "Runtime/Desktop/DesktopRuntimeProfile.cs").write_text(profile, encoding="utf-8")
    for folder in ("Runtime", "Assets", "Scenes"):
        (output / "Assets/Forge" / folder).mkdir(exist_ok=True)
    with (output / "GAME-BRIEF.md").open("a", encoding="utf-8") as brief:
        brief.write(f"\nHost: {args.geometry}; jump assist: {args.jump_assist}; cardinal heading: {args.cardinal_heading}.\n")
    print(f"Desktop host ready in {output}. Fill GAME-BRIEF.md, then build and test one playable loop.")


def main():
    parser = argparse.ArgumentParser(description=__doc__, allow_abbrev=False)
    parser.add_argument("output", type=Path, help="new or empty project directory")
    parser.add_argument("--from", dest="source", type=Path, default=DEFAULT_SOURCE,
                        help="override the bundled desktop host with a matching checkout")
    parser.add_argument("--geometry", choices=COLLIDERS, default="query",
                        help="rectangles only (default), top edges or solid rectangles")
    parser.add_argument("--jump-assist", action="store_true", help="include jump timing helper and tests")
    parser.add_argument("--cardinal-heading", action="store_true", help="include four-way heading helper and tests")
    try:
        scaffold(parser.parse_args())
    except (OSError, ValueError) as exc:
        print(f"scaffold: {exc}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
