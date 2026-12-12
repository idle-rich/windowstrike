# Privacy

WindowStrike is a desktop-overlay game. It reads window geometry and limited
focus metadata; it does not read window contents.

## What it reads

### macOS

- Window list metadata: window ID, owner process ID, layer, alpha, bounds.
- Optional Accessibility metadata when permission is granted: focused element
  role, subrole, and whether the selected-text range is settable. This is used
  only to decide whether to pause for text input.
- Action keys: `A/D/W/S/J/K`, `Esc`, `Control+Option+R`.
- While the app is focused, macOS key-state fallback for `F8/F9/F10`,
  simulator `P`, and result dialog `R` and Return/keypad Enter. These keys
  are not registered as global shortcuts.
- No window titles, text values, selections, screenshots, file contents, or key
  history.

### Windows

- Win32/DWM metadata: window handle, process ID, extended frame bounds, cloaked
  state, window style/ex-style, window class name (used only to exclude system
  surfaces).
- Foreground window/thread and focused control class name for the optional
  text-input pause.
- Action keys: `A/D/W/S/J/K`, `Esc`, `Control+Alt+R`.
- No window titles, text values, selections, screenshots, file contents, or key
  history.

## What it stores

- Local Unity logs: window counts, capture mode, hook statistics, pause/resume
  reasons, and errors.
- No telemetry, analytics, accounts, or uploads.
- Logs do not contain window titles, text, or file contents.

## Permissions

- **macOS Accessibility**: optional. Used only for editable-text focus
  detection. If denied, the game still runs; use `Esc` to pause.
- **macOS Screen Recording**: not requested for the metadata above.
- **Windows**: no special permission. The overlay is topmost; background key
  polling may be flagged by security software.

## Controls

- `Esc`: pause/resume.
- `F8`: switch real desktop / simulator.
- `F9`: toggle mouse passthrough.
- Accessibility permission can be denied; manual pause still works.

## Third parties

- The game code does not embed a third-party analytics or telemetry SDK.
- Third-party code and assets are listed in
  [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

## Changes

Update this file whenever window capture, focus detection, key polling, logging,
or network behavior changes.
