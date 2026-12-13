.PHONY: setup fmt lint test test-core test-game coverage validate check

# The pipeline's own targets (new-change, next, sync-changes, clauses, exec-bits, ...) come from here.
include .sdlc/sdlc.mk

# The Godot .NET build. `make setup` downloads it into .tools/ (git-ignored), checked against
# SHA512-SUMS.txt; override GODOT to use another .NET build. The plain (non-.NET) build cannot run C#.
GODOT_VERSION ?= 4.7.2-stable
GODOT ?= $(abspath .tools/godot/Godot_v$(GODOT_VERSION)_mono_linux_x86_64/Godot_v$(GODOT_VERSION)_mono_linux.x86_64)
export GODOT_BIN := $(GODOT)

# The GdUnit4Net runner writes its scene here; it is generated, never ours.
FMT_EXCLUDE := gdunit4_testadapter_v5 .artifacts .tools
CORE_TESTS := tests/Core/PcShop.Core.Tests.csproj

setup:
	@dotnet --version >/dev/null || { echo "setup: the .NET SDK is missing (global.json names the version)"; exit 1; }
	@if [ "$(GODOT)" = "$(abspath .tools/godot/Godot_v$(GODOT_VERSION)_mono_linux_x86_64/Godot_v$(GODOT_VERSION)_mono_linux.x86_64)" ]; then GODOT_VERSION=$(GODOT_VERSION) tools/fetch_godot.sh >/dev/null; fi
	@test -x "$(GODOT)" || { echo "setup: GODOT=$(GODOT) is not executable"; exit 1; }
	dotnet restore PcShop.sln
	dotnet build PcShop.csproj -c Debug --no-restore
	$(GODOT) --headless --path . --import

# dotnet format, on our C#; `make fmt FILES=...` (the edit hook) formats only the C# files named.
CS_FMT := $(filter %.cs,$(FILES))
fmt:
	@if [ -n "$(FILES)" ]; then \
	  if [ -n "$(CS_FMT)" ]; then dotnet format PcShop.sln --include $(CS_FMT); fi; \
	else dotnet format PcShop.sln --exclude $(FMT_EXCLUDE); fi

lint:
	dotnet format PcShop.sln --verify-no-changes --exclude $(FMT_EXCLUDE)

# Core: xUnit, fast, no Godot. `make coverage` adds coverlet and its 90% line / 80% branch floor.
test-core:
	dotnet test $(CORE_TESTS)

coverage:
	dotnet test $(CORE_TESTS) -p:Coverage=true

# In-engine GdUnit4Net suites (tests/Game) in headless Godot. The runner builds Debug itself, without
# its project references, so build those first.
test-game:
	dotnet build PcShop.csproj -c Debug
	dotnet test PcShop.csproj -c Debug --no-build --settings .runsettings $(if $(FILTER),--filter $(FILTER))

test: coverage test-game

validate:
	@$(SDLC) check

check: lint test validate exec-bits
