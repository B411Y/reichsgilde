// SPDX-License-Identifier: MIT
// Außenbänder der Haus-Trim-Sheets. Die Maserung folgt der UV-Richtung
// auch an Streben. Starke Neigungen weich begrenzen, damit die Fugen matt bleiben.
void hausrelief(inout vec3 farbe, inout vec3 normalkarte, float v, float staerke, bool stein) {
	if (v < 0.25 || v >= 0.95) return;
	vec2 n = normalkarte.xy * 2.0 - 1.0;
	bool holz = v < 0.50;
	float rand = 0.0;
	if (holz) {
		float q = fract((v - 0.25) * 12.0);
		n *= 1.70;
		n.y += 0.31 * (1.0 - smoothstep(0.01, 0.11, q) - smoothstep(0.89, 0.99, q));
		rand = max(0.0, 1.0 - 10.0 * min(q, 1.0 - q));
	} else {
		n *= stein ? 1.37 : (v < 0.70 ? 2.60 : 1.40);
	}
	n *= inversesqrt(1.0 + 0.85 * dot(n, n));
	if (holz) {
		float abrieb = min(1.0, 0.15 + 0.82 * abs(n.y) + 0.48 * rand * rand);
		farbe = mix(farbe, farbe * 1.18 + vec3(0.030, 0.018, 0.009) * abrieb, staerke);
	}
	normalkarte.xy = mix(normalkarte.xy, 0.5 + 0.5 * n, staerke);
}
