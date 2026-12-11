# Bubble ricochet recipe

**References:** 泡泡龙, Puzzle Bobble, Bust-a-Move
**Desktop mechanic:** window edges reflect projectiles; moving a window changes
the bank shot.
**Scope:** clear a 6-row board in 5–8 minutes, one scene.

This is the most physics-sensitive recipe. Build it after `platformer` or
`topdown-arena` works; do not start here.

## Core loop

1. A 6-row hex grid of colored bubbles hangs from the top of the camera.
2. The player aims with the mouse or `A/D`; `J`/left mouse fires a bubble.
3. The bubble travels in a straight line and reflects off window top/side edges
   (and the screen sides) until it hits the board or a bubble.
4. The bubble snaps to the nearest grid cell; three or more connected bubbles of
   the same color pop.
5. Popped bubbles detach and fall; the player wins when the board is empty.
6. A miss counter fills at the bottom; at 0, the board drops one row and the
   counter resets. The run is lost if a bubble crosses the bottom line.
7. Restart resets the board, colors and counter.

## Window edges as reflectors

Use the top-edge collider that `SimulatedWindowColliderRuntime` already creates,
plus custom side reflectors. A simple approach:

- For each `WindowId`, create four `EdgeCollider2D` segments around
  `platform.Bounds` on a `Reflector` layer.
- The projectile is a small `Rigidbody2D` (kinematic) with a trigger collider
  and a velocity; use `Physics2D.Raycast` from the previous position each
  `FixedUpdate` and reflect with `Vector2.Reflect(direction, hit.normal)`.
- Keep the speed constant; do not use gravity.
- Cap reflections at 4 per shot to avoid a bubble bouncing forever between two
  windows.
- Despawn the shot after 2 s or when it leaves the camera.

The existing top-edge `EdgeCollider2D` has `PlatformEffector2D`; for reflection,
create your own segments and disable the one-way effector on the reflector
layer, or ignore the generated collider and build four segments per window.

## Board

- Hex grid: `x = column * 0.7 + (row % 2) * 0.35`, `y = -row * 0.62`.
- Six colors; start with five.
- Board is a 2D array of bubble components; empty cells are `null`.
- On snap, convert the projectile's world position to the nearest cell; reject
  occupied cells and try the two nearest alternatives.
- Match detection: flood fill in the six hex directions; if the component has
  three or more, pop it.
- Detached bubbles: flood fill from the top row; any bubble not connected to the
  top falls.
- After pops, check win; if the board is empty, the run is won.

## Aiming and feedback

- Draw a dotted line from the launcher with `LineRenderer`; reflect it off the
  same reflector colliders with a raycast preview (max 4 bounces).
- Show the next two colors in a small HUD.
- A shot that hits the board but does not match still costs a miss.
- The player can move windows during aiming, not during a shot; freeze input for
  the 0.3 s the bubble is in flight.

## Pure rules and tests

Put the grid and match logic in
`Assets/WindowStrike/Core/Gameplay/BubbleBoardRules.cs`:

- `BubbleBoardRules(int rows, int columns, int colorCount, int seed)`.
- `TryPlace(row, column, color)` rejects occupied/out-of-range cells.
- `FindMatches(row, column)` returns a set of connected same-color cells.
- `Pop(ISet<Cell>)` clears them and returns the detached set.
- `IsCleared()` and `IsLost(bottomRow)` are pure queries.
- `DropRow()` shifts the board down and reports overflow.
- A deterministic random source supplied by the caller; no `UnityEngine.Random`
  in Core.

Tests: hex neighbors, match of 3/4/5, no match on 2, detached bubbles, row drop
overflow, win/lose, deterministic seed.

## Assets

Default: [Kenney Puzzle Pack](https://kenney.nl/assets/puzzle-pack) and
[Kenney UI Pack](https://kenney.nl/assets/ui-pack), CC0-1.0. Use generic
colored orbs; do not use Puzzle Bobble's dragons, bubble shapes, board layout,
music or names.

Audio: [Kenney UI Audio](https://kenney.nl/assets/ui-audio), CC0.

## Acceptance

- A bank shot off a window top is possible and visibly changes with window
  movement.
- Reflection caps prevent infinite loops.
- Match-3 pops, detached bubbles fall, and the board can be cleared.
- Row drop and bottom-line loss work; retry resets the board.
- No original game names, art, music or board layout ship.
