# Floppy drive fd35

A 3.5-inch floppy drive, 1440 KB (1.44 MB). Our own drawing (`build.py`), no brand. It stands in a `slot.bay_35` drive bay (it fits `drive-3.5`), with its bezel in front of the body; its `kilobytes` fact is what the start-up text's floppy line prints.

## Sizes (source)

- Body 101.6 mm (4.00 in) wide, 25.4 mm (1.00 in) high, 145 mm (5.71 in) deep without its front bezel: TEAC, *FD-235HF-C929/C940/C991 Micro Floppy Disk Drive Specification*, Rev. A, Table 3-1 (physical specification), https://hxc2001.com/download/datasheet/floppy/thirdparty/Teac/FD-235HF-C9xx.pdf. Drawn at exactly those sizes.
- The bezel stands 9 mm in front of the body (our own choice).
- A 3.5-inch drive is 4 in (101.6 mm) wide: Wikipedia, *Drive bay*, https://en.wikipedia.org/wiki/Drive_bay.
- 1440 KB: a high-density 3.5-inch disk holds 1.44 MB: Wikipedia, *Floppy disk*, https://en.wikipedia.org/wiki/Floppy_disk.
- Power: see `part.json` (the same TEAC specification, Table 7.1-1).

## What makes it recognisable (stereotype)

A 3.5-inch floppy drive is a low, flat box whose front is a small bezel with a wide, thin disk slot, a small eject button beside it and an activity LED (source: the TEAC specification above, which lists a front bezel with an eject button and an LED indicator; Wikipedia, *Floppy disk drive*, https://en.wikipedia.org/wiki/Floppy_disk_drive, "Insertion and ejection", which describes the eject button). The features drawn:

1. A grey front bezel the whole width of the drive (4 in) and only 1 in high.
2. A wide, thin, black disk slot in the upper half of the bezel, in a darker lip.
3. A small pale eject button at the lower right of the bezel, standing out of it.
4. A small bright green activity LED at the lower left.
5. A flat steel body behind it, with a circuit board over its rear half on the lid.
6. At the rear, a dark 34-pin header with gold pins and the small 4-pin power plug.

The check on pictures (the front view too) is in `changes/0026-real-inside/ac27/floppy_drive/`.

## Recognisable features

Each feature of the part that makes it recognisable, with the views that show it (`view_N`, as in `tools/part_views.json`), or the words "not visible to the player" (such a feature does not count towards recognition).

1. A grey front bezel the whole width of the drive (4 in) and only 1 in high (view_1, view_3)
2. A wide, thin, black disk slot in the upper half of the bezel, in a darker lip (view_1, view_3)
3. A small pale eject button at the lower right of the bezel, standing out of it (view_1, view_3)
4. A small bright green activity LED at the lower left (view_1, view_3)
5. A flat steel body behind it, with a circuit board over its rear half on the lid (view_2, view_4)
6. At the rear, a dark 34-pin header with gold pins and the small 4-pin power plug (view_2)

## Credits

Made for this project: our own drawing (`build.py`), no brand, no outside model or texture. The sizes and figures above name their sources.
