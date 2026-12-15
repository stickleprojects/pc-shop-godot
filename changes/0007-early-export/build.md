# Build: Early desktop export for playtesting

<!-- Stage 3 (Build), written by the /sdlc-build skill once plan.md is merged. It splits the plan into
milestones, one per session. The person reviews this file as a draft and approves it before any code
is written. After that, each session checks the previous one (committed, pushed, Done-when passing)
before starting its own milestone. -->

- **Change:** `changes/0007-early-export/` ([spec](spec.md), [plan](plan.md))
- **Branch:** each milestone merges as its own PR (plan.md, Steps: "each is a PR that builds green"), from `build/0007-early-export-m<n>`, cut from `origin/main` once the milestones it depends on have merged. M5, whose PR marks the change done, comes from `build/0007-early-export`: CI's plan-first check requires a PR from that branch to set `change.toml` to done. Every milestone merges `origin/main` in before its PR. Merge commits only.
- **Built against:** `origin/main` at `bb4aac0` (15 Dec 2026, 0006 #48 merged)
- **Coverage:** `make coverage`, run by `make test` and `make check`; Core (`tests/Core`) and analyzer (`tests/Analyzers`): 90% lines, 80% branches, unchanged by this change. The release scripts are bash and Python, outside the C# suites: each is covered by cases in `tools/tests/run.sh` and `tools/tests/release_files_test.py` (plan.md, Verification). `src/Game` has no line coverage (0001 descope); the one `Main._Ready` line is covered by a run.sh case that checks smoke.sh's expected text against `Main.cs`.
- **First demo:** after M3: `heavy` run on the laptop exports both builds, packages both zips and smoke-tests the Linux zip under xvfb, ending in a zip a person can unzip and start. After M5: the Release page, with both zips (human check in plan.md Descopes).
- **Locked tests:** none
- **Status:** PR open (M5, the last one, from `build/0007-early-export`)
- **Approved:** Kieron, 15 Dec 2026 ("approved")

## Questions before approval

None.

## Milestones

<!-- Status values: todo | in progress | done (<sha>, <date>, <N> tests, <coverage per suite>) | reopened (<reason>) -->

**Schedule** (Kieron, 15 Dec 2026, memory "Open work 0007"): M1 and M2 are independent and may be built in parallel, each on its own branch and PR. M3 starts once M1 and M2 have merged. M4 starts once M3 has merged. M5 needs M4 on `main`, because `workflow_dispatch` runs only a workflow that is on the default branch. Tell Kieron not to publish a release before M5 merges. Heavy runs (`make check`, `make test`, the export, the xvfb smoke) go through `~/.local/bin/heavy`, after checking `$XDG_RUNTIME_DIR/cpu-quiet`. Commits are small, one logical step each, each passing `make lint` (memory: small logical commits). Each milestone branch edits only its own section of this file and adds its own session-log line.

### M1. Templates pin and fetch

- **Status:** done (588f316, 15 Dec 2026, 492 core + 77 analyzer + 179 + 32 in-engine/frame tests, 19 run.sh cases pass, core 99.62% lines / 97.66% branches, analyzers 98.92% / 93.02%)
- **Goal:** the export templates are pinned (version and SHA512 in `tools/godot/version.env`) and fetched and checked the same way as the editor, so the export does not depend on a developer's machine.
- **Plan steps:** 1
- **Acceptance criteria:** AC12 (complete: the pin, `fetch_godot.sh --templates` refusing a mismatch with nothing installed, `check_upstream_sums.sh`)
- **Demo:** nothing, backend only (`tools/tests/run.sh` shows the new cases)
- **Done when:**
  - `make lint`, `make validate`
  - `tools/tests/run.sh` (templates cases: bad tpz refused with nothing installed; good tpz installs only the four files; reuse with a marker; upstream sums with and without the pins; `version_only_in_env` updated for three lines)
  - `heavy make check`
  - the PR's CI `make check` passes, then the PR merges
- **Notes:** also fixes CLAUDE.md's stale `SHA512-SUMS.txt` line (plan.md, Steps 1).

### M2. Version, notes, credits, notices

- **Status:** done (920e03a, 15 Dec 2026, run.sh adds 23 cases (22 in release_scripts_test.sh, 1 ci_packages); xUnit 492 core + 77 analyzer, 179 + 32 in-engine, Core and analyzer coverage floors held (no C# changed))
- **Goal:** the scripts that decide the release's content: `tools/release/{pr_titles,next_version,release_notes,credits}.sh`, `how-to-run.md`, and `notices/` (Godot's licence and third-party notices, with a README naming their source URLs), with their cases; lint (`shellcheck tools/release/*.sh`, `ruff check tools/tests/*.py`) and `ci_packages.sh` changes.
- **Plan steps:** 2
- **Acceptance criteria:** AC6, AC7, AC18, AC19 (complete); AC16 (partial: `credits.sh`, the zip check is M3); AC17 (partial: the notices files, the zip check is M3)
- **Demo:** nothing, backend only (`tools/release/release_notes.sh` prints notes for the titles on a fixture repo)
- **Done when:**
  - `make lint` (now with shellcheck and ruff), `make validate`
  - `tools/tests/run.sh` (next_version cases: fix, feat, `feat!:`, `BREAKING CHANGE`, mixed, none refused, no tag gives `0.1.0`; `pr_titles` fixture repos, including a tag on another branch; `release_notes` with each required part of `how-to-run.md` missing in turn; `credits` with a README missing a field)
  - `heavy make check`
  - the PR's CI `make check` passes, then the PR merges
- **Notes:** `how-to-run.md` must name both zips, the run step for each OS, "More info" and "Run anyway" (`release_notes.sh` refuses without them).

### M3. Export and smoke locally

- **Status:** done (cc28ef6, 15 Dec 2026, run.sh adds the 25 cases of export_scripts_test.sh; xUnit and in-engine suites unchanged by the one `Bench.cs` line)
- **Goal:** `export_presets.cfg` (Windows Desktop and Linux, x86_64, no signing), `.gitignore` `build/`, the `PcShop: main scene ready` line in `Main._Ready`, and `package.sh`, `check_zip.sh`, `smoke.sh`, `hide_dotnet.sh`, with their cases; on the laptop, both builds exported and packaged, both zips checked, and the Linux zip smoke-tested under xvfb.
- **Plan steps:** 3
- **Acceptance criteria:** AC1 (complete: the presets test); AC3 (partial: the run.sh cases for `hide_dotnet.sh`, `smoke.sh` and the bundled runtime; the CI runs are M5); AC10 (partial: run.sh smoke cases and the local Linux smoke); AC15, AC16, AC17 (complete for the zip checks, local zips); AC20 (partial: presets and `project.godot`)
- **Demo:** an exported Linux build in `build/linux/` that starts from a zip, and a Windows zip beside it (the Windows build is only smoke-tested in M5)
- **Done when:**
  - `make lint`, `make validate`
  - `tools/tests/run.sh` (smoke cases with fake exes: ready, error, early exit, never ready, one that fails when it sees `dotnet`; `hide_dotnet.sh` against a fake .NET folder and fake `dotnet`; `check_zip.sh` fixtures: no bundled runtime, a `tests/` file, a gdUnit4 or xunit dll, no CREDITS or NOTICES)
  - `heavy make check` (the `Main.cs` line must not break an in-engine or frame suite)
  - on the laptop through `heavy`: `$GODOT --headless --export-release` for both presets, `package.sh`, `check_zip.sh` on both zips, `smoke.sh` on the Linux zip under `xvfb-run` with `--audio-driver Dummy` (memory: no sound to speakers)
  - the PR's CI `make check` passes, then the PR merges
- **Notes:** needs the templates (M1) and the notes, credits and notices (M2). Cross-exporting C# for Windows from Linux is expected to work (plan.md, Risks); if it doesn't, stop and ask. An engine `ERROR:` the game doesn't cause gets a named, reviewed allowlist entry in `smoke.sh`, never a wholesale loosening.

### M4. Workflow

- **Status:** done (0b41d5c, 15 Dec 2026, run.sh adds publish_test.sh (9 cases) and release_files_test.py (24 tests); no C# changed, so xUnit, in-engine and coverage floors are unchanged)
- **Goal:** `.github/workflows/release.yml` (the five jobs of plan.md, Approach), `publish.sh` with its fake-`gh` cases, and `release_files_test.py`; a README section "Making a release" and a CLAUDE.md command row.
- **Plan steps:** 4
- **Acceptance criteria:** AC2, AC3 (the workflow definitions; the runs are M5); AC4, AC5, AC8, AC9, AC11 (the structure), AC13, AC14, AC15 (`--export-release` checked), AC20 (complete: no signing, no installer, Compatibility)
- **Demo:** nothing visible until M5 (the workflow is on `main`, startable by hand; do not publish before M5 merges)
- **Done when:**
  - `make lint`, `make validate`
  - `tools/tests/run.sh`, including `release_files_test.py` (only `workflow_dispatch`; no other workflow exports or releases; every `uses:` local or pinned to a 40-hex SHA; only publish has `contents: write`; publish needs both smoke jobs; `branch` defaults to `main`, `prerelease` is boolean defaulting to true, `dry_run` is boolean defaulting to false, publish is skipped on a dry run; no version input; no Godot version literal) and the `publish.sh` cases (`--prerelease` present when true and absent when false, `--target` the resolved SHA, the notes file passed, the read-back failing on a wrong flag, a missing asset or missing notes)
  - `heavy make check`
  - the PR's CI `make check` passes, then the PR merges
- **Notes:** the action SHAs are looked up and checked when written (each with a `# vN` comment). Merging puts the workflow on `main`.

### M5. Verify in Actions

- **Status:** done (328bcdb, 15 Dec 2026, run.sh adds watch_pr_test.py (13 tests) and one export_scripts_test.sh case (26 now); no C# changed)
- **Goal:** the workflow proven in Actions, from `build/0007-early-export` after M4 has merged: a dry run on this branch (all green, both zips each holding `RELEASE-NOTES.txt`, publish skipped), then a run on a throwaway branch whose `run/main_scene` points at a missing scene (smoke fails, publish doesn't run, no tag, no Release). The change is marked done in this PR.
- **Plan steps:** 5
- **Acceptance criteria:** AC2, AC3, AC9, AC10, AC11, AC15 to AC17 (the CI runs, complete); AC18 and AC19 (the same text in the zips' RELEASE-NOTES.txt)
- **Demo:** the Actions run with both zips as artifacts; the human check after merge is the first real release (plan.md Descopes, approved)
- **Done when:**
  - `gh workflow run release.yml -f branch=build/0007-early-export -f dry_run=true`: all jobs green, both zips in the artifacts, publish skipped
  - `gh workflow run release.yml -f branch=<throwaway branch> -f dry_run=false`: both smoke jobs fail, publish skipped, `gh release list` and `git ls-remote --tags origin` show nothing new; throwaway branch deleted
  - both run URLs recorded in the PR
  - `make sync-changes CHANGE=0007-early-export STATUS=done FIX=1`; `make local-check` or `make check`; the `sdlc-verifier` subagent; the PR
- **Notes:** both runs use only GitHub's runners and `GITHUB_TOKEN`, and neither publishes. If the Windows smoke can't start the Compatibility renderer on the GPU-less runner (plan.md, Risks), stop and ask Kieron: never fall back to `--headless`.

## Deviations from the plan

- Faster lint: `make lint` uses the whitespace-only `dotnet format` check (19.1 s to 3.0 s, measured on an idle laptop), and using order is no longer required. Kieron, 15 Dec 2026: 'Include it in M2', then 'whitespace only and drop the need to sort usings'. Engineer decides: no.
- M5, the M4 review's nit (Kieron, 15 Dec 2026: 'in M5'): `pr_titles.sh` used to start at the newest tag reachable from HEAD while `release.yml` bumped the highest tag in the repo, so a higher tag on another branch got a bump level and notes from a different range. Now `pr_titles.sh` lists the merges in HEAD's history that no `v<major>.<minor>.<patch>` tag contains, on any branch, so the range and the bump base agree (plan.md still says "newest tag reachable"; the rule that the last version is the highest tag stays). The fixture case `pt_tag_on_another_branch` is rewritten: it failed before the fix, because an already-released PR gave 0.6.0 where 0.5.1 is right. This differs from plan.md's Approach, which isn't edited on a build branch. Engineer decides: yes.
- M3, the ready line is printed by `src/Game/Bench.cs` (the main scene's script), not `Main._Ready`: there is no `Main.cs`. Engineer decides: no.
- M3 and M5, `check_zip.sh` looked only for "More info" and "Run anyway" in HOW-TO-RUN.txt, less than plan.md's AC18/AC19 row asks. M5 makes it check both text files for every required run step, from one list shared with `release_notes.sh` (`tools/release/run_steps.sh`). Found by the verifier; the zips from the dry run already had every part. Engineer decides: no.
- M5, the font's credit now says where its licence text is in a release zip (`NOTICES.txt`); it named only `OFL.txt`, which isn't in the zip. Engineer decides: no.
- M5 also adds `tools/watch_pr.py`, the PR watch, with its tests (`tools/tests/watch_pr_test.py`), a CLAUDE.md row and a CLAUDE.md section, "Watching PRs", that tells every session to use it. It isn't part of the release: it is copied from spellbound's `po/bin/watch-pr` and extended (Kieron, 15 Dec 2026: 'copy that here as its spellbounds' script', then 'if you found holes with it plug those too'), after a hand-written watch missed a finding on #59. Engineer decides: no.
- M5, CLAUDE.md's `make lint` row now describes the whitespace-only check as the Makefile runs it (coordinator's request, Kieron, 15 Dec 2026).

## Flaky tests

None.

## Session log

- 15 Dec 2026: wrote this build plan as a draft (`chore(0007-early-export): draft build plan`).
- 15 Dec 2026: Kieron approved the build plan.
- 15 Dec 2026: M1 built (`feat(0007-early-export): M1 ...`): templates pin, `fetch_godot.sh --templates`, `check_upstream_sums.sh`, run.sh cases. `make check` passed every step except `audio`, which needs pulseaudio (not installed on this laptop; CI has it).
- 15 Dec 2026: M2 built on `build/0007-early-export-m2` (scripts, how-to-run.md, notices, lint and ci_packages changes). `heavy make check` passed lint, test-tools, coverage, in-engine and frames, validate, exec-bits; its `audio` step failed only because pulseaudio is not installed on this laptop (`audio_test: pulseaudio is missing`), unchanged by M2, left to CI.
- 15 Dec 2026: M3 built on `build/0007-early-export-m3`: presets, the ready line, `package.sh`, `check_zip.sh`, `smoke.sh`, `hide_dotnet.sh`, 25 cases. Local run through `heavy`: both presets exported (Windows cross-exported from Linux, no problem), both zips packaged and checked, `heavy make check` fully green (audio too, with this laptop's current setup), Linux zip smoke-tested under xvfb with .NET out of the game's PATH and environment. The real `hide_dotnet.sh` was not run on the laptop (it would move `/usr/lib/dotnet`, which needs sudo): that proof is M5.
- 15 Dec 2026: M4 built on `build/0007-early-export-m4`: `.github/workflows/release.yml` (five jobs, every action pinned by SHA), `publish.sh` with 9 fake-gh cases, `release_files_test.py` (24 tests), README "Making a release", a CLAUDE.md command row. The workflow was not run (it can only be dispatched from `main`): that is M5.
- 15 Dec 2026: M5 verified in Actions. Both runs were started by Kieron, because Claude's GitHub App may not start workflows.
  - Dry run on `build/0007-early-export` at `c71e07d` ([49456018781](https://github.com/stickleprojects/pc-shop-godot/actions/runs/49456018781)): version, export and both smoke jobs green, publish skipped. Both zips downloaded and checked again with `check_zip.sh`; the `RELEASE-NOTES.txt` in each is identical to the notes artifact. With .NET moved off the runner, both games printed the ready line with no errors. The Windows runner has no GPU: Godot fell back to ANGLE on Microsoft's software Direct3D driver, so this proves that the build starts, not how it looks or performs on a real PC (the human check).
  - Broken-scene run on `throwaway/0007-broken-scene`, `dry_run=false` ([49457159846](https://github.com/stickleprojects/pc-shop-godot/actions/runs/49457159846)): both smoke jobs failed on the missing scene (the game exited with code 1), publish skipped. Releases and tags: none before, none after. The branch is deleted.
