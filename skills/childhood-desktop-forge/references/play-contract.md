# Play contract

A remake fails in two ways. The build breaks, or the build runs and is not the
game the user asked for. The second one is worse: everything compiles, the
window cover works, the keys respond, and the user plays for ten seconds and
says "这不是坦克大战".

That gap is never a bug in the code. It is a rule nobody wrote down. Before any
gameplay code, write the contract below into `GAME-BRIEF.md` and implement
against it.

## The five lines

| Line | Question to answer | 坦克大战 |
| --- | --- | --- |
| Player goal | What is the player protecting or reaching? | Keep the base at the bottom alive |
| Enemy goal | What is the enemy trying to do? | Push to the base and destroy it |
| Incidental damage | What hurts the player without anyone aiming at them? | Standing in a lane or on a shell's path |
| Movement freedom | How may an actor move? | Four axes, axis-aligned, no diagonals |
| Failure | What ends the run, and what does *not*? | Base destroyed; the tank dying also ends it, but no enemy ever targets the tank |

Two more lines worth pinning down for any action recipe:

| Line | Question | 坦克大战 |
| --- | --- | --- |
| Aiming | Can the gun point anywhere, or only along travel? | Along travel **only**. One direction group drives and aims: no mouse aim, no second key set, no turret that turns on its own |
| Pressure budget | What is allowed to threaten the objective? | Every enemy shell, which is why the player must shoot them down |

## Four real distortions

All four shipped once in this skill's own reference build. Each one looked
reasonable while coding and wrong within one minute of play.

**1. The enemy chases the player.** A line like "if the player is closer than
the base, target the player" turns a defense game into a chase game. The base
becomes scenery, the player kites instead of defends, and the wave timer stops
meaning anything. The enemy's target list has exactly one entry.

**2. Eight-way movement.** Normalising a diagonal input is the default in every
tutorial, and it is wrong for anything with treads: the tank slides like a
spaceship, cover stops mattering, and gaps sized for a 4-direction hull become
trivial to slip through. Snap the stick to one axis - the most recently pressed
one - and let holding two keys *turn* instead of *strafe*.

**3. Making the enemy harmless to the objective.** When the base dies too fast,
the tempting fix is "enemy shells do not damage the base". That deletes the
game: nothing threatens what the player is defending, so the player has no job.
Fix the pressure with numbers (fire interval, range, shell speed, base HP,
wave pacing), never with semantics.

One more failure is not a semantic error but it stalls a wave: enemies that
collide with each other. On a desktop, window cover leaves one-unit gaps, and the
first two tanks to meet there deadlock the rest of the wave. Let enemies ignore
each other's colliders; they are racing the player, not each other.

**4. A second aiming input.** The reflex from every modern action game is
twin-stick: one group of keys moves, the mouse (or another key set) points the
gun. In a treaded tank game that single decision rewrites the whole feel. Once
the gun is independent of the hull the player can stand still and sweep the
barrel across three lanes, so cover stops mattering, "which way am I facing"
stops being a decision, and the four-axis restriction you just spent an hour
enforcing is bypassed by the aim device. The genre has exactly one input group
and the drive direction *is* the firing direction: to shoot left you drive left,
which also means you are now in the left lane, exposed to whatever is there.
That coupling is the game. When the player parks and rotates in place to aim,
the remake is a different, easier game wearing the same sprites.

## Rules

- **Write the contract before the tuning table.** If the brief does not say who
  wants what and how actors may move, the numbers have nothing to attach to.
- **One input group, one meaning.** Every direction key does one job: it moves
  the hull *and* it points the gun. Firing is a trigger only. If a second
  device can turn the barrel, the contract above is already broken, so poll one
  direction source and let the muzzle be derived from it (`TankMuzzleRules` in
  the template is that derivation, and it is tested).
- **Tune with numbers, preserve with semantics.** Difficulty lives in fire
  interval, range, speed, HP, wave pacing and spawn rate. When the game is too
  hard or too easy, change those. Never change who the enemy is after.
- **One sentence per line, in the user's language, no jargon.** The contract
  ships in `GAME-BRIEF.md` and in the README's gameplay section, so the next
  reader can tell a deliberate design choice from a bug.
- **Re-read the contract at the end.** Play one run and check each line: does
  the enemy still only want the base, does the tank still only drive in four
  directions, does anything still threaten the objective?

## This is the floor, not the ceiling

Everything above stops the build from being the *wrong* game. It does not make
the build worth playing. Enemies that walk the correct lane on the correct beat,
fire only on the one frame where they are perfectly aligned, and share a single
stat block satisfy every line in this file and still read as a queue.

Once the contract holds, read `aliveness.md`: per-spawn temperament, coin flips
where the rules are indifferent, and firing while driving. Treat that as part of
the slice, not as polish added at the end.

## Checklist before step 4

- [ ] `GAME-BRIEF.md` answers all five lines.
- [ ] Every actor's target list is written down, and the player is on it only
      where the genre puts them there (a run-and-gun enemy may shoot back at a
      player who blocks it; a base rusher may not divert to chase).
- [ ] Movement freedom is stated per actor: player, enemy, projectile.
- [ ] Aiming is stated per actor: along travel, or free.
- [ ] The pressure budget says what can damage the objective, and the tuning
      knobs that keep it fair are named.
