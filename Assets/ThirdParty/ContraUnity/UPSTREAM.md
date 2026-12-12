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
| `Assets/Data/Script/Game/Player.cs` | same path | 2026-08-13 | Removed unused runtime `UnityEditor` import; implements `IDesktopPlayer`, uses the selected life policy, respawns below the survival threshold, resets the 60 Hz jump buffer and coyote window on respawn, and releases its mailbox on destruction | GPL-3.0 / KONAMI licensed |
| `Assets/Data/Script/Game/GameManager.cs` | same path | 2026-08-13 | Routes single player to `DesktopPrototype`, uses a fixed-screen Boss victory delay instead of the scrolling-map exit run, and binds `IDesktopSession` for local replay and actor access; clamps spawn for narrow screens, resynchronizes walls after the render surface resizes, and handles foreground quit | GPL-3.0 / KONAMI licensed |
| `Assets/Data/Prefabs/Player/Animation/Player1.controller` | same path | 2026-08-13 | Removed two stale behaviour records with no matching scripts; animation clips and transitions unchanged | GPL-3.0 / KONAMI licensed |
| `Assets/Data/Script/Modules/FSM/Sources/FSM_Controller.cs` | same path | 2026-08-13 | Batch-mode editor tests advance transitions on the next frame without waiting for rendering | GPL-3.0 |
| `Assets/Data/Script/Network/MyNetworkManager.cs` | same path | 2026-08-13 | Reuses the persistent manager on replay and releases its message registration on destruction | GPL-3.0 |
| `Assets/Data/Script/Network/NetPlayer.cs` | same path | 2026-08-13 | Rejects controls during pause and desktop death, delegates desktop results to the round dialog and clears destroyed player references | GPL-3.0 / KONAMI licensed |
| `Assets/Data/Script/UI/TitleUI.cs` | same path | 2026-08-13 | Fits the title window and unifies pointer and keyboard selection across three solo modes and automatically reuses the selected mode on replay | GPL-3.0 / KONAMI licensed |
| `Assets/Data/Script/AI/FlyAmmoBox.cs` | same path | 2026-08-14 | Implements `IDesktopPickupCarrier` for random selection; keeps hit and drop handling server-authoritative and ignores renderer hiding during pause | GPL-3.0 / KONAMI licensed |
| `Assets/Data/Script/UI/GameUI.cs` | same path | 2026-08-13 | Leaves desktop HUD and result presentation to the desktop round controller | GPL-3.0 / KONAMI licensed |
| `Assets/Data/Script/Game/Map.cs` | same path | 2026-08-13 | Keeps platform collision delays tied to the paused game clock | GPL-3.0 / KONAMI licensed |
| `Assets/Data/Script/AI/Battery0AI.cs` | same path | 2026-08-13 | Pause-aware activation and cancellation on removal | GPL-3.0 / KONAMI licensed |
| `Assets/Data/Script/AI/Battery1AI.cs` | same path | 2026-08-13 | Pause-aware activation and burst lifetime bound to the actor | GPL-3.0 / KONAMI licensed |
| `Assets/Data/Script/AI/Enemy1AI.cs` | same path | 2026-08-13 | Freeze AI and cooldowns during pause; cancel callbacks on removal | GPL-3.0 / KONAMI licensed |
| `Assets/Data/Script/AI/Enemy2AI.cs` | same path | 2026-08-13 | Freeze AI and cooldowns during pause; cancel callbacks on removal | GPL-3.0 / KONAMI licensed |
| `Assets/Data/Script/AI/Boss.cs` | same path | 2026-08-13 | Handle defeat from idle, pause explosions with gameplay and avoid delayed callbacks after reset | GPL-3.0 / KONAMI licensed |
| `Assets/Data/Script/Modules/Utility/Flag/FLag.cs` | same path | 2026-12-09 | Removed Odin Inspector using/attributes for the public tree | GPL-3.0 |
| `ProjectSettings/ProjectVersion.txt` | same path | 2026-08-13 | Uses global `2021.3.19f1` ARM64-compatible editor rather than China `f1c1` | GPL-3.0 |

The upstream GPL-3.0 declaration covers the upstream code, not the Contra IP.
Contra assets are distributed under the separate KONAMI license documented in
`LICENSE-ASSETS.md`. Do not add paid Asset Store plugins to the public tree.
