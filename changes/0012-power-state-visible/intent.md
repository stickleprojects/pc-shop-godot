# Intent: See and hear that the power is on: a case LED, a fan and a monitor light

Originator: Kieron Wray
Product owner: Kieron Wray
Milestone: M2
Adjustment: 0009-power-state-visible

## Problem

Kieron's playtest of 0008 on 15 Dec 2026 found that the player can't easily tell whether the machine is on: "the on off switch needs clearer indication if the power is on or not".

With the first job's dead card, a machine that is on looks almost the same as one that is off. The beep sounds once, at power-on, and the screen stays blank either way. Yet the player has to know: the power must be off before a card can be pulled or fitted, and on to see whether the repair worked.

The models already have painted lamps, and they mislead: one of the two small LEDs on the case front is always pale and the other always dark, and the lamp on the monitor is always red. None of them follows the power.

## Proposed outcome

1. **The case's power LED works.** One of the two LEDs already on the front becomes the power LED: green, and named "Power LED" on hover with the hand. It is lit while the power is on and dark while it is off. The player can tell which at a glance from the start view, with the cover on or off. The other LED stays dark, named "Hard disk LED", until the machine has a hard disk.
2. **The fan whirrs.** While the power is on and the fan works, a quiet, steady whirr plays from the machine. It stops when the power goes off, and while the game is paused (Esc), and starts again when the game resumes. It has no caption, because the LED shows the same thing. In this change the fan always works, but the machine model holds whether it does, so a dead fan would be silent without further work on the sound.
3. **The monitor's lamp works.** The monitor has power of its own, so its light is never dark. On hover with the hand it is named "Monitor light":
   - **amber** when it has no picture: the PC is off, or it is on and the card is dead;
   - **green** when it has a picture from the PC.

   With the case LED lit and the monitor amber, the player can see that the PC is on and the picture is what's missing. That points at the card.
4. **What the player could do before still works.** The whole loop still plays with the mouse alone, and every guard, beep code, caption and price stays as it is.

| Power | Card | Case LED | Fan | Monitor light |
|---|---|---|---|---|
| Off | any | dark | silent | amber |
| On | dead, or none fitted | lit | whirring | amber |
| On | working | lit | whirring | green |

## Affected users and systems

- **Players:** they can see and hear the power state, and get a first clue that the fault is in the picture.
- **Core (`src/Core`):** whether the fan works, and what the case LED, the fan and the monitor light show for each machine state. Tested in xUnit.
- **Godot layer (`src/Game`):** the two lights and the looping fan sound, following the machine's state. Tested in engine.
- **Assets:** the case's LEDs (`leds`) and the monitor's lamp become parts the game can light, and bigger if they can't be read at 640×480 (`tools/make_models_blend.py`, `assets/models/models.blend`, exported to `.glb`), and the fan sound, which is our own or licensed for use in the game.
- **The audio check (`make audio`):** it listens for the beep's tones and the click, with quiet between them, so a constant whirr would break it as it stands.
- **Roadmap:** M2's scope takes this change, and M4 (Power and diagnosis) gains a dead-fan job.

## Constraints

- **A dead fan as a fault is left out.** It needs a fan part, stock, a job and a way to fit it. It goes to M4.
- **Sound is never the only sign:** a player without sound can still tell the power state from the LED.
- **The beep stays clear:** the beep code can still be heard and counted over the whirr.
- **The retro look stays:** 640×480, the outlines and the limited palette. Amber and green are easy to confuse for some colour-blind players, so the monitor light must not be the only way to tell that there is a picture (the screen itself shows it).
- **Coding standards (0005):** decisions in Core, no magic numbers, shared test helpers.

## Open questions

None. Kieron agreed the proposed answers on 15 Dec 2026 (the LED's colour, the whirr while paused, no caption, the hover names and the second LED), and they are in the outcome above.
