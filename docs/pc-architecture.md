# PC architecture

Status: stage 1 is in (change 0017, 16 Dec 2026); the rest is proposed. *Power and start-up* is the agreed target (20 Dec 2026), built as far as *Who owns what* says. Target milestone: M4, Power and diagnosis (`roadmap.md`).

## Purpose

This document describes how the game models a PC: its parts, their faults, its power and its power-on checks (POST). Faults are electrical and logical state, as the README requires, so a symptom always follows from the state of the machine and is never scripted.

## Principles

1. **A part owns its behaviour.** It knows what it needs, what it provides and how its faults change it.
2. **The machine is a facade:** it forwards to the owners (chassis, power supply, motherboard) and holds no state an owner holds. The power supply checks its own rail limits, and the BIOS owns the order of the checks.
3. **Causes stay in Core.** The player sees symptoms, and finds the cause by measuring and swapping parts.
4. **Facts are data; behaviour is code.** Data names a fault. The part implements it.

## Responsibilities

| Layer | Responsibility |
|---|---|
| Data (JSON) | Name, price, slot type, power drawn per rail, and the faults a given part has. A part's facts are its own `part.json` (`src/Game/assets/parts/<library>/<kind>/<model>/`, `docs/model-data.md`), and a job names parts by id |
| Part (Core) | Its behaviour at each stage of POST, including the effect of its own faults |
| Machine (Core) | The facade the game calls: the guards on the card operations, and the board's results and events forwarded; it holds no state an owner holds |
| Power supply (Core) | Its rail limits, and whether it has tripped |
| BIOS (Core, on the motherboard) | The order of POST, which the motherboard runs once it has power; turns the parts' answers into beeps, POST codes and screen text |
| Godot layer | Presents the result and passes on the player's input |

## Who owns what

Change 0032 gives each piece of the machine's state one owner, in three steps. `Machine` is the facade the game calls, and keeps no state that an owner holds.

| Owner | Holds | Step | Built |
|---|---|---|---|
| The chassis (`Chassis`, `IChassis`) | The cover, the cover screws and the card's bracket screw | 1 | Yes |
| The chassis | The on-switch and the power supply | 2 | Yes |
| The chassis | The hard disks, the floppy drives and the motherboard | 3 | Yes |
| Power supply | The mains inlet, plugged in or not | 2 | Yes |
| Motherboard (`Motherboard`, `IMotherboard`) | CPU and memory sockets, ISA connectors with the card on each, POST and its start-up delay | 3 | Yes |
| ISA card (`IIsaCard`: `Card`, `DriveControllerCard`) | Its answer to POST (the drive controller card answers no stage), and whether it looks burnt | 3 | Yes |

1. **The chassis owns the cover and its screws** (built).
2. **The power supply supplies power, switched from the chassis** (built).
3. **The motherboard owns the ISA connectors and POST** (built).

Step 1's rules, answered by the chassis (the last one is step 2's):

- **The cover lock:** the cover is locked while at least one cover screw is in. A bracket screw does not lock it.
- **Inside the chassis only with the cover off:** the inside is reached only with the cover off, so a card is pulled or fitted, and its bracket screw reached, only then.
- **No power without mains:** the machine has no power while the mains cable is out of the power supply (step 2's rules, below).
- **"That's not screwed in":** the chassis's answer for a card whose bracket screw is out. The card still boots, and counts as left undone at a hand back.

## Parts

| Part | Requires | Provides |
|---|---|---|
| Case | Nothing | Power switch; speaker, cabled to the board's speaker header |
| Power supply | The case's power switch | Power, up to a limit on each rail |
| Motherboard | Power supply | ISA slots, CPU socket, memory sockets, and power to what is in them; speaker header |
| CPU | CPU socket; a heatsink on faster 486 models | Processing |
| Memory | Memory socket, +5 V | Working memory |
| Graphics card | ISA slot, which also powers it | Picture |
| Sound card | ISA slot, which also powers it | Sound |
| Drive controller | ISA slot, which also powers it | Drive connections |
| Hard disk, CD-ROM drive, floppy drive | Controller; +5 V and +12 V from the power supply | Storage to start from |
| Monitor | A graphics card's output; its own power, always on for now | The screen text, or nothing |

A piece (the motherboard's ISA slot) is a part of the tree with no id of its own: it is held in its parent's folder and is checked like any part, with a box of its own.

Every part has a connection state (fitted or not, connected or not) as well as its faults. Cables (change 0038, milestones 1 to 3) add the plugged-in fact: a part with connectors owns them (`connectors` in its `part.json`; `PcShop.Domain.Cables.Connector`), each holds a plug or not, and the part answers whether it is plugged in (`IConnectorOwner.IsPluggedIn`): a connector that takes what a cable carries does its work when a plug is in it and the cable's source end is in its own connector too, so a cable plugged at one end only gives nothing, and a connector the machine has no cable for (no cables at the game's high hint levels) needs no plug. The cable records no state: it only says which connectors its plugs go in. The machine has the cables its parts' connectors call for (`MachineWiring`); one drive lead serves two drives through a plug partway along it. Laying a cable (milestone 2, no drawing yet) is `ICableRouter`: `GridRouter` finds a route for one cable round the parts and the cables already laid, which never move, with no state kept between calls so that it can run on a worker thread; `CableCheck` judges a set of laid cables (overlap, a part hit, out of the case, the sharpest turn).

A cable is connected or removed with the Cable tool, never held (Kieron, 21 Dec 2026): a click on a plugged cable takes every plug out at once, and a click on an empty connector plugs the cable that belongs there in at every end. Which connector a plug is in is not machine state beyond the connector's own `Held`: a plug records the connector it is in (`Plug.In`). The scene's `CableView` draws the cables from those two facts alone and lays them on a worker; the routes are never stored in the machine, so no rule reads them. Plugging and unplugging go through `Machine.TryPlug` and `TryUnplug`, which refuse (cover on, power on, wrong kind, connector taken) with the reasons the message line shows. A plug at the supply end of a power lead is fixed (`Plug.IsFixed`, from `fixedSource` in `cables.json`): always plugged in, and `Machine.TryUnplug` refuses it with `Refusal.PlugFixed`.

The board is fed with the rails its live P8 and P9 carry, and passes them to its slots: a card that draws a rail the board lacks gives no answer (so no picture), and a board that does not have both P8 and P9 in does not start (the first stage of the checks, power, is dead: a black monitor, no POST text, no beeps, the supply's own fan still spinning; Kieron, 21 Dec 2026: "a base requirement on the mobo to have both rails powered"). A hard disk or a floppy drive whose lead or ribbon is off is not found at start-up, with its own start-up line, and the machine still starts (from the next disk found, or from none); a drive on its own lead keeps spinning whatever the board is fed with. Each part answers for itself: nothing outside the part reads its fault, and the stages stay in their order.

## Problems and notes: worked out when asked

A machine can be asked whether it is put together properly (`FittedPart.Problems`, change 0027; `make check-machines` asks every shipped job). Each part checks itself and asks the parts fitted in it, down the whole tree, and a rule is one small class (`IMachineRule`, in `src/Core`) that a new kind of problem adds to a list, with no change to the parts. A finding is an error (a part that cannot go in its slot, parts that run into each other, a power rail overdrawn) or a note (larger than standard, no room, sticking out of the case).

**Only lasting facts are stored; the rest is worked out when asked.** A part stores what is true of it until the part is replaced: its data, what is fitted in it, and its faults (a dead chip stays on its part). Whether a machine has a problem is never stored on a part: it is worked out from the parts' figures and sizes each time it is asked, so fitting a bigger supply and asking again clears the overdraw, with no state to reset. A fault is not a problem either: a machine with a dead graphics card is put together properly, and its card is not listed.

## Faults

A fault belongs to a part. Nothing outside the part inspects it: other code sees only the part's answer. A healthy part needs no code of its own beyond its data and the standard behaviour of its kind.

```text
graphics card {
    slot:   isa16
    draws:  { 5v: 1.2 A }                         # example value
    faults: [ { kind: dead-chip, chip: U7 } ]
}

card.Check(stage, conditions):
    if not fitted, or not powered: return no answer
    answer = healthy behaviour at this stage
    for each fault in faults:
        answer = fault.Apply(answer, stage)
    return answer
```

A fault may change a part's answer, its power draw, or both. A new kind of fault is added as a class that belongs to a part, without changes to the machine, the BIOS or the jobs.

Step 3's rules:

- **The board is built from the job's board:** its sockets and every `isa` connector of its part data, with the card in each (`Motherboard.From`). A part on a connector that is not a card the game knows is an error in the job's data.
- **POST belongs to the motherboard:** it runs the stages in order (`PowerOnChecks`), asking its cards, and only while the chassis gives it power. It also holds the start-up delay and what the checks found (the picture, whether the machine has booted since a card changed). The machine forwards these and the `Checked` event, and exposes neither a connector nor the POST order.
- **A card answers by itself:** `IIsaCard.AnswerAt(stage)` gives the card's answer, or nothing when the card takes no part in that stage (a drive controller card answers none). Nothing switches on a kind of card; the kind decides the class where the card is made (`CardKinds.IsaCardFrom`). With no card to give a picture, the video stage is dead.
- **The drives are the chassis's:** the hard disks (the machine starts from the first) and the floppy drives; `Machine` holds none.
- **The model asks nothing of the chassis** (Kieron, 21 Dec 2026): it may hold no power supply (then it never has power), no motherboard (no connectors, no POST, no picture), no hard disk (POST starts from nothing), no floppy drive, no fan. A job file may be required to name parts, and the shipped job and the job loader do for the first job, but that is a rule of the job, not of the model.
- **The card operations name their connector:** the game passes the graphics card's connector point (`data.Parts.CardConnector`) to `TryPull`, `TryFit`, `CardCarry` and the hand back.

Step 2's rules:

- **The chain so far:** the switch on the chassis, the supply, the machine. The machine is powered while the switch is on and the supply has mains; both are asked, never stored.
- **The switch stays off without mains**, and pulling the cable out while it is on switches it off. Plugging back in starts nothing until the switch is pressed.
- **The cable** is in or out as the job file says (`machine.mainsPluggedIn`); the player clicks the plug or the coiled cable with the hand. A machine that came plugged in is plugged back in when the last of the chassis's screws goes back, the card's bracket screw included.
- **Each thing that shows power follows the machine:** the case LEDs and fan, the monitor and its light, and POST's beep. One node passes the machine time; the switch only flips the switch.

## Power and start-up

This is the target. Built so far: the switch on the chassis, the supply's mains (step 2 above), and the board that runs POST once the chassis gives it power (step 3). Rails, limits, trips and the board passing power on to its slots are not.

### The chain

1. The player works the power switch on the case, and the case passes that to the power supply.
2. The supply powers the motherboard and the drives.
3. The motherboard passes power on to its slots: the cards, the CPU and the memory. A board with no power starves what is on it while the drives still spin.
4. Once the board has power, the BIOS runs POST. Beep codes go through the board to the case speaker; screen text goes through the graphics card to the monitor.

Power lost during POST stops it, and the next start runs POST from the beginning. The game passes time to the machine in one place, not through the switch.

### Asking for power (proposed design)

Voltage is pushed and current is pulled. Both are worked out when asked: no part stores that it is powered.

- Something that supplies power is an `IPowerSource`, with `IsLive(rail)`.
- Something that draws it is an `IPowerLoad`, with `DrawOn(rail)`.
- The supply is live when the case switch is on, it has not tripped, and the draw of its loads is within the limit of each rail.
- The motherboard is a load on the supply and a source for its slots.

There is one interface for each connection ([ADR 0004](adr/0004-parts-model-follows-the-hardware.md)). The machine keeps only the tree and raises one `Changed` event, and each view asks its own part again.

### Limits, trips and shorts

- The power supply has a limit on each rail. The first version models +5 V and +12 V.
- The supply checks its own limits; the machine does not total power. An overload trips it, and everything downstream loses power.
- A tripped supply stays off until it is switched off and on again. The trip is the only stored fact about power, and the switch clears it.
- A part's own faults change its draw. A short raises it, so it can trip the supply. The fault can be found with the multimeter and the current adapter.

## Power-on checks

The BIOS owns the order of POST, and the motherboard runs it (change 0032, step 3). Once the board has power, it runs in a fixed order: CPU, memory, video, drives. A fatal fault stops it at that stage. When no drive is found, it ends with "No system disk", which still counts as a boot without a fault.

POST does not test sound. The player notices a faulty sound card by its silence once the machine is running.

## Jobs

The model has no overall "healthy" state. It supplies facts, and each job judges them against its own success criteria (change 0016).

A graphics card that is fitted but not screwed in still boots. The "Card secure" criterion detects the missing screw.

## Changes to current behaviour

The three changes below are in (stage 1, change 0017).

| Before | Now |
|---|---|
| POST is a single test for a working, screwed-in VGA card | Ordered stages, with each part answering for itself |
| An unscrewed card prevents the boot | The machine boots |
| "Card secure" gets the "still doesn't work" replies | It gets the "forgotten or broken" replies |

## Introduction in stages

*Power and start-up* above is the target for these stages; the code does not yet work that way.

0. **Done: the real inside (change 0026):** the first job's machine is the fuller tree: the board with its CPU, four memory modules (the memory total in the start-up text is their sum, 4096 KB), the graphics card and the drive controller card; the power supply drawn with its label, vents, fan opening and switch, and its fan; the drive cage with the hard disk in its `slot.drive_35`; and the floppy drive in the case's `slot.bay_35` (the start-up text has its floppy line). Each part is its own model in its own folder and is look-only. Nothing in play reads a power figure.
1. **Done: with the visible power supply and hard disk (change 0017):** a power supply and a drive list holding one hard disk in Core, POST as ordered stages that end by starting from that disk, the dead graphics card's fault moved into the card, and the unscrewed-card changes above.
2. **When a job needs it:** one further fault with its own symptom, such as faulty memory.
3. **In M4:** the power chain, rail limits and trips, shorts and the measuring tools.

## Out of scope

Water cooling, case lighting other than the existing LEDs, and the monitor's own power. Cables, IRQ conflicts and detailed chip faults are left to the changes that introduce them.
