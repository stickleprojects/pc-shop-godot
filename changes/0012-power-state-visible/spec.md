# Spec: See and hear that the power is on: a case LED, a fan and a monitor light

Intent: ./intent.md

## Summary

The machine shows its power state three ways. The case's power LED (one of the two LEDs on the front) is lit while the power is on and dark while it is off. A quiet, steady fan whirr loops while the power is on and the fan works, and is silent otherwise, including while the game is paused. The monitor's lamp is never dark: amber when the monitor has no picture (PC off, or on with a dead card), green when it has a picture. The decisions (whether the fan works, and what each light and the fan do for a machine state) live in `src/Core` and are tested in xUnit; the Godot layer (`src/Game`) lights the parts and plays the loop, tested in engine. The second case LED stays dark and is named "Hard disk LED". Everything the player could do before, every guard, beep code, caption and price, is unchanged.

| Power | Card | Case LED | Fan | Monitor light |
|---|---|---|---|---|
| Off | any | dark | silent | amber |
| On | dead, or none fitted | lit | whirring | amber |
| On | working | lit | whirring | green |

## Requirements

- R1. The machine model holds whether the fan works, and in this change the fan always works.
- R2. Core decides, for each machine state, whether the case power LED is lit (lit when the power is on, dark when off), whether the fan whirrs (only when the power is on and the fan works), and the monitor light's colour (green when the power is on and the card is working, otherwise amber, never dark), as in the table above.
- R3. One of the two case LEDs is the power LED: green, named "Power LED" on hover with the hand, lit while the power is on and dark while it is off, and readable at a glance from the start view with the cover on and with it off.
- R4. The other case LED stays dark and is named "Hard disk LED" on hover with the hand, until the machine has a hard disk.
- R5. While the fan whirrs per R2, a quiet, steady whirr plays from the machine; it stops when the power goes off and while the game is paused (Esc), and starts again when the game resumes. It has no caption.
- R6. The monitor's lamp is named "Monitor light" on hover with the hand, and shows amber or green as R2 decides, following the machine's state as it changes.
- R7. Sound is never the only sign of the power state: the case LED shows it without sound.
- R8. The beep code can still be heard and counted over the whirr, and `make audio` still passes, with the whirr not breaking its checks of the beep's tones and the click.
- R9. The case LEDs and the monitor lamp are parts the game can light and are readable at 640×480, and the fan sound is our own or licensed for use in the game, with its source, author and licence recorded beside it.
- R10. The monitor light is not the only sign of whether there is a picture: the screen itself shows it.
- R11. Everything the player could do before still works with the mouse alone, and every guard, beep code, caption and price is unchanged.

## Acceptance criteria

- AC1 (R1): A Core xUnit test shows a new machine's fan works, and that the machine model exposes the fan state (a machine whose fan is set not to work reports it).
- AC2 (R2): A Core xUnit test over every row of the table (power off, power on with a dead card, power on with no card fitted, power on with a working card) asserts the case LED lit state, the fan whirring state and the monitor light colour.
- AC3 (R2): A Core xUnit test shows that, with a fan that does not work, the fan does not whirr whatever the power state, and that the monitor light is never dark in any machine state.
- AC4 (R3): An in-engine test shows the power LED is green and is named "Power LED" on hover with the hand.
- AC5 (R3): An in-engine test shows the power LED is lit after power-on and dark after power-off, by its material's emission or colour changing.
- AC6 (R3): An in-engine frame test at 640×480 of the start view shows the power LED visibly different between power on and power off, with the cover on and with the cover off.
- AC7 (R4): An in-engine test shows the second case LED is dark in every power state and is named "Hard disk LED" on hover with the hand.
- AC8 (R5): An in-engine test shows the fan loop plays when the power goes on, stops when the power goes off, stops when the game is paused with Esc, and plays again when the game resumes while the power is still on.
- AC9 (R5): An in-engine test shows the fan loop raises no caption.
- AC10 (R6): An in-engine test shows the monitor lamp is named "Monitor light" on hover with the hand.
- AC11 (R6): An in-engine test shows the monitor lamp is amber with the power off, amber with the power on and a dead card, and green with the power on and a working card, and changes colour when the state changes (for example when the card is swapped).
- AC12 (R7): An in-engine test with the audio bus muted shows the power LED still changes between power on and power off.
- AC13 (R8): `make audio` exits 0 with the whirr playing, and still finds the beep's tones and the click, each apart from the next: between them it hears nothing louder than the whirr, whose level stays below the beep's by AC14's margin.
- AC14 (R8): An audio test shows the beep's loudness exceeds the whirr's loudness by a margin held as a named constant, so the beep's count can be heard over the whirr.
- AC14b (R5): An audio test shows the whirr is steady: over several repeats of the loop, including the points where it starts again, there is no gap, and its loudness stays within a named tolerance.
- AC15 (R9): An in-engine test shows the `leds` parts and the monitor lamp are separate parts with their own materials the game can light, and a frame test at 640×480 shows each as at least a minimum number of pixels across.
- AC16 (R9): The fan sound's folder has a `README.md` giving its source (or that it is made by us), author and licence, and `make validate` exits 0.
- AC17 (R10): An in-engine test shows the screen displays a picture when the monitor light is green and none when it is amber, so the picture can be told without the light's colour.
- AC18 (R11): The existing in-engine suites for the first job (open, find the fault, swap the card, close, power-on, beep codes, captions, prices) pass, changed only where they name the case's LEDs or the monitor's lamp ("LEDs" becomes "Power LED" and "Hard disk LED", and the lamp gets its own name), and an end-to-end in-engine test plays the whole loop with mouse input only.

## Policy concerns

None. Checked `sdlc-security-policy`: the change handles no user data, credentials or network access, and adds no external dependency. The fan sound is an asset under the CLAUDE.md asset rule (ours, or sourced with its source URL, author and licence recorded).

## Out of scope

- A dead fan as a fault (a fan part, stock, a job and a way to fit it). It goes to M4 (Power and diagnosis).
- A hard disk and the Hard disk LED's lighting. Here that LED is only named and stays dark.
- A caption for the fan sound.
- Changing the roadmap document beyond what the intent lists (M2 takes this change, M4 gains a dead-fan job).
