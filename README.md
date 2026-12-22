# PC Shop (working title)

A PC repair and build shop game, set in the 1980s and 1990s. Customers bring in broken machines and orders for new ones. You open the case, find the fault with real diagnostic tools, swap or fix parts, set the jumpers, close it up and hand it back. All of it is done hands-on in 3D.

It's an original game in the PC-building genre. Its name, parts, brands, characters and art are our own.

![Concept: the 640×480 retro look, with the case lit and outlined, a hover label naming the expansion slot covers, the tool bar and the screw tray](docs/concept.png)

*A concept of the target look: drawn by hand as a goal, not a screenshot of the game.*

> **Status: the first customer is playable.** The game starts at a job ticket. Accept it and a broken 386 AT and its monitor appear on the bench. Power on: the monitor stays blank and the machine beeps its video fault code. Take the cover off, undo the video card's bracket screw, pull the dead card into the bin, buy a working one, fit it, screw it in, power on to see the POST screen and hear one short beep, and hand the machine back for the money. All of it is the mouse, in 3D, and every value in it is data ([docs/shop-data.md](docs/shop-data.md)). With the cover off you can see the whole inside, each part its own model: the motherboard with its CPU, four memory modules, the graphics card and the drive controller card, the power supply and its fan, the drive cage with the hard disk in it, and the floppy drive; they are for looking at, not yet for taking out. The start-up text counts the memory from the modules (4096 KB) and has a floppy line. You can pick up a loose card, turn it round and look at it closely (see [Hands-on 3D](#hands-on-3d)). Not yet: the rest of the inside of the case, diagnostic tools, more jobs, deadlines, damage and reputation. The frame-rate check (`make fps`) is run by hand on a machine with a GPU, and the final cover click is picked by ear (see [Re-picking the click](#re-picking-the-click)). Work goes through the claude-sdlc pipeline (see [Development process](#development-process)).

## What we want

### Every part recognisable at a glance

A repair game rests on the player knowing what they're looking at. Every part should read as what it is without a label: the expansion slot covers, the drive bays, the power supply's fan and vents, the screws, the cover, and once it's open, the drive cage, the power supply, the motherboard and the cards. Light, shadow, texture and outlines do that work, not a high resolution.

### A deliberately retro look

The game should feel like its era while staying easy to read:

- **640×480 internal resolution.** The 3D scene is drawn at 640×480 and scaled up crisp to the window, by any factor, with no blur. The picture keeps its 4:3 shape, with black bars where the window is another shape. Text and labels must stay readable at that resolution.
- **A rich but limited palette.** Colour is held to a limited palette or posterised, so the picture looks like a 1990s SVGA game. Both are built behind one project setting, `pc_shop/look/colour_mode`: `palette` (every colour snapped to the 256-colour table in `src/Game/assets/palette/palette.gpl`: greys, three ramps in the hues of the bench, case and backdrop, and a 12-hue wheel) or `posterise` (each channel cut to `pc_shop/look/posterise_levels` levels, 12 by default: fewer levels shift the hue of pale colours). The default is `palette` for now; the product owner chooses from the comparison frames `make frames` writes to `reports/frames/` (`closed_case_palette.png` and `closed_case_posterise.png`).
- **Real lighting and shadows.** A fixed key light and a fill. The case casts a shadow on the bench, and parts shadow each other.
- **Textured models.** Vents, screws, labels, slot covers, connectors and chips are modelled or painted in, not left as flat-coloured boxes.
- **Black edge outlines** on parts, so each object's shape reads clearly against the others. They're drawn on still frames, and may be skipped while the view is being dragged.
- **Hover labels.** The part under the pointer is highlighted and named: a part by the `name` in its `part.json`, a prop by the label in its model ("Expansion slot covers", "Blank 5.25-inch cover", "Power supply", "Power supply fan", "Drive cage", "Hard disk", "Floppy drive", "CPU", "Memory module").

### Smooth and hands-on

- **Free rotation everywhere:** the closed case, the open machine and a part held in your hand all turn smoothly with the mouse.
- **60 fps or better** on an ordinary desktop PC with a GPU, at the window sizes the game supports. Speed is a check, not the design constraint.
- **Targets:** Linux and Windows desktop.

## Gameplay

### The shop loop

1. **Job board:** customers walk in with a job: "won't boot", "too slow for this new game", "build me a 486 for £1,200". Each has a deadline and a budget.
2. **Inspect:** put the machine on the bench, turn it around, open the case.
3. **Diagnose:** plug in tools and measure (see below).
4. **Fix or build:** remove screws, pull cards, reseat RAM, set jumpers and DIP switches, swap parts from stock or order them in.
5. **Test:** power it on, watch the POST and boot, run the diagnostic floppy.
6. **Hand back:** get paid and earn reputation. Mistakes come back as complaints.

Money and reputation unlock better tools, more bench space and later eras.

**Modes:** the career comes first. Finishing the first era unlocks a **sandbox bench**: any parts, no customers, no clock.

### The first job (what is playable now)

The game starts at the **job ticket** (top left): the customer, the machine ("386 AT (1989)"), the complaint ("won't show a picture") and what it pays. There is no counter or walk-in scene. The player has **money** (top middle, £50 at the start), a **stock panel** (bottom left) and a **bin** (bottom right).

**At the start** the view is zoomed out so that the whole **parts box** is in the picture, clear of every panel. The box's front is lettered PARTS (our own lettering, made in Blender), and hovering it says "Parts box".

1. **Accept** the ticket. The machine and its monitor appear on the bench, with a dead ISA VGA card fitted. The card is visibly burnt. The view then eases in over 1 second to the usual start view, whatever zoom, turn or tilt you had before, and the power LED and the monitor's light can be read there. Zoom, turn or tilt during the move and it stops where it is: the view stays yours.
2. **Power on** by clicking the big red rocker on the case, with the hand or the screwdriver. The machine needs mains: the job says whether its cable is in (the first job's is, with its plug in the back of the machine). With the hand, click the plug to pull it out and click the coiled cable on the bench to put it back. With the cable out the switch does nothing; pulling it out while the machine is on switches it off (the screen blanks, the LED and fan stop), and putting it back starts nothing until you press the switch again. In a job that starts plugged in, a pulled cable also goes back by itself once every screw of the chassis is back in, the card's bracket screw included. The machine starts up first: the LED and the fan come on at once, the monitor's light is amber, and after a short **start-up delay** (1 second for the 386 AT, set in the data) the power-on checks run, in a fixed order (power, processor, memory, video, then the hard disk the machine starts from). The dead card then gives a blank monitor and the video beep code (one long, two short). Power off with another click; switching off during the delay cancels it (no checks, no beep), and switching on again starts a full delay. The delay does not count as a boot: handing the machine back during the first delay, before the checks have booted it, is refused (the customer says it still doesn't work, and the ticket crosses the picture and the boot), while a machine that already booted since it was last changed can still be handed back. The power shows three ways: the case's **power LED** (green while the power is on), a quiet **fan whirr** while the power is on (louder with the cover off, see below), and the **monitor's light** (amber while the screen has no picture, green while it has one). The dead card therefore gives a lit LED, a whirr and an amber light, with a blank screen. Hover the LED and it reads "Power LED", the lamp "Monitor light". The case also has a hard disk LED ("Hard disk LED"); it flickers while the machine starts from its hard disk (from the disk line of the POST screen until the prompt) and is dark otherwise: with the dead card, with no card and with the power off.
3. **Open the case.** With the screwdriver, undo the five cover screws and drag the cover off (see below). The card's bracket screw is reachable only with the cover off.
4. **Take the card out.** Undo the card's bracket screw into the tray. With the hand, drag the card up and out and let it go over the **parts box** (the open box on the right of the bench, beside the bought card's rest place) or on the bin. Let go anywhere else and a card from the slot goes to the box too. As soon as the card lands in the box, the **close view** opens on it by itself, so you can look it over (see *Hands-on 3D*); a click on the background, or Esc, puts it down in the box and closes the view. The parts box takes any number of removed parts and shows them lying in it; a part in it can be dragged out again, to the slot or the bin. A card can be neither pulled nor fitted while the power is on.
5. **Buy a working card.** **Take** on the stock panel costs the card's price (£45, so the money goes 50 to 5) and puts a working card on the bench's one rest place, where it lies alone (a removed card goes to the parts box, never there). It is clean, not burnt. With the hand, click it to pick it up and look at it closely.
6. **Fit it.** Drag the card from the rest place to the ISA slot, then do its bracket screw up with the screwdriver. A card that is seated but not screwed in still boots (and shows its picture), but "Parts secure" on the ticket stays crossed, so handing back with the screw left out is refused with the customer's "forgotten or broken" reply, not "still doesn't work".
7. **Power on.** After the start-up delay the monitor counts the memory, lists the BIOS lines, shows the `C:\>` prompt, and the machine gives one short beep.
8. **Close up, then hand back.** Put the cover back and do the five cover screws up from the tray (see below), then press **Hand back** on the ticket. The ticket lists what counts as done: "Shows a picture", "Boots, no faults", "Parts secure", "Cover back on" and "5 cover screws in", each with a mark beside it (an empty box at first). Every press of Hand back checks every one of them afresh, and the job pays only when all are met (£120, so the money goes 5 to 125) and the ticket reads Closed with every line ticked. Otherwise nothing is paid and the ticket stays open: every line gets a green tick (met) or a red cross (not met), and the customer says something on the message line, picked at random from the data and never the same twice running. They say that it still doesn't work when the picture, the boot or the card is missing (that wins when both apply), and that something was left undone when only the cover or a screw is missing. The reply never says which: the crosses do. The marks change only at a press, so fixing something shows nothing until the next press, and a screw taken out again loses its tick at the next press. A ticket is handed back once.

Whenever a rule stops an action (the cover is on, the power is on, a tool is in hand, the screw is still in, not enough money) nothing changes and the **message line** (bottom middle) says why, for a few seconds.

**Sound and captions.** Every sound has a caption, shown on a strip like a closed caption ("Beep: 1 long, 2 short", "Click"). The fan's whirr is the one sound with no caption: it is ambience that runs while the power is on, not an event, so it has no caption and no `[sound]` log line; the case LED shows the power without any sound. The whirr stops while the game is paused (Esc), and so do the start-up delay and the checks, which carry on from where they were. How loud the fan is comes from the data: each fan model has a volume (its level with the cover off, here 2.5 dB above `fan.wav`) and each case model a noise reduction (taken off while the cover is on, here 4.5 dB, so the cover-on level is 2 dB below `fan.wav`); Kieron chose these by ear. The fan gets louder as soon as the cover starts to slide off and quieter again only when it is fully on, and the whirr never restarts when it changes. The beep stays at least 12 dB above the fan either way. Captions are on by default and switch off in the pause menu (Esc). Every sound is also logged as `[sound] <id>: <caption>`, whatever the audio device is doing, so tests do not depend on hearing anything.

**The first job is data.** The customer, the machine, the money, the card's price, the start-up delay, the fan and case models, the success criteria and their words, what the customer says to an unfinished hand back, the beep codes and tone lengths, the POST text and every caption live in `src/Game/data/first_job.json`, not in the code; `docs/shop-data.md` describes each key. The machine's parts are named, not described: a drive names its part (`base/hard-disk/hd40`) and the slot of the case it goes in, and the part's own `part.json` gives its facts. The project setting `pc_shop/shop/data_path` names the file to read (tests point it at their own fixtures). The POST text and the monitor are our own: no real BIOS vendor's name appears.

**Parts have a hidden id (change 0036, in progress).** Every part that can be taken out is its own unit: two cards of one model are two parts, each keeping its faults wherever it goes, and the player sees a part by its kind and place ("the graphics card in slot 1"), never by its id. The machine came with two cards, the dead graphics card and the drive controller card, and each has a bracket screw held by the chassis. A machine handed back with either card missing, or its screw undone, is "left undone". The start-up text shows a line for the drive controller card ("Drive controller ... found"), which is missing while the card is out. Taking the cards out with the mouse works; the drive cage, the hard disk in it and the floppy drive are held by two screws each (the part's `screws` in its `part.json`, docs/model-data.md) and come out the same way once the screws are out: the cage can go with its disk in it, or the disk first. A drive or the cage that is missing or loose leaves "Parts secure" crossed, and a missing drive drops its line from the start-up text. A part's turn in the hand view is kept for it while it is carried or in the box; a part fitted in a slot is always drawn as that slot draws it. The power supply (4 screws), the motherboard (6 screws) and the case follow the same rules in the rules of the game's core: the supply comes out once its screws are out; the board is in the way of, and so held by, every other part still fitted (cards, cage, drives, supply) and then by its screws; the case comes off the desk only when it is empty. The empty desk is a place for a case: nothing fits before the case is back on it ("there is no case on the desk"), and the machine can then be rebuilt from the bin in any valid order by choosing each part's slot. A machine with no power supply is dead, one with no board has no picture, and the CPU, the memory and the fan stay on their parent ("that part stays where it is fitted"). A job file may start taken apart (`machine.startsApart`: the desk empty, every part in the bin, every screw out). The bin's list rows name a part by its kind and where it came from ("hard disk (was in drive 35 of bay 525 upper)") with one counted row for the loose screws. The mouse lifts the supply, the board and the case too (the screwdriver for their screws, then the hand): the supply and board draw their screws (`screw.fix.NN` points in their models), each part comes up to the parts box as its own model (a board or a case larger than the box is drawn shrunk to fit it), and goes back by being dropped near its slot (the case near its place on the bench). The board and the case fill the view, and a left-drag on them also turns the case, so they lift only with a longer pull up (four times a click's wobble) and a shorter one stays a turn; a refused lift shows its reason (screws in, parts in the way, power on) and goes back to turning. **The bin's list (R16, R17):** the parts box's contents are also a list panel on the left under the ticket, "Parts bin", shown only while the bin holds something: one row for each part ("hard disk (was in drive 35 of bay 525 upper)") and one counted row for the loose screws. It is drawn again only when the bin changes. With the hand, a click on a part's row takes that part up into the hand view, where it turns as any held part does; put it down (a click on the background, or Esc), then drag its model out of the parts box and let it go over the slot you choose. Nothing fits by itself: a slot of another kind, or one that is taken, refuses the part with its reason on the message line, and the part stays in the hand, still following the pointer, and the next click drops it again (on another slot, over the box to put it away): a refused drop never loses a part. A card let go over any ISA connector is drawn there (the model is made the first time a card stands in that connector); a card in a connector the machine had no card in has no bracket screw to undo. The board's and the supply's models in the box and in the hand show the processor, the memory and the fan that stay on them. **Hints and the career's hint level (R19, R20):** how much help a beginner gets is a number from 1 to 10 (10 the most, the default), a field of the career's settings, read for now from `src/Game/data/career_settings.json` (`hintLevel`; a level outside 1 to 10 stops the game at start, naming the key; docs/shop-data.md). Each hint shows only at or above its own lowest level: from level 4 the bin's list is sorted (parts that fit somewhere now first, the rest in the bin's order, the screws last) and greys out the parts that fit nowhere yet (a part is greyed, never made untakeable); from level 6 the slots the part in your hand can go in light up (the edges inside each are drawn in the highlight colour); from level 8 holding the pointer over an empty slot filters the list to the parts that fit it. At level 1 none of these shows. A refusal's reason shows at every level: it is the game saying no, not a hint. Named bands (easy, novice, expert) over the numbers, and a settings screen, come later.

### Eras

Play moves through the eras, and stock and customer demands change with them. **The first release covers 1986–1995**, the AT and 486 years, which have the best jumper, IRQ and power-connector puzzles. The other eras come later:

- **1981–85 (later):** 8088 XT, MFM drives, CGA/Hercules, DIP switches set the memory size.
- **1986–90 (first release):** 286/386 AT, EGA/VGA, IDE arrives, AT power connectors P8/P9.
- **1991–95 (first release):** 486, VLB, early PCI, SIMMs, sound cards, CD-ROMs, IRQ/DMA conflicts.
- **1996–99 (later):** Pentium/K6, ATX power, EDO/SDRAM, AGP.

### Hands-on 3D

- **Turn the machine:** drag with the mouse. A horizontal drag turns only the case, like a turntable about its vertical axis; the camera, bench, backdrop and lights stay still (so the shading changes as it turns). A vertical drag raises or lowers the eye on its arc. Everything on the case (screws, screw holes, the cover while on its rails) turns with it.
- **Pick up a part:** with the hand chosen, click a loose card, on the bench or in the parts box, and it comes up large in the middle of the picture, in front of a softly blurred bench. A card pulled out of its slot into the parts box comes up by itself, with no click. A card still in its slot cannot be picked up: the message line says "it has to come out first".
- **Look at it closely:** drag to turn it any way round, right-drag left or right (or hold `Q` or `E`) to roll it, and use the wheel, `+` and `-` or a right-drag up or down to bring it nearer or further (`Z` brings it back to how it came up), close enough to see a chip's burn. Point at a detail (a chip, the gold contacts, the bracket, the video connector, the maker's sticker) and its name shows, outlined in yellow. The names never say what is wrong: spotting the fault is yours.
- **Put it down:** click on the background, or press Esc, and the card goes back where it was, as it was. While you hold it the buttons and panels are hidden, the bench waits and the machine runs on (a fan keeps whirring).
- **Tools:** choose a tool from the tool bar, then use it on a target: screwdriver (Phillips, flat; Torx for some branded machines), pliers for jumpers, IC puller, anti-static strap (forget it and parts can die).
- **Fixings:** screws have a thread state: loose, tight, or over-tightened (stripped). Cards must be screwed to the bracket, and heat sinks clipped on.
- **Connectors:** cables plug in only one way round, except where the real ones didn't stop you (AT P8/P9, floppy cables): that's a fault you can make.

### The cover and screws (the first piece of gameplay)

- Choose the screwdriver from the tool bar (top left); the pointer turns into a screwdriver. The Hand button next to it puts it away again, and so does a right-click anywhere (a right-drag still zooms). What is highlighted and named under the pointer follows the tool: with the screwdriver, only screws, empty screw holes it can put a screw back into, and the power switch; with the hand, the cover, cards, the bin, the power switch and the case's other labelled parts, but never a screw.
- Hold the left button on a screw for about 1 second to undo it. It visibly turns and backs out while you hold, keeps its progress if you let go early, and drops into the tray (bottom right): it falls from its hole to the tray in about half a second, and the tray's count goes up as it lands. The tray has no limit for now: every screw undone goes in, and any can be done up from it (Kieron, 21 Dec 2026). A card fitted in a connector the machine had no card in gets its bracket screw made on the spot when it is fitted; a spares bin to take such screws from is deferred to a later change.
- The cover won't move while any screw is in: dragging it makes it shake and gives a short click. A drag that starts on the cover is the cover's, so while it is locked it does not turn the view: turn the view by dragging the bench (empty space) instead.
- With all five screws out, drag the cover back along its rails to take it off. Then the lid goes out of the way: the view eases out to the whole-bench zoom, the lid travels off the turntable to its resting place in the background (leaning against the wall behind the bench, to the right, in sight), and the view eases back in to where you had it (each step about half a second; zooming yourself ends the view's ease). In the background the lid is not on the turntable, so turning the case leaves it still, and hovering it names it. To put it back, click it (with the hand; with the screwdriver chosen the message line says "pick the hand to move the cover"): the view eases out, the lid returns beside the case at its slide-off place, lined up with the case as it is turned now, and the view eases back. Then drag it along the rails onto the case and screw it down as before.
- Putting it back works the other way: slide the cover on along the rails, then hold on each empty screw hole to do a screw up from the tray.
- The screw positions come from the model's named points (`screw.M3.01`–`05`), never from code.

**Who owns what** (change 0032, `docs/pc-architecture.md`, *Who owns what*). Each piece of the machine's state has one owner:

| Owner | Holds | Step | Built |
|---|---|---|---|
| The chassis | The cover, the cover screws and the card's bracket screw | 1 | Yes |
| The chassis | The on-switch and the power supply | 2 | Yes |
| The chassis | The hard disks, the floppy drives and the motherboard | 3 | Yes |
| Power supply | The mains inlet, plugged in or not (`machine.mainsPluggedIn` in the job file) | 2 | Yes |
| Motherboard | The CPU and memory sockets, the ISA connectors with the card on each, POST and its start-up delay | 3 | Yes |
| ISA card | Its answer to POST (a drive controller card answers no stage), and whether it looks burnt | 3 | Yes |

The three steps are: the chassis owns the cover and its screws (built); the power supply supplies power, switched from the chassis (built); the motherboard owns the ISA connectors and POST (built). The machine is the facade the game calls and keeps no state of its own that an owner holds: it forwards the board's results and its `Checked` event. The chassis's rules are: the cover is locked while any cover screw is in (the bracket screw does not lock it); the inside is reached only with the cover off; a card whose bracket screw is out is reported as "that's not screwed in" (it still boots, and counts as left undone at a hand back); and there is no power without mains. The screwdriver turns the chassis's own screws, so what you see and what the rules judge cannot differ. The motherboard runs POST once the chassis gives it power, in a fixed order (power, processor, memory, video, drives), asking each card what it makes of each stage. The model asks nothing of the chassis: it may hold no power supply, motherboard, hard disk or fan, and a job whose machine leaves them out loads (a machine with no supply has no power, one with no board has no POST and no picture, one with no hard disk starts from nothing); only the shipped job has them all.

### Controls on the bench

| Input | Does |
|---|---|
| Left-drag sideways | Turns the case |
| Left-drag up and down | Raises or lowers the eye on an arc round the case, from level with the bench (0°) to about 60° over it, always looking at the case. The limits are data on the case's model |
| `+` / `-`, the mouse wheel, right-drag up and down | Zoom in and out, from the whole bench in view to a close look at a part. They work before the job is accepted, during the move in and after it |
| Left button with the screwdriver | Uses it on the screw or empty hole under the pointer (hold to unscrew); a card or the cover pressed with it is refused, and the message line says to pick the hand |
| Right-click (no drag) | Puts the tool in hand down: the hand is chosen. Changes nothing else; Esc does not put the tool down |
| Left-click on the red rocker, with the hand or the screwdriver | Switches the machine on or off |
| Left-click on a loose card, with the hand | Picks it up for a close look (see *Hands-on 3D*). A card still in its slot says it has to come out first |
| Left-drag on a card, with the hand | Past a few pixels up, lifts it (from the slot, the rest place or the parts box); it follows the pointer and lets go over the slot, the bin or the parts box; anywhere else a card from the slot or the box goes to the box and a card from the rest place goes back to it |
| While a card is held: left-drag, `Q` / `E` | The drag turns it every way round; `Q` and `E` roll it for as long as they are held |
| While a card is held: right-drag left and right | Rolls it |
| While a card is held: the mouse wheel, `+` / `-`, right-drag up and down | Bring it nearer or further |
| While a card is held: `Z` | Brings it back to how it came up |
| While a card is held: click on the background, or Esc | Put it down where it was. The Esc that puts it down does not open the menu; the next one does |
| The Hand button, the Screwdriver button | Choose the empty hand or the screwdriver. The pointer is a screwdriver while it is in hand; the Hand button puts it away |
| Left-drag on the cover, with the hand | Shakes it and clicks while any screw is in; with every screw out, slides it along its rails, and past the end sends it to the background. It does not turn the view |
| Click on the cover in the background, with the hand | Brings it back beside the case (drag it onto the rails from there) |
| Esc | Menu (the captions switch) or quit |
| `F3` | Shows or hides the frame rate and frame time in the top right corner (on at the start) |

With the screwdriver chosen, a drag on empty space still turns the view. A drag that starts on the cover or on a screw is theirs, not the view's.

### Cables (change 0038, in progress)

Cables are an advanced feature switched by the hint level (the career's `hintLevel` in `src/Game/data/career_settings.json`, against the threshold in `src/Game/data/cable_settings.json`: below it the machine has cables, at the shipped level 10 it has none and a fitted part counts as connected, as before; to try cables, set `hintLevel` to 4 or less in `career_settings.json`, locally, and do not commit it). The machine has the cables its parts' connectors call for: the P8 and P9 board power leads, a drive power lead (a plug partway along it serves a second drive), the floppy ribbon and the hard disk ribbon (`src/Game/data/cables.json`; connectors in each part's `part.json`, `docs/model-data.md`). A part owns its connectors and answers whether it is plugged in; a cable plugged at one end only gives nothing. The board is fed with the rails its live P8 and P9 carry and passes them to its slots, so a card starves without them while a drive on its own lead still spins; a drive whose lead or ribbon is off is not found at start-up, has its own start-up line, and the machine still starts. A plug goes only in a connector of its own kind.

**The cables in the machine (milestone 3).** At a cable level the cover-off machine shows its cables: each is drawn as a run of boxes along a route the router found round the parts, the walls and the other cables, with a plug block at each end. A route leaves each plug straight along the way it points and runs straight wherever that is clear of the parts and the other cables, not in stair-steps (curved routes are still to come). A ribbon leaves and arrives at every plug flat, its width along the long side of the header, and twists and turns only farther back. The routing runs on one worker thread, so laying a cable never stalls a frame: a straight line shows at once and the route replaces it when it is found (`CableView`, `src/Game/Cables`). With the Cable tool on the tool bar (the plug cursor; the hand and the screwdriver do nothing to a cable, and the tool does nothing to a part, a screw or the cover), a click on a plugged cable removes it whole (it vanishes, and the part it served is no longer connected), and a click on an empty connector brings back the cable that belongs there, plugged in at every end; nothing is held, dropped or left loose (Kieron, 21 Dec 2026). The machine must be off (removing and connecting are refused with the power on); the tool works on any cable wherever it is. A click on an empty connector no cable belongs to says so on the message line. A click on a cable is never the hand view's. A cable under the pointer is highlighted by its own shape (a yellow tint and rim), so nothing beside it lights up. With the Cable tool, hovering an empty connector names it: the part and what plugs in there ("Floppy drive: power", "Hard disk: ribbon", "Board: P8", "Controller card: floppy ribbon"), and the supply's unused outlet reads "Spare drive power"; the words are each connector's `label` in its `part.json`. Cables are drawn only with the cover off. The layout is stable: every cable has its place, laid together with all the others in the machine's fixed order, whether it is plugged in or not, and only the plugged ones are drawn. So removing or connecting a cable moves no other, a removed cable comes back exactly where it was, and the same parts always give the same layout; only fitting or removing a part lays the cables again. When a cable finds no room among the cables laid before it (the supply's four outlets stand a few millimetres apart, so the first lead's room can close the next one's way out), the laying tries other orders until one works; a cable that still has no route stays a straight line and the game logs a warning. The supply end of a power lead is never left loose: it goes and comes with its cable. A part with a cable plugged in does not come out, nor a drive cage with a cabled drive in it: remove its cables with the Cable tool first.


### Diagnostic equipment

| Tool | Use |
|---|---|
| Multimeter | Volts DC on the PSU rails (+5, +12, −5, −12 V); resistance for continuity and shorts |
| Inline current adapter | Fits between a power connector (AT P8/P9 or a drive's 4-pin Molex) and the part. The multimeter reads the current on each rail, so a part drawing too much, or nothing, shows up |
| POST card | An ISA card with a two-digit display that shows the BIOS's POST codes |
| Loopback plugs | Serial and parallel port tests |
| Diagnostic floppy | Our own in-game test program: memory, IRQ and disk tests |
| PSU tester | Comes with the ATX era (later) |

Faults are modelled as an electrical and logical state, not as a script. A dead +12 V rail, a short on a card or a bad SIMM gives consistent readings on every tool. Faults are found the way a 1990 technician would find them, by measuring, swapping and reading POST codes, not by guessing from a menu.

### Damage

On by default: static without the wrist strap, an over-tightened screw, a card forced in, or AT P8/P9 plugged in the wrong way round (which kills the board) all damage parts, and the cost comes out of your pocket. A **forgiving** setting warns you before the mistake instead.

## Content pipeline (Blender)

- **Where assets come from:** each asset (model, texture, sound, font) is either made for the project or sourced from the internet under a licence that allows its use in the game. A sourced asset is committed with its source URL, author and licence recorded beside it. Nothing is taken from an existing game.

- **Every model in a folder of its own, drawn by its own Python, at real-world scale:** a machine part lives in `src/Game/assets/parts/<library>/<kind>/<model>/` (today the hard disk, `base/hard-disk/hd40`, the drive cage, `base/drive-cage/cage525`, the floppy drive, `base/floppy-drive/fd35`, the CPU, `base/cpu/c386`, the memory module, `base/memory/simm1m`, the drive controller card, `base/drive-controller/dc16`, the power supply, `base/power-supply/abc1`, and its fan, `base/fan/f80`, the motherboard, `base/motherboard/mb386`, the graphics card, `base/graphics-card/vga16`, and the case, `base/case/at-desktop`, whose folder also holds its `cover.glb`), with its own `build.py`, `part.json` (its facts, read by the game: `docs/model-data.md`) and `model.glb`, built by `tools/build_parts.sh` (`make models-check` checks them too). The props (bench, monitor, parts box, power cable, screw) have a folder each, `src/Game/assets/props/<name>/`, with a `build.py` and `model.glb` and no `part.json`, since they are not parts. No Blender file is committed: `make blend` (run it through `heavy`) draws every part and prop of the shipped library into `build/models.blend`, one collection each, to look at them together. The case is not in `src/Game/scenes/main.tscn`: the game places it, its cover and every part from the job's tree of named parts. A part's hover name is the `name` in its `part.json`, not the label in its model; a prop, which has no `part.json`, shows its model's label. The folders the game reads parts from are the project setting `pc_shop/shop/parts_paths` (default `res://assets/parts`); a part in two of them is an error. `tests/InEngine/Fixtures/parts/test/` is a second library for the tests (never shipped), and `make models-check` checks it as well as the shipped one. `docs/parts.md` says how to add a part or a library.
- Each folder's `build.py` runs inside Blender and writes its `.glb`. Models are made with the Blender MCP: generic designs with no brands or text. Textures are modelled or painted in Blender too.
- `tools/models/shared.py` holds the drawing code every model shares. `tools/build_parts.sh` runs every `build.py` (`make models-check` rebuilds them and compares each `.glb` byte for byte). The `.glb` files are committed, so building and testing never needs Blender.
- **Named empties mark the points the game uses,** for example `screw.M3.01`, `slot.ISA.03`, `conn.P8`, `jumper.JP4`, `socket.SIMM.0`. The game reads behaviour from these names, so modellers need no code. Godot doesn't allow dots in node names, so in the imported scene they read with underscores (`screw_M3_01`); the game maps them back.
- **What's there now:** a generic late-1980s desktop AT case (the chassis), its U-shaped cover, an M3 screw, the five screw points `screw.M3.01`–`05` on the cover's back lip, and the workbench. For the first job: a late-1980s monitor (`src/Game/assets/props/monitor/model.glb`), a burnt-or-clean ISA VGA card (`base/graphics-card/vga16`) with its bracket, which can be picked up and looked at closely (its chips, gold contacts, bracket, video connector and maker's sticker are named in the close view), the ISA slot and the 386 AT badge on the case, the power supply (`power_supply`, its own model `src/Game/assets/parts/base/power-supply/abc1/model.glb`, put in the case's slot `slot.power_supply` by the game) with its fan (`power_supply_fan`, its own model `src/Game/assets/parts/base/fan/f80/model.glb`, put in the power supply's own slot `slot.fan`) on its right side, which shows through a round opening in the cover's right wall, a C14 mains inlet on the back of the power supply, seen through a hole of its shape in the back panel, the mains cable (`src/Game/assets/props/power-cable/`): plugged in (`plugged.glb`, a C13 plug in the inlet and the cable sagging to the bench and running off through it) or, when out, coiled (`model.glb`, `power_cable`, with a C13 plug and a UK three-pin plug) on the bench at the front left of the case, the drive cage (`base/drive-cage/cage525`, in the case's `slot.bay_525_upper`) with the hard disk in it (`hard_disk`, `src/Game/assets/parts/base/hard-disk/hd40/model.glb`, in the cage's `slot.drive_35`), the floppy drive (`base/floppy-drive/fd35`, in `slot.bay_35`, its bezel standing in front of the case), the CPU and four memory modules in their sockets on the board, the drive controller card in an ISA slot (with its bracket screw: like the graphics card it comes out with the screwdriver, goes to the parts box and back), and the two blank drive bay covers (5.25-inch) on the front of the case (`src/Game/assets/parts/base/case/at-desktop/model.glb`), the bare motherboard (`base/motherboard/mb386`, named "Motherboard" on hover) (look-only parts: you can name them but not move them; the two cards are the exception), the case's power LED and hard disk LED and the monitor's light (small lamp meshes in the case's model and the monitor's), the parts box (`src/Game/assets/props/parts-box/model.glb`, an open box labelled "Parts box" that holds the parts taken out of the machine, with PARTS lettered on its front in our own letters on a pale plate, drawn as pen strokes in `src/Game/assets/props/parts-box/build.py`, so no font is used; its texture is the one filtered smoothly, because pixel letters look jagged that small) and the bench's props. The beep tone (`src/Game/assets/sounds/beep_tone.wav`) is synthesised by `tools/make_beep.py`, and the fan's whirr (`src/Game/assets/sounds/fan.wav`, a looping hum with soft noise) by `tools/make_fan.py`; the cursor and tool icons by `tools/make_cursors.py`. Each asset's source or maker is recorded beside it.

## Tech stack

| Part | Choice |
|---|---|
| Engine | Godot 4.7 |
| Language | C# on the Godot .NET build, formatted and checked with `dotnet format` and the .NET analysers. A plain core (`src/Core`, Godot's value types only) under a thin Godot layer (`src/Game`); see ADR 0001 |
| Tests | The plain libraries (`src/Domain`, `src/Core`, `src/Controller`, `src/Presentation`): xUnit with coverlet (90% lines, 80% branches). In engine: GdUnit4Net 5.1.0-rc7 with its test adapter 3.2.0, run headless (stable 5.0.0 does not build against Godot 4.7.2) |
| Look | The Compatibility (OpenGL 3) renderer. On Windows it draws through Direct3D 11 (Godot's ANGLE driver, `gl_compatibility/driver.windows` in `src/Game/project.godot`), because some Windows OpenGL drivers lose the scene's lights; Linux uses OpenGL directly. A 640×480 viewport, stretch mode `viewport` with fractional scaling (any factor, not only whole numbers), aspect `keep` (black bars) and nearest-neighbour filtering, and a window never smaller than 640×480. The window opens at 1280×960 where the screen has room, otherwise at the largest 4:3 size that fits with its title bar in view (`src/Presentation/WindowFit.cs`, applied by `src/Game/Display/GameWindow.cs`); hi-DPI is on; a key light with shadows and a fill light; a screen-space outline pass (`src/Game/shaders/outline.gdshader`: a full-screen quad that reads the depth buffer and draws a one-pixel near-black edge at every silhouette, and at the valley where two surfaces meet at a sharp fold); a post-process pass (`src/Game/shaders/retro_post.gdshader`) for the palette or posterise mode |
| Models | Blender, exported to glTF (`.glb`) |
| CI | GitHub Actions through claude-sdlc. The Godot .NET build runs headless on Linux runners. With no GPU there, frame checks render in software, and their reference images are made in CI or compared with a tolerance |
| Platforms | Linux and Windows desktop exports |

## Building and testing

You need the .NET SDK (the version in `global.json`; 10.0 on the laptop), GNU Make, and the Godot 4.7.2 **.NET** build. The plain Godot build cannot run C#. `make setup` provides the .NET build in `.tools/` (git-ignored): in a git worktree it copies the main checkout's copy if that is already verified, otherwise it downloads it. Either way it is checked against the SHA512 pinned in `tools/godot/version.env` (the one place the Godot version lives), and `GODOT` defaults to it. To use another .NET build, run `make GODOT=/path/to/godot-mono ...`.

```
make setup     # provide the Godot .NET build in .tools/ (copied from the main checkout in a worktree, else downloaded), restore, build and import the project headless
make test      # core xUnit with the coverage floor, then the in-engine GdUnit4Net suites (`tests/InEngine`; one suite: make test-game FILTER=MainSceneTest), headless; fails over the limit in tests/time_limits.json and lists the slowest tests
make test-job  # the first job played start to finish with the mouse (tests/InEngine/FirstJob), at normal speed, within its limit; part of make check, not of make test
make fps       # the frame-rate benchmark (see below): needs a GPU and a real window, never CI
make blend     # draw every part and prop into build/models.blend to look at them in Blender (needs Blender: run through ~/.local/bin/heavy; never committed)
make models-check # check that every committed model.glb is what its build.py makes, in the shipped library and the test library (needs Blender: run through heavy)
make play      # the game in a window for a playtest, with no faults in the job (JOB=<file> for another job file)
make frames    # the frame suites: real rendering (Mesa software GL under xvfb); writes reports/frames/. Heavy: run through ~/.local/bin/heavy
make coverage  # the xUnit suites alone: Domain, Core, Controller and Presentation together, and the analyzer, each with coverlet's 90% line and 80% branch floor
make lint      # dotnet format --verify-no-changes, a build with the analyzer, and shellcheck
make test-tools # the shell tooling's own tests, and tools/tests/scope_test.sh, which keeps 0006 thin (no counter scene, no literal data values, no out-of-scope code)
make playtest-suite # the feature playtest suite (change 0036; see *The feature playtest suite*): the feature played through the camera and the mouse, outside make test and CI. Heavy: run through ~/.local/bin/heavy
make audio     # plays the game's sounds through a private PulseAudio null sink and checks the recording's tones (see below; needs pulseaudio; CI runs it)
make audio-repeat RUNS=20 # make audio RUNS times in a row, failing if any run fails: the check for a flaky audio test
make fmt       # dotnet format
make check-machines # the machine check: each shipped job's machine asked for its problems and notes (see below)
make check     # the full check (lint, test-tools, test, frames, audio, machines, validate, exec-bits)
make check-pr  # what CI runs on a PR, once the repo variable SDLC_PR_CHECK_TARGET is check-pr (see below)
make check-docs # validate and the core tests: what CI runs on a documents-only PR, once SDLC_PR_DOCS_TARGET is check-docs (see below)
```

### The machine check

`make check-machines` builds the machine of every shipped job (`src/Game/data/*_job.json`) and asks it whether it is put together properly (change 0027). The rules are in `src/Core` (one small class each, in the list `MachineConditions.Standard` makes), and their numbers are data: `src/Game/data/machine_rules.json` (`docs/model-data.md`, *Machine rules*). Part sizes are never written by hand: they are read from each part's committed `model.glb`. The check prints, for each job, a line with the counts (`src/Game/data/first_job.json: 0 errors, 5 notes`), then one line for each **error** and each **note**, each naming the part and where it is fitted:

- **Errors** make the command exit 1: a part of the wrong type for its slot, or wider than the slot's opening; a part with a slot of its own that it is too small to hold (a 1-inch cage with a 5.25-inch slot); two slots of one part whose openings overlap, or that face each other so that one cannot be used; fitted parts whose boxes run into each other (parts are compared as simple boxes; boxes that only touch, or overlap by the depth a part is meant to sit in its slot, do not count); a power rail drawn over what the power supply gives (each part's own draw plus that of the parts in it, per rail, worked out when asked). A dead chip or card is a fault, not a problem: a machine with a dead graphics card still passes.
- **Cables** (change 0038): `--hint-level LEVEL` says the hint level the jobs are checked at (1 to 10; 10, no cables, when left out). Below the threshold of `cable_settings.json` each job's machine has its cables (`cables.json`, both read from the folder of the `--rules` file), and a cable the job has unplugged (`machine.unplugged`) is an **error** (`error: p9 (P9 board power lead) is unplugged`); at or above it a fitted part counts as connected and nothing is said. A name the machine has no cable for is exit 2. `make check-machines` checks the shipped jobs at level 1 (`CHECK_HINT_LEVEL`). The part bench does not list cables yet.
- **Notes** never fail the command: a part larger than the standard size for its slot that still fits (a double-length card in a roomy case; the drive cage in the upper bay, which spans both 5.25-inch bays; the hard disk in it has no note); two slots whose standard-size parts would overlap; a slot with no room for a standard-size part (a case too tight for a standard power supply); a part that sticks out of the case's box, and by how much. A part's way through a wall of the case is not checked yet (the case's walls and holes are not boxes), so that is a note, not an error. A power figure of a part that is outside the typical range for its kind, direction (draws or supplies) and rail, or has no range recorded for it, is a note too: the ranges and their sources are in `typical_power.json`, read from the folder of the `--rules` file (`src/Game/data/`; `docs/model-data.md`).
- The exit code is 0 with no errors (however many notes), 1 with an error (or a note on the power figures of a part under `--shipped-parts`), and 2 when an argument, a folder or a file cannot be read (a bad rules or ranges file, a parts folder that is not there, a part that cannot be read, an unknown part).

The command is `MachineCheck --rules RULES.json [--parts FOLDER]... [--shipped-parts FOLDER]... [--job JOB.json]... [--hint-level LEVEL]` (`tools/MachineCheck/src`; `--help` prints the options): each is repeatable, at least one `--parts` or `--shipped-parts` folder is needed, and a part id found in two folders is an error that names both (exit 2), as in the game.

After the jobs, every part in the folders is asked on its own, whether or not a job uses it, by the rules that need no machine (whether its own slots hold their openings, how they are laid out, and its power figures); only the parts with something to say are printed, each under its id. With no `--job` only the parts are checked. A part author checks a library with `dotnet run --project tools/MachineCheck/src/PcShop.MachineCheck.csproj -- --rules src/Game/data/machine_rules.json --parts ../my-library`; add `--parts src/Game/assets/parts --job ../my-job.json` to check a machine built from it too. `--shipped-parts` is `--parts` for the game's own library: a power figure there that is not typical fails the check. `make check-machines` runs it on the shipped parts and jobs, and `make check` runs `make check-machines` as its group "machines". Its tests are `tools/MachineCheck/tests` (part of `make test`) and `tools/tests/machine_check_test.sh` (`make test-tools`).

### The part test bench

`tools/part_bench.sh PART_ID [OUT_DIR]` makes the report of one part (change 0028), for example `~/.local/bin/heavy tools/part_bench.sh base/hard-disk/hd40`. It draws four pictures of the part alone with Godot (under `xvfb-run`, software GL, the Dummy audio driver: no window you can see, no sound), then four of the part in place in the first job's machine (cover off) by calling `tools/part_pictures.sh` of the recognisable-parts check (change 0030) as it is, and then writes the report with `tools/PartBench/src`. It only reads the part and never changes its folder. It is heavy, so run it through `~/.local/bin/heavy` (check `$XDG_RUNTIME_DIR/cpu-quiet` first). It is a laptop check: it is not part of `make check` and CI never calls it.

- **The report folder** is `changes/<slug>/reports/<part-id>/` (the part id with `/` written `-`, for example `changes/0028-part-test-bench/reports/base-hard-disk-hd40/`); `OUT_DIR` puts it elsewhere. It holds `report.md` and the pictures `alone_front.png`, `alone_left.png`, `alone_right.png` and `alone_above.png` (640x480), and in its `in_place/` folder `view_1.png` to `view_4.png` (640x480) and `mapping.txt`, which say what each in-place view shows. The in-place pictures are of the part's node in the first job's machine, found from the part's own model and the keys of `tools/part_views.json`; a part the first job's machine does not hold (or that has no views there, such as the graphics card) gets a line in the report saying there are no in-place pictures, and the command still exits 0.
- **The report holds**: the part's name, kind and the pretend PC (the first job's machine); the pictures (the part alone and in place); what it plugs into; its size against its slot's opening; the slots it has; the power it draws, each figure with its source; the pretend PC's answer at each start-up stage (power, cpu, memory, video, drives), where a graphics card shows its faults at the video stage; and the machine check's findings for the part, each marked **PASS**, **FAIL** or **NOTE**; a power figure outside the typical range for the part's kind, direction and rail, or with no range recorded, is a **NOTE** (*The machine check*), also for a part no slot takes, which has no other marks. The report never says that the part is healthy or not as a whole.
- **Exit code**: 0 whenever the report was written, whatever its marks (a fail is in the report, not in the exit code); 1 for an id with no part; 2 for arguments or files it cannot read. It works for any part: a shipped one, one in the test library (`tests/InEngine/Fixtures/parts`, given with a second `--parts` folder to `tools/PartBench/src`), or a graphics card with a fault.
- **The PR checklist** (`.github/pull_request_template.md`) asks for a committed report when a part's model, size, slots or power changes, for a committed report with no fail mark, and says a single part's PR needs no playthrough.
- **The window**: `make bench PART=base/hard-disk/hd40` opens one part alone on the bench (`src/Game/scenes/part_bench_window.tscn`) in a real window. It looks as the game does (the game's environment, lights, outline pass and label font) and is held as the close view holds a part (*Hands-on 3D*): drag to turn it every way round, past flat and upside down, right-drag or `Q` / `E` to roll it, the wheel, `+` and `-` or a right-drag up and down to zoom, `Z` to bring it back; Right and Left (or Space) step through the start-up checks, one answer at a time, as the report gives them (power, cpu, memory, video, drives). It shows nothing else: no tool bar or other control. Like `make play` it is exclusive: it takes the CPU lock and the quiet marker, refuses while another marker is up, and Kieron is asked first. It is not part of `make check` and no workflow calls it. The part comes after `--part` on the command line, so `godot --path src/Game res://scenes/part_bench_window.tscn -- --part ID` also works.

### Test speed

The in-engine tests (`tests/InEngine`) are kept fast (change 0021): a test starts at the state it checks, runs the game at 8 times its speed unless it measures a real duration, and does not repeat a rule the core tests already prove. `make test` fails when its in-engine step takes longer than the limit in `tests/time_limits.json`, and lists the slowest tests. The same file holds the limits of `make test-job` of the engine speed test (`tests/Core/EngineSpeedTests.cs`) and of cable routing (`tests/Core/Cables/RoutingTimeTests.cs`): each limit has a list of entries (date, limit, the measured time it was set from, the reason), the last being in force, and a limit is at least 1.5 times the time measured in CI.

Time of the in-engine tests, before and after change 0021. Each row is one pair: both numbers come from the same command on the same machine (`tools/tests/readme_times_test.sh` checks that each row names one command and one machine).

| What | Before | After | Command | Machine |
|---|---|---|---|---|
| In-engine tests, laptop (333 tests before, 321 after) | 436.5 s | 113.6 s | `make test-game`, tests summed by `tools/test_times.py` | laptop: Intel i7-8565U, 8 threads, 15 GB, Linux, headless Godot 4.7.2 .NET, through `heavy` |
| In-engine tests, CI (334 tests before) | 458 s | 111 s | `make test`, in-engine step as dotnet reports it in the CI log | CI: GitHub Actions runner of `main` before (run 16 Dec 2026), of PR #109 after (run 49977636627, 17 Dec 2026; URLs in `changes/0021-test-speed/trial.md`) |

### The feature playtest suite

A change that adds a way of playing is also played the way the player plays it (Kieron, 21 Dec 2026: "you need to fully test the feature you are writing with tests specific to that feature ... test it like i would"). `tests/InEngine/Playtest` does that for taking parts out and refitting them (change 0036), in engine, with a real camera and real mouse events, and sets no state for the thing under test (no `StartAt`): the cover's screws and each part's own are undone with the screwdriver, held for real; a part is pulled out with a real drag and let go over the parts box; it is found in the parts bin's list by its label, brought up from the list, turned with the mouse and Q, E and Z; carried from the bin over sockets of another kind (memory, processor, fan, a drive bay, the wrong connector), each of which must refuse with its reason on the message line and leave the part in the hand; and dropped on its own slot, where it must be fitted, stand exactly as it stood at the job's start (not turned), overlap no more of the parts around it than it did, and be held by screws the screwdriver does up, while Hand back refuses (the parts line) with a screw undone or a part missing and passes once all is back. `PartPlaytest` does this for each kind (graphics card, drive controller card, hard disk in its cage, floppy drive, drive cage with its disk, power supply, motherboard, case), `HandlingPlaytest` for the long pull of the board and the case, a drop on the empty bench and on the bin, and the hint levels 10 and 1, and `WholeMachinePlaytest` strips the shipped first job's machine to the bin and rebuilds it from the list into a machine that boots and is handed back and accepted. `PlaytestPicturesTest` draws one picture of each kind refitted, under xvfb, to `reports/playtest/`, for a person to look at.

The suite has its own category (`Playtest`), so `make test` and CI leave it out; `make playtest-suite` runs it (the tests headless, the pictures under xvfb with software GL, no window and no sound; `FILTER=<filter>` runs a part of it). It is heavy: run it through `~/.local/bin/heavy`. Run time on the laptop (Intel i7-8565U, headless Godot 4.7.2 .NET, through `heavy`, 21 Dec 2026): 13 headless tests 2 min 3 s, the 8 pictures 44 s, `make playtest-suite` as a whole 3 min 7 s.

### What CI runs

| What changed | On a PR | On `main`, after the merge |
|---|---|---|
| Only documents (`docs/`, `changes/`, top-level `*.md`) | `make check-docs`: validate and the core tests, some of which check documents | `make validate` |
| Only workflow files (`.github/workflows/`), pipeline files (`.sdlc/`, `.claude/`) and documents | lint, test-tools, coverage, validate, exec-bits | `make check` |
| Anything else | `make check` | `make check` |

The first row needs the repo variable `SDLC_PR_DOCS_TARGET=check-docs`; without it, those PRs run only `make validate`. The middle row needs the repo variable `SDLC_PR_CHECK_TARGET=check-pr`; without it, those PRs run `make check` too. `tools/pr_check.sh` decides, says why in the log, and picks the full check when it can't tell what changed. On the laptop, `make check-pr` is always the full check.

**The audio check.** `make audio` runs the in-engine tests of the `Audio` category (`tests/InEngine/Audio`), which `make test` leaves out. `tools/tests/audio_test.sh` starts a private PulseAudio with one null sink, so nothing reaches the speakers, and runs them with Godot's headless display and real PulseAudio driver (no X server). The tests play the game's sound player, record the sink with `parec` and judge the recording with `tools/AudioJudge`: a test sequence over the fan's whirr, the whirr alone, a run that plays nothing (which must fail both), and a sound server that stops taking audio. The game does not reference the judge. The recordings and logs are in `reports/audio/`.

What the check depends on is named in one place, `tools/AudioJudge/audio_paths.txt`, and a test fails when audio code (Godot's audio classes or the core's sample types) sits outside those paths. The Audio workflow (`.github/workflows/audio.yml`), separate from CI, runs `make audio` only when one of them changes; `make check`, which CI runs on every code change, still includes it. Only Kieron can change a workflow: until he applies `changes/0031-project-layout/audio-workflow.patch`, the Audio workflow runs on every change that is not documents alone.

### Frame rate (`make fps`)

`make fps` accepts the job first, so the machine is on the bench and the view has settled at the start view, then plays the game through a scripted orbit, tilt and zoom (600 frames at each size), first with the bench as it is and then again at the same size with the burnt card held up in the close view, turned and zoomed by the same script (the card is only counted as held if it was open and moving during the run) in a real window on the GPU at 1280×960 and 1920×1440, and prints the average frame rate and the slowest frame for each run, the held-card run on its own line. The bar (AC22) is an average of 60 fps or better and no frame over 25 ms. It runs with vsync off and starts its clock at the first interactive frame, with no warm-up input, so a hitch on the first drag counts; it also prints the median frame time, the triangles and the draw calls of a frame. It is exclusive on the shared laptop: `tools/fps.sh` refuses while another quiet marker is up, takes `heavy-cpu.lock` and writes `$XDG_RUNTIME_DIR/cpu-quiet` for the run. It cannot run in CI (no GPU there), so it is a check by hand. If the window manager keeps a window smaller than asked (a screen shorter than 1440 pixels), the line says what it gave; the 3D is drawn at 640×480 either way, so the cost barely changes with the window.

### The colour mode

`pc_shop/look/colour_mode` in `src/Game/project.godot` is `palette` or `posterise` (with `pc_shop/look/posterise_levels`, 12 by default); the game reads it at start. `make frames` writes both modes to `reports/frames/` (`closed_case_palette.png`, `closed_case_posterise.png`) for choosing between them.

### Re-picking the click

The sound of the cover's click is `src/Game/assets/sounds/click.wav`, now a synthesised placeholder. `python3 tools/make_click.py` writes five candidates (`tick`, `plastic`, `metal`, `latch`, `thock`) to `reports/click_candidates/` (git-ignored) to listen to; `python3 tools/make_click.py --pick <name>` installs one as `click.wav`. A sound sourced from the internet can replace it if its source URL, author and licence go in `src/Game/assets/sounds/README.md`, and it is not from an existing game.

To play, open the project (`src/Game/project.godot`) in the Godot .NET editor (from Rider or VS Code, with the Godot .NET build as the debugger target) and press F5, or run the .NET build with `--path src/Game`.

## Making a release

A release is made only by hand: the **Release** workflow (`.github/workflows/release.yml`) has no trigger but `workflow_dispatch`, so pull requests and merges to `main` never export or publish anything. Start it from the Actions tab (Release, Run workflow), or with `gh workflow run release.yml`. It runs only once the workflow is on `main`.

| Input | Default | Meaning |
|---|---|---|
| `branch` | `main` | The branch to release from. The notes name it when it isn't `main`. |
| `prerelease` | on | Marks the Release as a pre-release. Turn it off for a full release. |
| `dry_run` | off | Does everything except publish: a way to try a branch first. The zips are in the run's artifacts. |

There is no version input. The version is worked out from the conventional titles of the PRs merged since the last release (`tools/release/pr_titles.sh`, `next_version.sh`): the first release is `0.1.0`, then `feat` raises the minor number, `fix` the patch number, and `!` after the type or `BREAKING CHANGE` the major number, the highest winning and the lower numbers reset. Other types (`plan`, `spec`, `chore`, `docs` ...) don't bump, and a run with nothing that does stops with "Nothing to release". The last version is the highest `v*` tag in the repo, whichever branch it is on, so a release from another branch never makes `main` reuse its number.

The run has five jobs:

1. **version** resolves the branch to one commit (every later job builds that commit), then the version and the release notes.
2. **export** gets Godot and its export templates through `tools/fetch_godot.sh`, both checked against the SHA512 in `tools/godot/version.env` (and that file's pins against Godot's own `SHA512-SUMS.txt`), exports the Windows and Linux presets of `src/Game/export_presets.cfg` with `--export-release` (no test code, no signing), and packages and checks each zip.
3. **smoke-linux** and **smoke-windows** unzip each build on a runner of its own OS, take .NET off the runner (`tools/release/hide_dotnet.sh`), and start the game for about ten seconds with a real renderer. They pass only if the game prints `PcShop: main scene ready` and no error, and the Windows build only if it drew through Direct3D 11.
4. **publish** runs only when both smoke jobs passed (and not on a dry run). `tools/release/publish.sh` has `gh` create the tag `v<version>` and the Release, with both zips and the notes, then reads the Release back and fails if the pre-release flag, a zip or the notes are wrong. A failed smoke test therefore leaves no tag and no Release.

Each zip (`pc-shop-<version>-windows-x86_64.zip`, `pc-shop-<version>-linux-x86_64.zip`) holds the game with its own .NET runtime, `CREDITS.txt`, `NOTICES.txt` (Godot's and .NET's licences), `HOW-TO-RUN.txt` and `RELEASE-NOTES.txt`. The Windows build is unsigned, so Windows SmartScreen warns once: "More info", then "Run anyway". Every action in the workflow is pinned by its full commit SHA, only the publish job can write to the repo, and it uses only `GITHUB_TOKEN`.

## Workflow permissions

Claude works on GitHub as an App, `pc-shop-dos-claude`, which can't add, change, delete, start or re-run a GitHub Actions workflow: it has no Workflows permission, and its Actions permission is read-only. GitHub runs a workflow from the pushed commit itself, so one that never reaches `main` would still run; this stops it at the push.

When a workflow has to change, Claude prepares the commit if Kieron asks for it, and Kieron pushes the branch with his own login. That includes framework updates that change the `sdlc-*.yml` workflows. Kieron also starts workflows himself, such as Release. Claude can still merge `main` into a branch and push it, even when that brings in a workflow change (tested 15 Dec 2026).

The setting is in the [App's permissions](https://github.com/settings/apps/pc-shop-dos-claude/permissions). It covers only sessions that act as the App.

## The PO agent's GitHub App

The PO agent (`~/.claude/agents/po.md`, outside this repo) reads PRs against the ADRs and Kieron's recorded decisions, then comments with an opinion and may request changes. It has a GitHub App of its own, `pc-shop-godot-po-claude`, identity `po`, so that its comments and reviews appear under its own name and a PR is never reviewed by the identity that wrote it. It never approves or merges: Kieron approves every PR himself ([change 0024](changes/0024-po-app-identity/)). The team's roles, when the PO runs and how their value is measured are decided in [ADR 0005](docs/adr/0005-team-roles-and-po-events.md) (not yet built).

**How the PO calls it.** A session's `gh` is a shim that pins the `agent` App, so the PO runs `tools/as_po.sh gh <arguments>`. That fetches the `po` token (`.sdlc/scripts/agent-identity.sh token`, config `~/.config/sdlc/stickleprojects_pc-shop-godot/po.env`) and runs the real `gh` with it for that one call. If `po` isn't set up it stops with a message; it never falls back to the `agent` App or to Kieron's login. The command stays written as `gh pr review …`, so the production-gate hook still sees it.

**The App's permissions:** contents read, pull requests write, issues write, and metadata, checks and statuses read. No contents or workflows write, so it can't push code or change a workflow.

**Limits.** GitHub gives approving and requesting changes the same permission (pull requests write), so the App could approve if it were used some other way. What holds it back is the production-gate hook, which blocks `gh pr review --approve`, an `APPROVE` review through the API, `gh pr merge` and the merge endpoint, for the PO's calls as for any session (`tools/tests/as_po_test.sh`), and branch protection, which still needs Kieron's approval. The hook reads command text: it stops honest mistakes, not a determined bypass.

**Setting it up** (once, by Kieron: it needs his GitHub login, and the key never passes through Claude). The agent-identity plugin from version 0.1.5 can do steps 1 to 3 in one go: `agent-identity.sh create --identity po` (the plugin's script, not the copy in `.sdlc/`, which doesn't have the option), run in his own terminal; it makes the App with the permissions below, keeps the key in the keyring and writes the `po` config. `doctor` in the plugin then also prints the App's permissions. By hand:
1. GitHub, Settings, Developer settings, GitHub Apps, New GitHub App. Name `pc-shop-godot-po-claude`, no webhook, installable only by this account. Repository permissions: Contents read, Pull requests read and write, Issues read and write, Metadata read, Checks read, Commit statuses read. Nothing else.
2. Generate a private key (a `.pem` file) and note the App ID. Install the App on `stickleprojects/pc-shop-godot` only.
3. In this checkout run `.sdlc/scripts/agent-identity.sh setup --identity po --app-id <id> --key <file.pem>`, then `SDLC_AGENT_IDENTITY_NAME=po .sdlc/scripts/agent-identity.sh doctor`, and delete the `.pem` file.

**Trial** (17 Dec 2026, a throwaway docs-only PR, closed unmerged and its branch deleted):
- *Own name:* the PO's comment and its review show as `pc-shop-godot-po-claude[bot]`, next to the `agent` App's PR in the same session.
- *Does it block the merge?* Not that we saw. After the PO requested changes, `reviewDecision` stayed `REVIEW_REQUIRED` (not `CHANGES_REQUESTED`), and the merge state was as before (blocked only for want of an approval). It was not tried with Kieron's approval in place, so "it never blocks" is an inference. Kieron's approval remains the one gate, and the PO's review is advice.
- *Can the App dismiss its own review?* Yes: `PUT .../pulls/N/reviews/ID/dismissals` with the `po` token gave `DISMISSED`.
- *Workflows:* the PO's comment started `Claude mention` (an `issue_comment` run, on `main`), skipped. Its review started `Check after review` and `Descope decisions`, both skipped (a bot's review changes nothing), and the dismissal started `Descope decisions` once more, skipped; the chained `Check after review` runs on `main` were skipped too. No Claude review, spec run or other agent started.
- *Narrow:* a ref created and a file written with the `po` token both returned 403, and no ref was left behind. (Its permission list isn't printed by the `.sdlc/` copy of `doctor`; the plugin's, from 0.1.5, prints it.)

## Repository layout

`docs/project-structure.md` says where new code goes: the layers, the areas and their namespaces, and what is planned (ADR 0003).

```
src/Domain/        the business base classes and interfaces
src/Core/          the plain C# core: rules, state and maths, no Godot types but Godot's value types (Vector3, Aabb, Color ...; ADR 0001)
src/Controller/    the player's actions into changes
src/Presentation/  what is drawn
src/Analyzers/     the coding-standards analyzer (PCS0001 to PCS0005, errors), loaded into every project
src/Game/          the Godot project, a thin host: project.godot (640×480 viewport, crisp scaling), PcShop.csproj, the nodes and scenes' scripts, and export_presets.cfg (the Windows and Linux export presets, x86_64, unsigned)
  scenes/          game scenes (main.tscn, hud.tscn, pause_menu.tscn)
  data/            first_job.json, the first job's values, career_settings.json, the career's hint level (see docs/shop-data.md)
  shaders/         the outline and post-process shaders
  assets/props/    one folder for each prop (bench, monitor, parts box, power cable, screw): build.py, model.glb
  assets/parts/    one folder for each machine part, <library>/<kind>/<model>: build.py, part.json, model.glb (docs/parts.md)
  assets/palette/  palette.gpl (our 256 colours) and the lookup texture made from it
tests/Core/        xUnit suites for the plain libraries, and the checks that the layers reference the right way and namespaces match folders
tests/Analyzers/   xUnit suites for the analyzer
tools/AudioJudge/  the audio check's judge (src/) and its xUnit suites (tests/); audio_paths.txt names what the check depends on
tools/MachineCheck/  the machine check's command (src/) and its xUnit suites (tests/)
tools/PartBench/   the part test bench's report (src/) and its xUnit suites (tests/)
tests/InEngine/    the in-engine GdUnit4Net test project, with its own project.godot (Frames/ draw for real: make frames; Fixtures/ are the data files the suites point the game at, and `Fixtures/parts/` the test library of parts)
tools/             Blender scripts (build the models, `make blend`), the palette, font and click scripts, fetch_godot.sh, ci_packages.sh, fps.sh and as_po.sh (calls gh as the PO's App)
tools/release/     the release scripts (version, notes, credits, notices, packaging, smoke test, publish)
.github/workflows/release.yml  the hand-started release workflow
docs/              the concept graphic, the roadmap, and design notes as they come
changes/           the claude-sdlc change folders (intent, spec, plan, build)
```

## The progress board

[Board 4](https://github.com/users/stickleprojects/projects/4) of `stickleprojects` shows where every change, idea and chore stands, as columns by one field, `Stage`: Idea, Intent, Spec, Plan, Building, PR, Done. It is a mirror: the repo (`changes/`, the PRs, the issues) is the source of truth, and nothing is read back from the board. Kieron owns the board. Only `tools/board.py` updates `Stage`; nobody moves a card by hand, because the next `sync --write` puts it back. The built-in `Status` field is unused.

Each change has one issue, found by its slug at the start of the title (`0029-progress-board: A progress board...`). `sync --create` opens the ones that are missing. `sync --write` gives each change's issue the milestone from the intent's `Milestone:` line (`M3` is the GitHub milestone titled `M3: ...`) and closes the issue of a Done change. `Closes #N` goes only in the final code PR of a change; an intent, spec or plan PR never says it.

**How a Stage is worked out**
1. A change's folder on `origin/main`: `intent.md` or `bug.md` is Intent, then `spec.md` Spec, `plan.md` Plan, a `build.md` Building; `status = "done"` in `change.toml` is Done.
2. An open PR from `intent/<slug>`, `spec/<slug>` or `plan/<slug>` moves the change to that stage; one from `build/<slug>` (the code PR) is PR. The highest wins, and a change never goes back from what `main` says. A tooling change has only its `build/` PR, so it shows PR while that is open.
3. A Stage the script cannot work out is printed and left alone.
4. An idea is an open issue labelled `idea` that is no change: Idea. A closed one is ignored.
5. A chore is an issue labelled `chore` that is no change, raised by whoever starts it: an open PR whose body mentions `#N` is PR, a closed issue is Done, an open one with no PR is Building.

**One command to set it up and run it: `make board-doctor`** (`tools/board.py doctor`). It checks each step, fixes what it can and says in one line what it did: (1) no token in the keyring: it runs the token steps (`board_token.sh create`); a token that GitHub no longer accepts: it says so and asks whether to replace it; (2) the `Stage` field missing: it creates it; (3) old change issues not titled `<slug>: <title>`: an issue is retitled when its title is the change's title or has the change number (`0021`) as a word and no other change or issue competes for it; ambiguous ones are listed, never guessed, and no new issue is opened for those changes; (4) it prints the sync report and asks once, "write these N changes to the board? [y/N]", then writes (and opens the missing issues) on yes. Run it again and it says "board is up to date". `--yes` answers the question for you. The commands below are what it is made of.

**Commands** (all through `tools/board.py`; the Makefile has `make board-doctor`, `make board`, `make board-check` and `make board-token`)
- `check`: the token is stored, reaches board 4, and the `Stage` field has its seven options.
- `setup`: creates the `Stage` field if it is missing; nothing else. Run again, it does nothing.
- `sync [--write] [--create]`: prints each card's Stage. Without flags it only reports; `--write` updates the board (one update per changed card, and adds cards that are missing); `--create` also opens the missing issues. `make board WRITE=1 CREATE=1` does the same.
- `idea "title" --body-file F [--write]`: opens an issue labelled `idea` (the label is made if missing); with `--write` it is put on the board at Idea. Ideas are public: a body or title with a path under `/home` or an email address is refused.
- `link ISSUE SLUG`: an idea becomes a change: the issue is retitled `<slug>: <title>` and loses the `idea` label.

**The token.** GitHub Apps cannot reach a user's board (they get Projects permission only on organisations), so the board calls use a classic personal access token with the `project` scope only. `tools/board_token.sh` manages it: `create` and `set` (a hidden prompt; it stores nothing if the check fails), `status` (is it there, is it valid, whose is it, does it reach board 4; never prints it) and `delete`. It lives only in the desktop keyring (`secret-tool`, service `pc-shop-board`), is never written to a file, and goes in the environment of the board's GraphQL calls only. Issue work (create, label, retitle) uses the session's own `gh`. To revoke it, run `board_token.sh delete` and delete the token on GitHub.

The tests (`tools/tests/board_test.py`, `board_token_test.sh`) run offline with a fake `gh` and `secret-tool`, as part of `make test-tools`.

## Development process

Work runs on the claude-sdlc pipeline. It arrives as numbered changes (`changes/NNNN-name/`), each going intent → spec → plan → build, through pull requests with CI and a Claude review. Kieron is the product owner and the engineer. The commands are `/sdlc-intent`, `/sdlc-plan`, `/sdlc-build`, `/sdlc-pr` and `/sdlc-next`.

The milestones up to the first release are in [docs/roadmap.md](docs/roadmap.md): the bench and the cover first, then a thin playable version of the shop loop, then depth.

**The first change** delivers:
- the bench scene, with free turning, eye height and zoom;
- the retro look (640×480, palette, lighting and shadows, textures, outlines, hover labels);
- the cover and screws, as described above.

Open questions it will settle:
- a fixed 256-colour palette, or posterised colour;
- whether hover labels are always on, or shown on request;
- whether this change includes the inside of the case;
- the cover-click sound.

## Licence

The code is under the MIT licence (`LICENSE`). Our own models, textures, palette and sounds are under CC BY-NC 4.0, and the label font keeps its SIL Open Font License; `src/Game/assets/LICENSE.md` lists which is which.

## History: why Godot

The game started as a DOS game for a real 486 PC, in C with its own software 3D renderer. That version was frozen on 13 Dec 2026, and the lessons shaped this one:

- **Speed was never the problem for the closed case.** It turned smoothly on the emulated 486. But each new item pushed a frame-rate floor, and a fully built open machine (about 150 parts, 9,450 triangles) took 0.2–0.7 s a frame. Richer pictures would only have been slower.
- **The real problem was recognition.** At 640×480 with flat-shaded, untextured models, the parts didn't say what they were: the expansion slot covers were just grey bars. With no shadows, and with faces that often fell on the same shade, the case could read as one flat blob.
- **Black edge outlines helped the case read as a solid object,** but couldn't explain the parts on their own. That needs texture, light, shadow and labels, which a GPU gives cheaply.
- **Recorded GIFs undersold the motion.** Judge motion live, or from real-frame-rate video.

So this version keeps the retro feel by choice (640×480, a limited palette) and lets the GPU supply what makes parts readable. The Blender models, the named attachment points and the bench rules carried over; the DOS code did not.
