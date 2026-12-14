# Intent: CI tooling for the AWS build runners

<!-- Stage 1 (Plan). Drafted by Claude from the originator's brainstorm, corrected by the
originator, accepted by the product owner. Merging this file triggers spec generation. -->

Originator: Kieron
Product owner: Kieron
Milestone: M1
Adjustment: 0002-aws-runner-tooling
Kind: tooling

## Problem

On 14 Dec 2026 Kieron decided to move pc-shop-godot's CI `check` job onto the stickleprojects AWS build runners: option A, on c7i.xlarge spot, about US$3 a month (aws-build-runner PR #172). Two things in our CI stand in the way:

- **The setup step needs root.** `.github/actions/setup-stack/action.yml` runs `sudo apt-get install` for xvfb and the Mesa libraries on every run. The AWS runners give jobs no sudo, so the step fails there.
- **Godot is downloaded on every run, and its checksum isn't pinned.** `tools/fetch_godot.sh` downloads the Godot 4.7.2 .NET build (about 220 MB unpacked) and checks it against `SHA512-SUMS.txt`, downloaded from the same release page. That catches a corrupt download, but not a tampered release. The version is written in two places, `Makefile` and `tools/fetch_godot.sh`, and nothing outside the repo can read them. Setup takes about 45 s of each 3.5 min run.

The AWS runner image will have these tools preinstalled (baked). Our CI has to use them when they're there, and still work on GitHub's own runners and on the laptop.

## Proposed outcome

- **One pinned version file.** `tools/godot/version.env` holds `GODOT_VERSION` and `GODOT_MONO_ZIP_SHA512`, the SHA512 of the Linux .NET zip. The Makefile and `tools/fetch_godot.sh` read the version from it, and the version is written nowhere else.
- **The download is checked against the pinned SHA512.** `tools/fetch_godot.sh` refuses a zip whose SHA512 differs from `version.env`, whatever the release's own `SHA512-SUMS.txt` says.
- **No sudo when the packages are there.** setup-stack skips its `apt-get` step when `dpkg -s` finds every package it needs, and runs it as today otherwise.
- **Nothing changes elsewhere.** `make check` gives the same results on GitHub's hosted runners, on the laptop (`make setup`, `make test`, `make frames`) and on an AWS runner with the baked tools.

## Affected users and systems

- The CI `check` job (`.github/workflows/sdlc-ci.yml`, through `.github/actions/setup-stack/action.yml`) on GitHub-hosted runners now, and on the AWS pool once Kieron sets `SDLC_RUNNER_HEAVY`.
- The laptop's `make setup` and every make target that finds Godot through `GODOT`.
- The aws-build-runner bake. It reads `tools/godot/version.env`, verifies the zip against it, unzips it to `/opt/godot/<GODOT_VERSION>/` (read-only to the runner user) and writes `zip.sha512` there. That interface is agreed with the aws-build-runner session and recorded in its PR #172.
- No game code, scenes or assets change, and players see nothing.

## Constraints

- **Tooling path:** the code stays inside `Tooling paths:` (`tools/`, `.github/actions/`, `Makefile`).
- **CI files need Kieron's approval and a hand merge.** `.github/actions/setup-stack/action.yml` is one.
- **Keep the agreed interface:** the file name and keys, the `/opt/godot/<GODOT_VERSION>/` layout and `zip.sha512`. Any change to it has to be agreed with the aws-build-runner session first.
- **One package list.** The apt list stays the seven packages setup-stack installs today (`xvfb libgl1-mesa-dri libglx-mesa0 libxi6 libxcursor1 libxrandr2 libxinerama1`), unless the plan finds a reason to change it. If it changes, the aws-build-runner session must be told.
- **The shared laptop:** heavy checks run through `~/.local/bin/heavy`.

## Scope change (14 Dec 2026)

After deciding to make the repo public, Kieron chose to stay on GitHub-hosted runners (aws-build-runner PR #174, option D): they're free for public repos, and self-hosted runners on a public repo add exposure. So the baked-Godot outcome (use `/opt/godot/<GODOT_VERSION>/` when its `zip.sha512` matches) and "faster setup on AWS" are dropped. The pinned version file, the pinned checksum and the apt skip stay: they're worth having on any runner. Caching the Godot download and NuGet packages on hosted runners is a follow-up change, 0004-ci-cache.

## Open questions

- None for the product owner. A Dockerfile to the aws-build-runner contract (its `MACHINE-REGISTRATION.md`, sections 3–6) is left to a later change, when its container work and checker exist (Kieron, 14 Dec 2026).
