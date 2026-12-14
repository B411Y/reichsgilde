// UV-Decal der Kopfhaut. Eigener Materialparameter für die vom Bart unabhängige Haarfarbe.
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_back;
uniform sampler2D ansatz : filter_linear_mipmap, repeat_disable;
uniform vec4 haarfarbe = vec4(0.12, 0.08, 0.05, 1.0);

void fragment() {
	vec3 maske = texture(ansatz, UV).rgb;
	ALBEDO = haarfarbe.rgb * mix(0.36, 0.94, maske.g);
	ALPHA = 0.95 * maske.r;
	ROUGHNESS = 0.85;
	SPECULAR = 0.12;
}
