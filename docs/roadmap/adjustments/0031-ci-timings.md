# Adjustment 0031: CI recording its timings joins M3

Status: accepted
Milestones: M3
Changes: scope
Intent: [0037-ci-records-its-timings](../../../changes/0037-ci-records-its-timings/)

## What changes

M3 takes 0037-ci-records-its-timings, process tooling: CI records the time of each group and step, and of the slowest tests, where it can be read without the log, with a history across runs. M3's goal and exit criteria don't change.

## Why

M3's checks have grown to about 10 minutes, and deciding what to speed up has needed hand-parsed logs. The timings are wanted before anyone changes CI.
