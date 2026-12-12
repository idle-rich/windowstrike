# Compose mechanics by decision

Pick applicable rows independently. For a missing mechanic, write the same
three parts: trigger, rule, counterexample. Give the game one authoritative
model of the legal actions.

| Trigger | Specify | Try to break it |
| --- | --- | --- |
| Spatial movement | Continuous, stepped or constrained motion; allowed axes, diagonals, priority and idle state | Opposite and simultaneous input, release, narrow passage |
| Linked actions | Which values derive from another action; which can change independently; order in a tick | Change the source and act in one frame; try changing a derived value alone |
| Time or turns | Which clock advances each rule and what counts as commitment | Idle, paused, delayed input, duplicate press, undo |
| Contact | Direction of approach, extent, occlusion, pass-through and resolution order | Fast crossing, seam, overlap, removal during contact |
| Path or propagation | Reachability, preview versus actual path, tie rule and stopping bound | No legal route, exact corner, repeated state |
| Autonomous behavior | Objective, eligible targets, allowed concurrent actions, telegraphs and recovery | Introduce a tempting ineligible target, block the best route, compare repeated runs |
| Progress or resources | Which choices spend, unlock, restore or transform state | Repeat a cheap action indefinitely, exhaust options, restart |
| Expression or exploration | Discoverable affordances, reversibility and meaningful variation | Try an unexpected order, compare outcomes and recover an earlier state |

## Window policy

Choose a specific effect on player decisions. A window can supply coordinates,
relationships, edges or solid space. Use the same projected geometry for rules,
visual cues and collisions. Plan for zero windows, dense overlap, one maximized
window, rapid resize, changed display scale and loss of the last useful window.
Recompute affected bounds and validate that a next action is reachable. For
layouts that can consume the whole playfield, project a viable subset, choose
a different effect or show an actionable recovery. Keep the choice explicit
in the brief. Never manipulate real windows to fix a layout.
