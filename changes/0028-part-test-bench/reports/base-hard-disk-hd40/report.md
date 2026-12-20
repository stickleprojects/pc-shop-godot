# Part report: base/hard-disk/hd40

- Name: Hard disk
- Kind: hard-disk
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

- Fitted in `slot.drive_35` of `base/drive-cage/cage525`, a slot that takes `drive-3.5`

## Size against its slot

| Measurement | Part | Slot opening |
|---|---|---|
| width | 0.101 m | 0.102 m |
| depth | 0.152 m | free |
| height | 0.035 m | free |

## Slots it has

- none

## Power

- Draws 0.18 A on +5V. Source: Conner Peripherals CP3044 Intelligent Disk Drive Product Manual, Revision II, October 1990, section 3.5 (typical power requirements), https://files.retropc.se/drivers_1/HD/CONNER/ATID/CP3044.html: +5V, 180 mA at spin-up (idle 160 mA)
- Draws 0.70 A on +12V. Source: Conner Peripherals CP3044 Intelligent Disk Drive Product Manual, Revision II, October 1990, section 3.5 (typical power requirements), https://files.retropc.se/drivers_1/HD/CONNER/ATID/CP3044.html: +12V, 700 mA, the average over spin-up (idle 100 mA; up to 900 mA for 500 microseconds)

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

