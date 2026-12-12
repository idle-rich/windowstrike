# Verification

Write `VERIFICATION.md` as **scenario | setup and action | expected | observed |
evidence | pass/fail/blocked**. Record the build identity, platform and display
scale. Include each applicable contract rule. Fix failures and repeat the failed
trace plus adjacent cases.

1. **Rules.** Run the generated Core suite. Separately identify new tests for
   the player's choices, an illegal action, desktop change and reset. Run two
   contrasting traces through the same control path. Label automated drivers.
2. **Build.** Run the asset check and the target's Unity commands. Require a
   successful exit, a fresh build receipt matching the current run and the
   corresponding executable. An interrupted build leaves previous outputs
   unverified. Launch that exact path and correlate logs with the new session.
3. **Simulator.** Use `-windowstrike-simulated`. Add, move, resize, overlap
   and close windows. Try no windows, an oversized one, dense overlap and a
   display resize. Confirm each leaves a reachable choice or recovery and that
   the changed geometry affects both the visible cue and rule. The simulator
   supplies rectangles without native stacking order. Test occlusion on the
   actual desktop.
4. **Native.** Confirm the real window source is active and run both desktop
   checks below on each requested OS. From a fresh launch, use an actual
   bound input and observe the intended state change. Test a tap, hold,
   release and a legal combination. Check the following with pass-through on:
   - Move and resize a real window. Play continues and keyboard control returns
     on release. Clicking without losing focus must not pause.
   - Transfer focus by clicking a blank area, clicking a text field, selecting
     text or switching apps. Each must freeze play and audio and leave only
     the right-side resume control. Other apps must remain usable.
   - Switch back without resuming. Verify the game stays hidden. Resume
     separately by button, Esc and the platform shortcut. Confirm prior state
     returns without held actions or retry. Repeat after manual Esc pause,
     a layout edit while paused and a second focus change. Test retry and exit.
5. **Handoff.** Check text and hit targets against the UI guide. Run a complete
   attempt and a second start. Report failed or unavailable checks explicitly.
   A process ID, a bot or passing tests alone cannot verify human input.

## Desktop checks

Record separate results for both. If the native player or a consenting tester
is unavailable, mark the relevant checks blocked. Editor settings, simulated
windows and a successful build are supporting evidence only.

1. **Live transparency.** Use a harmless test window behind the game. Have the
   tester move it across clear areas and interact with it. Verify that live
   content remains visible and usable at entry, in play, after focus changes,
   during pause and at results. Fail on an opaque screen, desktop replica,
   full-screen dimmer or invisible input blocker. Keep observations textual;
   no screenshots or window contents are needed.
2. **Layout changes the strategy.** Replay one situation with identical game
   inputs, timing and seed where applicable. Change just one window in the
   second run. Record layout A → outcome, layout B → outcome and the action
   the player can now exploit. Exercise open, move, resize and close on a
   relevant window; check that rules and cues agree after each, including
   after resume. Losing the final window must leave a clear recovery path.
   **Static-background test:** name the useful choice lost if geometry stops
   updating. If only visuals, UI position or pause state change, fail the
   design and return to the first decision.

## Unresponsive controls

Reproduce with `-forgeDiag`. See `forge-diag.log` in the player's
`Application.persistentDataPath`. Compare the current five-second intervals
during one deliberate action. A stationary frame count suggests a stalled loop.
Check focus and both pause flags before interpreting `unityInput` and
`nativeInput`. If one source responds, inspect the merge and edge sampling.
If neither does, verify the build, active window, key mapping and OS support
before suggesting permissions. If input arrives, trace the action through
state, collision and feedback. Only use aggregate diagnostics; never record
keys, window contents or text. Leave diagnostics off for delivery.
