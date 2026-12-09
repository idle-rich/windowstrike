# FAQ

### What does WindowStrike read from my desktop?

Window IDs, process IDs, layer/alpha/bounds, window class name on Windows, and
limited focus metadata. It does not read window titles, text, selections,
screenshots or file contents. See [PRIVACY.md](../PRIVACY.md).

### Does it need Accessibility or Screen Recording on macOS?

Accessibility is optional and is used only to detect editable text focus. If you
decline it, use `Esc` to pause manually. The metadata above does not require
Screen Recording.

### Why does typing pause the game?

When Accessibility is granted and the focused control is editable, WindowStrike
pauses and hides the game. This prevents action keys from leaking into text
fields. Press `Esc` or use the CONTINUE control to resume.

### Why doesn't a browser text field pause the game on Windows?

Browser, Electron and some UWP editors use custom rendering and may not expose a
Win32 caret or a standard edit class. This is a known limitation; use `Esc` to
pause manually.

### Why does macOS say the app is from an unidentified developer?

The macOS package is ad-hoc signed, not notarized. Use right-click → Open, or
System Settings → Privacy & Security → Open Anyway. A Developer ID signature is a
future release decision.

### Why isn't my window becoming a platform?

The window must be a normal, visible, top-level window, at least 180×80, fully
inside the primary display, and not a system surface, tool window, click-through
window, minimized or DWM-cloaked window. Multi-monitor and cross-screen windows
are out of scope.

### Can I use multiple monitors?

Not in P0. WindowStrike uses the primary display and ignores cross-screen windows.

### Why is there no package on the Releases page?

Manual workflow runs produce Actions **Artifacts**, not a GitHub Release. A
Release is created only when a `v*` tag is pushed. See
[building.md](building.md).

### Do I need a Unity license to build?

Core tests run with `dotnet test` and do not need Unity. Player builds require a
Unity license; CI secrets are not available to forks, so forks must build locally
or configure their own Unity secrets.

### Why is this repository not public yet?

It is preparing for open source. The blockers are the Contra reference assets,
upstream GPL-3.0 obligations, paid Asset Store plugins and the missing license
decision. See the
[open-source readiness checklist](plans/open-source-readiness.md).

### Does WindowStrike send telemetry?

The game code does not implement telemetry, analytics, accounts or uploads. Local
logs contain window counts, capture mode, errors and pause/resume reasons, not
window titles or text.

### Where are the logs?

Unity writes the player log to the platform-standard location. Attach logs to bug
reports only after removing titles, text, tokens and personal data.
