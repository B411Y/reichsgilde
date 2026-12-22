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
// Baugrund in Weltmetern.
uniform float grundhoehe = 0.0;
// Höhe in Weltmetern, ab der waagrechte Flächen im offenen Rohbau fehlen; steigt von 80 bis 86 % über das ganze Haus.
uniform float flachbis = 1000.0;
varying vec3 ort;

void vertex() {
	ort = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	// Unregelmäßige Kante, fest im Raum (keine Zeit): kein wanderndes Brett.
	float welle = sin(ort.x * 3.0 + ort.z * 2.3 + 0.1) + sin(ort.x * 5.1 - ort.z * 4.4 + 0.1);
	float kante = ort.y + welle * 0.06 + sin(ort.x * 11.0 + ort.z * 9.0) * 0.04;
	float abstand = bauhoehe - kante;
	if (abstand < 0.0) { discard; }
	vec3 welt = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz;
	// Im offenen Rohbau fehlen die Zwischendecken: Man schaut zwischen den Wänden in den dunklen Innenraum, nicht auf eine Platte.
	// Zum fertigen Dach hin kommen sie von unten nach oben und in 25-cm-Feldern gestreut zurück.
	float feld = fract(sin(dot(floor(ort.xz * 4.0), vec2(12.9898, 78.233))) * 43758.5453);
	if (abs(welt.y) > 0.95 && ort.y > flachbis - feld * clamp(flachbis - grundhoehe - 1.2, 0.0, 1.0)) { discard; }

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
	// Rand nur auf steilen Flächen (Wände), nicht auf Dach oder Böden.
	float wand_anteil = 1.0 - smoothstep(0.45, 0.75, abs(welt.y));
	// Der Boden im Rohbau ist dunkel, nachts noch dunkler (innen steigt mit der Dämmerung).
	farbe *= mix(1.0, (1.3 - innen) * 0.3, smoothstep(0.8, 0.95, welt.y) * smoothstep(0.0, 0.5, innen) * step(grundhoehe + 0.2, ort.y));
	float saum = (1.0 - smoothstep(0.0, 0.10, abstand)) * wand_anteil;
	ALBEDO = mix(farbe, farbe * vec3(0.78, 0.68, 0.56) + vec3(0.05, 0.035, 0.02), saum);
}
