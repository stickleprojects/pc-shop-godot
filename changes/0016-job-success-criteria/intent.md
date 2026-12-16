# Intent: Each job lists what counts as done, and hand back checks the list

Originator: Kieron Wray
Product owner: Kieron Wray
Milestone: M2
Adjustment: 0012-job-success-criteria

## Problem

What counts as a finished job is fixed in the code: the machine must have booted since it was last changed. Every job would have to share that one rule. Kieron wants more jobs that each end differently: "just replace the fan", "ensure it boots correctly", "install OS and ensure it launches".

The one rule is also too loose for the first job. The customer pays even when the machine goes back with its cover off and its five screws still in the tray (seen on 16 Dec 2026, playing a whole job in the Windows VM). The player isn't told what the customer expects either.

The next change, a visible power supply and no drives, needs this too. Its boot ends with "no system disk", which must still count as done for a customer who only asked for a picture.

## Proposed outcome

1. **Each job has its own list of success criteria,** set in the game's data. The game has a set of criteria it knows how to check, and a job picks from them.
2. **The first job has four.** Mrs Fairweather's machine is done when:
   - it shows a picture;
   - it boots without a fault;
   - the cover is back on;
   - all five cover screws are in.
3. **The ticket lists the job's criteria** in plain words, so the player can see what the customer expects.
4. **Hand back checks every criterion.** When all are met, the job pays and the ticket closes, as now. Otherwise nothing is paid, the ticket stays open, and the message line names the first criterion that isn't met.
5. **The ticket ticks the criteria that were met when Hand back was pressed.** It never ticks them live, so the player still has to test the machine to know whether the repair worked.
6. **Every press of Hand back checks the whole list again.** Nothing is remembered from an earlier try: if the player takes the screws out after a refused hand back, that criterion loses its tick and the machine is refused for it. Between presses the ticket shows the result of the last check (Kieron, 16 Dec 2026).
7. **Each criterion is checked on its own.** Showing a picture and booting without a fault are separate criteria, even though today's one fault, the dead card, fails both. A later fault may fail only one of them.
8. **A new kind of job needs only its own criteria.** A later job can use a different list without changing how hand back works.

## Affected users and systems

- **Players:** they see what a job needs before handing it back, and have to close the case to be paid. The first job gets a little longer.
- **Core (`src/Core`):** the criteria, how each is checked against the machine and its case, and hand back. Tested in xUnit.
- **Godot layer (`src/Game`):** the ticket's list and ticks, and telling Core about the cover and its screws. Tested in engine.
- **Data (`data/first_job.json`, `docs/shop-data.md`):** the job's list of criteria and the words for each.
- **Existing tests:** those that hand the machine back with its cover off now have to close it first.
- **README:** the account of the first job.

## Constraints

- **A machine counts as booted as it does now:** its checks have passed since the card or its screw was last changed. Taking the cover off or putting it back doesn't undo that, and the machine can be handed back switched on or off.
- **"Boots without a fault" means the power-on checks pass.** Later, a boot that ends with "no system disk" still meets it. Starting an operating system will be a criterion of its own, for a job that asks for it.
- **The ticket must stay readable at 640×480,** with the list on it, and clear of the toolbar and the monitor's screen.
- **A first-time player must still be able to finish in under 5 minutes** (M2's exit criterion).
- **Room for optional criteria later.** Kieron, 16 Dec 2026: "in future we might give points for optional fixes", and a job might be accepted without a full boot but "penalise for losing screws etc". So the data must be able to grow from "every criterion is required" to criteria that are optional and earn or cost points, without reshaping the jobs already written. In this change every criterion is required, and there are no points.
- **Left out:** points, penalties and optional criteria; more jobs, and criteria for things the game can't do yet (a replaced fan, an installed operating system). Each comes with the change that adds its job.
- **Coding standards (0005):** decisions in Core, no magic numbers, shared test helpers.

## Open questions

None. Kieron chose the scope, the ticket's list and the first job's criteria on 16 Dec 2026, and the answers are above.
