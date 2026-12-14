# Plan: CI tooling for the AWS build runners

<!-- Stage 3 (Build). Produced in plan mode against intent.md, approved by the engineer before any code is written. -->

Spec: none (tooling path)
Approved: Kieron, 2026-12-14

## Scope change (14 Dec 2026)

Kieron chose to stay on GitHub-hosted runners (aws-build-runner PR #174). The baked-Godot lookup (`/opt/godot`, `zip.sha512`, `GODOT_BAKED_ROOT`) and its two test cases are dropped from this plan, along with the AWS timing human check. The rest is unchanged. Caching on hosted runners is change 0004-ci-cache.

## Context

Kieron moved CI `check` onto the stickleprojects AWS runners (aws-build-runner PR #172, option A). Their runners have no sudo and will have the tools preinstalled (baked). Today `.github/actions/setup-stack/action.yml` runs `sudo apt-get install` every run, and `tools/fetch_godot.sh` downloads Godot every run and checks it against a SHA512 fetched from the same release page. The version is written in three places (`Makefile:8`, `tools/fetch_godot.sh:6`, `setup-stack` env). Intent: `changes/0002-aws-runner-tooling/intent.md` (its Proposed outcome statements are the acceptance checks O1–O6 below). Interface agreed with aws-build-runner: `tools/godot/version.env` (GODOT_VERSION, GODOT_MONO_ZIP_SHA512), baked Godot at `/opt/godot/<GODOT_VERSION>/` with `zip.sha512`, apt skip by `dpkg -s`.

## Approach

All code inside `Tooling paths:` (tools/, .github/actions/, Makefile).

1. **`tools/godot/version.env`** (new): plain `KEY=value` lines, valid both as shell and as a make include:
   `GODOT_VERSION=4.7.2-stable`, `GODOT_MONO_ZIP_SHA512=1855960b27ee3ef5e66e5e228cced69d55637b24334a7411162687dcd077d8f9f645348cdb8eae984bec8135d49ed855a1e3a16476786b8bce60774fd8402d13` (the 128-hex value from the release's SHA512-SUMS.txt for `Godot_v4.7.2-stable_mono_linux_x86_64.zip`, read 14 Dec 2026).
2. **Makefile:** `include tools/godot/version.env` replaces `GODOT_VERSION ?= 4.7.2-stable` (a command-line `GODOT_VERSION=` still overrides). `setup` calls `tools/fetch_godot.sh` without passing the version. New `test-tools` target runs `tools/tests/run.sh`; `lint` adds `shellcheck tools/*.sh tools/tests/*.sh`; `check` gains `test-tools`.
3. **`tools/fetch_godot.sh`:** sources `version.env` (path relative to the script); no version literal. Order:
   - `.tools/godot/<folder>/<exe>` already there → print it (unchanged behaviour on the laptop).
   - Else download the zip (base URL overridable by `GODOT_BASE_URL` for tests), check `sha512sum` against the pinned value, refuse with exit 1 and a message naming both hashes on a mismatch; no longer downloads SHA512-SUMS.txt.
4. **`tools/ci_packages.sh`** (new, called by setup-stack): holds the package list once; if `dpkg -s <all>` succeeds → `echo "ci_packages: all present, skipping apt"`; else `sudo apt-get update && sudo apt-get install -y …` as today. Package list = today's seven **plus `shellcheck`** (step 2's lint needs it; ubuntu-latest has it, the AWS image must too) → aws-build-runner is told the new list of eight.
5. **setup-stack:** drop the `GODOT_VERSION` env; call `tools/ci_packages.sh` (inside the existing `command -v apt-get` guard) and `tools/fetch_godot.sh`.
6. **Docs:** README build section and CLAUDE.md's Godot line mention `tools/godot/version.env` as the one place the version lives. (CLAUDE.md/README are outside `Tooling paths:`; if the path check refuses them, the doc lines move to a follow-up docs PR — say so in the PR.)

Build or adopt: bats/shunit2 would give a test framework for the shell tests; not adopted — six small cases in one plain bash script with `set -e` assertions, no new dependency (and nothing to bake). shellcheck is the widely used linter and is adopted.

## Steps

1. version.env, fetch_godot.sh rewrite, Makefile include + `test-tools` + shellcheck lint, `tools/tests/run.sh` with the cases below; `make lint test-tools` green.
2. ci_packages.sh, setup-stack edit, docs; `heavy make local-check` (and `make check` once through heavy) green; tell aws-build-runner the path and package list.

## Verification

- **Definition of done:** Any code, Command or CLI, Data or schema
  - Any code: the scripts are shellcheck-clean (`make lint`) and every case below fails without the change.
  - Command or CLI: `tools/tests/run.sh` runs `fetch_godot.sh` and `ci_packages.sh` as CI does, checking output and exit codes, including a failure (`refuses_bad_zip`).
  - Data or schema: `version_only_in_env` checks version.env's format (exactly two keys, a 128-hex SHA512).
- O1 one version file: `tools/tests/run.sh` case `version_only_in_env`: `grep -rn '4\.7\.2' Makefile tools/*.sh .github/actions/` finds nothing; `version.env` has exactly the two keys, GODOT_VERSION non-empty, SHA512 matches `^[0-9a-f]{128}$`; `make -pn | grep '^GODOT_VERSION'` shows the file's value.
- O2 pinned SHA refused on mismatch: case `refuses_bad_zip`: `GODOT_BASE_URL=file://<tmp>` serving a fake zip → exit 1, message names the expected hash, nothing unpacked into dest.
- O2 good zip accepted: case `accepts_pinned_zip`: a fake zip with a temp version.env pinning its hash (script takes `GODOT_VERSION_ENV` for tests) → unpacked, exe path printed.
- O4 apt skip: case `packages_present_skips`: stub `dpkg` (exit 0) and `sudo` (records calls) first on PATH → no `sudo` call; case `packages_missing_installs`: stub `dpkg` exit 1 → `sudo apt-get install -y` with all eight packages recorded.
- O5 nothing else changes: CI `check` on the PR (GitHub-hosted, packages absent → apt runs, Godot downloaded and checked) green; `~/.local/bin/heavy make local-check` exit 0 on the laptop (existing `.tools/godot` reused); `make setup` in a clean worktree downloads and verifies.

## Descopes

None.

## Risks

- shellcheck added to the CI package list: ubuntu-latest already has it, so the apt step installs nothing new there.
- CLAUDE.md/README edits may fall outside the path check (see Approach 6).
- No architecture decision: no framework, service or datastore; ADR 0001 (C#, Godot .NET) untouched. Architecture decision needed: none (no ADR trigger met).
