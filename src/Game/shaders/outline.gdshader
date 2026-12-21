// A near-black edge round every part (R9), drawn as a screen-space pass. A full-screen quad in front
// of the camera reads the depth buffer and darkens a pixel when
//   - a neighbour (up, down, left or right) is clearly nearer: the pixel lies just outside a silhouette
//     edge of a part, or of a part standing in front of another; or
//   - the surface folds inwards at the pixel (read from the positions the depth buffer gives): a
//     valley where two surfaces meet, such as the case meeting the bench. Only valleys, and only
//     sharp ones: a ridge gets no line, so an edge never carries a line on both of its sides.
// One screen pixel wide whatever the distance, because it works on the 640x480 frame itself. It needs
// no back faces, which our models leave out, and no normals buffer, which Compatibility has not got.
// `enabled` off draws nothing (while the view is dragged).
shader_type spatial;
render_mode unshaded, depth_test_disabled, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

uniform sampler2D depth_texture : hint_depth_texture, filter_nearest, repeat_disable;
uniform bool enabled = true;
uniform float jump = 0.03; // how much nearer (as a fraction of the distance) a neighbour must be
uniform float bend = 0.30; // tan of half the angle a surface must turn within one pixel to count as a valley
uniform vec4 outline_colour : source_color = vec4(0.02, 0.02, 0.03, 1.0);
// The hovered part: its edges are drawn in `highlight_colour`. The part is `highlight_count` boxes in its own space
// (`highlight_min[i]` to `highlight_max[i]`, one per mesh, reached through `highlight_to_local`), each widened by
// `highlight_margin` metres so the pixel just outside its silhouette counts.
uniform bool highlight_on = false;
uniform mat4 highlight_to_local = mat4(1.0);
uniform int highlight_count = 0;
uniform vec3 highlight_min[16];
uniform vec3 highlight_max[16];
uniform float highlight_margin = 0.004;
// A part held close has small pieces side by side: the margin shrinks with the distance all the way, and a line where one piece stands on another is the upper one's.
uniform bool highlight_close_up = false;
uniform vec4 highlight_colour : source_color = vec4(1.0, 0.85, 0.2, 1.0);

// The slots a held part can go in (the hint): `slot_count` boxes in world space (`slot_min[i]` to `slot_max[i]`); an edge pixel inside one is drawn in `highlight_colour` too.
uniform int slot_count = 0;
uniform vec3 slot_min[16];
uniform vec3 slot_max[16];

// Compatibility stores depth as 0..1 across OpenGL's -1..1 clip range.
vec3 view_position(vec2 uv, mat4 inv_proj) {
	float d = texture(depth_texture, uv).x;
	vec4 p = inv_proj * vec4(uv * 2.0 - 1.0, d * 2.0 - 1.0, 1.0);
	return p.xyz / p.w;
}

void vertex() {
	POSITION = vec4(VERTEX.xy, 0.0, 1.0);
}

void fragment() {
	if (!enabled) {
		discard;
	}
	vec2 px = 1.0 / VIEWPORT_SIZE;
	vec2 uv = SCREEN_UV;
	vec3 c = view_position(uv, INV_PROJECTION_MATRIX);
	vec3 l = view_position(uv - vec2(px.x, 0.0), INV_PROJECTION_MATRIX);
	vec3 r = view_position(uv + vec2(px.x, 0.0), INV_PROJECTION_MATRIX);
	vec3 u = view_position(uv - vec2(0.0, px.y), INV_PROJECTION_MATRIX);
	vec3 d = view_position(uv + vec2(0.0, px.y), INV_PROJECTION_MATRIX);
	float dist = -c.z;
	float nearest = -max(max(l.z, r.z), max(u.z, d.z));
	float farthest = -min(min(l.z, r.z), min(u.z, d.z));
	bool silhouette = dist - nearest > jump * dist;
	// Walking across the pixel, the surface turns by the angle between the two steps; the ratio of
	// the second difference to the span is tan(half that angle), and zero on a flat surface.
	float bend_x = length(l + r - 2.0 * c) / max(length(r - l), 0.00001);
	float bend_y = length(u + d - 2.0 * c) / max(length(d - u), 0.00001);
	// The pixel lies in a valley when it is farther than the midpoint of its neighbours' view depths.
	float fold_x = (l.z + r.z) * 0.5 - c.z;
	float fold_y = (u.z + d.z) * 0.5 - c.z;
	bool valley = (fold_x > 0.0 && bend_x > bend) || (fold_y > 0.0 && bend_y > bend);
	bool crease = farthest - dist < jump * dist && valley;
	if (!(silhouette || crease)) {
		discard;
	}
	vec3 colour = outline_colour.rgb;
	if (highlight_on) {
		// An edge pixel belongs to the nearer of its neighbours when it lies outside a silhouette.
		vec3 on = c;
		if (silhouette || highlight_close_up) {
			on = l;
			if (r.z > on.z) { on = r; }
			if (u.z > on.z) { on = u; }
			if (d.z > on.z) { on = d; }
		}
		vec3 local = (highlight_to_local * INV_VIEW_MATRIX * vec4(on, 1.0)).xyz;
		// widened by the distance of the part's own pixel, not of this one: beside a silhouette this pixel can be the far wall of the world
		float margin = highlight_margin * (highlight_close_up ? -on.z : max(1.0, -on.z));
		for (int i = 0; i < highlight_count; i++) {
			if (all(greaterThan(local, highlight_min[i] - margin)) && all(lessThan(local, highlight_max[i] + margin))) {
				colour = highlight_colour.rgb;
			}
		}
	}
	if (slot_count > 0) {
		// the same pixel the part's own edges are judged by: the nearer of the neighbours beside a silhouette
		vec3 beside = c;
		if (silhouette) {
			beside = l;
			if (r.z > beside.z) { beside = r; }
			if (u.z > beside.z) { beside = u; }
			if (d.z > beside.z) { beside = d; }
		}
		vec3 world = (INV_VIEW_MATRIX * vec4(beside, 1.0)).xyz;
		float slot_margin = highlight_margin * max(1.0, -beside.z);
		for (int i = 0; i < slot_count; i++) {
			if (all(greaterThan(world, slot_min[i] - slot_margin)) && all(lessThan(world, slot_max[i] + slot_margin))) {
				colour = highlight_colour.rgb;
			}
		}
	}
	ALBEDO = colour;
	ALPHA = 1.0; // keeps the pass in the transparent queue, after the depth buffer is complete
}
