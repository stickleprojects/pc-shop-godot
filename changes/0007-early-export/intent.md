# Intent: Early desktop export for playtesting

<!-- Stage 1 (Plan). Drafted by Claude from the originator's brainstorm, corrected by the
originator, accepted by the product owner. Merging this file triggers spec generation. -->

Originator: Kieron
Product owner: Kieron
Milestone: M2
Adjustment: 0006-early-export

## Problem

The game can only be played from a checkout of this repo, with the Godot .NET editor that `make setup` downloads. No one without the dev setup can play it, so M2's exit criterion "A first-time player finishes the loop in under 5 minutes (a playtest)" can't be tested on an ordinary PC. Windows players can't run it at all. Desktop exports are planned for M7 (First release), which is far off and still a draft.

## Proposed outcome

- A playable build of the game for 64-bit Windows and for Linux can be downloaded as a zip from a GitHub Release on this repo. A player needs nothing installed: no Godot and no .NET (the export carries its own runtime). They unzip it and run the executable.
- A release is made only when someone starts the release workflow by hand. Ordinary CI runs (pull requests, merges to main) never export or publish anything.
- The version number is worked out automatically, as a semantic version (`MAJOR.MINOR.PATCH`) from the conventional PR titles merged since the last release (`feat` raises the minor number, `fix` the patch number, a breaking change the major number). The workflow tags the commit `v<version>`, and nobody types a number. The first release is `v0.1.0`.
- The workflow has a pre-release option, on by default. A pre-release is marked as such on the Release page, so a playtest build doesn't read as a finished version.
- Before publishing, the release workflow smoke-tests each exported build: it starts the Windows build on a Windows runner and the Linux build on a Linux runner, and checks that the game loads its main scene and runs for a few seconds without an error. If either fails, nothing is published.
- The export is made in CI from the pinned Godot version (`tools/godot/version.env`). The .NET export templates are downloaded and checked against a pinned SHA512, the same way as the editor, so a release is reproducible and never depends on a developer's machine.
- The exported game contains no test code (the `ExportDebug` and `ExportRelease` configurations already leave it out).
- Each zip carries the asset credits (each sourced asset's source, author and licence, from the `README.md` files beside the assets) and Godot's MIT licence notice, which its licence requires a game to include.
- Each Release says what's in it (release notes from the PR titles), and how to run it, including the one-time Windows SmartScreen warning ("More info", then "Run anyway") for an unsigned executable.

## Affected users and systems

- Playtesters and anyone Kieron shares a link with: they download from the Release page.
- Kieron: starts the release workflow by hand to publish a build, choosing whether it's a pre-release.
- New files: Godot's `export_presets.cfg` (Windows and Linux presets), and a release workflow in `.github/workflows/`.
- `tools/fetch_godot.sh`, `tools/godot/version.env` and `SHA512-SUMS.txt`: they also fetch and pin the export templates.
- GitHub Releases on the public `stickleprojects/pc-shop-godot` repo: anyone can see and download them.

## Constraints

- No installer, no code signing, and no saving, menus or settings: those stay in M7 (First release).
- Targets as in `CLAUDE.md`: Linux and Windows desktop. 64-bit Windows 10 and 11 only.
- The Compatibility renderer stays (it needs OpenGL 3.3). This change doesn't revisit it: a renderer switch is for M3 planning.
- CI runs on GitHub's hosted runners, which have no GPU, and pins actions as the other workflows do.
- Every asset in the build is already ours or licensed for use in the game (`CLAUDE.md`), so publishing a build needs only the credits and notices above.

## Open questions

None. Kieron answered the drafting questions on 15 Dec 2026: the smoke test runs only in the release build, version numbers are automatic semantic versions, the zips carry the credits and Godot's notice, and pre-release is an option on the workflow.
