---
name: childhood-desktop-forge
description: Build or improve original single-player Unity games on a transparent desktop overlay where real application windows shape play. Use for classic gameplay references, new window-based mechanics, WindowStrike prototypes, or asset audits for these games.
---

# Childhood Desktop Forge

**The live desktop is the game world.** Render a transparent overlay above
real applications. Draw only game objects, local effects and compact controls.
Keep the desktop visible and usable outside interactive targets, including
during entry, pause and results. Never cover it with a full-screen backdrop,
a screenshot or a wallpaper replica.

**Make window layout a player action.** Give the player a reason to rearrange
a real window to change a core decision. Apply the updated geometry during
play or immediately on resume. If freezing the layout into a static background
leaves the same strategies available, redesign the mechanic.

**Treat focus loss as an interruption.** During native play, keep real
window moves and resizes live. On other focus loss, freeze and hide the game
until explicit resume. Use the host's gesture handling; never inspect text
fields or request Accessibility access for pause.

Work in the user's language. For a one-line request, own the defaults,
implementation, tuning and local build.
Use the current desktop OS, a new empty sibling project, one short session and
original visuals unless the user specifies otherwise. Reserve questions for
blocking choices. Keep the brief and checklists in the project, not in chat.
Paths below are relative to this skill. For an audit alone, follow
[asset licensing](references/asset-licensing.md) and report unresolved files.

## 1. Find the decision

For **a named classic or unfamiliar rules**, follow
[gameplay research](references/research.md) before selecting mechanics. For a
new idea, start with the user's verbs. For an existing game, reproduce the
current loop and identify the friction before editing it.

Identify a real window property that affects the player's intended experience.
Describe what the player can see, choose and change.

**Exit:** predict two outcomes from the same starting state and input, changing
only one window. Explain which choice becomes possible or preferable and why.

## 2. Specify one experiment

Use the [play contract](references/play-contract.md) to turn the situation
into a test. Select only the [mechanics](references/mechanics.md) the decision
requires. Keep assumptions, user constraints and design experiments separate.

For a new project, follow [Unity host setup](references/template.md) to scaffold
an empty destination **before** writing project files. For existing work,
preserve its host, controls and project structure. Fill `GAME-BRIEF.md` or its
existing equivalent with the contract and evidence.

**Exit:** the brief predicts the first input, a meaningful alternative, their
visible outcomes, and how to recover or try again. Each selected helper
has a rule that needs it.

## 3. Make the smallest loop playable

Build one situation with readable shapes, actual controls and immediate
feedback. Put rules in testable state transitions. Let input, window snapshots
and presentation adapt to those rules. Test from entry through a consequence
to the next attempt or choice. Reproduce reported bugs before tuning.

**Exit:** replay the predicted layout comparison, then use the new strategy.
Record the visible cue and rule outcome. If interactive testing is unavailable,
test the transitions automatically and mark playtesting pending.

## 4. Improve the experience

Use the [playtest loop](references/aliveness.md) to find the first moment of
confusion, waiting or trivial repetition. Change one cause and replay the same
situation. Apply the [UI checks](references/ui.md) to entry, play, interruption
and recovery. Before importing media, run the
[asset gate](references/asset-licensing.md). Give the game its own identity.

**Exit:** record before/after evidence for each change kept, or the evidence
for keeping the original behavior. Mark subjective feel unverified without a
human playtest. Add content only after the core decision works.

## 5. Verify and hand off

Run the [verification checks](references/verification.md). Both live transparency
and a layout-dependent strategy are required for desktop verification.
For a play request, build the native player and exercise it where permitted.
Give the player a first action and one window change to try, with the expected
result. Include launch, controls, pause/resume, exit, limitations and paths
to the build and evidence.

**Exit:** every promised behavior has a result or a named blocker with a
reproduction step. Distinguish a compiled host, a playable prototype and a
verified desktop build. Report only the highest level actually demonstrated.
