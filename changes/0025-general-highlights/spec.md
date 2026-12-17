# Spec: Highlight exactly the part, and anything the game points out

<!-- Stage 2 (Design). Generated from intent.md with the policy skills applied.
Reviewed by the product owner; flagged concerns resolved with policy owners. -->

Intent: ./intent.md

## Summary

Hover highlights exactly the part under the pointer: its edge lines and its surfaces turn yellow, and nothing beside it changes colour, at every zoom and in the close view. To get there, each part (and, until the case's dressing becomes parts, each labelled piece of dressing) owns an outline and a tint, each on or off with its own colour, and covers the meshes under its `label` tag. The edge pass colours edges by which part a pixel belongs to, instead of by boxes around the hovered part, so several parts can be outlined and tinted at once in different colours. Hover is the only user: pointing at a part sets its outline and tint on and yellow, pointing away sets them off. State set for another reason survives the end of a hover. The look (black one-pixel edges at 640x480, yellow for hover) and the Compatibility renderer stay.

## Requirements

- R1. Pointing at a part colours that part yellow, edges and surfaces, and no other part: nothing beside it changes colour however close it is, at every zoom from the closest to the whole bench, and in the close view.
- R2. The known bleed cases are fixed, each with a test written first that failed before the fix: pointing at the rating sticker does not outline the power inlet; pointing at the expansion slot covers does not outline the graphics card's bracket; and two touching parts, unrelated to those two, do not bleed into each other.
- R3. Each part has an outline and a tint, each independently on or off and each with its own colour. The outline is the part's edge lines; the tint is a coloured wash over its surfaces. Several parts can be outlined or tinted at once, each in its own colours, and the picture shows exactly the state set.
- R4. Hover sets the pointed-at part's outline and tint on and yellow, and pointing away sets both off. Which parts hover applies to, for each tool, is unchanged (0008, R2 to R4).
- R5. The outline and tint cover the meshes under the part's `label` tag, which is the one source of what can be highlighted. Any tagged mesh, a physical slot such as the ISA slot or a drive bay included, can be outlined and tinted the same way. The edges are worked out from the rendered picture, not drawn in Blender.
- R6. The outline and tint state belongs to the part, which knows its own meshes; the hover code only sets that state. Each labelled piece of case dressing (the sticker, the slot covers and so on) has an outline and a tint in the same way.
- R7. Ending a hover does not lose an outline or tint set for another reason: a part highlighted for a reason other than hover keeps that state, and its own colours, when hover leaves it.
- R8. The look is unchanged: black edge outlines one pixel wide at 640x480, yellow for hover, drawn under the Compatibility renderer (OpenGL 3), and the game holds 60 fps or better with several highlights shown at once.

## Acceptance criteria

- AC1 (R1): In engine, with the pointer moved over a part, the part's meshes show the yellow tint and the edge pass draws that part's edges yellow, and no other part's meshes or edges are yellow.
- AC2 (R1): A frame test, rendering in CI's software renderer, hovers a part at the closest zoom, at an intermediate zoom and at the whole-bench zoom and, at each, finds yellow edge pixels and yellow surface pixels only on that part, and no other part tinted or outlined.
- AC3 (R1): A frame test in the close view (`HandView`) hovers a part and finds yellow edge and surface pixels only on that part, with no special case for the close view.
- AC4 (R2): A frame test points at the rating sticker on the back of the case and finds no yellow on the power inlet below it. It was committed failing before the fix.
- AC5 (R2): A frame test points at an expansion slot cover on the back and finds no yellow on the graphics card's bracket beside it. It was committed failing before the fix.
- AC6 (R2): A frame test hovers one of two touching parts, neither of them the cases in AC4 and AC5, and finds yellow only on the hovered one. It was committed failing before the fix.
- AC7 (R3): In engine, a part's outline and tint are set on and off independently, each with its own colour, and the part reports the state set.
- AC8 (R3): A frame test sets outline and tint on three parts at once in three different colours, with one part outlined only and another tinted only, and finds each shown exactly as set and no other part coloured.
- AC9 (R4): In engine, through the mouse, moving the pointer onto a part sets its outline and tint on and yellow, and moving it off sets both off. For each tool the game has, and with none selected, the parts that take hover are the same as before this change (the 0008 R2 to R4 cases): those parts get outline and tint on and yellow, the others get nothing. For example, with the screwdriver selected, pointing at the cover sets nothing.
- AC10 (R5): In engine, a part's outline and tint apply to exactly the meshes under its `label` tag, and a tagged mesh that is a physical slot (the ISA slot, or a drive bay if the model has one) is outlined and tinted by the same call.
- AC11 (R5): A frame test shows the edges of a round part (a fan, a screw or the cable) at two case rotations, both worked out from the rendered picture with no edge geometry from Blender: the outline follows the silhouette in each.
- AC12 (R6): In engine, the hover code sets state only through the part's outline and tint, and a test setting the state on a part without hover shows it in the picture.
- AC13 (R6): In engine, each labelled piece of case dressing (the sticker and the slot covers among them) takes an outline and a tint, shown in a frame test.
- AC14 (R7): In engine, a part outlined and tinted purple for another reason, then hovered and un-hovered, shows yellow while hovered and its purple outline and tint after, and a part with none set shows none after hover ends.
- AC15 (R8): A frame test compares the edge outlines of an unhovered scene and the close view against reference images from CI's software renderer, or with a tolerance: black, one pixel wide at 640x480, and unchanged except where the bleed is gone.
- AC16 (R8): The game runs on the Compatibility renderer (OpenGL 3), and `make fps`, run by hand on the laptop's GPU with several highlights shown at once, averages 60 fps or better, and the result is recorded in the PR.
- AC17 (R1, R2, R3, R4, R5, R6, R7, R8): `make check` exits 0 with the in-engine and frame suites updated for the new behaviour, among them `CardHoverTest`, which no longer checks boxes.

## Policy concerns

None. Checked `sdlc-security-policy`: the change handles no user data, credentials, network access or external dependencies.

## Out of scope

- The game logic that uses highlights other than hover: selecting a part (purple), lighting up the slots a held part fits, tutorial highlights, and a faulty part in an easy-grade job. Each comes with the change that needs it, and picks its own colours.
- Applying "hover supersedes selected". That is the game logic's job when selection arrives; this change only leaves room for it (R7).
- Drawing a slot that is only a named point with no mesh; the change that needs it decides how.
- Giving every model its tag for highlighting; only the parts and dressing that hover needs are covered here.
- Switching renderers, and making the case's dressing into parts.
- Building it before 0019 (part folders) is done; Kieron decides when.
