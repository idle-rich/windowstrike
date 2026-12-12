# Changelog

All notable changes to this project are documented in this file.

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project intends to use [Semantic Versioning](https://semver.org/).

## [Unreleased]

### Added

- `scripts/build-local.sh` for local macOS/Windows builds and optional release upload.
- Clean public import at `idle-rich/windowstrike-open`.
- KONAMI asset license notice (`LICENSE-ASSETS.md`), licensee 王杨不劳,
  2025-01-01 through 2029-12-31.
- GPL-3.0 code license and asset carve-out notice.
- Open-source readiness checklist.
- Third-party notices and provenance baseline.
- Privacy and security policies.
- Contribution, support and community files.

### Changed

- Added a 6-frame jump buffer, 5-frame coyote time, and 60 Hz fixed physics
  for more reliable desktop jump input.
- Removed Odin Inspector and ParrelSync from the public tree.
- GitHub Actions now invokes the local Unity CLI directly on the self-hosted
  `windowstrike-macos` runner.
- GameCI/Docker is no longer used by the build workflow.
- Hosted tag/push builds are disabled while the Actions budget is $0; use the
  local build script or the self-hosted workflow.
- macOS signing is optional for manual development builds.
- macOS and Windows builds run as independent CI jobs.

## [1.0.0] - 2026-12-09

### Added

- Desktop overlay prototype with real window top edges as platforms.
- Single-player desktop modes and local session flow.
- Core window/platform rules and EditMode tests.
- macOS CoreGraphics and Windows Win32/DWM desktop adapters.
- CI build, ad-hoc macOS signing, and private GitHub Release pipeline.

### Fixed

- Unity Library cache reuse across code changes.
- Release publishing uses `GH_REPO` without a checkout.
- Runner disk-space exhaustion during Unity package import.
