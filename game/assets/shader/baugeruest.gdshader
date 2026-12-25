shader_type spatial;
render_mode cull_disabled;
// Holz, Hanf und Eisen des Baugerüsts (requisiten/baugeruest.glb), alle Teile einer Form in einem MultiMesh.
// UV in Metern: x längs der Faser, y um das Holz herum. COLOR.r: 0 Holz, 0,5 Eisen, 1 Hanf. COLOR.g: 1, an den Stirnseiten dunkler.
instance uniform float frisch = 0.0; // gesägte Bohlen sind heller als geschälte Stämme
uniform vec3 holz_dunkel : source_color = vec3(0.37, 0.265, 0.165);
uniform vec3 holz_hell : source_color = vec3(0.55, 0.415, 0.265);
uniform vec3 hanf : source_color = vec3(0.70, 0.575, 0.37);
uniform vec3 eisen : source_color = vec3(0.20, 0.19, 0.18);
varying vec2 faser;
varying flat vec3 wurf; // je Teil fest

float zufall(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

float rauschen(vec2 p) {
	vec2 i = floor(p), f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(zufall(i), zufall(i + vec2(1.0, 0.0)), f.x), mix(zufall(i + vec2(0.0, 1.0)), zufall(i + vec2(1.0, 1.0)), f.x), f.y);
}

void vertex() {
	mat3 m = mat3(MODEL_MATRIX);
	// Die Vorlagen sind einen Meter lang und werden nur längs gestreckt: Die Maserung bleibt in Metern.
	faser = vec2(UV.x * max(length(m[0]), max(length(m[1]), length(m[2]))), UV.y);
	vec3 o = MODEL_MATRIX[3].xyz;
	wurf = vec3(zufall(o.xz + o.y), zufall(o.zy * 1.7 + o.x), zufall(o.yx * 2.3 + o.z));
	// Schräge Bünde kommen auch gespiegelt vor; dort liegt die Außenseite verkehrt herum.
	if (determinant(m) < 0.0) { NORMAL = -NORMAL; }
}

void fragment() {
	vec2 p = faser + wurf.xy * 17.0;
	// Aus der Ferne verschwindet die feine Zeichnung, bevor sie flimmert.
	float nah = clamp(1.6 - fwidth(faser.y) * 60.0, 0.0, 1.0);
	float maser = mix(0.5, rauschen(vec2(p.x * 2.2, p.y * 60.0)), nah), fleck = rauschen(p * vec2(1.3, 6.0));
	vec3 farbe = mix(holz_dunkel, holz_hell, clamp(0.25 + 0.45 * frisch + 0.35 * (wurf.z - 0.5) + 0.45 * (maser - 0.5) + 0.35 * (fleck - 0.5), 0.0, 1.0));
	if (COLOR.r > 0.75) {
		float strick = 0.5 + 0.5 * sin((faser.y + 0.35 * faser.x) * 520.0);
		farbe = hanf * mix(0.88, 0.62 + 0.45 * strick, nah) * (0.9 + 0.2 * wurf.x);
	} else if (COLOR.r > 0.25) {
		farbe = eisen;
	}
	ALBEDO = farbe * COLOR.g;
	ROUGHNESS = 0.92;
	SPECULAR = 0.25;
}
