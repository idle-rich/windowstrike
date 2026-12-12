"""Offline packaging checks. No Unity or actual desktop required."""
import io
import os
from pathlib import Path
import runpy
import tarfile
import tempfile
import unittest
from unittest.mock import patch
import zipfile


player = runpy.run_path(str(Path(__file__).with_name("build_player.py")))
package, verify = player["package"], player["verify"]
WIN = "Windows-x64"
MAC = "macOS"


class PlayerArchiveTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)
        self.zip = self.root / "player.zip"
        self.tar = self.root / "player.tar.gz"
        for platform, required in player["REQUIRED"].items():
            for name in required:
                self.add_file(name if platform == WIN else "macOS/" + name)

    def add_file(self, name, data=b"player"):
        path = self.root / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(data)
        return path

    def test_windows_allowlist_and_debug_exclusions(self):
        self.add_file("Windows/WindowStrike_BurstDebugInformation_DoNotShip/Data/dump.txt")
        self.add_file("Windows/WindowStrike_Data/Managed/test.pdb")
        self.add_file("Windows/extra.txt")
        self.add_file("Windows/MonoBleedingEdge/runtime.dll")
        package(self.root, WIN, self.zip)
        verify(self.zip, WIN)
        with zipfile.ZipFile(self.zip) as archive:
            self.assertEqual(set(archive.namelist()), player["REQUIRED"][WIN] |
                             {"Windows/MonoBleedingEdge/runtime.dll"})

    def test_mac_owner_scrub_and_executable_preserved(self):
        path = self.add_file("macOS/WindowStrike.app/Contents/MacOS/WindowStrike")
        path.chmod(0o755)
        package(self.root, MAC, self.tar)
        verify(self.tar, MAC)
        with tarfile.open(self.tar) as archive:
            info = archive.getmember("WindowStrike.app/Contents/MacOS/WindowStrike")
            self.assertEqual((info.uname, info.gname, info.uid, info.gid), ("", "", 0, 0))
            self.assertTrue(info.mode & 0o111)

    def test_existing_unsafe_archives_are_rejected(self):
        with zipfile.ZipFile(self.zip, "w") as archive:
            archive.writestr("Windows/Burst_DoNotShip/config.txt", "debug")
        with self.assertRaisesRegex(ValueError, "debug"):
            verify(self.zip, WIN)
        with tarfile.open(self.tar, "w:gz") as archive:
            info = tarfile.TarInfo("WindowStrike.app")
            info.uname = "build-user"
            archive.addfile(info, io.BytesIO())
        with self.assertRaisesRegex(ValueError, "owner"):
            verify(self.tar, MAC)

    @patch.dict(os.environ, {"GITHUB_WORKSPACE": "/Users/example/runner/work"})
    def test_embedded_paths_in_managed_code(self):
        for platform, folder, archive, encoding in [
            (WIN, "Windows/WindowStrike_Data", self.zip, "utf-8"),
            (MAC, "macOS/WindowStrike.app/Contents", self.tar, "utf-16le"),
        ]:
            with self.subTest(platform=platform):
                self.add_file(folder + "/binary.dll", b"\x00" +
                              "/Users/example/runner/work/Library/debug.pdb".encode(encoding))
                package(self.root, platform, archive)
                with self.assertRaisesRegex(ValueError, "workspace"):
                    verify(archive, platform)

    def test_missing_runtime_fails(self):
        (self.root / "Windows/UnityPlayer.dll").unlink()
        package(self.root, WIN, self.zip)
        with self.assertRaisesRegex(ValueError, "Missing"):
            verify(self.zip, WIN)


if __name__ == "__main__":
    unittest.main()
