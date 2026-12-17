# Asset licences

The code in this repository is under the MIT licence (`LICENSE` at the root). The assets are not.

## Our own assets: CC BY-NC 4.0

Made for PC Shop and licensed under [Creative Commons Attribution-NonCommercial 4.0 International](https://creativecommons.org/licenses/by-nc/4.0/) (CC BY-NC 4.0), © 2026 Kieron Wray:

- `assets/props/`: the props (bench, monitor, parts box, power cable, screw): the drawing of each (`build.py`), the exported `.glb` models and their textures.
- `assets/parts/`: the machine parts that have their own folder (`build.py`, `part.json` and the exported `model.glb`), drawn by us. The power figures in a `part.json` are facts (amperes on a rail), not text or art, taken from period manuals and data sheets; each is recorded in the file with its source (title, place in it and, where there is one, URL), and none of their text or drawings is copied.
- `assets/palette/`: the palette and its lookup texture.
- `assets/sounds/click.wav`, synthesised by `tools/make_click.py`.
- `assets/sounds/beep_tone.wav`, synthesised by `tools/make_beep.py`.
- `assets/sounds/fan.wav`, synthesised by `tools/make_fan.py`.

You may share and adapt them for non-commercial purposes, with credit ("PC Shop by Kieron Wray") and a link to the licence. The scripts that generate some of them (`tools/`) are code, under MIT.

## Third-party assets: their own licences

- `assets/fonts/`: the label font is a bitmap of Terminus Font by Dimitar Toshkov Zhekov, under the SIL Open Font License 1.1. The licence text and provenance are in `assets/fonts/OFL.txt` and `assets/fonts/README.md`.

A sourced asset added later is recorded beside it with its source URL, author and licence (README, *Content pipeline*), and listed here.
