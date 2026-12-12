#!/usr/bin/env bash
# Read-only: compare a pair of existing, certificate-signed release builds.
set -euo pipefail

if [[ $# != 2 ]]; then
  echo "Usage: bash scripts/verify-macos-update.sh OLD.app NEW.app" >&2
  exit 2
fi

check_update() {
  local from="$1" to="$2" requirement
  /usr/bin/codesign --verify --deep --strict --all-architectures "$from"
  # Ad-hoc signatures can contain a custom identifier-only requirement. Never
  # trust such a requirement as proof of continuity between publishers.
  if ! /usr/bin/codesign --display --verbose=2 "$from" 2>&1 | grep -q '^Authority='; then
    echo "Not certificate-signed: $from" >&2
    exit 1
  fi
  requirement=$(/usr/bin/codesign --display -r- "$from" 2>&1 | sed -n 's/^designated => //p')
  if [[ -z "$requirement" || "$requirement" != *'identifier "dev.windowstrike.prototype"'* ]]; then
    echo "Missing WindowStrike designated requirement: $from" >&2
    exit 1
  fi
  /usr/bin/codesign --verify --all-architectures -R "=$requirement" "$to"
}

check_update "$1" "$2"
check_update "$2" "$1"
echo "Compatible signing requirements."
