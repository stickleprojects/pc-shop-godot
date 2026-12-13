# PC Shop (Godot)

A PC repair and build shop game: the player opens a machine, finds the fault with real diagnostic tools, fixes it and closes it up, all hands-on in 3D. Built in Godot 4 with a deliberately retro look: the scene is drawn at 640×480 and scaled up crisp, with real lighting, shadows, textures, edge outlines and hover labels, so every part is recognisable at a glance.

It is the successor to a DOS/486 version that was frozen on 13 Dec 2026 (README, *History: why Godot*). The Blender models, the named attachment points and the bench rules carried over from it; the DOS code did not. The README is the full description of the game: keep it complete, and never rely on the old repo.

- Work goes through the claude-sdlc pipeline: `/sdlc-intent`, `/sdlc-plan`, `/sdlc-build`, `/sdlc-pr`, `/sdlc-next`.
- It is an original game: no names, art, brands or content from existing games. Assets (models, textures, sounds, fonts) are either made by us (models and textures in Blender, through the Blender MCP) or sourced from the internet under a licence that allows their use in the game; a sourced asset is recorded with its source URL, author and licence beside it (for example a `README.md` in its folder). Nothing is taken from an existing game. All models live in one file, `assets/models/models.blend`, for now; `tools/export_gltf.py` exports the parts we want to `.glb`, which are committed.
- Identifiers and comments are English. GDScript, formatted with gdformat and checked with gdlint.
- Targets: Linux and Windows desktop.

Deploy targets: none
Bug path: fast

## Commands

| Command | Does |
|---|---|
| `make setup` | Installs gdtoolkit if missing, and imports the project headless (`godot --headless --import`) |
| `make fmt` / `make lint` | gdformat, and gdformat --check plus gdlint, on our GDScript (not `addons/`) |
| `make test` | All gdUnit4 suites under `res://test`, headless; reports in `reports/` |
| `make check` | lint, test, validate, exec-bits: what CI runs |
| One suite | `godot --headless --path . -s -d res://addons/gdUnit4/bin/GdUnitCmdTool.gd --ignoreHeadlessMode -a res://test/test_project_settings.gd` |

- Godot is 4.7.2 (`godot` on the laptop's PATH; CI downloads the same version in `.github/actions/setup-stack/action.yml`).
- gdUnit4 is vendored in `addons/gdUnit4` (v6.2.3).
- Reference images for frame checks are made in CI's software renderer (GitHub's runners have no GPU), or compared with a tolerance; never taken from a local GPU.

## The shared laptop

Several Claude sessions share this laptop, and Kieron playtests on it. Headless Godot runs (`make test`, `make check`, imports) are heavy: run them through `~/.local/bin/heavy`, and check `$XDG_RUNTIME_DIR/cpu-quiet` first. A live Godot window or a recording is exclusive (the global CLAUDE.md has the rules).
