# Part report: base/power-supply/abc1

- Name: Power supply
- Kind: power-supply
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

- Fitted in `slot.power_supply` of `base/case/at-desktop`, a slot that takes `power-supply`

## Size against its slot

| Measurement | Part | Slot opening |
|---|---|---|
| width | 0.175 m | free |
| height | 0.086 m | free |
| depth | 0.199 m | free |

## Slots it has

- `slot.fan` takes `fan`: holds `base/fan/f80`

## Power

- Draws: 0.00 A (nothing)
- Supplies up to 19.80 A on +5V. Source: IBM Personal Computer AT (5170) Technical Reference, power supply: maximum output current of each line, as quoted at https://minuszerodegrees.net/5170/psu/5170_psu_line_ratings.htm
- Supplies up to 7.30 A on +12V. Source: IBM Personal Computer AT (5170) Technical Reference, power supply: maximum output current of each line, as quoted at https://minuszerodegrees.net/5170/psu/5170_psu_line_ratings.htm
- Supplies up to 0.30 A on -5V. Source: IBM Personal Computer AT (5170) Technical Reference, power supply: maximum output current of each line, as quoted at https://minuszerodegrees.net/5170/psu/5170_psu_line_ratings.htm
- Supplies up to 0.30 A on -12V. Source: IBM Personal Computer AT (5170) Technical Reference, power supply: maximum output current of each line, as quoted at https://minuszerodegrees.net/5170/psu/5170_psu_line_ratings.htm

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
- **NOTE** Size against the standard size of its slot: base/power-supply/abc1 (in slot.power_supply of base/case/at-desktop) is larger than the standard size for a 'power-supply' slot: its width is 0.175 m against 0.150 m, its height is 0.086 m against 0.086 m, its depth is 0.199 m against 0.140 m
- **PASS** Room around it
- **PASS** Power drawn against the power supply's
- **PASS** Power figures against the typical range for its kind

