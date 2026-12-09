# Third-Party Notices

WindowStrike is currently an internal learning prototype. This file inventories
third-party code, assets, and packages in the repository. It is a summary, not a
replacement for the license files shipped with each component.

> **Public-release warning**
> The current tree contains components that are not cleared for public
> redistribution: Contra-Unity reference code/assets, Contra-derived art/audio,
> Sirenix Odin Inspector, and possibly DOTween. Do not publish this repository or
> its builds until the items marked **not redistributable** are removed or
> replaced, and the license decision is recorded in
> [the open-source readiness checklist](docs/plans/open-source-readiness.md).

## 0. Project license

- Source code: GPL-3.0; see [LICENSE](LICENSE) and [NOTICE](NOTICE).
- Contra-derived assets/names: `internal-reference`; **not covered by the code
  license** and not redistributable without separate rights.
- Other third-party components: governed by their own licenses, listed below.

## 1. Summary

| Component | Path | License | Public redistribution |
| --- | --- | --- | --- |
| Contra-Unity upstream | `Assets/Data`, `Assets/Scenes`, `ProjectSettings`, `Packages` snapshot | GPL-3.0 declared; third-party art/audio rights not cleared | No (`internal-reference`) |
| Contra-Unity license copy | `Assets/ThirdParty/ContraUnity/LICENSE` | GPL-3.0 | License text only |
| Mirror asset package | `Assets/Mirror` | Unity Asset Store EULA for the package; bundled components MIT/other | Review / remove for a public build |
| Mirror, kcp2k, Mono.Cecil, BouncyCastle, SimpleWeb, Telepathy | `Assets/Mirror/...` | MIT (see [Assets/Mirror/Notice.txt](Assets/Mirror/Notice.txt) and component license files) | Component licenses permit; package EULA still needs review |
| Sirenix Odin Inspector | `Assets/Plugins/Sirenix` | Commercial Unity Asset Store license | **No** — remove or require users to install their own licensed copy |
| DOTween (Demigiant) | `Assets/Plugins/Demigiant/DOTween` | Demigiant DOTween license | Review — do not redistribute until confirmed |
| ParrelSync | `Assets/ParrelSync` | MIT, per [package.json](Assets/ParrelSync/package.json) | Yes, with notice |
| Unity packages | [Packages/manifest.json](Packages/manifest.json), `Packages/packages-lock.json` | Unity Companion License / package terms | Package-manager dependency; follow Unity terms |
| Unity engine modules | `com.unity.modules.*` | Unity Companion License | Follow Unity terms |

## 2. Upstream code and assets

- Repository: <https://github.com/RanZelong/Contra-Unity>
- Commit: `b8a4430c3ea007101971aaf4443c1366ccc33d4a`
- Declared license: GPL-3.0; a verbatim copy is stored at
  [Assets/ThirdParty/ContraUnity/LICENSE](Assets/ThirdParty/ContraUnity/LICENSE).
- Imported: 2026-08-13; original paths and `.meta` GUIDs were retained so
  scenes, prefabs, animation controllers, ScriptableObjects and Addressables
  keep resolving.
- Current build scope: `internal-reference`.
- Detailed mapping:
  [Assets/ThirdParty/ContraUnity/UPSTREAM.md](Assets/ThirdParty/ContraUnity/UPSTREAM.md).
- Asset policy:
  [docs/assets/README.md](docs/assets/README.md).

The upstream repository's GPL-3.0 declaration does not automatically clear the
Contra name, characters, art, music or other third-party rights. Treat the
current art/audio as internal reference only.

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

For a public release, either remove Mirror (the single-player game does not need
it) or document Asset Store EULA compliance and keep every component notice.

## 4. Sirenix Odin Inspector

`Assets/Plugins/Sirenix` contains Odin Inspector assemblies and editor tooling.
This is a paid Unity Asset Store product and **must not be redistributed** in a
public repository or build. Remove it, replace it with an open alternative, or
require contributors to install their own licensed copy.

## 5. DOTween

`Assets/Plugins/Demigiant/DOTween` is Demigiant DOTween. See
[the bundled readme](Assets/Plugins/Demigiant/DOTween/readme.txt) and the license
link it provides. Confirm redistribution terms before publishing; the current
repository is internal-only.

## 6. ParrelSync

`Assets/ParrelSync` is ParrelSync 1.5.2, MIT, per
[package.json](Assets/ParrelSync/package.json). It is an editor-only multiplayer
testing utility and may be removable for a single-player public build.

## 7. Unity packages

Package versions are pinned in [Packages/manifest.json](Packages/manifest.json)
and `Packages/packages-lock.json` for Unity 2021.3.19f1. They are fetched by
Unity Package Manager, not vendored in this repository. Public distributions must
follow Unity's package licenses and terms.

## 8. Before public release

- [ ] Remove or replace all `internal-reference` assets.
- [ ] Remove Sirenix Odin Inspector from the public tree/build.
- [ ] Resolve DOTween redistribution.
- [ ] Remove Mirror or document its Asset Store EULA compliance.
- [ ] Add root `LICENSE` after the license decision.
- [ ] Keep this file, `docs/provenance.md`, and `docs/assets/README.md` in sync.
