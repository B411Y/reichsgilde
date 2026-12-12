// Haar H1 (Reichsgilde): aus der Charakter-Werkstatt (z_m1/zopf_kern.gdshader) uebernommen, eigener Code (MIT). Haarfarbe je Figur als Instanzparameter (linear), nicht global.
shader_type spatial;
// Kern des Straehnenzopfs (Z20): dunkles Netz auf den Partienpfaden, Haarfarbe mal Faktor, ohne Glanz. Verhindert Durchblick.
render_mode cull_back, specular_disabled;
instance uniform vec4 haarfarbe = vec4(0.12, 0.08, 0.05, 1.0);      // linear; je Figur per set_instance_shader_parameter (HaarFarbe.Setzen)
uniform float faktor = 0.45;
uniform float ao = 0.6;
void fragment() {
	ALBEDO = haarfarbe.rgb * faktor;
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
	AO = ao;
	AO_LIGHT_AFFECT = 1.0;
}
