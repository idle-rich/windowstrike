"""Build one standalone player in a fresh Unity project and check its final archive."""
import argparse
from pathlib import Path, PurePosixPath
import os
import re
import shutil
import subprocess
import sys
import tarfile
import tempfile
import zipfile


ROOT = Path(__file__).resolve().parents[1]
PLATFORMS = {
    "macOS": ("StandaloneOSX", "BuildMacPrototype", "tar.gz"),
    "Windows-x64": ("StandaloneWindows64", "BuildWindowsPrototype", "zip"),
}
REQUIRED = {
    "macOS": {"WindowStrike.app/Contents/MacOS/WindowStrike", "WindowStrike.app/Contents/Info.plist"},
    "Windows-x64": {"Windows/WindowStrike.exe", "Windows/UnityPlayer.dll",
                    "Windows/WindowStrike_Data/Managed/WindowStrike.Runtime.dll"},
}
WIN_FILES = ("WindowStrike.exe", "UnityPlayer.dll", "UnityCrashHandler64.exe",
             "MonoBleedingEdge", "WindowStrike_Data")


def clean_header(info):
    # The normal tar defaults record the local user and group, even with COPYFILE_DISABLE.
    info.uid = info.gid = 0
    info.uname = info.gname = ""
    return info


def package(builds, platform, archive):
    if platform == "macOS":
        with tarfile.open(archive, "x:gz", compresslevel=6) as tar:
            tar.add(builds / "macOS/WindowStrike.app", "WindowStrike.app", filter=clean_header)
        return

    windows = builds / "Windows"
    with zipfile.ZipFile(archive, "x", zipfile.ZIP_DEFLATED) as output:
        # Unity puts Burst diagnostics next to the player. Ship only runtime roots.
        for name in WIN_FILES:
            root = windows / name
            if root.is_symlink():
                raise ValueError("Unexpected Windows player symlink")
            for path in sorted(root.rglob("*")) if root.is_dir() else [root]:
                if path.is_symlink():
                    raise ValueError("Unexpected Windows player symlink")
                if path.is_file() and not debug_file(path.relative_to(windows).as_posix()):
                    output.write(path, path.relative_to(builds))


def debug_file(name):
    return "donotship" in name.lower() or name.lower().endswith((".pdb", ".mdb", ".ds_store", ".log"))


def forbidden_paths():
    # Prebuilt vendor DLLs can contain the vendor's paths. Reject this build's
    # account and checkout, and leaked runner paths even on another verifier.
    roots = {str(Path.home()), str(ROOT), os.environ.get("GITHUB_WORKSPACE", "")}
    paths = {p.rstrip("/") + "/" for p in roots if p and p != "/"}
    paths.add("actions-runner-windowstrike/_work/")
    return tuple(p.encode(enc) for p in paths for enc in ("utf-8", "utf-16le"))


def check_member(name, data, blocked):
    path = PurePosixPath(name)
    if path.is_absolute() or ".." in path.parts or "\\" in name or debug_file(name):
        raise ValueError("Unsafe archive member or debug files in player")
    if any(token in data or token in name.encode() for token in blocked):
        raise ValueError("Build account or workspace path in player: " + path.name)


def verify(archive, platform):
    files = set()
    blocked = forbidden_paths()
    if platform == "macOS":
        with tarfile.open(archive, "r:gz") as tar:
            for member in tar:
                if member.uid or member.gid or member.uname or member.gname:
                    raise ValueError("Archive exposes owner information")
                if not member.name.startswith("WindowStrike.app/") and member.name != "WindowStrike.app":
                    raise ValueError("Unexpected macOS archive root")
                if not (member.isfile() or member.isdir()):
                    raise ValueError("Unexpected link or special file in app")
                check_member(member.name, tar.extractfile(member).read() if member.isfile() else b"", blocked)
                if member.isfile():
                    files.add(member.name)
    else:
        with zipfile.ZipFile(archive) as source:
            for member in source.infolist():
                check_member(member.filename, source.read(member), blocked)
                if not member.is_dir():
                    parts = PurePosixPath(member.filename).parts
                    if len(parts) < 2 or parts[0] != "Windows" or parts[1] not in WIN_FILES:
                        raise ValueError("Unexpected Windows archive entry")
                    files.add(member.filename)
    if not REQUIRED[platform].issubset(files):
        raise ValueError("Missing required player files")
    print(f"Verified {platform} archive ({len(files)} files).")


def build(platform, version, development):
    target, method, extension = PLATFORMS[platform]
    suffix = "-dev" if development else ""
    name = f"WindowStrike-{version}-{platform}{suffix}.{extension}"
    editor = os.environ.get("UNITY_EDITOR") or "/Applications/Unity/Hub/Editor/2021.3.19f1/Unity.app/Contents/MacOS/Unity"
    # Unity embeds the resolved project path in managed binaries. A symlink to
    # the checkout or the runner's home-based temp directory is not sufficient.
    with tempfile.TemporaryDirectory(prefix="windowstrike-", dir="/private/tmp") as temp:
        project = Path(temp)
        for folder in ("Assets", "Packages", "ProjectSettings"):
            shutil.copytree(ROOT / folder, project / folder)
        log = ROOT / ("build-macos.log" if platform == "macOS" else "build-windows.log")
        command = [editor, "-batchmode", "-nographics", "-quit", "-projectPath", temp,
                   "-buildTarget", target, "-windowstrikeVersion", version,
                   "-executeMethod", "WindowStrike.EditorTools.WindowStrikeBuild." + method,
                   "-logFile", str(log)]
        if not development:
            command.append("-windowstrikeRelease")
        print(f"Building {name}", flush=True)
        subprocess.run(command, cwd=temp, check=True)
        archive = project / name
        package(project / "Builds", platform, archive)
        verify(archive, platform)
        shutil.move(str(archive), ROOT / name)
        print(f"Ready: {name}")
        if os.environ.get("GITHUB_OUTPUT"):
            with open(os.environ["GITHUB_OUTPUT"], "a", encoding="utf-8") as output:
                print(f"package={name}", file=output)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("platform", choices=PLATFORMS)
    parser.add_argument("version")
    parser.add_argument("--development", action="store_true")
    args = parser.parse_args()
    if not re.fullmatch(r"[0-9]+(?:\.[0-9]+){1,3}", args.version):
        parser.error("Expected a numeric Unity version, e.g. 1.0.2")
    try:
        build(args.platform, args.version, args.development)
    except subprocess.CalledProcessError as exc:
        sys.exit(f"Unity exited with code {exc.returncode}; check the local build log.")
    except (OSError, ValueError, tarfile.TarError, zipfile.BadZipFile) as exc:
        sys.exit(f"Packaging failed: {exc}")
