// Die Flamme der Kerze am Würfeltisch (WuerfelFormen.Flamme), als kleiner leuchtender Körper gerechnet: Der Blickstrahl läuft durch die Tropfenform und sammelt
// ihr Leuchten ein. So stimmt sie aus jedem Winkel, auch steil von oben, und ihr unteres Ende bleibt am Docht. Neigung, Höhe und Helligkeit kommen aus derselben
// Rechnung wie das Licht (WuerfelModell.Flamme): Flamme, Schatten und Wachs bewegen sich miteinander. Das Netz ist ein Kasten um die Flamme, sein Ursprung der Docht.
// Alle anderen Feuer des Spiels zeichnet flamme_sim.gdshader.
shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, fog_disabled, shadows_disabled;

uniform vec2 neigung = vec2(0.0); // so weit steht die Spitze neben dem Docht (X, Z)
uniform float hoehe = 0.44;
uniform float breite = 0.062;     // halbe Breite an der dicksten Stelle
uniform float helle = 1.0;

const int SCHRITTE = 20;

varying vec3 ort;
varying vec3 auge;

void vertex() {
	ort = VERTEX;
	auge = (inverse(MODEL_MATRIX) * vec4(CAMERA_POSITION_WORLD, 1.0)).xyz;
	if (PROJECTION_MATRIX[3][3] == 1.0) {
		// Kamera ohne Fluchtpunkt (Büste der Leiste): Alle Blickstrahlen laufen gleich, sonst säße die Flamme neben dem Docht
		auge = VERTEX - normalize(inverse(mat3(MODEL_MATRIX)) * -INV_VIEW_MATRIX[2].xyz) * 8.0;
	}
}

void fragment() {
	// Nur das Stück des Blickstrahls in einer Hülle (Ellipsoid) um die Flamme, damit die Schritte klein bleiben
	vec3 blick = normalize(ort - auge);
	vec3 mitte = vec3(neigung.x * 0.35, hoehe * 0.47, neigung.y * 0.35);
	vec3 halb = vec3(breite * 2.0 + abs(neigung.x) * 0.75, hoehe * 0.62, breite * 2.0 + abs(neigung.y) * 0.75);
	vec3 o = (auge - mitte) / halb;
	vec3 d = blick / halb;
	float a = dot(d, d);
	float b = dot(o, d);
	float w = b * b - a * (dot(o, o) - 1.0);
	if (w <= 0.0) discard;
	w = sqrt(w);
	float von = (-b - w) / a;
	float schritt = 2.0 * w / a / float(SCHRITTE);
	vec3 licht = vec3(0.0);
	float durch = 1.0; // was dahinter noch zu sehen ist
	for (int i = 0; i < SCHRITTE; i++) {
		vec3 p = auge + blick * (von + (float(i) + 0.5) * schritt);
		float h = p.y / hoehe; // 0 am Docht, 1 an der Spitze
		if (h <= -0.06 || h >= 1.0) continue;
		float dick = 2.7 * sqrt(h + 0.06) * pow(1.0 - max(h, 0.0), 1.1);
		float r = length(p.xz - neigung * pow(max(h, 0.0), 1.6)) / max(breite * dick, 0.004); // 0 in der Achse, 1 am Rand
		float dicht = exp(-1.1 * r * r * r) * smoothstep(-0.06, 0.05, h) * (1.0 - smoothstep(0.78, 0.99, h));
		// Unten durchsichtig mit blauem Saum, der Leib hellgelb, Mantel und Spitze orange
		float leib = smoothstep(0.05, 0.32, h);
		vec3 kern = mix(vec3(1.0, 0.74, 0.36), vec3(1.0, 0.55, 0.17), smoothstep(0.45, 0.95, h));
		vec3 glut = mix(kern, vec3(1.0, 0.36, 0.06), smoothstep(0.35, 1.35, r)) * mix(0.35, 3.4, leib) * mix(1.0, 0.45, smoothstep(0.7, 1.0, h));
		glut += vec3(0.03, 0.08, 0.40) * (1.0 - smoothstep(0.0, 0.2, h)) * smoothstep(0.5, 1.1, r);
		float deckt = 1.0 - exp(-dicht * schritt * mix(16.0, 34.0, leib));
		licht += durch * deckt * glut;
		durch *= 1.0 - deckt;
	}
	ALBEDO = licht * helle;
	ALPHA = 1.0 - durch;
}
