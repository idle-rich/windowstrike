# Security Policy

## Supported versions

WindowStrike is an internal learning prototype. Security fixes target the
`main` branch; there are no LTS branches.

## Reporting a vulnerability

Please use GitHub's private vulnerability reporting on the **Security** tab. Do
not open a public issue containing exploit details.

Include:

- affected commit/tag and platform;
- steps to reproduce;
- impact;
- relevant logs with personal data removed.

## Scope

In scope:

- transparent, topmost, click-through overlay behavior;
- window enumeration and CoreGraphics/DWM geometry handling;
- global key polling, hotkeys, and text-focus pause;
- macOS Accessibility permission handling;
- release artifacts, CI secrets, and supply chain;
- privacy behavior described in [PRIVACY.md](PRIVACY.md).

Out of scope:

- vulnerabilities in third-party applications;
- issues that require a compromised OS account;
- assets used under the separate KONAMI license; see
  [LICENSE-ASSETS.md](LICENSE-ASSETS.md).

## Known limitations

- macOS builds are ad-hoc signed, not notarized.
- Windows 11 real-machine validation is incomplete.
- Multi-monitor and cross-screen windows are out of scope for P0.
- Third-party code/assets are not security-reviewed; see
  [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

## Self-hosted runner security

Release builds run on the self-hosted macOS runner `windowstrike-mac`, which can
access the local Unity license and the runner user's filesystem. Never route
pull requests, fork code, or other untrusted triggers to it. See the
[self-hosted runner security model](docs/self-hosted-runner.md) for setup,
registration token rotation, and the removal procedure.

## Handling

- Best-effort response; no bug bounty.
- Do not include personal data, window titles, screenshots, or text in reports.
- We may ask for a minimal reproduction using synthetic windows.

## See also

- [PRIVACY.md](PRIVACY.md)
- [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)
- [Open-source readiness checklist](docs/plans/open-source-readiness.md)
