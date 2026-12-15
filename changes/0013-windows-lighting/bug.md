# Bug: the Windows build is almost black: the lights don't light the scene

<!-- Stage 1 (Plan), for a bug found in testing or use. Lighter than an intent: say what
happens, what should happen and how to see it. Drafted by Claude with whoever found it,
accepted by the product owner. Merging this file triggers spec generation (a short spec). -->

<!-- block: header -->
Found by: Kieron
Product owner: Kieron
Came from: 0007-early-export
<!-- /block: header -->

## What happens

In the first Windows build, the 3D scene is almost black. The case, the monitor and the bench are flat, very dark greys on a black background, with no colour, highlights or shadows. The floppy drives, the buttons and the "386 AT" badge can barely be made out. The panels drawn over the scene (the tools, the customer's job, the money) look right.

![The Windows build in the VM](windows-vm.png)

It looks as if only the scene's dim ambient light is drawn, and neither the key light nor the fill light.

## What should happen

The Windows build shows the same lit scene as Linux: a pale case, a tan bench, a blue background and shadows on the bench. 0001-bench-and-cover requires it (R7: one key light, one fill light, and the case casts a shadow on the bench), and the game's look depends on every part being recognisable at a glance.

This is nearly the same view in a Linux test frame (software renderer), from the 0012-power-state-visible branch. That branch adds the power lights and leaves the key, fill and ambient lights as they were, so the lighting is what to compare.

![Nearly the same view on Linux](linux-reference.png)

Product owner decided (Kieron, 15 Dec 2026): the Windows build uses Direct3D (Godot's `opengl3_angle` driver) by default on every Windows PC, not only on the driver that shows the fault. Linux stays on OpenGL.

## Steps to reproduce

1. Start the Windows 11 VM (`pc-shop-win11`, VirtualBox).
2. In Windows, open `P:` and double-click `play.cmd`, which copies the build to the local disk and starts `PcShop.exe`.
3. Accept the first customer's job and look at the machine on the bench.

Seen on the one run with the default driver. With Direct3D instead, the same build in the same VM is lit correctly: press Win+R and run

```
cmd /c "%LOCALAPPDATA%\PcShopBuild\PcShop.exe" --rendering-driver opengl3_angle
```

![The same Windows build, started with Direct3D](windows-vm-direct3d.png)

## Where seen

- The Windows build from the Release workflow's dry run 49456018781 (`pc-shop-0.1.0-windows-x86_64`, commit c71e07d), made before v0.1.0 was published. The published v0.1.0 (commit 008118a) has the same number, lights and renderer settings, so the fault is expected there too, but it has not been run in the VM.
- Windows 11 64-bit in VirtualBox 7.2.6, guest additions 7.2.6, VBoxSVGA graphics with 3D acceleration on and 256 MB of video memory. The host is a Linux laptop with Intel UHD Graphics 620.
- The game uses Godot 4.7.2's Compatibility renderer (OpenGL 3). Its log from this run names the graphics driver and has no errors:

  ```
  OpenGL API 4.1 (Core Profile) Mesa 24.0.2 - Compatibility - Using Device: Mesa - SVGA3D; build: RELEASE;
  PcShop: main scene ready
  ```

  SVGA3D is the virtual machine's own graphics driver. A real PC uses its graphics card maker's driver instead.

So the fault appears only when the game draws through the VM's OpenGL driver. The scene, its lights and the exported files are sound.

Not known yet: whether any real Windows PC's OpenGL driver shows it too. The VM is the only Windows machine the game has been played on.

The release's smoke test (0007-early-export, R5) did not catch this: it checks that the game loads and runs without an error, not what the picture looks like. It also never used the driver path that fails here: the Windows runner has no OpenGL 3.3, so Godot switched to Direct3D there by itself (runs 49456018781 and 49469814844).
