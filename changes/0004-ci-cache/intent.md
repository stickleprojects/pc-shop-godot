# Intent: Cache the Godot download and NuGet packages in CI

<!-- Stage 1 (Plan). Drafted by Claude from the originator's brainstorm, corrected by the
originator, accepted by the product owner. Merging this file triggers spec generation. -->

Originator: Kieron
Product owner: Kieron
Milestone: M1
Adjustment: 0003-ci-cache
Kind: tooling

## Problem

CI's `check` job runs on GitHub-hosted runners (Kieron's decision on 14 Dec 2026, aws-build-runner PR #174), and its setup step takes about 45 s of each 3.5 min run. Two parts of that are downloads repeated on every run: the Godot .NET build (about 4.4 s to download, check and unzip) and the NuGet packages (`dotnet restore`, about 5 s). The rest is installing the .NET SDK, apt, the build and Godot's import, which caching these two doesn't touch.

## Proposed outcome

- **Godot is restored from the cache.** On a cache hit, setup restores `.tools/godot/` and `tools/fetch_godot.sh` reuses it, downloading nothing. The cache key changes whenever `tools/godot/version.env` changes, so a new version or checksum always downloads and verifies afresh.
- **NuGet packages are restored from the cache.** On a cache hit, `dotnet restore` finds its packages locally. The key changes whenever a project file, `Directory.Build.props` or `global.json` changes.
- **A miss behaves as today.** With no cache, or a stale one, setup downloads, verifies and builds exactly as it does now, and `make check` gives the same results.
- **The saving shows in CI.** On a run with both caches hit, the logs say so, and setup is several seconds faster than the same run without them (about 8–9 s expected).

## Affected users and systems

- The CI `check` job, through `.github/actions/setup-stack/action.yml`, on GitHub-hosted runners. GitHub's Actions cache is free for public repos.
- No game code, and nothing on the laptop.

## Constraints

- **Tooling path:** the code stays inside `Tooling paths:` (`tools/`, `.github/actions/`, `Makefile`).
- **CI files need Kieron's approval and a hand merge.**
- **Builds on 0002-aws-runner-tooling** (the pinned version file, PR #14). The build starts once that merges.
- **The cache must not weaken the pinned checksum:** a cached Godot is only ever one that `fetch_godot.sh` downloaded and verified under the same `version.env`.
- **Scope:** Godot and NuGet only (Kieron, 14 Dec 2026). Not apt packages, and not Godot's `.godot/` import data, which risks a stale import hiding asset problems.

## Open questions

- None for the product owner.
