# Platformer recipe

**References:** 超级玛丽, Sonic-like, Kirby-like
**Desktop mechanic:** each window's top edge is a one-way platform.
**Scope:** climb from the screen bottom to a beacon, collecting chips on the
way. 5–8 minutes, one scene, three hearts.

## Play contract

Write these lines into `GAME-BRIEF.md` before the scene; see
`references/play-contract.md`.

| Line | This recipe |
| --- | --- |
| Player goal | Climb to the beacon; chips are progress, not a chore |
| Enemy goal | Patrol a platform edge and guard it - a drone never leaves its lane to hunt the player |
| Movement freedom | Free horizontal, physics vertical. This genre has air control, so do *not* snap it to four axes |
| Failure | Hearts at zero, or falling past the bottom floor |
| Feel budget | Jump buffer and coyote time are part of the rules, not polish |

Movement freedom is per recipe, which is why it is written down: a tank is
four-axis, a plumber is free-horizontal, a ship is eight-way but banded. Copying
one recipe's movement into another is the fastest way to lose the genre.

## Core loop

1. The player starts on the screen-bottom floor.
2. Window tops form a climbable route; moving or resizing a window changes it.
3. Collect 8 data chips placed on window tops.
4. Avoid or stomp drifting drones.
5. Reach the beacon above the highest platform.
6. Lose a heart on contact or after falling off the floor; at zero hearts,
   show the retry prompt. Restart resets chips, hearts and positions.

Do not use Mario's name, character, mushroom/coin shapes, block palette, music
or level layouts. Use neutral "data chips", "drones" and "beacon".

## Scene

- `Main Camera`: orthographic, `z = -10`, size 7.5. Keep it fixed; the desktop
  is the level.
- `Screen Bottom Floor`: a `BoxCollider2D` on the `Ground` layer.
- `Game Root`: one `PlatformerGame` component. It builds the player, chips,
  drones and HUD at runtime, so the scene stays small and rebuildable.
- Let `DesktopRuntime` bootstrap itself; do not place it in the scene.

`ForgeSceneBuilder` creates the camera and floor. The game root can be added by
`[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` or by a small editor script.

## Player

```csharp
using UnityEngine;
using WindowStrike.Gameplay;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public sealed class PlatformerPlayer : MonoBehaviour
{
    private const float MoveSpeed = 8f;
    private const float JumpSpeed = 13.5f;
    private const float GravityScale = 3.2f;
    private const float GroundCheckRadius = 0.18f;

    private static readonly int GroundMask = LayerMask.GetMask("Ground");

    private Rigidbody2D _body;
    private JumpAssistState _jumpAssist;
    private Transform _groundCheck;
    private bool _jumpPressed;

    public int Hearts { get; private set; } = 3;
    public bool IsDead => Hearts <= 0;

    private void Awake()
    {
        _body = GetComponent<Rigidbody2D>();
        _body.gravityScale = GravityScale;
        _body.freezeRotation = true;
        _body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var check = new GameObject("Ground Check");
        check.transform.SetParent(transform, false);
        check.transform.localPosition = new Vector3(0f, -0.55f, 0f);
        _groundCheck = check.transform;
    }

    private void Update()
    {
        // Latch the press in Update; polling GetKeyDown in FixedUpdate can miss
        // a tap that happens between physics steps.
        if (Input.GetKeyDown(KeyCode.K) || Input.GetKeyDown(KeyCode.Space))
        {
            _jumpPressed = true;
        }
    }

    private void FixedUpdate()
    {
        var grounded = Physics2D.OverlapCircle(
            _groundCheck.position, GroundCheckRadius, GroundMask) != null;

        var move = Input.GetAxisRaw("Horizontal");
        var velocity = _body.velocity;
        velocity.x = move * MoveSpeed;
        _body.velocity = velocity;

        var jumpPressed = _jumpPressed;
        _jumpPressed = false;
        if (_jumpAssist.Tick(Time.fixedDeltaTime, grounded, jumpPressed))
        {
            velocity.y = JumpSpeed;
            _body.velocity = velocity;
        }
    }

    public void TakeHit()
    {
        if (Hearts <= 0)
        {
            return;
        }

        Hearts--;
        if (Hearts <= 0)
        {
            _body.velocity = Vector2.zero;
            _body.simulated = false;
        }
    }

    public void ResetForRetry(Vector3 spawn)
    {
        Hearts = 3;
        _jumpAssist.Reset();
        _body.simulated = true;
        _body.velocity = Vector2.zero;
        transform.position = spawn;
    }
}
```

`JumpAssistState` is already in `WindowStrike.Core/Gameplay`; it gives a 6-frame
jump buffer and 5-frame coyote time at 60 Hz. Use it instead of writing a second
jump-feel implementation.

The player is a dynamic `Rigidbody2D` with a `BoxCollider2D`. Do not parent it
to a window; `SimulatedWindowColliderRuntime` updates edge colliders in place,
and the player must stay in world space when a window moves.

Drive these keys from `OverlayKeyboardFocus.HasKeyboardFocus` + plain
`Input.GetKey`, and add the component to the game root so the overlay actually
holds the keyboard; a borderless click-through window never becomes key on its
own. See `references/template.md` § *Input and pause*.

Also ship a quit key (`F10`) that calls `Application.Quit()`: the overlay has no
title bar and no close button, so without one the only exit is force-quit.

Jump feel is part of the play contract, not polish. A platformer without the
6-frame jump buffer and the 5-frame coyote time reads as broken even when every
collider is correct, so ship `JumpAssistState` from the first slice instead of
"adding feel later".

## Platforms and chips

`SimulatedWindowColliderRuntime` already projects each window top as a one-way
edge collider. Do not add colliders per window yourself.

Poll `DesktopRuntime.Registry.Platforms` at 10 Hz (the capture interval) and
place chips:

- Keep at most one chip per `WindowId`.
- Place the chip at the top-center of `platform.Bounds`, mapped to world space
  with `DesktopRectMapper` (see `references/template.md`).
- When a platform disappears, remove its chip; the player can re-earn it when
  the window returns.
- When the player collects a chip, destroy it and increment the run state.
- The beacon sits at a fixed world position above the highest reachable
  platform; it is enabled once all chips are collected.

The number of chips should be reachable with the windows the user actually has
open. Cap at 8, and if fewer than 3 eligible platforms exist, spawn 3 chips on
the screen floor instead so the run is never unwinnable.

## Drones

A drone is a small `Rigidbody2D` (kinematic) with a trigger collider:

- Patrol horizontally along a platform's top edge, using the platform bounds.
- If its platform is removed, drift downward and despawn below the camera.
- On trigger with the player, call `TakeHit()`, destroy the drone (or add
  0.8 s of invulnerability) and bounce the player away. Without one of those,
  the trigger fires every physics step and empties the hearts at once.
- Stomping: if the player's feet are above the drone's center and the player is
  falling, destroy the drone and bounce the player up. This is the only
  Mario-like mechanic; keep the art a generic drone.

Start with two drones, add one per 90 seconds up to five.

## Pure rules and tests

Put run state in `Assets/WindowStrike/Core/Gameplay/PlatformerRunRules.cs`:

```csharp
namespace WindowStrike.Gameplay
{
    public enum PlatformerRunState { Playing, Won, Lost }

    public sealed class PlatformerRunRules
    {
        public PlatformerRunRules(int chipsRequired, int hearts)
        {
            ChipsRequired = chipsRequired;
            Hearts = hearts;
            State = PlatformerRunState.Playing;
        }

        public int ChipsRequired { get; }
        public int ChipsCollected { get; private set; }
        public int Hearts { get; private set; }
        public PlatformerRunState State { get; private set; }

        public void CollectChip()
        {
            if (State != PlatformerRunState.Playing)
            {
                return;
            }

            ChipsCollected++;
        }

        public void TakeHit()
        {
            if (State != PlatformerRunState.Playing)
            {
                return;
            }

            Hearts--;
            if (Hearts <= 0)
            {
                State = PlatformerRunState.Lost;
            }
        }

        public void ReachBeacon()
        {
            if (State == PlatformerRunState.Playing
                && ChipsCollected >= ChipsRequired)
            {
                State = PlatformerRunState.Won;
            }
        }
    }
}
```

Tests: chip collection counts once, win requires all chips, zero hearts loses,
state is terminal, restart creates a fresh instance. Add them to
`Assets/WindowStrike/Tests/EditMode/PlatformerRunRulesTests.cs`.

## Assets

Default: [Kenney Platformer Pack](https://kenney.nl/assets/platformer-pack) and
[Kenney UI Pack](https://kenney.nl/assets/ui-pack), both CC0-1.0. Use the
character, coin, enemy and tile sprites as generic art, not as a Mario redraw.
Audio: [Kenney Impact Sounds](https://kenney.nl/assets/impact-sounds) or
[Kenney UI Audio](https://kenney.nl/assets/ui-audio), CC0.

If the user supplies a pack, run it through the audit; do not assume the pack's
README license covers every file.

## Acceptance

- Start, collect, win and lose are reachable in under 10 minutes.
- The player can recover from a missed jump with the buffer/coyote time.
- Moving a window under the player does not carry the player.
- Removing a window removes its chip and does not leave a floating platform.
- Retry resets chips, hearts and drones.
- The shipped build contains no Mario names, art, music or level layout.
