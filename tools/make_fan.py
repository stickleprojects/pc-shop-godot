#!/usr/bin/env python3
"""Synthesise the case fan's whirr as src/Game/assets/sounds/fan.wav, with the Python standard library only.

    tools/make_fan.py            # write src/Game/assets/sounds/fan.wav
    tools/make_fan.py OUT.wav    # write it somewhere else

The whirr is a low hum (a base frequency and its second harmonic) plus soft, low-passed noise, mono, 16-bit,
44.1 kHz, 2 s. It is loop-aligned: every hum frequency is a whole number of cycles in the length, and the noise
is filtered round the loop (two passes, the second kept), so the last samples lead into the first with no click
when the game repeats it. It comes from a fixed seed, so a run always makes the same file, and nothing is sampled
from, or modelled on, a recording. Its RMS is set so that the beep (about 8100) is about 15 dB louder.
"""

from __future__ import annotations

import math
import random
import struct
import sys
import wave
from pathlib import Path

RATE = 44100
SECONDS = 2
LENGTH = RATE * SECONDS
HUM_CYCLES = (240, 480)  # whole cycles in the loop: 120 Hz and 240 Hz
HUM_LEVELS = (1.0, 0.4)  # relative levels of the two hum components
NOISE_SHARE = 0.5  # the noise's share of the whirr's power
NOISE_SMOOTHING = 0.08  # one-pole low-pass coefficient: a soft, airy noise, not a hiss
SEED = 1215
# Chosen by Kieron, 15 Dec 2026: he could hear the first level (RMS 500) only at full volume, so this is three times louder, about 15 dB
# under the beep's 8106: the beep still stands clear of it (ToneCheck.BeepOverWhirrDecibels).
TARGET_RMS = 1500
ROOT = Path(__file__).resolve().parent.parent
DEFAULT_OUT = ROOT / "src" / "Game" / "assets" / "sounds" / "fan.wav"


def _rms(values: list[float]) -> float:
    return math.sqrt(sum(v * v for v in values) / len(values))


def hum() -> list[float]:
    return [
        sum(level * math.sin(2 * math.pi * cycles * i / LENGTH) for cycles, level in zip(HUM_CYCLES, HUM_LEVELS))
        for i in range(LENGTH)
    ]


def noise() -> list[float]:
    rng = random.Random(SEED)
    white = [rng.uniform(-1, 1) for _ in range(LENGTH)]
    state = 0.0
    out = [0.0] * LENGTH
    for _ in range(2):  # the second pass starts from the first one's end, so the loop is closed
        for i in range(LENGTH):
            state += NOISE_SMOOTHING * (white[i] - state)
            out[i] = state
    return out


def whirr() -> list[int]:
    """The whirr as signed 16-bit samples."""
    tone, soft = hum(), noise()
    tone_rms, soft_rms = _rms(tone), _rms(soft)
    tone = [v / tone_rms for v in tone]
    soft = [v / soft_rms for v in soft]
    mixed = [math.sqrt(1 - NOISE_SHARE) * t + math.sqrt(NOISE_SHARE) * s for t, s in zip(tone, soft)]
    scale = TARGET_RMS / _rms(mixed)
    return [round(v * scale) for v in mixed]


def write(path: Path) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    with wave.open(str(path), "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(RATE)
        f.writeframes(struct.pack(f"<{LENGTH}h", *whirr()))


if __name__ == "__main__":
    if len(sys.argv) > 2:
        sys.exit("usage: tools/make_fan.py [OUT.wav]")
    out = Path(sys.argv[1]) if len(sys.argv) == 2 else DEFAULT_OUT
    write(out)
    print("make_fan:", out)
