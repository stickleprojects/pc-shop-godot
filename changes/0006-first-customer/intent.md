# Intent: The first customer: a thin shop loop from job to payment

Originator: Kieron Wray
Product owner: Kieron Wray
Milestone: M2
Adjustment: 0005-agree-m2-scope

## Problem

After M1 the player can turn the case, take the cover off and put it back, but there is no game yet: nothing to fix, no customer and no money. The roadmap puts a thin version of the whole shop loop straight after M1 (M2, *The first customer*). That way the game can be played early, and every later milestone deepens a loop that already works rather than building layers no one can play. M2 is still `draft`, with no exit criteria, so this change also agrees its scope.

## Proposed outcome

One customer, one machine, one fault, played end to end with no developer keys:

1. **The job.** A job ticket is pinned on screen as a 2D panel. It shows the customer's name, the machine (a 1989 386 AT), the complaint ("won't show a picture") and what the job pays. Accepting it puts the machine on the bench. There is no walk-in or counter scene yet.
2. **The machine.** It is the existing bench case, dressed as a 386 AT, with an ISA VGA card in a slot. Only the parts this fault needs are modelled; the full inside of the machine is M3.
3. **Power on, and it fails.** A monitor sits on the bench beside the case. The player switches the machine on: the monitor stays blank, and the machine sounds a video beep code (for example 1 long, 2 short). The code is also shown as a caption, so the game can be played muted. Powering on with the cover off is allowed, as a technician would.
4. **The fault is a state, not a script.** The Core machine model holds a dead VGA card. The machine fails with a dead card fitted and boots with a working one, every time, whatever the order of play.
5. **The swap.** With the power off and the cover off, the player:
   1. undoes the card's bracket screw with the screwdriver, as for the cover;
   2. drags the card up out of its slot;
   3. takes a working VGA card from a small stock panel, which shows its price and deducts it from the money;
   4. drags it into the slot and screws its bracket in.

   The dead card goes in a bin.
6. **Power on again.** The monitor shows a BIOS POST screen (memory count, then `C:\>`) and the machine gives a single short beep.
7. **Hand back.** The player hands the machine back from the ticket. The job's pay is added, and the money shown goes up by the pay less the card's cost. The ticket closes.
8. **Guards:**
   - a machine that doesn't boot can't be handed back;
   - a card can't be pulled or fitted with the power on;
   - the cover must be off to reach the card.

   Each refusal says why on screen.

**Exit criteria for M2** (proposed for the roadmap):
- The whole loop above can be played from accepting the ticket to being paid, with no developer keys.
- The fault lives in the Core machine model: a dead card fails POST with its beep code, a working card boots, every time.
- The guards above hold, each with a visible reason.
- A first-time player finishes the loop in under 5 minutes. This is a playtest, a human check.

## Affected users and systems

- **Players:** the first playable game loop.
- **Core (`src/Core`):** a machine model (power, slots, cards, a POST result with its beep code), the job (ticket, accept, hand back), and money and stock. All are tested in xUnit, and may use Godot's value types (ADR 0001, Amendment 1).
- **Godot layer (`src/Game`):** the ticket and stock panels, the money readout, the power switch, the card drag, the monitor display, beeps and captions.
- **Assets:** a monitor model and an ISA VGA card model with its bracket and screw, made in Blender in `assets/models/models.blend`. Beep sounds are generated or sourced under a licence that allows them, recorded beside them.
- **Tests:** xUnit for the rules; in-engine suites for the loop through the UI; frame checks for the monitor's POST screen.

## Constraints

- **Original content only.** The BIOS screen, beep codes, customer names and the card's look are our own, and no real BIOS vendor's text or branding is used.
- **Deliberately thin:** no deadlines, reputation, damage, ordering parts, other faults, diagnostic tools or other parts (M3 onwards).
- **Coding standards (0005)** are being built at the same time. This change follows its rules (no magic numbers, logic in Core, `Wait.Until`, lookups through the test helper) as they land on main. Its code is built after 0005's first milestones merge, to keep conflicts small.
- **The retro look and controls from M1 stay:** the scene at 640×480, hover labels, and the screwdriver mechanic.

## Open questions

- **The numbers:** the money the player starts with, the job's pay and the VGA card's price (for example £0, £120 and £45). The spec can propose them.
- **The beep code:** the exact pattern for a dead video card in our own fictional BIOS, and how beeps sound (generated tones, or a sourced sound).
- **The power switch:** a big red switch on the case's side or front (an AT-era rocker), clicked with the select tool.
- **The bin:** whether the dead card simply disappears into a bin panel, or stays on the bench as an object until binned.
- **The monitor:** whether it is a 3D model on the bench with the POST screen rendered onto it, or a 2D inset. A 3D model is assumed.
