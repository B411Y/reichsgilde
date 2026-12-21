// Vertical Dissolve 3D — JamScars (CC0)
// https://godotshaders.com/shader/godot-4-vertical-dissolve-shader/
// The shader code and all code snippets in this post are under CC0 license and can be used freely without the author's permission. Images and videos, and assets depicted in those, do not fall under this license.
// Reichsgilde, Godot 4.7: Bauhöhe in Weltmetern je Haus, raue Holzkante ohne Glühen, UV1 und UV2. Neubau mit Trim- und AO-Arrays.
// Station 4, CC0. Geschlossene Schnittfläche und Werkstattmaterial ergänzt.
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
uniform float bauhoehe = 0.0;
varying vec3 ort;

void vertex() {
	ort = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    // Die Dachhaut schließt den Schnitt. Überstehende Details lösen sich an der rauen Kante auf.
    ort.y = min(ort.y, bauhoehe + (glas ? 0.3 : 0.0));
    VERTEX = (inverse(MODEL_MATRIX) * vec4(ort, 1.0)).xyz;
}

void fragment() {
	vec2 uv = ort.xz * 0.27 + vec2(0.0, ort.y * 0.18 - TIME * 0.035);
	float welle = sin(ort.x * 3.0 + 0.1) + sin(ort.x * 5.1 + 0.1);
	float kante = ort.y + welle * 0.065 + sin(uv.x * 32.0 + uv.y * 11.0) * 0.07;
	float abstand = bauhoehe - kante;
	// Obere Flächen zum geschlossenen Schnitt abflachen, auch an schrägen Giebeln.
    if (glas && abstand < 0.0) { discard; }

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
	float saum = 1.0 - smoothstep(0.0, 0.19, abstand);
	ALBEDO = mix(farbe, vec3(0.40, 0.21, 0.08), saum);
}
