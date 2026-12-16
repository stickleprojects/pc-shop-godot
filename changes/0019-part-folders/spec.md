# Spec: A folder for each part

Intent: ./intent.md

## Summary

Each part of the machine gets its own folder under a kind (for example a fan, or a power supply model such as `abc1`). The folder holds the Python that generates the part's model and a data file with its facts: name, price, the facts the game uses today, its slot type, the power it draws or supplies, and the slots it offers. A job names its parts and no longer describes them. The motherboard, the power supply, its fan and the hard disk become models of their own, and the whole machine, the graphics card included, is put together through named slots that accept only the right kind of part. `models.blend` leaves git: the Python is the source, the exported `.glb` files stay committed, and one command makes a `.blend` for viewing. A part's data and a job are checked early, with errors that name the part. The game looks, sounds and plays as before. Reading and checking the data and the slot rules live in `src/Core`; loading models and placing them in slots lives in `src/Game`.

## Requirements

- R1. Each part has its own folder, grouped by kind, holding the Python that generates its model and a data file with its facts.
- R2. A part's data file gives its name; its price, if the shop sells it; the facts the game uses today (the fan's loudness, the case's noise reduction, the disk's size); and, where it has them, its slot type and the power it draws or supplies on each rail.
- R3. A job names its parts and does not describe them: two jobs can use the same part with no repeated facts, and the first job's data file no longer holds part facts.
- R4. The motherboard, the power supply, its fan and the hard disk are models of their own, not pieces of the case. Giving a machine a different model of one of them takes a new folder and a change to the job's data only, with no change to the game's code.
- R5. A part lists its slots, the places where other parts go. Its model marks each slot with a named point, and its data file says what kind of part the slot takes. The case has slots for a motherboard, a power supply and drives; the power supply has one for its fan; the motherboard has its ISA slot. A part's own data says which kind of slot it fits.
- R6. The machine is assembled through those slots. The motherboard, the power supply, its fan, the hard disk and the graphics card are all placed by the same rule, and a slot refuses a part of the wrong kind.
- R7. `models.blend` is no longer kept in git. The Python is the source, the exported `.glb` files that the game loads stay committed, and one command makes a `.blend` for viewing the models in Blender.
- R8. Changes to different parts don't clash: two branches that each change a different part merge without a conflict in any model file.
- R9. The game looks, sounds and plays as it did before, and the first job is unchanged from start to finish. Names on hover, the fan's sound and the disk light keep working, at 60 fps or better on the laptop's GPU.
- R10. A mistake in a part is caught early, with an error that names the part and what is wrong, for each of: a missing fact, a wrong fact, a slot in the model but not in the data file, a slot in the data file but not in the model, a part put in a slot it doesn't fit, and a job that names a part that doesn't exist.
- R11. The power figures are stored and checked but nothing in the game acts on them. Each is typical for the period and has its source recorded; part names, brands and model numbers are our own inventions.
- R12. The exported game includes the parts' data and models, on Linux and Windows.

## Acceptance criteria

- AC1 (R1): In an xUnit test over the repository's parts folder, every part's folder lies under a kind folder and holds a generator script and a data file, and the parts include a fan, a power supply, a motherboard, a hard disk, a case and the graphics card.
- AC2 (R2): In an xUnit test, every shipped part's data file loads and has a name; a part sold in the shop has a price; the fan has its loudness, the case its noise reduction and the disk its size; a part with a slot type or power figures has them read per rail.
- AC3 (R2): In an xUnit test, the values read from the part files for the first job's parts equal the values `data/first_job.json` held before this change (fan loudness, case noise reduction, disk size, prices).
- AC4 (R3): In an xUnit test, the first job's data file contains part names only, with no price, loudness, size or other part fact, and a second test job naming the same parts loads with no repeated facts.
- AC5 (R4): In engine, the motherboard, the power supply, its fan and the hard disk are each loaded from their own `.glb`, as separate nodes, and are not part of the case's model.
- AC6 (R4): In an engine test, a test job that names a different model of each of the motherboard, the power supply, its fan and the hard disk, each from a new test part folder, builds a machine with those parts in their slots, with no change to code under `src/`. Their names on hover, the fan's sound and the disk light work for the new parts too.
- AC7 (R5): In an xUnit test, every shipped part's data file lists its slots, each with a name and the kind of part it takes; the case lists motherboard, power supply and drive slots, the power supply a fan slot and the motherboard an ISA slot; and each part's data names the kind of slot it fits.
- AC8 (R5): In engine, each slot named in a part's data file is a named point in that part's loaded model, in its real place.
- AC9 (R6): In an xUnit test, the Core slot rule accepts a part into a slot of its kind and refuses it, with a reason, from a slot of another kind, for each of the motherboard, power supply, fan, hard disk and graphics card.
- AC10 (R6): In engine, the first job's machine has the motherboard, power supply, fan, hard disk and graphics card all placed through the slots by the same code path, and a graphics card dropped on a drive slot is refused.
- AC11 (R7): `git ls-files` lists no `.blend` file, `.gitignore` covers it, and `tools/make_models_blend.py` is gone or generates from the part folders.
- AC12 (R7): Running the one documented command (a `make` target) on the laptop writes a `.blend` that contains every part's model, and `make models-check` passes, meaning each committed `.glb` matches its part's Python.
- AC13 (R8): In a git test, two branches that each change a different part's folder merge with no conflict, and no model file is shared between parts.
- AC14 (R9): In engine, the first job runs from start to finish through to a finished job with the same outcome as before, and hover names, the fan's sound and the disk light still work.
- AC15 (R9): In a frame test, the first job's machine renders as before within the frame suite's tolerance, and a frame-rate check on the laptop's GPU shows 60 fps or better.
- AC16 (R10): In an xUnit test, a part data file with a missing fact, and one with a wrong fact (wrong type or out of range), each fail with an error naming the part and the fact.
- AC17 (R10): In an xUnit test, a slot in the model but not in the data file, and a slot in the data file but not in the model, each fail with an error naming the part and the slot.
- AC18 (R10): In an xUnit test, a job that places a part in a slot it doesn't fit, and a job that names a part that doesn't exist, each fail with an error naming the part (and the slot).
- AC19 (R11): In an xUnit test, every part with power figures has a draw or supply on each rail it uses, and a source recorded for each. Each figure lies within the range that the test records for that kind of part and rail as typical for the period, with the source of the range beside it. No code in `src/` reads the figures to change play (checked by a search in a test).
- AC20 (R11): In an xUnit test, no part's name is on a list of real brands or model numbers kept in the test.
- AC21 (R12): In an exported Linux and Windows game (export presets checked by a test, and a headless run of the Linux export), the parts' data files and `.glb` models are present and the first job loads.

## Policy concerns

None. The security policy was checked: no user data, credentials or network access are involved. The only external dependency touched is Blender, which stays a developer tool and is not used in CI.

## Out of scope

- Memory, the CPU and their sockets.
- Dragging parts other than the graphics card, lighting up the slots a part fits, showing the player why a part is refused, and checking that a part has room (taking parts out and refitting them).
- Second versions of a part, and new faults.
- Working out the power in a machine (M4).

## Product owner decisions

Kieron Wray, 16 Dec 2026, on the review of this spec:

- **R4, AC6:** the swap to a different model is tested for all four parts (motherboard, power supply, fan and hard disk), not only the fan.
- **R11, AC19:** "typical for the period" is checked by a test, against a range with a source for each kind of part and rail, and not left as untestable.
