# Intent: A folder for each part

Originator: Kieron Wray
Product owner: Kieron Wray
Milestone: M3
Adjustment: 0015-part-folders

## Problem

Everything about the machine's parts is kept in three shared files, which makes adding a part slow and will get worse as M3 adds more of them.

- **One script generates every model.** `tools/make_models_blend.py` is about 1,000 lines for seven models, and 0017 takes it past 1,300.
- **One binary file holds every model.** Git can't merge `models.blend`, so two changes that touch different parts still have to wait for each other. 0018 had to hold back its card model until 0017 merged.
- **A part isn't a thing of its own.** The power supply, its fan and the hard disk are drawn as pieces of the case, so a machine can't be given a different one. Their facts (price, loudness, size) are in the first job's data file, so a second job would have to repeat them.

## Proposed outcome

1. **Each part has its own folder,** grouped by kind: for example a fan, or a power supply model such as `abc1`. The folder holds the Python that generates its model and a data file with its facts.
2. **The data file describes the part:** its name, its price if the shop sells it, the facts the game uses today (the fan's loudness, the case's noise reduction, the disk's size), and its slot type and the power it draws or supplies on each rail, where it has them.
3. **A job names its parts and doesn't describe them.** Two jobs can use the same part without repeating its facts.
4. **The power supply, its fan and the hard disk are models of their own,** placed at named points in the case. Giving a machine a different model of one of them means adding a folder and naming it in the job, with no change to the game's code.
5. **`models.blend` is no longer kept in git.** The Python is the source, and the exported `.glb` files that the game loads are still committed. One command makes a `.blend` for anyone who wants to look at the models in Blender.
6. **Changes to different parts don't clash.** Two branches that each change a different part merge without a conflict in any model file.
7. **The game looks, sounds and plays as it did before.** The first job is unchanged from start to finish.
8. **A mistake in a part is caught early.** A missing or wrong fact, or a job that names a part that doesn't exist, gives an error that names the part and the fact.

## Affected users and systems

- **Players:** no visible change.
- **Kieron and Claude sessions:** where parts are found, added and changed, and how models are generated and checked.
- **Models and tools:** `tools/make_models_blend.py`, `tools/export_gltf.py`, `make models-check` and `assets/models/`.
- **Data:** `data/first_job.json` and the part facts in it.
- **Core (`src/Core`):** reading and checking the parts' data, and the machine's parts that 0017 adds.
- **Godot layer (`src/Game`):** loading the separate models and placing them in the case. Names on hover, the fan's sound and the disk light keep working.
- **Documents:** `docs/model-data.md`, `docs/pc-architecture.md`, the README and `CLAUDE.md`, which says that all models live in one file.

## Constraints

- **Built after 0017 and 0018 have merged,** because both change the model script and `models.blend`, and before the next M3 change that adds parts.
- **CI has no Blender,** so the `.glb` files stay committed, and the check that they match the Python runs on the laptop.
- **The power and slot facts are stored and checked, but nothing in the game acts on them yet.** Working out the power in a machine is M4.
- **Realistic figures:** power figures are typical for the period, and where each came from is recorded. Names, brands and model numbers are our own inventions.
- **60 fps or better on the laptop's GPU,** with more separate models in the case than now.
- **The exported game includes the parts' data,** on Linux and Windows.
- **Left out:** taking out or swapping the power supply or the disk by hand, new parts or second versions of a part, new faults, and splitting up the motherboard or the slots.

## Open questions

None. Kieron settled these on 16 Dec 2026:

- **What the data file holds:** the facts the game uses today, and the slot and power facts too.
- **How far to separate:** the swappable parts become models of their own, not only their Python.
- **`models.blend`:** no longer kept in git.
- **When:** next in M3, after 0017 and 0018.
