# Adjustment 0006: An early desktop export joins M2

Status: accepted
Milestones: M2, M7
Changes: scope
Intent: [0007-early-export](../../../changes/0007-early-export/)

## What changes

M2 (The first customer) takes a playtest build: 0007-early-export exports the game for Windows and Linux and publishes the zips on a GitHub Release when the release workflow is started by hand, after a smoke test of each build. M7 (First release) keeps the installer, code signing, and saving, menus and settings. Its "Linux and Windows desktop exports" now means building on this export rather than starting it. M2's goal and exit criteria don't change.

## Why

M2's exit criteria include a playtest by a first-time player, which needs a build that runs on a PC without the dev setup. Windows players can't play it at all today. Kieron placed this change in M2 on 15 Dec 2026.
