# Third-Party Notices

WindowStrike is an open-source project. This file inventories third-party code,
assets and packages. It is a summary, not a replacement for the license files
shipped with each component. For the current review status and action items, see
[docs/third-party-review.md](docs/third-party-review.md).

> **License split**
> Source code is GPL-3.0 (`LICENSE`). Contra-related assets are used under a
> KONAMI license (`LICENSE-ASSETS.md`) and are **not** GPL-3.0. Third-party
> components keep their own licenses. Do not add paid Asset Store plugins to the
> public tree.

## 0. Project license

- Source code: GPL-3.0; see [LICENSE](LICENSE) and [NOTICE](NOTICE).
- Contra assets/names: licensed by KONAMI to 王杨不劳; not GPL-3.0;
  see [LICENSE-ASSETS.md](LICENSE-ASSETS.md).
- Other third-party components: governed by their own licenses, listed below.

## 1. Summary

| Component | Path | License | Public redistribution |
| --- | --- | --- | --- |
| Contra-Unity upstream code | `Assets/Data`, `Assets/Scenes`, `ProjectSettings` | GPL-3.0 | Yes, with GPL-3.0 source/notice |
| Contra names/characters/art/audio/UI | `Assets/Data`, `Assets/Scenes` | KONAMI license to 王杨不劳 | Yes, within the license; see `LICENSE-ASSETS.md` |
| Contra-Unity license copy | `Assets/ThirdParty/ContraUnity/LICENSE` | GPL-3.0 | License text only |
| Mirror asset package | `Assets/Mirror` | Unity Asset Store EULA for the package; bundled components MIT/other | Review EULA; component notices required |
| Mirror, kcp2k, Mono.Cecil, BouncyCastle, SimpleWeb, Telepathy | `Assets/Mirror/...` | MIT (see [Assets/Mirror/Notice.txt](Assets/Mirror/Notice.txt) and component license files) | Yes, with notices |
| DOTween (Demigiant) | `Assets/Plugins/Demigiant/DOTween` | Demigiant DOTween license | Keep the bundled readme/license |
| Unity packages | [Packages/manifest.json](Packages/manifest.json), `Packages/packages-lock.json` | Unity Companion License / package terms | Package-manager dependency; follow Unity terms |
| Unity engine modules | `com.unity.modules.*` | Unity Companion License | Follow Unity terms |

## 2. Upstream code and assets

- Repository: <https://github.com/RanZelong/Contra-Unity>
- Commit: `b8a4430c3ea007101971aaf4443c1366ccc33d4a`
- Declared code license: GPL-3.0; a verbatim copy is stored at
  [Assets/ThirdParty/ContraUnity/LICENSE](Assets/ThirdParty/ContraUnity/LICENSE).
- Imported: 2026-08-13; original paths and `.meta` GUIDs were retained.
- Code scope: GPL-3.0.
- Contra asset scope: KONAMI license to the project owner; see
  [LICENSE-ASSETS.md](LICENSE-ASSETS.md).
- Detailed mapping:
  [Assets/ThirdParty/ContraUnity/UPSTREAM.md](Assets/ThirdParty/ContraUnity/UPSTREAM.md).

The upstream GPL-3.0 declaration covers the upstream code, not the Contra IP.
The Contra assets in this project are distributed under the separate KONAMI
license described in `LICENSE-ASSETS.md`.

## 3. Mirror

`Assets/Mirror` is a vendored Mirror asset package. `Assets/Mirror/Notice.txt`
states that the asset package is governed by the Unity Asset Store EULA, while
the following components carry their own licenses:

- Mirror: MIT
- kcp2k: MIT
- Mono.Cecil: MIT
- BouncyCastle: MIT-style
- SimpleWeb: MIT
- Telepathy: MIT

Keep every component notice. If the Asset Store EULA cannot be satisfied for the
public tree, replace the vendored package with the upstream MIT distribution.

## 4. Sirenix Odin Inspector

Odin Inspector was removed from the public tree because it is a paid Unity Asset
Store product that must not be redistributed. The only upstream reference was a
`using Sirenix.OdinInspector;` and two editor-only attributes in
`Assets/Data/Script/Modules/Utility/Flag/FLag.cs`; those attributes were removed.

Do not add Odin Inspector back to the public repository. Contributors who need it
must install their own licensed copy.

## 5. DOTween

`Assets/Plugins/Demigiant/DOTween` is Demigiant DOTween (free edition; no Pro
folder is present). See
[the bundled readme](Assets/Plugins/Demigiant/DOTween/readme.txt) and the license
link it provides. Keep the readme and license notice in the public tree.

## 6. ParrelSync

ParrelSync was removed from the public tree; it is an editor-only multiplayer
testing utility and the single-player build does not reference it.

## 7. Unity packages

Package versions are pinned in [Packages/manifest.json](Packages/manifest.json)
and `Packages/packages-lock.json` for Unity 2021.3.19f1. They are fetched by
Unity Package Manager, not vendored in this repository. Public distributions must
follow Unity's package licenses and terms.

## 8. Open follow-ups

- [x] Remove Sirenix Odin Inspector.
- [x] Remove ParrelSync.
- [x] Add `LICENSE`, `LICENSE-ASSETS.md`, `NOTICE`.
- [ ] Re-check Mirror's Asset Store EULA for the public tree.
- [ ] Keep the DOTween notice with the public tree.
- [x] Generate a file-level provenance manifest; review pending.
- [ ] Complete Windows 11 real-machine validation.
