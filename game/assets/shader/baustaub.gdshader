shader_type spatial;
render_mode unshaded, shadows_disabled, depth_draw_never;
// Staubwolken der Baustelle (S2-8 Runde 11): alle Wolken einer Baustelle in einem MultiMesh, Bahnen in BauStaub.cs.
// INSTANCE_CUSTOM: Deckung, Helligkeit, Saat, frei. Ohne Tiefenabfrage; am Boden läuft der Staub über die Höhe aus.
// S2-14: Die Dämmerung ändert nur die Farbe, nie die Deckung.
uniform float nacht = 0.0;
uniform float grund = -1000.0;
uniform float uhr = 0.0;
uniform sampler2D muster : hint_default_white, repeat_enable, filter_linear_mipmap;
varying vec3 ort;
varying vec3 lokal;
varying flat vec3 wolke;

void vertex() {
	wolke = INSTANCE_CUSTOM.xyz;
	// Jede Wolke bekommt eigene Beulen, damit keine Kugelreihe entsteht.
	vec3 n = VERTEX;
	float s = wolke.z * 43.0;
	float beule = sin(n.x * 3.3 + s) * sin(n.y * 2.9 + s * 1.7) + 0.7 * sin(n.z * 4.1 + s * 2.3) * sin(n.x * 2.2 - s);
	VERTEX += n * beule * 0.09;
	lokal = n;
	ort = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	float puff = wolke.x;
	vec2 lage = lokal.xy + lokal.zy * vec2(0.8, 0.35);
	float m = texture(muster, lage * 0.27 + vec2(wolke.z * 7.3, wolke.z * 3.1 - uhr * 0.006)).r;
	float saum = max(dot(NORMAL, VIEW), 0.0);
	// Dichter Kern, ausgefranster Rand. Beim Vergehen löst sich die Wolke vom Rand her auf.
	float rand = smoothstep(0.20, 0.70, saum + (m - 0.5) * 0.45 - (1.0 - puff) * 0.35);
	vec3 welt = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz;
	float licht = 0.74 + 0.26 * clamp(welt.y * 0.6 + 0.45, 0.0, 1.0) + 0.10 * dot(welt, vec3(0.52, 0.0, 0.40));
	licht *= 0.84 + 0.32 * m;
	vec3 tag = vec3(0.50, 0.385, 0.26) * (1.0 + wolke.y) * licht;
	ALBEDO = mix(tag, vec3(0.048, 0.052, 0.064), sqrt(nacht));
	ALPHA = clamp(rand * min(puff * 1.25, 1.0), 0.0, 0.985) * smoothstep(grund, grund + 0.35, ort.y);
}
