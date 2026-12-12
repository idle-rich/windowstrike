# Top-down arena recipe

**References:** 坦克大战, Battle City, 赤色要塞 / Jackal
**Desktop mechanic:** each full window rectangle is solid cover; windows moving
on the desktop redraw the battlefield.
**Scope:** defend a base through five waves, or rescue and extract. 6–10
minutes, one scene.

## Two variants

| Variant | Reference | Objective |
| --- | --- | --- |
| Base defense | 坦克大战 | Survive five waves; the base at the bottom has 7 HP |
| Run-and-gun | 赤色要塞 | Reach the extraction point with 3 rescued prisoners |

Both use the same movement, aiming, bullet and window-rectangle systems. Pick
one for the first slice; the other is a later variant.

## Play contract

Fill this in before the wave table; `references/play-contract.md` explains why.

| Line | Base defense | Run-and-gun |
| --- | --- | --- |
| Player goal | Keep the base alive for five waves | Reach extraction with three prisoners |
| Enemy goal | Reach and destroy the base | Stop the player, hold the corridors |
| Incidental damage | Standing in a lane, or on a shell's path | Same |
| Movement freedom | Player **and** enemies: four axes, axis-aligned, no diagonals | Same |
| Aiming | **One input group**: the drive direction is the firing direction. A bolted enemy turret may aim freely | Same |
| Failure | Base HP 0, or player HP 0 | Player HP 0, or no prisoner extracted |
| Pressure budget | Every enemy shell can damage the base | Enemies can damage the player only |

The base is the only thing the enemy wants. Do not add "if the player is closer,
chase the player": that single line turns the defense game into a chase game and
the base into scenery.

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
- Move with `WASD` / arrows at 7 units/s, **snapped to one axis**. A classic tank
  drives in straight lines: horizontal or vertical, never diagonal. Holding two
  keys turns the tank towards the most recently pressed axis, and releasing that
  key turns it back. Do not normalise diagonals - a normalised diagonal is a
  spaceship, and it makes window cover and one-unit gaps meaningless.
- **One direction group does both jobs.** The same snapped axis drives the hull
  and points the barrel, and nothing else may turn the barrel: no mouse aim, no
  separate turret rotation, no "aim mode". Drive left and the gun is left; let go
  and the gun keeps that heading, so firing from a standstill still works.
  Because turning *is* driving, a player who wants to shoot the left lane has to
  enter the left lane - that coupling is the genre, not a limitation to smooth
  over. See `references/play-contract.md` distortion 4.
- Fire with `J` / `Space` (a trigger, not an aim); 0.18 s cooldown; bullets are
  `Rigidbody2D` triggers with a 2 s lifetime. A click-through overlay never
  receives mouse clicks anyway, so polling the mouse for fire is dead code that
  only invites someone to wire it to aiming later.

- 3-5 hearts; 0.8-1 s invulnerability after a hit.
- The base is a static trigger with 7 HP; an enemy touching it deals 1 HP and
  despawns.

Drive these keys through `OverlayKeyboardFocus` (key window, focus and resume)
and `DesktopActionInput` (its `Held` combines `Input.GetKey` with the
permission-free OS query, so the tank keeps responding while another app is
focused). Add both to the game root; the tank/arena recipe is the
focus-independent case. See `references/template.md` § *Input and pause*.

Also ship a quit key (`F10`) that calls `Application.Quit()`: the overlay has no
title bar and no close button, so without one the only exit is force-quit.

Keep bullets and enemies in separate layers, or filter collisions by component
type. The clean template does not ship custom layers beyond `Ground`.

### One axis at a time

Put the rule in Core so it has a test, and let the input adapter feed it:

```csharp
// Assets/WindowStrike/Core/Gameplay/TankLaneRules.cs
public static void SnapToAxis(
    float x, float y, bool preferHorizontal, out float axisX, out float axisY)
{
    axisX = 0f;
    axisY = 0f;
    if (x == 0f && y == 0f) return;
    if (x != 0f && y != 0f)
    {
        if (preferHorizontal) axisX = x > 0f ? 1f : -1f;
        else axisY = y > 0f ? 1f : -1f;
        return;
    }
    if (x != 0f) axisX = x > 0f ? 1f : -1f;
    else axisY = y > 0f ? 1f : -1f;
}
```

`preferHorizontal` is the axle the player engaged last: stamp each axis with
`Time.realtimeSinceStartup` when its sign changes and compare the stamps. Holding
`W` then adding `D` therefore turns right; releasing `D` turns back up.

Two tests are worth having from day one: a two-axis input produces exactly one
non-zero component, and opposite keys on one axis cancel to zero instead of
picking a side. Everything else is taste.

### The muzzle is derived, never set

Keep the barrel a pure function of (last muzzle, this frame's drive). Then
"one input group" is not a convention someone can forget - it is the only
assignment in the codebase that can change where the gun points:

```csharp
// Assets/WindowStrike/Core/Gameplay/TankMuzzleRules.cs
TankMuzzleRules.MuzzleAfter(
    _muzzle.x, _muzzle.y,      // where the barrel points now
    drive.x, drive.y,          // this frame's snapped drive input
    out var muzzleX, out var muzzleY);

// ...in the tank's Update, after reading the one direction group:
var drive = input.MoveAxis;    // four axes, already snapped
_body.velocity = drive * Speed;
TurnTo(drive);                 // rotates the hull; there is no separate turret
if (input.Fire && _cooldown <= 0f) Shoot(muzzle);
```

The three behaviours that fall out of it, all worth a test:

- drive up, muzzle up; drive left while driving up, muzzle left (the turn is a
  turn, not a strafe);
- release everything, muzzle unchanged - this is what lets a player hold a lane
  and keep firing;
- zero drive on a brand-new tank still gives `up`, so nothing spawns with a
  zero-length barrel and shoots itself.

`TankMuzzleRules.PointsAt(muzzle, toTarget)` is the same rule seen from the
other side: about 25° of slack, no diagonals. Enemies and any auto-play bot use
it, so the bot physically cannot out-aim a human - it drives onto the lane first.

## Enemies and waves

Start with two enemy types. Both want the base and nothing else:

### Pathing: a distance field, not steering

Four-axis enemies cannot be steered. "Walk towards the base, slide sideways when
blocked" wedges in any corner that needs two turns, and the failure is silent:
the wave simply stops advancing while the game keeps running at 60 fps, which
reads as a hung build rather than a bad AI.

Build a shared distance field instead:

1. Grid the arena at ~0.55 units a cell (`ceil(width / cell)` × `ceil(height / cell)`).
2. Mark a cell blocked when `Physics2D.OverlapCircle(center, 0.34 * cell, groundMask)`
   hits window cover.
3. Breadth-first from the base's cell, four neighbours only, storing distance.
4. Every enemy picks the neighbour cell with the lowest distance and drives that
   axis. That answer is stable, so it cannot oscillate the way a per-frame
   steering choice does.

Rebuild it about every 0.4 s (windows move), and keep it on the game object that
owns the arena rather than on each enemy: one field, every enemy. Roughly a
thousand cells per rebuild is nothing, and it removes an entire class of "the
wave never ends" bugs.

Keep a fallback for an enemy that is momentarily outside the grid (align first,
charge last), plus the two guards from `references/play-contract.md`: a lane
decision must be re-tried, and a lone enemy that survives ~40 s withdraws.

- **Rusher (chaser):** walks the distance field down to the base, one axis at a
  time, then touches the base for 1 HP. Its muzzle is its direction of travel, so
  it **fires down the lane it is already driving** - no stopping, no aim state.
  Lane range ~9 units, interval ~3.6 s scaled by temperament. The interval is
  long on purpose: a player who must drive to turn the gun loses the coverage an
  independently aimed turret had, so the pressure budget pays for that.
- **Turret:** stationary on a window top or an inside edge, aims straight at the
  base (a bolted gun may aim freely), fires 1–2 shell volleys inside ~11 units
  every ~5.5 s, and only with line of sight. The short range is deliberate: the
  gun has to come within reach of the player's own weapons to fire at all.

Both fire shells that **do** damage the base: that is the pressure the player is
there to absorb. Balance it with fire interval, range, shell speed and base HP,
never by making enemy shells harmless to the objective.

### Aliveness: one temperament per spawn, fire while driving

Two identical stat blocks make a wave a queue: same lane, same beat, same
approach. Roll a small temperament once per enemy at spawn, keep the decision
rules pure so the variety is testable, and read `references/aliveness.md` for the
full pattern and its anti-patterns.

| Knob | Range | What it changes |
| --- | --- | --- |
| `aggression` | 0.15–1.0 | fire interval ×0.72–1.35, rusher speed ±15%, turret volley 1–2 |
| `patience` | 0–1 | chance of a 0.25–0.6 s stop-and-shoot beat before the next lane |
| `wander` | 0–1 | chance to accept a one-cell detour when two lanes tie |

Feed the four neighbour distances from the field into the instinct rules and let
them pick the axle:

```csharp
var step = EnemyInstinctRules.ChooseStep(
    n.Left, n.Right, n.Down, n.Up,   // int.MaxValue marks a blocked cell
    lastStep, temperament.Wander, Random.value);
```

Rules that keep randomness honest instead of silly:

- **Commit while the current lane is still shortest.** Re-deciding on a timer
  makes the tank flip between two equal lanes and tremble in place, which the
  player reads as "the AI is broken".
- **Never reverse while another lane is open.** Allow a reversal only when it is
  the only move - that is also the way out of a one-cell pocket.
- **Re-hash the dice for the direction choice.** Reusing the detour roll makes
  every detour go the same way, and the variety quietly disappears.
- **Fire on the lane, not on the alignment.** The trigger is "clear lane within
  range", with alignment only adding accuracy. Gating on perfect alignment is the
  sleeping-AI bug: the wave walks past the base without a shot.

Tests worth their weight: equal lanes produce more than one answer across rolls,
the same seed gives the same temperament, `wander` never exceeds one step, no
reversal while another lane is open, and 200 seeds yield more than one label.

Enemies must ignore each other's colliders. Window cover leaves one-unit gaps,
and two tanks meeting in one would deadlock the rest of the wave.

Never let a blocked lane end the decision. A rusher that gives up when both axes
are walled off stops forever, the wave never clears, and the run looks hung: the
heartbeat still ticks, the counters freeze. Recompute the lane on a ~0.25 s timer,
and when both axes are blocked fall back to *any* open direction that still has a
component towards the base. Standing still is only acceptable when all four sides
are blocked, and even then the enemy should keep firing.

**Spawn turrets where they can be reached.** A stationary enemy that lands in a
window's shadow is the worst stall: it cannot hit the core (no line of sight) and
the player cannot hit it either (bullets stop on the same cover), so the wave
waits for an enemy nobody can touch. Linecast from the candidate spawn point to
the base before accepting it, and keep one last guard - an enemy alive for ~40 s
withdraws on its own, so no single placement can freeze the run. Also print the
live enemies into the heartbeat with their temperament and velocity, plus the
shot counters:

```
foes=3x(4.1,-2.3,bold)v(-2.2,0.0) (9.8,-3.1,cagey)v(0.0,2.0) shots=14moving=11
```

`v(0,0)` on a rusher means it has no lane; `v(2.2,0)` with a frozen position
means something physical is in the way; identical labels mean the temperament
roll never reached the runtime; `moving=0` means the AI stops to shoot, which is
the boring half of "边走边打".

Enemy targeting has exactly one entry - the base. A rusher passing the player
hurts the player on contact and with any shell that happens to be on that line;
it never diverts to chase.

Wave table (base defense):

| Wave | Rushers | Turrets | Spawn interval |
| --- | --- | --- | --- |
| 1 | 4 | 0 | 2.4 s |
| 2 | 5 | 1 | 2.1 s |
| 3 | 6 | 1 | 1.9 s |
| 4 | 7 | 2 | 1.9 s |
| 5 | 8 | 2 | 1.7 s |

Wide intervals are deliberate. Once every enemy walks at the base, damages it on
contact **and fires down its own lane**, a tight spawn rate turns a wave into six
guns the player cannot answer, and the run ends in the first minute. Space them
so arrivals can be met one at a time; that is also how the reference paces its
waves.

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
- **Every enemy walks at the base and none of them ever turns to chase the
  player.** Watch one full wave: the target never changes.
- **The player's tank and every enemy drive on four axes only.** Hold two
  direction keys and confirm the tank turns instead of sliding diagonally.
- **Enemy shells can destroy the base.** Losing with "核心被摧毁" must be
  reachable without the player standing still on purpose.
- **The wave looks alive, not like a queue.** In the heartbeat, the labels differ
  (`bold` / `steady` / `cagey` / `ambusher`), the tracked enemies are on different
  lanes within ~5 s, `shots` is non-zero by the end of wave 1 and `moving` is a
  large fraction of it. If every enemy takes the same lane on the same beat, the
  randomness is not reaching the runtime.
- No original game names, art, music or level layouts ship.
