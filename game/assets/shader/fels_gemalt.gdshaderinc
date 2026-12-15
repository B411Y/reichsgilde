// SPDX-License-Identifier: MIT
// Weg B für Pinsel und Streufelsen. In der trockenen Malfarbe stecken schon
// Verdeckung und Rinnen. Die Wurzel hebt vor allem diese dunklen Striche an.
// Bei linearer Helligkeit 0,066 ergibt sich ungefähr der mittlere Gesteinston.
vec3 fels_malfarbe(vec3 bild, vec3 ton, out float rinne) {
	float hell = dot(bild, vec3(0.2126, 0.7152, 0.0722));
	rinne = 1.0 - smoothstep(0.012, 0.075, hell);
	float wert = 0.10 + 3.5 * sqrt(hell);
	return clamp(ton * wert + 0.28 * (bild - vec3(hell)), vec3(0.0), vec3(1.0));
}

// Wie am Dach brechen Pinselstriche und Fugen die geschlossene Schneedecke auf.
// Die S7-Rampe 0,12–0,57 erfasst hier Neigungen von n.y etwa 0,17 bis 0,81.
vec2 fels_auflage(inout vec3 farbe, inout float rau, inout vec3 schimmer, vec3 p, vec3 n,
		vec3 gruen, float bewuchs, float rinne) {
	return s7_schicht(farbe, rau, schimmer, p, n, gruen, bewuchs,
			true, false, rinne, rinne, 0.0, 0.7 * n.y);
}
