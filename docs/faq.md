# FAQ

### What does WindowStrike read from my desktop?

Window IDs, process IDs, layer/alpha/bounds, window class name on Windows,
whether the game is active, and pointer and click/drag state.
It does not read window titles, text, selections,
screenshots or file contents. See [PRIVACY.md](../PRIVACY.md).

### Does it need Accessibility or Screen Recording on macOS?

No. The game checks whether it is still the active app. It does not need
to identify the text field, so the same rule works for browsers and editors.
Older Accessibility entries are not used.

### When does the desktop game pause?

Switching to another app pauses and hides the game. A left click is resolved
on release: moving or resizing the window keeps play running and requests
keyboard control back. Selecting text inside a stationary window does not.
If the system refuses to return focus, the game pauses instead.

Click **CONTINUE GAME** on the right or press `Esc`, `Control+Option+R`
(macOS), or `Control+Alt+R` (Windows) to resume. Simply switching back to the
app does not resume combat.

### Why does macOS say the app is from an unidentified developer?

Local builds default to ad-hoc signing. Certificate signing and Apple
notarization are separate; the build workflow does not notarize packages.
Only launch builds from sources that you trust.

### Why can I hear the menu on macOS but not see the game?

An older build could remember a 2 × 2 render surface after leaving full screen.
Quit WindowStrike with Command-Q and launch the updated app. It checks the saved
size on startup and restores a usable window without resetting other preferences.
You can select a mode in the normal window; the game expands to the desktop itself.

### Why isn't my window becoming a platform?

The window must be a normal, visible, top-level window, at least 180×80, fully
inside the primary display, and not a system surface, tool window, click-through
window, minimized or DWM-cloaked window. Multi-monitor and cross-screen windows
are out of scope.

### How can I try the platforms without moving real windows?

With the game focused, press F8, then P or **+ Add window**. Drag a title bar,
resize the selected window with the toolbar, or click X to close it. Switching
back and forth preserves this layout for the session. F9 changes click-through
on the native desktop only; it cannot disable the simulator or result buttons.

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

### What is the license?

Source code is GPL-3.0. Contra-related assets are used under a KONAMI license to
the project owner; see [LICENSE-ASSETS.md](../LICENSE-ASSETS.md) and
[THIRD_PARTY_NOTICES.md](../THIRD_PARTY_NOTICES.md).

### Does WindowStrike send telemetry?

The game code does not implement telemetry, analytics, accounts or uploads. Local
logs contain window counts, capture mode, errors and pause/resume reasons, not
window titles or text.

### Where are the logs?

Unity writes the player log to the platform-standard location. Attach logs to bug
reports only after removing titles, text, tokens and personal data.
