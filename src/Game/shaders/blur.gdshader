// A soft blur of everything drawn behind it: the bench, while a part is held in the hand view (0018).
// A full-screen canvas rectangle reads the frame so far (the 3D scene) and writes it back blurred: a ring of
// taps round each pixel, each read from a small mip level of the frame so a few taps give a wide, smooth blur.
// It only reads what is behind it, so the held part, drawn on the layer above, is never touched.
shader_type canvas_item;

uniform sampler2D screen_texture : hint_screen_texture, filter_linear_mipmap, repeat_disable;
uniform float radius = 6.0; // how far, in pixels of the 640x480 frame, the taps reach
uniform float lod = 2.0; // which mip level each tap reads: higher is softer

const int RING_TAPS = 8;

void fragment() {
	vec2 px = SCREEN_PIXEL_SIZE;
	vec3 sum = textureLod(screen_texture, SCREEN_UV, lod).rgb;
	for (int i = 0; i < RING_TAPS; i++) {
		float angle = 6.2831853 * float(i) / float(RING_TAPS);
		vec2 offset = vec2(cos(angle), sin(angle)) * radius * px;
		sum += textureLod(screen_texture, SCREEN_UV + offset, lod).rgb;
		sum += textureLod(screen_texture, SCREEN_UV + offset * 0.5, lod).rgb;
	}
	COLOR = vec4(sum / float(1 + 2 * RING_TAPS), 1.0);
}
