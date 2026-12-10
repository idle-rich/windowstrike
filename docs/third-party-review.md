---
id: third-party-review-windowstrike
domain: windowstrike
type: review
title: WindowStrike — Third-Party License Review
created: 2026-12-10
updated: 2026-12-10
status: active
---

# WindowStrike — Third-Party License Review

> **Not legal advice.** This document is a repository inventory and action list.
> It records what is currently in the tree and what still needs review; it does
> not replace the license texts shipped with each component or advice from
> qualified counsel.

Companion documents:

- [Third-Party Notices](../THIRD_PARTY_NOTICES.md)
- [License and asset boundary](licensing.md)
- [Provenance](provenance.md)
- [Asset and third-party policy](assets/README.md)
- [Contra Asset License Notice](../LICENSE-ASSETS.md)

## 1. Current inventory

| Component | Location | Declared license | Tree status |
| --- | --- | --- | --- |
| Mirror asset package | `Assets/Mirror` | Unity Asset Store EULA for the package; bundled components MIT | Vendored, version 89.8.0 |
| Mirror (core) | `Assets/Mirror` | MIT | Present; notice in `Assets/Mirror/Notice.txt` |
| kcp2k | `Assets/Mirror/Transports/KCP/kcp2k` | MIT | Present; license file in place |
| Mono.Cecil | `Assets/Mirror/Plugins/Mono.Cecil` | MIT | Present; license file in place |
| BouncyCastle | `Assets/Mirror/Plugins/BouncyCastle` | MIT-style | Present; `LICENSE.md` in place |
| SimpleWeb | `Assets/Mirror/Transports/SimpleWeb/SimpleWeb` | MIT | Present; license file in place |
| Telepathy | `Assets/Mirror/Transports/Telepathy/Telepathy` | MIT | Present; license file in place |
| DOTween (free edition) | `Assets/Plugins/Demigiant/DOTween` | Demigiant DOTween license | Present; no Pro folder; bundled `readme.txt` only |
| Sirenix Odin Inspector | `Assets/Plugins/Sirenix` | Commercial Unity Asset Store license | **Removed** from the public tree |
| ParrelSync | `Assets/ParrelSync` | MIT | **Removed** from the public tree |
| Unity packages | `Packages/manifest.json`, `Packages/packages-lock.json` | Unity Companion License / package terms | Fetched by Unity Package Manager; not vendored |
| Contra upstream code | `Assets/Data`, `Assets/Scenes`, `ProjectSettings` | GPL-3.0 | Present; see `THIRD_PARTY_NOTICES.md` |
| Contra assets | `Assets/Data`, `Assets/Scenes` | KONAMI license to 王杨不劳 | Present; see `LICENSE-ASSETS.md` |

Notes on the inventory:

- Mirror `Version.txt` reports `89.8.0`. The vendored package includes example
  content with additional third-party license files (for example
  `Assets/Mirror/Examples/Billiards/Table/License.txt`); those notices must
  remain in place if the examples stay in the tree.
- DOTween ships as the free edition: `DOTween.dll`, `DOTween.XML`, `Editor/`,
  and `Modules/` under `Assets/Plugins/Demigiant/DOTween`. There is no
  `DOTween Pro` directory and no Pro-only module in the tree.
- Odin Inspector and ParrelSync are absent: `Assets/Plugins/Sirenix` and
  `Assets/ParrelSync` do not exist. Upstream references were limited to an
  editor-only `using Sirenix.OdinInspector;` and attributes in
  `Assets/Data/Script/Modules/Utility/Flag/FLag.cs`, which were removed.
- Unity packages are pinned in `Packages/manifest.json` and
  `Packages/packages-lock.json` for Unity 2021.3.19f1. The manifest also
  configures the `package.openupm.com` scoped registry for
  `com.chebanovdd.unitymvvmtoolkit`, but no matching dependency is currently
  listed; keep the registry entry only if the package is actually used.

## 2. Status

### Cleared

- [x] Repository code is GPL-3.0 with `LICENSE` and `NOTICE` present.
- [x] Contra assets are covered by a separate KONAMI license summarized in
      `LICENSE-ASSETS.md`; they are not presented as GPL-3.0.
- [x] Mirror component notices are present in `Assets/Mirror/Notice.txt` and
      the per-component license files.
- [x] DOTween free edition is present with its bundled `readme.txt`.
- [x] Odin Inspector and ParrelSync were removed from the public tree.
- [x] No paid Asset Store plugins are vendored as project code.

### Open

- [ ] Mirror's asset-package terms (Unity Asset Store EULA) have not been
      confirmed for public redistribution of the vendored copy.
- [ ] DOTween redistribution terms have not been confirmed in writing for the
      public tree.
- [x] File-level provenance manifest (`provenance.json`) is generated; review pending.
- [ ] Windows 11 real-machine validation and automated release checks are
      incomplete.

## 3. Action items

- [ ] **Mirror:** either remove the vendored `Assets/Mirror` package and
      replace it with the official MIT distribution from the upstream Mirror
      project, or record a written confirmation that the Asset Store EULA
      permits redistribution of this exact version in the public tree. Prefer
      the official MIT package if the EULA cannot be satisfied.
- [ ] **DOTween:** confirm that the Demigiant free-edition license permits
      redistributing the bundled binaries and modules as part of this public
      project; keep `readme.txt` and any license link with the tree.
- [ ] **Notices:** keep `Assets/Mirror/Notice.txt`, the per-component license
      files, the DOTween `readme.txt`, and the Mirror example licenses in the
      public tree. Do not strip or rewrite them.
- [ ] **No paid plugins:** do not add Odin Inspector, DOTween Pro, ParrelSync,
      or any other non-redistributable Asset Store plugin to the public
      repository. Contributors who need them must install their own licensed
      copies.
- [ ] **Unity packages:** follow Unity's package terms; re-check the pinned
      versions and the unused `com.chebanovdd.unitymvvmtoolkit` registry entry
      when dependencies change.
- [ ] **Provenance:** review the generated file-level manifest (`provenance.json`),
      then close the corresponding item in `THIRD_PARTY_NOTICES.md`.
