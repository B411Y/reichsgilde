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
uniform float bauhoehe = 0.0;
// Innenseiten der angeschnittenen Wände dunkler (0 beim fertigen Haus).
uniform float innen = 0.0;
// Nur für die Ursachenaufnahme S2-8: der alte Stand mit flachgepresstem Dach.
uniform bool abflachen = false;
// Nur für die Messung S2-8: 1 weiß, 2 schwarz, 3 Höhe über grundhoehe (rot) und Wandseite (grün).
uniform int mess = 0;
uniform float grundhoehe = 0.0;
varying vec3 ort;

void vertex() {
	ort = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	if (abflachen) {
		ort.y = min(ort.y, bauhoehe + (glas ? 0.3 : 0.0));
		VERTEX = (inverse(MODEL_MATRIX) * vec4(ort, 1.0)).xyz;
	}
}

void fragment() {
	// Unregelmäßige Kante, fest im Raum (keine Zeit): kein wanderndes Brett.
	float welle = sin(ort.x * 3.0 + ort.z * 2.3 + 0.1) + sin(ort.x * 5.1 - ort.z * 4.4 + 0.1);
	float kante = ort.y + welle * 0.06 + sin(ort.x * 11.0 + ort.z * 9.0) * 0.04;
	float abstand = bauhoehe - kante;
	if (abflachen) {
		if (glas && abstand < 0.0) { discard; }
	} else if (abstand < 0.0) {
		discard;
	}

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
	if (!FRONT_FACING) { farbe *= 1.0 - innen; }
	if (abflachen) {
		float saum = 1.0 - smoothstep(0.0, 0.19, abstand);
		ALBEDO = mix(farbe, vec3(0.40, 0.21, 0.08), saum);
	} else {
		// Rand nur auf steilen Flächen (Wände), nicht auf Dach oder Böden.
		vec3 welt = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz;
		float wand_anteil = 1.0 - smoothstep(0.45, 0.75, abs(welt.y));
		// Waagrechte Flaechen (Zwischendecken, Boeden) im wachsenden Rohbau dunkel: keine helle Platte im Inneren.
		// Runde 10: Bretterfugen und nachts dunkler (innen steigt mit der Daemmerung), damit die Decke nicht flaechig wirkt.
		float waag = smoothstep(0.8, 0.95, welt.y) * step(0.001, innen);
		float bretter = 0.7 + 0.3 * step(0.14, fract((ort.x + ort.z) * 2.2)) * (0.85 + 0.15 * sin(ort.x * 1.7 - ort.z * 2.9));
		farbe *= mix(1.0, (1.3 - innen) * 0.45 * bretter, waag);
		float saum = (1.0 - smoothstep(0.0, 0.10, abstand)) * wand_anteil;
		ALBEDO = mix(farbe, farbe * vec3(0.78, 0.68, 0.56) + vec3(0.05, 0.035, 0.02), saum);
	}
	if (mess > 0) {
		vec3 wn = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz;
		ALBEDO = vec3(0.0);
		SPECULAR = 0.0;
		ROUGHNESS = 1.0;
		AO = 1.0;
		// Waende nach Himmelsrichtung: 0.1 +x, 0.2 -x, 0.3 +z, 0.4 -z; 0 Dach und Boden.
		float seite = abs(wn.y) > 0.5 ? 0.0 : (abs(wn.x) > abs(wn.z) ? (wn.x > 0.0 ? 0.1 : 0.2) : (wn.z > 0.0 ? 0.3 : 0.4));
		EMISSION = mess == 1 ? vec3(0.5) : (mess == 3 ? vec3(clamp((ort.y - grundhoehe) / 32.0, 0.0, 0.6), seite, FRONT_FACING ? 0.5 : 0.25) : vec3(0.0));
	}
}
