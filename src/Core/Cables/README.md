# `PcShop.Core.Cables`

The machine's cables (change 0038): the connectors a part's data gives, the cable types, the cables a machine has for its parts' connectors, the hint-level switch, and the router and checker that lay a cable (`ICableRouter`, `GridRouter`, `CableCheck`).

Where code goes: `docs/project-structure.md`.

`GridRouter` lays one cable at a time round the parts and the cables already laid, which never move; `CableRequest` and `RouteResult` are plain data and the router keeps no state, so it runs the same on a worker thread as on the main one. A cable's plug that is boxed in, or lies inside a laid cable's clearance, gives no route and says why. Cables are laid in an order that suits the plugs: two plugs side by side are laid the nearer first, or the first cable's run passes over the second's exit and closes it. `CableCheck` finds cables that overlap, pass through a part or leave the case, and the sharpest turn of a path (limit `CableCheck.TurnLimitDegrees`).
