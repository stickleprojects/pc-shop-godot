# Spec: Early desktop export for playtesting

Intent: ./intent.md

## Summary

A manually started GitHub Actions release workflow exports the game for 64-bit Windows and Linux from the pinned Godot .NET version and its pinned export templates, smoke-tests each export on a runner of its own OS, and only then publishes both zips as a GitHub Release. The version is a semantic version worked out from the conventional PR titles merged since the last release (first release `v0.1.0`), and the commit is tagged `v<version>`. The release is a pre-release by default. Each zip carries the asset credits and Godot's MIT notice, and the Release page carries release notes and run instructions, including the Windows SmartScreen warning. Ordinary CI never exports or publishes.

## Requirements

- R1. A player can download a zip for 64-bit Windows and a zip for Linux from a GitHub Release on this repo, and run the game by unzipping it and starting the executable, with no Godot and no .NET installed (the export carries its own runtime).
- R2. A release is made only when the release workflow is started by hand; pull request and merge-to-main CI runs never export or publish anything.
- R3. The workflow works out the version as a semantic version `MAJOR.MINOR.PATCH` from the conventional PR titles merged since the last release (`feat` raises the minor number, `fix` the patch number, a breaking change the major number), the first release being `0.1.0`, and tags the released commit `v<version>`, with nobody typing a number.
- R4. The workflow has a pre-release option, on by default, and a pre-release is marked as a pre-release on the Release page.
- R5. Before publishing, the workflow smoke-tests each exported build, the Windows build on a Windows runner and the Linux build on a Linux runner, checking that the game loads its main scene and runs for a few seconds without an error, and if either fails, nothing is published.
- R6. The export is made in CI with the Godot version pinned in `tools/godot/version.env`, and the .NET export templates are downloaded and checked against a pinned SHA512, the same way as the editor, so the export does not depend on a developer's machine.
- R7. The exported game contains no test code.
- R8. Each zip carries the asset credits (each sourced asset's source, author and licence, from the `README.md` files beside the assets) and Godot's MIT licence notice.
- R9. Each Release carries release notes built from the PR titles, and instructions on how to run the game, including the one-time Windows SmartScreen warning ("More info", then "Run anyway") for an unsigned executable.
- R10. The change adds an installer-free, unsigned export only: it adds no code signing or installer, and it leaves the Compatibility renderer as it is.

## Acceptance criteria

- AC1 (R1): `export_presets.cfg` defines a Windows Desktop preset (x86_64) and a Linux preset (x86_64), each exporting to an executable that embeds the .NET runtime; a test reads the file and fails if either preset is missing or is not 64-bit.
- AC2 (R1): after running the release workflow's export steps in CI, the workflow's artifacts include one zip for Windows and one for Linux, and the published Release lists both as downloadable assets.
- AC3 (R1): on a runner with no Godot and no .NET installed, unzipping the Linux zip and starting its executable runs the game, and the same holds for the Windows zip on a Windows runner (this is the smoke test of AC9, run on a clean runner).
- AC4 (R2): the release workflow's only trigger is `workflow_dispatch`; a test over `.github/workflows/` fails if it has any other trigger (`push`, `pull_request`, `schedule`, …).
- AC5 (R2): no workflow other than the release workflow contains an export or release step (export command, `gh release`, tag push); a test over `.github/workflows/` fails if one does.
- AC6 (R3): a version script, run on a fixture of merged PR titles since the last tag, prints the next version: a `feat` title raises the minor number, a `fix` title the patch number, and a breaking change (`!` or a `BREAKING CHANGE`) the major number, with the highest of them winning and the lower numbers reset.
- AC7 (R3): the version script, run on a repo with no earlier `v*` tag, prints `0.1.0`.
- AC8 (R3): the workflow tags the released commit `v<version>` using the script's output, and the workflow has no input that takes a version number.
- AC9 (R4): the workflow has a boolean pre-release input that defaults to true; a run with it true publishes a Release marked as a pre-release, and a run with it false publishes one that isn't (checked in the workflow's publish step with the GitHub API, and by a test of the publish step's arguments for each value).
- AC10 (R5): the workflow starts the exported Windows build on a Windows runner and the exported Linux build on a Linux runner, each for at least a few seconds, and passes only if the game logs that it loaded its main scene and exits or is stopped with no error in its output.
- AC11 (R5): the publish job needs both smoke-test jobs; a test over the workflow fails if the publish job's `needs` omits either, and a smoke test forced to fail (a build with a broken main scene) leaves the run with no tag and no Release created.
- AC12 (R6): `tools/godot/version.env` pins the export templates' version and zip SHA512, the SHA512 appears in `SHA512-SUMS.txt`, and `tools/fetch_godot.sh` fails (exit non-zero, nothing installed) when a downloaded templates archive does not match it.
- AC13 (R6): the release workflow gets Godot and the export templates through `tools/fetch_godot.sh` and the pinned version in `version.env`, and contains no other Godot version number; a test over the workflow fails otherwise.
- AC14 (R6): the workflow pins every action it uses the same way as the other workflows (by commit SHA); a test over `.github/workflows/` fails if the release workflow has an unpinned action.
- AC15 (R7): the exported Windows and Linux builds are made with the `ExportRelease` configuration, and a test that lists each zip's contents fails if any file from `tests/` or any test assembly (GdUnit4, xUnit) is in it.
- AC16 (R8): each zip contains a credits file that includes the source URL, author and licence of every sourced asset, one entry per `README.md` beside the assets; a test fails if an asset `README.md` has no matching entry in the credits file.
- AC17 (R8): each zip contains Godot's MIT licence text (with its copyright notice) in a notices file; a test fails if the file is missing from either zip.
- AC18 (R9): the Release body contains release notes listing the PR titles merged since the last release; a test of the notes script on a fixture of titles checks that each title appears.
- AC19 (R9): the Release body contains instructions on how to unzip and run each build and the Windows SmartScreen steps ("More info", then "Run anyway"); a test fails if the text is missing either phrase.
- AC20 (R10): the export presets set no code signing, there is no installer step in the workflow, and `project.godot` still selects the Compatibility renderer; a test fails if any of these changes.

## Policy concerns

- `sdlc-security-policy` (placeholder, supply chain and external dependencies): the workflow downloads Godot and export templates from the internet and publishes to a public repo. The intent already meets this by checking every download against a pinned SHA512 and pinning actions (R6, AC12 to AC14). The workflow needs `contents: write` to tag and publish; it should hold no wider permissions and no secrets other than the default `GITHUB_TOKEN`. No conflict between policies found.
- Publishing is outward-facing and public: it happens only on a person's manual start (R2).

## Out of scope

- Code signing, an installer, saving, menus and settings (kept for M7, First release).
- macOS builds, 32-bit Windows, Windows older than 10.
- Switching away from the Compatibility renderer (M3 planning).
- Smoke tests in ordinary CI: they run only in the release workflow.
- Moving the models out of `assets/models/models.blend`, or any change to the game itself.

## Product owner decisions

Decided by Kieron on 15 Dec 2026, in the review of PR #44:

- **Saving, menus and settings** are out of scope, not requirements: they were removed from R10, which kept only the clauses AC20 tests (no code signing, no installer, the Compatibility renderer unchanged). The Out of scope list already names them, kept for M7.
