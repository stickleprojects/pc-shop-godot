// The rim round a highlighted cable (change 0038): a box mesh, centred on its origin, grown by `rim_width` on every side and drawn from its back faces only, so that what shows is a band round
// the box's own shape.
shader_type spatial;
// It is transparent (it writes ALPHA) and writes no depth, so that it casts no shadow: the cable's shadow on the board would otherwise change with the pointer.
render_mode unshaded, cull_front, shadows_disabled, depth_draw_never;

uniform vec4 rim_colour : source_color = vec4(1.0, 0.85, 0.2, 1.0);
uniform float rim_width = 0.0015;

void vertex() {
	VERTEX += sign(VERTEX) * rim_width;
}

void fragment() {
	ALBEDO = rim_colour.rgb;
	ALPHA = 1.0;
}
