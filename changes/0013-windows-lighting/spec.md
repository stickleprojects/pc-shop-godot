# Spec: the Windows build is almost black: the lights don't light the scene (bug)

<!-- Stage 2 (Design) for a bug. A short spec generated from bug.md: what must be true once
it's fixed, and one acceptance test per symptom. The plan's first step is the failing test. -->

Bug: ./bug.md

The cause: on Windows the game draws through the PC's OpenGL driver, and the virtual machine's (Mesa SVGA3D, OpenGL 4.1) loses the key and fill lights. The same build started with `--rendering-driver opengl3_angle`, Godot's OpenGL on top of Direct3D 11, is lit correctly in the same machine. The release's smoke test doesn't look at which of the two the game used, so nothing would notice a build that went back to OpenGL.

## Requirements

- R1. Started normally, with no options, the Windows build draws through Direct3D 11 (Godot's `opengl3_angle` driver) on every Windows PC, and the scene is lit as on Linux. Linux keeps drawing through OpenGL.
- R2. A release whose Windows build does not draw through Direct3D 11 is not published: the Windows smoke test fails and says why.

## Acceptance criteria

- AC1 (R1): the case `windows_draws_through_direct3d` in `tools/tests/export_scripts_test.sh` fails before the fix and passes after: `project.godot` sets `gl_compatibility/driver.windows` to `opengl3_angle` in its `[rendering]` section, and sets no driver for Linux or for all platforms.
- AC2 (R1): Human check: in the Windows 11 VM, a build with the fix, started with a double-click on `play.cmd` and no options, shows the case, bench and background in their colours, with shadows on the bench, and its log names `Direct3D11`.
- AC3 (R2): the case `smoke_windows_needs_direct3d` in the same file fails before the fix and passes after: `tools/release/smoke.sh`, given a Windows executable whose log names an OpenGL driver, fails with a message that names Direct3D 11.
- AC4 (R2, R1): the cases `smoke_windows_direct3d_passes` and `smoke_linux_opengl_passes` in the same file pass: `smoke.sh` accepts a Windows executable whose log names `Direct3D11`, and a Linux executable whose log names an OpenGL driver.
- AC5 (R2): the existing test `test_publish_needs_both_smoke_jobs` in `tools/tests/release_files_test.py` passes: the release's `publish` job needs `smoke-windows`, so a failed Windows smoke test publishes nothing.

## Out of scope

- A check of the Windows build's picture in CI. The smoke test checks the driver, and the picture is checked by eye in the VM (AC2).
- Windows PCs where Direct3D 11 can't start. Godot's own fallback to OpenGL stays on there, so the game still starts.
