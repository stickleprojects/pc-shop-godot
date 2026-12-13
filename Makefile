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

# gdUnit4 headless; --remote-debug to a closed port stops Godot dropping into its interactive debugger
# on a script error. Reports go to reports/, which CI keeps as an artifact.
test:
	$(GODOT) --headless --path . -s -d --remote-debug tcp://127.0.0.1:0 \
	  res://addons/gdUnit4/bin/GdUnitCmdTool.gd --ignoreHeadlessMode -a res://test -rd reports

validate:
	@$(SDLC) check

check: lint test validate exec-bits
