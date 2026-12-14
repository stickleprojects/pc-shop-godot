# Model data

The game reads positions, limits and names from the models, not from code. The models are built by
`tools/make_models_blend.py` into `assets/models/models.blend` and exported by `tools/export_gltf.py`
to `.glb` files (committed). `PcShop.Core.ModelData` validates the values below; each parser returns
a value or an error that names the key.

Blender custom properties export as glTF extras, and Godot imports them as the node's `extras`
metadata. Godot allows no dots in node names, so `screw.M3.01` in Blender is the node `screw_M3_01`
in Godot (`ModelNames`). Extras keys keep their dots.

## Extras

| Key | On | Value | Meaning |
|---|---|---|---|
| `view.closed` | `case_at_desktop` | five numbers | Eye minimum, maximum and start elevation in degrees (0 <= min <= start <= max <= 90), then zoom-out and zoom-in distance in metres (0 < zoom-in < zoom-out). Today `[0, 60, 22, 1.60, 0.62]`. |
| `label` | every hoverable part | non-empty text | The name shown while the part is hovered. |
| `cover.travel` | `cover` | positive number | Metres the cover slides back along its rails (away from the bezel) to come off. Today `0.42`. |

Labelled parts (a child mesh of the case unless noted): 5.25-inch drive bay (`bay_525_upper`,
`bay_525_lower`), 3.5-inch drive bay (`bay_35`), `leds`, `key_lock`, `power_switch`, `reset_button`,
`turbo_button`, `front_vents`, Power supply fan (`psu_fan_grille`), Power supply vents (`psu_vents`),
Rating sticker (`psu_sticker`), Keyboard socket (`keyboard_socket`), Expansion slot covers
(`slot_covers`), Card bracket connectors (`card_connectors`); and the roots `cover` ("Cover") and
`screw_m3` ("Screw"). The case body, the bench and the backdrop carry no label.

## Named points (empties)

| Node (Blender name) | On | Meaning |
|---|---|---|
| `screw.M3.01` to `screw.M3.05` | `case_at_desktop` | Where each screw sits (the screw model's origin goes there). |
| `bay_upper`, `bay_lower`, `floppy`, `psu_fan` | `case_at_desktop` | Attachment points for later changes. |
| `case_origin` | `bench` | Where the case stands. |
| `place.cover_background` | `bench` | Where the cover's origin goes, and how it is turned (the empty's rotation), when it rests in the background: standing on its back edge and leaning against the wall behind the bench, ribbed top towards the eye, to the right of the case and clear of it however the case is turned, in view at the whole-bench zoom. The cover is put there off the turntable, so turning the case leaves it still. Where it comes back to is not a point: it is the cover's slide-off place on the rails' line (`cover.travel`), at the case's yaw. |

The bench top is at z = 0 in Blender; the case stands on it. `backdrop` is a child mesh of `bench`: a plain wall 4.0 m
wide and 2.4 m tall (z from -0.8 to 1.6) whose front face is 0.85 m behind the case's axis (`BACKDROP_FRONT` in
`tools/make_models_blend.py`). That distance clears the cover's slide-off place at any yaw: the cover's far corner is
0.68 m from the axis (`cover.travel` of 0.42 plus the case's back panel), so there is 0.17 m to spare, and the
cover's whole trip to the background stays in front of the wall. The bench top runs back to the wall, so the cover
in the background stands on it, 1 cm short of the wall. The wall is big enough that, at the whole-bench zoom and
any elevation, the frame never shows past its edges. Move the wall and the tests
(`CoverTest`, `CameraTest`) say whether the cover or the view still fits.

## Textures

Small pixel textures (vents, slot-cover ribs, the cover's ribs, the screw head's cross, the power
supply's rating sticker, which is our own generic design with no brand) are painted in
`tools/make_models_blend.py` and packed into the `.glb` files, sampled nearest-neighbour.
