// Kopfhaut unter dem Haar des ahtnischen Geistlichen: weicher Schatten des Haars und feine kurze Haare am Ansatz.
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled;
#include "res://assets/shader/haar_geistlicher.gdshaderinc"
uniform float ohr_ab = 0.074; // seitlicher Abstand, ab dem die Ohren beginnen
varying vec3 ort;
varying vec3 laengs;

void vertex() {
	ort = VERTEX;
	NORMAL = normalize(VERTEX - mitte);
	laengs = (MODELVIEW_NORMAL_MATRIX * (ort - (mitte + vec3(0.0, 0.107, 0.0)))).xyz;
	VERTEX += NORMAL * 0.0006;
}

void fragment() {
	vec2 k = haar_ort(ort);
	float rand = haar_rand(k.x);
	float ueber = (k.y - rand) * 0.105; // Meter über den Haarrand hinaus
	if (ueber > 0.03) { discard; }
	vec2 uv = vec2(k.x, k.y / rand);
	vec2 dx = dFdx(uv);
	vec2 dy = dFdy(uv);
	vec4 fein = haar_bild_fein(uv, dx, dy, 3.0, 0.37);
	float feiner = haar_bild_fein(uv, dx, dy, 5.0, 0.11).a;
	vec4 bild = haar_bild(uv, dx, dy);
	float duenn = clamp((ueber + 0.010) / 0.017, 0.0, 1.0); // 0 unter dem Haar, 1 an den letzten Spitzen
	float dicht = 0.6 * fein.a + 0.6 * feiner + 0.25 * (bild.g - 0.5);
	float haar = clamp((dicht - duenn + 0.12) * 1.7 + 2.0 * (1.0 - smoothstep(0.0, 0.45, duenn)), 0.0, 1.0); // ohne Stufe vom vollen Haar in einzelne Spitzen
	haar *= clamp((0.012 - ueber) / 0.008, 0.0, 1.0);
	float schatten = 0.72 * exp(-max(ueber + 0.002, 0.0) / 0.011) * clamp((0.03 - ueber) / 0.01, 0.0, 1.0);
	float ohr = ueber > -0.004 ? 1.0 - clamp((abs(ort.x) - ohr_ab) / 0.006, 0.0, 1.0) : 1.0; // die Ohren bleiben frei
	haar *= ohr;
	schatten *= ohr;
	ALPHA = 1.0 - (1.0 - schatten) * (1.0 - haar);
	// Unter dem Haar dieselben Strähnen wie auf den Karten, damit deren Enden darin aufgehen; der Schatten ist schwarz.
	float haaranteil = haar / max(ALPHA, 0.001);
	ALBEDO = mix(haar_ton(bild.r), haar_ton(0.1 + 0.45 * fein.r), duenn) * haaranteil * mix(0.45, 1.0, smoothstep(-0.035, -0.018, ueber)); // weit unter dem Haar dunkel, falls die Kopfhaut zwischen zwei Karten durchsticht
	NORMAL = FRONT_FACING ? NORMAL : -NORMAL; // immer nach außen, gleich wie herum die Fläche liegt
	ROUGHNESS = 0.9;
	SPECULAR = 0.1;
}

void light() {
	DIFFUSE_LIGHT += 0.8 * clamp(dot(NORMAL, LIGHT), 0.0, 1.0) * LIGHT_COLOR * ATTENUATION / PI;
	SPECULAR_LIGHT += 0.4 * haar_glanz(ALBEDO, laengs, LIGHT, VIEW, dot(NORMAL, LIGHT)) * LIGHT_COLOR * ATTENUATION / PI;
}
