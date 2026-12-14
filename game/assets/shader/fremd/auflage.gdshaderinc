// SPDX-License-Identifier: MIT
// Reichsgilde S7, eigene Umsetzung. Anregungen aus zwei CC0-Beispielen (LIZENZEN.md):
// https://godotshaders.com/shader/triplanar-normal-mix-shader-detail-option/
// https://godotshaders.com/shader/snow-covered-surface/
// Nach wetter.gdshaderinc einbinden. Keine zusätzlichen Texturen oder Zeichenaufrufe.
global uniform float s7_decke; // -1: bisheriges Material, sonst Schnee 0..1
uniform vec2 s7_auftrag = vec2(0.13, 0.81); // Moos, Schnee. Vorgabe für Dächer.

bool s7_aktiv() {
	return s7_decke >= 0.0 && wetter_flaechen > 0.5 && (s7_auftrag.x > 0.0 || s7_auftrag.y > 0.0);
}

// Lange, leicht schräge Striche. Die drei Ansichten teilen ihre Gewichte an runden Kanten.
float s7_pinsel(vec2 p) {
	return w_rausch(vec2(p.x * 0.83 + p.y * 0.26, p.y * 2.4 - p.x * 0.22));
}

// n ist die ursprüngliche Weltnormale, vor der Ausrichtung für Regen oder feines Relief.
// Rückgabe: Deckung von Moos und Schnee, auch für Glanz, Relief und Verdeckung.
vec2 s7_auflage(inout vec3 farbe, inout float rau, inout vec3 schimmer, vec3 p, vec3 n,
		vec3 gruen, float bewuchs) {
	if (n.y <= 0.12) return vec2(0.0);
	vec3 w = n * n;
	w *= w;
	w /= w.x + w.y + w.z;
	float pinsel = dot(w, vec3(s7_pinsel(p.zy), s7_pinsel(p.xz), s7_pinsel(p.xy)));
	float feld = w_rausch(p.xz * 0.37 + p.y * vec2(0.15, -0.21));
	float fleck = 0.65 * pinsel + 0.35 * feld;
	float oben = smoothstep(0.12, 0.72, n.y);
	float polster = smoothstep(0.34, 0.74, fleck) * oben * bewuchs * s7_auftrag.x;
	// Bei Tauwetter bleiben einzelne helle Inseln. Auch bei voller Decke bleiben die Fugen lesbar.
	float schnee = smoothstep(0.04, 0.84, s7_decke + (fleck - 0.5) * 0.56)
			* smoothstep(0.0, 0.28, s7_decke) * smoothstep(0.12, 0.57, n.y) * s7_auftrag.y;
	farbe = mix(farbe, gruen * (0.77 + 0.41 * pinsel), polster);
	farbe = mix(farbe, mix(vec3(0.57, 0.61, 0.66), vec3(0.79, 0.79, 0.76), fleck), schnee);
	float deckung = max(polster, schnee);
	rau = mix(rau, 1.0, deckung);
	schimmer *= 1.0 - deckung;
	return vec2(polster, schnee);
}

vec2 s7_bauwerk(inout vec3 farbe, inout float rau, inout vec3 schimmer, vec3 p, vec3 n) {
	return s7_auflage(farbe, rau, schimmer, p, n, vec3(0.074, 0.091, 0.033), 1.0);
}
