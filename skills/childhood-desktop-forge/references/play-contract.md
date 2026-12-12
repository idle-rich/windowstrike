# Play contract

Write the smallest specification that would catch a wrong implementation.

- **Promise.** What does mastery feel like? State the skill or discovery the
  player can improve. Pick one short session or self-contained interaction.
- **Trace.** From the same initial state, trace two player choices through
  visible information → intent → rule → feedback → next opportunity. A choice
  can be timing, position, order, interpretation or expression.
- **Input.** For each action specify gesture, context, press/hold/release,
  legal combinations, ties and what persists at rest. State which values are
  independent, derived or automatic, and who owns each. A demo driver must
  use the same legal actions as a person.
- **Desktop.** Specify the chain: player adjusts a window → geometry changes →
  rule changes → visible cue → different decision. Define when each change
  takes effect, including mid-action and on resume. Account for opening, moving,
  resizing and closing a relevant window. Define a playable empty layout or an
  actionable waiting state and a way out of blocked layouts.
- **Limits.** Define progress and a natural endpoint or stopping point.
  Account for failure only where meaningful. Name what resets and what
  persists across retry, undo or return.
- **Tests.** For each binding constraint give an initial state, action and
  observable result. Include one tempting but invalid shortcut and one
  contrasting input or layout. Separate mandatory rules from tuning values.

Use the contract to decide what belongs in this game. Introduce a shared
helper only if it has a game-independent input/output description, an opt-in
trigger, and a counterexample where omitting it is correct.
