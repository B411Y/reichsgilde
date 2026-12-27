// Haarkarten des ahtnischen Geistlichen: Strähnen in Wuchsrichtung, unregelmäßige Spitzen am Rand, Glanz quer zur Strähne.
shader_type spatial;
render_mode cull_disabled, alpha_to_coverage;
#include "res://assets/shader/haar_geistlicher.gdshaderinc"
uniform int kappe_ecken = 1332; // so viele Ecken gehören zum Haar am Kopf, der Rest ist der Zopf
uniform int zahl = 0; // Kapseln des Kragens wie in haar_karten.gdshader
uniform vec4 anfang[3];
uniform vec3 ende[3];
varying vec3 ort;
varying vec3 laengs;
varying flat float kappe;

void vertex() {
	ort = VERTEX;
	kappe = VERTEX_ID < kappe_ecken ? 1.0 : 0.0;
	vec3 weg = kappe > 0.5 ? VERTEX - (mitte + vec3(0.0, 0.107, 0.0)) : vec3(0.0, -1.0, -0.15);
	laengs = (MODELVIEW_NORMAL_MATRIX * weg).xyz;
	for (int i = 0; i < zahl; i++) {
		vec3 a = anfang[i].xyz;
		vec3 ab = ende[i] - a;
		vec3 lot = a + ab * clamp(dot(VERTEX - a, ab) / max(dot(ab, ab), 1e-10), 0.0, 1.0);
		vec3 d = VERTEX - lot;
		float r = anfang[i].w + 0.003;
		if (length(d) < r) {
			VERTEX = lot + r * (length(d) < 1e-7 ? vec3(0.0, 0.0, -1.0) : normalize(d));
		}
	}
}

void fragment() {
	vec2 k = haar_ort(ort);
	float rand = haar_rand(k.x);
	vec2 uv = kappe > 0.5 ? vec2(k.x, k.y / rand) : vec2(UV.x * 0.09, UV.y * 0.9 + 0.05);
	vec2 dx = dFdx(uv);
	vec2 dy = dFdy(uv);
	vec4 bild = haar_bild(uv, dx, dy);
	// Am Kopf zeigt die Normale nach außen, gleich wie herum die Karte liegt; am Zopf zum Betrachter.
	vec3 n = normalize(NORMAL);
	if (kappe > 0.5) {
		n = FRONT_FACING ? n : -n;
	} else if (dot(n, VIEW) < 0.0) {
		n = -n;
	}
	vec3 l = normalize(laengs - n * dot(laengs, n));
	float schritt = 1.0 / 1024.0;
	float kante = haar_bild(uv + vec2(schritt, 0.0), dx, dy).b - haar_bild(uv - vec2(schritt, 0.0), dx, dy).b;
	NORMAL = normalize(n - cross(l, n) * kante * 2.2);
	ALBEDO = haar_ton(bild.r);
	ALPHA = 1.0;
	if (kappe > 0.5) {
		float ueber = (k.y - rand) * 0.105; // Meter über den Haarrand hinaus
		float spitze = -0.016 + 0.019 * (0.6 * bild.g + 0.4 * haar_bild_fein(uv, dx, dy, 3.0, 0.2).g);
		ALPHA = clamp(0.5 + (spitze - ueber) / max(fwidth(ueber), 0.0004), 0.0, 1.0);
	}
	ALPHA_SCISSOR_THRESHOLD = 0.5;
	ALPHA_ANTIALIASING_EDGE = 0.3;
	ALPHA_TEXTURE_COORDINATE = uv * vec2(1024.0, 512.0);
	ROUGHNESS = 0.8;
	SPECULAR = 0.15;
}

void light() {
	vec3 licht = LIGHT_COLOR * ATTENUATION / PI;
	float hell = dot(NORMAL, LIGHT);
	DIFFUSE_LIGHT += clamp(hell, 0.0, 1.0) * licht;
	SPECULAR_LIGHT += haar_glanz(ALBEDO, laengs, LIGHT, VIEW, hell) * licht;
}
