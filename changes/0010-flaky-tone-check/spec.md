# Spec: make audio's tone check fails now and then on a working sound path (bug)

<!-- Stage 2 (Design) for a bug. A short spec generated from bug.md: what must be true once
it's fixed, and one acceptance test per symptom. The plan's first step is the failing test. -->

Bug: ./bug.md

The cause, found on main at `677b58d` by running `make audio` 20 times on the laptop (6 failed, all as in bug.md) and instrumenting the driver scene and the private sound server:

- `parec` records the null sink's monitor with PulseAudio's default record buffering, so the null sink runs with its 2 s maximum latency (`pactl list sinks`: "configured 2000000 usec") and renders up to 2 s ahead. When Godot's playback stream joins part-way through such a stretch, its audio can't start until the sink's next wake-up: in every failing run (the CI one too) the beep starts at 2.03 s into the recording, while passing runs start it anywhere from 0.7 s to 1.3 s.
- Meanwhile Godot's audio thread can't write, so the game stops mixing (`AudioServer.GetTimeToNextMix()` was -1.29 s when the driver played the beep in a failing run, positive in passing ones), but the game's clock runs on. The driver scene times each step on the game's clock from the moment it asked for the sound, so it plays the click 2.2 s after asking for the beep, while the beep, started late, is still sounding: the click cuts the third tone short and follows it with no gap, and tone_check hears three sounds.

## Requirements

- R1. `make audio` passes every time the sound path works, however late the sound server starts playing the game's audio and however busy the machine is: each sound in the test sequence starts only after the one before it has finished playing, with the sequence's quiet after it, and the recording holds every sound in full.
- R2. `make audio` still fails when nothing is played: its self-test (the driver scene with `--silent`) fails tone_check.
- R3. `make audio` never hangs: when the sound server stops taking the game's audio, or Godot stops responding, it fails within a time limit, with a message saying what it waited for.

## Acceptance criteria

- AC1 (R1): `tools/tests/audio_repeat.sh 20` (`make audio`'s test, 20 times in a row, through `~/.local/bin/heavy`) fails on main at `677b58d` with at least one run failing as bug.md shows; after the fix it passes all 20, on an idle laptop and again while another heavy run (`make test`) loads it, and 20 runs in CI pass too. In every passing run tone_check finds the beep's tones and the click as separate sounds, in order, each as long as it should be (within the sequence's tolerance), so none was cut short or overlapped by the next. tone_check does not measure how long the quiet between two sounds lasts, only that there is one.
- AC2 (R2): in each run of AC1 after the fix, the silent self-test fails tone_check (`audio_test.sh` itself fails a run whose self-test passes), and `tools/tests/audio_repeat.sh` reports it per run.
- AC3 (R3): in each run of `tools/tests/audio_test.sh`, with the null sink suspended before the first sound, and again during the beep, the driver exits with its stalled code and says what it waited for; a stand-in Godot that ignores TERM is stopped at the backstop's limit with a message, and leaves no Godot, Xvfb or parec running.
