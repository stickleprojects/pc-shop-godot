# Spec: A start-up delay before the power-on checks, and a fan volume that depends on the cover

Intent: ./intent.md

## Summary

Switching the machine on lights the power LED and starts the fan at once. The power-on checks (the memory count, or the beep code) start only after a start-up delay set in the game's data (1 second for the 386 AT). The fan's volume comes from data: each fan model has a volume (its level with the cover off), each case model has a noise reduction (applied with the cover on). Core works out the volume from fan, case and cover, and the Godot layer applies it to the playing fan at once, without restarting the sound. The Esc menu freezes the delay, the checks and the fan. Switching off during the delay cancels it. The monitor light is amber during the delay.

## Requirements

- R1. Switching the machine on lights the power LED and starts the fan immediately; the checks (memory count or beep code) do not start until the start-up delay has passed.
- R2. The start-up delay is read from the game's data (`data/first_job.json`, documented in `docs/shop-data.md`), not set in code, and is 1 second for the 386 AT.
- R3. Each fan model has its own volume in the data: how loud it is with the cover off.
- R4. Each case model has its own noise reduction in the data. With the cover on the fan is quieter by that amount; with the cover off there is no reduction. Core works out the resulting volume from the fan, the case and the cover.
- R5. When the cover comes off or goes on while the machine is running, the fan's volume changes at once and the fan's sound does not restart.
- R6. While the Esc menu is open the machine stays switched on, and the start-up delay, the checks and the fan all stop where they are and carry on from there when the game resumes.
- R7. The cover-on fan level is today's fan volume, and the cover-off level is louder than it, by no more than the margin that keeps the beep at least 12 dB above the fan (about 3 dB). If the difference would be too small to notice, the cover-on level is lowered instead.
- R8. Switching off during the start-up delay cancels it: the fan stops and the checks never start. Switching on again starts a full new delay.
- R9. The monitor's light is amber during the start-up delay.
- R10. The documentation (`docs/shop-data.md`, the README's account of the first job and the sounds) describes the start-up delay, the fan volume and the case noise reduction.
- R11. The start-up delay does not count as a boot. A machine that has not booted since it was last changed cannot be handed back during the delay: the message line says "the machine doesn't boot", and the money and ticket are unchanged. A machine that has booted since it was last changed can still be handed back, as now.

## Acceptance criteria

- AC1 (R1): In a Core test, after switching on, the machine is in a start-up state with the power LED lit and the fan running, and has produced no check result (no memory count, no beep code).
- AC2 (R1): In a Core test, once the elapsed time reaches the start-up delay, the machine produces the checks' result (memory count or beep code), and not before.
- AC3 (R1): In engine, switching on through the switch starts the fan player and lights the LED at once, and the memory count text or the first beep appears only after the delay has passed.
- AC4 (R2): In a Core test, loading `data/first_job.json` gives the 386 AT a start-up delay of 1 second.
- AC5 (R2): In a Core test, a machine whose data gives a different start-up delay (for example 2.5 seconds) starts its checks after that delay, with no change in code.
- AC6 (R2): `make validate` (or the data's schema test) fails a machine whose start-up delay is missing or negative.
- AC7 (R3): In a Core test, every fan model in `data/first_job.json` has a volume, and a fan without one is rejected on loading.
- AC8 (R4): In a Core test, every case model in `data/first_job.json` has a noise reduction, and a case without one is rejected on loading.
- AC9 (R4): In a Core test, the fan volume with the cover off equals the fan's volume, and with the cover on equals the fan's volume minus the case's noise reduction, for at least two different fan and case combinations.
- AC10 (R5): In engine, with the machine running, taking the cover off raises the fan player's volume and putting it on lowers it, to the values Core gives, within the same frame or the next.
- AC11 (R5): In engine, across a cover change the fan player's playback position keeps advancing and the stream is not restarted.
- AC12 (R6): In a Core test, advancing time while paused does not advance the start-up delay, the checks or the fan; resuming continues from the point where it stopped (for example, a pause 0.4 s into a 1 s delay leaves 0.6 s after resuming).
- AC13 (R6): In engine, opening the Esc menu during the start-up delay and during the checks leaves the machine switched on, with the fan player paused, and closing it resumes the delay, the checks and the fan from where they were.
- AC14 (R7): In a Core test, the cover-on fan level in `data/first_job.json` is no louder than today's fan volume, and the cover-off level exceeds it by no more than the 3 dB margin; the beep is at least 12 dB above the fan with the cover off as well as on.
- AC15 (R7): In a Core test, the cover-off level is louder than the cover-on level by a difference large enough to notice (at least the minimum step named in the data or in a Core constant).
- AC16 (R8): In a Core test, switching off during the delay stops the fan, and advancing time past the original delay produces no check result.
- AC17 (R8): In a Core test, switching on again after such a cancel needs a full new delay before the checks start, however much of the earlier one had passed.
- AC18 (R8): In engine, switching off during the delay stops the fan player and no memory count or beep ever plays; switching on again starts the checks only after a full delay.
- AC19 (R9): In a Core test, the monitor light state is amber during the start-up delay and changes only when a picture appears.
- AC20 (R9): In engine, the monitor's light shows the amber material during the start-up delay.
- AC21 (R1, R3, R4): Existing tests that expect the beep or screen text straight after switching on are updated to allow for the start-up delay (through a shared test helper in `tests/Game/Support/`), and `make test` exits 0.
- AC22 (R10): `docs/shop-data.md` documents the start-up delay, the fan volume and the case noise reduction fields, and the README describes them; `make validate` exits 0.
- AC23 (R11): In a Core test, a machine with a newly fitted working card is refused hand-back during its first start-up delay, with the "doesn't boot" refusal and the money and ticket unchanged, and is accepted once its checks have booted it.
- AC24 (R11): In a Core test, a machine that has booted since it was last changed, then been switched off and on again, can be handed back during the new start-up delay.
- Untestable (R7): "If that difference is too small to notice" because whether a difference is noticeable is a judgement Kieron makes by ear from samples; AC15 tests only a minimum step, and the final volumes are his choice.

## Policy concerns

None. Checked `sdlc-security-policy`: the change handles no user data, credentials, network access or external dependencies.

## Out of scope

- Faulty or ticking fans (M4), and spin-up or spin-down sounds.
- Several fans in one machine, and fans on graphics cards: the data is not to stand in their way, but they are not built here.
- Choosing the final volumes: Kieron picks them by ear from samples with the beep playing over each, as in 0012.
