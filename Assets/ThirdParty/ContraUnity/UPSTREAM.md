# Contra-Unity upstream record

- Repository: <https://github.com/RanZelong/Contra-Unity>
- Commit: `b8a4430c3ea007101971aaf4443c1366ccc33d4a`
- Commit date: `2024-10-11T21:50:07+08:00`
- Declared code license: GPL-3.0; a verbatim license copy is stored beside this file.
- Contra asset license: KONAMI license to 王杨不劳; see
  [`LICENSE-ASSETS.md`](../../../LICENSE-ASSETS.md).
- Use scope: public WindowStrike repository; code GPL-3.0, assets under the
  KONAMI license.

The complete upstream Unity project baseline was imported on 2026-08-13 at the
fixed commit above. Original paths and `.meta` GUIDs are intentionally retained
so scenes, prefabs, animation controllers, ScriptableObjects and Addressables
continue to resolve.

| Source path | Destination path | Imported at | Modified | Build scope |
| --- | --- | --- | --- | --- |
| `Assets/**` | `Assets/**` | 2026-08-13 | Original snapshot, except rows below | GPL-3.0 code / KONAMI licensed assets |
| `Packages/**` | `Packages/**` | 2026-08-13 | Original snapshot | third-party |
| `ProjectSettings/**` | `ProjectSettings/**` | 2026-08-13 | Original snapshot, except editor version | GPL-3.0 |
| `Assets/Data/Script/Game/Player.cs` | same path | 2026-08-13 | Removed unused runtime `UnityEditor` import; set one life (zero reserves); exposes the desktop Retry hook and defers failure handling to the desktop round dialog; 2026-12-10 added a 6-frame jump buffer and 5-frame coyote time for 60 Hz desktop input | GPL-3.0 / KONAMI licensed |
| `Assets/Data/Script/Game/GameManager.cs` | same path | 2026-08-13 | Routes single player to `DesktopPrototype`, uses a fixed-screen Boss victory delay instead of the scrolling-map exit run, and exposes the local replay transition | GPL-3.0 / KONAMI licensed |
| `Assets/Data/Script/UI/TitleUI.cs` | same path | 2026-08-13 | Hides the imported mode-selection pages and automatically starts a local single-player desktop run on both cold start and replay | GPL-3.0 / KONAMI licensed |
| `Assets/Data/Script/AI/FlyAmmoBox.cs` | same path | 2026-08-14 | Makes carrier hits and weapon-pickup drops server-authoritative so the desktop pre-Boss supply loop remains synchronized | GPL-3.0 / KONAMI licensed |
| `Assets/Data/Script/Modules/Utility/Flag/FLag.cs` | same path | 2026-12-09 | Removed Odin Inspector using/attributes for the public tree | GPL-3.0 |
| `ProjectSettings/ProjectVersion.txt` | same path | 2026-08-13 | Uses global `2021.3.19f1` ARM64-compatible editor rather than China `f1c1` | GPL-3.0 |

The upstream GPL-3.0 declaration covers the upstream code, not the Contra IP.
Contra assets are distributed under the separate KONAMI license documented in
`LICENSE-ASSETS.md`. Do not add paid Asset Store plugins to the public tree.
