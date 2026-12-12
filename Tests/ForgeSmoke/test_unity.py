"""Optional end-to-end test of the installed skill with a licensed Unity editor."""
import argparse
from pathlib import Path
import shutil
import subprocess
import sys
from tempfile import TemporaryDirectory
import xml.etree.ElementTree as ET
from zipfile import ZipFile

HERE = Path(__file__).resolve().parent
SKILL = HERE.parents[1] / "skills/childhood-desktop-forge"


def check(editor, scratch, geometry):
    zip_path = scratch / "skill.zip"
    subprocess.run([sys.executable, "-I", str(SKILL / "scripts/package_skill.py"), str(zip_path)], check=True)
    with ZipFile(zip_path) as archive:
        archive.extractall(scratch)
    project = scratch / "test game"
    subprocess.run([sys.executable, "-I", str(scratch / SKILL.name / "scripts/scaffold.py"),
                    str(project), "--geometry", geometry], check=True)

    def unity(name, *options, expected_error=None):
        log = scratch / (name + ".log")
        result = subprocess.run([editor, "-batchmode", "-nographics", "-projectPath", str(project),
                                 "-logFile", str(log), *options], cwd=scratch, timeout=300)
        output = log.read_text(errors="replace") if log.exists() else ""
        if expected_error:
            if result.returncode and expected_error in output:
                return
        elif not result.returncode:
            return
        raise RuntimeError(f"Unexpected result for {name} ({result.returncode}): {output[-4000:]}")

    rebuild = ("-quit", "-executeMethod", "ChildhoodForge.EditorTools.ForgeSceneBuilder.Rebuild")
    unity("no-entry", *rebuild, expected_error="Implement the playable loop")
    shutil.copyfile(HERE / "ForgeGame.cs", project / "Assets/Forge/Runtime/ForgeGame.cs")
    tests = project / "Assets/PlayProbe"
    tests.mkdir()
    for name in ("PlayProbe.asmdef", "Probe.cs"):
        shutil.copyfile(HERE / name, tests / name)
    shutil.copyfile(HERE / "CameraProbe.cs", project / "Assets/Forge/Editor/CameraProbe.cs")
    unity("rebuild", "-quit", "-executeMethod", "CameraProbe.RebuildAndCheck")
    results = scratch / "results.xml"
    unity("play", "-runTests", "-testPlatform", "PlayMode", "-testResults", str(results))
    summary = ET.parse(results).getroot()
    if summary.get("result") != "Passed" or int(summary.get("passed", 0)) < 1:
        raise RuntimeError(results.read_text()[:4000])
    print(f"PASS: {geometry} entry guard, camera transparency settings, scene, simulation and pause verified")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("editor", help="Unity executable")
    parser.add_argument("--geometry", choices=("query", "top", "solid"), default="query")
    args = parser.parse_args()
    with TemporaryDirectory(prefix="forge-smoke-") as directory:
        check(args.editor, Path(directory), args.geometry)
