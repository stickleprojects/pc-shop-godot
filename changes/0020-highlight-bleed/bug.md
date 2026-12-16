# Bug: Pointing at the rating sticker also lights up the power inlet beside it

Found by: Kieron
Product owner: Kieron
Came from: 0017-visible-psu-and-drive

## What happens

On the bench, pointing at the rating sticker on the back of the PC names it and turns its edges yellow, but
edges beside the sticker turn yellow too. Kieron, 17 Dec 2026, after the same fault on the graphics card's
gold contacts was fixed in 0018: "we have a similar bleeding problem with the sticker on the back".

From the model, the edges beside it are the top of the power inlet and of the hole it shows through. They start
1 mm below the sticker. The highlight colours every edge inside the sticker's box widened by at least 4 mm, and
by more when the camera is over a metre away, so it takes them in.

This has not been pictured yet: the first step of the fix is a test that shows it.

## What should happen

Only the edges of the part under the pointer turn yellow. This holds on the bench for any two parts that lie close
together, not only for the sticker. A part's own edge must still be yellow all the way round, from the closest
zoom to the whole bench in view.

## Steps to reproduce

1. Start the game and accept the job.
2. Turn the case round so that its back faces you, and zoom in on the power supply.
3. Choose the hand and point at the rating sticker, above the power inlet.
4. Look at the edges of the inlet just below the sticker: they are yellow as well.

It depends only on where the parts are, so it should happen every time.

## Where seen

The build of PR #101 (0018) at f988e5d, on Kieron's laptop (Linux). 0018 changes the highlight in the close view only, so
the bench on `main` should show the same.
