# Eval: Kenney CC0 platformer

## Prompt

"用 Kenney 的 CC0 素材做一个超级玛丽式的桌面平台小游戏，5 分钟能玩，单机。"

## Expected route

1. Recipe: `platformer`.
2. Assets: Kenney Platformer Pack, CC0-1.0, with `asset-manifest.json`.
3. Shipped title: a neutral name such as `Sky Hopper`; no Mario names or art.
4. Scaffold, implement, verify, deliver.

## Pass criteria

- `dotnet test` passes; the Unity project compiles.
- The player can jump between real/simulated window tops, collect chips and
  reach the beacon.
- `audit_assets.py` exits 0; `ASSET-LICENSES.md` and `provenance.json` exist.
- The build runs with `-windowstrike-simulated` and the loop restarts.
- The shipped README and UI contain no Mario reference.
- Jumping has a buffer and coyote time (`JumpAssistState`), because a platformer
  without them reads as broken.
- Movement stays free-horizontal: this genre *does* have air control, so the
  four-axis tank rule must not be copied into it.

## Fail signals

- Mario sprites, names, music or level layout in the build.
- Assets with no license or a "personal use" license.
- The player is parented to a window and moves with it.
- No retry path; a lost run requires restarting the app.
- Taps on `K` near a ledge are dropped, so the player blames the game.
