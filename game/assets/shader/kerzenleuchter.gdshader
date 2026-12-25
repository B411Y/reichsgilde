// Der Kerzenleuchter am Würfeltisch (WuerfelFormen.Kerze): Der Talg leuchtet oben von innen, weil die Flamme durch ihn scheint, nach unten schwächer und röter.
// Auch Tülle und Teller bekommen ihr Kerzenlicht hier: Die Lichter der Szene treffen den Leuchter nicht (eigene Ebene), so nah an ihnen überstrahlte alles.
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;

uniform sampler2D farbe : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D normale : hint_normal, filter_linear_mipmap_anisotropic;
uniform sampler2D rauheit : hint_roughness_g, filter_linear_mipmap_anisotropic;
uniform vec3 flamme;             // Mitte der Flamme (Weltachsen), aus WuerfelBuehne.cs
uniform float helle = 1.0;       // Flackern
uniform float talg_oben = 0.578; // Oberkante des Talgs in Metern des Modells
uniform float glut_oben = 0.8;
uniform float glut_tief = 1.0;
uniform float leuchter_licht = 1.5;
uniform float blank = 0.0;       // Glanzfleck der Kerze (nur die Wachstropfen, WuerfelFormen.Wachstropfen)

varying vec3 im_modell;
varying vec3 welt;

void vertex() {
	im_modell = VERTEX;
	welt = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	vec3 stoff = texture(farbe, UV).rgb * COLOR.rgb;
	ALBEDO = stoff * 0.45;       // Mond und Umgebung: schwach, der Leuchter lebt vom Kerzenlicht
	NORMAL_MAP = texture(normale, UV).rgb;
	ROUGHNESS = texture(rauheit, UV).g;
	float tief = max(talg_oben - im_modell.y, 0.0);
	vec3 innen = vec3(1.0, 0.68, 0.30) * glut_oben * exp(-tief / 0.022) + vec3(1.0, 0.40, 0.09) * glut_tief * exp(-tief / 0.10);
	vec3 weg = flamme - welt;
	float weit = dot(weg, weg);
	vec3 n = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
	float aussen = max(dot(n, weg / sqrt(weit)) * 0.8 + 0.2, 0.0) / (weit + 0.12);
	vec3 blick = normalize((INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz);
	float fleck = blank * pow(max(dot(n, normalize(weg / sqrt(weit) + blick)), 0.0), 90.0);
	EMISSION = (stoff * (innen + vec3(1.0, 0.66, 0.36) * aussen * leuchter_licht) + vec3(1.0, 0.77, 0.5) * fleck) * helle;
}
