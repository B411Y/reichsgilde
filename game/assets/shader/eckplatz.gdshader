// Platz an der Ecke des L-Eckhauses (Stadtansicht.Fuellhaeuser.cs, EckPlatzSetzen): flache Farbfläche (Gras oder Pflaster) mit dem Wetter der Stadt –
// im Winter liegt Schnee darauf, bei Regen wird sie nass (wetter_flaeche mit Reihenhöhe 0: geschlossene Decke, keine Reihen). Keine festen Farben außer der Albedo.
shader_type spatial;

#include "res://assets/shader/wetter.gdshaderinc"

uniform vec4 albedo_farbe : source_color = vec4(0.24, 0.33, 0.14, 1.0);
uniform float rauheit = 1.0;

varying vec3 welt_ort;

void vertex() {
	welt_ort = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	vec3 farbe = albedo_farbe.rgb;
	float rau = rauheit;
	vec3 schimmer = vec3(0.0);
	vec3 wn = vec3(0.0, 1.0, 0.0);
	vec3 wn_neu = wn;
	wetter_flaeche(farbe, rau, wn_neu, schimmer, wn, wn, welt_ort, welt_ort.xz, 0.0, 0.0, 0.5, 0.0, TIME, false);
	ALBEDO = farbe;
	EMISSION = schimmer;
	ROUGHNESS = rau;
	METALLIC = 0.0;
}
