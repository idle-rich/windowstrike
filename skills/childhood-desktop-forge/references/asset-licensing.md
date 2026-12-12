# Asset gate

Use original procedural shapes for the first interaction. For imported images,
audio, fonts or other media, stage the intended files outside the Unity project
and inspect the source's actual terms. A gameplay reference supplies design
evidence only. Keep a neutral original title and art direction.

Use `scripts/audit_assets.py --help` and its allowlist as the project policy.
Generate a manifest skeleton in a new path with `--manifest-template`. Fill
each relative path, source, author, URL, license identifier, license file and
modified status from evidence. Keep notices and attribution with the project.
Audit staging before importing. Repeat on the actual project media directory
with the same relative paths, from the skill directory:

```sh
python3 -I scripts/audit_assets.py --assets "$MEDIA" --manifest "$MANIFEST" --out "$PROJECT" --strict
python3 -I scripts/audit_assets.py --assets "$MEDIA" --manifest "$MANIFEST" --out "$PROJECT" --strict --check
```

A pass checks file coverage and recorded hashes, not rights ownership. Inspect
formats outside the scanner's extension list manually. Document procedural-only
art explicitly when there are no media files. Keep LICENSE, complete NOTICE,
retain LICENSES/, ASSET-LICENSES.md and provenance.json for distribution.

Replace unknown or rejected files with cleared alternatives. Keep unverified
user-provided material out of version control and distributable builds. For
a documented custom grant, verify the exact files and intended use, then use
`LicenseRef-*`, a nonempty `license_file` and `--allow-license-ref` on both runs.
Report unresolved items by path. For an audit-only request, use read-only
`--check` against existing records or a temporary output directory.
