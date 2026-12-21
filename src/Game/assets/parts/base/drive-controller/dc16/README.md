# Drive controller card dc16

A short 16-bit ISA card that runs the floppy drive and the hard disk: a green board with a 40-pin hard disk header, a 34-pin floppy header, a square controller chip and its support chips, jumper blocks, gold edge fingers and a steel bracket. Our own drawing (`build.py`), no brand. It fits an `isa` socket (the board's `slot.isa.3` in the first job). It can be taken out (change 0036): its bracket carries the point `screw.bracket`, 0.080 m up, where the bracket screw sits.

## Sizes (source)

- An ISA card is at most 4.20 in by 13.12 in including its edge connector, 0.062 in (1.6 mm) thick: Intel, *ISA Bus Specification and Application Notes*, 12 September 1989, section 12.1, https://people.osmocom.org/laforge/tmp/Intel_ISA_Spec2.01_Sep89.pdf. The card is drawn 0.085 m (3.3 in) high and 0.165 m (6.5 in) long, 1.6 mm thick; its bracket is one slot (0.8 in = 20.3 mm, section 12.2 of the same document) wide, drawn 0.019 m.
- The 40-pin (hard disk) and 34-pin (floppy disk) cable headers have two rows of pins at 0.1 in pitch: Wikipedia, *Parallel ATA*, https://en.wikipedia.org/wiki/Parallel_ATA, and *Floppy disk drive interface*, https://en.wikipedia.org/wiki/Floppy_disk_drive#Floppy_disk_drive_interface.
- Power: no figure. No period data sheet for a card of this kind with its supply current was found (the SIIG *EIDE Master ISA* manual of 1995, https://ftp.mirrorservice.org/sites/www.bitsavers.org/pdf/siig/SIIG_CI-1050/03-0193A_CI-1050_Manual_199505.pdf, has none), so `part.json` has no `power` field (the field is optional).

## What makes it recognisable (stereotype)

A drive controller (multi-I/O) card is a short expansion card with a steel bracket at one end and the two ribbon-cable headers for the drives on its board: a wide 40-pin header for the hard disk and a 34-pin one for the floppy drive, a square controller chip, a few smaller chips and rows of jumper pins (source: Wikipedia, *Parallel ATA* and *Floppy disk drive interface*, URLs above; the SIIG manual above shows the board with its cable headers and jumpers). It has no large graphics chip and no video connector. The features drawn:

1. A short green board with two runs of gold edge fingers on its lower edge.
2. A steel bracket at one end, one slot wide, plain (no connector).
3. A long dark 40-pin header with two rows of gold pins.
4. A shorter dark 34-pin header below it.
5. A square black controller chip with a pale pin-1 dot, and two long black chips.
6. Three small jumper blocks with pale caps.
7. Blue capacitors and a small steel crystal can.

The check on pictures is in `changes/0026-real-inside/ac27/drive_controller/`.

## Recognisable features

Each feature of the part that makes it recognisable, with the views that show it (`view_N`, as in `tools/part_views.json`), or the words "not visible to the player" (such a feature does not count towards recognition).

1. A short green board with two runs of gold edge fingers on its lower edge (view_1, view_2, view_3, view_4)
2. A steel bracket at one end, one slot wide, plain (no connector) (view_1, view_2, view_4)
3. A long dark 40-pin header with two rows of gold pins (view_1, view_3, view_4)
4. A shorter dark 34-pin header below it (view_1, view_2, view_3, view_4)
5. A square black controller chip with a pale pin-1 dot, and two long black chips (view_1, view_3)
6. Three small jumper blocks with pale caps (view_3, view_4)
7. Blue capacitors and a small steel crystal can (view_3, view_4)

Rear or connector end: no features there.

## Credits

Made for this project: our own drawing (`build.py`), no brand, no outside model or texture. The sizes and figures above name their sources.
