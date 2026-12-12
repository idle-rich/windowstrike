# Skills

Standalone Claude Code skills maintained in this repository. Keeping them under
`skills/` keeps the packages reviewable and shareable without hiding them in
`.claude/`.

## childhood-desktop-forge

Turns a childhood game reference (坦克大战, 超级玛丽, 赤色要塞, 泡泡龙, 雷电)
into a single-player desktop-interactive Unity mini-game built on WindowStrike's
window geometry and license-cleared assets.

- Entry point: [childhood-desktop-forge/SKILL.md](childhood-desktop-forge/SKILL.md)
- Play contract: [childhood-desktop-forge/references/play-contract.md](childhood-desktop-forge/references/play-contract.md)
- Aliveness: [childhood-desktop-forge/references/aliveness.md](childhood-desktop-forge/references/aliveness.md)
- Scaffold: [childhood-desktop-forge/scripts/scaffold.sh](childhood-desktop-forge/scripts/scaffold.sh)
- License gate: [childhood-desktop-forge/scripts/audit_assets.py](childhood-desktop-forge/scripts/audit_assets.py)
- Recipes: [childhood-desktop-forge/references/recipes/](childhood-desktop-forge/references/recipes/)
- Evals: [childhood-desktop-forge/evals/](childhood-desktop-forge/evals/)

### Use

Claude Code discovers project skills from `skills/` and/or `.claude/skills/`
depending on the client version. If your client only scans `.claude/skills/`,
link the package into that path:

```bash
mkdir -p .claude/skills
ln -s ../../skills/childhood-desktop-forge .claude/skills/childhood-desktop-forge
```

For a user-level install available in every project:

```bash
mkdir -p ~/.claude/skills
ln -s "/path/to/windowstrike/skills/childhood-desktop-forge" \
  ~/.claude/skills/childhood-desktop-forge
```

The scaffold derives the WindowStrike checkout from its own location. When the
skill is installed outside this repository, pass `--from /path/to/windowstrike`
to `scaffold.sh`.
