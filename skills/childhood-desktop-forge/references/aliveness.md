# Aliveness: making the slice actually fun

The play contract in `play-contract.md` is the floor: it stops the build from
being *wrong*. It does not make the build *fun*. A faithful remake with one
deterministic path solver and one stat block per enemy type passes every
contract check and still gets closed after thirty seconds.

The user's own words, after the contract was satisfied:

> 敌人的AI加点随机性，而且要边走边攻击才行啊 … skill要能让这个游戏变得好玩才行

## Four ways a "correct" AI is still boring

| Symptom | Why it happens | Fix |
| --- | --- | --- |
| **Conveyor belt** — every enemy takes the same lane on the same beat | one deterministic solver, identical stats, shared spawn timing | per-spawn temperament, coin-flip on ties, staggered spawns |
| **Sleeping AI** — enemies walk past the objective firing nothing | the trigger requires a perfect condition (exact alignment with the target) that a navigating actor almost never satisfies | fire down the lane you are driving; alignment is a bonus, not a gate |
| **Metronome** — identical interval, every shell the same | fixed `fireInterval` for every instance | paced reload, volley bursts, ±% rate per enemy |
| **Photocopy deaths** — clearing a wave feels like clearing the same wave | one stat block | vary speed and fire rate inside a narrow band, keep HP readable |

The first one is the fastest way to kill a wave game. If the player can predict
the whole wave from the first two seconds, there is nothing to play.

## Randomness has a budget

The rule that keeps randomness from becoming unfairness:

> **An enemy may be unpredictable. It may never be wrong.**

Randomise only where the rules are indifferent. Never where a contract line
lives.

| Allowed to be random | Forbidden to be random |
| --- | --- |
| which of two equal-length lanes it takes | whether it heads for the objective at all |
| a one-cell scenic detour | whether it obeys the movement freedom (4 axes stays 4 axes) |
| whether it pauses to shoot before the next lane | whether its shells can hurt the objective |
| volley length (1–2) | how many enemies the wave spawns (that is pacing, tuned per wave) |
| small aim spread **inside** the lane | aiming at the player |

### Pattern: roll once, decide every frame

Roll a temperament at spawn and keep it. Decisions stay pure and testable; the
runtime feeds in a `roll` so a test can enumerate every branch.

```csharp
// Core/Gameplay/EnemyInstinctRules.cs  - no Unity types, 100% testable
public readonly struct EnemyTemperament
{
    public readonly float Aggression;  // 0..1  fire eagerness, drives rate + burst
    public readonly float Patience;    // 0..1  chance to stop and shoot
    public readonly float Wander;      // 0..1  chance to take the scenic lane
    public readonly string Label;      // for logs: bold / steady / cagey / ambusher
    public static EnemyTemperament FromSeed(int seed); // deterministic
}

public static EnemyLaneStep ChooseStep(
    int left, int right, int down, int up,   // neighbour distances, int.MaxValue = blocked
    EnemyLaneStep lastStep, float wander, float roll);
```

Three details that matter:

1. **Commit to the current lane while it is still shortest.** Re-deciding every
   tick makes the tank flip between two equal lanes and tremble in place, which
   the player reads as "the AI is broken". Keep `lastStep` if its distance equals
   the best.
2. **Never reverse while another lane is open.** A 180° flip reads as a bug.
   Allow reversal only when it is the only move (that is also the escape from a
   one-cell pocket).
3. **Decorrelate the dice.** Do not reuse the detour `roll` to pick a direction:
   every detour then goes the same way and the variety disappears. Hash it again
   (`roll * 7.31f`, take the fraction).

Tests that are worth writing here, because they are what stops a later "cleanup"
from deleting the variety:

- equal lanes produce more than one answer across rolls
- the same seed produces the same temperament
- `wander` never takes more than one step of detour
- the chosen lane is never `Blocked` when any lane is open
- no reversal while another lane is open
- 200 seeds produce more than one label and a spread of aggression values

## Act while moving

A moving enemy that only fires when perfectly lined up is a moving enemy that
almost never fires. Concurrency is the design, not an optimisation.

| Archetype | Moves | Fires | Rule |
| --- | --- | --- | --- |
| Rusher / chaser | drives its lane | **down the lane, while driving** | the lane is the aim. Alignment adds accuracy, it is not required |
| Gun / turret | fixed | free aim, in volleys | one shell is dodgeable; three inside half a second force a decision |
| Flyer | continuous | straight ahead with spread | same as the rusher, with a wider cone |

```csharp
// Rusher: fire whenever the lane ahead is clear. No stop, no aim state.
var wantsShot = EnemyInstinctRules.WantsShot(
    aligned: IsLinedUpWithTarget(toTarget),
    laneClear: HasClearLane(heading),              // Linecast the full lane
    headingTowardsTarget: Vector2.Dot(heading, toTarget.normalized) > -0.15f,
    aggression: temperament.Aggression,
    roll: Random.value);

// Turret: volley then long reload.
if (burstLeft > 0) { burstLeft--; fireTimer = 0.18f; }
else { fireTimer = fireInterval; burstLeft = BurstLength(aggression) - 1; }
```

### The lane is the range

The gate that kills an AI is a *distance* check. "Fire when the objective is
within 6 units" sounds reasonable until you notice that a healthy player kills
the rusher at 8 units, so the enemy spends its whole life outside its own firing
condition: 52 spawns, 6 shots, a whole run that looks asleep. The lane is the
range. If the lane ahead is open for nine units and points at the objective's
side of the map, shoot; the shell that matters is the one that happens to line
up, and the shell that does not is still pressure, noise and a reason to move.
Also refuse the shot when the heading points *away* from the objective - a tank
detouring around cover should not fire backwards at its own starting corner.

### Accuracy is a number, not a rule

Once the lane is the range, check what "aligned" costs. A generous lane tolerance
(~0.85 units) makes every aligned rusher a guaranteed hit on a stationary
objective, and eight rushers arriving on the base's row delete it in one pass -
the player never had a chance to answer. Tighten the lane tolerance to about half
a unit and pace the reload (3 s, not 2 s). The player should be able to finish a
wave with the base intact when they answer the guns, and lose it when they do
not; that is the whole point of a pressure budget.

If a bot that never intercepts shells loses the last wave with `core=0` and
`hearts=5`, the guns are guaranteed-hit, not the player's fault - tune accuracy
and reload, not "who the enemy wants".

Anti-pattern: a `Move → Aim → Fire → Resume` state machine for a simple enemy.
It makes the enemy take turns with itself, and the player sees the hesitation.
Movement and firing are orthogonal; keep them in the same `Update`.

### The player's gun is the same gun

Everything above is about enemies, and it applies to the player's tank for the
same reason: one direction group drives *and* aims. While you are making the
enemies fire while driving, do not quietly hand the player a better deal with a
mouse cursor or a rotation-in-place turret. The player's muzzle is
`TankMuzzleRules.MuzzleAfter(muzzle, drive)`: drive up, the barrel is up; stop,
the barrel keeps the last heading. Firing is a trigger with no aiming state.

Two consequences worth designing for, not around:

- **Stopping is a real choice.** Because the heading persists, a player can hold
  a lane and keep firing without re-entering it. That is the one piece of
  precision the genre gives you - do not "fix" it by snapping the barrel to the
  mouse.
- **The bot must obey it too.** An auto-play bot with its own aiming routine
  will win runs that a human cannot, and the win then proves nothing. Make it
  drive onto the target's row or column and fire down the barrel it arrived
  with; if it needs to shoot left, it has to go left. A leash keeps it near the
  objective and a standoff keeps it from ramming what it shoots.
- **Coverage is the new balance constraint.** One gun that turns by driving
  covers one lane at a time, where twin-stick aiming covered four. Expect to pay
  for that in the pressure budget - wider spawn intervals, a longer reload, a
  base with more HP - and never by giving the player a free aim back.

`laneClear` matters as much as `wantsShot`: a shell that leaves the barrel
straight into a window is a wasted shot, and a wave of wasted shots is a wave the
player can ignore. Linecast the full firing range, not a 0.6-unit probe.

## Rhythm, not uniformity

- **Stagger the spawns.** Enemies that arrive in one clump are one enemy with
  more HP. Pacing comes from the wave table, not from the individual AI.
- **Mix a trickle with a push.** Two fast arrivals, a pause, then three slow
  ones reads as a plan. Five at once reads as a bug.
- **Rotate approach edges per wave.** If every wave enters from the same side,
  the player solves the game once and then executes. Rotate, but keep the
  composition readable (the wave's threat type should still be obvious).
- **Give the wave a beat.** A short deliberate pause (`ShouldHold`) before a tank
  commits to its next lane is what stops the marching-band look.

## Telegraph before it hurts

- Anything that can kill the objective needs a readable tell: muzzle flash,
  sound, and a shell slow enough to react to (5–7 units/s in a 10–20 unit
  arena).
- Never spawn a threat the player cannot see. Spawn inside the arena edge - an
  enemy behind the border cover is both invisible and unreachable.
- Hit flash and a small camera kick on damage, or the player cannot tell the base
  is dying until it is gone.

## Proving aliveness without a human

A sandbox cannot press keys, so the log is the only witness. Ship fields that
make a boring wave diagnosable, not just a running game:

```
[Arena] wave 1 start
[Arena] enemy shot at (4.1,-2.3) v(-2.2,0.0) bold
diag  foes=3x(4.1,-2.3,bold)v(-2.2,0.0) (9.8,-3.1,cagey)v(0.0,2.0) ...
```

| Read | Meaning |
| --- | --- |
| labels in the snapshot are all identical | temperament roll is not reaching the runtime |
| every `v` is identical and every position differs by the same delta | the wave is riding one lane: ties are not being randomised |
| `enemy shot` events always have `v(0,0)` | the AI stops to shoot: it is not acting while moving |
| no `enemy shot` for a whole wave | the fire gate is unsatisfiable (the sleeping-AI bug) |
| labels differ and lanes diverge within 5 s | alive enough to test with a human |

Add a `-forgeBot` style autoplay for the win/lose path, but never accept "the bot
won" as proof of fun: the bot proves the game is *completable*, the log fields
above prove it is *not boring*.

## Checklist before calling a slice done

- [ ] No two enemies of the same type share an exact stat block.
- [ ] Every moving enemy can fire while its velocity is non-zero.
- [ ] Every decision with a tie is a seeded coin flip, and the seed is logged.
- [ ] Nothing random can break a contract line (target, movement freedom,
      pressure on the objective).
- [ ] The first ten seconds of a wave contain at least three enemy shots and
      two different lanes.
- [ ] The heartbeat shows per-enemy labels and velocities, so a bad wave can be
      diagnosed from the log alone.
- [ ] A human plays one wave and says it felt like a fight, not a queue.
