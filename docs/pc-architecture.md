# PC architecture

Status: stage 1 is in (change 0017, 16 Dec 2026); the rest is proposed. Target milestone: M4, Power and diagnosis (`roadmap.md`).

## Purpose

This document describes how the game models a PC: its parts, their faults, its power and its power-on checks (POST). Faults are electrical and logical state, as the README requires, so a symptom always follows from the state of the machine and is never scripted.

## Principles

1. **A part owns its behaviour.** It knows what it needs, what it provides and how its faults change it.
2. **The machine owns only what no single part can know:** the connections, the total power drawn and the order of the checks.
3. **Causes stay in Core.** The player sees symptoms, and finds the cause by measuring and swapping parts.
4. **Facts are data; behaviour is code.** Data names a fault. The part implements it.

## Responsibilities

| Layer | Responsibility |
|---|---|
| Data (JSON) | Name, price, slot type, power drawn per rail, and the faults a given part has. A part's facts are its own `part.json` (`src/Game/assets/parts/<library>/<kind>/<model>/`, `docs/model-data.md`), and a job names parts by id |
| Part (Core) | Its behaviour at each stage of POST, including the effect of its own faults |
| Machine (Core) | Connections, power totals, and the order of POST |
| BIOS (Core) | Turns the parts' answers into beeps, POST codes and screen text |
| Godot layer | Presents the result and passes on the player's input |

## Parts

| Part | Requires | Provides |
|---|---|---|
| Power supply | Mains cable | Power, up to a limit on each rail |
| Motherboard | Power supply | ISA slots, CPU socket, memory sockets |
| CPU | CPU socket; a heatsink on faster 486 models | Processing |
| Memory | Memory socket, +5 V | Working memory |
| Graphics card | ISA slot, which also powers it | Picture |
| Sound card | ISA slot, which also powers it | Sound |
| Drive controller | ISA slot, which also powers it | Drive connections |
| Hard disk, CD-ROM drive, floppy drive | Controller, +5 V, +12 V | Storage to start from |

A piece (the motherboard's ISA slot) is a part of the tree with no id of its own: it is held in its parent's folder and is checked like any part, with a box of its own.

Every part has a connection state (fitted or not, connected or not) as well as its faults.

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

## Power

- The power supply has a limit on each rail. The first version models +5 V and +12 V.
- The machine totals the draw of all connected parts on each rail and compares it with the limit.
- When a rail is overloaded, the machine is dead.
- A shorted part raises its own draw, so it can stop the whole machine. The fault can be found with the multimeter and the current adapter.

## Power-on checks

POST runs in a fixed order: power, CPU, memory, video, drives. A fatal fault stops it at that stage. When no drive is found, it ends with "No system disk", which still counts as a boot without a fault.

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

0. **Done: the real inside (change 0026):** the first job's machine is the fuller tree: the board with its CPU, four memory modules (the memory total in the start-up text is their sum, 4096 KB), the graphics card and the drive controller card; the power supply drawn with its label, vents, fan opening and switch, and its fan; the drive cage with the hard disk in its `slot.drive_35`; and the floppy drive in the case's `slot.bay_35` (the start-up text has its floppy line). Each part is its own model in its own folder and is look-only. Nothing in play reads a power figure.
1. **Done: with the visible power supply and hard disk (change 0017):** a power supply and a drive list holding one hard disk in Core, POST as ordered stages that end by starting from that disk, the dead graphics card's fault moved into the card, and the unscrewed-card changes above.
2. **When a job needs it:** one further fault with its own symptom, such as faulty memory.
3. **In M4:** power per rail, shorts and the measuring tools.

## Out of scope

Water cooling and case lighting, other than the existing LEDs. Cables, IRQ conflicts and detailed chip faults are left to the changes that introduce them.
