#!/usr/bin/env python3
"""License gate and provenance generator for childhood-desktop-forge.

Usage:
  python3 -I audit_assets.py --assets <dir> --manifest <file> --out <dir>
  python3 -I audit_assets.py --assets <dir> --manifest <file> --out <dir> --check
  python3 -I audit_assets.py --assets <dir> --manifest-template <file>

The manifest is authoritative. A file may also carry a sidecar license
(<name>.license) or sit under a directory with a LICENSE/COPYING/OFL.txt.
Directory-level evidence is accepted by default and rejected with --strict.
"""

from __future__ import annotations

import argparse
import fnmatch
import hashlib
import json
import os
import re
import sys
from dataclasses import dataclass, replace
from pathlib import Path
from typing import Dict, Iterable, List, Optional, Sequence, Tuple

MEDIA_EXTENSIONS = {
    ".png",
    ".jpg",
    ".jpeg",
    ".gif",
    ".bmp",
    ".tga",
    ".psd",
    ".svg",
    ".wav",
    ".ogg",
    ".mp3",
    ".flac",
    ".aiff",
    ".aif",
    ".ttf",
    ".otf",
    ".woff",
    ".woff2",
}

SKIP_DIRS = {
    ".git",
    ".svn",
    ".hg",
    ".idea",
    ".vscode",
    "__pycache__",
    "Library",
    "Temp",
    "Obj",
    "obj",
    "Build",
    "Builds",
    "Logs",
    "UserSettings",
    "node_modules",
}

LICENSE_FILE_NAMES = (
    "LICENSE",
    "LICENSE.txt",
    "LICENSE.md",
    "License",
    "License.txt",
    "License.md",
    "license",
    "license.txt",
    "license.md",
    "COPYING",
    "COPYING.txt",
    "OFL.txt",
    "OFL.md",
    "Ofl.txt",
)

SIDECAR_SUFFIXES = (
    ".license",
    ".LICENSE",
    ".license.txt",
    ".LICENSE.txt",
)

# Canonical identifiers accepted for a GPL-3.0 project.
ALLOWED = {
    "CC0-1.0",
    "CC-BY-4.0",
    "CC-BY-3.0",
    "CC-BY-SA-4.0",
    "OFL-1.1",
    "MIT",
    "BSD-3-Clause",
    "ISC",
    "Apache-2.0",
    "Unlicense",
    "GPL-3.0-only",
    "GPL-3.0-or-later",
    "LGPL-3.0-only",
    "LGPL-3.0-or-later",
    "GPL-2.0-or-later",
}

REJECTED = {
    "CC-BY-NC-4.0",
    "CC-BY-NC-SA-4.0",
    "CC-BY-NC-ND-4.0",
    "CC-BY-ND-4.0",
    "CC-BY-SA-3.0",
    "GPL-2.0-only",
}

EXACT = {
    "cc0": "CC0-1.0",
    "cc0-1.0": "CC0-1.0",
    "cc0 1.0": "CC0-1.0",
    "cc-by-3.0": "CC-BY-3.0",
    "cc by 3.0": "CC-BY-3.0",
    "cc-by-4.0": "CC-BY-4.0",
    "cc by 4.0": "CC-BY-4.0",
    "cc-by-sa-4.0": "CC-BY-SA-4.0",
    "cc by-sa 4.0": "CC-BY-SA-4.0",
    "cc-by-nc-4.0": "CC-BY-NC-4.0",
    "cc-by-nd-4.0": "CC-BY-ND-4.0",
    "cc-by-nc-sa-4.0": "CC-BY-NC-SA-4.0",
    "cc-by-nc-nd-4.0": "CC-BY-NC-ND-4.0",
    "cc-by-sa-3.0": "CC-BY-SA-3.0",
    "ofl-1.1": "OFL-1.1",
    "ofl 1.1": "OFL-1.1",
    "mit": "MIT",
    "apache-2.0": "Apache-2.0",
    "apache 2.0": "Apache-2.0",
    "bsd-3-clause": "BSD-3-Clause",
    "isc": "ISC",
    "unlicense": "Unlicense",
    "gpl-3.0": "GPL-3.0-only",
    "gpl-3.0-only": "GPL-3.0-only",
    "gpl-3.0-or-later": "GPL-3.0-or-later",
    "gplv3": "GPL-3.0-only",
    "gpl-2.0": "GPL-2.0-only",
    "gpl-2.0-only": "GPL-2.0-only",
    "gpl-2.0-or-later": "GPL-2.0-or-later",
    "gplv2": "GPL-2.0-only",
    "lgpl-3.0": "LGPL-3.0-only",
    "lgpl-3.0-only": "LGPL-3.0-only",
    "lgpl-3.0-or-later": "LGPL-3.0-or-later",
}

# Order matters: specific identifiers before bare families.
SPDX_PATTERNS: Sequence[Tuple[str, str]] = (
    (r"\bCC0[-\s]?1\.0\b|\bCC0\b", "CC0-1.0"),
    (r"\bCC[-\s]BY[-\s]SA[-\s]4\.0\b", "CC-BY-SA-4.0"),
    (r"\bCC[-\s]BY[-\s]SA[-\s]3\.0\b", "CC-BY-SA-3.0"),
    (r"\bCC[-\s]BY[-\s]NC[-\s]ND[-\s]4\.0\b", "CC-BY-NC-ND-4.0"),
    (r"\bCC[-\s]BY[-\s]NC[-\s]SA[-\s]4\.0\b", "CC-BY-NC-SA-4.0"),
    (r"\bCC[-\s]BY[-\s]NC[-\s]4\.0\b", "CC-BY-NC-4.0"),
    (r"\bCC[-\s]BY[-\s]ND[-\s]4\.0\b", "CC-BY-ND-4.0"),
    (r"\bCC[-\s]BY[-\s]4\.0\b", "CC-BY-4.0"),
    (r"\bCC[-\s]BY[-\s]3\.0\b", "CC-BY-3.0"),
    (r"\bOFL[-\s]?1\.1\b", "OFL-1.1"),
    (r"\bApache[-\s]?2\.0\b", "Apache-2.0"),
    (r"\bGPL[-\s]?3\.0[-\s]or[-\s]later\b", "GPL-3.0-or-later"),
    (r"\bGPL[-\s]?3\.0[-\s]only\b", "GPL-3.0-only"),
    (r"\bGPL[-\s]?3\.0\b", "GPL-3.0-only"),
    (r"\bGPL[-\s]?2\.0[-\s]or[-\s]later\b", "GPL-2.0-or-later"),
    (r"\bGPL[-\s]?2\.0[-\s]only\b", "GPL-2.0-only"),
    (r"\bGPL[-\s]?2\.0\b", "GPL-2.0-only"),
    (r"\bLGPL[-\s]?3\.0[-\s]or[-\s]later\b", "LGPL-3.0-or-later"),
    (r"\bLGPL[-\s]?3\.0\b", "LGPL-3.0-only"),
    (r"\bBSD[-\s]3[-\s]Clause\b", "BSD-3-Clause"),
    (r"\bISC\b", "ISC"),
    (r"\bUnlicense\b", "Unlicense"),
    (r"\bMIT\b", "MIT"),
)

PROSE_PATTERNS: Sequence[Tuple[str, str]] = (
    (r"creative commons attribution[-\s]sharealike 4\.0", "CC-BY-SA-4.0"),
    (r"creative commons attribution[-\s]noncommercial[-\s]sharealike", "CC-BY-NC-SA-4.0"),
    (r"creative commons attribution[-\s]noncommercial[-\s]noderivatives", "CC-BY-NC-ND-4.0"),
    (r"creative commons attribution[-\s]noncommercial", "CC-BY-NC-4.0"),
    (r"creative commons attribution[-\s]noderivatives", "CC-BY-ND-4.0"),
    (r"creative commons attribution 4\.0", "CC-BY-4.0"),
    (r"creative commons attribution 3\.0", "CC-BY-3.0"),
    (r"creative commons zero|cc0 1\.0 universal", "CC0-1.0"),
    (r"gnu general public license\s+version 3", "GPL-3.0-only"),
    (r"gnu lesser general public license\s+version 3", "LGPL-3.0-only"),
    (r"gnu general public license\s+version 2", "GPL-2.0-only"),
    (r"sil open font license", "OFL-1.1"),
    (r"apache license.*2\.0", "Apache-2.0"),
    (r"permission is hereby granted, free of charge", "MIT"),
)


@dataclass
class Entry:
    path: str
    source: str = ""
    author: str = ""
    url: str = ""
    license: str = ""
    license_file: str = ""
    modified: bool = False
    evidence: str = ""

    def copy(self) -> "Entry":
        return replace(self)


@dataclass
class Asset:
    path: str
    absolute: Path
    bytes: int
    sha256: str
    entry: Entry


def normalize_path(raw: str) -> str:
    value = str(raw).replace("\\", "/").strip()
    while value.startswith("./"):
        value = value[2:]
    value = value.strip("/")
    if not value:
        raise ValueError("empty path")
    if value.startswith("../") or "/../" in value or value == "..":
        raise ValueError(f"path escapes the asset root: {raw}")
    if Path(value).is_absolute():
        raise ValueError(f"absolute path is not allowed: {raw}")
    return value


def canonicalize_license(text: str) -> Optional[str]:
    if not text:
        return None

    raw = text.strip()
    if raw.startswith("LicenseRef-"):
        return raw

    key = re.sub(r"\s+", " ", raw.lower().replace("_", "-"))
    if key in EXACT:
        return EXACT[key]

    if len(raw) > 65536:
        raw = raw[:65536]

    for pattern, spdx in SPDX_PATTERNS:
        if re.search(pattern, raw, re.IGNORECASE):
            return spdx

    compact = re.sub(r"\s+", " ", raw)
    for pattern, spdx in PROSE_PATTERNS:
        if re.search(pattern, compact, re.IGNORECASE):
            return spdx

    return None


def is_allowed(spdx: Optional[str], allow_license_ref: bool = False) -> bool:
    if spdx is None:
        return False
    if spdx.startswith("LicenseRef-"):
        return allow_license_ref
    if spdx in REJECTED:
        return False
    if "NC" in spdx or "ND" in spdx:
        return False
    return spdx in ALLOWED


def read_text(path: Path) -> str:
    try:
        return path.read_text(encoding="utf-8", errors="replace")
    except OSError:
        return ""


def parse_entry(item: Dict[str, object], evidence: str) -> Entry:
    raw_license = str(item.get("license", "") or "")
    return Entry(
        path=normalize_path(str(item.get("path", ""))),
        source=str(item.get("source", "") or ""),
        author=str(item.get("author", "") or ""),
        url=str(item.get("url", "") or ""),
        license=canonicalize_license(raw_license) or "",
        license_file=str(item.get("license_file", "") or ""),
        modified=bool(item.get("modified", False)),
        evidence=evidence,
    )


def parse_manifest_items(
    items: object,
    evidence: str,
) -> List[Entry]:
    if not isinstance(items, list):
        return []

    entries: List[Entry] = []
    for item in items:
        if not isinstance(item, dict) or not item.get("path"):
            print(
                f"warning: skipping manifest entry without a path ({evidence})",
                file=sys.stderr,
            )
            continue
        try:
            entries.append(parse_entry(item, evidence))
        except ValueError as error:
            print(f"warning: skipping invalid manifest entry: {error}", file=sys.stderr)
    return entries


def load_manifest(
    path: Path,
    allow_license_ref: bool = False,
) -> Tuple[List[Entry], List[Entry]]:
    if not path.is_file():
        raise SystemExit(f"manifest not found: {path}")

    try:
        data = json.loads(path.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError) as error:
        raise SystemExit(f"cannot read manifest {path}: {error}")

    if not isinstance(data, dict):
        raise SystemExit(f"manifest must be a JSON object: {path}")

    defaults = parse_manifest_items(
        data.get("defaults", []),
        "manifest-default",
    )
    assets = parse_manifest_items(
        data.get("assets", []),
        "manifest",
    )

    for entry in defaults + assets:
        if entry.license and not is_allowed(entry.license, allow_license_ref):
            print(
                f"warning: manifest license is not allowlisted: "
                f"{entry.path} -> {entry.license}",
                file=sys.stderr,
            )

    return defaults, assets


def matches(relative: str, entry: Entry) -> bool:
    path = entry.path
    if path == relative:
        return True
    if fnmatch.fnmatch(relative, path):
        return True
    prefix = path.rstrip("/") + "/"
    return relative.startswith(prefix)


def find_entry(relative: str, entries: Sequence[Entry]) -> Optional[Entry]:
    candidates = [entry for entry in entries if matches(relative, entry)]
    if not candidates:
        return None
    return max(candidates, key=lambda entry: len(entry.path))


def find_sidecar(file_path: Path) -> Optional[Path]:
    candidates = [file_path.parent / (file_path.name + suffix) for suffix in SIDECAR_SUFFIXES]
    candidates += [
        file_path.parent / (file_path.stem + suffix)
        for suffix in SIDECAR_SUFFIXES
    ]
    for candidate in candidates:
        if candidate.is_file() and candidate != file_path:
            return candidate
    return None


def find_directory_license(file_path: Path, root: Path) -> Optional[Path]:
    current = file_path.parent
    while True:
        for name in LICENSE_FILE_NAMES:
            candidate = current / name
            if candidate.is_file():
                return candidate
        if current == root:
            return None
        if root not in current.parents:
            return None
        current = current.parent


def iter_media(root: Path) -> Iterable[Path]:
    for directory, dirnames, filenames in os.walk(root):
        dirnames[:] = sorted(
            name
            for name in dirnames
            if name not in SKIP_DIRS and not name.startswith(".")
        )
        for name in sorted(filenames):
            path = Path(directory) / name
            if path.suffix.lower() not in MEDIA_EXTENSIONS:
                continue
            if path.is_symlink() or not path.is_file():
                continue
            yield path


def hash_file(path: Path) -> Tuple[int, str]:
    digest = hashlib.sha256()
    size = 0
    with path.open("rb") as handle:
        while True:
            chunk = handle.read(1024 * 1024)
            if not chunk:
                break
            size += len(chunk)
            digest.update(chunk)
    return size, digest.hexdigest()


def resolve_entry(
    relative: str,
    file_path: Path,
    root: Path,
    defaults: Sequence[Entry],
    assets: Sequence[Entry],
    strict: bool,
) -> Entry:
    entry = find_entry(relative, assets)
    if entry is not None:
        entry = entry.copy()
    else:
        default = find_entry(relative, defaults)
        entry = default.copy() if default is not None else Entry(path=relative)

    if entry.license:
        return entry

    sidecar = find_sidecar(file_path)
    if sidecar is not None:
        license_value = canonicalize_license(read_text(sidecar))
        if license_value:
            entry.license = license_value
            entry.evidence = f"sidecar:{sidecar.name}"
            return entry

    if not strict:
        directory_license = find_directory_license(file_path, root)
        if directory_license is not None:
            license_value = canonicalize_license(read_text(directory_license))
            if license_value:
                entry.license = license_value
                entry.evidence = f"directory:{directory_license.relative_to(root)}"
                return entry

    entry.license = ""
    entry.evidence = "unknown"
    return entry


def markdown_escape(value: object) -> str:
    text = str(value if value is not None else "")
    return text.replace("|", "\\|").replace("\n", " ").strip()


def render_markdown(assets: Sequence[Asset], project_license: str) -> str:
    lines = [
        "# Asset licenses",
        "",
        "Generated by `audit_assets.py`. The project code is licensed under "
        f"{project_license}; each asset keeps its own license below.",
        "",
        "| Asset | License | Source | Author | URL | License file | Modified |",
        "| --- | --- | --- | --- | --- | --- | --- |",
    ]
    for asset in assets:
        entry = asset.entry
        lines.append(
            "| {path} | {license} | {source} | {author} | {url} | {license_file} | {modified} |".format(
                path=markdown_escape(asset.path),
                license=markdown_escape(entry.license or "UNKNOWN"),
                source=markdown_escape(entry.source or ""),
                author=markdown_escape(entry.author or ""),
                url=markdown_escape(entry.url or ""),
                license_file=markdown_escape(entry.license_file or ""),
                modified="yes" if entry.modified else "no",
            )
        )
    lines.append("")
    lines.append("Keep the upstream license texts under `LICENSES/`.")
    lines.append("")
    return "\n".join(lines)


def render_provenance(assets: Sequence[Asset], project_license: str) -> str:
    payload = {
        "schema": 1,
        "project_license": project_license,
        "assets": [
            {
                "path": asset.path,
                "sha256": asset.sha256,
                "bytes": asset.bytes,
                "license": asset.entry.license,
                "source": asset.entry.source,
                "author": asset.entry.author,
                "url": asset.entry.url,
                "license_file": asset.entry.license_file,
                "modified": asset.entry.modified,
                "evidence": asset.entry.evidence,
            }
            for asset in assets
        ],
    }
    return json.dumps(payload, indent=2, ensure_ascii=False) + "\n"


def resolve_license_file(
    raw: str,
    assets_root: Path,
    manifest_path: Optional[Path],
    project_root: Path,
) -> Optional[Path]:
    path = Path(raw).expanduser()
    if path.is_absolute():
        candidates = [path]
    else:
        candidates = [
            project_root / path,
            assets_root / path,
            Path.cwd() / path,
        ]
        if manifest_path is not None:
            candidates.insert(0, manifest_path.parent / path)

    seen = set()
    for candidate in candidates:
        resolved = candidate.resolve()
        if resolved in seen:
            continue
        seen.add(resolved)
        if resolved.is_file() and resolved.stat().st_size > 0:
            return resolved
    return None


def write_output(path: Path, content: str) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(content, encoding="utf-8")


def check_output(path: Path, content: str) -> bool:
    if not path.is_file():
        print(f"stale: {path} is missing", file=sys.stderr)
        return False
    if path.read_text(encoding="utf-8") != content:
        print(f"stale: {path} does not match the manifest", file=sys.stderr)
        return False
    return True


def write_manifest_template(
    assets_root: Path,
    manifest_path: Path,
    defaults: Sequence[Entry],
    assets: Sequence[Entry],
) -> int:
    existing: Dict[str, object] = {"defaults": [], "assets": []}
    if manifest_path.is_file():
        try:
            loaded = json.loads(manifest_path.read_text(encoding="utf-8"))
            if isinstance(loaded, dict):
                existing["defaults"] = loaded.get("defaults", [])
                existing["assets"] = loaded.get("assets", [])
        except (OSError, json.JSONDecodeError):
            pass

    known = set()
    for item in existing.get("defaults", []) + existing.get("assets", []):
        if isinstance(item, dict) and item.get("path"):
            try:
                known.add(normalize_path(str(item["path"])))
            except ValueError:
                pass

    added = 0
    created = []
    for path in iter_media(assets_root):
        relative = path.relative_to(assets_root).as_posix()
        if relative in known or find_entry(relative, defaults) or find_entry(relative, assets):
            continue
        created.append(
            {
                "path": relative,
                "source": "",
                "url": "",
                "author": "",
                "license": "",
                "license_file": "",
                "modified": False,
            }
        )
        added += 1

    existing.setdefault("assets", []).extend(created)
    write_output(
        manifest_path,
        json.dumps(existing, indent=2, ensure_ascii=False) + "\n",
    )
    print(f"wrote {manifest_path} ({added} new entries)")
    return 0


def parse_args(argv: Sequence[str]) -> argparse.Namespace:
    parser = argparse.ArgumentParser(
        description=__doc__,
        formatter_class=argparse.RawDescriptionHelpFormatter,
    )
    parser.add_argument("--assets", required=True, help="asset directory to scan")
    parser.add_argument("--manifest", help="asset-manifest.json")
    parser.add_argument("--out", default=".", help="output directory (default: .)")
    parser.add_argument(
        "--project-license",
        default="GPL-3.0",
        help="license of the generated project (default: GPL-3.0)",
    )
    parser.add_argument(
        "--strict",
        action="store_true",
        help="require a manifest entry or sidecar license; reject directory-level evidence",
    )
    parser.add_argument(
        "--allow-license-ref",
        action="store_true",
        help="accept LicenseRef-* entries with a non-empty license_file (written license)",
    )
    parser.add_argument(
        "--check",
        action="store_true",
        help="fail if ASSET-LICENSES.md or provenance.json is stale",
    )
    parser.add_argument(
        "--manifest-template",
        help="write a manifest skeleton for every uncovered media file and exit",
    )
    return parser.parse_args(argv)


def main(argv: Sequence[str]) -> int:
    args = parse_args(argv)
    assets_root = Path(args.assets).expanduser().resolve()
    if not assets_root.is_dir():
        print(f"asset directory not found: {assets_root}", file=sys.stderr)
        return 1

    defaults: List[Entry] = []
    manifest_entries: List[Entry] = []
    manifest_path = Path(args.manifest).expanduser() if args.manifest else None
    if manifest_path is not None:
        defaults, manifest_entries = load_manifest(
            manifest_path,
            args.allow_license_ref,
        )

    if args.manifest_template:
        return write_manifest_template(
            assets_root,
            Path(args.manifest_template).expanduser(),
            defaults,
            manifest_entries,
        )

    scanned: List[Asset] = []
    for path in iter_media(assets_root):
        relative = path.relative_to(assets_root).as_posix()
        entry = resolve_entry(
            relative,
            path,
            assets_root,
            defaults,
            manifest_entries,
            args.strict,
        )
        size, sha256 = hash_file(path)
        scanned.append(
            Asset(
                path=relative,
                absolute=path,
                bytes=size,
                sha256=sha256,
                entry=entry,
            )
        )

    scanned.sort(key=lambda asset: asset.path)
    out_dir = Path(args.out).expanduser().resolve()

    problems: List[str] = []
    for asset in scanned:
        entry = asset.entry
        if not entry.license:
            problems.append(f"{asset.path}: no license found")
            continue

        if entry.license.startswith("LicenseRef-"):
            if not args.allow_license_ref:
                problems.append(
                    f"{asset.path}: custom license {entry.license} requires "
                    "--allow-license-ref"
                )
                continue

            if not entry.license_file:
                problems.append(
                    f"{asset.path}: custom license needs a license_file"
                )
                continue

            license_path = resolve_license_file(
                entry.license_file,
                assets_root,
                manifest_path,
                out_dir,
            )
            if license_path is None:
                problems.append(
                    f"{asset.path}: license_file is missing or empty: "
                    f"{entry.license_file}"
                )
                continue
        elif not is_allowed(entry.license, args.allow_license_ref):
            problems.append(
                f"{asset.path}: rejected license {entry.license}"
            )
            continue

        if not entry.source:
            problems.append(f"{asset.path}: license found but source is empty")

    if not scanned:
        print(f"warning: no media files found under {assets_root}", file=sys.stderr)

    markdown = render_markdown(scanned, args.project_license)
    provenance = render_provenance(scanned, args.project_license)

    markdown_path = out_dir / "ASSET-LICENSES.md"
    provenance_path = out_dir / "provenance.json"

    if args.check:
        ok = check_output(markdown_path, markdown)
        ok = check_output(provenance_path, provenance) and ok
        if problems:
            for problem in problems:
                print(f"error: {problem}", file=sys.stderr)
            return 1
        return 0 if ok else 2

    write_output(markdown_path, markdown)
    write_output(provenance_path, provenance)

    print(f"scanned {len(scanned)} media files under {assets_root}")
    for problem in problems:
        print(f"error: {problem}", file=sys.stderr)
    if problems:
        print(
            f"license gate failed: {len(problems)} file(s) need a source and an "
            f"allowlisted license",
            file=sys.stderr,
        )
        return 1

    print(f"wrote {markdown_path}")
    print(f"wrote {provenance_path}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main(sys.argv[1:]))
