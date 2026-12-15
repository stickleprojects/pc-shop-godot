# Intent: A start-up delay before the machine's power-on checks, and a fan that is louder with the cover off

Originator: Kieron Wray
Product owner: Kieron Wray
Milestone: M2
Adjustment: 0011-post-delay-and-fan-volume

## Problem

Two things about the running machine don't match a real PC. Kieron found both on 15 Dec 2026, playtesting 0012.

**The machine starts its checks the instant it is switched on.** The memory count or the beep code comes at once with the click of the switch. A real PC spins up its fan first, and its power-on checks (the POST) follow a moment later. Other kinds of machine will take more or less time, so one fixed length won't do.

**The fan sounds the same with the cover on or off.** A real machine is louder with its case open. The fan's volume is also fixed in its sound file, so a later machine with a noisier fan or a quieter case couldn't sound any different.

## Proposed outcome

1. **The fan comes first.** Switching on lights the power LED and starts the fan at once. The checks (the memory count, or the beep code) start after a **start-up delay**.
2. **The start-up delay is configurable.** It is set in the game's data, not in code, and starts at 1 second for the 386 AT.
3. **Volume belongs to the fan.** Each fan model has its own volume in the data. This is how loud it is with the cover off.
4. **Noise reduction belongs to the case.** Each case model has its own noise reduction in the data. With the cover on, the fan is quieter by that much. With the cover off, there is no reduction.
5. **The change is heard straight away.** If the cover comes off or goes on while the machine is running, the volume changes then, without the fan's sound restarting.
6. **The Esc menu freezes everything as it is.** The machine stays switched on. The start-up delay, the checks and the fan all stop where they are, and carry on from there when the game resumes (Kieron, 16 Dec 2026).
7. **Today's fan volume is the cover-on level.** With the cover off the fan is louder, by no more than the 3 dB or so that the beep allows. If that difference is too small to notice, the cover-on level comes down instead.
8. **Switching off during the start-up delay cancels it.** The fan stops and the checks never start. Switching on again starts a full new delay.
9. **The monitor's light is amber during the start-up delay,** as whenever there is no picture.

## Affected users and systems

- **Players:** the machine sounds more like a real one, and opening the case can be heard.
- **Core (`src/Core`):** the machine needs a state between switched on and checks started, because today switching on gives the result at once. Core also works out the fan's volume from the fan, the case and the cover. Tested in xUnit.
- **Godot layer (`src/Game`):** the wait before the checks, and the fan player's volume. Tested in engine.
- **Data (`data/first_job.json`, `docs/shop-data.md`):** the start-up delay, the fan's volume and the case's noise reduction.
- **Existing tests:** those that expect the beep or the screen text straight after switching on now have to allow for the start-up delay.
- **README:** the account of the first job and of the sounds.

## Constraints

- **The beep code must stay easy to count over the fan,** with the cover off as well as on. 0012 requires the beep to be at least 12 dB louder than the fan. The fan is about 15 dB under it today, which leaves about 3 dB to raise it by.
- **Volumes are chosen by ear.** Kieron picks them from samples with the beep playing over each, as in 0012.
- **Room for later machines:** the data should not stand in the way of several fans in one machine, or fans on graphics cards. Neither is built here.
- **Left out:** faulty or ticking fans (M4), and spin-up or spin-down sounds.
- **Coding standards (0005):** decisions in Core, no magic numbers, shared test helpers.

## Open questions

None. Kieron settled the fan's two levels, switching off during the start-up delay, the monitor's light and the Esc menu on 16 Dec 2026, and the answers are above.
