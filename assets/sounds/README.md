# Sounds

## click.wav (the locked cover's click)

- **Made for this project, not sourced.** It was synthesised by Claude (an AI assistant, working for
  Kieron) with `tools/make_click.py`, using only the Python standard library: a short burst of
  noise from a fixed seed plus a few decaying sine partials (a plastic body near 1.8 kHz and a small
  metal ring). Running `tools/make_click.py` again makes the same file.
- It is **not from an existing game**, and it is not sampled from or modelled on any recording.
- 44.1 kHz, mono, 16-bit, 120 ms.
- **A placeholder.** `tools/make_click.py` writes five candidates (`tick`, `plastic`, `metal`, `latch`,
  `thock`) to `reports/click_candidates/` (git-ignored) to listen to; `tools/make_click.py --pick <name>`
  installs another one here. The product owner chooses the final click by ear, and may replace it with a
  sound sourced from the internet under a licence that allows its use in the game, recording its source
  URL, author and licence in this file.
