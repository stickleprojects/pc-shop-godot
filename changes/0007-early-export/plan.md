# Plan: Early desktop export for playtesting

Spec: ./spec.md
Approved: Kieron, 2026-12-15

## Context

The game runs only from a dev checkout, so M2's playtest exit criterion can't be tried on an ordinary PC, and Windows players can't run it at all (intent.md). This change adds a hand-started release workflow that exports Windows and Linux builds from the pinned Godot, smoke-tests each on its own OS, and publishes both zips as a GitHub Release with an automatic semantic version, pre-release by default.

Decisions made while planning (Kieron, 15 Dec 2026), where the spec's text didn't match the repo:
- **AC14:** the other workflows pin actions by major tag (`@v7`), not by SHA. The release workflow pins every action by full commit SHA (with a `# vN` comment), stricter than the rest because it holds `contents: write` and publishes publicly.
- **AC10 vs Out of scope ("any change to the game itself"):** one diagnostic line is added: `Main._Ready` prints `PcShop: main scene ready`. No gameplay change.
- **AC12:** "SHA512-SUMS.txt" means Godot's upstream release file. The repo has none (CLAUDE.md's mention is stale since 0002). The release workflow downloads it and fails if either pin is missing from it. Templates SHA512, read from it on 15 Dec 2026: `bb5c41d72370ed743660361f6228006f808ab04ca33abdc545d740b044f3fe057f32ae8cb7873a1bc86ddcd82ae683b9f6dfdfe4179852f2c0f1acde2ff6bd5a` (`Godot_v4.7.2-stable_mono_export_templates.tpz`, 1.2 GB).

## Approach

- **Workflow** `.github/workflows/release.yml` (not `sdlc-`: the sync owns those). Only trigger `workflow_dispatch`, with three inputs and no version input: `branch` (string, default `main`, the branch to release from), `prerelease` (boolean, default true) and `dry_run` (boolean, default false: everything except publish, for trying a branch first). Top-level `permissions: contents: read`; only the publish job has `contents: write`. Uses only `GITHUB_TOKEN`. `concurrency: release` with no cancelling. Jobs:
  1. `version` (ubuntu): checks out `inputs.branch` with full history and tags, and fails clearly if there's no such branch. Resolves the branch to one commit SHA, which every later job checks out, so a push mid-run can't mix commits. Runs `tools/release/pr_titles.sh`, then `next_version.sh`, then `release_notes.sh`. Outputs the version and SHA, and uploads the notes as an artifact. Fails early with "nothing to release" when a tag exists and no feat, fix or breaking title has merged since.
  2. `export` (ubuntu, needs version): `setup-stack` (SDK + Godot via `fetch_godot.sh`, as CI). `tools/release/check_upstream_sums.sh` checks both pins appear in Godot's SHA512-SUMS.txt. An `actions/cache` keyed on `version.env` holds the templates, then `fetch_godot.sh --templates`. `$GODOT --headless --export-release "Windows Desktop"` and `"Linux"` (the ExportRelease configuration, so no test code). `package.sh` builds each zip, with the notes from the version job; `check_zip.sh` checks each. Uploads both zips as artifacts.
  3. `smoke-linux` (ubuntu, needs export): `ci_packages.sh` (xvfb + Mesa), unzips, then `xvfb-run tools/release/smoke.sh`.
  4. `smoke-windows` (windows-latest, needs export): unzips, then `smoke.sh` in Git Bash on the `_console.exe` wrapper. It renders for real: Compatibility falls back to ANGLE on D3D11 (WARP) when the runner has no OpenGL 3.3.
  5. `publish` (needs version, smoke-linux, smoke-windows; `if: ${{ !inputs.dry_run }}`): `tools/release/publish.sh` runs `gh release create v<version> --target <resolved sha> [--prerelease] --notes-file <notes>` with both zips. gh creates the tag here, so a failed smoke test means no tag and no Release. It then reads the Release back (`gh release view --json isPrerelease,assets,tagName`) and fails if the flag, the two assets or the notes in the body (the first title and "Run anyway") are wrong.
- **Templates:** `version.env` gains `GODOT_TEMPLATES_TPZ_SHA512`. The version is `GODOT_VERSION`, since templates must match the editor. `fetch_godot.sh --templates [dest]` follows the same pattern as the editor: verified marker or download, check the SHA512 (exit 1, nothing installed, on a mismatch), then extract only `version.txt`, `linux_release.x86_64`, `windows_release_x86_64.exe` and `windows_release_x86_64_console.exe` into `${XDG_DATA_HOME:-~/.local/share}/godot/export_templates/<ver>.mono/` (dest overridable for tests).
- **`export_presets.cfg`:** "Windows Desktop" and "Linux", both `binary_format/architecture="x86_64"`, `codesign/enable=false`, console wrapper exported, output to `build/<os>/` (git-ignored). A Godot .NET export is self-contained: the runtime goes in the `data_PcShop_*` folder beside the exe, and the zip takes the whole folder.
- **Zip contents:** the export, `CREDITS.txt` (`credits.sh`: one entry per `assets/**/README.md`, failing if one lacks a source, author or licence line), `NOTICES.txt` (Godot's `LICENSE.txt` and third-party `COPYRIGHT.txt` from the 4.7.2-stable tag, committed under `tools/release/notices/` with a README naming the source URLs, plus the .NET runtime's `LICENSE.TXT` and `ThirdPartyNotices.TXT` from the SDK's dotnet root, since the self-contained runtime ships in the zip), `HOW-TO-RUN.txt`, and `RELEASE-NOTES.txt` (the same text as the Release body). Names: `pc-shop-<ver>-windows-x86_64.zip`, `pc-shop-<ver>-linux-x86_64.zip`.
- **Version:** the last version is the highest `v*` tag in the repo, whichever branch it's on, so a release from another branch never makes main reuse its number. `pr_titles.sh [since-tag]` prints the PR title from each first-parent merge commit's body since the newest `v*` tag reachable from the branch (all of them if there is none). PRs merge with merge commits, and the title is the body's first line. `next_version.sh [last-version]` reads titles on stdin. With no last version it prints `0.1.0`. Otherwise the highest bump wins: `!` or `BREAKING CHANGE` gives major, `feat` minor, `fix` patch, and the lower numbers reset. Other types (intent, spec, plan, chore, ci, docs…) don't bump.
- **Notes:** `release_notes.sh` lists every title, grouped as Features, Bug fixes and Other changes, names the branch when it isn't main, then appends `tools/release/how-to-run.md`: unzip and run on each OS (Linux `chmod +x` if needed), and the SmartScreen steps "More info", then "Run anyway". The same text goes into `HOW-TO-RUN.txt`. `release_notes.sh` refuses (exit 1) if `how-to-run.md` lacks either zip's name, either OS's run step or either SmartScreen phrase, so the check runs on every release as well as in the tests.
- **Smoke:** `smoke.sh <exe> [frames]` runs `<exe> --quit-after <frames, default 600 ≈ 10 s> --log-file <tmp>` under a 120 s `timeout`. It passes only if the exit code is 0, the log or stdout has `PcShop: main scene ready`, and neither has `ERROR:`, `SCRIPT ERROR` or `Unhandled exception`.
- **Build or adopt:** semantic-release, release-please, svu and git-cliff aren't adopted. They read commit subjects, but here the PR title is in the merge commit's body, and the sdlc types need mapping. Each would add a Node or binary dependency to pin for about 40 lines of bash. Godot export actions (firebelley/godot-export, chickensoft setup-godot) aren't adopted: AC13 requires `fetch_godot.sh` and the pinned SHA512s. `gh release create --generate-notes` isn't used, because AC18 needs notes from our own title list that can be tested offline.
- **Tests:** the release scripts get bash cases in `tools/tests/run.sh` (offline: fake zips and tpz over `file://`, fixture git repos, a fake `gh` on PATH). The workflow and config structure is checked by `tools/tests/release_files_test.py` (stdlib unittest + PyYAML), which run.sh calls. Lint adds `shellcheck tools/release/*.sh` and `ruff check tools/tests/*.py`; CI gets `python3-yaml` (apt) and a pinned ruff from `ci_packages.sh`.

## Steps

Milestones for build.md; each is a PR that builds green.

1. **Templates pin and fetch.** `tools/godot/version.env` (third line), `tools/fetch_godot.sh --templates`, `check_upstream_sums.sh`. Cases in run.sh: bad tpz refused with nothing installed, good tpz installed (only the four files), reuse with a marker, upstream sums with and without the pins. The `version_only_in_env` case is updated for three lines. Fix CLAUDE.md's stale `SHA512-SUMS.txt` line.
2. **Version, notes, credits, notices.** `tools/release/{pr_titles,next_version,release_notes,credits}.sh`, `how-to-run.md`, `notices/`, with their cases. Lint and ci_packages changes.
3. **Export and smoke locally.** `export_presets.cfg`, `.gitignore` `build/`, the `Main._Ready` line plus a test in run.sh that smoke.sh's expected line matches `Main.cs`, `package.sh`, `check_zip.sh`, `smoke.sh`, with cases (fake exes: ready, error, early exit, never ready; fixture zips with a `tests/` file or a gdUnit4 or xunit dll, or without CREDITS or NOTICES). On the laptop through `heavy`: export both, package, check both zips, smoke the Linux zip under xvfb.
4. **Workflow.** `.github/workflows/release.yml`, `publish.sh` (fake-gh cases: `--prerelease` present when true and absent when false, `--target` set to the resolved SHA, the notes file passed, and the read-back failing on a wrong flag, a missing asset or missing notes), `release_files_test.py`. Add a README section "Making a release" (how to start it, the versioning, pre-release) and a CLAUDE.md command row. Merging this milestone puts the workflow on main, which `workflow_dispatch` needs before it can be run on any ref.
5. **Verify in Actions (after M4 merges).** `gh workflow run release.yml -f branch=build/0007-early-export-m5 -f dry_run=true`: all green, artifacts with both zips (each holding RELEASE-NOTES.txt), publish skipped. Then `-f branch=<throwaway branch with run/main_scene pointing at a missing scene> -f dry_run=false`: the smoke tests fail, publish doesn't run, and `gh release list` and `git ls-remote --tags` show nothing new. Delete the throwaway branch afterwards. Fix anything found here and record both run URLs in the PR. Tell Kieron not to publish before M5 merges.

## Verification

- **Definition of done:** Any code, Command or CLI
  - Any code: every new script is shellcheck-clean and the Python test is ruff-clean. Each case fails without its change. `heavy make check` passes, and the core and analyzer coverage is unchanged (no C# beyond one line in Main.cs).
  - Command or CLI: each script is run by run.sh as the workflow runs it, with its output and exit code checked, including failures (bad SHA, nothing to release, smoke error, missing credits, missing notes, wrong read-back).

| AC | Command | Expected |
|---|---|---|
| AC1 | `tools/tests/run.sh` (release_files_test: presets) | Both presets exist, x86_64, Windows and Linux platforms |
| AC2 | M5 dry run; first real release (human check) | Run artifacts hold both zips; the Release lists both assets |
| AC3 | M5 dry run: smoke jobs on clean ubuntu-latest and windows-latest runners (no Godot or .NET installed there) | Both smoke jobs green |
| AC4, AC5, AC8 | release_files_test | Only `workflow_dispatch`; no other workflow has `--export-*`, `gh release`, `git tag` or a tag push; no version input |
| Branch and dry-run inputs (Kieron, 15 Dec) | release_files_test (`branch` defaults to `main`, `dry_run` is boolean defaulting to false, publish is skipped on a dry run, every job checks out the version job's SHA); `pr_titles` and `next_version` fixture cases with a tag on another branch; M5 dry run | Defaults as stated; a later main release never reuses a branch's version |
| AC6, AC7 | run.sh `next_version` cases (fixtures: fix → patch, feat → minor, `feat!:` and `BREAKING CHANGE` → major, mixed takes the highest and resets the lower, none → refuse) and the `pr_titles` fixture repo; no tag → `0.1.0` | PASS |
| AC9 | release_files_test (boolean, default true) and fake-gh cases for true and false; the read-back in publish.sh | `--prerelease` only when true; a wrong flag fails the step |
| AC10 | run.sh smoke cases; M3 local Linux smoke; M5 Windows and Linux smoke jobs | Passes only with the ready line and no errors |
| AC11 | release_files_test (publish needs both smoke jobs; `gh release` and tag creation only in publish); M5 broken-scene run | Run red, no tag, no Release |
| AC12 | run.sh templates cases; `check_upstream_sums.sh` in the export job | Mismatch exits 1 with nothing installed; the pin is in Godot's sums |
| AC13 | release_files_test | Uses `fetch_godot.sh`; no Godot version literal in release.yml |
| AC14 | release_files_test | Every `uses:` is local or `@<40-hex>` |
| AC15 | `check_zip.sh` cases, and its run on the real zips (M3 local, M5 CI); release_files_test checks `--export-release` | No `tests/`, gdUnit4, xunit, test SDK or testhost files |
| AC16 | `credits.sh` cases, and `check_zip.sh` on the real zips | Every asset README has an entry; a README without its fields fails |
| AC17 | `check_zip.sh` cases | Fails without `NOTICES.txt` containing Godot's MIT text and copyright line |
| AC18, AC19, R9 "how to run" | `release_notes.sh` cases (including one with a `how-to-run.md` missing each required part in turn); `check_zip.sh` (RELEASE-NOTES.txt and HOW-TO-RUN.txt present in both zips, with the same required parts); the publish read-back | Every fixture title appears. The run instructions name the Windows zip and the Linux zip, give the unzip-and-run step for each OS (the `.exe` on Windows; `chmod +x` and the executable on Linux), and contain "More info" and "Run anyway", on the Release page and in each zip. Each case fails when any one of these is missing |
| AC20 | release_files_test | `codesign/enable=false` in both presets; no installer step; `project.godot` is `gl_compatibility` |
| R2 clause "merge-to-main CI never exports" | AC4 and AC5 tests | as above |
| Policy (permissions) | release_files_test | Only publish has `contents: write`; no secrets other than `GITHUB_TOKEN` |

## Risks

- **Windows rendering on a GPU-less runner:** if the ANGLE/WARP fallback can't start the Compatibility renderer, the Windows smoke fails. The build then stops and asks Kieron. It doesn't quietly switch to `--headless`, which would be a descope.
- **Cross-exporting C# for Windows from Linux:** expected to work in Godot 4.7, since the runtime is self-contained and not NativeAOT. M3 proves it locally.
- **Headless or software-GL runs may log engine `ERROR:` lines** the game doesn't cause (for example shader warnings on llvmpipe). If so, the smoke script gets a named, commented allowlist, each entry reviewed. The check is never loosened wholesale.
- **The templates are 1.2 GB:** the cache keeps repeat releases quick. Extracting only four files keeps the disk use small.
- **Releasing from a branch other than main** tags a commit that isn't on main. That's allowed, by your choice; the notes name the branch, and the highest-tag rule keeps version numbers unique.
- **The workflow is on main before M5 has verified it:** Kieron is told not to publish until M5 merges.
- No ADR trigger is met (ADR 0001's triggers are web, mobile, core allowlist and test time). The build-or-adopt choices are under Approach.

## Descopes

- Human check: after the change merges, start the release workflow (branch `main`, pre-release on, dry run off) (the first release, `v0.1.0`), then check that the Release page shows both zips, the pre-release badge, the notes and the run instructions, and that each zip holds RELEASE-NOTES.txt. Then download the Windows zip on a Windows 10 or 11 PC, unzip it, go through SmartScreen and play. Why a test can't: publishing needs the workflow on main and a person's manual start (R2), and a public non-pre-release made only for testing would go against R2. The `false` value is covered by the fake-gh test and the publish step's read-back. Approved: Kieron, 2026-12-15.
