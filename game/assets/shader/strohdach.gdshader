// Strohdächer der Häuserzeilen (Tripo-Dach per Hautübertrag, Stadtansicht.Zeilen.cs, tools/modelle/neubau/tripo_dach.py).
// v3i nutzt kachelbares Reet mit Normalmap und Bündeltönung. Ältere Dächer nutzen den Atlas und teils COLOR.
// Schnee, Nässe und Ruß folgen wetter_flaeche mit den
// globalen Werten wetter_schnee, wetter_dach und wetter_flaechen, das steile Strohdach hält den Schnee wie ein flaches (stroh_dach = 1);
// russ_tint tönt die Farbe (Brandschaden, 1 = ohne). Beidseitig (cull_disabled), weil die Strohhalme dünne Flächen sind.
// Keine festen Farben außer denen der Wetterfunktion; der Pixel-Look ist die niedrige Auflösung des ganzen Bildes und braucht hier nichts.
shader_type spatial;
render_mode cull_disabled;

#include "res://assets/shader/wetter.gdshaderinc"
uniform bool halmsaum = false;
#define S7_REET
#include "res://assets/shader/fremd/auflage.gdshaderinc"

uniform sampler2D albedo_tex : source_color, filter_linear_mipmap_anisotropic, repeat_enable, hint_default_white;
uniform sampler2D normal_tex : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform float normal_staerke = 0.0;
uniform float rauheit = 0.95;
uniform float vertex_tint = 0.0;                         // 1: COLOR.rgb tönt die Albedo (Holzbretter der Fassung v3b); 0: COLOR ignorieren (ältere Dateien ohne Farben)
uniform float ao_staerke = 0.0;                           // 0 = keine eingemalte Verdeckung aus COLOR
uniform float ao_licht = 0.5;                             // Wie stark die Verdeckung auch das Licht dämpft (wie AOLightAffect)
uniform vec3 russ_tint : source_color = vec3(1.0);        // Brandschaden; 1 = ohne
uniform float wetter_an = 1.0;                            // 0 für Innenansichten (kein Wetter im Haus)

varying vec3 welt_ort;
varying vec3 welt_normale;
varying float fuss_hoehe;

void vertex() {
	welt_ort = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	welt_normale = normalize(MODEL_NORMAL_MATRIX * NORMAL);
	fuss_hoehe = VERTEX.y;
}

void fragment() {
	vec3 stroh = texture(albedo_tex, UV).rgb;
	// UV2 liegt nur auf der Saumfalte im Maskenband. Die gesamte Dachhaut
	// bleibt deckend. Der harte Schnitt gilt auch im Schattendurchlauf.
	ALPHA = 1.0;
	ALPHA_SCISSOR_THRESHOLD = 0.5;
	if (halmsaum && UV2.y > 0.5) {
		vec4 band = texture(albedo_tex, UV2);
		stroh = mix(stroh, band.rgb, smoothstep(0.72, 0.83, UV2.y));
		ALPHA = band.a;
	}
	// v3i kodiert die weiche Bündeltönung in COLOR. 0,5 ist neutral.
	vec3 buendel = halmsaum ? vec3(0.72) + 0.56 * COLOR.rgb : vec3(1.0);
	stroh *= buendel;
	vec3 farbe = stroh * russ_tint * mix(vec3(1.0), COLOR.rgb, vertex_tint);
	float rau = rauheit;
	vec3 schimmer = vec3(0.0);
	float s7_matt = 0.0;
	float schnee = 0.0;
	float verdeckung = mix(1.0, COLOR.r, ao_staerke);
	if (wetter_an > 0.5) {
		bool auflage = s7_aktiv();
		vec3 oben_n = normalize(welt_normale);
		vec3 wn = oben_n;
		// wie im Trim-Shader: das steile Strohdach hält den Schnee wie ein flaches (Normale für das Wetter aufgerichtet)
		bool brett_senkrecht = vertex_tint > 0.5 && COLOR.r < 0.9 && abs(wn.y) < 0.4;      // senkrechte Holzbretter (Ortgangbrett) halten keinen Schnee
		if (wn.y > -0.3 && !brett_senkrecht) wn = normalize(wn + vec3(0.0, 0.7 + 0.9 * step(0.001, wetter_dach), 0.0));   // auch Firstkappe und Ortgangkanten halten Schnee
		vec3 wn_neu = wn;
		vec2 quer = normalize(vec2(-wn.z, wn.x) + vec2(0.0001, 0.0));
		vec2 dach = vec2(dot(welt_ort.xz, quer), welt_ort.y / max(sqrt(max(1.0 - wn.y * wn.y, 0.0)), 0.35));
		vec3 trocken = farbe;
		wetter_flaeche(farbe, rau, wn_neu, schimmer, wn, wn, welt_ort, dach, 0.0, 1.0, 0.5, fuss_hoehe, TIME, false, auflage);
		if (wn_neu != wn) NORMAL = normalize(mat3(VIEW_MATRIX) * wn_neu);
		if (auflage) {
			// Nur Grün enthält die Helligkeit ohne Wärmetönung. Neutral ergibt Faktor 1.
			// Für den abgenommenen Schneeverlauf bleibt das bisherige Rotprofil erhalten.
			float moosfuge = s7_fuge(trocken, halmsaum ? buendel.g : verdeckung, 0.0, 0.0);
			float schneefuge = halmsaum ? s7_fuge(trocken, COLOR.r, 0.0, 0.0) : moosfuge;
			vec2 anteil = s7_bauwerk_getrennt(farbe, rau, schimmer, welt_ort, oben_n, false,
					moosfuge, schneefuge, s7_traufrand(COLOR.a * 12.0), oben_n.y);
			schnee = anteil.y * s7_dach_glattung;
			s7_matt = max(anteil.x, anteil.y);
		} else if (wetter_dach > 0.001) schnee = smoothstep(0.03, 0.3, dot(farbe - trocken, vec3(0.3, 0.59, 0.11)));
	}
	if (normal_staerke > 0.0) {
		NORMAL_MAP = texture(normal_tex, UV).rgb;
		NORMAL_MAP_DEPTH = normal_staerke * (1.0 - schnee);
	}
	ALBEDO = farbe;
	EMISSION = schimmer;
	ROUGHNESS = rau;
	METALLIC = 0.0;
	SPECULAR = 0.5 * (1.0 - s7_matt);
	AO = mix(verdeckung, 1.0, schnee);   // Schnee deckt die eingemalte Verdeckung
	AO_LIGHT_AFFECT = ao_licht;
}
