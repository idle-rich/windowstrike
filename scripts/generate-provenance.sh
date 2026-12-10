#!/usr/bin/env bash
# Generate provenance.json at the repository root from `git ls-files`.
#
# The manifest is deterministic: generated_at is a fixed placeholder so that
# repeated runs over the same tree produce byte-identical output.
#
# Usage:
#   scripts/generate-provenance.sh           # write provenance.json
#   scripts/generate-provenance.sh --check   # exit nonzero if stale/missing
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
MODE="write"

usage() {
  cat <<'EOF'
Usage: scripts/generate-provenance.sh [--check]

  (no option)  Regenerate provenance.json at the repository root.
  --check      Exit nonzero if provenance.json is missing or stale.
  -h, --help   Show this help.
EOF
}

while [[ $# -gt 0 ]]; do
  case "$1" in
    --check)
      MODE="check"
      shift
      ;;
    -h|--help)
      usage
      exit 0
      ;;
    *)
      echo "Unknown option: $1" >&2
      usage >&2
      exit 2
      ;;
  esac
done

PYTHON="${PYTHON:-python3}"
command -v "$PYTHON" >/dev/null 2>&1 || {
  echo "error: $PYTHON is required to generate provenance.json" >&2
  exit 2
}

# -I keeps the interpreter isolated from the current directory and PYTHONPATH.
exec "$PYTHON" -I - "$ROOT" "$MODE" <<'PY'
import json
import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(sys.argv[1]).resolve()
MODE = sys.argv[2] if len(sys.argv) > 2 else "write"
OUTPUT = REPO_ROOT / "provenance.json"

SCHEMA_VERSION = "1.0"
GENERATED_AT = "2026-12-09"  # fixed placeholder: keeps output deterministic
UPSTREAM_REPO = "https://github.com/RanZelong/Contra-Unity"
UPSTREAM_COMMIT = "b8a4430c3ea007101971aaf4443c1366ccc33d4a"
MIRROR_REPO = "https://github.com/MirrorNetworking/Mirror"
DOTWEEN_REPO = "https://github.com/Demigiant/dotween"

# Files known to be modified after the upstream import; see UPSTREAM.md.
KNOWN_MODIFIED = {
    "Assets/Data/Script/Game/Player.cs",
    "Assets/Data/Script/Game/GameManager.cs",
    "Assets/Data/Script/UI/TitleUI.cs",
    "Assets/Data/Script/AI/FlyAmmoBox.cs",
    "Assets/Data/Script/Modules/Utility/Flag/FLag.cs",
    "ProjectSettings/ProjectVersion.txt",
}

# Project-owned files at the repository root.
ORIGINAL_ROOT_FILES = {
    "README.md",
    "PRIVACY.md",
    "SECURITY.md",
    "CONTRIBUTING.md",
    "CODE_OF_CONDUCT.md",
    "SUPPORT.md",
    "CHANGELOG.md",
    "LICENSE",
    "LICENSE-ASSETS.md",
    "NOTICE",
    "THIRD_PARTY_NOTICES.md",
    ".editorconfig",
    ".gitattributes",
    ".gitignore",
}


def strip_meta(path):
    """Drop a trailing .meta so folder metadata matches its folder rule."""
    return path[:-5] if path.endswith(".meta") else path


def under(path, prefix):
    """True when path is prefix itself or lives under prefix/ (meta-aware)."""
    candidate = strip_meta(path)
    return candidate == prefix or candidate.startswith(prefix + "/")


def original_entry(path):
    return {
        "source_repository": "original",
        "source_commit": "original",
        "source_path": "original",
        "license": "GPL-3.0 code / KONAMI licensed assets where applicable",
        "build_scope": "production-cleared",
    }


def upstream_entry(path, license_text, scope):
    return {
        "source_repository": UPSTREAM_REPO,
        "source_commit": UPSTREAM_COMMIT,
        "source_path": path,
        "license": license_text,
        "build_scope": scope,
    }


def classify(path):
    if under(path, "Assets/ThirdParty/ContraUnity"):
        return upstream_entry(path, "GPL-3.0", "licensed")
    if under(path, "Assets/Data") or under(path, "Assets/Scenes"):
        return upstream_entry(path, "GPL-3.0 code / KONAMI licensed assets", "licensed")
    if under(path, "Assets/Mirror"):
        return {
            "source_repository": MIRROR_REPO,
            "source_commit": "n/a",
            "source_path": path,
            "license": "Mirror MIT components / Unity Asset Store EULA",
            "build_scope": "third-party-runtime",
        }
    if under(path, "Assets/Plugins/Demigiant"):
        return {
            "source_repository": DOTWEEN_REPO,
            "source_commit": "n/a",
            "source_path": path,
            "license": "Demigiant DOTween license",
            "build_scope": "third-party-runtime",
        }
    if under(path, "Assets/WindowStrike"):
        return original_entry(path)
    if path in ORIGINAL_ROOT_FILES:
        return original_entry(path)
    if under(path, "docs") or under(path, "Tests") or under(path, ".github"):
        return original_entry(path)
    if under(path, "Packages") or under(path, "ProjectSettings"):
        return {
            "source_repository": "upstream/package-manager",
            "source_commit": "n/a",
            "source_path": path,
            "license": "Unity package terms / GPL-3.0 where applicable",
            "build_scope": "third-party-runtime",
        }
    # Anything else under Assets/ came in with the upstream Unity snapshot.
    if under(path, "Assets"):
        return upstream_entry(path, "GPL-3.0 code / KONAMI licensed assets", "licensed")
    # Remaining paths (scripts/, etc.) are project-owned.
    return original_entry(path)


def build_document():
    try:
        result = subprocess.run(
            ["git", "-C", str(REPO_ROOT), "ls-files", "-z"],
            check=True,
            stdout=subprocess.PIPE,
            stderr=subprocess.PIPE,
        )
    except (OSError, subprocess.CalledProcessError) as exc:
        detail = ""
        if isinstance(exc, subprocess.CalledProcessError) and exc.stderr:
            detail = exc.stderr.decode("utf-8", "replace").strip()
        sys.stderr.write("error: unable to run `git ls-files`" + (f": {detail}" if detail else "") + "\n")
        sys.exit(2)

    raw = result.stdout.decode("utf-8", "surrogateescape")
    paths = sorted(p for p in raw.split("\0") if p)

    entries = []
    for path in paths:
        if path == "provenance.json":
            continue
        entry = {"path": path}
        entry.update(classify(path))
        entry["modified"] = path in KNOWN_MODIFIED
        entries.append(entry)

    document = {
        "schema_version": SCHEMA_VERSION,
        "generated_at": GENERATED_AT,
        "source_repository": UPSTREAM_REPO,
        "source_commit": UPSTREAM_COMMIT,
        "entries": entries,
    }
    text = json.dumps(document, indent=2, ensure_ascii=False) + "\n"
    return document, text


def report_stale(existing_text, expected_text, expected_entries):
    sys.stderr.write("provenance.json is stale; run scripts/generate-provenance.sh\n")
    try:
        existing = json.loads(existing_text)
        old_paths = [e.get("path") for e in existing.get("entries", []) if isinstance(e, dict)]
    except json.JSONDecodeError:
        old_paths = []
    old_set = set(old_paths)
    new_set = {e["path"] for e in expected_entries}
    added = sorted(new_set - old_set)
    removed = sorted(old_set - new_set)
    if added:
        sys.stderr.write("  added paths: " + ", ".join(added[:5]) + (" ..." if len(added) > 5 else "") + "\n")
    if removed:
        sys.stderr.write("  removed paths: " + ", ".join(removed[:5]) + (" ..." if len(removed) > 5 else "") + "\n")
    if not added and not removed:
        sys.stderr.write("  entry metadata differs from git ls-files output\n")


def main():
    if MODE not in ("write", "check"):
        sys.stderr.write(f"error: unknown mode: {MODE}\n")
        return 2

    document, text = build_document()
    entries = document["entries"]

    if MODE == "check":
        if not OUTPUT.exists():
            sys.stderr.write("provenance.json is missing; run scripts/generate-provenance.sh\n")
            return 1
        existing_text = OUTPUT.read_text(encoding="utf-8")
        if existing_text == text:
            print(f"provenance.json is up to date ({len(entries)} entries).")
            return 0
        report_stale(existing_text, text, entries)
        return 1

    OUTPUT.write_text(text, encoding="utf-8")
    print(f"Wrote {OUTPUT} ({len(entries)} entries).")
    return 0


if __name__ == "__main__":
    sys.exit(main())
PY
