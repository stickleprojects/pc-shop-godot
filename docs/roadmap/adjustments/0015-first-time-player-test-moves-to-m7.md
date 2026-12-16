# Adjustment 0015: The first-time player test moves from M2 to M7

Status: accepted
Milestones: M2, M7
Changes: exit criteria
Intent: [0017-visible-psu-and-drive](../../../changes/0017-visible-psu-and-drive/)

## What changes

M2's last exit criterion, "A first-time player finishes the loop in under 5 minutes (a playtest)", moves to M7 (First release), where it is tested on the Windows version. M2's other three criteria are met, so M2 is done. M7's scope gains the criterion until its exit criteria are agreed.

## Why

Kieron decided on 16 Dec 2026, after a full playtest of the game on Linux: the first-time player test belongs with the Windows version, which a first-time player is most likely to run. The Windows build still has an open bug (#74, the game closing by itself after about 10 minutes in the VM) that needs a real Windows PC, so the test can't be run properly before then. `FullLoopTest` already plays the first job through the UI within a 5-minute limit.
