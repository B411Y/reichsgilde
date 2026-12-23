shader_type spatial;
render_mode unshaded, shadows_disabled, depth_draw_never;
// Baustaub: alle Wolken einer Baustelle in einem MultiMesh. Neubau: Staubhülle aus BauHuelle.cs (S2-20), Umbau: einzelne Wolken aus BauStaub.cs.
// INSTANCE_CUSTOM: Verlauf über das Leben, Helligkeit, Saat, Spitzenalpha. Ohne Tiefenabfrage; am Boden läuft der Staub über die Höhe aus.
// S2-14: Die Dämmerung ändert nur die Farbe, nie die Deckung.
uniform float nacht = 0.0;
uniform float grund = -1000.0;
uniform float uhr = 0.0;
uniform sampler2D muster : hint_default_white, repeat_enable, filter_linear_mipmap;
varying vec3 ort;
varying vec2 blick;
varying flat vec4 wolke;

void vertex() {
	wolke = INSTANCE_CUSTOM;
	// Lage auf der Wolke quer zur Blickrichtung: in der Mitte 0, am Umriss Länge 1, y nach oben. So bleibt das Muster aus jeder
	// Richtung unverzerrt, und der Rand richtet sich nach dem Umriss statt nach der Wölbung.
	mat3 m = mat3(MODELVIEW_MATRIX);
	vec3 hoch = normalize(vec3(m[0].y, m[1].y, m[2].y));
	vec3 quer = vec3(m[0].x, m[1].x, m[2].x);
	quer = normalize(quer - hoch * dot(quer, hoch));
	vec3 n = normalize(VERTEX);
	blick = vec2(dot(n, quer), dot(n, hoch));
	ort = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	float m = texture(muster, blick * 0.46 + vec2(wolke.z * 7.3, wolke.z * 3.1 - uhr * 0.006)).r;
	float q = m - 0.5, r = length(blick);
	// Sehr weicher, unregelmäßiger Umriss (S2-18): Schon ab der Mitte wird es dünner, das Muster schiebt den Rand hin und her,
	// spätestens am Umriss ist Schluss. So fließen benachbarte Wolken ineinander.
	float rand = 1.0 - smoothstep(0.20 + 0.50 * q, 0.92 + 0.16 * q, r);
	// Unten dichter als oben, die Mitte etwas lichter.
	float dichte = (0.80 + 0.20 * m) * (1.0 - 0.32 * smoothstep(-0.45, 0.65, blick.y));
	float kern = 0.88 + 0.12 * smoothstep(0.0, 0.42, r);
	// Warmes Beige; oben heller als unten, damit die Wolken Form haben.
	vec3 tag = vec3(0.53, 0.42, 0.30) * (1.0 + wolke.y) * (0.84 + 0.28 * smoothstep(-0.7, 0.8, blick.y));
	ALBEDO = mix(tag, vec3(0.048, 0.052, 0.064), sqrt(nacht));
	// Spitzenalpha nach der Randberechnung: Der Rohbau dahinter bleibt immer zu sehen.
	ALPHA = rand * dichte * kern * wolke.x * wolke.w * smoothstep(grund, grund + 0.35, ort.y);
}
