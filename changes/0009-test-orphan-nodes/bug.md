# Bug: The in-engine tests leave their scenes behind as orphan nodes

<!-- Stage 1 (Plan), for a bug found in testing or use. Lighter than an intent: say what
happens, what should happen and how to see it. Drafted by Claude with whoever found it,
accepted by the product owner. Merging this file triggers spec generation (a short spec). -->

<!-- block: header -->
Found by: Kieron
Product owner: Kieron
Came from: 0006-first-customer
<!-- /block: header -->

## What happens

In CI's `make check`, the in-engine suites (`make test-game`) print a warning after most tests:

```
Warning:
    Detected <161> orphan nodes during test execution!
```

about 50 times in one run, once as `<322>` and once as `<1>`. Every test that loads a scene through GdUnit4's scene runner leaves that scene behind: the runner takes it out of the tree when it is disposed, but never frees it, so its 161 nodes stay alive, orphaned, until the process ends. A test that loads two scenes leaves 322.

In the same run (run 49415414783, on PR #50), after all 179 tests had passed and reported, the GdUnit4 runtime host exited with 134 (SIGABRT), which failed `make test-game`: "GodotRuntimeTestRunner ends with exit code: 134 (SIGABRT), after all test results were reported". At that exit Godot also reports leaked canvas RIDs and "Leaked instance dependency" warnings, from the orphaned scenes still alive at shutdown. Whether the orphans cause the abort is not known.

## What should happen

No in-engine test leaves orphan nodes: every scene a test loads is freed by the end of that test, whether the test passes or fails. A test that does leave nodes behind fails, naming itself, so a leak can't come back unseen. The test process then exits cleanly.

## Steps to reproduce

1. On main at `a128a27`, run `make test-game` (headless, as CI does).
2. Watch the output: "Detected <161> orphan nodes during test execution!" follows most tests, every time.
3. The exit with 134 (SIGABRT) after the last result is intermittent: it failed run 49415414783 (PR #50), while PR #49's run passed with the same suites.

## Where seen

CI on GitHub's Ubuntu runners (run 49415414783, PR #50), and locally on the laptop (Linux, Godot 4.7.2 .NET, headless, GdUnit4Net api 5.1.0-rc7 with test adapter 3.2.0). Seen since at least 0006-first-customer.
