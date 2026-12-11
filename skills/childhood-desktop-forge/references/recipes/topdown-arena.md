# Top-down arena recipe

**References:** 坦克大战, Battle City, 赤色要塞 / Jackal
**Desktop mechanic:** each full window rectangle is solid cover; windows moving
on the desktop redraw the battlefield.
**Scope:** defend a base through five waves, or rescue and extract. 6–10
minutes, one scene.

## Two variants

| Variant | Reference | Objective |
| --- | --- | --- |
| Base defense | 坦克大战 | Survive five waves; the base at the bottom has 5 HP |
| Run-and-gun | 赤色要塞 | Reach the extraction point with 3 rescued prisoners |

Both use the same movement, aiming, bullet and window-rectangle systems. Pick
one for the first slice; the other is a later variant.

## Core loop — base defense

1. The player starts beside the base at the screen bottom.
2. Enemies enter from the left, right and top edges.
3. Window rectangles block movement and bullets; moving a window opens or
   closes a lane.
4. The player shoots enemies and protects the base.
5. After five waves, the run is won; base HP 0 or player HP 0 loses.
6. Retry resets waves, HP and positions.

## Core loop — run-and-gun

1. The player starts at the bottom-left and must reach the extraction at the
   top-right.
2. Three prisoners are placed on window tops or behind window cover.
3. Touching a prisoner attaches it to the player; the player moves slower per
   prisoner.
4. Enemies spawn from the screen edges and from newly opened windows.
5. Reaching extraction with all three wins; losing all hearts loses.
6. A prisoner can be dropped on a hit; pick it up again.

## Window rectangles

The scaffold ships `Assets/Forge/Runtime/WindowRectangleColliderRuntime.cs`.
It disables the top-edge collider, creates a `BoxCollider2D` per `WindowId`,
follows the window rectangle and destroys cover when the window disappears.
Attach it to the `DesktopRuntime` host from the game bootstrap:

```csharp
using ChildhoodForge;
using WindowStrike.RuntimeDesktop;

var desktop = FindObjectOfType<DesktopRuntime>();
desktop.gameObject.AddComponent<WindowRectangleColliderRuntime>();
```

`DesktopRectMapper` is also pre-copied in `Assets/Forge/Runtime/`; both files
are single sources of truth, so do not paste a second copy into the recipe.

Windows are solid for the player, enemies and bullets. If a window moves onto an
actor, push the actor out or let it be crushed; do not parent the actor to the
window.

## Player and shooting

- `Rigidbody2D` dynamic, gravity 0, freeze rotation, `BoxCollider2D`.
- Move with `WASD` / arrows at 7 units/s; normalize diagonals.
- Aim with the mouse or with the movement direction; keep one scheme for the
  slice.
- Fire with `J` or left mouse; 0.18 s cooldown; bullets are `Rigidbody2D`
  kinematic triggers with a 2 s lifetime.
- 3 hearts; 0.8 s invulnerability after a hit.
- The base is a static trigger with 5 HP; enemies touching it deal 1 HP and
  despawn.

Keep bullets and enemies in separate layers, or filter collisions by component
type. The clean template does not ship custom layers beyond `Ground`.

## Enemies and waves

Start with two enemy types:

- **Chaser:** moves toward the base/player, stops at 6 units, fires every 1.2 s.
- **Turret:** stationary on a window top, fires every 1.5 s at the base.

Wave table (base defense):

| Wave | Chasers | Turrets | Spawn interval |
| --- | --- | --- | --- |
| 1 | 4 | 0 | 1.2 s |
| 2 | 5 | 1 | 1.1 s |
| 3 | 6 | 1 | 1.0 s |
| 4 | 7 | 2 | 0.9 s |
| 5 | 8 | 2 | 0.8 s |

Spawn points: left edge, right edge and top edge, offset outside the camera.
Never spawn inside a window rectangle; if the chosen point is covered, try the
next edge.

## Pure rules and tests

Put wave and base state in
`Assets/WindowStrike/Core/Gameplay/ArenaRunRules.cs`:

- `StartWave(int index)` sets the remaining enemy count and spawn timer.
- `EnemyDefeated()` decrements; at zero, advance after a 2 s break.
- `BaseHit()` decrements base HP; at zero, state is `Lost`.
- `PlayerHit()` decrements hearts; at zero, state is `Lost`.
- `AllWavesCleared` wins.
- `Restart()` returns a fresh instance; do not reuse mutable state.

Tests: wave advances only when empty, base and player losses are terminal, the
final wave wins, restart is clean, out-of-order events do not double-count.

## Assets

Default: [Kenney Tanks](https://kenney.nl/assets/tanks),
[Kenney Top-down Shooter](https://kenney.nl/assets/top-down-shooter) and
[Kenney UI Pack](https://kenney.nl/assets/ui-pack), all CC0-1.0. Use generic
tanks, soldiers, bullets and explosion sprites; do not use Battle City or Jackal
sprites, names, maps or music.

For a run-and-gun look, use the top-down shooter pack's soldiers and vehicles,
not a redraw of the Jackal jeep.

## Acceptance

- Five waves complete in 6–10 minutes.
- Moving a window changes cover for the player and enemies.
- Bullets stop at window rectangles and do not tunnel at 60 Hz.
- The base/player can lose; retry resets everything.
- No original game names, art, music or level layouts ship.
