# Part report: base/motherboard/mb386

- Name: Motherboard
- Kind: motherboard
- Pretend machine: 386 AT (the first job's machine)

## The part alone

![alone_above](alone_above.png)
![alone_front](alone_front.png)
![alone_left](alone_left.png)
![alone_right](alone_right.png)

## The part in place

![view_1](in_place/view_1.png)
![view_2](in_place/view_2.png)
![view_3](in_place/view_3.png)
![view_4](in_place/view_4.png)

## What it plugs into

- Fitted in `slot.motherboard` of `base/case/at-desktop`, a slot that takes `motherboard`

## Size against its slot

| Measurement | Part | Slot opening |
|---|---|---|
| width | 0.440 m | free |
| depth | 0.004 m | free |
| height | 0.360 m | free |

## Slots it has

- `slot.cpu` takes `cpu-socket`: holds `base/cpu/c386`
- `slot.memory.1` takes `memory-30pin`: holds `base/memory/simm1m`
- `slot.memory.2` takes `memory-30pin`: holds `base/memory/simm1m`
- `slot.memory.3` takes `memory-30pin`: holds `base/memory/simm1m`
- `slot.memory.4` takes `memory-30pin`: holds `base/memory/simm1m`
- `slot.isa.1` takes `isa`: holds `base/graphics-card/vga16`
- `slot.isa.2` takes `isa`: empty
- `slot.isa.3` takes `isa`: holds `base/drive-controller/dc16`
- `slot.isa.4` takes `isa`: empty
- `slot.isa.5` takes `isa`: empty
- `slot.isa.6` takes `isa`: empty

## Power

- Draws: 0.00 A (nothing)

## Start-up checks

The pretend PC's answer at each stage, in the order the checks run:

1. Power: passes (not answered by this part)
2. Cpu: passes (not answered by this part)
3. Memory: passes (not answered by this part)
4. Video: passes, the monitor shows a picture (not answered by this part)
5. Drives: passes (not answered by this part)

## Checks (the machine check's findings for this part)

- **PASS** Size against its slot, and its own slots against the parts they take
- **PASS** Layout of its own slots
- **PASS** Parts that run into each other
- **PASS** Size against the standard size of its slot
- **PASS** Room around it
- **PASS** Power drawn against the power supply's
- **PASS** Power figures against the typical range for its kind

