shader_type spatial;
// Verkohlendes Holz (Fachwerk, Balken, Bretter während und nach einem Brand; Nutzerwunsch 09.12.2026: nicht sofort schwarz): zweite Schicht über dem
// Holzstoff. Die Kohle (dasselbe Muster wie verkohlt.gdshader: schwarz, rissige Krokodilhaut) deckt nur dort, wo das Feuer schon war: zuerst um die
// Öffnungen (Fenster, Türen), dann weiter, und erst gegen Ende des Vollbrands das ganze Holz; von unten nach oben und mit Rauschen am Rand. „verkohlung“
// (0 bis 1) kommt aus dem Ablauf des Brandes (BrandVerlauf.Verkohlung), bei 1 ist alles schwarz wie früher. Das Holz darunter bleibt, wo es nicht deckt.
render_mode blend_mix, depth_draw_never, cull_back, diffuse_burley, specular_schlick_ggx;

#include "brand_gemein.gdshaderinc"

uniform float verkohlung : hint_range(0.0, 1.0) = 1.0;
uniform float zellgroesse = 13.0; // Zellen je Meter
varying vec3 welt;
varying vec3 fuss; // Weltlage des Hausursprungs (Boden): die Höhe über dem Boden zählt für „von unten nach oben“

void vertex() {
	VERTEX += NORMAL * 0.012; // 1 cm vor der Fläche: sonst streiten Schicht und Holz um die Tiefe
	welt = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	fuss = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz;
}

float hoehe(vec3 z) {
	return smoothstep(0.0, 0.16, z.y);
}

void fragment() {
	// Abstand zur nächsten Öffnung: dort fängt es an
	float d = 99.0;
	for (int i = 0; i < oeffnungen_anzahl; i++) {
		vec4 a = texelFetch(oeffnungen, ivec2(i, 0), 0);
		d = min(d, distance(welt, a.xyz));
	}
	if (oeffnungen_anzahl == 0) d = 3.0;
	float hoch = max(welt.y - fuss.y, 0.0);
	float n = b_rauschen(welt * 1.3) * 0.6 + b_rauschen(welt * 4.1) * 0.4;
	float v = verkohlung;
	// kräftiger (Nachbesserung 10.12.2026): schon bei v 0,25 ein dunkler Saum um die Öffnungen, bei 0,5 deckt es meterweit, bei 0,8 fast alles
	float reich = 3.0 * v + 2.2 * smoothstep(0.6, 1.0, v) - 0.38 * d - 0.04 * hoch + (n - 0.5) * 0.7 - 0.4;
	float deck = smoothstep(0.0, 0.4, reich);
	if (deck <= 0.003) discard;

	vec3 p = welt * zellgroesse;
	float fw = length(fwidth(p));
	float scharf = 1.0 - smoothstep(0.30, 0.85, fw);
	vec3 z = scharf > 0.0 ? b_zellen(p) : vec3(0.4, 0.2, 0.5);
	float h = hoehe(z);
	float riss = mix(0.72, h, scharf);
	vec3 kohle = mix(vec3(0.016, 0.014, 0.013), vec3(0.052, 0.047, 0.043), z.z);
	float scholle = step(0.80, z.z);
	ALBEDO = kohle * mix(0.1, 1.0, riss);
	ROUGHNESS = mix(0.96, 0.36, scholle * riss * scharf);
	SPECULAR = mix(0.18, 0.55, scholle * scharf);
	ALPHA = deck * 0.97;
	vec3 dpdx = dFdx(VERTEX);
	vec3 dpdy = dFdy(VERTEX);
	vec3 r1 = cross(dpdy, NORMAL);
	vec3 r2 = cross(NORMAL, dpdx);
	float det = dot(dpdx, r1);
	vec3 grad = sign(det) * (dFdx(h) * r1 + dFdy(h) * r2);
	NORMAL = normalize(abs(det) * NORMAL - 0.0016 * zellgroesse * scharf * grad);
}
