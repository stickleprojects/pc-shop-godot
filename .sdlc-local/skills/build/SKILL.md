<!-- extends -->
Why: Kieron, 21 Dec 2026 (this project only). A milestone that adds something the player does is tried and proven before it is reported: the 0038 playthrough found ten faults, and 0036 had no acceptance testing.

<!-- append: Worker mode -->
- **Interactions are proven before `DONE`.** <!-- rule: build.interactions-proven --> A milestone that adds or changes something the player does is not reported `DONE` until the worker has run the feature (headless in-engine run or frame run; ask for a window only as CLAUDE.md says) and each interaction it adds (click, drag, drop, plug, unplug, replug, a refusal shown) has an in-engine test through the real mouse input (`docs/definition-of-done.md`). The report's **Detail** lists each interaction with its test. An interaction with no test is a descope (`scope.md`): `BLOCKED` unless plan.md's Descopes has an `Approved:` line for it.
<!-- /append -->

<!-- append: Running every milestone (`/sdlc-build all`) -->
**This project (Kieron, 21 Dec 2026): the worker is the `developer` agent.** Wherever step 3 says `subagent_type: general-purpose`, use `subagent_type: developer`, `model: sonnet` (the project's own profile, `.claude/agents/developer.md`, which holds the try-it-and-prove-it rule).
<!-- /append -->
