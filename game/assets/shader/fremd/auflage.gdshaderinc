// SPDX-License-Identifier: MIT
// Reichsgilde S7, eigene Umsetzung. Anregungen aus zwei CC0-Beispielen (LIZENZEN.md):
// https://godotshaders.com/shader/triplanar-normal-mix-shader-detail-option/
// https://godotshaders.com/shader/snow-covered-surface/
// Nach wetter.gdshaderinc einbinden. Keine zusätzlichen Texturen oder Zeichenaufrufe.
global uniform float s7_decke; // -1: bisheriges Material, sonst Schnee 0..1
uniform vec2 s7_auftrag = vec2(0.34, 0.62); // Moos, Schnee. Vorgabe für Dächer.

// Nur Bauten. Die Farbe ist sRGB, alle Stärken sind Anteile.
uniform vec3 s7_moosfarbe : source_color = vec3(0.46, 0.51, 0.245);
uniform float s7_fugenmoos : hint_range(0.0, 1.0) = 0.48;
uniform float s7_dach_flecken : hint_range(0.0, 1.0) = 0.42;
uniform float s7_dach_struktur : hint_range(0.0, 1.0) = 0.30;
uniform float s7_dach_glattung : hint_range(0.0, 1.0) = 0.35;
uniform float s7_dach_rand : hint_range(0.0, 1.0) = 0.68;
uniform float s7_traufbreite : hint_range(0.05, 1.5) = 0.46; // Höhenunterschied in m

bool s7_aktiv() {
	return s7_decke >= 0.0 && wetter_flaechen > 0.5 && (s7_auftrag.x > 0.0 || s7_auftrag.y > 0.0);
}

// Lange, leicht schräge Striche. Die drei Ansichten teilen ihre Gewichte an runden Kanten.
float s7_pinsel(vec2 p) {
	return w_rausch(vec2(p.x * 0.83 + p.y * 0.26, p.y * 2.4 - p.x * 0.22));
}

// Dunkle Striche bleiben auch auf gemaltem Stroh und in der Pixel-Fassung ohne Höhenkarte erhalten.
// AO und Neigung der Textur betonen die Vertiefungen unabhängig von der Farbe des Materials.
float s7_fuge(vec3 trocken, float ao, float tiefe, float neigung) {
	float hell = dot(trocken, vec3(0.3, 0.59, 0.11));
	float strich = 1.0 - smoothstep(0.025, 0.32, hell);
	float hohl = max(smoothstep(0.35, 0.92, tiefe), 1.0 - smoothstep(0.45, 1.0, ao));
	return clamp(0.52 * strich + 0.58 * hohl + 0.23 * smoothstep(0.04, 0.48, neigung), 0.0, 1.0);
}

float s7_traufrand(float hoehe) {
	return 1.0 - smoothstep(0.0, s7_traufbreite, hoehe);
}

// n ist die ursprüngliche Weltnormale, vor der Ausrichtung für Regen oder feines Relief.
// Rückgabe: Deckung von Moos und Schnee, auch für Glanz, Relief und Verdeckung.
vec2 s7_schicht(inout vec3 farbe, inout float rau, inout vec3 schimmer, vec3 p, vec3 n,
		vec3 gruen, float bewuchs, bool bauwerk, bool mauer, float moosfuge, float schneefuge, float rand, float schnee_y) {
	if (max(n.y, schnee_y) <= 0.12) return vec2(0.0);
	vec3 w = n * n;
	w *= w;
	w /= w.x + w.y + w.z;
	float pinsel = dot(w, vec3(s7_pinsel(p.zy), s7_pinsel(p.xz), s7_pinsel(p.xy)));
	float feld = w_rausch(p.xz * 0.37 + p.y * vec2(0.15, -0.21));
	float fleck = 0.65 * pinsel + 0.35 * feld;
	float oben = smoothstep(0.12, 0.72, n.y);
	float polster = smoothstep(0.34, 0.74, fleck);
	if (bauwerk) {
		// In Fugen wachsen die Polster weiter in die hellen Zwischenräume. Der Fugenschatten bleibt.
		float rille = s7_fugenmoos * moosfuge;
		polster = smoothstep(0.25, 0.72, fleck + 0.38 * rille) * (1.0 - s7_fugenmoos + rille);
	}
	polster *= bewuchs * oben * s7_auftrag.x;
#ifdef S7_REET
	// Zwischen den Polstern bleibt das Reet vollständig frei. Die Halme
	// brechen nur den Rand auf. Bei voller Schneedecke gilt das bisherige Bild.
	if (halmsaum) {
		float insel = smoothstep(0.59, 0.69, fleck + 0.045 * moosfuge);
		float frei = 1.0 - smoothstep(0.25, 1.0, s7_decke);
		polster = mix(polster, insel * oben * min(1.0, 1.6 * s7_auftrag.x), frei);
		gruen *= mix(vec3(1.0), vec3(0.55, 1.0, 0.72), frei);
	}
#endif
	// Auf Reet folgt der Schnee eher dem großen Feld als den kurzen Strichen
	// und wechselnden Bündelnormalen. Die engere Wertespanne mildert helle Kuppen.
	float schneefleck = fleck;
#ifdef S7_REET
	if (halmsaum) {
		schneefleck = 0.46 + 0.68 * (mix(feld, pinsel, 0.28) - 0.5);
	}
#endif
	// Bei Tauwetter bleiben einzelne helle Inseln. Auch bei voller Decke bleiben die Fugen lesbar.
	float schnee = smoothstep(0.04, 0.84, s7_decke + (schneefleck - 0.5) * 0.56)
			* smoothstep(0.0, 0.28, s7_decke) * smoothstep(0.12, 0.57, schnee_y) * s7_auftrag.y;
	if (bauwerk && !mauer) {
		// Diese Masken bleiben auch bei voller Winterdecke wirksam.
		schnee *= mix(1.0, smoothstep(0.19, 0.76, schneefleck), s7_dach_flecken);
		schnee *= (1.0 - s7_dach_struktur * schneefuge) * (1.0 - s7_dach_rand * rand);
	}
	farbe = mix(farbe, gruen * (0.77 + 0.41 * pinsel), polster);
	farbe = mix(farbe, mix(vec3(0.57, 0.61, 0.66), vec3(0.79, 0.79, 0.76), schneefleck), schnee);
	float deckung = max(polster, schnee);
	rau = mix(rau, 1.0, deckung);
	schimmer *= 1.0 - deckung;
	return vec2(polster, schnee);
}

vec2 s7_auflage(inout vec3 farbe, inout float rau, inout vec3 schimmer, vec3 p, vec3 n,
		vec3 gruen, float bewuchs) {
	return s7_schicht(farbe, rau, schimmer, p, n, gruen, bewuchs, false, false, 0.0, 0.0, 0.0, n.y);
}

vec2 s7_bauwerk_getrennt(inout vec3 farbe, inout float rau, inout vec3 schimmer, vec3 p, vec3 n,
		bool mauer, float moosfuge, float schneefuge, float rand, float schnee_y) {
	return s7_schicht(farbe, rau, schimmer, p, n, s7_moosfarbe * (1.0 - 0.42 * moosfuge),
			1.0, true, mauer, moosfuge, schneefuge, rand, schnee_y);
}

vec2 s7_bauwerk(inout vec3 farbe, inout float rau, inout vec3 schimmer, vec3 p, vec3 n,
		bool mauer, float fuge, float rand) {
	return s7_bauwerk_getrennt(farbe, rau, schimmer, p, n, mauer, fuge, fuge, rand, n.y);
}
