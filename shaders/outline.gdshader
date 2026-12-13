// A black edge round a part (R9). Drawn over a part (its material overlay), it draws the part's
// faces again, each moved `pixels` screen pixels sideways in the direction it tilts and a little
// farther from the eye. The part's own faces hide all of it except a rim round the silhouette, and
// round any part standing out of another. It needs no back faces, which our models leave out (they
// are drawn from outside only). `enabled` off moves it off screen (while the view is dragged).
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled;

uniform bool enabled = true;
uniform float pixels = 1.0;
uniform float push_back = 0.001; // metres away from the eye: behind the part's own faces
uniform vec4 outline_colour : source_color = vec4(0.02, 0.02, 0.03, 1.0);

void vertex() {
	vec4 view = MODELVIEW_MATRIX * vec4(VERTEX, 1.0);
	vec3 normal = MODELVIEW_NORMAL_MATRIX * NORMAL;
	vec2 tilt = normal.xy; // the way the face leans
	// One pixel is 2 / viewport height of the clip space, times the distance from the eye.
	float shift = pixels * 2.0 * -view.z / (abs(PROJECTION_MATRIX[1][1]) * VIEWPORT_SIZE.y); // abs: Compatibility flips the projection
	view.xy += tilt * min(1.0 / max(length(tilt), 0.0001), 4.0) * shift;
	// Behind the face's own surface even where it is seen at a slant (there a sideways shift
	// changes the depth a lot): its slope, over the distance it moved.
	float slope = length(normal.xy) / max(abs(normal.z), 0.05);
	view.z -= push_back + 1.5 * shift * slope;
	POSITION = PROJECTION_MATRIX * view;
	if (!enabled) {
		POSITION = vec4(0.0, 0.0, -2.0, 1.0);
	}
}

void fragment() {
	ALBEDO = outline_colour.rgb;
}
