.PHONY: setup fmt lint test validate check

# The pipeline's own targets (new-change, next, sync-changes, clauses, exec-bits, ...) come from here.
include .sdlc/sdlc.mk

GODOT ?= godot
# Our GDScript, not the vendored addons.
GD_ALL := $(shell git ls-files '*.gd' ':!:addons/**')
# The edit hook calls `make fmt FILES=<edited files>`, which may include files that are not GDScript.
GD_FMT := $(if $(FILES),$(filter %.gd,$(FILES)),$(GD_ALL))

setup:
	@command -v gdformat >/dev/null || pipx install "gdtoolkit==4.*"
	$(GODOT) --headless --import

fmt:
	@$(if $(GD_FMT),gdformat $(GD_FMT),true)

lint:
	@$(if $(GD_ALL),gdformat --check $(GD_ALL) && gdlint $(GD_ALL),true)

# No tests on main for now: the old gdUnit4 addon and its GDScript suites are gone, and change
# 0001 (PR #10) brings the C# suites (xUnit and GdUnit4Net) with their own `test` target.
test:
	@echo "make test: no suites yet (change 0001 adds them)"

validate:
	@$(SDLC) check

check: lint test validate exec-bits
