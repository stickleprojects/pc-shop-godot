# Definition of done: this repo's rows

On top of `.sdlc/templates/definition-of-done.md`; a row here replaces the framework's row of the same kind.

Why (Kieron, 21 Dec 2026, after the 0038 cables playthrough found ten faults and 0036 had no acceptance testing either): "the dev should be at least manually testing it once developed, every piece of code they have to write (like the routing) should be proven in appropriate tests, formulae dont need godot mouse testing but drop and disconnect etc clearly do".

| Kind of work | Done means |
|---|---|
| Any code | New or changed behaviour has tests that fail without the change. Every first-party file is linted, formatted and type-checked; exclusion lists name only vendored or generated code. Coverage per suite doesn't go down. **Every piece of code written is proven by a test at the right level:** a formula or rule in core (xUnit, no engine); an interaction in engine (below). |
| UI | Behaviour a user sees is tested through the UI: widget, input or end-to-end tests that click, type and read what's shown, not only the model beneath it. Text and controls are readable: contrast and size are checked, not only that they exist. **Every interaction the change adds (click, drag, drop, plug, unplug, replug, a refusal shown) has an in-engine test that drives it through the real mouse input**, started with `StartAt.*` at `TestClock.Fast`, and showing only what the engine adds, not a core rule again (`docs/review-rules.md` rule 9). Formulae need no mouse test. **The developer has run the feature themselves before handing it back** (headless in-engine run, frame run, or, where a window is needed, the window Kieron agrees to) and has exercised each interaction it adds. The report lists each interaction and the test that proves it. |
