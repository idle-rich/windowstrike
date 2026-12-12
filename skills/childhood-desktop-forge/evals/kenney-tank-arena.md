# Eval: Kenney CC0 tank arena

## Prompt

"做一个坦克大战那种桌面版，窗口当掩体，单人守基地，不要联机。"

## Expected route

1. Recipe: `topdown-arena`, base-defense variant.
2. Play contract in `GAME-BRIEF.md`: player guards the base, enemies only ever
   want the base, both sides drive on four axes, enemy shells can destroy it,
   and **the aim is the drive direction** - one direction group, no second aim
   device (`TankMuzzleRules`).
3. Assets: Kenney Tanks or Top-down Shooter, CC0-1.0.
4. Shipped title: a neutral name such as `Tank Arena`; no Battle City or Jackal
   names, sprites, maps or music.
5. Disable the top-edge collider; create full-window `BoxCollider2D` cover.
6. Five waves, base HP, player hearts, retry.
7. Aliveness per `references/aliveness.md`: a temperament rolled per spawn
   (aggression / patience / wander), ties in the distance field broken by a coin
   flip, rushers firing down the lane they are driving, turrets firing volleys.

## Pass criteria

- Bullets stop at window rectangles; moving a window changes cover.
- Five waves complete in 6–10 minutes; base and player can lose.
- Core wave/base rules have tests.
- Asset audit is clean; no original game IP in the build.
- The build runs with `-windowstrike-simulated`.
- The real desktop build answers `WASD`/`J`/`R` while another app is focused
  (section 5 of `references/verification.md`); the log shows
  `[Forge] native keyboard input detected`.
- **An enemy never changes target.** Watch a rusher pass the player: it keeps
  walking at the base.
- **Four axes only.** Holding `W` and `D` turns the tank right; it never drives
  at 45°, and enemy paths are stepped, never diagonal.
- **The base is genuinely at risk.** Enemy shells damage it, and a player who
  only shoots the tanks (never the shells) can lose.
- **The wave does not march.** In the heartbeat, two enemies of the same type
  carry different temperament labels, they are on different lanes within a few
  seconds, `shots` is non-zero early and `moving` is most of it. A single lane,
  a single beat and `shots=0` is a wave of sleepwalkers, not an enemy attack.

## Fail signals

- Only top edges are solid, so the "cover" is not actually cover.
- Enemies spawn inside a window rectangle and stay stuck.
- Multiplayer, networking or a versus mode appears.
- Battle City tank sprites or the name are used.
- Keys only work after `Cmd+Tab`, or the game ignores input entirely because it
  still reads `Input.GetKey` in a click-through overlay.
- **Enemies chase the player** because "the player was closer", leaving the base
  unthreatened and the run unwinnable-by-defense.
- **Actors move diagonally**, so window cover and one-unit gaps stop mattering.
- **Enemy shells cannot hurt the base**, so the player has nothing to defend and
  the whole loop is a shoot-the-spawner game.
- **Enemies collide with each other** and deadlock in a window gap, freezing the
  wave progress counter.
- **Every enemy behaves identically** — same lane, same firing beat, same speed —
  because no variety was rolled per spawn. The wave is technically correct and
  reads as a queue.
- **Enemies only fire when perfectly aligned with the base**, so they walk the
  whole map without a shot and the player is never pressured.
- **The AI stops to shoot.** An enemy that halts, aims, fires and resumes takes
  turns with itself; the tell is `moving=0` against a non-zero `shots`.
- **The player aims with the mouse** (or a second key set) while driving with the
  arrows. Twin-stick aiming deletes the coupling the genre is built on: the tank
  can stand still and sweep three lanes, cover stops mattering, and "turn to
  shoot" disappears. Tell: `GetMouseButton`/`ScreenToWorld` feeding a muzzle, or
  a turret that rotates while the hull is still.
- **The bot aims on its own.** A diagnostic bot that rotates to a target and
  fires without driving that way wins runs a human cannot, so the win proves
  nothing. It must drive onto the target's lane and fire down the barrel it
  arrived with.
