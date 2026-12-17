<!-- extends -->
Why: Kieron, 18 Dec 2026 (this project only). A PR body's `## Notes` are FYI that the review reads anyway, so it
lists them and escalates what gives concern. On #128 the drive cage item sat under "Descope: needs approval" by
mistake, and the review opened a thread only Kieron could close.

<!-- append: Passes -->
7. **PR body Notes and the Descope heading (this project):** <!-- rule: review.pr-notes-fyi -->
   - **Notes are FYI.** Read every item under the PR body's `## Notes`. List them briefly in the summary (one line each). Raise a finding only for an item that gives real concern, for example one that hides a requirement or acceptance criterion the PR does not deliver, or a risk. Give it the usual severity and say who decides. <!-- rule: review.pr-notes-escalate -->
   - **"Descope: needs approval" is only for a gap.** It is for a requirement or acceptance criterion the PR does not deliver. When the PR body lists an entry under that heading that is plainly not such a gap (a note, a follow-up for a later change, a doubt), open no descope thread for it (this overrides pass 5's "Post one for each entry the PR body lists under **Descope: needs approval**, too" for such entries). Add a summary line asking the owner to move it to `## Notes`. <!-- rule: review.descope-heading-gaps-only -->
<!-- /append -->
