// Haar H1 (Reichsgilde): aus der Charakter-Werkstatt (z_m1/zopf_leder.gdshader) uebernommen, eigener Code (MIT). Haarfarbe je Figur als Instanzparameter (linear), nicht global.
shader_type spatial;
// Lederband (wie NAHT_LEDER der Bartzopf-Szene, vom Nutzer fuer gut befunden), hier am Skelett des Straehnenzopfs.
render_mode cull_back;
uniform vec3 farbe : source_color = vec3(0.12, 0.062, 0.030);
uniform float windungen = 3.0;
float h21(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float vn(vec2 p) { vec2 i = floor(p); vec2 f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(h21(i), h21(i + vec2(1.0, 0.0)), f.x), mix(h21(i + vec2(0.0, 1.0)), h21(i + vec2(1.0, 1.0)), f.x), f.y); }
void fragment() {
	float wind = fract(UV.x + UV.y * windungen);
	float rand = smoothstep(0.0, 0.08, wind) * smoothstep(1.0, 0.92, wind);
	float korn = vn(UV * vec2(64.0, 24.0)) * 0.6 + vn(UV * vec2(160.0, 64.0)) * 0.4;
	float fleck = vn(UV * vec2(9.0, 3.0));
	vec3 c = farbe * (0.70 + 0.55 * korn) * (0.85 + 0.30 * fleck);
	c *= mix(0.30, 1.0, rand);
	c += vec3(0.05, 0.03, 0.015) * smoothstep(0.55, 0.0, abs(wind - 0.5)) * korn;
	ALBEDO = c;
	ROUGHNESS = mix(0.82, 0.5, korn * rand);
	SPECULAR = 0.3;
}
