# Platform Support

## Matrix

| Platform | Status | Notes |
| --- | --- | --- |
| macOS (current Space, primary display) | Validated in development | Transparent overlay, window top-edge platforms, action input, optional text-focus pause |
| Windows 11 x64 | Built, **not validated on real hardware** | Transparency, DPI, focus, stability and full acceptance still pending |
| Windows 10 | Not targeted | No guarantee |
| Linux | Not supported | No desktop adapter |
| Multi-monitor | Out of scope for P0 | Primary display only |
| Cross-screen windows | Out of scope for P0 | Windows must be fully inside the primary screen |

## Window eligibility

A window becomes a platform only when it is a normal, visible, top-level window
that is fully inside the primary display and meets the minimum size. System
surfaces, tool windows, click-through windows, minimized, hidden and DWM-cloaked
windows are excluded. The game never reads titles, text, screenshots or file
contents; see [PRIVACY.md](../PRIVACY.md).

## Known limitations

- **Windows 11 validation is incomplete.** Treat the Windows build as a preview.
- **macOS builds are ad-hoc signed, not notarized.** Gatekeeper may require
  right-click → Open or System Settings → Privacy & Security.
- **Text-input detection is best-effort.** Browser and Electron editors may not
  expose a Win32 caret; use `Esc` to pause manually.
- **Accessibility is optional on macOS.** If permission is denied, manual pause
  still works.
- **Multi-monitor and cross-screen windows are out of scope.**
- **Third-party assets are not cleared for public release.** See
  [THIRD_PARTY_NOTICES.md](../THIRD_PARTY_NOTICES.md).

## Reporting platform issues

Use the bug report template and include:

- OS version and display scaling;
- WindowStrike version/tag or commit;
- the app whose window failed to become a platform;
- logs with titles, text, tokens and personal data removed.

Windows acceptance details live in
[docs/plans/windows-validation.md](plans/windows-validation.md).
