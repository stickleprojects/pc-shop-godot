// The colour limit (R6): reads the finished frame and leaves only the allowed colours on screen.
// Mode 0 snaps each colour to the nearest of the 256 palette colours through a lookup texture
// (tools/make_palette_lut.py: 32 slices of 32x32, slice = blue, x = red, y = green, 5 bits each).
// Mode 1 cuts each channel to `levels` levels.
shader_type canvas_item;

uniform sampler2D screen_texture : hint_screen_texture, filter_nearest, repeat_disable;
uniform sampler2D palette_lut : filter_nearest, repeat_disable;
uniform int mode = 0;
uniform float levels = 8.0;

void fragment() {
	vec3 colour = clamp(texture(screen_texture, SCREEN_UV).rgb, 0.0, 1.0);
	if (mode == 0) {
		vec3 step5 = floor(colour * 31.0 + 0.5);
		vec2 uv = vec2((step5.b * 32.0 + step5.r + 0.5) / 1024.0, (step5.g + 0.5) / 32.0);
		COLOR = vec4(texture(palette_lut, uv).rgb, 1.0);
	} else {
		COLOR = vec4(floor(colour * (levels - 1.0) + 0.5) / (levels - 1.0), 1.0);
	}
}
