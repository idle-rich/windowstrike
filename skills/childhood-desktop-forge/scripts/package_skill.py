"""Create an installable skill zip using the same allowlist as the scaffold."""
import argparse
from pathlib import Path
import runpy
from types import SimpleNamespace
from zipfile import ZIP_DEFLATED, ZipFile

SKILL = Path(__file__).resolve().parent.parent


def package(output):
    scaffold = runpy.run_path(str(SKILL / "scripts/scaffold.py"))
    source = scaffold["DEFAULT_SOURCE"]
    entries = {}
    for mode in scaffold["COLLIDERS"]:
        options = SimpleNamespace(source=source, geometry=mode, jump_assist=True, cardinal_heading=True)
        for path, target in scaffold["plan"](options):
            if scaffold["TEMPLATE"] in path.parents:
                entries[path.relative_to(SKILL)] = path
            else:
                entries[Path("host") / target] = path
    for relative in ("SKILL.md", "templates/unity-clean/DesktopRuntimeProfile.cs.in",
                     "scripts/scaffold.py", "scripts/scaffold.sh", "scripts/audit_assets.py",
                     "scripts/test_scaffold.py", "scripts/package_skill.py"):
        entries[Path(relative)] = SKILL / relative
    for path in SKILL.glob("references/*.md"):
        entries[path.relative_to(SKILL)] = path
    for path in entries.values():
        if not path.is_file() or path.is_symlink():
            raise ValueError(f"Missing or linked package input: {path}")
    with ZipFile(output, "x", compression=ZIP_DEFLATED) as archive:
        for name, path in sorted(entries.items()):
            archive.write(path, (Path(SKILL.name) / name).as_posix())
    print(f"Created {output} ({len(entries)} files)")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path, help="new .zip path")
    try:
        package(parser.parse_args().output)
    except (OSError, ValueError) as error:
        parser.error(str(error))
