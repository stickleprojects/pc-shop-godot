# Bug: make audio's tone check fails now and then on a working sound path

<!-- Stage 1 (Plan), for a bug found in testing or use. Lighter than an intent: say what
happens, what should happen and how to see it. Drafted by Claude with whoever found it,
accepted by the product owner. Merging this file triggers spec generation (a short spec). -->

<!-- block: header -->
Found by: Kieron
Product owner: Kieron
Came from: 0006-first-customer
<!-- /block: header -->

## What happens

`make audio` (`tools/tests/audio_test.sh`, AC22 of 0006-first-customer, also run inside `make check` in CI) failed once on PR #56, in CI run 49435555306, with:

```
tone_check: heard 3 sound(s), wanted the beep's 3 tone(s) and then the click
tone_check: FAILED
audio_test: the recording of the test sequence did not pass tone_check
```

The game's log in that run has both `[sound]` lines (the beep, then the click), so the click was played. In the recording that run kept (`reports/audio/sequence.wav`), the third tone of the beep runs on about 0.1 s too long and the click follows it with no silence between them, where the driver scene leaves half a second of quiet: the click and the tone merge into one sound, so tone_check counts three sounds instead of four. On the same commit (b9a59cb) the separate "Audio" workflow passed, and main's CI passed: the sound path works, and the check is flaky.

## What should happen

`make audio` passes every time the sound path works, however busy the machine is, and still fails when it doesn't: its self-test, a run that plays nothing (`--silent`), must still fail tone_check.

## Steps to reproduce

1. On main at `677b58d`, with PulseAudio and xvfb installed, run `make audio` (through `~/.local/bin/heavy` on the laptop) many times, on an idle machine and while other heavy work runs.
2. Most runs pass. Now and then one fails as above. It is intermittent: one failure in CI so far.

## Where seen

CI on GitHub's Ubuntu runners (run 49435555306, PR #56, commit b9a59cb), inside `make check`, after the in-engine and frame suites. Godot 4.7.2 .NET, its PulseAudio driver, a private PulseAudio daemon with one null sink, recorded with `parec`.
