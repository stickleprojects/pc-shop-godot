# Adjustment 0009: Power lights and fan sound join M2, and a dead fan joins M4

Status: accepted
Milestones: M2, M4
Changes: scope
Intent: [0012-power-state-visible](../../../changes/0012-power-state-visible/)

## What changes

- M2 (The first customer) takes 0012-power-state-visible: a power LED on the case, a fan that whirrs while the power is on, and a monitor light that is amber without a picture and green with one. M2's goal and exit criteria don't change.
- M4 (Power and diagnosis) gains a dead-fan fault: the machine runs without the whirr, and the player finds and replaces the fan.

## Why

Kieron's playtest of 0008 on 15 Dec 2026 found that the player can't easily tell whether the power is on. He placed the change in M2 and left the dead fan to M4 on 15 Dec 2026.
