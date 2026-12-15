// Kleine Felsbrocken und Findlinge der Naturverteilung (KitFels1–3). Dieselbe Textur wie
// im Modell, dazu am Fuß derselbe Saum wie an den großen Felsstücken. Die kurze Strecke
// über den Boden reicht für die Tangentialebene am Standort aus.
shader_type spatial;
render_mode cull_disabled;
#include "res://assets/shader/wetter.gdshaderinc"
#include "res://assets/shader/fremd/auflage.gdshaderinc"
#include "res://assets/shader/fels_gemalt.gdshaderinc"
#include "res://assets/shader/fremd/felsrand.gdshaderinc"

uniform sampler2D felsfarbe : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform float felsrauheit = 0.85;
uniform float felsspiegelung = 0.5;
uniform bool gemalt = false;
uniform float steinhoehe = 1.0;
varying vec3 v_ort;
varying vec3 v_normale;
varying float v_ueber;
varying flat float v_hoehe;
varying flat int v_schicht;

void vertex() {
	v_ort = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	v_normale = MODEL_NORMAL_MATRIX * NORMAL;
	v_ueber = dot(v_ort - MODEL_MATRIX[3].xyz, INSTANCE_CUSTOM.xyz);
	v_schicht = int(round(INSTANCE_CUSTOM.w));
	v_hoehe = steinhoehe * length(MODEL_MATRIX[1].xyz);
}

void fragment() {
	vec3 farbe = texture(felsfarbe, UV).rgb;
	float malrinne = 0.0;
	if (gemalt) farbe = fels_malfarbe(farbe, mix(boden_gestein_dunkel, boden_gestein_hell, 0.5), malrinne);
	vec3 n = normalize(v_normale);
	vec3 nw = n;
	float breite = randhoehe(v_hoehe);
	vec2 ort = v_ort.xz + n.xz * max(v_ueber, 0.0);
	vec2 dx = dFdx(ort);
	vec2 dy = dFdy(ort);
	if (breite > 0.0 && v_ueber < breite) {
		felsrand(farbe, nw, v_ort, n, v_ueber, breite, v_schicht, 1.0, dx, dy);
	}
	float rau = felsrauheit;
	vec3 schimmer = vec3(0.0);
	vec2 anteil = vec2(0.0);
	if (s7_aktiv()) {
		vec3 gruen = vec3(0.074, 0.091, 0.033);
		if (gemalt) anteil = fels_auflage(farbe, rau, schimmer, v_ort, n, gruen, 1.0, malrinne);
		else anteil = s7_auflage(farbe, rau, schimmer, v_ort, n, gruen, 1.0);
	}
	ALBEDO = farbe;
	SPECULAR = felsspiegelung * (1.0 - max(anteil.x, anteil.y));
	ROUGHNESS = rau;
	NORMAL = normalize((VIEW_MATRIX * vec4(nw, 0.0)).xyz);
}
