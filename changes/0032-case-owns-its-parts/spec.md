# Spec: The case owns what is inside it

Intent: ./intent.md

## Summary

The core gains an owner for the cover, its screws and the card's bracket screw (the case), a supplier of power (the power supply, switched from the case) and a motherboard that owns the ISA connectors and POST. Rules the scene or callers now carry (the cover lock, "cover off to reach inside", "that's not screwed in", the mains) become core rules answered by these owners, and the guards on a slot can no longer be bypassed. The change is delivered in three playable steps (case, power, motherboard); the first job plays from ticket to payment after each. Names are kept; only ownership moves. No difficulty levels are added: whether the mains cable starts plugged in is a value in data.

## Requirements

Step 1: the case owns the cover, its screws and the card's bracket screw.

- R1. The core has a case that owns the cover and its screws (cover screws and the card bracket screw), and answers whether the cover is locked: it is locked while at least one cover screw is in, and unlocked when none is.
- R2. The case answers whether the inside can be reached: the inside can be reached only when the cover is off, and `Machine` no longer takes `coverOff` from its callers.
- R3. The card's bracket screw is recorded once, in the case; the slot's `Fitted` state and the scene's screw no longer each hold their own copy, and the case reports a card that is not screwed in as "that's not screwed in".
- R4. The slot's guards cannot be passed by: `Machine.Slot` is not public, and `CardCarry` seats a card only through the guarded operation.
- R5. A card boots without its bracket screw: it depends only on power and the right bus.
- R6. After step 1 the scene no longer counts the cover screws or hands `locked` to the cover; it shows what the case answers. The first job still plays from ticket to payment.

Step 2: the power supply supplies power, switched from the case.

- R7. The power supply, in the case, owns the mains inlet and supplies power to the motherboard and everything else; the machine starts with mains only when the mains cable is plugged in.
- R8. Whether the mains cable starts plugged in is set in data, per job in the job file, not in code. The first job sets it to plugged in; a job that sets it to not plugged in starts with the cable coiled and unplugged.
- R9. When the mains cable is not plugged in, the on-switch does nothing, and there are no fans, lights, POST or picture.
- R10. In a job whose mains starts plugged in, a mains cable that has been pulled out is plugged back in by itself once the case has every one of its screws in, the card's bracket screw included, and not at the first screw.
- R11. In a job whose mains starts unplugged, the player plugs the cable into the back of the machine, and the machine then powers on as before.
- R12. The mains cable can be unplugged again, and switching off is enough before working inside.
- R13. The hand back does not depend on whether the mains cable is left plugged in.

Step 3: the motherboard owns the ISA connector and POST.

- R14. A motherboard, in the case, owns its sockets and ISA connectors, knows what is on which bus, and runs POST once it has power; `Machine` no longer owns the ISA connector or the POST order.
- R15. The drives belong to the case rather than to `Machine`.
- R16. After step 3 the game plays as after step 2, and `docs/pc-architecture.md` gives the POST order to the motherboard.

Across the change.

- R17. The README and `docs/pc-architecture.md` describe the ownership table, the three steps, the mains-in-data setting and the new rules, and no renames are made for their own sake.
- R18. Only what each step needs is built: no fans, bays, front panel, USB ports, thumbscrews, support arm, soft-on, or power supply and CPU screws.
- R19. The new owners follow ADR 0004 (the parts model follows the hardware: an interface per connection, a base class only for shared code; PR #189) and sit where 0031's target structure says (PR #188: interfaces and base classes in src/Domain, implementations in src/Core). Each step moves the old code it touches (`Machine`, the slot, the screws) into the new structure, and no more. The build starts once 0031's first build PR (the new projects and namespaces) has merged.

## Acceptance criteria

- AC1 (R1): A core xUnit test shows the case's cover is locked with one cover screw in, stays locked with several in, and unlocks only when the last is removed; with none in it is unlocked.
- AC2 (R1): A core xUnit test shows the case's screws are the cover screws and the card bracket screw, and that the bracket screw does not lock the cover.
- AC3 (R2): A core xUnit test shows the case reports the inside reachable only with the cover off, and refuses a reach inside with the cover on; `Machine`'s API has no `coverOff` parameter (the test compiles without passing one).
- AC4 (R3): A core xUnit test shows seating a card then driving the bracket screw in the case makes the case report the card screwed, and with it out the case reports "that's not screwed in"; the slot has no separate screwed state.
- AC5 (R3): An in-engine test shows the bracket screw's view and the case agree after screwing it in and out with the mouse, with no second record of the screw in the scene.
- AC6 (R4): A core xUnit test (or analyzer rule) fails if `Machine.Slot` is public, and a test shows `CardCarry` seats a card only through the guarded operation, with the guards refusing a card when the cover is on.
- AC7 (R5): A core xUnit test shows a card seated and unscrewed, with power and the right bus, boots.
- AC8 (R6): An in-engine test shows the cover's locked state follows the case's answer through the screw views, with the scene holding no screw count of its own, and `make test-job` plays the first job from ticket to payment after step 1.
- AC9 (R7): A core xUnit test shows the power supply supplies power to the motherboard only when the mains cable is plugged in, and the machine is without mains otherwise.
- AC10 (R8): A core xUnit test and a schema check show the starts-plugged-in value is read from the job data, that `data/first_job.json` sets it to plugged in, and that a job file setting it to unplugged starts the machine without mains.
- AC11 (R9): A core xUnit test shows that with no mains the on-switch changes nothing and the machine reports no fans, no lights, no POST and no picture.
- AC12 (R9): An in-engine test shows that with the cable unplugged, pressing the on-switch with the mouse gives no fans, lights or picture.
- AC13 (R10): A core xUnit test shows that in a starts-plugged-in job a pulled-out cable is plugged back in when the last of the case's screws, the bracket screw included, goes in, and is still out after all but one screw are in.
- AC14 (R8, R11): An in-engine test shows that in a starts-unplugged job the mains cable starts in its coiled, unplugged state, the player plugs it in with the mouse, and the machine then powers on and reaches POST.
- AC15 (R12): A core xUnit test shows the cable can be unplugged after being plugged in, and that switching off with the cable in leaves the machine safe to work inside.
- AC16 (R13): A core xUnit test shows the hand back gives the same result with the mains cable plugged in or unplugged.
- AC17 (R14): A core xUnit test shows the motherboard answers what is on which ISA connector and what is in each of its sockets (CPU and memory), runs POST when it has power and does not when it has none, and `Machine` exposes neither the connector nor the POST order.
- AC18 (R15): A core xUnit test shows the case holds the drives and `Machine` does not.
- AC19 (R16): `make test-job` plays the first job from ticket to payment after step 3, and `make check-docs` exits 0 with `docs/pc-architecture.md` giving POST to the motherboard.
- AC20 (R17): `make check-docs` exits 0 and the README and `docs/pc-architecture.md` contain the ownership table, the three steps, the mains-in-data setting and each new core rule: the cover lock, the inside reachable only with the cover off, "that's not screwed in", and no power without mains.
- AC21 (R17): A search of the diff shows no type, member or file renamed except where an owner moves.
- AC22 (R18): A search of the code shows no fan, bay, front panel, USB, thumbscrew, support arm, soft-on, power supply screw or CPU screw added.
- AC23 (R1, R2, R3, R4, R7, R14): `make check` exits 0 after the final step, with `make coverage` at 90% lines and 80% branches for the core.
- AC24 (R19): Review of the diff shows each new owner's interface or base class in src/Domain and its implementation in src/Core, following ADR 0004, and old code moved only where a step touches it.
- Untestable (R19): "The build starts once 0031's first build PR (the new projects and namespaces) has merged" because it is the order the work is started in, not behaviour of the code; the PO checks it before the first 0032 build session starts.

## Product owner decisions

- Out of scope accepted as written. Kieron, /sdlc-pr walkthrough in the PO terminal, 20 Dec 2026 (picked from options).
- R14 sockets: AC17 extended to the CPU and memory sockets (review thread on R14). Kieron, /sdlc-pr walkthrough in the PO terminal, 20 Dec 2026 (picked from options).
- R17 new rules: AC20 names the four rules (review thread on R17). Kieron, /sdlc-pr walkthrough in the PO terminal, 20 Dec 2026 (picked from options).
- R8 coiled cable: AC14 checks that the cable starts coiled and unplugged (review thread on R8). Kieron, /sdlc-pr walkthrough in the PO terminal, 20 Dec 2026 (picked from options).
- Order: the build starts after 0031's first build PR merges, not after all of 0031; R19 added (new code goes in the new structure, and each change moves what it touches; Kieron's rule, 20 Dec). Kieron, /sdlc-pr walkthrough in the PO terminal, 20 Dec 2026 (picked from options).
- 0028 does not wait; it goes first and follows ADR 0004 and 0031's structure. Kieron, /sdlc-pr walkthrough in the PO terminal, 20 Dec 2026 (picked from options).
- R12 confirmed: the cable can be unplugged again, and switching off is enough before working inside. Kieron, /sdlc-pr walkthrough in the PO terminal, 20 Dec 2026 (picked from options).
- R13 confirmed: the hand back ignores whether the cable is plugged in. Kieron, /sdlc-pr walkthrough in the PO terminal, 20 Dec 2026 (picked from options).
- R8: the setting is a per-job value in the job file. Kieron, /sdlc-pr walkthrough in the PO terminal, 20 Dec 2026 (picked from options).
- AC21 and AC22: checked by review of the diff, with no analyzer rule (a ban would get in the way of the later changes that add those parts). Kieron, /sdlc-pr walkthrough in the PO terminal, 20 Dec 2026 (picked from options).

## Policy concerns

None. The change handles no user data, credentials or network access, adds no dependency, and touches no workflow file. Checked `sdlc-security-policy`.

## Out of scope

- A way to choose a difficulty level; only the data value for the mains cable is added.
- Fans, bays, the front panel and its cable, USB ports, thumbscrews, the card support arm and soft-on.
- Screws for the power supply and the CPU, which come with the feature that adds them.
- Renames for their own sake.

## Open questions

None; all answered under Product owner decisions.
