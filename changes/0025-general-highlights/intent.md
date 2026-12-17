# Intent: Highlight exactly the part, and anything the game points out

<!-- Stage 1 (Plan). Drafted by Claude from the originator's brainstorm, corrected by the
originator, accepted by the product owner. Merging this file triggers spec generation. -->

<!-- block: header -->
Originator: Kieron Wray
Product owner: Kieron Wray
Milestone: M4
Adjustment: 0021-general-highlights
<!-- /block: header -->

## Problem

When the player points at a part, its edges turn yellow, but so do the edges of the parts beside it. Two cases are known, both
reported by Kieron (bug 0020, which this change takes over):

- Pointing at the rating sticker on the back of the case also outlines the power inlet just below it.
- Pointing at the expansion slot covers on the back also outlines the graphics card's bracket beside them, so the card looks
  highlighted too (seen 17 Dec 2026, playtesting 0019).

Finding the part under the pointer is already exact: a ray from the pointer is tested against each mesh's triangles. The yellow tint
on the part's surfaces is exact too, because it is put on that part's own meshes, but it is always yellow. Only the yellow edge lines are guessed. Every
outline is drawn in one pass over the finished picture, from depth alone, so that pass cannot tell which part a pixel belongs to. It
is given the hovered part's boxes, widened by at least 4 mm (more when zoomed out), and colours every edge inside them. Any part
within that margin is caught. 0018 already had to special-case the close view for the same reason. As M3 puts more parts close
together, it will happen more often.

The game will also need to point things out itself, not only on hover. Kieron, 17 Dec 2026: "we may wish to randomly highlight things
anyway in code to show slots you can put things in, or highlight 'this one is the hdd' in tutorials". The edge pass has one colour
and room for 16 boxes, so it can't show several highlights at once, or in different colours.

## Proposed outcome

1. **Hovering colours exactly the part.** When the player points at a part, that part, and only that part, is named and coloured
   yellow, edges included, at every zoom from the closest to the whole bench, and in the close view. Kieron: "when you hover over a
   part, we identify what you're hovering over, and that part colours yellow". Nothing next to it changes colour, however close it is.
2. **The two known cases are fixed and tested:** the sticker and the inlet, and the slot covers and the card's bracket. So is a case
   with two parts touching, which has nothing to do with these two.
3. **Each part supports an outline and a tint, each on or off with a colour of its own.** The outline is the part's edge lines;
   the tint is a coloured wash over its surfaces. That is all the part knows. Game logic sets them, for its own reasons, and the
   picture shows them exactly. This change has one user, hover: pointing at a part sets its outline and its tint on and yellow, as
   hover looks today, and pointing away sets both off. Kieron, 17 Dec 2026: "we just support hover for now - at part level it is
   irrelevant, we implement support for outlines and on/off and colour", and, on a tint: "I'm thinking that would actually be better
   visual than 'selected is just the border'". A tint reads better than a one-pixel border on a part that is small or seen edge-on.
   Several parts can be outlined or tinted at once, each in its own colours. Later changes set them for their own reasons without
   redoing this: selecting a part (purple, Kieron's example, perhaps as a tint), the slots a held part fits, a tutorial pointing at
   "this one is the hard disk", perhaps a faulty part in an easy-grade job.
4. **Built in pieces, as parts are developed.** This change gives parts their outline and tint, and moves hover onto them. Anything
   with a tagged mesh can be outlined and tinted the same way, physical slots included: the ISA socket ("ISA slot") or a drive bay.
   Nothing here rules that out. What comes later is the game logic that uses it, such as lighting up the slots a held part fits, with
   the change that brings refitting, or tutorial highlights with tutorials. A slot that is only a named point, with no mesh, needs
   something drawn there first, which that change decides. Kieron, 17 Dec 2026: "there's nothing inherent in this change that
   precludes the physical slots from having highlights", though not every model is given them here.
5. **The outline and tint belong to the part.** Kieron suggested moving the highlight logic into the part itself, since everything that can be
   highlighted will become a part. Their state is the part's, and the part knows its own meshes. Until the dressing on the case (the
   sticker, the slot covers and so on) has become parts, each labelled piece of dressing has an outline and a tint in the same way.
6. **Blender says what can be highlighted; the game says how.** Kieron, 17 Dec 2026: "have blender tag the components that should
   be highlighted and our code sets the colour of those edges". The tag is the one each hoverable part already carries in its model,
   its `label`, and it stays the one source: a part's outline and tint cover the meshes under its tag, and the game sets their
   colours. The edges themselves are still worked out from the picture, not drawn in Blender, because the outline of a round part
   (a fan, a screw, the cable) changes as the case turns.

## Affected users and systems

- **Players:** no more yellow on parts they aren't pointing at. Otherwise hover looks and works as today.
- **Godot layer (`src/Game`):** `Outlines`, `PartPicker` and the hover code in the bench and the close view (`HandView`).
- **Shaders:** `shaders/outline.gdshader`, which today holds the box test.
- **Tests:** the in-engine and frame tests for hover and outlines, among them `CardHoverTest`, which checks the boxes today.
- **Later changes:** refitting (lighting up slots), tutorials, and the change that makes the case's dressing into parts.

## Constraints

- **Built after 0019 (part folders)**, which changes where the parts and their meshes come from. It is not to be built now; Kieron
  decides when.
- **The look stays as it is:** black edge outlines, one pixel wide, at 640x480, with yellow for hover. The frame tests keep passing
  except where the bleed is gone.
- **The Compatibility renderer (OpenGL 3),** on which the game runs today. Switching renderers is a separate decision, due at M3
  planning.
- **60 fps or better** on the laptop's GPU, with several highlights shown at once.
- **Tested the way the project tests:** the frame tests run in CI's software renderer, and each known case has a failing test first.

## Open questions

None. Decided by Kieron, 17 Dec 2026, for when selection arrives: "hover supersedes selected". A selected part that is hovered
shows yellow, and when the pointer leaves it shows purple again, not off. Applying that is the game logic's job, not the part's, but
this change must leave room for it, so that ending a hover doesn't lose an outline or tint set for another reason. The colours for other reasons, and how a slot is drawn, are decided by the changes that need them.
