# Adjustment 0011: A start-up delay before the power-on checks and a fan volume that follows the cover join M2

Status: accepted
Milestones: M2
Changes: scope
Intent: [0015-post-delay-and-fan-volume](../../../changes/0015-post-delay-and-fan-volume/)

## What changes

M2 (The first customer) takes 0015-post-delay-and-fan-volume: after switching on, the fan runs for a configurable start-up delay before the machine's power-on checks start. The fan model has its own volume, and the case model has its own noise reduction, which applies while the cover is on. M2's goal and exit criteria don't change.

## Why

Playtesting 0012 on 15 Dec 2026, Kieron noticed that the checks start the instant the machine is switched on, and that the fan is no louder with the case open. Both follow on from 0012, which is in M2. On 16 Dec 2026 he set the first delay at 1 second and asked for the volume to belong to the fan and the noise reduction to the case.
