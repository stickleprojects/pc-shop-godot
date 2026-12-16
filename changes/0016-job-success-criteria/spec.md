# Spec: Each job lists what counts as done, and hand back checks the list

Intent: ./intent.md

## Summary

Each job carries its own list of success criteria, set in the game's data and picked from a fixed set of criteria the game knows how to check. The first job lists five: the machine shows a picture, boots without a fault, has its card secure, has its cover on, and has all five cover screws in. The ticket shows the list in plain words. Hand back checks every criterion afresh on each press: when all are met the job pays and the ticket closes; otherwise nothing is paid, the ticket stays open and the customer says either that the machine still doesn't work or that something was forgotten or broken. The ticket then ticks or crosses every criterion; before the first press each has an empty box, and the marks are never live. Every criterion in this change is required, and there are no points.

Amended during the build, after Kieron played it on 16 Dec 2026: crosses as well as ticks (R7), the customer's replies in place of the first unmet criterion's name (R6), and the "Card secure" criterion (R2).

## Requirements

- R1. Each job has its own list of success criteria, set in the game's data; a job picks its criteria from the set the game knows how to check, and a new kind of job needs only its own list, without any change to how hand back works.
- R2. The first job's criteria are: the machine shows a picture; it boots without a fault; the card is secure; the cover is back on; all five cover screws are in. The card is secure when a card, working or not, is in the slot with its bracket screw done up (Kieron, 16 Dec 2026, after playing it).
- R3. Each criterion is checked on its own: showing a picture and booting without a fault are separate criteria, so a fault may fail one and pass the other.
- R4. A machine counts as booted as it does today: its checks have passed since the card or its screw was last changed. Taking the cover off or putting it back does not undo that, and the machine may be handed back switched on or off. "Boots without a fault" means the power-on checks pass. "Shows a picture" is judged the same way: the monitor had a picture when the checks last ran, with the card and its screw unchanged since, so switching the machine off does not undo it.
- R5. The ticket lists the job's criteria in plain words, taken from the data, and the list stays readable at 640×480, clear of the toolbar and the monitor's screen.
- R6. Pressing Hand back checks every criterion of the job. When all are met, the job pays and the ticket closes. Otherwise nothing is paid, the ticket stays open, and the message line shows a reply from the customer, picked at random from the data's replies for the kind of problem, and never the same one twice running while there is another. There are two kinds: the machine still doesn't work (the picture, the boot or the card), and something was forgotten or broken (the cover or its screws). When both apply, the reply says that it still doesn't work (Kieron, 16 Dec 2026, after playing it).
- R7. After a press of Hand back the ticket marks every criterion: a tick when it was met at that press, a cross when it was not, so one press with nothing right shows that every check works (Kieron, 16 Dec 2026, after playing it). Before any press each has an empty box. The marks are never live: changes to the machine do not change them until the next press.
- R8. Every press of Hand back checks the whole list again, remembering nothing from an earlier press: a criterion met on one press and not met on the next goes from a tick to a cross, and the machine is refused for it; one that was not met and now is goes from a cross to a tick.
- R9. Each criterion is an entry of its own in the job's data, so the format leaves room to grow from "every criterion is required" to optional criteria that earn or cost points, without reshaping jobs already written. In this change every criterion is required and there are no points.
- R10. The decisions (the criteria, how each is checked against the machine and its case, and hand back) are in `src/Core`; the Godot layer shows the ticket's list and ticks and tells Core about the cover and its screws.
- R11. The first job can still be finished by a first-time player in under 5 minutes, and `docs/shop-data.md` and the README describe the job's criteria and the new hand back.

## Acceptance criteria

- AC1 (R1): A Core xUnit test loads two jobs whose data lists different criteria and hands back a machine for each; each job is judged only against its own list, with no change to the hand back code between them.
- AC2 (R1): Core tests load job data whose criteria list names a criterion the game does not know, is missing, is empty, or names a criterion twice; each fails to load, with an error naming the key or the criterion.
- AC3 (R2): A Core test loads `data/first_job.json` and finds exactly five criteria, in the order picture, boots without a fault, card secure, cover on, all five screws in.
- AC4 (R2): A Core test hands back the first job's machine with the card fixed, booted, cover on and five screws in; the job pays and the ticket closes.
- AC5 (R3): A Core test judges a machine whose checks gave a picture but did not pass: the picture criterion is met and the boot criterion is not. No fault in the game does this yet, so the test gives the criteria that result directly.
- AC6 (R3): A Core test with the dead card, which fails both, reports both the picture and the boot criteria as unmet.
- AC7 (R4): Core tests show that the picture and boot criteria are both met after the checks pass, still met after the cover is taken off and put back, and met whether the machine is switched on or off; changing the card or its screw makes both unmet until the checks pass again.
- AC8 (R4): A Core test shows a boot that ends in "no system disk" still meets "boots without a fault" (power-on checks pass).
- AC9 (R5): An in-engine test opens the first job's ticket and finds a line for each criterion, with the words from the data.
- AC10 (R5): An in-engine frame check at 640×480 shows the ticket with its list not overlapping the toolbar or the monitor's screen, and no line clipped.
- AC11 (R6): A Core test hands back a working machine with the cover off; nothing is paid, the ticket stays open, the result is "forgotten or broken" and the cover criterion is crossed.
- AC12 (R6): A Core test hands back a machine failing criteria of both kinds; the result is "still doesn't work", whatever the order of the list, and the money is unchanged.
- AC13 (R6): An in-engine test presses Hand back through the UI on a machine with the cover off, then with the cover on and five screws in; the first leaves the ticket open and shows one of the data's "forgotten or broken" replies, the second pays and closes the ticket.
- AC14 (R7): An in-engine test shows an empty box beside every criterion on a new ticket, and after the player fixes the machine, boots it, and puts the cover on, the boxes are still empty until Hand back is pressed.
- AC15 (R7): An in-engine test presses Hand back on a machine that meets some criteria; exactly those are ticked and all the others are crossed, and the marks do not change when the machine changes afterwards.
- AC16 (R8): A Core test presses Hand back on a machine with the card fixed and secure, the cover on and all five screws in, but not yet booted (refused, with the picture and boot criteria crossed and the rest ticked); it then boots the machine, takes one cover screw out and presses again. The picture and boot criteria go to ticks, the screw criterion goes to a cross, and the reply is a "forgotten or broken" one.
- AC17 (R8): A Core test calls hand back twice with a changed machine between; the second result depends only on the machine at the second call.
- AC18 (R9): A Core test shows that each criterion in the data is an entry with named fields, not a bare word, and that an entry with no field for points or for being optional is judged as required. An unknown field is still an error, as everywhere in the shop's data, so a later change adds its fields to the format without touching jobs already written.
- AC19 (R9): A Core test shows no points are awarded or taken away by any criterion in this change's data.
- AC20 (R10): Core xUnit tests judge each of the five criteria, and hand back as a whole, from plain Core values (the machine, the cover and the number of screws in) with no Godot scene; `make coverage` exits 0 with the Core suites at 90% lines and 80% branches, and `make lint` exits 0.
- AC21 (R10): An in-engine test shows that taking the cover off, putting it back, and removing a screw in the 3D scene change what Core reports for the cover and screw criteria.
- AC22 (R11): The existing in-engine and frame tests that hand the machine back with its cover off are updated to close it first, and `make test` and `make frames` exit 0.
- AC23 (R11): `docs/shop-data.md` describes the criteria list, each criterion's words and the customer's replies. The README's account of the first job names the five criteria, and its account of Hand back says that every press checks every criterion, that the job pays only when all are met, that every line gets a tick or a cross, that the customer's reply says what kind of thing is wrong, and that the marks change only at a press. Both are checked by reading them against the game; `make validate` exits 0.
- AC24 (R11): An in-engine playthrough of the first job (open, fix, boot, close, screw down, hand back) takes a scripted player under 5 minutes of game time. This stands in for a first-time player; the real one is M2's new-player test, which this change does not replace.
- AC25 (R7): An in-engine test presses Hand back once with nothing right (the dead card in with its screw out, the cover off, the screws out); every criterion is crossed.
- AC26 (R2): A Core test hands back a machine whose working card is fitted but not screwed in; the card criterion is crossed. With the screw done up and Hand back pressed again, it is ticked.
- AC27 (R8): An in-engine test takes the five cover screws out, presses Hand back, puts them all back and presses again; the screw criterion goes from a cross to a tick.
- AC28 (R6): Core tests show that every reply of a kind can come up, that the same one never comes up twice running while there is another, and that data with a missing, empty or unknown group of replies, or a blank reply, fails to load with an error naming the key.
- AC29 (R6): An in-engine frame check at 640×480 shows the longest reply inside the frame, not overlapping the stock or bin panels.
- AC30 (R2): A Core test hands back a machine with the dead card fitted and its screw done up; the card criterion is ticked, while the picture and boot criteria are crossed.
- AC31 (R2): A Core test hands back a machine with an empty card slot; the card criterion is crossed.
- AC32 (R6): A Core test fails each of the five criteria on its own; the picture, the boot and the card each give "still doesn't work", and the cover and the screws each give "forgotten or broken".

## Policy concerns

The security policy skill (`sdlc-security-policy`) was checked: the change handles no user data, credentials, network access, authentication or external dependencies. None.

## Out of scope

- Points, penalties and optional criteria; the data only has room for them later.
- More jobs, and criteria for things the game can't do yet (a replaced fan, an installed operating system, starting an operating system). Each comes with the change that adds its job.
- The visible power supply with no drives (the next change); only the "no system disk" boot still counting as "boots without a fault" is covered here.
