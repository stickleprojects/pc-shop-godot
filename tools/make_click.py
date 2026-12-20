#!/usr/bin/env python3
"""Synthesise candidate clicks for the locked cover (R13, R19), with the Python standard library only.

Every candidate is a short, dry tick, mono, 16-bit, 44.1 kHz, well under a second. The script writes
them all to a folder that git ignores (default reports/click_candidates/) so they can be played and
compared, and installs the chosen one as src/Game/assets/sounds/click.wav:

    tools/make_click.py                  # write the candidates, install the default pick
    tools/make_click.py --pick latch     # write the candidates, install "latch" instead
    tools/make_click.py --list           # list the candidate names

Nothing here is sampled from, or modelled on, a recording: each sound is a few decaying sine
partials and a burst of noise from a fixed seed, so a run always makes the same files.
"""

from __future__ import annotations

import argparse
import math
import random
import struct
import wave
from pathlib import Path

RATE = 44100
ROOT = Path(__file__).resolve().parent.parent
DEFAULT_PICK = "tick"
MAX_SECONDS = 1.0


def _silence(seconds: float) -> list[float]:
    return [0.0] * int(RATE * seconds)


def _noise_burst(seconds: float, decay: float, rng: random.Random, highpass: float = 0.6) -> list[float]:
    """Noise with its low end taken out (a running difference), dying away quickly."""
    n = int(RATE * seconds)
    out = []
    last = 0.0
    for i in range(n):
        x = rng.uniform(-1, 1)
        y = x - highpass * last
        last = x
        out.append(y * math.exp(-i / (RATE * decay)))
    return out


def _partials(seconds: float, parts: list[tuple[float, float, float]]) -> list[float]:
    """Decaying sines: (frequency in Hz, amplitude, decay time constant in seconds)."""
    n = int(RATE * seconds)
    out = [0.0] * n
    for freq, amp, decay in parts:
        for i in range(n):
            t = i / RATE
            out[i] += amp * math.sin(2 * math.pi * freq * t) * math.exp(-t / decay)
    return out


def _mix(*tracks: list[float]) -> list[float]:
    n = max(len(t) for t in tracks)
    return [sum(t[i] if i < len(t) else 0.0 for t in tracks) for i in range(n)]


def _delay(track: list[float], seconds: float) -> list[float]:
    return _silence(seconds) + track


def _normalise(track: list[float], peak: float = 0.8) -> list[float]:
    top = max(abs(x) for x in track) or 1.0
    # a 2 ms fade in and a short fade out, so neither end clicks by accident
    n = len(track)
    fade_in, fade_out = int(RATE * 0.0005), int(RATE * 0.01)
    out = []
    for i, x in enumerate(track):
        gain = peak / top
        if i < fade_in:
            gain *= i / fade_in
        if i > n - fade_out:
            gain *= (n - i) / fade_out
        out.append(x * gain)
    return out


def candidates() -> dict[str, list[float]]:
    """The candidates by name, each normalised."""
    rng = random.Random(1991)
    found: dict[str, list[float]] = {}
    # tick: a sharp noise transient, a plastic body near 1.8 kHz and a small metal ring (inharmonic partials).
    found["tick"] = _mix(
        _noise_burst(0.012, 0.0025, rng),
        _partials(0.09, [(1800, 0.5, 0.012), (2650, 0.25, 0.008)]),
        _partials(0.12, [(4310, 0.18, 0.018), (6170, 0.1, 0.012)]),
    )
    # plastic: a lower, rounder knock, like a thumb on a case panel.
    found["plastic"] = _mix(
        _noise_burst(0.01, 0.002, rng, 0.4),
        _partials(0.1, [(950, 0.7, 0.014), (1480, 0.3, 0.009)]),
    )
    # metal: a thin high tick that rings a little longer.
    found["metal"] = _mix(
        _noise_burst(0.006, 0.0015, rng, 0.8),
        _partials(0.18, [(3120, 0.4, 0.03), (4870, 0.3, 0.02), (7340, 0.15, 0.012)]),
    )
    # latch: two ticks 38 ms apart, a catch and its release.
    first = _mix(_noise_burst(0.008, 0.002, rng), _partials(0.06, [(2200, 0.5, 0.009)]))
    second = _mix(_noise_burst(0.008, 0.0015, rng, 0.7), _partials(0.08, [(3300, 0.4, 0.01), (1500, 0.3, 0.01)]))
    found["latch"] = _mix(first, _delay([0.8 * x for x in second], 0.038))
    # thock: a short dull knock with a hint of ring.
    found["thock"] = _mix(
        _noise_burst(0.015, 0.004, rng, 0.2),
        _partials(0.14, [(420, 0.8, 0.03), (880, 0.25, 0.02), (3600, 0.1, 0.01)]),
    )
    return {name: _normalise(track) for name, track in found.items()}


def write_wav(path: Path, track: list[float]) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    with wave.open(str(path), "wb") as out:
        out.setnchannels(1)
        out.setsampwidth(2)
        out.setframerate(RATE)
        out.writeframes(b"".join(struct.pack("<h", int(max(-1, min(1, x)) * 32767)) for x in track))


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--pick", default=DEFAULT_PICK, help="the candidate to install (default: %(default)s)")
    parser.add_argument("--out", default=str(ROOT / "reports" / "click_candidates"), help="where the candidates go")
    parser.add_argument("--install", default=str(ROOT / "src" / "Game" / "assets" / "sounds" / "click.wav"), help="the installed file")
    parser.add_argument("--list", action="store_true", help="only list the candidate names")
    args = parser.parse_args()

    made = candidates()
    if args.list:
        print("\n".join(made))
        return
    if args.pick not in made:
        raise SystemExit(f"make_click: no candidate '{args.pick}'; choose from {', '.join(made)}")
    for name, track in made.items():
        assert len(track) / RATE < MAX_SECONDS, name
        write_wav(Path(args.out) / f"{name}.wav", track)
        print(f"make_click: {name}: {len(track) / RATE * 1000:.0f} ms")
    write_wav(Path(args.install), made[args.pick])
    print(f"make_click: installed '{args.pick}' as {args.install}")


if __name__ == "__main__":
    main()
