# Vertical shooter recipe

**References:** 雷电, 1942, Tyrian, Space Invaders
**Desktop mechanic:** window rectangles block bullets and create safe lanes;
moving a window changes the bullet pattern.
**Scope:** three waves and one boss in 5–8 minutes, one scene.

## Play contract

Write these lines into `GAME-BRIEF.md` before the scene; see
`references/play-contract.md`.

| Line | This recipe |
| --- | --- |
| Player goal | Survive three waves and kill the boss |
| Enemy goal | Enter from the top and occupy the screen; they fire down, they do not fly at the player |
| Movement freedom | Eight-way, but banded to the lower third - a ship strafes, unlike a tank |
| Aiming | Straight up only; the ship cannot shoot backwards |
| Failure | Lives at zero |

Aliveness (`references/aliveness.md`): formations are the rhythm, not a queue.
Fly enemies in patterned entries (a V, a stream, a pincer) with per-spawn
variation in aggression and a small speed spread, and let them fire while they
move. A formation of identical ships on identical timers is the shooter version
of a conveyor belt.

## Core loop

1. The player ship moves along the screen bottom.
2. Enemies enter from the top and fire downward.
3. Window rectangles block enemy and player bullets; the player can hide under
   a window or move it to open a firing lane.
4. Clear three waves, then defeat a boss with a telegraphed pattern.
5. Three lives; a hit costs one life and a 1 s respawn.
6. Boss at 0 HP wins; lives at 0 loses; restart resets waves, lives and boss.

The player does not collide with window rectangles; only bullets do. Windows are
cover, not terrain.

## Window cover

Use full-rectangle colliders as in `topdown-arena.md`, but put them on a
`BulletCover` layer:

- Player and enemies: ignore `BulletCover` in their collision matrix.
- Bullets: collide with `BulletCover` and despawn with a small spark.
- The screen floor is not a bullet cover; bullets that leave the screen despawn.

Create the layer at runtime or in Project Settings. The clean scene builder only
guarantees `Ground`; add `BulletCover` in the recipe's editor bootstrap, or use
a component filter instead of a layer.

The pre-copied `WindowRectangleColliderRuntime` puts cover on `Ground`. For this
recipe, change that assignment to `BulletCover` and configure the collision
matrix so the player and enemies ignore it while bullets collide with it.

A window moving over the player is allowed: the player is not blocked, and the
window's rectangle only eats bullets. This keeps the desktop readable.

## Player

- `Rigidbody2D` kinematic, `BoxCollider2D` trigger, no gravity.
- Move with `WASD` / arrows at 8 units/s, clamped to the camera's lower third.
- Fire with `J` or `Space` at 0.12 s; two bullets per shot at max power. The
  click-through overlay does not receive free mouse clicks, so keep fire on the
  keyboard.
- Three lives, 1 s invulnerability, respawn at the bottom center.
- A small hitbox (0.25 units) inside a larger sprite is optional; keep the
  visible sprite and the collider close for the slice.

Drive these keys from `OverlayKeyboardFocus.HasKeyboardFocus` + plain
`Input.GetKey`, and add the component to the game root so the overlay actually
holds the keyboard; a borderless click-through window never becomes key on its
own. See `references/template.md` § *Input and pause*.

Also ship a quit key (`F10`) that calls `Application.Quit()`: the overlay has no
title bar and no close button, so without one the only exit is force-quit.

## Enemies

- **Straight:** moves down at 3 units/s, fires every 1.0 s.
- **Sine:** moves down while oscillating horizontally, fires every 1.4 s.
- **Boss:** enters the top, has 80 HP, alternates a fan pattern and a aimed
  burst every 2.5 s; telegraphs each pattern for 0.6 s.

Wave table:

| Wave | Straight | Sine | Duration |
| --- | --- | --- | --- |
| 1 | 6 | 0 | 25 s |
| 2 | 8 | 2 | 30 s |
| 3 | 10 | 4 | 35 s |
| Boss | 1 | 0 | until dead |

Spawn outside the top edge, never inside a window rectangle. If a window covers
the spawn column, offset horizontally.

## Bullet rules

- Bullets are kinematic triggers with a 3 s lifetime.
- Player bullets: 12 units/s upward; enemy bullets: 6 units/s downward.
- On trigger with `BulletCover`, destroy the bullet; on trigger with the player
  or an enemy, apply damage and destroy.
- Use `Physics2D.queriesHitTriggers = true` if you use raycasts; otherwise rely
  on trigger callbacks.
- Do not use `Rigidbody2D` gravity for bullets; it makes the patterns drift.

## Pure rules and tests

Put wave, lives and boss HP in
`Assets/WindowStrike/Core/Gameplay/ShooterRunRules.cs`:

- `StartWave(index)` sets the remaining spawn count and timer.
- `EnemyDestroyed()` decrements; clear the wave at zero.
- `PlayerHit()` loses a life; zero lives loses.
- `BossHit(int damage)` clamps at zero and wins.
- `Restart()` returns a fresh instance.
- `NextPattern()` alternates fan/aimed and never repeats twice in a row.

Tests: wave clear, life loss, boss win, restart, pattern alternation, damage
clamping.

## Assets

Default: [Kenney Space Shooter Redux](https://kenney.nl/assets/space-shooter-redux)
and [Kenney UI Pack](https://kenney.nl/assets/ui-pack), CC0-1.0. Use generic
ships, lasers, explosions and starfields; do not use Raiden, 1942 or Tyrian art,
names, music or stage layouts.

Audio: [Kenney Sci-Fi Sounds](https://kenney.nl/assets/sci-fi-sounds), CC0.

## Acceptance

- The boss appears after three waves and can be defeated.
- Window rectangles block bullets and never block the player.
- Moving a window visibly changes which bullets reach the player.
- Lives, win and lose work; retry resets the run.
- No original game names, art, music or stage layouts ship.
