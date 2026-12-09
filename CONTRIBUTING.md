# Contributing

Thanks for helping improve WindowStrike.

> **Status:** the repository is preparing for public release. The project
> license is not finalized; do not submit external contributions until a root
> `LICENSE` is published.

## Ground rules

- Be respectful; see [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md).
- Do not add copyrighted game assets, Contra assets, paid Asset Store packages,
  or code with unclear licensing.
- Do not add telemetry or read window titles, text, selections, screenshots or
  file contents. See [PRIVACY.md](PRIVACY.md).
- Report security issues privately per [SECURITY.md](SECURITY.md).

## Development setup

- Unity `2021.3.19f1`; see [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt).
- Open the project in Unity Hub.
- Core tests do not need a Unity license:

  ```bash
  dotnet test Tests/WindowStrike.Core.Tests/WindowStrike.Core.Tests.csproj \
    --configuration Release
  ```

- Unity EditMode tests: **Window → General → Test Runner**.
- Builds: use the `WindowStrikeBuild` editor methods. CI details are in
  [docs/plans/ci-builds.md](docs/plans/ci-builds.md).
- Windows 11 real-machine validation is still pending.

## Architecture

- `Assets/WindowStrike/Core`: pure C#, no UnityEngine/Win32; keep
  `noEngineReferences: true`.
- `Assets/WindowStrike/Runtime`: Unity and platform adapters.
- `Assets/WindowStrike/Tests`: pure-logic EditMode tests.
- `Assets/Data`, `Assets/Scenes`, `Assets/Mirror`: upstream/internal-reference;
  do not extend them without recording provenance.
- Desktop capture must read geometry only; never titles, text, screenshots or
  file contents.

## Asset policy

- Use original or explicitly licensed assets only.
- Record source and license in
  [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) and
  [docs/provenance.md](docs/provenance.md).
- Do not add Sirenix/Odin Inspector, Contra art/audio, or other
  non-redistributable assets.
- Mirror and DOTween redistribution requires review before any public release.

## Pull requests

- One focused change per PR.
- Describe behavior, risks, privacy impact and the test plan.
- Run Core tests; run Unity EditMode tests when touching runtime/editor code.
- Do not commit secrets, `.ulf` files, tokens or personal data.
- Update documentation when behavior changes.
- CI must pass.

## Commit style

- Imperative subject, optional body.
- Reference issues when applicable.
