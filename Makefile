.PHONY: setup fmt lint test-tools models-check blend test test-core test-game test-job frames playtest-suite audio audio-repeat fps play bench coverage validate check-machines check check-pr check-docs board board-check board-token board-doctor

# The pipeline's own targets (new-change, next, sync-changes, clauses, exec-bits, ...) come from here.
include .sdlc/sdlc.mk

# The Godot .NET build. `make setup` provides it in .tools/ (git-ignored), checked against the SHA512
# pinned in tools/godot/version.env (the one place the version lives); override GODOT to use another
# .NET build. The plain (non-.NET) build cannot run C#.
include tools/godot/version.env
GODOT ?= $(abspath .tools/godot/Godot_v$(GODOT_VERSION)_mono_linux_x86_64/Godot_v$(GODOT_VERSION)_mono_linux.x86_64)
export GODOT_BIN := $(GODOT)

# Every dotnet build here (ours, the GdUnit4Net runner's and Godot's) runs with MSBuild node reuse off.
# Reused nodes outlive the build, about 8 per run; on a shared laptop with several worktrees they
# piled up to 124 processes (~9.7 GB) and the OOM killer stopped other apps (14 Dec 2026).
export MSBUILDDISABLENODEREUSE := 1

# The GdUnit4Net runner writes its scene here; it is generated, never ours.
FMT_EXCLUDE := tests/InEngine/gdunit4_testadapter_v5 .artifacts .tools
CORE_TESTS := tests/Core/PcShop.Core.Tests.csproj
# The game, a Godot project of its own, and the in-engine tests' project, which references it (change 0031).
GAME_DIR := src/Game
GAME_PROJECT := $(GAME_DIR)/PcShop.csproj
GAME_TESTS_DIR := tests/InEngine
GAME_TESTS := $(GAME_TESTS_DIR)/PcShop.Game.Tests.csproj
RUNSETTINGS := $(GAME_TESTS_DIR)/.runsettings
RUNSETTINGS_FRAMES := $(GAME_TESTS_DIR)/.runsettings.frames
ANALYZER_TESTS := tests/Analyzers/PcShop.Analyzers.Tests.csproj
# The tools with tests of their own: the audio check's judge, the part bench and the machine check.
JUDGE_TESTS := tools/AudioJudge/tests/PcShop.AudioJudge.Tests.csproj
BENCH_TESTS := tools/PartBench/tests/PcShop.PartBench.Tests.csproj
MACHINE_CHECK_TESTS := tools/MachineCheck/tests/PcShop.MachineCheck.Tests.csproj

setup:
	@dotnet --version >/dev/null || { echo "setup: the .NET SDK is missing (global.json names the version)"; exit 1; }
	@if [ "$(GODOT)" = "$(abspath .tools/godot/Godot_v$(GODOT_VERSION)_mono_linux_x86_64/Godot_v$(GODOT_VERSION)_mono_linux.x86_64)" ]; then tools/fetch_godot.sh >/dev/null; fi
	@test -x "$(GODOT)" || { echo "setup: GODOT=$(GODOT) is not executable"; exit 1; }
	dotnet restore PcShop.sln
	dotnet build $(GAME_TESTS) -c Debug --no-restore
	$(GODOT) --headless --path $(GAME_DIR) --import
	$(GODOT) --headless --path $(GAME_TESTS_DIR) --import

# dotnet format, on our C#; `make fmt FILES=...` (the edit hook) formats only the C# files named.
CS_FMT := $(filter %.cs,$(FILES))
fmt:
	@if [ -n "$(FILES)" ]; then \
	  if [ -n "$(CS_FMT)" ]; then dotnet format PcShop.sln --include $(CS_FMT); fi; \
	else dotnet format PcShop.sln --exclude $(FMT_EXCLUDE); fi

# The build is part of lint: the coding-standards analyzer (src/Analyzers, PCS0001 to PCS0005) runs inside it,
# at error severity, so a breach fails lint as it fails the build.
# The format check is whitespace only, in --folder mode: it reads the .cs files under "." as text instead of
# loading PcShop.sln through MSBuild, which took most of the old check's time (3 s against 19 s, 0007 M2).
# The build below still enforces the analyzers and code style. Folder mode sees every .cs file on disk, so
# .claude (other worktrees' copies) and .idea are excluded. Using order is not checked (Kieron, 15 Dec 2026).
lint:
	dotnet format whitespace . --folder --verify-no-changes --exclude $(FMT_EXCLUDE) .claude .idea
	dotnet build PcShop.sln --no-restore
	shellcheck tools/*.sh tools/tests/*.sh tools/release/*.sh
	ruff check tools/tests tools/watch_pr.py tools/board.py tools/test_times.py tools/time_limits.py tools/coverage_table.py tools/models $(GAME_DIR)/assets/parts $(GAME_DIR)/assets/props

# One command that sets the board up and brings it up to date: token, Stage field, old issue titles, the sync.
# Checks each step, fixes what it can, says what it did, asks once before writing. Run it again: "board is up to date".
board-doctor:
	python3 -I tools/board.py doctor

# The progress board (README, The progress board). Reads origin/main and the open PRs and prints each change's Stage;
# `make board WRITE=1` updates board 4, `CREATE=1` also opens the missing issues. Needs the token: `make board-token`.
board:
	python3 -I tools/board.py sync $(if $(WRITE),--write) $(if $(CREATE),--create)

board-check:
	python3 -I tools/board.py check

# Opens GitHub's new-token page, asks for the token (hidden), checks it and keeps it in the keyring.
board-token:
	tools/board_token.sh create

# The shell tooling's own tests (fetch_godot.sh, ci_packages.sh): plain bash, no network.
test-tools:
	tools/tests/run.sh

# The committed .glb files match what each part's and prop's build.py makes, byte for byte, in the shipped library and in the test library
# (tests/InEngine/Fixtures/parts, which only tests use). Needs Blender, which CI has not, so run it through heavy (`heavy make models-check`);
# tools/tests/models_check_test.sh tests the check.
models-check:
	tools/models_check.sh
	tools/models_check.sh tests/InEngine/Fixtures/parts

# Every part and prop drawn into one file, build/models.blend, to look at them together (`heavy make blend`). Never committed.
blend:
	tools/make_blend.sh

# Core: xUnit, fast, no Godot. `make coverage` adds coverlet and its 90% line / 80% branch floor.
test-core:
	dotnet test $(CORE_TESTS)
	dotnet test $(ANALYZER_TESTS)
	dotnet test $(JUDGE_TESTS)
	dotnet test $(BENCH_TESTS)
	dotnet test $(MACHINE_CHECK_TESTS)

# The analyzer's own suite (tests/Analyzers) and the tools' (tools/*/tests) have the same floor.
coverage:
	dotnet test $(CORE_TESTS) -p:Coverage=true
	dotnet test $(ANALYZER_TESTS) -p:Coverage=true
	dotnet test $(JUDGE_TESTS) -p:Coverage=true
	dotnet test $(BENCH_TESTS) -p:Coverage=true
	dotnet test $(MACHINE_CHECK_TESTS) -p:Coverage=true

# In-engine GdUnit4Net suites (tests/InEngine) in headless Godot. The runner builds Debug itself, without
# its project references, so build first.
# The frame suites (tests/InEngine/Frames) draw for real, so they are left out here and run by `make frames`, and the
# audio suite (category Audio) plays sound, so `make audio` runs it.
# GdUnit4 only warns when a test leaves orphan nodes: tools/orphan_check.py reads the run's results (a TRX in
# reports/) and fails the run, naming each such test. It runs even when the tests failed, so a leak is still named.
GAME_TRX := reports/game.trx
JOB_TRX := reports/job.trx
FRAMES_TRX := reports/frames.trx
# The time limits live in tests/time_limits.json and nowhere else (tools/time_limits.py reads them; 0021-test-speed).
# tools/test_times.py lists the slowest tests and fails a run over its limit. A filtered run (FILTER=...) is a
# part of the suite, so it only lists the slowest and checks no limit.
# The groups: 2 and 3 (Godot; Godot with the engine) are test-game; group 4, the first job played from start to
# finish (tests/InEngine/FirstJob), is test-job, outside make test and its 2 minutes; make check runs both.
GAME_FILTER := FullyQualifiedName!~PcShop.Tests.Frames&FullyQualifiedName!~PcShop.Tests.FirstJob&TestCategory!=Audio&TestCategory!=Playtest
JOB_FILTER := FullyQualifiedName~PcShop.Tests.FirstJob
test-game:
	rm -f $(GAME_TRX)
	dotnet build $(GAME_TESTS) -c Debug
	status=0; dotnet test $(GAME_TESTS) -c Debug --no-build --settings $(RUNSETTINGS) --logger "trx;LogFileName=$(abspath $(GAME_TRX))" --filter "$(if $(FILTER),$(FILTER),$(GAME_FILTER))" || status=$$?; \
	python3 -I tools/orphan_check.py $(if $(FILTER),--filtered) $(GAME_TRX) || status=1; \
	python3 -I tools/test_times.py $(if $(FILTER),--filtered) $(GAME_TRX) $(if $(FILTER),,make_test) || status=1; exit $$status

# Group 4: the first job, played with the mouse at the game's normal speed, within the make_test_job limit.
# LIMITS=<file> reads the limits from another file (to see the run fail with the limit lowered).
LIMITS ?= tests/time_limits.json
test-job:
	dotnet build $(GAME_TESTS) -c Debug
	rm -f $(JOB_TRX)
	status=0; dotnet test $(GAME_TESTS) -c Debug --no-build --settings $(RUNSETTINGS) --logger "trx;LogFileName=$(abspath $(JOB_TRX))" --filter "$(JOB_FILTER)" || status=$$?; \
	python3 -I tools/orphan_check.py $(JOB_TRX) || status=1; \
	python3 -I tools/test_times.py $(JOB_TRX) make_test_job --file $(LIMITS) || status=1; exit $$status

# The frame suites: the same in-engine runner, but with a real renderer, OpenGL 3 on Mesa's software
# GL (llvmpipe) inside an X display large enough for the biggest window (3x). Comparison frames go to
# reports/frames/. Heavy: run it through ~/.local/bin/heavy on the laptop.
FRAMES_DISPLAY := -screen 0 2048x1536x24
frames:
	dotnet build $(GAME_TESTS) -c Debug
	rm -f $(FRAMES_TRX)
	status=0; xvfb-run -a -s "$(FRAMES_DISPLAY)" dotnet test $(GAME_TESTS) -c Debug --no-build --settings $(RUNSETTINGS_FRAMES) --logger "trx;LogFileName=$(abspath $(FRAMES_TRX))" --filter "FullyQualifiedName~PcShop.Tests.Frames" || status=$$?; \
	python3 -I tools/orphan_check.py $(FRAMES_TRX) || status=1; exit $$status

# The feature playtest suite (category Playtest, change 0036): the feature played as the player plays it, through the camera and the mouse, with no state set for the thing under test
# (tests/InEngine/Playtest). The tests run headless; the pictures of PlaytestPicturesTest need a real renderer, so they run under xvfb as make frames does, and go to reports/playtest/.
# make test leaves the category out and CI never runs it. FILTER=<filter> runs a part of it. Heavy: run it through ~/.local/bin/heavy on the laptop.
PLAYTEST_TRX := reports/playtest.trx
PLAYTEST_PICTURES_TRX := reports/playtest_pictures.trx
playtest-suite:
	dotnet build $(GAME_TESTS) -c Debug
	rm -f $(PLAYTEST_TRX) $(PLAYTEST_PICTURES_TRX)
	status=0; dotnet test $(GAME_TESTS) -c Debug --no-build --settings $(RUNSETTINGS) --logger "trx;LogFileName=$(abspath $(PLAYTEST_TRX))" --filter "$(if $(FILTER),$(FILTER),TestCategory=Playtest&FullyQualifiedName!~PlaytestPicturesTest)" || status=$$?; \
	python3 -I tools/orphan_check.py $(PLAYTEST_TRX) || status=1; \
	if [ -z "$(FILTER)" ]; then xvfb-run -a -s "$(FRAMES_DISPLAY)" dotnet test $(GAME_TESTS) -c Debug --no-build --settings $(RUNSETTINGS_FRAMES) --logger "trx;LogFileName=$(abspath $(PLAYTEST_PICTURES_TRX))" --filter "FullyQualifiedName~PlaytestPicturesTest" || status=$$?; python3 -I tools/orphan_check.py $(PLAYTEST_PICTURES_TRX) || status=1; fi; exit $$status

# The real audio path (AC22): the in-engine tests of the Audio category play through a private PulseAudio daemon's null sink,
# record it and judge the recording (tools/tests/audio_test.sh, which holds only the daemon). make test leaves them out.
# Needs pulseaudio and pulseaudio-utils: a missing tool fails the run. Heavy: run it through ~/.local/bin/heavy on the laptop.
audio:
	GODOT=$(GODOT) tools/tests/audio_test.sh

# make audio RUNS times in a row (default 20), failing if any run fails: the flaky-test check (0010-flaky-tone-check).
# Failing runs' reports are kept in reports/audio-repeat/. Heavy, as make audio.
RUNS ?= 20
audio-repeat:
	GODOT=$(GODOT) tools/tests/audio_repeat.sh $(RUNS)

# The frame-rate benchmark (AC22): a scripted orbit and zoom at 1280x960 and 1920x1440 in a real window
# on the laptop's GPU. Exclusive: tools/fps.sh takes the CPU lock and the quiet marker. Never in CI.
fps:
	dotnet build $(GAME_PROJECT) -c Debug
	tools/fps.sh

# The game in a real window for a playtest, with no faults in the job so that it can be handed back at once;
# `make play JOB=<file>` plays that job file (a path from the repository root) instead. Exclusive, like fps: tools/play.sh takes the CPU lock and the quiet marker.
play:
	dotnet build $(GAME_PROJECT) -c Debug
	JOB="$(JOB)" tools/play.sh

# The part test bench's window (change 0028) for one part: `make bench PART=base/hard-disk/hd40`. Exclusive, like play: tools/bench.sh takes the CPU lock and the quiet marker.
# Not part of `make check`, and no workflow calls it.
bench:
	dotnet build $(GAME_PROJECT) -c Debug
	PART="$(PART)" tools/bench.sh

# make test is groups 1 to 3 (the 2 minutes); each prints a banner and its time (tools/group.sh).
test:
	tools/group.sh "group 1: engine (rules, faults, job logic and their speed)" $(MAKE) coverage
	tools/group.sh "groups 2 and 3: Godot, and Godot with the engine" $(MAKE) test-game

validate:
	@$(SDLC) check

# The machine check (0027): each shipped job's machine, asked for its problems (parts that cannot go in their slots) and notes (parts larger than standard).
# Any error fails it; a note is printed and does not, except a note about a shipped part's power figures (not typical, or no range recorded). tools/MachineCheck/src is a thin console project over src/Core.
# Jobs are src/Game/data/*_job.json; the rules are src/Game/data/machine_rules.json; the parts are src/Game/assets/parts, every one of them checked, as the
# shipped library (--shipped-parts, change 0034).
# The hint level the shipped jobs are checked at: the lowest, below the cable threshold, so an unplugged cable is an error (change 0038, R10).
CHECK_HINT_LEVEL := 1
check-machines:
	dotnet run --project tools/MachineCheck/src/PcShop.MachineCheck.csproj -c Debug -- --rules $(GAME_DIR)/data/machine_rules.json --shipped-parts $(GAME_DIR)/assets/parts --hint-level $(CHECK_HINT_LEVEL) $(foreach job,$(wildcard $(GAME_DIR)/data/*_job.json),--job $(job))

# Every part prints a banner and its time (tools/group.sh), so a long log shows which group is running.
check:
	tools/group.sh "lint" $(MAKE) lint
	tools/group.sh "machines" $(MAKE) check-machines
	tools/group.sh "tools tests" $(MAKE) test-tools
	tools/group.sh "tests: groups 1 to 3" $(MAKE) test
	tools/group.sh "group 4: the first job, played start to finish" $(MAKE) test-job
	tools/group.sh "frames" $(MAKE) frames
	tools/group.sh "audio" $(MAKE) audio
	tools/group.sh "validate" $(MAKE) validate
	tools/group.sh "exec-bits" $(MAKE) exec-bits

# What CI runs on a PR while the repo variable SDLC_PR_CHECK_TARGET is check-pr: the full check, or, when only
# workflow files, pipeline files and documents changed, the checks that can fail on them (tools/pr_check.sh decides).
PR_CHECK := tools/pr_check.sh
check-pr:
	+@targets="$$($(PR_CHECK))" && [ -n "$$targets" ] && $(MAKE) $$targets

# What CI runs on a documents-only PR while the repo variable SDLC_PR_DOCS_TARGET is check-docs. Some core tests
# check the README and files in docs/ (DocumentedPartsTests, ShopDataTests), so a document can break them.
check-docs: validate test-core
