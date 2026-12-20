#!/usr/bin/env python3
"""Synthesise the POST beep's tone as src/Game/assets/sounds/beep_tone.wav, with the Python standard library only.

    tools/make_beep.py            # write src/Game/assets/sounds/beep_tone.wav
    tools/make_beep.py OUT.wav    # write it somewhere else

The tone is one short, square-ish beep: the first, third and fifth harmonics of a base frequency
(a square wave with its top end rounded off), mono, 16-bit, 44.1 kHz. It is loop-aligned: the base
frequency divides the sample rate into a whole number of samples per cycle, and the length is a whole
number of cycles, so the first and last samples join with no click when the game repeats it to make a
long or a short beep. Nothing is sampled from, or modelled on, a recording, and a run always makes the
same file.
"""

from __future__ import annotations

import math
import struct
import sys
import wave
from pathlib import Path

RATE = 44100
SAMPLES_PER_CYCLE = 49  # 44100 / 49 = 900 Hz, an exact division, so every cycle is the same
CYCLES = 90  # 90 cycles at 900 Hz: 100 ms
HARMONICS = ((1, 1.0), (3, 1 / 3), (5, 1 / 5))  # (multiple of the base, relative level)
PEAK = 0.5  # of full scale: a beep is loud enough without being harsh
ROOT = Path(__file__).resolve().parent.parent
DEFAULT_OUT = ROOT / "src" / "Game" / "assets" / "sounds" / "beep_tone.wav"


def tone() -> list[int]:
    """The tone as signed 16-bit samples."""
    norm = sum(level for _, level in HARMONICS)
    out = []
    for i in range(SAMPLES_PER_CYCLE * CYCLES):
        phase = 2 * math.pi * (i % SAMPLES_PER_CYCLE) / SAMPLES_PER_CYCLE
        value = sum(level * math.sin(multiple * phase) for multiple, level in HARMONICS) / norm
        out.append(round(PEAK * 32767 * value))
    return out


def write(path: Path) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    with wave.open(str(path), "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(RATE)
        f.writeframes(struct.pack(f"<{SAMPLES_PER_CYCLE * CYCLES}h", *tone()))


if __name__ == "__main__":
    if len(sys.argv) > 2:
        sys.exit("usage: tools/make_beep.py [OUT.wav]")
    out = Path(sys.argv[1]) if len(sys.argv) == 2 else DEFAULT_OUT
    write(out)
    print("make_beep:", out)
