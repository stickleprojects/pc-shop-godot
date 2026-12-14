# Spec: The first customer: a thin shop loop from job to payment

<!-- Stage 2 (Design). Generated from intent.md with the policy skills applied.
Reviewed by the product owner; flagged concerns resolved with policy owners. -->

Intent: ./intent.md

## Summary

The first playable shop loop, with one customer, one machine and one fault. A job ticket on a 2D panel shows the customer, the machine (a 1989 386 AT), the complaint and the pay. Accepting it puts the bench case on the bench, dressed as a 386 AT with an ISA VGA card fitted, and a monitor beside it. The Core machine model holds the fault as state: a dead VGA card fails POST with a video beep code and a blank monitor, and a working card boots, every time. The player switches on (cover on or off), hears and reads the beep code, undoes the card's bracket screw, drags the dead card out (to the bin), buys a working card from a stock panel (its price comes off the money), fits it and screws it in, switches on again and sees a POST screen and a single short beep. Handing back from the ticket pays the job and closes it. Guards refuse what can't be done and say why on screen. The numbers (start money, pay, card price), beep patterns and POST text are data and our own, and the loop is played with no developer keys.

## Requirements

- R1. A job ticket is shown as a 2D panel. It shows the customer's name, the machine (a 1989 386 AT), the complaint ("won't show a picture") and what the job pays. Accepting it puts the machine on the bench. There is no walk-in or counter scene.
- R2. The machine on the bench is the existing bench case dressed as a 386 AT, with an ISA VGA card fitted in a slot, held by its bracket screw. A monitor model sits on the bench beside the case.
- R3. The Core machine model (`src/Core`, no Godot assembly reference beyond value types) holds power state, slots, the cards in them and a POST result with its beep code. A machine with a dead VGA card fitted fails POST with the video beep code, and one with a working VGA card boots, every time and whatever the order of play (power cycled any number of times, cards swapped back and forth).
- R4. The player switches the machine on with a power switch on the case, clicked with the select tool. Powering on with the cover off is allowed.
- R5. With the dead card fitted, powering on leaves the monitor blank and sounds the video beep code (1 long, 2 short) as audio, and the same code is shown at once as an on-screen caption, so the game can be played muted.
- R6. With the power off and the cover off, the player removes the dead card: first undoing its bracket screw with the screwdriver (a hold on the screw, as for the cover, the screw going to the tray), then dragging the card up out of its slot. The removed dead card goes to a bin, where it is gone from the bench.
- R7. A stock panel offers a working VGA card with its price. Taking one deducts the price from the money, and the money readout shows it. A card can be taken only when the money covers its price.
- R8. With the power off and the cover off, the player drags the working card into the empty slot and screws its bracket in with the screwdriver. The card counts as fitted only once it is in the slot and screwed.
- R9. With the working card fitted and screwed, powering on shows a BIOS POST screen on the monitor (a memory count, then `C:\>`) and sounds a single short beep, also shown as a caption.
- R10. The player hands the machine back from the ticket. The job's pay is added to the money, so the money rises by the pay less the card's price, and the ticket closes.
- R11. Guards, each refusing with a reason shown on screen: (a) a machine that does not boot cannot be handed back; (b) a card cannot be pulled with the power on; (c) a card cannot be fitted with the power on; (d) the card cannot be reached (its screw, or the card) with the cover on; (e) a card cannot be taken from stock when the money is less than its price.
- R12. The start money, the job's pay and the VGA card's price, the beep patterns and the POST screen text are data, not literals in C# code. The values are start money £50 (enough for one card), pay £120 and card price £45.
- R13. The whole loop, from accepting the ticket to being paid, is played with the mouse and the existing controls alone, with no developer keys. A first-time player finishes it in under 5 minutes.
- R14. All content is our own: the customer's name, the BIOS screen text, the beep patterns, the card's look and the monitor. No real BIOS vendor's text or branding is used. The beep sounds are generated or sourced under a licence that allows their use, recorded beside them, and the monitor and VGA card models (with bracket and screw) are made in `assets/models/models.blend` and exported by `tools/export_gltf.py`.
- R15. The change adds no deadlines, reputation, damage, parts ordering, other faults, diagnostic tools or other machine parts.
- R16. Every sound the game plays (the beep codes, the cover's click, and any later sound) has a caption: free text from the data, such as "Beep: 1 long, 2 short", "Click" or "♪ weird music ♪", shown on screen as written, like a closed caption. Captions are an option in the pause menu, on by default, so R5 and R9 hold as written unless the player turns them off.
- R17. Every sound is logged whenever it would play, whatever the audio state (no audio device, a muted bus or zero volume): a log line naming the sound and its caption, and a record the tests can read. Tests of gameplay sounds rely on this log, not on audio output.

## Acceptance criteria

- AC1 (R1): an in-engine UI test loads the game and finds the ticket panel showing the customer's name, "386 AT" with 1989, the complaint "won't show a picture" and the pay from the job data; before accepting, no machine is on the bench; there is no counter or walk-in scene in the project.
- AC2 (R1): an in-engine UI test clicks Accept on the ticket: the machine is on the bench and the ticket shows the job as accepted.
- AC3 (R2): an in-engine scene test after accepting finds the bench case, an ISA VGA card in a slot at the model's named attachment point with its bracket screw in, and a monitor node on the bench beside the case; the case shows the 386 AT dressing (the named dressing node or material from the data is present) and the ticket's machine name matches it; the screen shows nothing before power-on.
- AC4 (R3): xUnit tests on the Core machine model: a dead VGA card fails POST with the video beep code, a working card passes with the single-short code; the result is the same over repeated power cycles and over swap sequences in any order (dead to working to dead to working); with no VGA card at all, the result is also a failure; the Core assembly's Godot references stay within the ADR 0001 allowlist (`GodotAllowlistTests` from 0005, or `NoGodotReferenceTests` until 0005 replaces it), and `make coverage` passes.
- AC5 (R4): an in-engine input test clicks the power switch with the select tool, through injected mouse events, with the cover on and again with the cover off: both power the machine on; a second click powers it off.
- AC6 (R5): an in-engine test powers on the dead-card machine: the monitor stays blank (screen shows no POST text), the beep player is asked to play the video code (1 long, 2 short, with the tone lengths from data), and the caption shows that code on screen in the same frame the sound starts.
- AC7 (R6): an in-engine input test with the cover off and power off, with the screwdriver chosen: a hold on the card's bracket screw undoes it into the tray; then dragging the card upward lifts it out of its slot and the slot is empty; dragging it onto the bin removes it from the bench. Dragging the card before the screw is out leaves it in its slot.
- AC8 (R7): an in-engine UI test finds the stock panel with the working VGA card and its price from the data; taking a card lowers the money readout by exactly that price and puts one working card in hand; an xUnit test checks the same deduction in Core, and that with less money than the price, taking a card is refused and the money is unchanged.
- AC9 (R8): an in-engine input test drags the working card into the empty slot and checks it is seated but not yet counted as fitted; holding the screwdriver on its bracket screw then fixes it and the screw leaves the tray count by one; a seated but unscrewed card does not boot the machine.
- AC10 (R9): an in-engine test powers on with the working card fitted and screwed: the monitor shows the memory count and then `C:\>` in the order, the beep player is asked to play a single short beep, and the caption shows it. A frame check under `make frames` shows the POST screen on the monitor as more than one colour with the text legible at 640×480 (glyph height at least 8 px).
- AC11 (R10, R3): an in-engine UI test, after the working card has been fitted and the machine has booted, hands back from the ticket: the money readout rises by pay less the card's price (with the data, 50 to 5 on buying the card, then 125), the ticket closes, and handing back a second time is not possible. An xUnit test checks the same arithmetic in Core.
- AC12 (R11): an in-engine test tries to hand back with the dead card still fitted (and again with the power off and the working card unscrewed): the hand-back is refused, the money and ticket are unchanged, and the on-screen message states that the machine does not boot.
- AC13 (R11): an in-engine test tries to pull the card with the power on (the screw out, the cover off): the card stays in its slot and an on-screen message says the power must be off.
- AC14 (R11): an in-engine test tries to fit the working card with the power on: the card is not seated and an on-screen message says the power must be off.
- AC15 (R11): an in-engine test with the cover on tries to undo the card's screw and to pull the card: neither happens and an on-screen message says the cover must be off.
- AC15a (R11): an in-engine test sets the money below the card's price in a data fixture and tries to take a card: no card is taken, the money is unchanged, and an on-screen message says there isn't enough money.
- AC16 (R12): a test changes the money, pay, price, beep patterns and POST text in a data fixture and the game follows each; `grep` finds no literal for these in the `.cs` files; `make lint` exits 0.
- AC17 (R13): one in-engine end-to-end test plays the whole loop through injected mouse events only (accept, power on, cover off with the screwdriver, screw out, pull the card, bin it, take a working card, fit it, screw it, power on, hand back) with no developer key, ending with the ticket closed and the money at the expected value. The under-5-minutes playtest is a human check (see Untestable below).
- AC18 (R14): a test checks that the beep files and the monitor and card `.glb` files exist, each beep file has a record of its source, author and licence beside it (or is marked as generated by the project), and that `grep` finds no real BIOS vendor name in the POST text data; `tools/export_gltf.py` produces the monitor and card models from `assets/models/models.blend`.
- AC19 (R15): `grep` of the Core and Game sources finds no deadline, reputation, damage, ordering or diagnostic-tool code; the ticket and stock panels offer only the one job and the one part; an xUnit test checks the Core fault set holds exactly one fault (the dead VGA card) and the machine model has only the parts this change names (case, ISA slot, VGA card, power switch, monitor).
- AC20 (R16): an in-engine test powers on with the dead card and checks the caption strip shows the data's caption for the video code; it toggles captions off in the pause menu and powers on again: no caption shows; the cover's click (a locked cover dragged) shows its caption "Click" from the data; a data fixture with the caption "♪ weird music ♪" shows exactly that text; captions are on in a fresh game; a test walks every sound id in the sound data and every sound the game code can ask for, and fails if any of them has no caption, so a sound added later without one fails.
- AC21 (R17): an in-engine test plays the beep codes and the click under headless Godot (no audio device), in turn with the Master bus muted, with the Master bus volume at zero, and with the player's own volume at zero: each writes its log line and its log record with the sound's id and caption; no record appears when no sound was asked for; an xUnit test checks the log record and the caption rule in Core.
- AC22 (R17): `make audio` (a CI job) plays a fixed test sequence of tones and the click through the game's sound player into a virtual sound card (a PulseAudio null sink, with the real audio driver), records it, and finds the tones with their lengths, matching the log lines; a run that plays nothing fails. It tests the audio path only; no gameplay criterion depends on it.
- Untestable (R13): "A first-time player finishes it in under 5 minutes" because only a person new to the game can show it. It is a playtest by Kieron, listed for the product owner.
- Untestable (R14): "the customer's name, the beep patterns, the BIOS screen text, the card's look and the monitor are our own, and no vendor branding appears on the models or textures" because originality can't be tested by a machine. The product owner checks it in review; AC18's grep stays as the mechanical part.

## Policy concerns

`sdlc-security-policy` (checked): the change takes no user data, credentials or network access, and adds no external dependencies. Sourced beep sounds, if any, are external assets and need a recorded source and licence (covered by R14 and AC18). None otherwise.

No policy conflicts found.

## Out of scope

- Deadlines, reputation, damage, ordering parts, other faults, diagnostic tools, other machine parts and the full inside of the machine (M3 onwards).
- A walk-in or counter scene; more than one customer, machine or ticket.
- Saving and loading the shop state.

## Product owner decisions

Decided by Kieron on 14 Dec 2026, in the review of PR #26:

- **Money:** a card must be affordable. The start money is £50, the pay £120 and the card £45, so the money goes 50 → 5 → 125. Taking a card you can't afford is refused with a reason (R7, R11 e, AC15a).
- **The 386 AT dressing** is tested through a named dressing node or material from the data (AC3).
- **Original content:** the names, beep patterns, BIOS text and the look of the models are checked by the product owner in review (Untestable, R14); AC18's grep is the mechanical part.
- **Nothing extra:** a Core test holds the fault set to the one fault and the machine model to the named parts (AC19).
- **The beep codes:** 1 long, 2 short for a dead video card; 1 short for a good boot. The tones are generated, not sourced.
- **The power switch:** a big red rocker on the case, clicked with the select tool.
- **The bin:** a bin panel; the dead card disappears when dropped on it.
- **The monitor:** a 3D model on the bench, with the POST screen rendered onto it.
- **Saving and loading** the shop state is out of scope.

Decided by Kieron on 14 Dec 2026, while planning (plan PR #29):

- **Captions for every sound** (R16): free text from the data, behind a pause-menu option that is on by default.
- **A sound log** (R17): it is written whenever a sound would play, so tests can trust it in soundless environments such as CI.
- **A real-audio test** (AC22): `make audio` checks the audio path through a virtual sound card. It is for explicit audio tests only, never for gameplay sounds like the POST beeps, which are tested through the log. Hearing the beeps through real speakers stays part of the playtest.
