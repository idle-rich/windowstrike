# Self-hosted runner

WindowStrike builds desktop packages on a self-hosted macOS runner instead of
GitHub-hosted runners, because the organization's Actions budget does not cover
hosted macOS builds. The runner executes trusted, repository-owned build
workflows only; it is not a general-purpose CI sandbox.

> [!WARNING]
> This repository is public. A self-hosted runner executes whatever code a
> workflow tells it to run, with the runner user's filesystem and Unity license.
> Never route pull requests, fork code, or other untrusted triggers to it. See
> [Security model](#security-model).

## Current runner

| Property | Value |
| --- | --- |
| Name | `windowstrike-mac` |
| Default labels | `self-hosted`, `macOS`, `ARM64` |
| Custom label | `windowstrike-macos` |
| Operating system | macOS on Apple silicon (ARM64) |
| Scope | Repository `idle-rich/windowstrike` |
| Concurrency | One job at a time |

Workflows select the runner with `runs-on: [self-hosted, windowstrike-macos]`.
The name and the custom label are different things: `windowstrike-mac` is the
display name in **Settings > Actions > Runners**, while `windowstrike-macos` is
the label the workflow matches. GitHub adds the `self-hosted`, `macOS`, and
`ARM64` labels automatically.

The Mac must stay powered on, awake, and online. If it sleeps or goes offline,
queued jobs wait and eventually fail. See
[Keeping the Mac online](#keeping-the-mac-online).

## How release builds run

The desktop workflow
([build-desktop.yml](../.github/workflows/build-desktop.yml)) and its reusable
per-platform workflow
([build-platform.yml](../.github/workflows/build-platform.yml)) run only on:

- a `v*` tag push, such as `v1.0.0`;
- a manual `workflow_dispatch` run from the Actions tab.

Pull requests and ordinary `main` pushes do not reach the self-hosted runner.
The `Core tests` workflow runs on GitHub-hosted Ubuntu for those events, while
the `test` job inside the desktop workflow runs on the self-hosted runner only
for the two trusted triggers above.

Builds invoke the locally installed, locally licensed Unity editor directly:

- no GameCI and no Docker;
- no `UNITY_EMAIL`, `UNITY_PASSWORD`, `UNITY_SERIAL`, or `UNITY_LICENSE` secrets
  are required by the workflow;
- the editor path comes from the repository variable `UNITY_EDITOR`, defaulting
  to
  `/Applications/Unity/Hub/Editor/2021.3.19f1/Unity.app/Contents/MacOS/Unity`.

Both jobs use [build_player.py](../scripts/build_player.py) in a temporary project
under `/private/tmp`. Do not restore a shared `Library` or use a home-based
runner temp directory: Unity can embed those paths into managed DLLs. Only
the checked archive is uploaded. Failed Unity logs stay on the runner.

The macOS job builds `StandaloneOSX`, packages `WindowStrike.app` as
`WindowStrike-<version>-macOS.tar.gz`, and signs before archiving. Tags default to ad-hoc signing unless
[the publisher’s Keychain identity](building.md#macos-signing-and-updates) is configured.
A configured identity must validate. The Windows job cross-builds `StandaloneWindows64` on the same Mac,
which requires the Unity **Windows Build Support** module, and packages
`WindowStrike-<version>-Windows-x64.zip`. Both jobs depend on the Core tests
job. The release job, which has `contents: write`, also runs on this runner for
tag pushes.

## Install and register

### Prerequisites

Install and configure these on the dedicated runner user:

1. macOS with a dedicated local user account. Do not use a personal account.
2. Unity `2021.3.19f1` through Unity Hub, with the macOS build module and the
   **Windows Build Support** module.
3. A Unity license activated for that user. Batch builds fail if the editor
   cannot check out a license.
4. Python 3.9+ for packaging, .NET 8 SDK for the Core tests and Xcode command-line tools for `codesign`.

### Download and configure

Generate the registration token on an administrator workstation where `gh` is
authenticated as a repository admin. Do not install administrator credentials on
the runner:

```bash
# Registration tokens are one-time and expire after one hour.
REGISTRATION_TOKEN="$(gh api -X POST \
  repos/idle-rich/windowstrike/actions/runners/registration-token \
  --jq .token)"
```

Then, as the dedicated runner user, download and configure the runner. Pass the
token into the shell without writing it to disk:

```bash
# Set this to the current runner release version, for example 2.321.0.
RUNNER_VERSION="<runner-version>"

mkdir -p "$HOME/actions-runner"
cd "$HOME/actions-runner"
curl -fLO "https://github.com/actions/runner/releases/download/v${RUNNER_VERSION}/actions-runner-osx-arm64-${RUNNER_VERSION}.tar.gz"
tar xzf "actions-runner-osx-arm64-${RUNNER_VERSION}.tar.gz"

./config.sh \
  --url https://github.com/idle-rich/windowstrike \
  --token "$REGISTRATION_TOKEN" \
  --name windowstrike-mac \
  --labels windowstrike-macos \
  --work _work \
  --unattended
```

Use `--replace` when re-registering a runner with the same name. Do not pass
`--labels self-hosted,macOS,ARM64`; GitHub adds the default labels itself.

### Register as a service

Install the launchd service so the runner starts at login and survives restarts:

```bash
cd "$HOME/actions-runner"
./svc.sh install
./svc.sh start
./svc.sh status
```

Confirm the runner appears as **Idle** under **Settings > Actions > Runners**,
then run a manual `workflow_dispatch` build to validate Unity, Windows Build
Support, and the packaging tools.

## Start, stop, and remove

```bash
cd "$HOME/actions-runner"

# Operational control of the launchd service.
./svc.sh stop
./svc.sh start
./svc.sh status

# Stop and remove the launchd service. This does not deregister the runner.
./svc.sh uninstall

# Deregister the runner from the repository. Generate a fresh removal token
# on an administrator workstation first (see below), then pass it in.
./config.sh remove --token "<removal-token>"
```

Generate a removal token on an administrator workstation, not on the runner:

```bash
gh api -X POST \
  repos/idle-rich/windowstrike/actions/runners/remove-token \
  --jq .token
```

Order matters: stop the service first, then uninstall it, then remove the
registration. If the machine is compromised, also remove the runner in
**Settings > Actions > Runners** after deregistering so no stale entry remains.

## Registration token rotation

Registration and removal tokens are one-time credentials that expire after one
hour. They are not stored by the runner and must never be committed, pasted
into issues, or kept in shell history. Generate a fresh token for every
registration or removal, and let it expire unused if the operation is
cancelled.

The runner's own long-lived credentials live in `$HOME/actions-runner/.runner`
and `$HOME/actions-runner/.credentials`. Treat them like secrets, keep the
runner directory readable only by the runner user, and rotate them by removing
and re-registering the runner. Generate both tokens on an administrator
workstation and pass them to the runner shell without saving them:

```bash
# 1. On the runner: stop and uninstall the service, then remove the registration.
./svc.sh stop
./svc.sh uninstall
./config.sh remove --token "<removal-token>"

# 2. On the runner: reconfigure with a fresh registration token and the same name.
./config.sh \
  --url https://github.com/idle-rich/windowstrike \
  --token "<registration-token>" \
  --name windowstrike-mac \
  --labels windowstrike-macos \
  --work _work \
  --replace \
  --unattended

# 3. Reinstall and start the service.
./svc.sh install
./svc.sh start
```

If a registration token may have leaked, audit **Settings > Actions >
Runners** for unknown runners and remove anything that is not
`windowstrike-mac`.

## Keeping the Mac online

A sleeping or offline Mac makes tag releases stall. Configure the dedicated
runner user so the machine stays reachable:

- keep the Mac on power and disable automatic sleep in **System Settings >
  Energy** (or **Battery**) for the runner user;
- optionally run `caffeinate -dimsu` from a login item or LaunchAgent to keep
  the system, display, disk, and user idle sleep inhibited;
- make sure the launchd service (`./svc.sh start`) is installed and enabled at
  login;
- verify the runner is **Idle** (not **Offline**) before pushing a release tag.

Because the runner handles one job at a time, the macOS and Windows build jobs
queue behind each other. This is expected, not a failure.

## Security model

### Hard rules

This is a public repository. Self-hosted runners are only safe when the set of
people who can cause a job to run is the same set of people who can already
change the repository.

- Never add `pull_request`, `pull_request_target`, `issue_comment`,
  `workflow_run`, or any other trigger that can be influenced by a fork or an
  outside contributor to a job that uses `self-hosted`.
- Never add an untrusted branch `push` trigger to a self-hosted job. Only tags
  and `workflow_dispatch` are trusted here; both require write access.
- Do not run untrusted code, third-party scripts, or artifacts from issues,
  pull requests, or forks on the runner. Do not attach it to unrelated
  repositories or workflow runs.
- Review every change to `.github/workflows/` before merging. A workflow file
  that runs on `v*` tags or `workflow_dispatch` can execute arbitrary commands
  on the runner after a maintainer triggers it.
- Prefer pinning third-party actions to a commit SHA. Actions referenced by a
  moving tag (`@v4`) can change what executes on the Mac; review those updates.
- Keep the runner repository-scoped. Do not share it with other repositories
  or make it organization-wide.

### What the runner can access

A job running on `windowstrike-mac` runs as the runner user and can access:

- the local Unity installation and the activated Unity license (the license
  file and the signed-in Unity Hub keychain entries);
- every file readable by that user, including the checkout, the Actions runner
  credentials, shell profiles, and any personal files left on the account;
- the network and the job's `GITHUB_TOKEN`; build jobs have `contents: read`,
  while the release job has `contents: write`;
- Actions caches, including the `Library` cache uploaded by earlier builds.

Use a dedicated machine, VM, or at minimum a dedicated macOS user for the
runner. Do not store personal browser profiles, SSH keys, cloud credentials,
password-manager data, or Apple/Unity account passwords on that user. The
runner machine should be treated as a build appliance, not a workstation.

### If the runner is compromised

Assume a compromised runner has exposed its Unity license, the runner
credentials, the `GITHUB_TOKEN` available to in-flight jobs, and every file on
the runner user's account. Act immediately:

1. `./svc.sh stop` and `./svc.sh uninstall` to stop accepting jobs.
2. `./config.sh remove` with a fresh removal token, then delete any remaining
   runner entry under **Settings > Actions > Runners**.
3. Revoke the Unity license/session, rotate the Unity account password, and
   remove the machine from Unity Hub licensing.
4. Review recent workflow runs, release assets, and repository settings for
   unauthorized changes.
5. Rebuild on a clean machine or fresh VM; do not reuse the compromised
   account.

For non-runner security issues, follow [SECURITY.md](../SECURITY.md).

## Optional native Windows runner

The Windows package is currently cross-built on the Mac. A native Windows
runner is optional and not configured. If added, use the label
`windowstrike-windows` and keep it under the same rules as the macOS runner.

What it would require:

- a dedicated Windows 11 x64 machine, VM, or local user account that stays
  online and awake;
- Unity `2021.3.19f1` with **Windows Build Support**, licensed for that user;
- the .NET 8 SDK for Core tests and Git for Windows for `shell: bash` steps;
- the `actions-runner-win-x64` package configured with
  `.\config.cmd --url https://github.com/idle-rich/windowstrike --token <token>
  --name windowstrike-windows --labels windowstrike-windows --unattended`,
  installed as a service with `.\svc.cmd install` and `.\svc.cmd start`
  (stop, uninstall, and status work the same way);
- a workflow change so the Windows build job uses
  `runs-on: [self-hosted, windowstrike-windows]` or passes
  `runner: windowstrike-windows` to `build-platform.yml`;
- packaging steps that work on Windows. The current `build-platform.yml`
  build uses bash, Python and macOS temporary paths; a native job should use
  a non-personal temporary root and repeat the privacy checks;
- the same trigger restrictions, dedicated-user isolation, token rotation, and
  removal procedure described above.

A native runner enables Windows-side validation and Authenticode signing, but
it doubles the attack surface and does not replace real Windows 11 acceptance
testing.

## Related documents

- [Build and release](plans/ci-builds.md)
- [Building WindowStrike](building.md)
- [Security policy](../SECURITY.md)
