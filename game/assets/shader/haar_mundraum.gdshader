// Haar H1 (Reichsgilde): aus der Charakter-Werkstatt (z_m1/mundraum.gdshader) uebernommen, eigener Code (MIT). Haarfarbe je Figur als Instanzparameter (linear), nicht global.
// Test 26: Mundraum (Gaumen, Wangeninnenseite): dunkelrot, zur Tiefe hin dunkler, leichter Glanz wie feuchte Schleimhaut.
shader_type spatial;
render_mode cull_disabled;
varying float tiefe;
uniform vec3 vorn_farbe : source_color = vec3(0.50, 0.11, 0.10);
uniform vec3 hinten_farbe : source_color = vec3(0.07, 0.012, 0.014);
uniform float tiefe_laenge = 0.55;      // Netzeinheiten (Kopfmodell ist um 0,1 skaliert): Mundraum reicht etwa 55 mm nach hinten

void vertex() {
	tiefe = clamp((1.07 - VERTEX.z) / tiefe_laenge, 0.0, 1.0);
}

void fragment() {
	float t = pow(tiefe, 0.8);
	ALBEDO = mix(vorn_farbe, hinten_farbe, t);
	ROUGHNESS = mix(0.32, 0.6, t);
	SPECULAR = 0.55;
	EMISSION = vorn_farbe * 0.10 * (1.0 - t);       // etwas Eigenlicht, damit die Mundhoehle nicht schwarz absaeuft
}
