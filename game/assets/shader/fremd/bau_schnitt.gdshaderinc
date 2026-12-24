// Bauhöhe eines Rohbaus: Schnitt mit rauer, ortsfester Holzkante und dunkle Innenseiten. Gemeinsam für bau.gdshader (Wohnhäuser)
// und oberflaeche.gdshader (Werkstätten und Kirchen, Fassung ROHBAU). Herkunft wie bau.gdshader:
// Vertical Dissolve 3D — JamScars (CC0), https://godotshaders.com/shader/godot-4-vertical-dissolve-shader/
uniform float bauhoehe = 0.0;
// Innenseiten der angeschnittenen Wände dunkler (0 beim fertigen Haus).
uniform float innen = 0.0;
// Baugrund in Weltmetern.
uniform float grundhoehe = 0.0;

// Abstand unter dem Schnitt; negativ: noch nicht gebaut. Fest im Raum (keine Zeit): kein wanderndes Brett.
float bau_abstand(vec3 stelle) {
	float welle = sin(stelle.x * 3.0 + stelle.z * 2.3 + 0.1) + sin(stelle.x * 5.1 - stelle.z * 4.4 + 0.1);
	return bauhoehe - stelle.y - welle * 0.06 - sin(stelle.x * 11.0 + stelle.z * 9.0) * 0.04;
}

vec3 bau_farbe(vec3 ton, vec3 stelle, vec3 flaeche, float abstand, bool vorn) {
	if (!vorn) { ton *= 1.0 - innen; }
	// Rand nur auf steilen Flächen (Wände), nicht auf Dach oder Böden.
	float wand_anteil = 1.0 - smoothstep(0.45, 0.75, abs(flaeche.y));
	// Der Fußboden im Rohbau ist dunkel, nachts noch dunkler (innen steigt mit der Dämmerung). Dächer und Mauerkronen darüber nicht.
	ton *= mix(1.0, (1.3 - innen) * 0.3, smoothstep(0.8, 0.95, flaeche.y) * smoothstep(0.0, 0.5, innen) * step(grundhoehe + 0.2, stelle.y) * step(stelle.y, grundhoehe + 0.7));
	float saum = (1.0 - smoothstep(0.0, 0.10, abstand)) * wand_anteil;
	return mix(ton, ton * vec3(0.78, 0.68, 0.56) + vec3(0.05, 0.035, 0.02), saum);
}
