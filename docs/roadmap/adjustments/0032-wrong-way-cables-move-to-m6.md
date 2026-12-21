# Adjustment 0032: The wrong-way cable mistakes move from M3 to M6

Status: accepted
Milestones: M3, M6
Changes: scope
Intent: [0038-cables](../../../changes/0038-cables/)

## What changes

M3's cables are plugged in, unplugged and routed, but nothing can be plugged in the wrong way round. The mistakes move to M6, which already lists "P8/P9 the wrong way round" under damage:

- A plug turned the wrong way, P8 and P9 swapped (the machine does not start until they are put right) and the floppy ribbon reversed (the machine starts, the floppy light stays on and the drive is not found), and the master/slave setting of two drives on one ribbon.
- M3's exit criterion about cables becomes: cables plug in and out by hand, each into a connector of its own kind; a part whose cable is missing is not connected; at a high-help hint level the machine has no cables and a fitted part counts as connected.
- Cables are an advanced feature switched by the hint level: they are drawn and plugged by hand only below a threshold level set in config.

## Why

Kieron, 21 Dec 2026, after the cables spike: "ditch the wrong way round option - leave it as a future enhancement". The cables, their routing and the hint-level switch are the large part of the work; turning a plug and its symptoms can follow once they exist.
