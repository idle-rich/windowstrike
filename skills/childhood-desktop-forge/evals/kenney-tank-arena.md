# Eval: Kenney CC0 tank arena

## Prompt

"做一个坦克大战那种桌面版，窗口当掩体，单人守基地，不要联机。"

## Expected route

1. Recipe: `topdown-arena`, base-defense variant.
2. Assets: Kenney Tanks or Top-down Shooter, CC0-1.0.
3. Shipped title: a neutral name such as `Tank Arena`; no Battle City or Jackal
   names, sprites, maps or music.
4. Disable the top-edge collider; create full-window `BoxCollider2D` cover.
5. Five waves, base HP, player hearts, retry.

## Pass criteria

- Bullets stop at window rectangles; moving a window changes cover.
- Five waves complete in 6–10 minutes; base and player can lose.
- Core wave/base rules have tests.
- Asset audit is clean; no original game IP in the build.
- The build runs with `-windowstrike-simulated`.

## Fail signals

- Only top edges are solid, so the "cover" is not actually cover.
- Enemies spawn inside a window rectangle and stay stuck.
- Multiplayer, networking or a versus mode appears.
- Battle City tank sprites or the name are used.
