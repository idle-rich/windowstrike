# Desktop game skill

[childhood-desktop-forge](childhood-desktop-forge/SKILL.md) turns a one-line
request into a small original Unity game on a transparent desktop overlay.
The player can change a decision by rearranging real application windows.
For example:

> 帮我做个可以玩的桌面解谜游戏，拖动窗口可以改变解法。

Point your agent at this checkout's skill directory, or install the standalone
zip. To create a portable zip from the repository root, run:

```sh
python3 -I skills/childhood-desktop-forge/scripts/package_skill.py childhood-desktop-forge.zip
```

Extract its top-level directory into your client's skills folder. The zip
includes the matching host source, tests and license. The
[scaffold](childhood-desktop-forge/scripts/scaffold.py) works without a separate
checkout and accepts `--from` for development overrides. Generate games in a
new directory outside the skill.

The agent researches a named reference when applicable, selects a testable
decision, builds a small interaction, playtests and packages for the local
platform. See the [host guide](childhood-desktop-forge/references/template.md)
for prerequisites and the [evidence checklist](childhood-desktop-forge/references/verification.md)
for the distinction between a successful build and a tested player.

## Maintenance

Run `python3 -I skills/childhood-desktop-forge/scripts/test_scaffold.py` from
the repository root. Set `FORGE_DOTNET` to the .NET executable to run the
generated Core suites as well. Use [contrasting prompts](childhood-desktop-forge/evals/scenarios.md)
to evaluate agent behavior. Keep examples in evaluations and features in
the host only when they have a documented trigger and a counterexample.

With a licensed Unity editor, run
`python3 -I Tests/ForgeSmoke/test_unity.py "$UNITY" --geometry top` (also
`query` and `solid`). It installs the zip into a temporary directory, checks
that the empty entry and opaque camera setups are rejected and runs an editor
PlayMode lifecycle probe. Test OS transparency, real input and layout-dependent
strategy separately on the native desktop.
