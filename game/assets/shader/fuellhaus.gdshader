// Füllhäuser und L-Eckhäuser (Stadtansicht.Fuellhaeuser.cs): schlanker Ersatz des Standardmaterials, damit auch sie Wetter tragen.
// Trim und Reet sind gemeinsame Texturen. Die gebackene Boden-AO liegt auf UV2 im gemeinsamen Atlas feld_ao.png,
// eine Normalentextur gibt es nicht. Der Schnee ist derselbe wie bei den Zeilenhäusern: wetter_flaeche (wetter.gdshaderinc) mit den
// globalen Werten wetter_schnee, wetter_dach und wetter_flaechen und denselben Grenzwerten wie building_trim.gdshaderinc – Schnee auf
// allem, was nach oben zeigt, das steile Strohdach hält ihn wie ein flacheres Dach. Reihenhöhe 0: durchgehende Schneedecke auch am Strohsaum,
// also keine Reihen- und Fleckenoptik (verwaschenes Karo, rote Fetzen), sondern eine geschlossene Decke, Ziegel höchstens an steilen Kanten. Nässe kommt über dieselbe Funktion.
// Brandschaden: russ_tint tönt die Farbe wie im Trim-Shader (Stadtansicht.Feuer.cs, FuellRussStoff). Das Fenstermaterial („Fenster“, Nachtlicht)
// bleibt bei FensterStoff. Sockel und Dachziegel werden vor Ruß und Wetter im linearen Farbraum abgestimmt.
shader_type spatial;

#include "res://assets/shader/wetter.gdshaderinc"

uniform sampler2D albedo_tex : source_color, filter_linear_mipmap_anisotropic, repeat_enable, hint_default_white;
uniform vec4 albedo_farbe : source_color = vec4(1.0);   // Stufe 2 trägt nur Farbe (keine Textur): Weiß mal Textur bzw. die Farbe
uniform sampler2D ao_tex : filter_linear, hint_default_white;   // Boden-AO auf UV2
uniform float ao_vorhanden = 0.0;                         // 1, wenn der AO-Atlas geladen ist
uniform float ao_licht = 0.5;                             // Wie stark die AO auch das Licht dämpft (wie AOLightAffect des Standardmaterials)
uniform float rauheit = 0.92;
uniform float stroh_dach = 0.0;                           // 1 beim Material „Stroh“: steiles Dach, Schnee wie dort
uniform bool ziegel_dach = false;                         // nur Material Dachziegel, auch an der L-Ecke
uniform vec3 russ_tint : source_color = vec3(1.0);        // Brandschaden; 1 = ohne
uniform float wetter_an = 1.0;                            // 0 für Innenansichten (kein Wetter im Haus)

varying vec3 welt_ort;
varying vec3 welt_normale;
varying float fuss_hoehe;

void vertex() {
	// Nur die aufgesetzten Einzelpfannen haben U + 24 auf dem Ziegeldach.
	// Bei geschlossener Schneedecke verschwinden sie unter der durchgehenden
	// Lage, auch im Schattenpass. Die Dachunterseite bleibt unverändert.
	if (ziegel_dach && UV.x > 15.0 && wetter_an > 0.5 && wetter_flaechen > 0.5) {
		VERTEX.y -= 0.055 * smoothstep(0.28, 0.45, wetter_dach);
	}
	welt_ort = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	welt_normale = normalize(mat3(MODEL_MATRIX) * NORMAL);
	fuss_hoehe = VERTEX.y;
}

void fragment() {
	// Nur Feldsteine und Fugen bis 45 cm im Bruchsteinband des S2-Atlas.
	bool sockel = !ziegel_dach && stroh_dach < 0.5 && ao_vorhanden > 0.5
		&& fuss_hoehe <= 0.46 && UV.y >= 0.849 && UV.y <= 0.951;
	vec4 tex = texture(albedo_tex, UV) * albedo_farbe;
	// Der U-Versatz um 24 ganze Kacheln markiert nur die beiden Seiten der
	// Saumfalte. Die Grundfläche bleibt deckend und UV2 gehört weiterhin der AO.
	if (stroh_dach > 0.5 && ao_vorhanden > 0.5) {
		if (UV.x > 15.0 && tex.a < 0.5) discard;
		tex.rgb *= vec3(0.72) + 0.56 * COLOR.rgb;
	} else if (ziegel_dach && (ao_vorhanden < 0.5 || UV.y <= 0.252)) {
		// Leicht aufgehelltes Rot. Patina, Farbspiel und der Übergang zu LOD2 bleiben erhalten.
		if (ao_vorhanden > 0.5) tex.rgb *= COLOR.rgb;
		float hell = dot(tex.rgb, vec3(0.2126, 0.7152, 0.0722));
		tex.rgb = 1.18 * mix(tex.rgb, vec3(hell), 0.16);
	} else if (sockel) {
		tex.rgb = tex.rgb * 1.78 + vec3(0.012);
	} else if (ao_vorhanden > 0.5) {
		tex.rgb *= COLOR.rgb;
	}
	vec3 farbe = tex.rgb * russ_tint;
	float rau = rauheit;
	vec3 schimmer = vec3(0.0);
	float schnee = 0.0;
	if (wetter_an > 0.5) {
		bool stroh = stroh_dach > 0.5;
		vec3 wn = normalize(welt_normale);
		// wie im Trim-Shader: das steile Strohdach hält den Schnee wie ein flaches (Normale für das Wetter aufgerichtet)
		if (stroh && wn.y > 0.2) wn = normalize(wn + vec3(0.0, 0.45 + 0.9 * step(0.001, wetter_dach), 0.0));
		vec3 wn_neu = wn;
		// Ort in der Dachebene (Meter): waagerecht entlang der Fläche, hinauf mit der Neigung
		vec2 quer = normalize(vec2(-wn.z, wn.x) + vec2(0.0001, 0.0));
		vec2 dach = vec2(dot(welt_ort.xz, quer), welt_ort.y / max(sqrt(max(1.0 - wn.y * wn.y, 0.0)), 0.35));
		vec3 trocken = farbe;
		wetter_flaeche(farbe, rau, wn_neu, schimmer, wn, wn, welt_ort, dach, 0.0, stroh ? 1.0 : 0.0, 0.5, fuss_hoehe, TIME, false);
		if (wn_neu != wn) NORMAL = normalize(mat3(VIEW_MATRIX) * wn_neu);
		if (wetter_dach > 0.001) schnee = smoothstep(0.03, 0.3, dot(farbe - trocken, vec3(0.3, 0.59, 0.11)));
	}
	ALBEDO = farbe;
	EMISSION = schimmer;
	ROUGHNESS = rau;
	METALLIC = 0.0;
	if (ao_vorhanden > 0.5) {
		// Wandfuß im Hausschatten. Die Boden-AO dort nur zu 40 % einrechnen.
		if (sockel) {
			AO = mix(texture(ao_tex, UV2).r, 1.0, mix(0.60, 1.0, schnee));
		} else {
			AO = mix(texture(ao_tex, UV2).r, 1.0, schnee);
		}
		AO_LIGHT_AFFECT = ao_licht;
	}
}
