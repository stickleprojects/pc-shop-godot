# Plan: Cache the Godot download and NuGet packages in CI

<!-- Stage 3 (Build). Produced in plan mode against intent.md, approved by the engineer before any code is written. -->

Spec: none (tooling path)
Approved: Kieron, 2026-12-14

## Context

CI `check` stays on GitHub-hosted runners (aws-build-runner #174). Setup takes about 45 s. Measured on main's last run: Godot download, check and unzip about 4.4 s, `dotnet restore` about 5 s, both repeated every run. Kieron asked to cache just these two (intent: `changes/0004-ci-cache/intent.md`, outcomes O1–O4). This builds on 0002 (PR #14): `tools/godot/version.env`, `tools/fetch_godot.sh` checking the zip against the pinned SHA512, and `.github/actions/setup-stack/action.yml` calling it. The build starts once #14 merges (merge main into `build/0004-ci-cache` first).

## Approach

All inside `Tooling paths:`.

1. **setup-stack: two `actions/cache@v4` steps** before the bash step, both under the same "needs Godot" condition as the bash step (skipped for `none`/`validate`/`commit`):
   - Godot: `path: .tools/godot`, `key: godot-${{ runner.os }}-${{ hashFiles('tools/godot/version.env') }}`. No `restore-keys`: only an exact match for the pinned version and checksum is restored.
   - NuGet: `path: ~/.nuget/packages`, `key: nuget-${{ runner.os }}-${{ hashFiles('**/*.csproj', 'Directory.Build.props', 'global.json') }}`, `restore-keys: nuget-${{ runner.os }}-`. A partial restore is safe, because `dotnet restore` tops it up from nuget.org.
   - actions/cache saves only when the job succeeds, and caches from a fork PR or another branch can't overwrite main's.
2. **`tools/fetch_godot.sh`: a verified marker.** After a download passes the pinned check, write the zip's SHA512 to `$dest/$folder/.zip.sha512`. Reuse an existing exe only when that marker equals `GODOT_MONO_ZIP_SHA512`, and say so on stderr (`fetch_godot: reusing verified …`). Otherwise remove the folder and download and verify afresh. This keeps a cached or old folder from bypassing the pin. Side effect: the laptop's current `.tools/godot` has no marker, so it re-downloads once (about 150 MB), then is marked.
3. **Tests** in `tools/tests/run.sh`, two new cases plus a guard:
   - `reuse_requires_marker`: an exe with no marker, or a wrong one, is replaced by a fresh verified download (fake release over `file://`).
   - `reuse_with_marker`: an exe with the right marker is reused, with `GODOT_BASE_URL` pointing nowhere, so any download would fail.
   - `setup_stack_cache_keys`: setup-stack has exactly the two cache steps. The Godot key hashes `tools/godot/version.env` and has no `restore-keys`. The NuGet key hashes the project files. Both sit under the needs-Godot condition. (A text check on the YAML, the level available without running Actions.)

Build or adopt: `actions/cache` is GitHub's standard cache action and is adopted. `setup-dotnet`'s built-in `cache:` isn't used, because it needs `packages.lock.json` files this repo doesn't have, and adding lock files is more change than this needs.

## Steps

1. fetch_godot.sh marker, plus `reuse_requires_marker` and `reuse_with_marker`; `make lint test-tools` green. Commit `chore(0004-ci-cache): ...`.
2. The setup-stack cache steps plus `setup_stack_cache_keys`; `heavy make local-check` green. Commit `ci(0004-ci-cache): ...`. Push. On the PR, re-run `check` once after the first run, so the second run hits both caches. Put both runs' timings in the PR.

## Verification

- **Definition of done:** Any code, Command or CLI.
  - Any code: shellcheck-clean, and the new cases fail without the change.
  - Command or CLI: `run.sh` runs `fetch_godot.sh` as CI does, including the failure path that replaces an unverified folder.
- O1 Godot from cache, key follows version.env: `reuse_with_marker` (no download on reuse) and `setup_stack_cache_keys` (the key hashes version.env, exact match only). In CI, the PR's second `check` run logs `Cache restored from key: godot-Linux-…` and `fetch_godot: reusing verified …`, with no download.
- O2 NuGet from cache: `setup_stack_cache_keys` (the key hashes the project files). In CI, the second run logs `Cache restored from key: nuget-Linux-…`.
- O3 a miss behaves as today: the PR's first `check` run (no cache yet for this key on the branch) downloads, verifies and passes. `reuse_requires_marker` shows an unverified folder is never trusted. `heavy make local-check` exits 0.
- O4 the saving shows: setup-stack step durations of the first and second runs, from `gh run view --json jobs`, quoted in the PR body. The expected gain is about 8–9 s.
- Constraint (a cache never weakens the pin): `reuse_requires_marker`.

## Descopes

None.

## Risks

- **The laptop re-downloads Godot once** (about 150 MB) when the marker check first runs. It's a one-off, and later runs are marked.
- **Cache storage:** the Godot folder is about 220 MB and NuGet a few hundred MB, within GitHub's 10 GB per repo. Old keys are evicted automatically.
- **A cache from a PR branch** is scoped to that branch, and can't poison main's.
- Architecture decision needed: none (no ADR trigger met; `actions/cache` is standard CI plumbing).
