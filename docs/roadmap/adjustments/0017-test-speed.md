# Adjustment 0017: Test speed joins M3

Status: accepted
Milestones: M3
Changes: scope
Intent: [0021-test-speed](../../../changes/0021-test-speed/)

## What changes

M3 (Inside the machine) takes 0021-test-speed, process tooling: `make test` comes back under 2 minutes in CI, and fails if the in-engine tests grow past a set time. It is built before 0019-part-folders. M3's goal and exit criteria don't change.

## Why

The in-engine tests took 7 min 38 s in CI on 16 Dec 2026, and each change in M3 adds more of them. Plans kept putting the problem off. Kieron decided on 17 Dec 2026 to fix it before 0019, which changes many of the same tests.
