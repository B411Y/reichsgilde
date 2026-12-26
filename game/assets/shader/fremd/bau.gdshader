// Vertical Dissolve 3D — JamScars (CC0)
// https://godotshaders.com/shader/godot-4-vertical-dissolve-shader/
// The shader code and all code snippets in this post are under CC0 license and can be used freely without the author's permission. Images and videos, and assets depicted in those, do not fall under this license.
// Reichsgilde, Godot 4.7: Bauhöhe in Weltmetern je Haus, raue Holzkante ohne Glühen, UV1 und UV2. Neubau mit Trim- und AO-Arrays.
// Station 4, CC0. Werkstattmaterial ergänzt. S2-8: Über dem Schnitt wird verworfen (auch Glas und im Schattenpass),
// nichts mehr flachgepresst; ein schmaler, ortsfester Materialrand nur an angeschnittenen Wänden.
shader_type spatial;
render_mode cull_disabled;
uniform sampler2DArray albedo_tex : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2DArray normal_tex : hint_normal, filter_linear_mipmap_anisotropic;
uniform sampler2DArray orm_tex : filter_linear_mipmap_anisotropic;
uniform sampler2DArray ao_uv2_tex : filter_linear;
uniform bool einfach = false;
uniform vec3 grund : source_color;
uniform sampler2D wand : source_color, hint_default_white;
uniform int blatt = 0;
uniform int verdeckung = 0;
uniform bool glas = false;
#include "res://assets/shader/fremd/bau_schnitt.gdshaderinc"
varying vec3 ort;

void vertex() {
	ort = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	float abstand = bau_abstand(ort);
	if (abstand < 0.0) { discard; }
	vec3 welt = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz;

	vec3 farbe = vec3(0.026, 0.032, 0.038);
	if (einfach) { farbe = grund * texture(wand, UV).rgb; } else if (!glas) {
		vec3 koordinaten = vec3(UV, float(blatt));
		vec3 stoff = texture(orm_tex, koordinaten).rgb;
		float schatten = texture(ao_uv2_tex, vec3(UV2, float(verdeckung))).r;
		farbe = texture(albedo_tex, koordinaten).rgb * mix(1.0, schatten, 0.6);
		AO = stoff.r;
		ROUGHNESS = stoff.g;
		NORMAL_MAP = texture(normal_tex, koordinaten).rgb;
	} else {
		ROUGHNESS = 0.28;
	}
	ALBEDO = bau_farbe(farbe, ort, welt, abstand, FRONT_FACING);
}
