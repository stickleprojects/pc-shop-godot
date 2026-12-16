# Spec: A power supply and a hard disk you can see inside the case

Intent: ./intent.md

## Summary

The open case shows a power supply with its fan and a hard disk, both named on hover and look-only; the front shows blank covers on its drive bays. In Core the machine gains a power supply and a drive list (one working hard disk for the first job) and runs its power-on checks as ordered stages: power, CPU, memory, video, drives. The dead card's fault moves into the card, so the machine, the checks and the job see only the card's answer. A card that is fitted but not screwed in now boots; only "Card secure" catches it, and then the customer says that something was forgotten, not that it is still broken. Doing up or undoing the bracket screw keeps the last test result; pulling or fitting a card clears it. The hard disk LED flickers while start-up reaches the disk. A repaired machine's start-up text and beep are unchanged.

## Requirements

- R1. With the cover off, a power supply is visible inside the case, with its fan on the side face that looks at the case's right wall, recognisable at 640×480 (the fan from a view turned to the right), and its name shows when hovered; the power supply's back face sits against the case's back panel and carries a plain C14 mains inlet (three male pins), seen from behind through a hole of the same outline in the panel; a mains cable (a C13 plug at one end, a UK three-pin plug at the other) lies loose on the bench, wound into a coil, with its two plugs sticking out of it, not plugged in and not turning with the case, look-only and named on hover; the hard disk is held in a 5.25-inch cage with side rails and screws, as wide as the bay covers on the front, so it reads as a frame for a smaller drive; the cover's right wall has a round opening in front of the fan, so the fan is also seen through it with the cover on; it is our own generic design with no brand.
- R2. With the cover off, a hard disk is visible inside the case, recognisable at 640×480, and its name shows when hovered; it is the "Fixed disk 0 ... 40 MB" of the start-up text; it is our own generic design with no brand.
- R3. The power supply, the hard disk and the loose power cable can only be looked at: none can be removed, picked up or opened.
- R4. The case front has blank covers on its drive bays, because the hard disk is inside and no floppy drive is fitted.
- R5. The card, its slot and its bracket screw stay easy to see and reach with the power supply and the hard disk in the case.
- R6. A repaired machine starts up as it does today: the start-up text lists the fixed disk, ends at `C:\>`, and gives one short beep, with no new message.
- R7. The hard disk LED flickers while the start-up reaches the disk, then goes dark; it stays dark when the checks stop before the disk (as with the dead card) and when the power is off.
- R8. A graphics card that is fitted but not screwed in boots: the power-on checks pass.
- R9. A card that is not screwed in counts as left undone: when it is the only unmet criterion, hand back gets the "forgotten or broken" reply, not the "still doesn't work" reply.
- R10. Doing up or undoing the bracket screw keeps the last test's result; pulling or fitting a card clears it, so the machine has to be tested again.
- R11. The power-on checks run in a fixed order: power, CPU, memory, video, drives. A fatal fault stops them at its stage, and later stages do not run. A dead or missing graphics card stops them at video, with the same blank screen and beeps as today. The drives stage finds the hard disk.
- R12. The machine's model has a power supply and a list of drives, and the first job's list holds one working hard disk, set in `data/first_job.json` and described in `docs/shop-data.md`.
- R13. The dead card's fault belongs to the card: the data names the fault and the card decides its effect. The machine, the checks and the job see only how the card answers, so a new card fault needs no change to them.
- R14. The fan sounds as it does today: the same volumes with the cover on and off.
- R15. Causes stay hidden: the player sees symptoms, never the name of a fault.
- R16. The decisions (the checks' order, the drives, the card's fault, what clears a test result, which replies "Card secure" gets) are in `src/Core`; the Godot layer shows the parts, their names and the LED, and passes on input.
- R17. The first job can still be finished by a first-time player in under 5 minutes, and the README and `docs/model-data.md` describe the new parts and models.

## Acceptance criteria

- AC1 (R1): An in-engine test loads the case with the cover off and finds the power supply's inlet (its mesh, seen through the back panel's hole) and a loose `power_cable` node on the bench that is not a child of the case and stays put when the case turns, and a power supply node with a fan node among the visible parts, and with the cover on finds the fan through the cover's wall opening (a turned view); the case's `.glb` contains them, and `docs/model-data.md` lists them.
- AC2 (R1): An in-engine test hovers the power supply through the view and the hover label shows its name.
- AC3 (R1): An in-engine frame check at 640×480 with the cover off shows the power supply recognisably and clear of the card, its slot and its screw, and so does the loose mains cable (enough area and a colour that differs from what is round it, lying outside the case's turning circle and clear of the monitor and parts box); from a view turned right round to the case's back (180 degrees) the power supply's C14 inlet shows through the hole in the back panel (its fan is checked from the right, with the cover off and through the cover's opening); the model has no brand text or texture.
- AC4 (R2): An in-engine test loads the case with the cover off and finds a hard disk node among the visible parts, listed in `docs/model-data.md`.
- AC5 (R2): An in-engine test hovers the hard disk and the hover label shows its name; a Core test shows the start-up text line for the disk is built from the drive list's hard disk ("Fixed disk 0 ... 40 MB").
- AC6 (R2): An in-engine frame check at 640×480 with the cover off shows the hard disk recognisably; the hard disk model and its texture carry no brand text or logo.
- AC7 (R3): An in-engine test tries to pick up, remove and open the power supply, the hard disk and the loose power cable through input; none moves, leaves its place or opens.
- AC8 (R4): An in-engine test finds blank covers on the front's drive bays, and an in-engine frame check at 640×480 shows the front with blank covers and no empty bay.
- AC9 (R5): An in-engine test with the cover off finds the card, its slot and its screw each reachable by the player's pointer with the power supply and hard disk in the case, and the frame check of AC3 shows them unobstructed.
- AC10 (R6): A Core test runs the start-up of the repaired first job's machine and gets the same text as before the change, listing the fixed disk, ending at `C:\>`, and the same single short beep.
- AC11 (R6): An in-engine test repairs the machine through the UI and finds the start-up screen text ends at `C:\>` and shows no other new line.
- AC12 (R7): An in-engine test shows the hard disk LED flickering while the start-up reaches the disk, then dark once it has finished.
- AC13 (R7): An in-engine test with the dead card shows the hard disk LED dark through the start-up, and a test with the power off shows it dark.
- AC14 (R8): A Core test runs the checks on a working card that is fitted but not screwed in; they pass and the machine boots.
- AC15 (R9): A Core test hands back the first job's machine with a working, fitted, unscrewed card, cover on and five screws in; nothing is paid, the ticket stays open, the card-secure criterion is crossed, and the result is "forgotten or broken".
- AC16 (R9): An in-engine test presses Hand back through the UI on that machine; the message line shows one of the data's "forgotten or broken" replies, not one of the "still doesn't work" replies.
- AC17 (R10): A Core test tests the machine, then does up and undoes the bracket screw; the last test's result is unchanged each time.
- AC18 (R10): A Core test tests the machine, then pulls the card and then fits one; each clears the result so the machine counts as untested until it is tested again.
- AC19 (R10): An in-engine test tests the card, screws it in through the UI and presses Hand back; the customer does not say the machine is still broken.
- AC20 (R11): A Core test records the stages run and finds the order power, CPU, memory, video, drives on a healthy machine.
- AC21 (R11): A Core test with the dead card shows the checks stop at video, the drives stage does not run, and the screen and beeps equal today's; a test with no card gives the same.
- AC22 (R11): A Core test shows the drives stage finds the first job's hard disk and starts from it.
- AC23 (R11): A Core test gives a fatal fault at an earlier stage (a stub part, as no such fault exists yet) and finds the later stages not run.
- AC24 (R12): A Core test loads `data/first_job.json` and finds a power supply and a drive list holding exactly one working hard disk; a data-format test shows a malformed drive list fails to load with an error naming the key; a check reads `docs/shop-data.md` and finds the power supply and drive list keys described.
- AC25 (R13): A Core test loads the dead card from data naming its fault and shows the card's answer to the video stage is the dead result, with no reference to that fault in the machine, checks or job code.
- AC26 (R13): A Core test adds a second, new card fault as a class belonging to the card, with no change to the machine, the checks or the job, and the checks show its effect.
- AC27 (R14): An in-engine test reads the fan's volume with the cover on and off, and finds the same values as before the change.
- AC28 (R15): A test of the start-up screen, the ticket, the hover labels and the customer's replies with the dead card finds no fault name or cause in the text shown.
- AC29 (R16): `make lint` exits 0 (the coding-standards analyzer finds no magic numbers or Godot types in `src/Core`), and Core tests cover the decisions of R8 to R13 without the Godot layer.
- AC30 (R17): `make check` exits 0, and the existing first-job end-to-end test finishes the job through the UI, with the existing time budget unchanged.
- AC31 (R17): A check reads the README and `docs/model-data.md` and finds the first job's account and the models list the power supply, its fan, the hard disk and the blank covers.
- AC32 (R1): An in-engine test finds the hard disk's node (its mesh holds the cage) and checks its bounds against the upper bay cover's: the same width and the same x centre, within 2 mm (the hard disk is held in a 5.25-inch cage, as wide as the bay covers).
- AC33 (R1): An in-engine test hovers the loose `power_cable` with the hand and finds it named "Power cable", and clicks and drags up on it with the hand and with the screwdriver, and finds its position, parent and visibility unchanged and nothing carried.

## Policy concerns

None. `sdlc-security-policy` was checked: the change handles no user data, credentials, network access, authentication or external dependencies. Any model or texture is made by us, so no sourced asset or licence is involved.

## Out of scope

Taken from the intent: a machine without a drive and its "No system disk" message; floppy drives; the drive controller and all cables except the one loose mains cable lying on the bench, not plugged in (Kieron, 16 Dec 2026); removing the power supply or the hard disk; a sound for the disk; power per rail, overloads and shorts; CPU and memory as parts (their checks always pass for now); any new fault, including a dead fan or disk (AC23 and AC26 use test stubs only, not game data); starting an operating system.
