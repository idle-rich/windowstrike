# Asset licensing gate

The generated project includes WindowStrike Core/Runtime, so the combined work
is distributed under **GPL-3.0**. Every asset must be compatible with that
baseline, or it cannot ship.

This is an engineering checklist, not legal advice. When a license is ambiguous,
stop and report the file; do not guess.

## Allowlist

| SPDX identifier | Use | Obligation |
| --- | --- | --- |
| `CC0-1.0` | Default for art, audio, fonts | None |
| `CC-BY-4.0`, `CC-BY-3.0` | Art, audio, fonts | Credit author, link license, note changes |
| `CC-BY-SA-4.0` | Art, audio | Credit, link, share adaptations under CC-BY-SA-4.0; one-way compatible with GPL-3.0 |
| `OFL-1.1` | Fonts | Keep the OFL text; respect reserved font names |
| `MIT`, `BSD-3-Clause`, `ISC`, `Apache-2.0`, `Unlicense` | Code, tools, small utilities | Keep copyright and license notices |
| `GPL-3.0-only`, `GPL-3.0-or-later` | Code and art from GPL-3.0 projects | Keep source, license and notices |
| `LGPL-3.0-only`, `LGPL-3.0-or-later` | Libraries only | Keep notices; allow relinking |
| `GPL-2.0-or-later` | Code and art | Take it under GPL-3.0 and keep notices |

`CC-BY-SA-3.0` is not on the allowlist: it lacks the one-way compatibility
declaration that 4.0 has. Prefer a 4.0 pack or a CC0 replacement.

## Reject

| License / signal | Why |
| --- | --- |
| `GPL-2.0-only` | Incompatible with GPL-3.0 without explicit "or later" |
| `CC-BY-NC-*`, `CC-BY-NC-SA-*` | Non-commercial restriction |
| `CC-BY-ND-*` | No-derivatives restriction |
| No `LICENSE`, no per-file license, "all rights reserved" | Default copyright; not open source |
| "Free for personal use", "no redistribution" | Cannot ship |
| ROM rips, sprite sheets from a commercial game, extracted audio | Copyrighted; not a license |
| Paid Asset Store / marketplace files without a receipt covering redistribution | EULA normally forbids redistribution |
| AI-generated images/audio with no model, provider, date or terms | Provenance cannot be verified |
| `zzhtl/baogames` code or assets | No project LICENSE; rights chain incomplete |

A repository being public does not make it open source. A license file at the
root covers what the license says it covers; it does not automatically cover
third-party assets committed beside it.

## Source catalog

Prefer one pack with a clear root license and a manifest. Mixed packs need
per-file review.

| Source | Typical license | Notes |
| --- | --- | --- |
| [Kenney](https://kenney.nl/assets) | CC0-1.0 | Default source for platformer, tank, top-down shooter, space shooter, puzzle, UI and audio packs |
| [OpenGameArt](https://opengameart.org) | CC0 / CC-BY / CC-BY-SA | Check the license block on each submission, not the site header |
| [itch.io free assets](https://itch.io/game-assets/free) | Mixed | Check the page's license; many packs forbid redistribution |
| [Freesound](https://freesound.org) | CC0 / CC-BY | Check each sound; filter out NC |
| [Google Fonts](https://fonts.google.com) | OFL-1.1 | Keep the OFL text |
| [SuperTux](https://github.com/SuperTux/supertux) | GPL-3.0 code; art per file | Verify each `data/` asset; many are CC-BY-SA |
| [Bombermaaan](https://github.com/talregev/Bombermaaan) | GPL-3.0 | Verify art and audio per file |
| [Bomberclone](https://github.com/afuturae/bomberclone) | GPL-3.0 | Verify art and audio per file |
| [C-Dogs SDL](https://github.com/cxong/cdogs-sdl) | GPL-2.0-only | Reference only; do not copy into a GPL-3.0 build |
| [OpenTyrian](https://github.com/opentyrian/opentyrian) | GPL-2.0-only | Reference only; original Tyrian art rights need separate confirmation |

Do not use original **Super Mario**, **Battle City**, **Jackal**, **Contra**,
**Bomberman**, **Puzzle Bobble** or **Tyrian** art, names, music, levels or UI.
A redraw that keeps a recognizable character, logo or trade dress is still
derivative.

## Discovery procedure

1. Pick the recipe's default pack from the catalog. Prefer CC0 so attribution
   and share-alike questions disappear.
2. Verify the license at the narrowest scope available: the individual file's
   metadata, then the directory's `LICENSE`, then the repository root. Record
   the URL, commit hash and access date.
3. Download only the files the slice uses. Keep the upstream license text under
   `LICENSES/<source>/LICENSE.txt`.
4. Record every modification (crop, resize, palette, rename) in the manifest.
5. If a file has no license, replace it. Never infer a license from the pack's
   README or from the fact that the author shared it.

## Manifest

`asset-manifest.json` is authoritative. `defaults` apply by longest path prefix;
`assets` override them for one file.

```json
{
  "defaults": [
    {
      "path": "kenney/",
      "source": "Kenney Platformer Pack",
      "url": "https://kenney.nl/assets/platformer-pack",
      "author": "Kenney",
      "license": "CC0-1.0",
      "modified": true
    }
  ],
  "assets": [
    {
      "path": "kenney/player.png",
      "source": "Kenney Platformer Pack",
      "url": "https://kenney.nl/assets/platformer-pack",
      "author": "Kenney",
      "license": "CC0-1.0",
      "modified": true
    }
  ]
}
```

Resolution order:

1. Exact `assets` entry.
2. Longest matching `defaults` path prefix.
3. Sidecar license next to the file: `player.png.license`, `player.license`,
   `player.png.LICENSE.txt`.
4. Nearest `LICENSE`, `LICENSE.txt`, `LICENSE.md`, `COPYING` or `OFL.txt` inside
   the asset root. This is convenience evidence, not a substitute for a
   manifest; `--strict` rejects it.

Steps 3 and 4 supply a license, not a source. The audit still fails when the
manifest has no `source` for the file, because an attribution table without a
source cannot be audited. Add a `defaults` entry with the pack name and URL,
then let the sidecar or directory file supply the license.

The audit prints the evidence used for every file. A directory-level license is
convenience evidence: confirm it actually covers the media, not just the code.

## Run the gate

```bash
python3 -I <skill-dir>/scripts/audit_assets.py \
  --assets Assets/Forge/Assets \
  --manifest Assets/Forge/Assets/asset-manifest.json \
  --out .
```

Outputs:

- `ASSET-LICENSES.md` — human-readable attribution table.
- `provenance.json` — path, SHA-256, size, license, source, author, URL,
  evidence and modification flag for every file.

Exit codes: `0` clean, `1` unknown/rejected asset, `2` `--check` found stale
outputs. Use `--check` in CI to fail when the manifest and files drift.

Generate a starting manifest for a new asset drop:

```bash
python3 -I <skill-dir>/scripts/audit_assets.py \
  --assets <asset-dir> \
  --manifest-template <asset-dir>/asset-manifest.json
```

Then fill every blank `license` and `source` field. Do not treat the template as
approval.

## GPL compatibility

- The generated project is GPL-3.0 because it links WindowStrike code.
- CC0, CC-BY, CC-BY-SA-4.0, MIT, BSD, ISC, Apache-2.0, Unlicense, GPL-3.0 and
  LGPL-3.0 are compatible with GPL-3.0.
- OFL-1.1 fonts can ship beside the GPL-3.0 code as separate font files; keep
  the OFL text and the reserved-font-name rules.
- `GPL-2.0-or-later` may be taken under GPL-3.0. `GPL-2.0-only` may not.
- NC and ND assets cannot be combined with a GPL-3.0 build.
- CC-BY-SA-4.0 adaptations must stay CC-BY-SA-4.0; keep the attribution and the
  license text even though the code is GPL-3.0.
- Keep `LICENSES/` and `ASSET-LICENSES.md` in the shipped source and binary
  packages.

## Written licenses

A signed or written license that is not on the allowlist can be recorded as a
`LicenseRef-*` entry:

```json
{
  "path": "licensed/hero.png",
  "source": "Publisher asset grant",
  "url": "https://example.invalid/terms",
  "author": "Publisher",
  "license": "LicenseRef-Publisher-Grant-2026",
  "license_file": "LICENSES/publisher-grant-summary.md",
  "modified": true
}
```

Run the audit with `--allow-license-ref`. The `license_file` must exist and be
non-empty. The grant must cover the exact assets, term, territory, modification
and redistribution you need. Keep the agreement or a summary in `LICENSES/`;
record the reference in provenance, not confidential terms.

This path is for a documented grant, not for "the author said it was okay" or
for an unknown license. If the grant is narrower than the build's distribution,
use private mode instead.

## Private mode

If the user supplies assets that fail the gate and accepts a local-only build:

1. Write `PRIVATE_ASSETS.md` listing each file, why it failed, and the user's
   instruction.
2. Add the asset directory to `.gitignore`; never commit it.
3. Build locally; do not create a release, upload an artifact, or publish a
   build.
4. Keep the public build on the cleared pack. The private build and the public
   build are separate outputs, not two configurations of one release.

Original-IP assets remain copyright-protected even when the user says they will
not share them. "Not sharing" is not a license; private mode only limits
distribution, it does not make the build publishable.
