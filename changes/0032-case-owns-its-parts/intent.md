# Intent: The case owns what is inside it

Originator: Kieron Wray
Product owner: Kieron Wray
Milestone: M3
Adjustment: 0027-case-owns-its-parts

## Problem

The game's model of the machine does not say who owns what, so rules sit in the wrong places and one is missing.

- **The case, its cover and its screws have no owner in the core.** The scene counts the cover screws and hands `locked` to the cover, so "a screw in locks the cover" has no core test.
- **"The cover must be off" is a rule without its fact.** `Machine` holds the rule, and every caller passes `coverOff` in.
- **The bracket screw is recorded twice,** as a screw in the scene and as the slot's `Fitted` state.
- **The slot's guards can be passed by:** `Machine.Slot` is public and `CardCarry` seats a card through it.
- **The machine starts with no mains.** The power cable lies coiled on the bench and the machine still powers on.

## Proposed outcome

Kieron's model (20 Dec 2026): a machine is the case plus what is outside it (monitor, mains, peripherals). The case houses and owns everything else. Names need not change; the ownership does.

| Owner | Owns | Answers for |
|---|---|---|
| Case | the cover; its screws (thumbscrews, crosshead) and screw holes; the on-switch; mounts, bays, rear expansion openings, the card support arm, the front panel and its motherboard cable, USB ports | whether it is closed, what can be reached, and what is left unscrewed: it lets you screw things in (cards, power supply, CPU), "so you better do it" (Kieron) |
| Power supply, in the case | the mains inlet, and on some a hard switch | supplying power to the motherboard and everything else |
| Motherboard, in the case | its sockets and ISA connectors | what is on which bus, and POST once it has power |
| Card, in a connector | its behaviour and faults | needs power and the right bus; does not know whether it is screwed in |

Delivered in three steps, each playable:

1. **The case owns the cover, its screws and the card's bracket screw.** The cover lock, "cover off to reach inside" and "that's not screwed in" are core rules the case answers for. The game plays as before.
2. **The power supply supplies the power, switched from the case.** Whether the mains cable starts plugged in depends on how hard the game is: on easy it is plugged in for the player (or the power supply simply has power), on harder levels the player has to remember to plug it into the back of the machine. The first job counts as easy: it starts plugged in, and a cable pulled out goes back by itself: "as soon as the case has all the screws in - it gets power" (Kieron), not at the first screw. All the screws means every screw the case has, the card's bracket screw included. With no mains nothing works: the on-switch does nothing, and there are no fans, lights, POST or picture.
3. **A motherboard owns the ISA connector and POST,** and the drives belong to the case. The game plays as after step 2.

## Affected users and systems

- **The player:** on harder levels, must plug the mains cable in before the machine will start (step 2).
- **Core:** `Machine`, `IsaSlot`, the cover, screw, power and card-carrying logic, and the hand-back facts.
- **Game:** the bench's wiring, the cover, screw, power-switch and cable views.
- **Documents:** README, and `docs/pc-architecture.md`, which gives the POST order to the machine.

## Constraints

- **The game has no difficulty levels yet,** and this change does not add a way to choose one. It only makes "starts plugged in" something set in data, which a level can set later.
- **No renames** for their own sake: the concept matters, not the names.
- Only what a step needs is built. Fans, bays, the front panel, USB ports, thumbscrews, the support arm and soft-on join when a feature needs them.
- A card boots unscrewed, as now: it cares only about power and the right bus. Requiring the screw, and reporting it, is the case's job.
- Only the screws the game has today (cover and card bracket) are built. Screws for the power supply and CPU come with the feature that adds them.
- The first job can still be played from ticket to payment after every step.

## Open questions

- **Order against 0031-project-layout,** which moves most files: before this change or after it?
- **0028-part-test-bench is paused** and reads the same parts. Does it wait for this change?
- Can the mains cable be unplugged again, and must the player unplug it before working inside, or is switching off still enough (assumed: it can be unplugged, and switching off is enough)?
- Does the hand back care whether the cable is left plugged in (assumed: no)?
