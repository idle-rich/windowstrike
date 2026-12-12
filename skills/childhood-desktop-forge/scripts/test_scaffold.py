"""Contract tests for independent desktop capabilities, runnable without Unity."""
import itertools
import json
import os
from pathlib import Path
import re
import subprocess
import sys
from tempfile import TemporaryDirectory
import unittest
from zipfile import ZipFile

SKILL = Path(__file__).resolve().parent.parent
CHECKOUT = SKILL / "host" if (SKILL / "host").is_dir() else SKILL.parent.parent
SCRIPT = SKILL / "scripts/scaffold.py"
CORE_TEST = Path("Tests/WindowStrike.Core.Tests/WindowStrike.Core.Tests.csproj")


class ScaffoldTests(unittest.TestCase):
    def setUp(self):
        scratch = TemporaryDirectory()
        self.addCleanup(scratch.cleanup)
        self.scratch = Path(scratch.name)

    def generate(self, destination, *options, success=True):
        result = subprocess.run(
            [sys.executable, "-I", str(SCRIPT), str(destination), *options],
            cwd=self.scratch, capture_output=True, text=True, check=False,
        )
        self.assertEqual(result.returncode == 0, success, result.stderr)
        return result

    def test_capability_combinations(self):
        for geometry, jump, heading in itertools.product(("query", "top", "solid"), (False, True), (False, True)):
            with self.subTest(geometry=geometry, jump=jump, heading=heading):
                dest = self.scratch / f"game {geometry} {jump} {heading}"
                options = ["--geometry", geometry, "--from", str(CHECKOUT)]
                if jump:
                    options.append("--jump-assist")
                if heading:
                    options.append("--cardinal-heading")
                self.generate(dest, *options)
                host = dest / "Assets/WindowStrike"
                files = {p.stem for p in host.rglob("*.cs")}
                for optional, enabled in (("JumpAssistState", jump), ("CardinalHeading", heading)):
                    self.assertEqual(optional in files, enabled)
                    self.assertEqual(optional + "Tests" in files, enabled)
                profile = (host / "Runtime/Desktop/DesktopRuntimeProfile.cs").read_text()
                self.assertEqual(profile.count("AddComponent<OverlayKeyboardFocus>"), 1)
                self.assertNotIn("$", profile)
                for component, mode in (("SimulatedWindowColliderRuntime", "top"),
                                        ("WindowRectangleColliderRuntime", "solid")):
                    self.assertEqual(component in files, geometry == mode)
                    self.assertEqual(component in profile, geometry == mode)
                for path in ("Core/Desktop/DesktopFocusGesture.cs",
                             "Tests/EditMode/DesktopFocusGestureTests.cs",
                             "Runtime/Desktop/DesktopKeyboardControlModeRuntimeBase.cs",
                             "Runtime/Desktop/GamePresentationVisibility.cs",
                             "Runtime/Desktop/MacOsKeyboardControlModeRuntime.cs",
                             "Runtime/Desktop/WindowsKeyboardControlModeRuntime.cs"):
                    self.assertEqual((host / path).read_bytes(),
                                     (CHECKOUT / "Assets/WindowStrike" / path).read_bytes())
                self.assertNotIn("DesktopGameplaySession", files)
                self.assertNotIn("BackgroundGameplayInput", " ".join(files))
                self.assertEqual(json.loads((host / "Runtime/WindowStrike.Runtime.asmdef").read_text())
                                 ["references"], ["WindowStrike.Core"])
                self.assertEqual((host / "Runtime/Desktop/DesktopRuntime.cs").read_bytes(),
                                 (CHECKOUT / "Assets/WindowStrike/Runtime/Desktop/DesktopRuntime.cs").read_bytes())
                self.assertTrue((dest / CORE_TEST).exists())
                self.assertTrue((dest / "LICENSE").is_file())

    def test_empty_by_default(self):
        dest = self.scratch / "plain"
        self.generate(dest)
        self.assertEqual(list((dest / "Assets/Forge/Runtime").iterdir()), [])
        self.assertFalse((dest / "Assets/WindowStrike/Core/Gameplay").exists())
        self.assertFalse(list(dest.rglob("*ColliderRuntime.cs")))
        self.assertFalse(list(dest.rglob("*TextInputFocus*.cs")))
        self.assertFalse(list(dest.rglob("*.unity")))
        self.assertFalse(list(dest.rglob("*.png")))
        self.assertIn("Host: query", (dest / "GAME-BRIEF.md").read_text())

    def test_explicit_errors_preserve_user_files(self):
        dest = self.scratch / "destination"
        self.generate(dest, "--geometry", "unknown", success=False)
        self.generate(dest, "--from", str(self.scratch), success=False)
        self.assertFalse(dest.exists())
        dest.mkdir()
        hidden = dest / ".local"
        hidden.write_text("keep")
        self.generate(dest, success=False)
        self.assertEqual(list(dest.iterdir()), [hidden])
        self.assertEqual(hidden.read_text(), "keep")

    def test_standalone_install(self):
        archive = self.scratch / "skill.zip"
        subprocess.run([sys.executable, "-I", str(SKILL / "scripts/package_skill.py"), str(archive)],
                       cwd=self.scratch, check=True)
        installed = self.scratch / "clean install"
        with ZipFile(archive) as package:
            package.extractall(installed)
        script = installed / SKILL.name / "scripts/scaffold.py"
        for mode in ("query", "solid", "top"):
            project = self.scratch / mode
            subprocess.run([sys.executable, "-I", str(script), str(project), "--geometry", mode],
                           cwd=self.scratch, check=True)
            self.assertTrue((project / CORE_TEST).is_file())
            self.assertTrue((project / "Assets/WindowStrike/Runtime/Desktop/DesktopResumeControl.cs").exists())

    def test_references(self):
        for doc in (SKILL / "SKILL.md", *SKILL.glob("references/*.md")):
            for target in re.findall(r"\]\(([^)]+)\)", doc.read_text()):
                if "://" not in target:
                    self.assertTrue((doc.parent / target.split("#")[0]).is_file(), (doc, target))

    @unittest.skipUnless(os.environ.get("FORGE_DOTNET"), "Set FORGE_DOTNET to run .NET suites")
    def test_generated_core(self):
        for mode, options in (("query", []), ("top", ["--jump-assist"]), ("solid", ["--cardinal-heading"])):
            with self.subTest(geometry=mode):
                dest = self.scratch / mode
                self.generate(dest, "--geometry", mode, *options)
                subprocess.run([os.environ["FORGE_DOTNET"], "test", str(CORE_TEST),
                                "--configuration", "Release", "--nologo"], cwd=dest, check=True)


if __name__ == "__main__":
    unittest.main(verbosity=2)
