# Contra-Unity upstream record

- Repository: <https://github.com/RanZelong/Contra-Unity>
- Commit: `b8a4430c3ea007101971aaf4443c1366ccc33d4a`
- Commit date: `2024-10-11T21:50:07+08:00`
- Declared license: GPL-3.0; a verbatim license copy is stored beside this file.
- Use scope: private internal learning and prototyping only.

The complete upstream Unity project baseline was imported on 2026-08-13 at the
fixed commit above. Original paths and `.meta` GUIDs are intentionally retained
so scenes, prefabs, animation controllers, ScriptableObjects and Addressables
continue to resolve.

| Source path | Destination path | Imported at | Modified | Build scope |
| --- | --- | --- | --- | --- |
| `Assets/**` | `Assets/**` | 2026-08-13 | Original snapshot, except rows below | `internal-reference` |
| `Packages/**` | `Packages/**` | 2026-08-13 | Original snapshot | `internal-reference` |
| `ProjectSettings/**` | `ProjectSettings/**` | 2026-08-13 | Original snapshot, except editor version | `internal-reference` |
| `Assets/Data/Script/Game/Player.cs` | same path | 2026-08-13 | Removed unused runtime `UnityEditor` import; set one life (zero reserves); exposes the desktop Retry hook and defers failure handling to the desktop round dialog | `internal-reference` |
| `Assets/Data/Script/Game/GameManager.cs` | same path | 2026-08-13 | Routes single player to `DesktopPrototype`, uses a fixed-screen Boss victory delay instead of the scrolling-map exit run, and exposes the local replay transition | `internal-reference` |
| `Assets/Data/Script/UI/TitleUI.cs` | same path | 2026-08-13 | Hides the imported mode-selection pages and automatically starts a local single-player desktop run on both cold start and replay | `internal-reference` |
| `Assets/Data/Script/AI/FlyAmmoBox.cs` | same path | 2026-08-14 | Makes carrier hits and weapon-pickup drops server-authoritative so the desktop pre-Boss supply loop remains synchronized | `internal-reference` |
| `ProjectSettings/ProjectVersion.txt` | same path | 2026-08-13 | Uses global `2021.3.19f1` ARM64-compatible editor rather than China `f1c1` | `internal-reference` |

`Build scope` must remain `internal-reference` until code licensing and all
third-party art/audio rights have been reviewed. Do not publish binaries,
screenshots, recordings or repository mirrors from this baseline.
