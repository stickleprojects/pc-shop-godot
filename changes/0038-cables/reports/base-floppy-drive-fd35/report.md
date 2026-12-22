# Part report: base/floppy-drive/fd35

- Name: Floppy drive
- Kind: floppy-drive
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

- Fitted in `slot.bay_35` of `base/case/at-desktop`, a slot that takes `drive-3.5`

## Size against its slot

| Measurement | Part | Slot opening |
|---|---|---|
| width | 0.102 m | 0.102 m |
| depth | 0.163 m | free |
| height | 0.026 m | free |

## Slots it has

- none

## Power

- Draws 0.30 A on +5V. Source: TEAC FD-235HF-C929/C940/C991 Micro Floppy Disk Drive Specification, Rev. A, Table 7.1-1: +5V single supply, read or write operation, typical 0.30 A (standby 8 mA, seek 0.56 to 0.60 A, spindle start 0.62 A; +12V not required); https://hxc2001.com/download/datasheet/floppy/thirdparty/Teac/FD-235HF-C9xx.pdf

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

